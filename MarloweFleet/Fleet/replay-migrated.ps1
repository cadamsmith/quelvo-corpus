# Replays the fat-controller app's signed-on session, recorded by replay-stubs.ps1, against the legacy app (IIS Express)
# and the copy quelvo migrated to .NET 10 (Kestrel), with quelvo's side-effect stubs standing in for the platform's
# sign-on, roles, layout and error services and the SMTP server (quelvo ADR 0053, 0127, 0190).
#   ./replay-migrated.ps1 -Recording C:\temp\recording -LegacySite C:\temp\site -MigratedSite C:\temp\migrated -QuelvoCli C:\quelvo\...\quelvo.dll -Out C:\temp\replay
# The migrated copy is quelvo's output alone: Tidewater.Platform ported and packed first, then the app migrated with
# `--package Tidewater.Platform=3.0.0` (quelvo ADR 0102), published with `dotnet publish -c Release`.
# Differences are reported, not failed on: this is the app's first legacy-against-migrated run, and its list of
# differences is what the next slices work from. It fails (problems.txt) only when replay could not be done or the
# migrated copy did not sign on through the stubs.
param(
    [Parameter(Mandatory)][string]$Recording,      # the recording replay-stubs.ps1 made
    [Parameter(Mandatory)][string]$LegacySite,     # the published legacy site, as the build job published it
    [Parameter(Mandatory)][string]$MigratedSite,   # the dotnet publish output of the migrated copy
    [Parameter(Mandatory)][string]$QuelvoCli,      # the built quelvo.dll (not `dotnet run`: its child process would keep the stub ports)
    [Parameter(Mandatory)][string]$Out,
    [int]$LegacyPort = 8085,
    [int]$MigratedPort = 8086
)
$ErrorActionPreference = "Stop"
$database = "MarloweFleet"
$servers = @{ legacy = "(localdb)\MSSQLLocalDB"; migrated = "(localdb)\QuelvoMigrated" }
$stubsFile = Join-Path $PSScriptRoot "replay-stubs.json"
New-Item -ItemType Directory -Force $Out | Out-Null
$problems = @()

# Two LocalDB instances with the schema and seed data; the second keeps its files in a folder of its own (error 5170).
sqllocaldb create QuelvoMigrated 2>&1 | Out-Null
foreach ($instance in "MSSQLLocalDB", "QuelvoMigrated") { sqllocaldb start $instance | Out-Null }
$migratedFiles = Join-Path ([IO.Path]::GetTempPath()) "quelvo-localdb-fleet-migrated"
New-Item -ItemType Directory -Force $migratedFiles | Out-Null
foreach ($side in "legacy", "migrated") {
    $server = $servers[$side]
    $create = if ($side -eq "legacy") { "CREATE DATABASE [$database];" } else {
        "CREATE DATABASE [$database] ON (NAME = N'fleet', FILENAME = N'$migratedFiles\fleet.mdf') LOG ON (NAME = N'fleet_log', FILENAME = N'$migratedFiles\fleet_log.ldf');" }
    sqlcmd -S $server -b -Q "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END; $create"
    if ($LASTEXITCODE -ne 0) { throw "Could not create $database on $server." }
    foreach ($script in Get-ChildItem (Join-Path $PSScriptRoot "db") -Filter *.sql | Sort-Object Name) {
        sqlcmd -S $server -d $database -b -I -i $script.FullName
        if ($LASTEXITCODE -ne 0) { throw "$($script.Name) failed on $server." }
    }
}

# The legacy site as replay-stubs.ps1 prepares a copy: its own instance, the platform and SMTP at the stubs, and ELMAH's
# mail sent in the request, not after it. Its <customErrors> stays as published (the Release transform's On), so both
# sides answer an error as users see it: MVC 5's HandleErrorAttribute and quelvo's MvcHandleError (quelvo ADR 0192).
$configPath = Join-Path $LegacySite "Web.config"
$config = Get-Content $configPath -Raw
$config = $config -replace '(?i)data source=[^;"&]+', "data source=$($servers.legacy)"
$config = $config -replace 'https://platform\.tidewater\.example/', 'http://localhost:9101/'
$config = $config -replace '<network [^>]*/>', '<network host="localhost" port="2525" />'
$config = $config -replace '(<errorMail [^>]*)async="true"', '$1async="false"'
if ($config -notmatch 'http://localhost:9101/roles') { throw "The platform URLs in $configPath were not pointed at the stubs." }
Set-Content $configPath $config -Encoding UTF8

