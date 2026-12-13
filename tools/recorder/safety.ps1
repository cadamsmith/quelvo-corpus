# Checks Quelvo's recorder safety settings under IIS Express and measures its overhead (quelvo ADR 0143, 0144).
# Runs on a published site that enable-recorder.ps1 has already switched on, after run-smoke.ps1 has stopped it.
# Each part restarts IIS Express with its own Web.config, recording folder and trace log; Web.config is restored at the end.
#   ./safety.ps1 -Site C:\temp\site -WorkDir C:\temp\safety
param(
    [Parameter(Mandatory)][string]$Site,
    [Parameter(Mandatory)][string]$WorkDir,
    [int]$Port = 8086,
    [int]$Rounds = 3,           # overhead: rounds of (without the module, with it), alternated
    [int]$Requests = 100        # overhead: timed requests per kind per round, after a warm-up
)
. "$PSScriptRoot\..\smoke-common.ps1"

$baseUrl = "http://localhost:$Port"
$configPath = Join-Path $Site "Web.config"
$original = Get-Content $configPath -Raw
$offFile = Join-Path $Site "App_Data\quelvo-recorder.off"
New-Item -ItemType Directory -Force $WorkDir, (Split-Path $offFile) | Out-Null
$client = [System.Net.Http.HttpClient]::new()
$script:iis = $null

# Rewrites Web.config from the recorder-enabled original: the recording folder, the trace log, extra appSettings,
# and whether the module is registered at all.
function Set-Config([string]$name, [hashtable]$settings = @{}, [bool]$module = $true) {
    [xml]$config = $original
    $appSettings = $config.DocumentElement.SelectSingleNode("appSettings")
    $settings["Quelvo.Recorder:Directory"] = Join-Path $WorkDir "recording-$name"
    foreach ($key in $settings.Keys) {
        $existing = $appSettings.SelectSingleNode("add[@key='$key']")
        if (-not $existing) { $existing = $appSettings.AppendChild($config.CreateElement("add")); $existing.SetAttribute("key", $key) }
        $existing.SetAttribute("value", $settings[$key])
    }
    $config.SelectSingleNode("//system.diagnostics/trace/listeners/add[@name='QuelvoRecorderTrace']").SetAttribute("initializeData", (Join-Path $WorkDir "trace-$name.log"))
    if (-not $module) {
        $entry = $config.SelectSingleNode("//system.webServer/modules/add[@name='QuelvoRecorder']")
        $entry.ParentNode.RemoveChild($entry) | Out-Null
    }
    New-Item -ItemType Directory -Force $settings["Quelvo.Recorder:Directory"] | Out-Null
    $config.Save($configPath)
}

