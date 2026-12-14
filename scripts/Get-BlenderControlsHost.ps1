[CmdletBinding()]
param([Parameter(Mandatory)] [string]$BinDir)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$revision = 'c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd'
$exe = Get-Item -LiteralPath (Join-Path $BinDir 'AssetEditor.exe')
$version = ($exe.VersionInfo.ProductVersion -split '\+', 2)[0]
if ($version -cne '0.80.0' -or $exe.VersionInfo.FileVersion -cne '0.80.0.0') {
    throw "Expected AssetEditor v0.80. Found $($exe.VersionInfo.ProductVersion)."
}
$kitbashDir = Join-Path $BinDir 'Plugins/kitbash'
$kitbash = Get-Content -LiteralPath (Join-Path $kitbashDir 'plugin.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($kitbash.id -cne 'kitbash' -or $kitbash.entryAssembly -cne 'Editors.KitbasherEditor.dll' -or
    $kitbash.assetEditorVersion -cne $version) {
    throw 'The Kitbash manifest does not match AssetEditor.'
}

# AssetEditor_080.rar bundles the managed host in the EXE. Local builds have loose assemblies.
$files = @('AssetEditor.exe', 'Plugins/kitbash/Editors.KitbasherEditor.dll')
if (Test-Path -LiteralPath (Join-Path $BinDir 'AssetEditor.dll') -PathType Leaf) {
    $files += @('AssetEditor.dll', 'AssetEditor.Hosting.dll', 'GameWorld.Core.dll',
        'Shared.Core.dll', 'Shared.CoreLog.dll', 'Shared.Ui.dll', 'Editors.Shared.Core.dll')
} else {
    if ((Get-FileHash -LiteralPath $exe.FullName).Hash -cne 'E21A140106A6C6D11B691FA7C27ECDB8FD3391DA0D1110691CFCD0E149EEBD5B' -or
        (Get-FileHash -LiteralPath (Join-Path $kitbashDir 'Editors.KitbasherEditor.dll')).Hash -cne '8AA3392538C403F4B3D1517B0482E30E8113804218FCEA6E424CE56EDC0FBFAE') {
        throw 'Expected the official v0.80 single-file host and its matching Kitbash plugin.'
    }
}
foreach ($name in $files) {
    $file = Get-Item -LiteralPath (Join-Path $BinDir $name)
    $parts = $file.VersionInfo.ProductVersion -split '\+', 2
    if ($parts.Count -ne 2 -or $parts[1] -cne $revision) {
        throw "Expected AE revision $revision for $name. Found $($file.VersionInfo.ProductVersion)."
    }
}

[pscustomobject]@{ Version = $version; Commit = $revision; KitbashVersion = $kitbash.version }