# The migrated app, configured from the environment, under an environment name with no appsettings file of its own,
# so only appsettings.json applies: its platform URLs are the Web.config ones, which already name the stubs' address.
# Its connection string is quelvo's, pointed at the migrated side's instance as the legacy Web.config is above.
$env:ASPNETCORE_ENVIRONMENT = "Replay"
$settings = Get-Content (Join-Path $MigratedSite "appsettings.json") -Raw | ConvertFrom-Json
if ($settings.'Platform:RolesServiceUrl' -notlike 'http://localhost:9101/*') { throw "The migrated appsettings.json does not name the stubs' address for the platform: $($settings.'Platform:RolesServiceUrl')" }
$connection = $settings.ConnectionStrings.FleetEntities
if (-not $connection) { throw "The migrated appsettings.json has no ConnectionStrings:FleetEntities." }
$connection = $connection -replace '(?i)data source=[^;"]+', "data source=$($servers.migrated)"
$env:ConnectionStrings__FleetEntities = $connection
# Custom errors as the published legacy site has them: the Release transform's mode, which quelvo moved to
# appsettings.Release.json (quelvo ADR 0192). Only appsettings.json applies under this environment name, so it is set here.
$release = Join-Path $MigratedSite "appsettings.Release.json"
$mode = if (Test-Path $release) { (Get-Content $release -Raw | ConvertFrom-Json).'CustomErrors:Mode' } else { $null }
if (-not $mode) { throw "The migrated appsettings.Release.json has no CustomErrors:Mode to match the published legacy site." }
$env:CustomErrors__Mode = $mode
# Mail at the SMTP stub, as the legacy Web.config above, and ELMAH's error mail sent in the request (quelvo ADR 0191).
$env:Smtp__Host = "localhost"
$env:Smtp__Port = "2525"
$env:Elmah__ErrorMail__Async = "false"

$processes = @{}
$iisLog = Join-Path $Out "iisexpress.log"
$kestrelLog = Join-Path $Out "kestrel.log"
# Signed out, every page redirects to the sign-on server; that redirect is the sign each app is up and running its
# platform module (on the migrated side, the middleware quelvo registered from Web.config, ADR 0190).
$noRedirect = [System.Net.Http.HttpClient]::new([System.Net.Http.HttpClientHandler]@{ AllowAutoRedirect = $false })
$noRedirect.Timeout = [TimeSpan]::FromSeconds(60)
try {
    $processes.legacy = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$LegacySite`"", "/port:$LegacyPort", "/systray:false" `
        -PassThru -RedirectStandardOutput $iisLog -WindowStyle Hidden
    $processes.migrated = Start-Process dotnet -ArgumentList "`"Marlowe.Fleet.Web.dll`"", "--urls", "http://localhost:$MigratedPort" -WorkingDirectory $MigratedSite `
        -PassThru -RedirectStandardOutput $kestrelLog -RedirectStandardError "$kestrelLog.err" -WindowStyle Hidden
    foreach ($target in @(@{ Name = "legacy"; Port = $LegacyPort }, @{ Name = "migrated"; Port = $MigratedPort })) {
        $up = $false
        foreach ($attempt in 1..30) {
            if ($processes[$target.Name].HasExited) { throw "The $($target.Name) app exited with code $($processes[$target.Name].ExitCode)." }
            try { $response = $noRedirect.GetAsync("http://localhost:$($target.Port)/").GetAwaiter().GetResult() }
            catch { Start-Sleep -Seconds 2; continue }
            $location = "$($response.Headers.Location)"
            if ([int]$response.StatusCode -eq 302 -and $location -like "http://localhost:9101/signon/*") { $up = $true; Write-Host "The $($target.Name) app is up on port $($target.Port)."; break }
            throw "The $($target.Name) app answered $([int]$response.StatusCode) $location to a signed-out request, not a redirect to the sign-on stub."
        }
        if (-not $up) { throw "The $($target.Name) app did not answer on port $($target.Port)." }
    }

    $suffix = "Initial Catalog=$database;Integrated Security=True;TrustServerCertificate=True"
    dotnet $QuelvoCli replay $Recording `
        --legacy "http://localhost:$LegacyPort/" --migrated "http://localhost:$MigratedPort/" `
        --legacy-db "Data Source=$($servers.legacy);$suffix" --migrated-db "Data Source=$($servers.migrated);$suffix" `
        --stubs $stubsFile --accept (Join-Path $PSScriptRoot "replay-accept.json") `
        --out (Join-Path $Out "result.json") 2>&1 | Tee-Object -FilePath (Join-Path $Out "output.txt") | Out-Host
    $code = $LASTEXITCODE
    Write-Host "quelvo replay exited with $code."
    if ($code -ne 0 -and $code -ne 3) { throw "The replay could not be done (exit $code)." }

    # Signed on through the stubs on the migrated side: the home page has the header and name the stubs served.
    $result = Get-Content (Join-Path $Out "result.json") -Raw | ConvertFrom-Json
    $homePage = $result.exchanges | Where-Object { $_.method -eq "GET" -and $_.pathAndQuery -eq "/" -and $_.migrated.statusCode -eq 200 } | Select-Object -First 1
    if (-not $homePage -or $homePage.migrated.body -notlike "*tw-header-stub*" -or $homePage.migrated.body -notlike "*Supervisor One (stub)*") {
        $problems += "the migrated copy's home page is not the signed-on page with the stubs' header and name"
    }
}
finally {
    foreach ($process in $processes.Values) { if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force } }
    Write-Host "--- IIS Express"; Get-Content $iisLog -Tail 15 -ErrorAction SilentlyContinue
    Write-Host "--- Kestrel"; Get-Content $kestrelLog -Tail 40 -ErrorAction SilentlyContinue; Get-Content "$kestrelLog.err" -Tail 20 -ErrorAction SilentlyContinue
}

Set-Content (Join-Path $Out "problems.txt") ($problems -join "`n")
if ($problems) { $problems | ForEach-Object { Write-Host "PROBLEM: $_" } } else { Write-Host "Replayed legacy against migrated with stubs; the migrated copy signed on." }
# The workflow fails the job on problems after its summary. A pwsh step ends with the last native exit code, so clear it.
$global:LASTEXITCODE = 0
