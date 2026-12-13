# Switches Quelvo's recorder on in a published site by changing only files in that folder (quelvo ADR 0021):
# copies Quelvo.Recorder.Web.dll into bin, registers the module, points it at a folder, sends its trace output to a
# file, and adds the CI-only probe handler. The app's source is not touched.
#   ./enable-recorder.ps1 -Site C:\temp\site -RecorderDll C:\quelvo\...\Quelvo.Recorder.Web.dll -RecordTo C:\temp\recording -TraceLog C:\temp\recorder-trace.log -KeepFields "Name,Price"
param(
    [Parameter(Mandatory)][string]$Site,
    [Parameter(Mandatory)][string]$RecorderDll,
    [Parameter(Mandatory)][string]$RecordTo,
    [Parameter(Mandatory)][string]$TraceLog,
    [string]$KeepFields,        # the app's scrubbing allow-list (quelvo ADR 0023); unset keeps no field
    [string]$HashKey            # Quelvo.Recorder:HashKey, so replay can match recorded users (quelvo ADR 0038); unset is random
)
$ErrorActionPreference = "Stop"

Copy-Item $RecorderDll (Join-Path $Site "bin") -Force
Copy-Item (Join-Path $PSScriptRoot "QuelvoProbe.ashx") $Site -Force
Copy-Item (Join-Path $PSScriptRoot "QuelvoProbe.txt") $Site -Force
New-Item -ItemType Directory -Force $RecordTo | Out-Null

$configPath = Join-Path $Site "Web.config"
[xml]$config = Get-Content $configPath -Raw
$root = $config.DocumentElement

function Get-OrAdd([System.Xml.XmlElement]$parent, [string]$name) {
    $child = $parent.SelectSingleNode($name)
    if (-not $child) { $child = $parent.AppendChild($config.CreateElement($name)) }
    $child
}

$appSettings = Get-OrAdd $root "appSettings"
$settings = [ordered]@{ "Quelvo.Recorder:Directory" = $RecordTo }
if ($KeepFields) { $settings["Quelvo.Recorder:KeepFields"] = $KeepFields }
if ($HashKey) { $settings["Quelvo.Recorder:HashKey"] = $HashKey }
foreach ($key in $settings.Keys) {
    $setting = $config.CreateElement("add")
    $setting.SetAttribute("key", $key)
    $setting.SetAttribute("value", $settings[$key])
    $appSettings.AppendChild($setting) | Out-Null
}

$modules = Get-OrAdd (Get-OrAdd $root "system.webServer") "modules"
$module = $config.CreateElement("add")
$module.SetAttribute("name", "QuelvoRecorder")
$module.SetAttribute("type", "Quelvo.Recorder.Web.RecordingHttpModule, Quelvo.Recorder.Web")
$modules.AppendChild($module) | Out-Null

# The module traces its own failures and drops the exchange; without a listener they would vanish.
$listeners = Get-OrAdd (Get-OrAdd (Get-OrAdd $root "system.diagnostics") "trace") "listeners"
$listeners.ParentNode.SetAttribute("autoflush", "true")
$listener = $config.CreateElement("add")
$listener.SetAttribute("name", "QuelvoRecorderTrace")
$listener.SetAttribute("type", "System.Diagnostics.TextWriterTraceListener")
$listener.SetAttribute("initializeData", $TraceLog)
$listeners.AppendChild($listener) | Out-Null

$config.Save($configPath)
Write-Host "Recorder enabled in $Site, recording to $RecordTo."
