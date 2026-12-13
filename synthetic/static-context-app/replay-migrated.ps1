# Replays the recorded, signed-in smoke session of the static-context app against the legacy app (IIS Express) and
# the copy quelvo migrated to .NET 10 (Kestrel), with `quelvo replay --sign-in` (quelvo ADR 0038, ADR 0127). Each app
# gets its own LocalDB instance with the seed data loaded.
#   ./replay-migrated.ps1 -Recording C:\temp\recording -LegacySite C:\temp\site -MigratedSite C:\temp\migrated -Quelvo C:\quelvo\src\Quelvo.Cli -Out C:\temp\replay
# The migrated copy is `quelvo migrate`'s output alone (quelvo ADR 0188), published with `dotnet publish -c Release`.
# Two runs, as in replay-sign-in.ps1:
#   recorded  the whole recording: its own login POST is filled in with the seed account.
#   scripted  the recording from just after the login POST: replay signs in on each target first.
# Differences are reported, not failed on: this is the first legacy-against-migrated run, and its list of differences
# is what the next slices work from. A run fails (problems.txt) only when replay could not be done, a sign-in did not
# succeed, or the calendar page is not the signed-in page on either side.
param(
    [Parameter(Mandatory)][string]$Recording,
    [Parameter(Mandatory)][string]$LegacySite,     # the published legacy site, as the build job published it
    [Parameter(Mandatory)][string]$MigratedSite,   # the dotnet publish output of the migrated copy
    [Parameter(Mandatory)][string]$Quelvo,         # quelvo's src/Quelvo.Cli project folder
    [Parameter(Mandatory)][string]$Out,
    [int]$LegacyPort = 8085,
    [int]$MigratedPort = 8086
)
$ErrorActionPreference = "Stop"
$database = "PinecrestBookings"
$servers = @{ legacy = "(localdb)\MSSQLLocalDB"; migrated = "(localdb)\QuelvoMigrated" }
if (-not $env:QUELVO_HASH_KEY) { throw "QUELVO_HASH_KEY must be the hash key the recording was made with." }
# The seed account's password, as smoke.ps1 sends it. It exists only in this invented app's seed script.
$env:PINECREST_PASSWORD = "pinecrest-local"

# Two LocalDB instances with the schema and seed data. Every instance puts new database files in the user profile, so
# the second one gets its files in a folder of its own (error 5170 otherwise).
sqllocaldb create QuelvoMigrated 2>&1 | Out-Null
foreach ($instance in "MSSQLLocalDB", "QuelvoMigrated") { sqllocaldb start $instance | Out-Null }
$migratedFiles = Join-Path ([IO.Path]::GetTempPath()) "quelvo-localdb-migrated"
New-Item -ItemType Directory -Force $migratedFiles | Out-Null
foreach ($side in "legacy", "migrated") {
    $server = $servers[$side]
    $create = if ($side -eq "legacy") { "CREATE DATABASE [$database];" } else {
        "CREATE DATABASE [$database] ON (NAME = N'pinecrest', FILENAME = N'$migratedFiles\pinecrest.mdf') LOG ON (NAME = N'pinecrest_log', FILENAME = N'$migratedFiles\pinecrest_log.ldf');" }
    sqlcmd -S $server -b -Q "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END; $create"
    if ($LASTEXITCODE -ne 0) { throw "Could not create $database on $server." }
    foreach ($script in Get-ChildItem (Join-Path $PSScriptRoot "db") -Filter *.sql | Sort-Object Name) {
        sqlcmd -S $server -d $database -b -I -i $script.FullName
        if ($LASTEXITCODE -ne 0) { throw "$($script.Name) failed on $server." }
    }
}

# The legacy site as replay-sign-in.ps1 prepares a copy: its own instance, errors shown, and plain HTTP for the
# sign-in cookie, which the Release transform marks requireSSL.
$configPath = Join-Path $LegacySite "Web.config"
$config = Get-Content $configPath -Raw
$config = $config -replace '(?i)data source=[^;"&]+', "data source=$($servers.legacy)"
$config = $config -replace '<customErrors[^>]*/>', '<customErrors mode="Off" />'
$config = $config -replace 'requireSSL="true"', 'requireSSL="false"'
Set-Content $configPath $config -Encoding UTF8

# The migrated app, configured from the environment. Its own environment name: the migrated Program.cs marks the
# sign-in cookie Secure in Production and Staging, as the transforms set requireSSL, and the legacy side above has
# requireSSL turned off. Under another name only appsettings.json applies. Its BookingsEntities is quelvo's (provider
# and Encrypt, quelvo ADR 0188), and only its server and database are pointed at the migrated side's LocalDB, as the
# legacy Web.config above is.
$env:ASPNETCORE_ENVIRONMENT = "Replay"
$settings = Get-Content (Join-Path $MigratedSite "appsettings.json") -Raw | ConvertFrom-Json
$connection = $settings.ConnectionStrings.BookingsEntities
if (-not $connection) { throw "The migrated appsettings.json has no ConnectionStrings:BookingsEntities." }
$connection = $connection -replace '(?i)data source=[^;"]+', "data source=$($servers.migrated)"
$connection = $connection -replace '(?i)initial catalog=[^;"]+', "initial catalog=$database"
$env:ConnectionStrings__BookingsEntities = $connection

