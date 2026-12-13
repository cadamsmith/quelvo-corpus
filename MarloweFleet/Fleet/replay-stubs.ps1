# Runs the fat-controller app with its platform package switched on, which it has never done before: the central
# sign-on, roles, layout and error services, and the SMTP server, are stood in for by Quelvo's side-effect stubs
# (quelvo ADR 0053, 0054). Legacy against legacy: there is no migrated copy of this app.
#   ./replay-stubs.ps1 -Site C:\temp\site -QuelvoCli C:\quelvo\...\quelvo.dll -RecorderDll C:\quelvo\...\Quelvo.Recorder.Web.dll -Out C:\temp\replay
# 1. Record: a copy with Quelvo's recorder switched on, while `quelvo stubs replay-stubs.json` runs, gets the signed-on
#    session in record-session.ps1.
# 2. Replay "same": the recording against two fresh copies with `quelvo replay --stubs`. Both copies are the same app,
#    so the run must be clean, and each copy must have signed on, got its roles and layout from the stubs, reported
#    the failed request to the error service and mailed the digest and the error.
# 3. Replay "changed": copy b gets Fleet:DigestCopyTo set, so its digest mail has a Cc. The run must not be clean, and
#    the digest request must have a meaningful side-effect difference: the stubs see what the app sends.
# Problems are written to problems.txt in -Out rather than thrown, so the workflow can write its summary first.
param(
    [Parameter(Mandatory)][string]$Site,         # the published site, as the build job published it
    [Parameter(Mandatory)][string]$QuelvoCli,    # the built quelvo.dll (src/Quelvo.Cli) (not `dotnet run`: its child process would keep the stub ports)
    [Parameter(Mandatory)][string]$RecorderDll,  # the built Quelvo.Recorder.Web.dll (net48)
    [Parameter(Mandatory)][string]$Out,
    [int]$PortA = 8085,
    [int]$PortB = 8086,
    [int]$PortRecord = 8087
)
$ErrorActionPreference = "Stop"
$database = "MarloweFleet"
$servers = @{ a = "(localdb)\MSSQLLocalDB"; b = "(localdb)\QuelvoCopy"; rec = "(localdb)\MSSQLLocalDB" }
$stubsFile = Join-Path $PSScriptRoot "replay-stubs.json"
$recording = Join-Path $Out "recording"
New-Item -ItemType Directory -Force $Out | Out-Null
$problems = @()

# Two LocalDB instances with the schema and seed data, as in the static-context replay. Run again before replaying,
# because the recorded session writes to the database.
sqllocaldb create QuelvoCopy 2>&1 | Out-Null
foreach ($instance in "MSSQLLocalDB", "QuelvoCopy") { sqllocaldb start $instance | Out-Null }
$copyFiles = Join-Path ([IO.Path]::GetTempPath()) "quelvo-localdb-copy"
New-Item -ItemType Directory -Force $copyFiles | Out-Null
function Reset-Databases {
    foreach ($copy in "a", "b") {
        $server = $servers[$copy]
        $create = if ($copy -eq "a") { "CREATE DATABASE [$database];" } else {
            "CREATE DATABASE [$database] ON (NAME = N'fleet', FILENAME = N'$copyFiles\fleet.mdf') LOG ON (NAME = N'fleet_log', FILENAME = N'$copyFiles\fleet_log.ldf');" }
        sqlcmd -S $server -b -Q "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END; $create"
        if ($LASTEXITCODE -ne 0) { throw "Could not create $database on $server." }
        foreach ($script in Get-ChildItem (Join-Path $PSScriptRoot "db") -Filter *.sql | Sort-Object Name) {
            sqlcmd -S $server -d $database -b -I -i $script.FullName
            if ($LASTEXITCODE -ne 0) { throw "$($script.Name) failed on $server." }
        }
    }
}

# A copy of the published site pointed at its LocalDB instance and at the stubs. The published Web.config has the
# Release transform applied: production platform URLs and SMTP host. The platform stays switched on.
function New-SiteCopy([string]$copy, [hashtable]$settings = @{}) {
    $folder = Join-Path ([IO.Path]::GetTempPath()) "quelvo-fleet-$copy"
    if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
    Copy-Item $Site $folder -Recurse
    Set-SiteConfig $folder $copy $settings
    $folder
}

