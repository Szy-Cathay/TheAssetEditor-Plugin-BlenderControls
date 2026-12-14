# Local archives only. -Candidate tests the flat installer layout without publishing or attesting it.
[CmdletBinding()]
param([switch]$NoRestore, [switch]$Candidate)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$pluginRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$rootPrefix = $pluginRoot.TrimEnd('\') + '\'
$project = Join-Path $pluginRoot 'Editors.BlenderControls/Editors.BlenderControls.csproj'
$pluginId = 'blender-controls'
$assembly = 'Editors.BlenderControls'
$output = Join-Path $pluginRoot "DevPlugins/$pluginId"
$version = ([xml](Get-Content -LiteralPath $project -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
if ($version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-test\.[1-9][0-9]*)?$') {
    throw "Expected MAJOR.MINOR.PATCH or MAJOR.MINOR.PATCH-test.N. Found $version."
}

function Assert-PluginPath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the plugin workspace. $full"
    }
    for ($current = $full; $current; $current = Split-Path -Parent $current) {
        $item = Get-Item -LiteralPath $current -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Path goes through a reparse point. $current"
        }
        if ($current -eq $pluginRoot) { break }
    }
}


$packages = Join-Path $pluginRoot 'packages'
$destinationDir = if ($Candidate -or $version.Contains('-test.')) { Join-Path $packages 'test' } else { $packages }
$suffix = if ($Candidate) { '-candidate' } else { '' }
$entryPrefix = if ($Candidate) { '' } else { "$pluginId/" }
$destination = Join-Path $destinationDir "$pluginId-$version$suffix.zip"
$runDir = Join-Path $packages ("_staging/" + [Guid]::NewGuid().ToString('N'))
$hostRoot = Join-Path $pluginRoot 'TheAssetEditor'
$hostBin = Join-Path $hostRoot 'AssetEditor/bin/Release/net10.0-windows'
foreach ($path in @($hostBin, $output, $destination, $runDir)) { Assert-PluginPath $path }
if (Test-Path -LiteralPath $destination) { throw "Refusing to overwrite $destination" }

$hostInfo = & (Join-Path $PSScriptRoot 'Get-BlenderControlsHost.ps1') -BinDir $hostBin
$sourceCommit = git -C $hostRoot rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $sourceCommit -cne $hostInfo.Commit) { throw 'Check the AssetEditor submodule and Release host.' }
$hostVersion = $hostInfo.Version
$solution = Join-Path $pluginRoot 'BlenderControls.sln'
$buildArgs = @('build', $solution, '-c', 'Release', '-m:1')
if ($NoRestore) { $buildArgs += '--no-restore' }
& dotnet @buildArgs
if ($LASTEXITCODE) { throw 'Release build failed.' }
& dotnet test $solution -c Release --no-build -m:1
if ($LASTEXITCODE) { throw 'Plugin tests failed.' }

$baseline = & (Join-Path $PSScriptRoot 'launch-dev-ae.ps1') -ValidateOnly
$files = @("$assembly.dll", "$assembly.deps.json", "$assembly.pdb", 'plugin.json')
$entries = @(Get-ChildItem -LiteralPath $output -Force)
if ($entries.Count -ne $files.Count) { throw "Unexpected extra or missing entries under $output" }
foreach ($name in $files) {
    $path = Join-Path $output $name
    Assert-PluginPath $path
    $file = Get-Item -LiteralPath $path
    if ($file.PSIsContainer -or $file.Length -eq 0 -or $file.Name -cne $name) { throw "Invalid output file: $path" }
}
$tested = Join-Path $pluginRoot "Test.BlenderControls/bin/Release/net10.0-windows/$assembly.dll"
if ((Get-FileHash -LiteralPath $tested).Hash -cne $baseline.PluginSHA256) { throw 'The tested DLL differs from the one to pack.' }

$layout = Join-Path $runDir $pluginId
$stagedZip = Join-Path $runDir "$pluginId-$version.zip"
$readback = Join-Path $runDir 'readback'
New-Item -ItemType Directory -Path $layout, $readback, $destinationDir -Force | Out-Null
try {
    foreach ($name in $files) { Copy-Item -LiteralPath (Join-Path $output $name) -Destination $layout }
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open($stagedZip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in $files) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, (Join-Path $layout $name), "$entryPrefix$name", [IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally { $zip.Dispose() }
    $zip = [IO.Compression.ZipFile]::OpenRead($stagedZip)
    try {
        if ($zip.Entries.Count -ne $files.Count) { throw 'Unexpected ZIP entries.' }
        foreach ($name in $files) {
            if ($null -eq $zip.GetEntry("$entryPrefix$name")) { throw "Missing ZIP entry. $entryPrefix$name" }
        }
    } finally { $zip.Dispose() }
    Expand-Archive -LiteralPath $stagedZip -DestinationPath $readback
    $readbackDir = $readback
    if (!$Candidate) {
        $roots = @(Get-ChildItem -LiteralPath $readback -Force)
        if ($roots.Count -ne 1 -or !$roots[0].PSIsContainer -or $roots[0].Name -cne $pluginId) {
            throw 'The ZIP must have a single top-level plugin directory.'
        }
        $readbackDir = $roots[0].FullName
    }
    $entries = @(Get-ChildItem -LiteralPath $readbackDir -Force)
    if ($entries.Count -ne $files.Count -or @($entries | Where-Object { $_.PSIsContainer }).Count) {
        throw 'Unexpected files in the ZIP.'
    }
    foreach ($name in $files) {
        $expected = (Get-FileHash -LiteralPath (Join-Path $layout $name) -Algorithm SHA256).Hash
        $actual = (Get-FileHash -LiteralPath (Join-Path $readbackDir $name) -Algorithm SHA256).Hash
        if ($expected -ne $actual) { throw "ZIP readback differs. $name" }
    }
    & (Join-Path $PSScriptRoot 'launch-dev-ae.ps1') -PluginPath $readbackDir -ValidateOnly | Out-Null
    $hash = (Get-FileHash -LiteralPath $stagedZip -Algorithm SHA256).Hash
    Assert-PluginPath $destination
    [IO.File]::Move($stagedZip, $destination)
    if ((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -cne $hash) {
        throw "ZIP SHA-256 differs after delivery. $destination"
    }
    Write-Host "SHA-256 $hash"
    [pscustomobject]@{
        Path = $destination
        Version = $version
        AssetEditorVersion = $hostVersion
        AssetEditorCommit = $baseline.HostCommit
        SHA256 = $hash
    }
} finally {
    Assert-PluginPath $runDir
    if (Test-Path -LiteralPath $runDir -PathType Container) {
        Remove-Item -LiteralPath $runDir -Recurse -Force
    }
}
