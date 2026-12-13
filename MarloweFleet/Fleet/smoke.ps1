# Requests against a running copy of the fat-controller app with the seed data loaded.
# Run it with the appSetting Platform:Enabled set to false: the central sign-on and roles
# services do not exist here, so every request is anonymous and holds no role.
param([Parameter(Mandatory)][string]$BaseUrl)
. "$PSScriptRoot\..\..\tools\smoke-common.ps1"

$homePage = Get-Page "$BaseUrl/"
Assert-True ($homePage.Content -like "*Marlowe Fleet*") "home page renders through the layout and its child action"
Assert-True ($homePage.Content -like "*tw-header*") "the shared header falls back when the layout service is unreachable"

$counts = (Get-Page "$BaseUrl/Home/DashboardCounts").Content | ConvertFrom-Json
Assert-True ($counts.success -and $counts.data.OpenWorkOrders -eq 3) "dashboard procedure reports 3 open work orders, got $($counts.data.OpenWorkOrders)"

$vehicles = (Get-Page "$BaseUrl/Vehicles/List").Content | ConvertFrom-Json
Assert-True ($vehicles.data.Count -eq 5) "five vehicles that are not retired, got $($vehicles.data.Count)"
Assert-True (($vehicles.data | Where-Object FleetNumber -eq "MF-0102").Status -eq "OffRoad") "vehicle rows come through the EDMX mapping"

$orders = (Get-Page "$BaseUrl/WorkOrders/List?status=AllOpen").Content | ConvertFrom-Json
Assert-True ($orders.recordsFiltered -eq 3 -and $orders.recordsTotal -eq 4) "work order list filters 3 open of 4"

$orderJson = (Get-Page "$BaseUrl/WorkOrders/Get/1").Content
Assert-True ($orderJson -like '*"OpenedOn":"\/Date(*') "dates left as DateTime serialize in the /Date(...)/ form"
$order = $orderJson | ConvertFrom-Json
Assert-True ($order.data.CanEdit -eq $false) "an anonymous user holds no role, so cannot edit"

$refused = Invoke-WebRequest -Uri "$BaseUrl/WorkOrders/Start" -Method Post -Body @{ id = 3 } -UseBasicParsing
Assert-True (($refused.Content | ConvertFrom-Json).success -eq $false) "the inline role check refuses a change with status 200"

$excel = Get-Page "$BaseUrl/Reports/WorkOrdersExcel?from=01/01/2024&to=31/01/2024"
Assert-True ("$($excel.Headers['Content-Type'])" -like "*spreadsheetml*" -and $excel.RawContentLength -gt 2000) "spreadsheet export downloads"

$pdf = Get-Page "$BaseUrl/Reports/VehiclePdf/1"
Assert-True ("$($pdf.Headers['Content-Type'])" -like "application/pdf*" -and $pdf.RawContentLength -gt 1000) "PDF export downloads"

Complete-Smoke "Fat-controller app"
