# Bonobo Git Server, record and replay against quelvo's migration, end to end on one Windows machine (quelvo
# ADR 0238). The pattern of PinecrestBookings/replay-migrated.ps1, in one script, as eShop MVC's record-and-replay.ps1 is:
#   1. build and publish the legacy app (with the .NET 4.6 targeting pack the hosted image lacks);
#   2. run smoke.ps1 on IIS Express with quelvo's recorder switched on;
#   3. migrate a copy with `quelvo migrate --build`, apply the one hand step (sign-in-hand-step.ps1) and publish it;
#   4. replay the recording against both, signed in (replay-sign-in.json), comparing responses and the repositories
#      each side writes to App_Data\Repositories.
# Both sides start from no database: Bonobo creates its SQLite file, with the admin account, on its first start.
# Needs msbuild, nuget and the .NET SDK on PATH, IIS Express, and quelvo checked out at ./quelvo:
#   ./Bonobo-Git-Server/smoke/record-and-replay.ps1 -Out C:\temp\replay
# Differences are reported, not failed on: this is the first legacy-against-migrated run of this app, and its list
# of differences is what the next slices work from (as quelvo ADR 0127 did for PinecrestBookings). It exits 1 only
# when a step fails or the replay could not sign in on both sides (problems.txt).
param(
    [Parameter(Mandatory)][string]$Out,
    [string]$Work = (Join-Path ([IO.Path]::GetTempPath()) "quelvo-bonobo"),
    [int]$LegacyPort = 8085,
    [int]$MigratedPort = 8086
)
$ErrorActionPreference = "Stop"
$corpus = (Resolve-Path "$PSScriptRoot\..\..").Path
Set-Location $corpus
$quelvo = Join-Path $corpus "quelvo"
if (-not (Test-Path "$quelvo\src\Quelvo.Cli")) { throw "quelvo must be checked out at $quelvo." }
# The forms' fields worth keeping, so the replayed creates do what the recorded ones did. Every value is the smoke
# session's own invention (or upstream's public default admin name). Passwords are never kept: replay sends the same
# placeholder to both sides, which still matches its confirmation.
$recordFields = "ReturnUrl,RememberMe,Username,Name,Surname,Email,Description,AllowAnonymous,LinksUseGlobal"
$env:QUELVO_HASH_KEY = if ($env:QUELVO_HASH_KEY) { $env:QUELVO_HASH_KEY } else { "quelvo-check-$([guid]::NewGuid())" }
# Upstream's documented default administrator, which the app creates on its first start. Not a secret.
$env:BONOBO_PASSWORD = "admin"
Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $Work, $Out | Out-Null
$problems = @()

function Step([string]$name) { Write-Host "::group::$name" }
function Done { Write-Host "::endgroup::" }
function Check([string]$what) { if ($LASTEXITCODE -ne 0) { throw "$what failed (exit $LASTEXITCODE)." } }

Step "Install the .NET Framework 4.6 targeting pack"
nuget install Microsoft.NETFramework.ReferenceAssemblies.net46 -Version 1.0.3 -OutputDirectory "$Work\refs" -ExcludeVersion | Out-Null
Check "nuget install"
$target = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.6"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "$Work\refs\Microsoft.NETFramework.ReferenceAssemblies.net46\build\.NETFramework\v4.6\*" $target -Recurse -Force
Done