function Start-Site([string]$name) {
    $script:iis = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$Site`"", "/port:$Port", "/systray:false" -PassThru -RedirectStandardOutput (Join-Path $WorkDir "iisexpress-$name.log") -WindowStyle Hidden
    foreach ($attempt in 1..30) {
        try { if ((Send GET "$baseUrl/QuelvoProbe.ashx?mode=ok&case=up-$name").Status -eq 200) { return } } catch { }
        Start-Sleep -Seconds 2
    }
    throw "FAILED: IIS Express did not answer on $baseUrl ($name)."
}

function Stop-Site {
    if ($script:iis -and -not $script:iis.HasExited) { Stop-Process -Id $script:iis.Id -Force; $script:iis.WaitForExit() }
    $script:iis = $null
}

function Send([string]$method, [string]$url, [string]$json = $null) {
    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), $url)
    if ($null -ne $json) { $request.Content = [System.Net.Http.StringContent]::new($json, [System.Text.Encoding]::UTF8, "application/json") }
    $response = $client.SendAsync($request).GetAwaiter().GetResult()
    $body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    [pscustomobject]@{ Status = [int]$response.StatusCode; Body = $body }
}

function Recorded([string]$name, [string]$text) {
    @(Select-String -Path (Join-Path $WorkDir "recording-$name\*.json") -Pattern $text -SimpleMatch -List -ErrorAction SilentlyContinue).Count
}

function Wait-Recorded([string]$name, [string]$text) {
    $deadline = (Get-Date).AddSeconds(30)
    while ((Recorded $name $text) -eq 0) {
        if ((Get-Date) -gt $deadline) { throw "FAILED: nothing containing '$text' was recorded within 30 seconds ($name)." }
        Start-Sleep -Milliseconds 250
    }
}

function Trace-Lines([string]$name) {
    @(Get-Content (Join-Path $WorkDir "trace-$name.log") -ErrorAction SilentlyContinue | Where-Object { $_ -match "Quelvo recorder" })
}

$results = [ordered]@{}
try {
    # 1. The off file stops recording without a restart, the app keeps serving, and deleting it resumes recording.
    Set-Config "offfile"
    Start-Site "offfile"
    Assert-True ((Send GET "$baseUrl/QuelvoProbe.ashx?mode=ok&case=before-off").Status -eq 200) "off file: a request before it is served"
    Wait-Recorded "offfile" "case=before-off"
    Set-Content $offFile ""
    Start-Sleep -Seconds 3   # longer than the recorder's 2-second check
    foreach ($i in 1..20) {
        Assert-True ((Send GET "$baseUrl/QuelvoProbe.ashx?mode=ok&case=while-off-$i").Body -eq "ok") "off file: request $i is served while it exists"
    }
    Assert-True ((Send POST "$baseUrl/QuelvoProbe.ashx?mode=echo&case=while-off-post" '{"n":1}').Body -eq 'echo:{"n":1}') "off file: a JSON post is served while it exists"
    Remove-Item $offFile
    Start-Sleep -Seconds 3
    Assert-True ((Send GET "$baseUrl/QuelvoProbe.ashx?mode=ok&case=after-off").Status -eq 200) "off file: a request after it is deleted is served"
    Wait-Recorded "offfile" "case=after-off"
    Start-Sleep -Seconds 2
    Assert-True ((Recorded "offfile" "case=while-off") -eq 0) "off file: nothing was recorded while it existed"
    Assert-True ((Trace-Lines "offfile").Count -eq 0) "off file: the recorder traced no errors"
    Stop-Site

    # 2. A setting the recorder cannot apply switches recording off; the app keeps serving.
    Set-Config "badsetting" @{ "Quelvo.Recorder:SampleRate" = "half" }
    Start-Site "badsetting"
    foreach ($i in 1..10) {
        Assert-True ((Send GET "$baseUrl/QuelvoProbe.ashx?mode=ok&case=bad-$i").Body -eq "ok") "bad setting: request $i is served"
    }
    Assert-True ((Send GET "$baseUrl/Vehicles/List").Status -eq 200) "bad setting: the app's own JSON action is served"
    Start-Sleep -Seconds 2
    Assert-True (@(Get-ChildItem (Join-Path $WorkDir "recording-badsetting") -Filter *.json).Count -eq 0) "bad setting: nothing was recorded"
    Assert-True (@(Trace-Lines "badsetting" | Where-Object { $_ -match "settings not applied, recording is off" }).Count -ge 1) "bad setting: the recorder traced why it is off"
    Stop-Site

    # 3. A recording folder that cannot be created: the app keeps serving and nothing is written.
    $blocker = Join-Path $WorkDir "not-a-folder"
    Set-Content $blocker "a file where the recording folder should be"
    Set-Config "badfolder"
    [xml]$config = Get-Content $configPath -Raw
    $config.DocumentElement.SelectSingleNode("appSettings/add[@key='Quelvo.Recorder:Directory']").SetAttribute("value", (Join-Path $blocker "recording"))
    $config.Save($configPath)
    Start-Site "badfolder"
    foreach ($i in 1..10) {
        Assert-True ((Send GET "$baseUrl/QuelvoProbe.ashx?mode=ok&case=folder-$i").Body -eq "ok") "bad folder: request $i is served"
    }
    Assert-True ((Send POST "$baseUrl/QuelvoProbe.ashx?mode=echo&case=folder-post" '{"n":2}').Body -eq 'echo:{"n":2}') "bad folder: a JSON post is served"
    Assert-True (@(Trace-Lines "badfolder").Count -ge 1) "bad folder: the recorder traced the failure"
    Stop-Site

    # 4. Overhead: the same requests with the module and without it, rounds alternated, on the same runner.
    $kinds = [ordered]@{
        "GET probe, 2 bytes"           = @{ Method = "GET"; Url = "$baseUrl/QuelvoProbe.ashx?mode=ok&case=timing" }
        "GET JSON, vehicles from LocalDB" = @{ Method = "GET"; Url = "$baseUrl/Vehicles/List" }
        "POST JSON echo, 28 bytes"     = @{ Method = "POST"; Url = "$baseUrl/QuelvoProbe.ashx?mode=echo&case=timing"; Json = '{"probe":"json body","n":1}' }
        "GET probe, 2 MiB"             = @{ Method = "GET"; Url = "$baseUrl/QuelvoProbe.ashx?mode=large&case=timing" }
    }
    $samples = @{}
    foreach ($round in 1..$Rounds) {
        foreach ($mode in "without", "with") {
            $name = "overhead-$mode-$round"
            Set-Config $name @{} ($mode -eq "with")
            Start-Site $name
            foreach ($kind in $kinds.Keys) {
                $k = $kinds[$kind]
                foreach ($i in 1..20) { Send $k.Method $k.Url $k.Json | Out-Null }   # warm-up, not timed
                $key = "$kind|$mode"
                if (-not $samples[$key]) { $samples[$key] = [System.Collections.Generic.List[double]]::new() }
                foreach ($i in 1..$Requests) {
                    $watch = [System.Diagnostics.Stopwatch]::StartNew()
                    $response = Send $k.Method $k.Url $k.Json
                    $watch.Stop()
                    if ($response.Status -ne 200) { throw "FAILED: $kind returned $($response.Status) ($mode the recorder)." }
                    $samples[$key].Add($watch.Elapsed.TotalMilliseconds)
                }
            }
            if ($mode -eq "with") {
                Start-Sleep -Seconds 2
                Assert-True ((Trace-Lines $name).Count -eq 0) "overhead round $round`: the recorder traced no errors"
            }
            Stop-Site
        }
    }

    function Percentile($values, [double]$p) {
        $sorted = @($values | Sort-Object)
        $sorted[[math]::Min($sorted.Count - 1, [math]::Floor($p * $sorted.Count))]
    }
    $rows = @()
    foreach ($kind in $kinds.Keys) {
        $without = $samples["$kind|without"]; $with = $samples["$kind|with"]
        $row = [ordered]@{
            kind = $kind
            requests = $with.Count
            withoutMedianMs = [math]::Round((Percentile $without 0.5), 2)
            withMedianMs = [math]::Round((Percentile $with 0.5), 2)
            withoutP90Ms = [math]::Round((Percentile $without 0.9), 2)
            withP90Ms = [math]::Round((Percentile $with 0.9), 2)
        }
        $row.medianDifferenceMs = [math]::Round($row.withMedianMs - $row.withoutMedianMs, 2)
        $rows += [pscustomobject]$row
    }
    $results.overhead = $rows
    $results.rounds = $Rounds
    $results.requestsPerKindPerRound = $Requests
    $results | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $WorkDir "overhead.json")

    $table = @("| Request | Timed per side | Median without | Median with | Difference | p90 without | p90 with |", "|---|---|---|---|---|---|---|")
    foreach ($r in $rows) {
        $table += "| $($r.kind) | $($r.requests) | $($r.withoutMedianMs) ms | $($r.withMedianMs) ms | $($r.medianDifferenceMs) ms | $($r.withoutP90Ms) ms | $($r.withP90Ms) ms |"
    }
    $summary = @("### Recorder overhead (IIS Express, one hosted runner, sequential requests)", "", "$Rounds rounds alternated; each side restarted IIS Express and warmed up first.", "") + $table
    $summary | ForEach-Object { Write-Host $_ }
    if ($env:GITHUB_STEP_SUMMARY) { $summary | Add-Content $env:GITHUB_STEP_SUMMARY }
}
finally {
    Stop-Site
    Remove-Item $offFile -ErrorAction SilentlyContinue
    Set-Content $configPath $original -NoNewline
}
Complete-Smoke "Recorder safety"
