# Replays the recorded eShop MVC smoke session against the legacy app (IIS Express) and the hand-migrated app
# (Kestrel) with `quelvo replay`, each on its own LocalDB instance, and prints the diff (quelvo #2, ADR 0029).
#   ./replay.ps1 -Recording C:\temp\recording -LegacySite C:\temp\legacy-site -MigratedSite C:\temp\migrated-site -Quelvo C:\quelvo\src\Quelvo.Cli -Out C:\temp\replay
# The two apps share a database name (their sequence scripts name it), so the migrated app gets a second LocalDB
# instance. Each app creates and seeds its database on a first, unrecorded request; `quelvo replay` then takes its
# baseline from that state, which is the state the recorded session started from.
# Known differences are accepted, with a reason each, in replay-accept.json next to this script (quelvo ADR 0035).
# With -SaveExpected, the legacy app's pass is also saved there as expected results, for replay-expected.ps1 to compare
# the migrated app against with no legacy app running (quelvo ADR 0197).
# Fails if the replay could not be done (exit 1). A finished replay that is not clean (exit 3) is written to
# exit-code.txt in -Out rather than thrown, so the workflow can write its summary first and then fail the job: every
# difference is now either fixed, noise, or accepted, so a new one is a regression.
param(
    [Parameter(Mandatory)][string]$Recording,
    [Parameter(Mandatory)][string]$LegacySite,     # the published legacy site, as the build job published it
    [Parameter(Mandatory)][string]$MigratedSite,   # the dotnet publish output of the migrated app
    [Parameter(Mandatory)][string]$Quelvo,         # quelvo's src/Quelvo.Cli project folder
    [Parameter(Mandatory)][string]$Out,            # folder for result.json and output.txt
    [string]$Accept = (Join-Path $PSScriptRoot "replay-accept.json"),
    [string]$SaveExpected,                         # optional: where to save the legacy pass (outside -Recording)
    [int]$LegacyPort = 8085,
    [int]$MigratedPort = 8086
)
$ErrorActionPreference = "Stop"
$database = "Microsoft.eShopOnContainers.Services.CatalogDb"
$legacyServer = "(localdb)\MSSQLLocalDB"
$migratedServer = "(localdb)\QuelvoMigrated"

# Two instances, each without the database: the apps create it.
sqllocaldb create QuelvoMigrated 2>&1 | Out-Null
foreach ($instance in "MSSQLLocalDB", "QuelvoMigrated") { sqllocaldb start $instance | Out-Null }
foreach ($server in $legacyServer, $migratedServer) {
    sqlcmd -S $server -b -Q "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END;"
    if ($LASTEXITCODE -ne 0) { throw "Could not drop $database on $server." }
}
# Every LocalDB instance puts new database files in the user profile, so the second instance could not create a
# database of the same name there (error 5170). The migrated instance gets an empty database in its own folder;
# EF6 treats an empty database as missing and creates the tables and seed data in it.
$migratedFiles = Join-Path ([IO.Path]::GetTempPath()) "quelvo-localdb-migrated"
New-Item -ItemType Directory -Force $migratedFiles | Out-Null
sqlcmd -S $migratedServer -b -Q "CREATE DATABASE [$database] ON (NAME = N'catalog', FILENAME = N'$migratedFiles\catalog.mdf') LOG ON (NAME = N'catalog_log', FILENAME = N'$migratedFiles\catalog_log.ldf');"
if ($LASTEXITCODE -ne 0) { throw "Could not create $database on $migratedServer." }

# The legacy site as run-smoke.ps1 prepares it, without the recorder.
$configPath = Join-Path $LegacySite "Web.config"
$config = Get-Content $configPath -Raw
$config = $config -replace '(?i)data source=[^;"&]+', "data source=$legacyServer"
$config = $config -replace '<customErrors[^>]*/>', '<customErrors mode="Off" />'
Set-Content $configPath $config -Encoding UTF8

$env:ConnectionStrings__CatalogDBContext = "Data Source=$migratedServer; Initial Catalog=$database; Integrated Security=True; MultipleActiveResultSets=True;"

$iisLog = "$env:TEMP\iisexpress-replay.log"
$kestrelLog = "$env:TEMP\kestrel-replay.log"
$iis = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$LegacySite`"", "/port:$LegacyPort", "/systray:false" -PassThru -RedirectStandardOutput $iisLog -WindowStyle Hidden
$kestrel = Start-Process dotnet -ArgumentList "`"eShopLegacyMVC.dll`"", "--urls", "http://localhost:$MigratedPort" -WorkingDirectory $MigratedSite -PassThru `
    -RedirectStandardOutput $kestrelLog -RedirectStandardError "$kestrelLog.err" -WindowStyle Hidden
try {
    # The first request creates and seeds each database (EF6 CreateDatabaseIfNotExists). It is not part of the replay.
    foreach ($target in @(@{ Name = "legacy"; Url = "http://localhost:$LegacyPort"; Process = $iis }, @{ Name = "migrated"; Url = "http://localhost:$MigratedPort"; Process = $kestrel })) {
        $up = $false
        foreach ($attempt in 1..30) {
            if ($target.Process.HasExited) { throw "The $($target.Name) app exited with code $($target.Process.ExitCode)." }
            try {
                $page = Invoke-WebRequest "$($target.Url)/" -UseBasicParsing -TimeoutSec 120
                if ($page.Content -notlike "*Showing 10 of 12 products*") { throw "The $($target.Name) home page does not list the seeded products." }
                $up = $true; break
            }
            catch [System.Net.Http.HttpRequestException] { Start-Sleep -Seconds 2 }
        }
        if (-not $up) { throw "The $($target.Name) app did not answer on $($target.Url)." }
        Write-Host "$($target.Name) is up on $($target.Url) with a seeded database."
    }

    New-Item -ItemType Directory -Force $Out | Out-Null
    $suffix = "Initial Catalog=$database;Integrated Security=True;TrustServerCertificate=True"
    $save = if ($SaveExpected) { @("--save-expected", $SaveExpected) } else { @() }
    dotnet run --project $Quelvo -c Release --no-build -- replay $Recording `
        --legacy "http://localhost:$LegacyPort/" --migrated "http://localhost:$MigratedPort/" `
        --legacy-db "Data Source=$legacyServer;$suffix" --migrated-db "Data Source=$migratedServer;$suffix" `
        --accept $Accept --out (Join-Path $Out "result.json") @save 2>&1 | Tee-Object -FilePath (Join-Path $Out "output.txt")
    $code = $LASTEXITCODE
    Write-Host "quelvo replay exited with $code."
    if ($code -ne 0 -and $code -ne 3) { throw "The replay could not be done (exit $code)." }
    Set-Content (Join-Path $Out "exit-code.txt") $code
    # The workflow fails the job on exit 3 after its summary. A pwsh step ends with the last native exit code, so clear it.
    $global:LASTEXITCODE = 0
}
finally {
    foreach ($process in $iis, $kestrel) { if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force } }
    Write-Host "--- IIS Express (legacy)"; Get-Content $iisLog -Tail 15 -ErrorAction SilentlyContinue
    Write-Host "--- Kestrel (migrated)"; Get-Content $kestrelLog -Tail 40 -ErrorAction SilentlyContinue; Get-Content "$kestrelLog.err" -Tail 40 -ErrorAction SilentlyContinue
}