Step "Build and publish the legacy app"
# A copy: the web project lists files as content that were not imported (UPSTREAM.md): the bundled Git for Windows
# (App_Data\Git) and ..\changelog.md. Publishing would look for them, so the copy drops every content item whose file
# is missing. Only the web project is built: the test project's build downloads Git.
$legacySource = "$Work\legacy-src"
Copy-Item "Bonobo-Git-Server" $legacySource -Recurse
$project = "$legacySource\Bonobo.Git.Server\Bonobo.Git.Server.csproj"
$text = Get-Content $project -Raw
$missing = 0
$text = [regex]::Replace($text, '\s*<Content Include="([^"]*)"\s*(/>|>.*?</Content>)', {
    param($item)
    if (Test-Path (Join-Path "$legacySource\Bonobo.Git.Server" $item.Groups[1].Value)) { return $item.Value }
    $script:missing++
    ""
}, [System.Text.RegularExpressions.RegexOptions]::Singleline)
Write-Host "Dropped $missing content items whose files were not imported."
Set-Content $project $text -NoNewline -Encoding UTF8
nuget restore "$legacySource\Bonobo.Git.Server\packages.config" -PackagesDirectory "$legacySource\packages"; Check "nuget restore"
msbuild $project /p:Configuration=Release /p:SolutionDir="$legacySource\" /v:minimal /nologo; Check "msbuild"
$site = "$Work\site"
msbuild $project /p:Configuration=Release /p:SolutionDir="$legacySource\" /t:PipelinePreDeployCopyAllFilesToOneFolder /p:_PackageTempDir="$site" /p:AutoParameterizationWebConfigConnectionStrings=false /v:minimal /nologo
Check "Publishing the legacy app"
# System.Data.SQLite's native SQLite.Interop.dll sits in bin\x86 and bin\x64, which the build fills but this publish
# target does not copy; without it the first request fails (DllNotFoundException).
foreach ($platform in "x86", "x64") {
    Copy-Item "$legacySource\Bonobo.Git.Server\bin\$platform" "$site\bin\$platform" -Recurse -Force
}
if (-not (Test-Path "$site\bin\x64\SQLite.Interop.dll")) { throw "SQLite.Interop.dll is not in the published site." }
# replay gets a copy of its own, as published; run-smoke.ps1 changes the one it runs.
Copy-Item $site "$Work\legacy-site" -Recurse
Done

Step "Record the smoke session with quelvo's recorder"
dotnet build "$quelvo\src\Quelvo.Recorder.Web\Quelvo.Recorder.Web.csproj" --configuration Release; Check "Building the recorder"
./tools/run-smoke.ps1 -App bonobo -Site $site -Database unused -NoDatabase -AppFolder Bonobo-Git-Server\smoke `
    -RecorderDll "$quelvo\src\Quelvo.Recorder.Web\bin\Release\net48\Quelvo.Recorder.Web.dll" -RecordTo "$Work\recording" `
    -RecorderTrace "$Work\recorder-trace.log" -RecordFields $recordFields -RecorderHashKey $env:QUELVO_HASH_KEY
$trace = Get-Content "$Work\recorder-trace.log" -ErrorAction SilentlyContinue | Where-Object { $_ -match "Quelvo recorder" }
if ($trace) { $trace; throw "The recorder traced errors." }
$exchanges = (Get-ChildItem "$Work\recording" -Filter *.json).Count
if ($exchanges -lt 20) { throw "The recording has $exchanges exchanges; the smoke session makes more." }
Copy-Item "$Work\recording" "$Out\recording" -Recurse
Done

Step "Migrate a copy with quelvo, apply the hand step, publish"
dotnet build "$quelvo\src\Quelvo.Cli\Quelvo.Cli.csproj" -c Release; Check "Building quelvo"
$migratedSource = "$Work\migrated-src"
Copy-Item "Bonobo-Git-Server" $migratedSource -Recurse
# With --build: the build loop's deterministic fixers settle its package downgrades (NU1605), as the eval does. It
# exits non-zero here because 99 of Bonobo's tests need a SQL Server, so the publish below is what must succeed.
dotnet run --project "$quelvo\src\Quelvo.Cli" -c Release --no-build -- migrate $migratedSource --build | Tee-Object -FilePath "$Out\migrate.txt"
Write-Host "quelvo migrate --build exited with $LASTEXITCODE."
./Bonobo-Git-Server/smoke/sign-in-hand-step.ps1 -Program "$migratedSource\Bonobo.Git.Server\Program.cs"
dotnet publish "$migratedSource\Bonobo.Git.Server\Bonobo.Git.Server.csproj" -c Release -o "$Work\migrated-site"; Check "Publishing the migrated app"
Done

Step "Replay"
$legacySite = "$Work\legacy-site"
# The legacy copy as run-smoke.ps1 ran it: errors shown, as the migrated side's CustomErrors:Mode below.
$configPath = Join-Path $legacySite "Web.config"
$config = (Get-Content $configPath -Raw) -replace '<customErrors[^>]*/>', '<customErrors mode="Off" />'
Set-Content $configPath $config -Encoding UTF8
$env:ASPNETCORE_ENVIRONMENT = "Replay"
$env:CustomErrors__Mode = "Off"
# Each side's repositories folder, compared before and after its pass. Bonobo creates it when it is missing; an
# empty one is there from the start so the comparison has a folder to read.
$legacyRepositories = "$legacySite\App_Data\Repositories"
$migratedRepositories = "$Work\migrated-site\App_Data\Repositories"
New-Item -ItemType Directory -Force $legacyRepositories, $migratedRepositories | Out-Null

