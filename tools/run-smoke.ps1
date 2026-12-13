# Creates an app's database on LocalDB, serves its published site with IIS Express and runs its smoke.ps1.
#   ./run-smoke.ps1 -App fat-controller-app -Site C:\temp\site -Database MarloweFleet
# An app without a db folder creates its own database on first use (EF6 initializer): only an old copy is dropped.
# -NoDatabase is for an app that brings its own (Bonobo's SQLite file): no LocalDB, and its connection strings are kept.
param(
    [Parameter(Mandatory)][string]$App,
    [string]$AppFolder,         # folder holding smoke.ps1 and db/, relative to the repo root
    [Parameter(Mandatory)][string]$Site,
    [Parameter(Mandatory)][string]$Database,
    [int]$Port = 8085,
    [string[]]$Settings = @(),  # appSettings to override, as key=value
    [string[]]$Capture = @(),   # URL paths whose responses are saved after the smoke test passes
    [string]$CaptureTo,         # folder for them (see save-responses.ps1)
    [string]$RecorderDll,       # Quelvo.Recorder.Web.dll: when set, the recorder is switched on (recorder/enable-recorder.ps1)
    [string]$RecordTo,          # folder it records to
    [string]$RecorderTrace,     # file for its trace output
    [string]$RecordFields,      # its Quelvo.Recorder:KeepFields allow-list
    [string]$RecorderHashKey,   # its Quelvo.Recorder:HashKey (quelvo ADR 0038); unset is a random key
    [switch]$Probe,             # also run the probe handler's requests (recorder/probe.ps1)
    [switch]$NoDatabase         # the app brings its own database: LocalDB is not used and connection strings are left
)
$ErrorActionPreference = "Stop"
$appFolder = if ($AppFolder) { Resolve-Path (Join-Path $PSScriptRoot ".." $AppFolder) } else { Join-Path $PSScriptRoot $App }
$dbFolder = Join-Path $appFolder "db"
$server = "(localdb)\MSSQLLocalDB"

if (-not $NoDatabase) {
    sqllocaldb start MSSQLLocalDB | Out-Null
    $create = if (Test-Path $dbFolder) { "CREATE DATABASE [$Database];" } else { "" }
    sqlcmd -S $server -b -Q "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END; $create"
    if ($LASTEXITCODE -ne 0) { throw "Could not reset the database $Database." }
    foreach ($script in Get-ChildItem $dbFolder -Filter *.sql -ErrorAction SilentlyContinue | Sort-Object Name) {
        sqlcmd -S $server -d $Database -b -I -i $script.FullName
        if ($LASTEXITCODE -ne 0) { throw "$($script.Name) failed." }
    }
}

# The published Web.config has the Release transform applied; point it back at LocalDB.
$configPath = Join-Path $Site "Web.config"
$config = Get-Content $configPath -Raw
if (-not $NoDatabase) { $config = $config -replace '(?i)data source=[^;"&]+', 'data source=(localdb)\MSSQLLocalDB' }
$config = $config -replace '<customErrors[^>]*/>', '<customErrors mode="Off" />'
# This runs over plain HTTP, so a sign-in cookie that demands SSL would never be accepted.
$config = $config -replace 'requireSSL="true"', 'requireSSL="false"'
foreach ($setting in ($Settings | Where-Object { $_ })) {
    $key, $value = $setting.Split('=', 2)
    if ($config -match "<add key=`"$([regex]::Escape($key))`"") {
        $config = $config -replace "<add key=`"$([regex]::Escape($key))`" value=`"[^`"]*`"", "<add key=`"$key`" value=`"$value`""
    } else {
        $config = $config -replace '<appSettings>', "<appSettings>`n    <add key=`"$key`" value=`"$value`" />"
    }
}
Set-Content $configPath $config -Encoding UTF8
if ($RecorderDll) {
    & (Join-Path $PSScriptRoot "recorder\enable-recorder.ps1") -Site $Site -RecorderDll $RecorderDll -RecordTo $RecordTo -TraceLog $RecorderTrace -KeepFields $RecordFields -HashKey $RecorderHashKey
}

$iis = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$Site`"", "/port:$Port", "/systray:false" -PassThru -RedirectStandardOutput "$env:TEMP\iisexpress-$App.log" -WindowStyle Hidden
try {
    $baseUrl = "http://localhost:$Port"
    $up = $false
    foreach ($attempt in 1..30) {
        try { Invoke-WebRequest "$baseUrl/" -UseBasicParsing -TimeoutSec 60 | Out-Null; $up = $true; break }
        catch { if ($_.Exception.Response) { $up = $true; break }; Start-Sleep -Seconds 2 }
    }
    if (-not $up) { throw "IIS Express did not answer on $baseUrl." }
    & (Join-Path $appFolder "smoke.ps1") -BaseUrl $baseUrl
    # A workflow passes one comma-separated string.
    $paths = @($Capture -split "," | Where-Object { $_ })
    if ($paths) { & (Join-Path $PSScriptRoot "save-responses.ps1") -BaseUrl $baseUrl -Paths $paths -OutDir $CaptureTo }
    # Last, so it can wait for the recorder's files before IIS Express is stopped.
    if ($RecorderDll -and $Probe) { & (Join-Path $PSScriptRoot "recorder\probe.ps1") -BaseUrl $baseUrl -RecordTo $RecordTo }
    elseif ($RecorderDll) { & (Join-Path $PSScriptRoot "recorder\wait-recording.ps1") -BaseUrl $baseUrl -RecordTo $RecordTo }
}
finally {
    if (-not $iis.HasExited) { Stop-Process -Id $iis.Id -Force }
    Get-Content "$env:TEMP\iisexpress-$App.log" -Tail 15 -ErrorAction SilentlyContinue
}
