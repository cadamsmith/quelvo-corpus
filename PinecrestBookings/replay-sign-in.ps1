# Replays the recorded, signed-in smoke session of the static-context app against two copies of the legacy app with
# `quelvo replay --sign-in` (quelvo ADR 0038), each copy on its own LocalDB instance with the seed data loaded.
#   ./replay-sign-in.ps1 -Recording C:\temp\recording -Site C:\temp\site -Quelvo C:\quelvo\src\Quelvo.Cli -Out C:\temp\replay
# Two runs:
#   recorded  the whole recording: its own login POST is filled in with the seed account.
#   scripted  the recording from just after the login POST, as if recording had started signed in: replay has to
#             sign in on each target before the first signed-in request.
# Both copies are the same app, so any meaningful difference is replay's own noise. Each run must be clean, with two
# successful sign-ins of its kind, and the calendar page must be the signed-in page on both copies. Problems are
# written to problems.txt in -Out rather than thrown, so the workflow can write its summary first.
param(
    [Parameter(Mandatory)][string]$Recording,
    [Parameter(Mandatory)][string]$Site,      # the published site, as the build job published it
    [Parameter(Mandatory)][string]$Quelvo,    # quelvo's src/Quelvo.Cli project folder
    [Parameter(Mandatory)][string]$Out,
    [int]$PortA = 8085,
    [int]$PortB = 8086
)
$ErrorActionPreference = "Stop"
$database = "PinecrestBookings"
$servers = @{ a = "(localdb)\MSSQLLocalDB"; b = "(localdb)\QuelvoCopy" }
if (-not $env:QUELVO_HASH_KEY) { throw "QUELVO_HASH_KEY must be the hash key the recording was made with." }
# The seed account's password, as smoke.ps1 sends it. It exists only in this invented app's seed script.
$env:PINECREST_PASSWORD = "pinecrest-local"

# Two LocalDB instances with the schema and seed data. Every instance puts new database files in the user profile, so
# the second one gets its files in a folder of its own (error 5170 otherwise).
sqllocaldb create QuelvoCopy 2>&1 | Out-Null
foreach ($instance in "MSSQLLocalDB", "QuelvoCopy") { sqllocaldb start $instance | Out-Null }
$copyFiles = Join-Path ([IO.Path]::GetTempPath()) "quelvo-localdb-copy"
New-Item -ItemType Directory -Force $copyFiles | Out-Null
foreach ($copy in "a", "b") {
    $server = $servers[$copy]
    $create = if ($copy -eq "a") { "CREATE DATABASE [$database];" } else {
        "CREATE DATABASE [$database] ON (NAME = N'pinecrest', FILENAME = N'$copyFiles\pinecrest.mdf') LOG ON (NAME = N'pinecrest_log', FILENAME = N'$copyFiles\pinecrest_log.ldf');" }
    sqlcmd -S $server -b -Q "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END; $create"
    if ($LASTEXITCODE -ne 0) { throw "Could not create $database on $server." }
    foreach ($script in Get-ChildItem (Join-Path $PSScriptRoot "db") -Filter *.sql | Sort-Object Name) {
        sqlcmd -S $server -d $database -b -I -i $script.FullName
        if ($LASTEXITCODE -ne 0) { throw "$($script.Name) failed on $server." }
    }
}

# Two copies of the published site, as run-smoke.ps1 prepares one, each pointed at its own instance.
$sites = @{}
foreach ($copy in "a", "b") {
    $folder = Join-Path ([IO.Path]::GetTempPath()) "quelvo-pinecrest-$copy"
    if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
    Copy-Item $Site $folder -Recurse
    $configPath = Join-Path $folder "Web.config"
    $config = Get-Content $configPath -Raw
    $config = $config -replace '(?i)data source=[^;"&]+', "data source=$($servers[$copy])"
    $config = $config -replace '<customErrors[^>]*/>', '<customErrors mode="Off" />'
    # Plain HTTP: a sign-in cookie that demands SSL would never come back.
    $config = $config -replace 'requireSSL="true"', 'requireSSL="false"'
    Set-Content $configPath $config -Encoding UTF8
    $sites[$copy] = $folder
}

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

$logs = @{ a = "$env:TEMP\iisexpress-copy-a.log"; b = "$env:TEMP\iisexpress-copy-b.log" }
$ports = @{ a = $PortA; b = $PortB }
$processes = @{}
$problems = @()
try {
    # One copy at a time: on a fresh machine each IIS Express writes the shared applicationhost.config on its first
    # start, and two starting together fail with "the file is being used by another process".
    foreach ($copy in "a", "b") {
        $processes[$copy] = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$($sites[$copy])`"", "/port:$($ports[$copy])", "/systray:false" `
            -PassThru -RedirectStandardOutput $logs[$copy] -WindowStyle Hidden
        $url = "http://localhost:$($ports[$copy])"
        $up = $false
        foreach ($attempt in 1..30) {
            if ($processes[$copy].HasExited) { throw "Copy $copy exited with code $($processes[$copy].ExitCode)." }
            try {
                $ping = Invoke-WebRequest "$url/Home/Ping" -UseBasicParsing -TimeoutSec 60
                if ($ping.Content -notlike "ok rooms=4*") { throw "Copy $copy does not reach its seeded database: $($ping.Content)" }
                $up = $true; break
            }
            catch [System.Net.Http.HttpRequestException] { Start-Sleep -Seconds 2 }
        }
        if (-not $up) { throw "Copy $copy did not answer on $url." }
        Write-Host "Copy $copy is up on $url."
    }

    $suffix = "Initial Catalog=$database;Integrated Security=True;TrustServerCertificate=True"
    foreach ($run in @(@{ Name = "recorded"; Recording = $Recording; Recorded = $true }, @{ Name = "scripted"; Recording = $trimmed; Recorded = $false })) {
        $runOut = Join-Path $Out $run.Name
        New-Item -ItemType Directory -Force $runOut | Out-Null
        dotnet run --project $Quelvo -c Release --no-build -- replay $run.Recording `
            --legacy "http://localhost:$PortA/" --migrated "http://localhost:$PortB/" `
            --legacy-db "Data Source=$($servers.a);$suffix" --migrated-db "Data Source=$($servers.b);$suffix" `
            --sign-in (Join-Path $PSScriptRoot "replay-sign-in.json") `
            --out (Join-Path $runOut "result.json") 2>&1 | Tee-Object -FilePath (Join-Path $runOut "output.txt")
        $code = $LASTEXITCODE
        Write-Host "quelvo replay ($($run.Name)) exited with $code."
        if ($code -ne 0 -and $code -ne 3) { throw "The $($run.Name) replay could not be done (exit $code)." }
        if ($code -ne 0) { $problems += "$($run.Name): not clean (exit $code)" }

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
    foreach ($copy in $processes.Keys) { Write-Host "--- IIS Express (copy $copy)"; Get-Content $logs[$copy] -Tail 15 -ErrorAction SilentlyContinue }
}

Set-Content (Join-Path $Out "problems.txt") ($problems -join "`n")
if ($problems) { $problems | ForEach-Object { Write-Host "PROBLEM: $_" } } else { Write-Host "Both sign-in replays are clean and signed in on both copies." }
# The workflow fails the job on problems after its summary. A pwsh step ends with the last native exit code, so clear it.
$global:LASTEXITCODE = 0
