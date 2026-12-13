# Requests against a running copy of the eShop Web Forms app hand-migrated to Razor Pages (eShopMigratedWebForms),
# with UseMockData=false. The app creates and seeds its own database on the first request (EF6 CreateDatabaseIfNotExists).
# This is ../webforms/smoke.ps1, which runs against the legacy app, with the fewest changes a rewrite needs. Each
# change is marked "Changed:" with its reason, and has an entry in eShopMigratedWebForms/MIGRATION-LOG.md.
# 22 checks keep their meaning; the 4 that tested Web Forms mechanics (ViewState and event-validation fields,
# control-tree names, and the two tampered postbacks) are replaced by what the rewritten pages do instead.
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\..\..\synthetic\smoke-common.ps1"

# One request, no redirects followed. With MaximumRedirection 0, PowerShell 7 reports a redirect as an error, so the
# error is silenced and the 302 comes back as a response.
function Send([string]$url, [string]$method = "Get", $body = $null, $session = $null) {
    $arguments = @{ Uri = $url; Method = $method; UseBasicParsing = $true; SkipHttpErrorCheck = $true; MaximumRedirection = 0; ErrorAction = "SilentlyContinue" }
    if ($body) { $arguments.Body = $body }
    if ($session) { $arguments.WebSession = $session }
    Invoke-WebRequest @arguments
}

# Changed: legacy found a control by the end of its post name, its place in the control tree (ctl00$MainContent$Name).
# The rewritten forms post under the control's id, so the name is read from the element with that id. Legacy's ids
# carried a MainContent_ prefix, which is allowed, so the helper reads either app's forms.
function Field([string]$html, [string]$id) {
    $tag = [regex]::Match($html, "<(?:input|select|textarea)\b[^>]*\bid=`"(?:MainContent_)?$id`"[^>]*>").Value
    [regex]::Match($tag, 'name="([^"]*)"').Groups[1].Value
}
# Changed: legacy's submit buttons had a name, which told the page which button raised the postback. A form with one
# button needs none, so the rewritten buttons have none and nothing is posted for them.
function Button([string]$html, [string]$text) {
    $tag = [regex]::Match($html, "<input type=`"submit`"[^>]*value=`"$([regex]::Escape($text))`"[^>]*>").Value
    [regex]::Match($tag, 'name="([^"]+)"').Groups[1].Value
}

# The page's hidden fields (Changed: now the anti-forgery token, was ViewState and event validation) with the given
# controls set, ready to post back.
function Postback([string]$html, [hashtable]$values, [string]$button) {
    $form = Get-HiddenFields $html
    foreach ($id in $values.Keys) { $form[(Field $html $id)] = $values[$id] }
    $name = Button $html $button
    if ($name) { $form[$name] = $button }
    $form
}

function Pager([string]$html) { [regex]::Match($html, 'Showing[^<]*').Value -replace '\s+', ' ' }
function Find-ItemId([string]$html, [string]$text) {
    $row = [regex]::Matches($html, '(?s)<tr>.*?</tr>') | Where-Object { $_.Value -like "*$text*" } | Select-Object -First 1
    if (-not $row) { return $null }
    [int][regex]::Match($row.Value, '/Catalog/Edit/(\d+)').Groups[1].Value
}
function Error-Title([string]$html) { [regex]::Match($html, '<title>\s*([^<]*)').Groups[1].Value.Trim() }

$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession

