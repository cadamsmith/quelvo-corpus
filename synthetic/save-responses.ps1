# Saves the body and Content-Type of each URL path, for comparing two copies of an app (legacy and migrated).
#   ./save-responses.ps1 -BaseUrl http://localhost:8085 -Paths api/files,Content/css -OutDir C:\temp\responses
# Each path becomes a file named after it ("api/files" -> "api_files.body", "api_files.type").
param(
    [Parameter(Mandatory)][string]$BaseUrl,
    [Parameter(Mandatory)][string[]]$Paths,
    [Parameter(Mandatory)][string]$OutDir
)
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force $OutDir | Out-Null
foreach ($path in $Paths) {
    $name = $path.Trim('/') -replace '[^A-Za-z0-9.-]', '_'
    $body = Join-Path $OutDir "$name.body"
    $response = Invoke-WebRequest -Uri "$BaseUrl/$($path.Trim('/'))" -UseBasicParsing -OutFile $body -PassThru
    Set-Content (Join-Path $OutDir "$name.type") "$($response.StatusCode) $($response.Headers['Content-Type'])"
    Write-Host "saved $path ($((Get-Item $body).Length) bytes)"
}
