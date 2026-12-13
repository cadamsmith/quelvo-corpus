# The signed-in session recorded for the stubs replay (replay-stubs.ps1), against a copy of the app with the platform
# switched on and its services stood in for by `quelvo stubs replay-stubs.json`. It signs on with a ticket, as the
# browser would after the central sign-on page, then uses actions that need a role, mails the overdue digest and
# makes one request fail. No action that writes Session is used: a new ASP.NET session would give later requests
# another session key, and replay another cookie jar without the sign-in cookie (quelvo ADR 0030).
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\..\tools\smoke-common.ps1"

$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
function Send([string]$method, [string]$path, $body = $null) {
    $arguments = @{ Uri = "$BaseUrl$path"; Method = $method; WebSession = $session; UseBasicParsing = $true; SkipHttpErrorCheck = $true }
    if ($body) { $arguments.Body = $body }
    Invoke-WebRequest @arguments -ErrorAction SilentlyContinue
}

# The redirect back to the page without the ticket is followed (Invoke-WebRequest throws on one it may not follow),
# so this records two requests: the ticket and the home page.
$homePage = Send GET "/?ticket=ST-quelvo-replay-1"
$cookies = $session.Cookies.GetCookies([Uri]$BaseUrl)
Assert-True ($null -ne $cookies[".TWAUTH"]) "the ticket is validated at the stand-in sign-on server, which sets the forms authentication cookie"
Assert-True ($homePage.StatusCode -eq 200 -and $homePage.BaseResponse.RequestMessage.RequestUri.Query -eq "") "the redirect leads to the home page without the ticket, got $($homePage.StatusCode)"
Assert-True ($homePage.Content -like "*tw-header-stub*") "the shared header comes from the stand-in layout service"
Assert-True ($homePage.Content -like "*Supervisor One (stub)*") "the display name comes from the stand-in roles service"

$counts = (Send GET "/Home/DashboardCounts").Content | ConvertFrom-Json
Assert-True ($counts.success) "dashboard counts answer for a signed-on user"
$vehicles = (Send GET "/Vehicles/List").Content | ConvertFrom-Json
Assert-True ($vehicles.data.Count -eq 5) "five vehicles that are not retired, got $($vehicles.data.Count)"

$order = (Send GET "/WorkOrders/Get/1").Content | ConvertFrom-Json
Assert-True ($order.data.CanEdit -eq $true) "the supervisor role from the roles service allows editing"

$started = (Send POST "/WorkOrders/Start" @{ id = 3 }).Content | ConvertFrom-Json
Assert-True ($started.success -eq $true) "the inline role check lets a supervisor start a work order"

$digest = (Send POST "/Reports/EmailOverdueDigest").Content | ConvertFrom-Json
Assert-True ($digest.success -and $digest.sent -eq 1) "the overdue digest is mailed to one technician, got sent=$($digest.sent) failed=$($digest.failed)"

# No id: MVC cannot bind the action's int parameter and throws, so ELMAH mails the error and the platform reports it.
$failed = Send GET "/WorkOrders/Get"
Assert-True ($failed.StatusCode -eq 500) "a request without an id fails with 500, got $($failed.StatusCode)"

Complete-Smoke "Fat-controller app, signed-on session for the stubs replay"
