# Sends the probe handler's requests (QuelvoProbe.ashx), then waits until the recorder has written them all.
# The recorder writes each file after the response has gone, so IIS Express must not be stopped before this returns.
param(
    [Parameter(Mandatory)][string]$BaseUrl,
    [Parameter(Mandatory)][string]$RecordTo
)
. "$PSScriptRoot\..\smoke-common.ps1"

# The handler keeps cookies, so after mode=session every request carries the session cookie.
$client = [System.Net.Http.HttpClient]::new()
$json = '{"probe":"json body","n":1}'

function Send([string]$method, [string]$mode, [string]$body = $null, [bool]$chunked = $false) {
    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), "$BaseUrl/QuelvoProbe.ashx?mode=$mode")
    if ($null -ne $body) {
        $request.Content = [System.Net.Http.StringContent]::new($body, [System.Text.Encoding]::UTF8, "application/json")
        if ($chunked) { $request.Headers.TransferEncodingChunked = $true }
    }
    $response = $client.SendAsync($request).GetAwaiter().GetResult()
    $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    if (-not $response.IsSuccessStatusCode) { throw "FAILED: $method $mode returned $([int]$response.StatusCode): $text" }
    $text
}

Assert-True ((Send POST echo $json) -eq "echo:$json") "probe echoes a JSON body with Content-Length"
Assert-True ((Send POST "echo&case=chunked" $json $true) -eq "echo:$json") "probe echoes a chunked JSON body"
Assert-True ((Send POST read-keep $json) -eq "read-keep:$json") "probe reads a body without disposing the stream"
Assert-True ((Send POST ignore $json) -eq "ignored") "probe ignores a body"
Assert-True ((Send POST "ignore&case=chunked" $json $true) -eq "ignored") "probe ignores a chunked body"
Assert-True ((Send POST buffered $json) -eq "buffered:$json") "probe reads a body with GetBufferedInputStream"
# Large enough that IIS cannot have preloaded it whole before the app runs.
$bigJson = '{"pad":"' + ('x' * 256KB) + '"}'
Assert-True ((Send POST "echo&case=chunked-large" $bigJson $true) -eq "echo:$bigJson") "probe echoes a 256 KiB chunked JSON body"
Assert-True ((Send POST "ignore&case=chunked-large" $bigJson $true) -eq "ignored") "probe ignores a 256 KiB chunked body"
Assert-True ((Send POST bufferless $json) -eq "bufferless:$json") "probe reads a body with GetBufferlessInputStream"
$file = (Get-Content (Join-Path $PSScriptRoot "QuelvoProbe.txt") -Raw)
Assert-True ((Send GET transmit) -eq $file) "TransmitFile sends the probe file"
Assert-True ((Send GET writefile) -eq $file) "WriteFile sends the probe file"
Assert-True ((Send GET headers) -eq "headers") "probe sets repeated headers"
Assert-True ((Send GET flush) -eq "first|second") "probe flushes mid-response"
Assert-True ((Send GET large).Length -eq 2MB) "probe sends 2 MiB"
# Planted secrets and personal data (quelvo ADR 0023). check-recordings.cs fails if any of them reaches a file.
$fields = [System.Collections.Generic.Dictionary[string,string]]::new()
$fields.Add("Quantity", "2")
$fields.Add("Notes", "PROBE-NOTE-1")
$fields.Add("Password", "PROBE-PASSWORD-1")
$fields.Add("__RequestVerificationToken", "PROBE-CSRF-1")
$fields.Add("contact", "probe-person@example.invalid")
$form = [System.Net.Http.FormUrlEncodedContent]::new($fields)
$formResponse = $client.PostAsync("$BaseUrl/QuelvoProbe.ashx?mode=form", $form).GetAwaiter().GetResult()
Assert-True ($formResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult() -eq "form:5:2") "probe reads a form post through Request.Form"
$secretJson = '{"probe":"secrets","password":"PROBE-PASSWORD-2","apiToken":"PROBE-TOKEN-1","contact":"probe-person@example.invalid","note":"PROBE-NOTE-2"}'
Assert-True ((Send POST "ignore&case=secrets" $secretJson) -eq "ignored") "probe ignores a JSON body with secrets"
Assert-True ((Send GET token).Contains("PROBE-ACCESS-1")) "probe returns a token"
Assert-True ((Send GET session) -eq "session") "probe starts a session"
# The last request carries a custom input header, which the recorder must redact and list (it keeps only listed headers).
$marker = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get, "$BaseUrl/QuelvoProbe.ashx?mode=marker&secret=PROBE-QUERY-1")
$marker.Headers.Add("X-Probe-Depot", "PROBE-HEADER-1")
$client.SendAsync($marker).GetAwaiter().GetResult() | Out-Null

# Wait for the last request's file, then for writes in flight to finish.
$deadline = (Get-Date).AddSeconds(30)
while (-not (Select-String -Path (Join-Path $RecordTo "*.json") -Pattern 'mode=marker' -SimpleMatch -Quiet -ErrorAction SilentlyContinue)) {
    if ((Get-Date) -gt $deadline) { throw "FAILED: the recorder wrote no file for the last request within 30 seconds." }
    Start-Sleep -Milliseconds 250
}
Start-Sleep -Seconds 2
Complete-Smoke "Recorder probe"
