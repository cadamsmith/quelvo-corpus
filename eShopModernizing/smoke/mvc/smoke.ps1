# Requests against a running copy of the eShop legacy MVC app (eShopLegacyMVCSolution), with UseMockData=false.
# The app creates and seeds its own database on the first request (EF6 CreateDatabaseIfNotExists).
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\..\..\synthetic\smoke-common.ps1"

function Get-Status([string]$url, [string]$method = "Get") {
    (Invoke-WebRequest -Uri $url -Method $method -UseBasicParsing -SkipHttpErrorCheck -MaximumRedirection 0).StatusCode
}

# The id in the first Edit link whose row shows this name.
function Find-ItemId([string]$html, [string]$name) {
    $row = [regex]::Matches($html, '(?s)<tr>.*?</tr>') | Where-Object { $_.Value -like "*$name*" } | Select-Object -First 1
    if (-not $row) { return $null }
    [int][regex]::Match($row.Value, '/Catalog/Edit/(\d+)').Groups[1].Value
}

# Hidden fields from the page, with the given values set over them.
function Merge-Form([hashtable]$form, [hashtable]$values) {
    foreach ($key in $values.Keys) { $form[$key] = $values[$key] }
    $form
}

$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession

# Catalog list, from the seeded database
$index = (Get-Page "$BaseUrl/" $session).Content
Assert-True ($index -like "*Showing 10 of 12 products - Page 1 - 2*") "the home page lists the first 10 of the 12 seeded products"
Assert-True ($index -like "*.NET Bot Black Hoodie*") "the first seeded product is listed"
Assert-True ($index -like "*/items/1/pic*") "picture links use the attribute route"
$page2 = (Get-Page "$BaseUrl/Catalog/Index?pageSize=10&pageIndex=1" $session).Content
Assert-True ($page2 -like "*Prism White TShirt*" -and $page2 -notlike "*.NET Bot Black Hoodie*") "the second page holds the remaining products"

# Details, picture and bad ids
$details = (Get-Page "$BaseUrl/Catalog/Details/1" $session).Content
Assert-True ($details -like "*.NET Bot Black Hoodie*" -and $details -like "*19.50*") "the details page shows the product and its price"
$pic = Get-Page "$BaseUrl/items/1/pic"
Assert-True ($pic.Headers["Content-Type"] -like "image/png*" -and $pic.RawContentLength -gt 0) "the picture route returns a PNG"
Assert-True ((Get-Status "$BaseUrl/Catalog/Details") -eq 400) "details without an id is a 400"
Assert-True ((Get-Status "$BaseUrl/Catalog/Details/9999") -eq 404) "details for an unknown id is a 404"

# Web API 2, and the MVC "api" route that never registers
$json = @{ Accept = "application/json" }
$brands = (Get-Page "$BaseUrl/api/brands" $null $json).Content | ConvertFrom-Json
Assert-True ($brands.Count -eq 5 -and ($brands | Where-Object Id -eq 2).Brand -eq ".NET") "Web API lists the five seeded brands"
$brand = (Get-Page "$BaseUrl/api/brands/4" $null $json).Content | ConvertFrom-Json
Assert-True ($brand.Brand -eq "SQL Server") "Web API returns one brand by id"
Assert-True ((Get-Status "$BaseUrl/api/brands/99") -eq 404) "Web API returns 404 for an unknown brand"
Assert-True ((Get-Status "$BaseUrl/api/brands/2" "Delete") -eq 200) "Web API delete answers 200 (it deletes nothing, by design)"
$files = Get-Page "$BaseUrl/api/files"
Assert-True ($files.RawContentLength -gt 0) "api/files returns a BinaryFormatter payload"
# Controllers/Api/CatalogController2 has [Route("api")], but its name does not end in "Controller",
# so MVC never treats it as a controller: the route is dead and /api is a 404.
Assert-True ((Get-Status "$BaseUrl/api") -eq 404) "GET /api is a 404: CatalogController2 is never discovered"

# Create, edit and delete one product through the anti-forgery-protected forms
$createPage = (Get-Page "$BaseUrl/Catalog/Create" $session).Content
$form = Get-HiddenFields $createPage
Assert-True ($form.ContainsKey("__RequestVerificationToken")) "the create form carries an anti-forgery token"
$name = "Smoke Test Mug"
$form = Merge-Form $form @{ Name = $name; Description = "Made by the smoke test"; CatalogBrandId = "2"; CatalogTypeId = "1"; Price = "4.25"
            PictureFileName = "dummy.png"; AvailableStock = "7"; RestockThreshold = "1"; MaxStockThreshold = "20"; OnReorder = "false" }
$after = (Invoke-WebRequest -Uri "$BaseUrl/Catalog/Create" -Method Post -Body $form -WebSession $session -UseBasicParsing).Content
Assert-True ($after -like "*Showing 10 of 13 products*") "creating a product redirects to the list, now 13 products"
$last = (Get-Page "$BaseUrl/Catalog/Index?pageSize=10&pageIndex=1" $session).Content
$id = Find-ItemId $last $name
Assert-True ($id -gt 12) "the new product got a hi/lo id after the seeded ones: $id"

$editPage = (Get-Page "$BaseUrl/Catalog/Edit/$id" $session).Content
$form = Get-HiddenFields $editPage
$form = Merge-Form $form @{ Name = $name; Description = "Edited by the smoke test"; CatalogBrandId = "2"; CatalogTypeId = "1"; Price = "5.75"
            PictureFileName = "dummy.png"; AvailableStock = "3"; RestockThreshold = "1"; MaxStockThreshold = "20"; OnReorder = "true" }
Invoke-WebRequest -Uri "$BaseUrl/Catalog/Edit/$id" -Method Post -Body $form -WebSession $session -UseBasicParsing | Out-Null
$details = (Get-Page "$BaseUrl/Catalog/Details/$id" $session).Content
Assert-True ($details -like "*Edited by the smoke test*" -and $details -like "*5.75*") "editing saves the new description and price"

$invalid = Get-HiddenFields (Get-Page "$BaseUrl/Catalog/Edit/$id" $session).Content
$invalid = Merge-Form $invalid @{ Name = ""; CatalogBrandId = "2"; CatalogTypeId = "1"; Price = "1.234"; PictureFileName = "dummy.png" }
$rejected = (Invoke-WebRequest -Uri "$BaseUrl/Catalog/Edit/$id" -Method Post -Body $invalid -WebSession $session -UseBasicParsing).Content
Assert-True ($rejected -like "*maximum two decimals*") "an invalid edit is refused with the validation message"

$deletePage = (Get-Page "$BaseUrl/Catalog/Delete/$id" $session).Content
$form = Get-HiddenFields $deletePage
$after = (Invoke-WebRequest -Uri "$BaseUrl/Catalog/Delete/$id" -Method Post -Body $form -WebSession $session -UseBasicParsing).Content
Assert-True ($after -like "*Showing 10 of 12 products*") "deleting the product brings the list back to 12"
Assert-True ((Get-Status "$BaseUrl/Catalog/Details/$id") -eq 404) "the deleted product is gone"

$noToken = @{ Name = "No token"; Price = "1"; CatalogBrandId = "2"; CatalogTypeId = "1" }
$status = (Invoke-WebRequest -Uri "$BaseUrl/Catalog/Create" -Method Post -Body $noToken -UseBasicParsing -SkipHttpErrorCheck).StatusCode
Assert-True ($status -eq 500) "a post without the anti-forgery token is refused (500 in MVC 5)"

Complete-Smoke "eShop legacy MVC"