$iisLog = "$Work\iisexpress-legacy.log"
$kestrelLog = "$Work\kestrel-migrated.log"
$processes = @{}
try {
    $processes.legacy = Start-Process "$env:ProgramFiles\IIS Express\iisexpress.exe" -ArgumentList "/path:`"$legacySite`"", "/port:$LegacyPort", "/systray:false" `
        -PassThru -RedirectStandardOutput $iisLog -WindowStyle Hidden
    $processes.migrated = Start-Process dotnet -ArgumentList "`"Bonobo.Git.Server.dll`"", "--urls", "http://localhost:$MigratedPort" -WorkingDirectory "$Work\migrated-site" `
        -PassThru -RedirectStandardOutput $kestrelLog -RedirectStandardError "$kestrelLog.err" -WindowStyle Hidden
    foreach ($side in @(@{ Name = "legacy"; Url = "http://localhost:$LegacyPort" }, @{ Name = "migrated"; Url = "http://localhost:$MigratedPort" })) {
        $up = $false
        foreach ($attempt in 1..30) {
            if ($processes[$side.Name].HasExited) { throw "The $($side.Name) app exited with code $($processes[$side.Name].ExitCode)." }
            try {
                $page = Invoke-WebRequest "$($side.Url)/Home/LogOn" -UseBasicParsing -TimeoutSec 60 -SkipHttpErrorCheck
                if ($page.StatusCode -ne 200) { throw "The $($side.Name) app's sign-in page answers $($page.StatusCode)." }
                $up = $true; break
            }
            catch [System.Net.Http.HttpRequestException] { Start-Sleep -Seconds 2 }
        }
        if (-not $up) { throw "The $($side.Name) app did not answer on $($side.Url)." }
        Write-Host "The $($side.Name) app is up on $($side.Url)."
    }

    dotnet run --project "$quelvo\src\Quelvo.Cli" -c Release --no-build -- replay "$Work\recording" `
        --legacy "http://localhost:$LegacyPort/" --migrated "http://localhost:$MigratedPort/" `
        --legacy-files $legacyRepositories --migrated-files $migratedRepositories `
        --sign-in (Join-Path $PSScriptRoot "replay-sign-in.json") `
        --accept (Join-Path $PSScriptRoot "replay-accept.json") `
        --out "$Out\result.json" 2>&1 | Tee-Object -FilePath "$Out\output.txt"
    $code = $LASTEXITCODE
    Write-Host "quelvo replay exited with $code."
    Set-Content "$Out\exit-code.txt" $code
    if ($code -ne 0 -and $code -ne 3) {
        $problems += "the replay could not be done (exit $code)"
    }
    else {
        $result = Get-Content "$Out\result.json" -Raw | ConvertFrom-Json
        $signIns = @($result.signIns)
        if ($signIns.Count -ne 2 -or @($signIns | Where-Object succeeded).Count -ne 2) {
            $problems += "expected a successful sign-in on each side, got $($signIns.Count) sign-ins, $(@($signIns | Where-Object succeeded).Count) successful"
        }
    }
}
finally {
    foreach ($process in $processes.Values) { if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force } }
    Write-Host "--- IIS Express (legacy)"; Get-Content $iisLog -Tail 15 -ErrorAction SilentlyContinue
    Write-Host "--- Kestrel (migrated)"; Get-Content $kestrelLog -Tail 40 -ErrorAction SilentlyContinue; Get-Content "$kestrelLog.err" -Tail 40 -ErrorAction SilentlyContinue
    Copy-Item $kestrelLog, "$kestrelLog.err" $Out -ErrorAction SilentlyContinue
}
Done

Set-Content "$Out\problems.txt" ($problems -join "`n")
if ($problems) { $problems | ForEach-Object { Write-Host "::error title=Bonobo replay::$_" }; exit 1 }
Write-Host "Bonobo replayed, signed in on both sides. Differences are in output.txt."
exit 0
