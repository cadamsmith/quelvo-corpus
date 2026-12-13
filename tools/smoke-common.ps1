# Helpers shared by each app's smoke.ps1. Dot-source it:  . "$PSScriptRoot\..\tools\smoke-common.ps1"
$ErrorActionPreference = "Stop"
$script:Checks = 0

function Assert-True([bool]$condition, [string]$what) {
    if (-not $condition) { throw "FAILED: $what" }
    $script:Checks++
    Write-Host "ok   $what"
}

function Get-Page([string]$url, $session = $null, $headers = @{}) {
    $arguments = @{ Uri = $url; Headers = $headers; UseBasicParsing = $true; MaximumRedirection = 5 }
    if ($session) { $arguments.WebSession = $session }
    Invoke-WebRequest @arguments
}

# Every hidden input on a page, as a name -> value table. Used to post ASP.NET forms back.
function Get-HiddenFields([string]$html) {
    $fields = @{}
    foreach ($match in [regex]::Matches($html, '<input[^>]*type="hidden"[^>]*>')) {
        $name = [regex]::Match($match.Value, 'name="([^"]*)"').Groups[1].Value
        $value = [regex]::Match($match.Value, 'value="([^"]*)"').Groups[1].Value
        if ($name) { $fields[$name] = [System.Net.WebUtility]::HtmlDecode($value) }
    }
    $fields
}

function Complete-Smoke([string]$app) {
    Write-Host "$app smoke test passed: $script:Checks checks."
}