# Catalog list and paging, from the seeded database
$index = (Send "$BaseUrl/" -session $session).Content
Assert-True ((Pager $index) -like "Showing 10 of 12 products - Page 1 - 2*") "the home page lists the first 10 of the 12 seeded products"
Assert-True ($index -like "*.NET Bot Black Hoodie*") "the first seeded product is listed"
Assert-True ($index -like "*src='/Pics/1.png'*") "pictures are plain static files under /Pics"
Assert-True ($index -like "*<span id=`"SessionInfoLabel`">*, *M</span>*") "the master page shows the session's machine name and start time"
$page2 = (Send "$BaseUrl/Default/index/1/size/10").Content
Assert-True ((Pager $page2) -like "Showing 10 of 12 products - Page 2 - 2*" -and $page2 -like "*Prism White TShirt*") "the page route serves the second page"
Assert-True ((Pager (Send "$BaseUrl/Default/index/0/size/5").Content) -like "Showing 5 of 12 products - Page 1 - 3*") "the page size comes from the route"
Assert-True ((Send "$BaseUrl/About").StatusCode -eq 404 -and (Send "$BaseUrl/About.aspx").StatusCode -eq 200) "pages without a route answer only with .aspx"

# Details, pictures and bad ids: the page dereferences a missing product, so unknown ids are 500s, not 404s
$details = (Send "$BaseUrl/Catalog/Details/1").Content
Assert-True ($details -like "*.NET Bot Black Hoodie*" -and $details -like "*esh-price`">19.50*") "the details page shows the product and its price"
$pic = Send "$BaseUrl/Pics/1.png"
Assert-True ($pic.Headers["Content-Type"] -like "image/png*" -and $pic.RawContentLength -gt 0) "a picture is served as a PNG"
$unknown = Send "$BaseUrl/Catalog/Details/9999"
Assert-True ($unknown.StatusCode -eq 500 -and (Error-Title $unknown.Content) -eq "Object reference not set to an instance of an object.") "details for an unknown id is a 500 (NullReferenceException)"
$notNumber = Send "$BaseUrl/Catalog/Details/abc"
# Changed: .NET 10's FormatException says "The input string 'abc' was not in a correct format."; .NET Framework's
# said "Input string was not in a correct format.". The pattern matches both.
Assert-True ($notNumber.StatusCode -eq 500 -and (Error-Title $notNumber.Content) -like "*nput string*was not in a correct format.") "details for a non-numeric id is a 500 (FormatException)"
Assert-True ((Send "$BaseUrl/Catalog/Details").StatusCode -eq 404) "details without an id matches no route: 404"
Assert-True ((Send "$BaseUrl/items/1/pic").StatusCode -eq 404 -and (Send "$BaseUrl/api/brands").StatusCode -eq 404) "the MVC app's picture route and Web API do not exist here"

# Create, edit and delete one product through postbacks
$createPage = (Send "$BaseUrl/Catalog/Create" -session $session).Content
$form = Get-HiddenFields $createPage
# Changed: replaces "the create form carries ViewState and event validation". The rewritten page keeps no state in
# the form; its only hidden field is the anti-forgery token, which legacy did not have.
Assert-True ($form.ContainsKey("__RequestVerificationToken") -and -not $form.ContainsKey("__VIEWSTATE") -and -not $form.ContainsKey("__EVENTVALIDATION")) "the create form carries an anti-forgery token and no ViewState"
# Changed: replaces "server controls post under their control-tree names" (ctl00$MainContent$Name).
Assert-True ((Field $createPage "Name") -eq 'Name') "form fields post under the legacy controls' ids"
$name = "Smoke Test Mug"
$form = Postback $createPage @{ Name = $name; Description = "Made by the smoke test"; Brand = "2"; Type = "1"; Price = "4.25"; Stock = "7"; Restock = "1"; Maxstock = "20" } "[ Create ]"
$created = Send "$BaseUrl/Catalog/Create" "Post" $form $session
Assert-True ($created.StatusCode -eq 302 -and $created.Headers["Location"] -eq "/") "creating a product redirects to the list"
$last = (Send "$BaseUrl/Default/index/1/size/10" -session $session).Content
$id = Find-ItemId $last $name
Assert-True ((Pager $last) -like "Showing 10 of 13 products*" -and $id -eq 13) "the new product is the 13th and got hi/lo id 13: $id"

$editPage = (Send "$BaseUrl/Catalog/Edit/$id" -session $session).Content
$edit = @{ Name = $name; Description = "Edited by the smoke test"; BrandDropDownList = "2"; TypeDropDownList = "1"; Price = "5.75"
           PictureFileName = "dummy.png"; Stock = "3"; Restock = "1"; Maxstock = "20" }