# The recording from just after its login POST, for the scripted run. The loader orders exchanges by start time.
$files = @(Get-ChildItem $Recording -Filter *.json | ForEach-Object {
    $json = Get-Content $_.FullName -Raw | ConvertFrom-Json
    [pscustomobject]@{ File = $_; StartedAt = [DateTimeOffset]$json.startedAt; Method = $json.request.method; Path = $json.request.pathAndQuery }
} | Sort-Object StartedAt)
$login = @($files | Where-Object { $_.Method -eq "POST" -and $_.Path -like "/Account/Login*" })
if ($login.Count -ne 1) { throw "Expected one recorded login POST, found $($login.Count)." }
$trimmed = Join-Path ([IO.Path]::GetTempPath()) "quelvo-recording-without-login"
if (Test-Path $trimmed) { Remove-Item $trimmed -Recurse -Force }
New-Item -ItemType Directory $trimmed | Out-Null
$files | Where-Object { $_.StartedAt -gt $login[0].StartedAt } | ForEach-Object { Copy-Item $_.File.FullName $trimmed }
Write-Host "Recording: $($files.Count) exchanges; without the login and what came before it: $((Get-ChildItem $trimmed).Count)."

$iisLog = "$env:TEMP\iisexpress-legacy.log"
$kestrelLog = "$env:TEMP\kestrel-migrated.log"
$processes = @{}
$problems = @()
try {
    $processes.legacy = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$LegacySite`"", "/port:$LegacyPort", "/systray:false" `
        -PassThru -RedirectStandardOutput $iisLog -WindowStyle Hidden
    $processes.migrated = Start-Process dotnet -ArgumentList "`"Pinecrest.Bookings.Web.dll`"", "--urls", "http://localhost:$MigratedPort" -WorkingDirectory $MigratedSite `
        -PassThru -RedirectStandardOutput $kestrelLog -RedirectStandardError "$kestrelLog.err" -WindowStyle Hidden
    # /Home/Ping counts the seeded rooms. On the migrated side it is also the first check of the EDMX model's move (quelvo ADR 0188).
    foreach ($target in @(@{ Name = "legacy"; Url = "http://localhost:$LegacyPort" }, @{ Name = "migrated"; Url = "http://localhost:$MigratedPort" })) {
        $up = $false
        foreach ($attempt in 1..30) {
            if ($processes[$target.Name].HasExited) { throw "The $($target.Name) app exited with code $($processes[$target.Name].ExitCode)." }
            try {
                $ping = Invoke-WebRequest "$($target.Url)/Home/Ping" -UseBasicParsing -TimeoutSec 60 -SkipHttpErrorCheck
                if ($ping.StatusCode -ne 200 -or $ping.Content -notlike "ok rooms=4*") {
                    throw "The $($target.Name) app does not reach its seeded database: $($ping.StatusCode) $($ping.Content)"
                }
                $up = $true; break
            }
            catch [System.Net.Http.HttpRequestException] { Start-Sleep -Seconds 2 }
        }
        if (-not $up) { throw "The $($target.Name) app did not answer on $($target.Url)." }
        Write-Host "The $($target.Name) app is up on $($target.Url)."
    }

    $suffix = "Initial Catalog=$database;Integrated Security=True;TrustServerCertificate=True"
    foreach ($run in @(@{ Name = "recorded"; Recording = $Recording; Recorded = $true }, @{ Name = "scripted"; Recording = $trimmed; Recorded = $false })) {
        $runOut = Join-Path $Out $run.Name
        New-Item -ItemType Directory -Force $runOut | Out-Null
        dotnet run --project $Quelvo -c Release --no-build -- replay $run.Recording `
            --legacy "http://localhost:$LegacyPort/" --migrated "http://localhost:$MigratedPort/" `
            --legacy-db "Data Source=$($servers.legacy);$suffix" --migrated-db "Data Source=$($servers.migrated);$suffix" `
            --sign-in (Join-Path $PSScriptRoot "replay-sign-in.json") `
            --accept (Join-Path $PSScriptRoot "replay-accept.json") `
            --out (Join-Path $runOut "result.json") 2>&1 | Tee-Object -FilePath (Join-Path $runOut "output.txt")
        $code = $LASTEXITCODE
        Write-Host "quelvo replay ($($run.Name)) exited with $code."
        if ($code -ne 0 -and $code -ne 3) { $problems += "$($run.Name): the replay could not be done (exit $code)"; continue }
        Set-Content (Join-Path $runOut "exit-code.txt") $code

        $result = Get-Content (Join-Path $runOut "result.json") -Raw | ConvertFrom-Json
        $signIns = @($result.signIns)
        $ok = @($signIns | Where-Object { $_.succeeded -and $_.recorded -eq $run.Recorded })
        if ($signIns.Count -ne 2 -or $ok.Count -ne 2) {
            $problems += "$($run.Name): expected 2 successful $($run.Name) sign-ins, got $($signIns.Count) sign-ins, $($ok.Count) as expected"
        }
        $calendar = @($result.exchanges | Where-Object { $_.pathAndQuery -eq "/calendar/2030-03-06" -and $_.legacy.statusCode -eq 200 })
        foreach ($side in "legacy", "migrated") {
            if (-not ($calendar | Where-Object { $_.$side.body -like "*Front Desk (Staff)*" })) {
                $problems += "$($run.Name): the calendar page on $side is not the signed-in page"
            }
        }
    }
}
finally {
    foreach ($process in $processes.Values) { if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force } }
    Write-Host "--- IIS Express (legacy)"; Get-Content $iisLog -Tail 15 -ErrorAction SilentlyContinue
    Write-Host "--- Kestrel (migrated)"; Get-Content $kestrelLog -Tail 40 -ErrorAction SilentlyContinue; Get-Content "$kestrelLog.err" -Tail 40 -ErrorAction SilentlyContinue
}

Set-Content (Join-Path $Out "problems.txt") ($problems -join "`n")
if ($problems) { $problems | ForEach-Object { Write-Host "PROBLEM: $_" } } else { Write-Host "Both replays ran, signed in on both sides." }
# The workflow fails the job on problems after its summary. A pwsh step ends with the last native exit code, so clear it.
$global:LASTEXITCODE = 0
