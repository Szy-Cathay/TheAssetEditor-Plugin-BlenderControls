[CmdletBinding()]
param([Parameter(Mandatory)] [string]$BinDir)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Several incompatible AE builds report 0.79.0. Check the source revision in each binary as well.
$revision = 'a75b9511d7c9af00b74640695cb1a8b5098e490a'
$exe = Get-Item -LiteralPath (Join-Path $BinDir 'AssetEditor.exe')
$version = ($exe.VersionInfo.ProductVersion -split '\+', 2)[0]
$kitbashDir = Join-Path $BinDir 'Plugins/kitbash'
$kitbash = Get-Content -LiteralPath (Join-Path $kitbashDir 'plugin.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($kitbash.id -cne 'kitbash' -or $kitbash.entryAssembly -cne 'Editors.KitbasherEditor.dll' -or
    $kitbash.assetEditorVersion -cne $version) {
    throw 'The Kitbash manifest does not match AssetEditor.'
}

foreach ($name in @('AssetEditor.exe', 'AssetEditor.dll', 'AssetEditor.Hosting.dll', 'GameWorld.Core.dll',
        'Shared.Core.dll', 'Shared.CoreLog.dll', 'Shared.Ui.dll', 'Editors.Shared.Core.dll',
        'Plugins/kitbash/Editors.KitbasherEditor.dll')) {
    $file = Get-Item -LiteralPath (Join-Path $BinDir $name)
    $parts = $file.VersionInfo.ProductVersion -split '\+', 2
    if ($parts.Count -ne 2 -or $parts[1] -cne $revision) {
        throw "Expected AE revision $revision for $name. Found $($file.VersionInfo.ProductVersion)."
    }
}

[pscustomobject]@{ Version = $version; Commit = $revision; KitbashVersion = $kitbash.version }
