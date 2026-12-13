# Requests against a running copy of Bonobo Git Server, on its SQLite database, which the app creates on its first
# start with the default administrator (admin, password admin, as upstream's readme documents).
# Nothing here needs git.exe, which was not imported (UPSTREAM.md): no clone, push or pull.
# The users, team and repository it creates get new GUIDs, so it never requests a page by their id: replay could not
# find them on a fresh copy.
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\..\tools\smoke-common.ps1"

# A response without following its redirect, with the session's cookies. Invoke-WebRequest throws on a redirect it may
# not follow, so a plain HttpClient asks, as MarloweFleet's replay-stubs.ps1 does.
function Get-Unfollowed([string]$url, $session = $null) {
    $cookies = if ($session) { $session.Cookies } else { [System.Net.CookieContainer]::new() }
    $client = [System.Net.Http.HttpClient]::new([System.Net.Http.HttpClientHandler]@{ AllowAutoRedirect = $false; CookieContainer = $cookies })
    try {
        $response = $client.GetAsync($url).GetAwaiter().GetResult()
        [pscustomobject]@{ StatusCode = [int]$response.StatusCode; Content = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
    }
    finally { $client.Dispose() }
}

function Get-Status([string]$url, $session = $null) { (Get-Unfollowed $url $session).StatusCode }

# Posts a form of the page at $path, its hidden fields with these values over them; returns the page it ends on.
function Submit-Form([string]$path, [hashtable]$values, $session) {
    $form = Get-HiddenFields (Get-Page "$BaseUrl$path" $session).Content
    foreach ($key in $values.Keys) { $form[$key] = $values[$key] }
    Invoke-WebRequest -Uri "$BaseUrl$path" -Method Post -Body $form -WebSession $session -UseBasicParsing
}

$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession

# Anonymous: everything but the sign-in page sends you there. The first request also starts the app (its database is
# created then), so when it fails, the error page's text says why: customErrors is off here.
$first = Get-Unfollowed "$BaseUrl/"
if ($first.StatusCode -ne 302) {
    $text = [regex]::Replace([System.Net.WebUtility]::HtmlDecode(($first.Content -replace '(?s)<(script|style)[^>]*>.*?</\1>', '')), '<[^>]+>', ' ')
    Write-Host (($text -replace '\s+', ' ').Trim() | ForEach-Object { $_.Substring(0, [Math]::Min(3000, $_.Length)) })
}
Assert-True ($first.StatusCode -eq 302) "an anonymous request for the home page is redirected"
$logOn = Get-Page "$BaseUrl/Home/LogOn" $session
Assert-True ($logOn.Content -like '*name="Username"*' -and $logOn.Content -like '*name="Password"*') "the sign-in page has the user name and password fields"
Assert-True ((Get-HiddenFields $logOn.Content).ContainsKey("__RequestVerificationToken")) "the sign-in form carries an anti-forgery token"
Assert-True ((Get-Status "$BaseUrl/Repository/Index") -eq 302) "an anonymous request for the repositories is redirected"

# Sign in. Once only: replay fills each recorded sign-in with the account's password (replay-sign-in.json).
$signedIn = Submit-Form "/Home/LogOn" @{ Username = "admin"; Password = "admin"; RememberMe = "false" } $session
Assert-True ($signedIn.Content -like "*/Home/LogOff*") "signing in as admin works: the page offers to log off"

# The admin's pages.
foreach ($path in "/Repository/Index", "/Account/Index", "/Team/Index", "/Settings/Index", "/Home/About", "/Account/Create", "/Team/Create", "/Repository/Create") {
    Assert-True ((Get-Status "$BaseUrl$path" $session) -eq 200) "$path answers 200 signed in"
}
$users = (Get-Page "$BaseUrl/Account/Index" $session).Content
Assert-True ($users -like "*admin*") "the users page lists admin"

# A user, a team and a repository.
$created = Submit-Form "/Account/Create" @{ Username = "smoke"; Name = "Smoke"; Surname = "Test"; Email = "smoke@example.invalid"
    Password = "smoke-pass"; ConfirmPassword = "smoke-pass" } $session
Assert-True ($created.Content -like "*smoke@example.invalid*") "creating a user lists it"
$teams = Submit-Form "/Team/Create" @{ Name = "SmokeTeam"; Description = "Made by the smoke test" } $session
Assert-True ($teams.Content -like "*SmokeTeam*") "creating a team lists it"
$repositories = Submit-Form "/Repository/Create" @{ Name = "smoke-repo"; Description = "Made by the smoke test"; AllowAnonymous = "false" } $session
Assert-True ($repositories.Content -like "*smoke-repo*") "creating a repository lists it"
$again = Submit-Form "/Repository/Create" @{ Name = "smoke-repo"; Description = "A second time" } $session
Assert-True ($again.Content -like '*name="Name"*') "creating it again is refused and stays on the form"

# Validation, and a page that is not there.
$invalid = Submit-Form "/Account/Create" @{ Username = ""; Password = "a"; ConfirmPassword = "b" } $session
Assert-True ($invalid.Content -like '*name="ConfirmPassword"*') "an invalid user is refused and stays on the form"
# Kept in the session for replay to compare; Bonobo's own error handling decides its answer (200 on legacy).
Write-Host "an unknown path answers $(Get-Status "$BaseUrl/Nothing/Here" $session)"

# Log off: back to anonymous.
Get-Page "$BaseUrl/Home/LogOff" $session | Out-Null
Assert-True ((Get-Status "$BaseUrl/Repository/Index" $session) -eq 302) "after logging off the repositories redirect again"

Complete-Smoke "Bonobo Git Server"
