# Sends one last request and waits until the recorder has written it, so IIS Express is not stopped while files are
# still being written. The recorder writes each file after the response has gone.
param(
    [Parameter(Mandatory)][string]$BaseUrl,
    [Parameter(Mandatory)][string]$RecordTo
)
$ErrorActionPreference = "Stop"

Invoke-WebRequest "$BaseUrl/quelvo-recording-marker" -UseBasicParsing -SkipHttpErrorCheck | Out-Null
$deadline = (Get-Date).AddSeconds(30)
while (-not (Select-String -Path (Join-Path $RecordTo "*.json") -Pattern 'quelvo-recording-marker' -SimpleMatch -Quiet -ErrorAction SilentlyContinue)) {
    if ((Get-Date) -gt $deadline) { throw "FAILED: the recorder wrote no file for the last request within 30 seconds." }
    Start-Sleep -Milliseconds 250
}
Start-Sleep -Seconds 2
Write-Host "Recording complete: $((Get-ChildItem $RecordTo -Filter *.json).Count) files."
