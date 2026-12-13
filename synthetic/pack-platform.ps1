# Builds Tidewater.Platform and packs it into synthetic/.feed, the stand-in for a private NuGet feed.
# Apps that reference the package cannot restore until this has run.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "platform-module\src\Tidewater.Platform"
$feed = Join-Path $root ".feed"

msbuild (Join-Path $root "platform-module\Tidewater.Platform.sln") /p:Configuration=Release /v:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw "Building Tidewater.Platform failed." }

New-Item -ItemType Directory -Force $feed | Out-Null
nuget pack (Join-Path $project "Tidewater.Platform.nuspec") -BasePath $project -OutputDirectory $feed -NoPackageAnalysis
if ($LASTEXITCODE -ne 0) { throw "Packing Tidewater.Platform failed." }
