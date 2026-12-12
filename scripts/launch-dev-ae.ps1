[CmdletBinding()]
param(
    [string]$AeExePath = (Join-Path $PSScriptRoot '../TheAssetEditor/AssetEditor/bin/Release/net10.0-windows/AssetEditor.exe'),
    [string]$PluginPath = (Join-Path $PSScriptRoot '../DevPlugins/blender-controls'),
    [switch]$ValidateOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$pluginRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$exe = Get-Item -LiteralPath $AeExePath
if ($exe.PSIsContainer -or $exe.Name -ine 'AssetEditor.exe' -or ($exe.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'AeExePath must point to AssetEditor.exe.'
}
$baseline = & (Join-Path $PSScriptRoot 'Get-BlenderControlsHost.ps1') -BinDir $exe.DirectoryName
$output = (Resolve-Path -LiteralPath $PluginPath).Path
$prefix = $pluginRoot.TrimEnd('\') + '\'
if (!$output.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $output -PathType Container)) {
    throw 'PluginPath must be a directory inside the BlenderControls checkout.'
}
for ($folder = $output; $folder; $folder = Split-Path -Parent $folder) {
    if ((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "PluginPath goes through a reparse point. $folder"
    }
}
$manifestPath = Join-Path $output 'plugin.json'
$assemblyPath = Join-Path $output 'Editors.BlenderControls.dll'
foreach ($file in @($manifestPath, $assemblyPath)) {
    $item = Get-Item -LiteralPath $file
    if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Invalid plugin file. $file" }
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$project = Join-Path $pluginRoot 'Editors.BlenderControls/Editors.BlenderControls.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
$dllVersion = ((Get-Item -LiteralPath $assemblyPath).VersionInfo.ProductVersion -split '\+', 2)[0]
if ($manifest.id -cne 'blender-controls' -or $manifest.name -cne 'BlenderControls' -or $manifest.entryAssembly -cne 'Editors.BlenderControls.dll' -or
    $manifest.assetEditorVersion -cne $baseline.Version -or $manifest.version -cne $version -or $dllVersion -cne $version -or
    $manifest.dependsOn -isnot [Array] -or $manifest.dependsOn.Count -ne 1 -or $manifest.dependsOn[0] -cne 'kitbash') {
    throw "Expected BlenderControls $version for AE $($baseline.Version) with only the kitbash dependency."
}

$result = [ordered]@{
    Host = $exe.FullName
    HostCommit = $baseline.Commit
    KitbashVersion = $baseline.KitbashVersion
    PluginPath = $output
    PluginVersion = $manifest.version
    PluginSHA256 = (Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
}
if ($ValidateOnly) { return [pscustomobject]$result }

# The dev folder has priority. AE also scans installed plugins and applies queued changes before loading.
$pending = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AssetEditor/PluginChanges/Pending'
if ((Test-Path -LiteralPath $pending) -and (Get-ChildItem -LiteralPath $pending -Force)) {
    throw 'Plugin changes are pending. Resolve them separately before testing.'
}
if (Get-Process -Name AssetEditor -ErrorAction SilentlyContinue) {
    throw 'Close the running AssetEditor before starting a dev instance.'
}

$start = [Diagnostics.ProcessStartInfo]::new()
$start.FileName = $exe.FullName
$start.WorkingDirectory = $exe.DirectoryName
$start.UseShellExecute = $false
$start.EnvironmentVariables['ASSETEDITOR_PLUGIN_PATHS'] = $output
$result['ProcessId'] = ([Diagnostics.Process]::Start($start)).Id
[pscustomobject]$result
