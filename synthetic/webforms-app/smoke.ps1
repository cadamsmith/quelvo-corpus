# Requests against a running copy of the Web Forms app with the seed data loaded.
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\smoke-common.ps1"

$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$loginPage = Get-Page "$BaseUrl/Default.aspx" $session
Assert-True ($loginPage.Content -like "*Sign in*") "an anonymous request is sent to the sign-in page"

$form = Get-HiddenFields $loginPage.Content
Assert-True ($form.ContainsKey("__VIEWSTATE") -and $form.ContainsKey("__EVENTVALIDATION")) "the page carries ViewState and event validation fields"

# The Login control names its inputs after its place in the control tree.
$userField = [regex]::Match($loginPage.Content, 'name="([^"]*\$UserName)"').Groups[1].Value
$passwordField = [regex]::Match($loginPage.Content, 'name="([^"]*\$Password)"').Groups[1].Value
$buttonField = [regex]::Match($loginPage.Content, 'name="([^"]*\$LoginButton)"').Groups[1].Value
Assert-True ($userField -like 'ctl00$MainContent$LoginForm$*') "the user name input has a control-tree name: $userField"
$form[$userField] = "agent.one"
$form[$passwordField] = "larkspur-local"
$form[$buttonField] = "Log In"

$postTo = "$BaseUrl/Account/Login.aspx?ReturnUrl=%2fDefault.aspx"
$homePage = Invoke-WebRequest -Uri $postTo -Method Post -Body $form -WebSession $session -UseBasicParsing
Assert-True ($homePage.Content -like "*Hello, Agent One*") "signing in with the seed account lands on the home page"
Assert-True ($homePage.Content -like "*2 new*") "the user control shows the counts from the stored procedure"

$browse = Get-Page "$BaseUrl/Tickets/Browse.aspx" $session
Assert-True ($browse.Content -like "*5 tickets*") "the ticket list shows the 5 tickets that are not closed"
Assert-True ($browse.Content -like "*Laptop will not charge*") "the grid is bound from the search procedure"

# Sort the grid by posting the page back to itself, the way the column header link does.
$post = Get-HiddenFields $browse.Content
$post['__EVENTTARGET'] = 'ctl00$MainContent$gvTickets'
$post['__EVENTARGUMENT'] = 'Sort$Subject'
$post['ctl00$MainContent$ddlStatus'] = 'Active'
$post['ctl00$MainContent$ddlCategory'] = ''
$post['ctl00$MainContent$ddlAssignee'] = ''
$post['ctl00$MainContent$txtSearch'] = ''
$sorted = Invoke-WebRequest -Uri "$BaseUrl/Tickets/Browse.aspx" -Method Post -Body $post -WebSession $session -UseBasicParsing
$first = $sorted.Content.IndexOf("Cannot open the finance share")
$second = $sorted.Content.IndexOf("Laptop will not charge")
Assert-True ($first -gt 0 -and $first -lt $second) "a sort postback reorders the grid by subject"

$detail = Get-Page "$BaseUrl/Tickets/Detail.aspx?id=1000" $session
Assert-True ($detail.Content -like "*Charging port looks damaged*") "the ticket page lists its comments"

# Web.config refuses the Admin folder to anyone who is not a lead. The sign-in page then sends a
# signed-in user on to the home page, so that is where an agent ends up.
$denied = Get-Page "$BaseUrl/Admin/Categories.aspx" $session
Assert-True ($denied.Content -notlike "*New category*" -and $denied.Content -like "*Hello, Agent One*") "an agent is turned away from the Admin folder by Web.config"

$service = Invoke-WebRequest -Uri "$BaseUrl/Services/TicketLookup.asmx/SearchSubjects" -Method Post -ContentType "application/json; charset=utf-8" -Body '{"prefix":"Lap"}' -WebSession $session -UseBasicParsing
Assert-True (($service.Content | ConvertFrom-Json).d[0] -eq "Laptop will not charge") "the script service answers in the { d: ... } envelope"

Complete-Smoke "Web Forms app"
