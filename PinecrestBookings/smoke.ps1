# Requests against a running copy of the static-context app with the seed data loaded.
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\tools\smoke-common.ps1"

$ping = Get-Page "$BaseUrl/Home/Ping"
Assert-True ($ping.Content -like "ok rooms=4*") "anonymous ping reaches the database: $($ping.Content)"

$loginPage = Get-Page "$BaseUrl/calendar/2030-03-06" -session ($session = New-Object Microsoft.PowerShell.Commands.WebRequestSession)
Assert-True ($loginPage.Content -like "*Sign in*") "an anonymous request is sent to the sign-in page"

$form = Get-HiddenFields $loginPage.Content
Assert-True ($form.ContainsKey("__RequestVerificationToken")) "the sign-in form carries an anti-forgery token"
$form["UserName"] = "frontdesk"
$form["Password"] = "pinecrest-local"
$form["RememberMe"] = "false"
$calendar = Invoke-WebRequest -Uri "$BaseUrl/Account/Login" -Method Post -Body $form -WebSession $session -UseBasicParsing
Assert-True ($calendar.Content -like "*Front Desk (Staff)*") "signing in with the seed account works and shows the role"

$calendar = Get-Page "$BaseUrl/calendar/2030-03-06" $session
Assert-True ($calendar.Content -like "*Book group*") "the calendar page embeds the day's bookings"
Assert-True ($calendar.Content -like '*"roomName":"Garden Room"*') "the embedded model is camelCase from Json.NET"
Assert-True ($calendar.Content -like "*/bundles/app*" -or $calendar.Content -like "*Scripts/app/namespace.js*") "the script bundle is referenced"

$day = (Get-Page "$BaseUrl/Bookings/Day?date=2030-03-06" $session).Content
Assert-True ($day -like '*"startsAt":"2030-03-06T10:00:00"*') "the newer endpoint writes ISO dates"
Assert-True ((($day | ConvertFrom-Json).bookings).Count -eq 3) "three bookings that day"

$availability = (Get-Page "$BaseUrl/Bookings/Availability?date=2030-03-06" $session).Content
Assert-True ($availability -like '*"FirstStart":"\/Date(*') "the older endpoint writes PascalCase names and /Date(...)/ values"

$members = Get-Page "$BaseUrl/Members" $session
Assert-True ($members.Content -like '*"FullName":"Member One"*') "the members page embeds JavaScriptSerializer output"

$forbidden = Get-Page "$BaseUrl/Admin" $session
Assert-True ($forbidden.Content -like "*Not permitted*") "a staff user is refused the admin page by the role attribute"

$bundle = Get-Page "$BaseUrl/bundles/app" $session
Assert-True ($bundle.Content.IndexOf("window.pinecrest") -lt $bundle.Content.IndexOf("pinecrest.pages.calendar")) "the bundle keeps the listed script order"

Complete-Smoke "Static-context app"
