# Replays the recorded eShop MVC smoke session against the hand-migrated app (Kestrel) alone, and compares it with the
# legacy app's pass that replay.ps1 saved with -SaveExpected (quelvo ADR 0197). No legacy app runs: this is the replay
# regression suite as a hand-over would run it, after the legacy app is gone.
#   ./replay-expected.ps1 -Recording C:\temp\recording -Expected C:\temp\legacy-pass.json -MigratedSite C:\temp\migrated-site -Quelvo C:\quelvo\src\Quelvo.Cli -Out C:\temp\replay-expected
# The app creates and seeds its database on a first, unrecorded request, as in replay.ps1, so it starts where the
# legacy app did when the pass was saved. Known differences are accepted with the same replay-accept.json.
# Fails if the replay could not be done (exit 1); a finished replay that is not clean (exit 3) is written to
# exit-code.txt in -Out, as replay.ps1 does.
# With -Suite, the same replay runs the way a hand-over runs it (quelvo ADR 0198): `quelvo replay-suite` writes the
# xUnit suite to -Out\suite with this recording and pass, and `dotnet test` runs it against the migrated app. The
# connection string reaches it through ESHOP_CATALOG_DB, never through the suite's files. exit-code.txt then holds
# dotnet test's exit code: 0 when the suite passes.
param(
    [Parameter(Mandatory)][string]$Recording,
    [Parameter(Mandatory)][string]$Expected,       # the legacy pass replay.ps1 saved
    [Parameter(Mandatory)][string]$MigratedSite,   # the dotnet publish output of the migrated app
    [Parameter(Mandatory)][string]$Quelvo,         # quelvo's src/Quelvo.Cli project folder
    [Parameter(Mandatory)][string]$Out,            # folder for result.json and output.txt
    [string]$Accept = (Join-Path $PSScriptRoot "replay-accept.json"),
    [int]$MigratedPort = 8086,
    [switch]$Suite
)
$ErrorActionPreference = "Stop"
$database = "Microsoft.eShopOnContainers.Services.CatalogDb"
$server = "(localdb)\MSSQLLocalDB"

sqllocaldb start MSSQLLocalDB | Out-Null
sqlcmd -S $server -b -Q "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END;"
if ($LASTEXITCODE -ne 0) { throw "Could not drop $database on $server." }

$env:ConnectionStrings__CatalogDBContext = "Data Source=$server; Initial Catalog=$database; Integrated Security=True; MultipleActiveResultSets=True;"
$kestrelLog = "$env:TEMP\kestrel-replay-expected.log"
$kestrel = Start-Process dotnet -ArgumentList "`"eShopLegacyMVC.dll`"", "--urls", "http://localhost:$MigratedPort" -WorkingDirectory $MigratedSite -PassThru `
    -RedirectStandardOutput $kestrelLog -RedirectStandardError "$kestrelLog.err" -WindowStyle Hidden
try {
    # The first request creates and seeds the database (EF6 CreateDatabaseIfNotExists). It is not part of the replay.
    $url = "http://localhost:$MigratedPort"
    $up = $false
    foreach ($attempt in 1..30) {
        if ($kestrel.HasExited) { throw "The migrated app exited with code $($kestrel.ExitCode)." }
        try {
            $page = Invoke-WebRequest "$url/" -UseBasicParsing -TimeoutSec 120
            if ($page.Content -notlike "*Showing 10 of 12 products*") { throw "The migrated home page does not list the seeded products." }
            $up = $true; break
        }
        catch [System.Net.Http.HttpRequestException] { Start-Sleep -Seconds 2 }
    }
    if (-not $up) { throw "The migrated app did not answer on $url." }
    Write-Host "migrated is up on $url with a seeded database."

    New-Item -ItemType Directory -Force $Out | Out-Null
    $connection = "Data Source=$server;Initial Catalog=$database;Integrated Security=True;TrustServerCertificate=True"
    if ($Suite) {
        $suiteDir = Join-Path $Out "suite"
        dotnet run --project $Quelvo -c Release --no-build -- replay-suite $suiteDir --recording $Recording `
            --expected $Expected --accept $Accept --migrated-db-env ESHOP_CATALOG_DB --name eshop-mvc-smoke
        if ($LASTEXITCODE -ne 0) { throw "quelvo replay-suite failed (exit $LASTEXITCODE)." }
        $env:QUELVO_MIGRATED_URL = "$url/"
        $env:ESHOP_CATALOG_DB = $connection
        # The built quelvo, not a published tool: the suite's QUELVO_COMMAND override.
        $env:QUELVO_COMMAND = (Resolve-Path (Join-Path $Quelvo "bin\Release\net10.0\quelvo.dll")).Path
        Push-Location $suiteDir
        try {
            dotnet test 2>&1 | Tee-Object -FilePath (Join-Path $Out "output.txt")
            $code = $LASTEXITCODE
        }
        finally { Pop-Location }
        Write-Host "dotnet test exited with $code."
        Set-Content (Join-Path $Out "exit-code.txt") $code
        $global:LASTEXITCODE = 0
        return
    }

    dotnet run --project $Quelvo -c Release --no-build -- replay $Recording `
        --expected $Expected --migrated "$url/" `
        --migrated-db $connection `
        --accept $Accept --out (Join-Path $Out "result.json") 2>&1 | Tee-Object -FilePath (Join-Path $Out "output.txt")
    $code = $LASTEXITCODE
    Write-Host "quelvo replay exited with $code."
    if ($code -ne 0 -and $code -ne 3) { throw "The replay could not be done (exit $code)." }
    Set-Content (Join-Path $Out "exit-code.txt") $code
    $global:LASTEXITCODE = 0
}
finally {
    if (-not $kestrel.HasExited) { Stop-Process -Id $kestrel.Id -Force }
    Write-Host "--- Kestrel (migrated)"; Get-Content $kestrelLog -Tail 40 -ErrorAction SilentlyContinue; Get-Content "$kestrelLog.err" -Tail 40 -ErrorAction SilentlyContinue
}