function Set-SiteConfig([string]$folder, [string]$copy, [hashtable]$settings = @{}) {
    $configPath = Join-Path $folder "Web.config"
    $config = Get-Content $configPath -Raw
    $config = $config -replace '(?i)data source=[^;"&]+', "data source=$($servers[$copy])"
    $config = $config -replace '<customErrors[^>]*/>', '<customErrors mode="Off" />'
    $config = $config -replace 'https://platform\.tidewater\.example/', 'http://localhost:9101/'
    $config = $config -replace '<network [^>]*/>', '<network host="localhost" port="2525" />'
    # ELMAH mails on a background thread when async: the mail could land in the next request's window (quelvo ADR 0053).
    $config = $config -replace '(<errorMail [^>]*)async="true"', '$1async="false"'
    foreach ($key in $settings.Keys) {
        $config = $config -replace "<add key=`"$([regex]::Escape($key))`" value=`"[^`"]*`"", "<add key=`"$key`" value=`"$($settings[$key])`""
    }
    if ($config -notmatch 'http://localhost:9101/roles') { throw "The platform URLs in $configPath were not pointed at the stubs." }
    Set-Content $configPath $config -Encoding UTF8
}

$logs = @{}
function Start-Copy([string]$copy, [string]$folder, [int]$port) {
    $logs[$copy] = "$env:TEMP\iisexpress-fleet-$copy.log"
    $process = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$folder`"", "/port:$port", "/systray:false" `
        -PassThru -RedirectStandardOutput $logs[$copy] -WindowStyle Hidden
    Wait-Copy $copy $process $port
    $process
}

# Signed out, every page redirects to the sign-on server; that redirect is the sign the app is up. It is not followed:
# Invoke-WebRequest throws on a redirect it may not follow, so a plain HttpClient asks.
$noRedirect = [System.Net.Http.HttpClient]::new([System.Net.Http.HttpClientHandler]@{ AllowAutoRedirect = $false })
$noRedirect.Timeout = [TimeSpan]::FromSeconds(60)
function Wait-Copy([string]$copy, $process, [int]$port) {
    foreach ($attempt in 1..30) {
        if ($process.HasExited) { throw "Copy $copy exited with code $($process.ExitCode)." }
        $status = $null
        try { $status = [int]$noRedirect.GetAsync("http://localhost:$port/").GetAwaiter().GetResult().StatusCode }
        catch { Start-Sleep -Seconds 2; continue }
        if ($status -eq 302) { Write-Host "Copy $copy is up on port $port."; return }
        throw "Copy $copy answered $status to a signed-out request, not a redirect to sign on."
    }
    throw "Copy $copy did not answer on port $port."
}

function Test-PortFree([int]$port) {
    -not (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue)
}

