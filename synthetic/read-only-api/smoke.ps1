# Requests against a running copy of the read-only API with the seed data loaded.
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\smoke-common.ps1"

$lane = @{ "X-Harborline-Origin" = "XAHVN"; "X-Harborline-Destination" = "XBCRL" }

$health = (Get-Page "$BaseUrl/api/health").Content | ConvertFrom-Json
Assert-True ($health.Status -eq "ok") "health reports ok"

$ports = (Get-Page "$BaseUrl/api/v1/ports/all").Content | ConvertFrom-Json
Assert-True ($ports.Count -eq 5) "five active ports, got $($ports.Count)"
Assert-True (($ports | Where-Object PortName -eq "Aldhaven").PortCode -eq "XAHVN") "ports keep their generated PascalCase names"

# Version 1 returns the procedure's JSON as a string, so the body is a JSON string that holds JSON.
$v1 = (Get-Page "$BaseUrl/api/v1/tariffs/bylane" -headers $lane).Content
Assert-True ($v1.StartsWith('"')) "v1 body is a quoted JSON string"
$v1Tariffs = ($v1 | ConvertFrom-Json) | ConvertFrom-Json
Assert-True ($v1Tariffs.Count -eq 4) "v1 lane has four tariffs once decoded twice, got $($v1Tariffs.Count)"
Assert-True ($v1Tariffs[0].container.code -eq "20GP") "v1 tariffs carry the nested container object"

# Version 2 sends the same JSON as the body itself.
$v2Response = Get-Page "$BaseUrl/api/v2/lanetariffs/search" -headers $lane
Assert-True ("$($v2Response.Headers['Content-Type'])" -like "application/json*") "v2 content type is JSON"
$v2Tariffs = $v2Response.Content | ConvertFrom-Json
Assert-True ($v2Tariffs.Count -eq 4) "v2 lane has four tariffs, got $($v2Tariffs.Count)"

$missing = (Get-Page "$BaseUrl/api/v1/tariffs/bylane").Content | ConvertFrom-Json | ConvertFrom-Json
Assert-True ($missing.error -like "*required*") "missing headers give an error body with status 200"

$quoteHeaders = $lane + @{ "X-Harborline-Container" = "40GP"; "X-Harborline-Quantity" = "3"; "X-Harborline-Client" = "OSTLER"; "X-Harborline-Region" = "NORTH" }
$quote = (Get-Page "$BaseUrl/api/v2/quotes/price" -headers $quoteHeaders).Content | ConvertFrom-Json | ConvertFrom-Json
Assert-True ([decimal]$quote.total -eq 4018.50) "quote for 3 x 40GP with the 5% client discount is 4018.50, got $($quote.total)"

$surcharges = (Get-Page "$BaseUrl/api/v1/surcharges/forport" -headers @{ "X-Harborline-Port" = "XBCRL" }).Content | ConvertFrom-Json
Assert-True ($surcharges.Count -eq 2) "two surcharges for the port, got $($surcharges.Count)"

Complete-Smoke "Read-only API"
