# The eShop MVC record-and-replay check, end to end on one Windows machine, for quelvo's own CI (quelvo ADR 0195): a
# quelvo pull request that changes the recorder or replay runs it with its own quelvo, so a change that breaks this
# replay is caught before it merges rather than when a pin here moves. It does what build-legacy.yml's build,
# migrated and replay jobs do for eShop MVC, through the same scripts:
#   1. build and publish the legacy app (with the .NET 4.6.1 targeting pack the hosted image lacks);
#   2. build quelvo's recorder, run the smoke test on IIS Express with it switched on, and check the recording;
#   3. publish the hand-migrated app;
#   4. replay the recording against both with replay.ps1, which writes result.json, output.txt and exit-code.txt.
# Needs msbuild, nuget and the .NET SDK on PATH, IIS Express and LocalDB, and quelvo checked out at ./quelvo (the
# recording check compiles against it, as in build-legacy.yml):
#   ./eShopModernizing/smoke/mvc/record-and-replay.ps1 -Out C:\temp\replay
# Exits 1 when a step fails or the replay is not clean (replay.ps1's exit 3), so the calling job fails.
param(
    [Parameter(Mandatory)][string]$Out,
    [string]$Work = (Join-Path ([IO.Path]::GetTempPath()) "quelvo-eshop-mvc")
)
$ErrorActionPreference = "Stop"
$corpus = (Resolve-Path "$PSScriptRoot\..\..\..").Path
Set-Location $corpus
$quelvo = Join-Path $corpus "quelvo"
if (-not (Test-Path "$quelvo\src\Quelvo.Cli")) { throw "quelvo must be checked out at $quelvo." }
$solution = "eShopModernizing\eShopLegacyMVCSolution\eShopLegacyMVC.sln"
$web = "eShopModernizing\eShopLegacyMVCSolution\src\eShopLegacyMVC\eShopLegacyMVC.csproj"
$database = "Microsoft.eShopOnContainers.Services.CatalogDb"
# The same allow-list as build-legacy.yml's eShop MVC entry.
$recordFields = "Id,Name,Description,Price,PictureFileName,CatalogTypeId,CatalogBrandId,AvailableStock,RestockThreshold,MaxStockThreshold,OnReorder,pageSize,pageIndex"
$hashKey = if ($env:QUELVO_HASH_KEY) { $env:QUELVO_HASH_KEY } else { "quelvo-check-$([guid]::NewGuid())" }
Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $Work, $Out | Out-Null

function Step([string]$name) { Write-Host "::group::$name" }
function Done { Write-Host "::endgroup::" }
function Check([string]$what) { if ($LASTEXITCODE -ne 0) { throw "$what failed (exit $LASTEXITCODE)." } }

Step "Install the .NET Framework 4.6.1 targeting pack"
nuget install Microsoft.NETFramework.ReferenceAssemblies.net461 -Version 1.0.3 -OutputDirectory "$Work\refs" -ExcludeVersion | Out-Null
Check "nuget install"
$target = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.6.1"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "$Work\refs\Microsoft.NETFramework.ReferenceAssemblies.net461\build\.NETFramework\v4.6.1\*" $target -Recurse -Force
Done

Step "Build and publish the legacy app"
nuget restore $solution -ConfigFile synthetic\nuget.config; Check "nuget restore"
msbuild $solution /p:Configuration=Release /m /v:minimal /nologo; Check "msbuild"
$site = "$Work\site"
msbuild $web /p:Configuration=Release /t:PipelinePreDeployCopyAllFilesToOneFolder /p:_PackageTempDir="$site" /p:AutoParameterizationWebConfigConnectionStrings=false /v:minimal /nologo
Check "Publishing the legacy app"
# replay.ps1 prepares its own copy; run-smoke.ps1 changes the one it runs.
Copy-Item $site "$Work\legacy-site" -Recurse
Done

Step "Record the smoke session with quelvo's recorder"
dotnet build "$quelvo\src\Quelvo.Recorder.Web\Quelvo.Recorder.Web.csproj" --configuration Release; Check "Building the recorder"
./synthetic/run-smoke.ps1 -App eshop-mvc -Site $site -Database $database -AppFolder eShopModernizing\smoke\mvc `
    -RecorderDll "$quelvo\src\Quelvo.Recorder.Web\bin\Release\net48\Quelvo.Recorder.Web.dll" -RecordTo "$Work\recording" `
    -RecorderTrace "$Work\recorder-trace.log" -RecordFields $recordFields -RecorderHashKey $hashKey
$trace = Get-Content "$Work\recorder-trace.log" -ErrorAction SilentlyContinue | Where-Object { $_ -match "Quelvo recorder" }
if ($trace) { $trace; throw "The recorder traced errors." }
dotnet run eShopModernizing\smoke\mvc\check-recording.cs -- "$Work\recording"; Check "The recording check"
Done

Step "Publish the hand-migrated app"
dotnet publish eShopModernizing\eShopMigratedMVC\src\eShopLegacyMVC\eShopLegacyMVC.csproj -c Release -o "$Work\migrated-site"
Check "Publishing the migrated app"
Done

Step "Replay"
dotnet build "$quelvo\src\Quelvo.Cli\Quelvo.Cli.csproj" -c Release; Check "Building quelvo"
./eShopModernizing/smoke/mvc/replay.ps1 -Recording "$Work\recording" -LegacySite "$Work\legacy-site" -MigratedSite "$Work\migrated-site" -Quelvo "$quelvo\src\Quelvo.Cli" -Out $Out
Done
$code = Get-Content "$Out\exit-code.txt"
if ($code -ne "0") { Write-Host "::error title=eShop MVC replay::Not clean with this quelvo (exit $code). See output.txt."; exit 1 }
Write-Host "eShop MVC replay is clean with this quelvo."