$saved = Send "$BaseUrl/Catalog/Edit/$id" "Post" (Postback $editPage $edit "[ Save ]") $session
$details = (Send "$BaseUrl/Catalog/Details/$id").Content
Assert-True ($saved.StatusCode -eq 302 -and $details -like "*Edited by the smoke test*" -and $details -like "*esh-price`">5.75*") "editing saves the new description and price"

# The validators run in the browser only: the code checks ModelState.IsValid, not Page.IsValid
function Edit-With([hashtable]$change) {
    $page = (Send "$BaseUrl/Catalog/Edit/$id" -session $session).Content
    $values = $edit.Clone()
    foreach ($key in $change.Keys) { $values[$key] = $change[$key] }
    Send "$BaseUrl/Catalog/Edit/$id" "Post" (Postback $page $values "[ Save ]") $session
}
$bad = Edit-With @{ Price = "1.234" }
Assert-True ($bad.StatusCode -eq 500 -and (Error-Title $bad.Content) -like "Validation failed for one or more entities.*") "a price with three decimals gets past the page and fails in EF6: 500"
$bad = Edit-With @{ Price = "abc" }
# Changed: the same .NET 10 message change as the non-numeric id above.
Assert-True ($bad.StatusCode -eq 500 -and (Error-Title $bad.Content) -like "*nput string*was not in a correct format.") "a price that is not a number fails in decimal.Parse: 500"
$emptied = Edit-With @{ Name = "" }
$details = (Send "$BaseUrl/Catalog/Details/$id").Content
Assert-True ($emptied.StatusCode -eq 302 -and $details -notlike "*$name*" -and $details -like "*Edited by the smoke test*") "an empty name is saved: the required-field validator never runs on the server"

# Postback protection
# Changed: replaces "a drop-down value the page never rendered fails event validation: 500". There is no event
# validation; brand 999 reaches the database, whose foreign key refuses it. Still a 500, with the database's message.
$tampered = Edit-With @{ BrandDropDownList = "999" }
Assert-True ($tampered.StatusCode -eq 500 -and (Error-Title $tampered.Content) -like "*FOREIGN KEY constraint*") "a brand that does not exist is refused by the database: 500"
# Changed: replaces "a corrupted ViewState is refused: 500". The anti-forgery token is the field a tampered post
# now fails on, and it fails with a 500, as the corrupted ViewState did.
$form = Postback (Send "$BaseUrl/Catalog/Edit/$id" -session $session).Content $edit "[ Save ]"
$form["__RequestVerificationToken"] = "garbage"
$corrupt = Send "$BaseUrl/Catalog/Edit/$id" "Post" $form $session
Assert-True ($corrupt.StatusCode -eq 500 -and $corrupt.Content -like "*The antiforgery token could not be decrypted.*") "a corrupted anti-forgery token is refused: 500"

$deletePage = (Send "$BaseUrl/Catalog/Delete/$id" -session $session).Content
$deleted = Send "$BaseUrl/Catalog/Delete/$id" "Post" (Postback $deletePage @{} "[ Delete ]") $session
Assert-True ($deleted.StatusCode -eq 302 -and (Pager (Send "$BaseUrl/" -session $session).Content) -like "Showing 10 of 12 products*") "deleting the product brings the list back to 12"
Assert-True ((Send "$BaseUrl/Catalog/Details/$id").StatusCode -eq 500) "the deleted product's details page is a 500, like any unknown id"

# A product created with no name at all is stored too; it is deleted again afterwards
$createPage = (Send "$BaseUrl/Catalog/Create" -session $session).Content
$form = Postback $createPage @{ Name = ""; Description = "Created without a name"; Brand = "2"; Type = "1"; Price = "1.00"; Stock = "0"; Restock = "0"; Maxstock = "0" } "[ Create ]"
$created = Send "$BaseUrl/Catalog/Create" "Post" $form $session
$nameless = Find-ItemId (Send "$BaseUrl/Default/index/1/size/10" -session $session).Content "Created without a name"
Assert-True ($created.StatusCode -eq 302 -and $nameless -gt $id) "creating a product with an empty name succeeds: $nameless"
$deletePage = (Send "$BaseUrl/Catalog/Delete/$nameless" -session $session).Content
Send "$BaseUrl/Catalog/Delete/$nameless" "Post" (Postback $deletePage @{} "[ Delete ]") $session | Out-Null

Complete-Smoke "eShop migrated Web Forms"