$processes = @{}
try {
    # ---- 1. record ----
    Reset-Databases
    $recordSite = New-SiteCopy "rec"
    & (Join-Path $PSScriptRoot "..\..\tools\recorder\enable-recorder.ps1") -Site $recordSite -RecorderDll $RecorderDll -RecordTo $recording `
        -TraceLog (Join-Path $Out "recorder-trace.log") -KeepFields "id" -HashKey "fleet-replay-stubs"

    $stubsLog = Join-Path $Out "stubs-during-recording.txt"
    $stubs = Start-Process dotnet -ArgumentList "`"$QuelvoCli`"", "stubs", "`"$stubsFile`"" -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput $stubsLog -RedirectStandardError (Join-Path $Out "stubs-during-recording.err.txt")
    $deadline = (Get-Date).AddSeconds(60)
    while (-not (Select-String -Path $stubsLog -Pattern "Stubs ready." -SimpleMatch -Quiet -ErrorAction SilentlyContinue)) {
        if ($stubs.HasExited) { throw "quelvo stubs exited with code $($stubs.ExitCode): $(Get-Content (Join-Path $Out 'stubs-during-recording.err.txt') -Raw)" }
        if ((Get-Date) -gt $deadline) { throw "quelvo stubs did not get ready within 60 seconds." }
        Start-Sleep -Milliseconds 500
    }
    try {
        $processes.rec = Start-Copy "rec" $recordSite $PortRecord
        & (Join-Path $PSScriptRoot "record-session.ps1") -BaseUrl "http://localhost:$PortRecord"
        & (Join-Path $PSScriptRoot "..\..\tools\recorder\wait-recording.ps1") -BaseUrl "http://localhost:$PortRecord" -RecordTo $recording
    }
    finally {
        if ($processes.rec -and -not $processes.rec.HasExited) { Stop-Process -Id $processes.rec.Id -Force }
        if (-not $stubs.HasExited) { Stop-Process -Id $stubs.Id -Force }
        $processes.Remove("rec")
    }
    Write-Host "--- quelvo stubs, during recording"
    Get-Content $stubsLog
    if (Select-String -Path $stubsLog -Pattern "UNANSWERED" -SimpleMatch -Quiet) {
        $problems += "record: the app made calls no stub route answered while it was recorded (see stubs-during-recording.txt)"
    }
    $trace = Get-Content (Join-Path $Out "recorder-trace.log") -ErrorAction SilentlyContinue | Where-Object { $_ -match "Quelvo recorder" }
    if ($trace) { $trace; throw "The recorder traced errors." }
    foreach ($port in 9101, 2525) {
        $deadline = (Get-Date).AddSeconds(15)
        while (-not (Test-PortFree $port)) {
            if ((Get-Date) -gt $deadline) { throw "Port $port is still in use after quelvo stubs was stopped." }
            Start-Sleep -Milliseconds 500
        }
    }

    # ---- 2. replay, the same app on both sides ----
    Reset-Databases
    $sites = @{ a = (New-SiteCopy "a"); b = (New-SiteCopy "b") }
    # One copy at a time: two IIS Express starting together on a fresh machine fight over applicationhost.config.
    $processes.a = Start-Copy "a" $sites.a $PortA
    $processes.b = Start-Copy "b" $sites.b $PortB

    $suffix = "Initial Catalog=$database;Integrated Security=True;TrustServerCertificate=True"
    function Invoke-Replay([string]$name) {
        $runOut = Join-Path $Out $name
        New-Item -ItemType Directory -Force $runOut | Out-Null
        dotnet $QuelvoCli replay $recording `
            --legacy "http://localhost:$PortA/" --migrated "http://localhost:$PortB/" `
            --legacy-db "Data Source=$($servers.a);$suffix" --migrated-db "Data Source=$($servers.b);$suffix" `
            --stubs $stubsFile --accept (Join-Path $PSScriptRoot "replay-accept.json") `
            --out (Join-Path $runOut "result.json") 2>&1 | Tee-Object -FilePath (Join-Path $runOut "output.txt") | Out-Host
        $code = $LASTEXITCODE
        Write-Host "quelvo replay ($name) exited with $code."
        if ($code -ne 0 -and $code -ne 3) { throw "The $name replay could not be done (exit $code)." }
        [pscustomobject]@{ Code = $code; Result = (Get-Content (Join-Path $runOut "result.json") -Raw | ConvertFrom-Json) }
    }

    $same = Invoke-Replay "same"
    if ($same.Code -ne 0) { $problems += "same: not clean (exit $($same.Code))" }
    $result = $same.Result
    if ($result.sideEffectsUnmatched -ne 0) { $problems += "same: $($result.sideEffectsUnmatched) stub calls had no route" }
    foreach ($side in "legacy", "migrated") {
        $calls = @($result.sideEffects | Where-Object { $_.target -eq $side })
        $expected = [ordered]@{
            "the ticket was validated at the sign-on stub" = { param($c) $c.stub -eq "http" -and $c.description -like "GET /signon/validate?*" }
            "roles were looked up at the roles stub" = { param($c) $c.stub -eq "http" -and $c.description -eq "GET /roles/applications/FLEET/users/super.one" }
            "the header came from the layout stub" = { param($c) $c.stub -eq "http" -and $c.description -like "GET /layout/header*" }
            "the failed request was reported to the error stub" = { param($c) $c.stub -eq "http" -and $c.description -eq "POST /errorlog/errors" -and $c.compared }
            "the digest was mailed to tech.one" = { param($c) $c.stub -eq "smtp" -and $c.description -like "mail to tech.one@marlowe.example: Overdue work orders*" }
            "ELMAH mailed the error" = { param($c) $c.stub -eq "smtp" -and $c.description -like "mail to fleet-systems@marlowe.example:*" }
        }
        foreach ($what in $expected.Keys) {
            if (-not ($calls | Where-Object { & $expected[$what] $_ })) { $problems += "same, ${side}: expected a call where $what" }
        }

        $order = $result.exchanges | Where-Object { $_.method -eq "GET" -and $_.pathAndQuery -eq "/WorkOrders/Get/1" }
        if ($order.$side.body -notlike '*"CanEdit":true*') { $problems += "same, ${side}: work order 1 is not editable, so the roles did not arrive" }
        $start = $result.exchanges | Where-Object { $_.method -eq "POST" -and $_.pathAndQuery -eq "/WorkOrders/Start" }
        if ($start.$side.body -notlike '*"success":true*') { $problems += "same, ${side}: starting work order 3 was refused" }
    }

    # ---- 3. replay, with one setting changed on copy b ----
    # Writing Web.config restarts each copy's application, so both are waited for again. Copy a is restarted too:
    # .NET Framework's SmtpClient keeps idle connections in a pool, and ELMAH's mailer leaves one to the stub of the
    # last run, which `quelvo replay` has stopped since. Without a restart, copy a's next mail fails on that connection.
    Set-SiteConfig $sites.a "a"
    Set-SiteConfig $sites.b "b" @{ "Fleet:DigestCopyTo" = "depot-office@marlowe.example" }
    Start-Sleep -Seconds 2
    Wait-Copy "a" $processes.a $PortA
    Wait-Copy "b" $processes.b $PortB
    $changed = Invoke-Replay "changed"
    if ($changed.Code -eq 0) { $problems += "changed: clean, but copy b's digest mail has a Cc that copy a's has not" }
    # The Cc changes the mail's recipients, so the two mails are not paired: the digest request has one mail on each
    # side that the other side did not send. Nothing else may differ: both copies must have sent their digest.
    $digest = $changed.Result.exchanges | Where-Object { $_.pathAndQuery -eq "/Reports/EmailOverdueDigest" }
    $meaningful = @($changed.Result.diffs | Where-Object { $_.classification -eq "Meaningful" })
    $legacyOnly = @($meaningful | Where-Object { $_.exchangeId -eq $digest.exchangeId -and $_.field -like "side-effect*" -and $_.legacy -like "*mail to tech.one@marlowe.example: Overdue work orders*" -and $null -eq $_.migrated })
    $migratedOnly = @($meaningful | Where-Object { $_.exchangeId -eq $digest.exchangeId -and $_.field -like "side-effect*" -and $null -eq $_.legacy -and $_.migrated -like "*Cc: depot-office@marlowe.example*" })
    if ($legacyOnly.Count -ne 1 -or $migratedOnly.Count -ne 1 -or $meaningful.Count -ne 2) {
        $problems += "changed: expected exactly the digest mail without the Cc on copy a and with it on copy b, found $($meaningful.Count) meaningful differences"
    }
}
finally {
    foreach ($process in $processes.Values) { if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force } }
    foreach ($copy in $logs.Keys) { Write-Host "--- IIS Express (copy $copy)"; Get-Content $logs[$copy] -Tail 15 -ErrorAction SilentlyContinue }
}

Set-Content (Join-Path $Out "problems.txt") ($problems -join "`n")
if ($problems) { $problems | ForEach-Object { Write-Host "PROBLEM: $_" } } else { Write-Host "Recorded with stubs; the same app replays clean with every expected call; a changed setting shows as a side-effect difference." }
# The workflow fails the job on problems after its summary. A pwsh step ends with the last native exit code, so clear it.
$global:LASTEXITCODE = 0
