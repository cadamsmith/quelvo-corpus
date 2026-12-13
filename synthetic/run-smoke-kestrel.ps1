# Runs a published ASP.NET Core app on Kestrel against LocalDB and runs its smoke.ps1.
# The Kestrel twin of run-smoke.ps1, for migrated apps:
#   ./run-smoke-kestrel.ps1 -App eshop-mvc-migrated -AppFolder eShopModernizing/smoke/mvc -Site C:\temp\site -Assembly eShopLegacyMVC.dll -Database Microsoft.eShopOnContainers.Services.CatalogDb
# An app without a db folder creates its own database on first use (EF6 initializer): only an old copy is dropped.
param(
    [Parameter(Mandatory)][string]$App,
    [string]$AppFolder,         # folder holding smoke.ps1 and db/, if it is not synthetic/<App>
    [Parameter(Mandatory)][string]$Site,       # the dotnet publish output folder
    [Parameter(Mandatory)][string]$Assembly,   # the app's entry assembly in that folder
    [Parameter(Mandatory)][string]$Database,
    [int]$Port = 8085,
    [string[]]$Settings = @(),  # configuration to override, as key=value (Section:Key works)
    [string[]]$Capture = @(),   # URL paths whose responses are saved after the smoke test passes
    [string]$CaptureTo          # folder for them (see save-responses.ps1)
)
$ErrorActionPreference = "Stop"
$appFolder = if ($AppFolder) { Resolve-Path (Join-Path $PSScriptRoot ".." $AppFolder) } else { Join-Path $PSScriptRoot $App }
$dbFolder = Join-Path $appFolder "db"
$server = "(localdb)\MSSQLLocalDB"

sqllocaldb start MSSQLLocalDB | Out-Null
$create = if (Test-Path $dbFolder) { "CREATE DATABASE [$Database];" } else { "" }
sqlcmd -S $server -b -Q "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END; $create"
if ($LASTEXITCODE -ne 0) { throw "Could not reset the database $Database." }
foreach ($script in Get-ChildItem $dbFolder -Filter *.sql -ErrorAction SilentlyContinue | Sort-Object Name) {
    sqlcmd -S $server -d $Database -b -I -i $script.FullName
    if ($LASTEXITCODE -ne 0) { throw "$($script.Name) failed." }
}

# Configuration overrides go in as environment variables, which ASP.NET Core reads over appsettings.json.
foreach ($setting in ($Settings | Where-Object { $_ })) {
    $key, $value = $setting.Split('=', 2)
    [Environment]::SetEnvironmentVariable($key.Replace(':', '__'), $value)
}

# The working directory is the content root, which decides where wwwroot and the app's data files are found.
$log = "$env:TEMP\kestrel-$App.log"
$kestrel = Start-Process dotnet -ArgumentList "`"$Assembly`"", "--urls", "http://localhost:$Port" -WorkingDirectory $Site -PassThru `
    -RedirectStandardOutput $log -RedirectStandardError "$log.err" -WindowStyle Hidden
try {
    $baseUrl = "http://localhost:$Port"
    $up = $false
    foreach ($attempt in 1..30) {
        if ($kestrel.HasExited) { throw "The app exited with code $($kestrel.ExitCode)." }
        try { Invoke-WebRequest "$baseUrl/" -UseBasicParsing -TimeoutSec 60 | Out-Null; $up = $true; break }
        catch { if ($_.Exception.Response) { $up = $true; break }; Start-Sleep -Seconds 2 }
    }
    if (-not $up) { throw "Kestrel did not answer on $baseUrl." }
    & (Join-Path $appFolder "smoke.ps1") -BaseUrl $baseUrl
    # A workflow passes one comma-separated string.
    $paths = @($Capture -split "," | Where-Object { $_ })
    if ($paths) { & (Join-Path $PSScriptRoot "save-responses.ps1") -BaseUrl $baseUrl -Paths $paths -OutDir $CaptureTo }
}
finally {
    if (-not $kestrel.HasExited) { Stop-Process -Id $kestrel.Id -Force }
    Get-Content $log -Tail 40 -ErrorAction SilentlyContinue
    Get-Content "$log.err" -Tail 40 -ErrorAction SilentlyContinue
}
