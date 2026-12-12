@echo off
setlocal
cd /d "%~dp0"
if not exist "TheAssetEditor\Editors\Plugin.props" (
    echo Run git submodule update --init --depth 1 first.
    exit /b 1
)
dotnet build TheAssetEditor\AssetEditor\AssetEditor.csproj -c Release -clp:ErrorsOnly || exit /b 1
dotnet build BlenderControls.sln -c Release -clp:ErrorsOnly || exit /b 1
if /I "%~1"=="--build-only" exit /b 0
where /q pwsh.exe
if not errorlevel 1 (
    pwsh.exe -NoProfile -File scripts\launch-dev-ae.ps1
    if errorlevel 1 exit /b 1
    exit /b 0
)
rem Windows PowerShell may disallow running .ps1 files. Keep this launch local to the new process.
powershell.exe -NoProfile -NonInteractive -Command ^
  "$ErrorActionPreference='Stop'; $dir=Join-Path $PWD 'TheAssetEditor\AssetEditor\bin\Release\net10.0-windows';" ^
  "$plugin=Join-Path $PWD 'DevPlugins\blender-controls'; $meta=Get-Content -Raw -LiteralPath (Join-Path $plugin 'plugin.json') | ConvertFrom-Json;" ^
  "if ($meta.id -cne 'blender-controls' -or $meta.name -cne 'BlenderControls' -or $meta.dependsOn -notcontains 'kitbash') {throw 'Unexpected plugin metadata.'};" ^
  "$pending=Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AssetEditor\PluginChanges\Pending';" ^
  "if ((Test-Path -LiteralPath $pending) -and (Get-ChildItem -LiteralPath $pending -Force)) {throw 'Pending plugin changes.'};" ^
  "if (Get-Process -Name AssetEditor -ErrorAction SilentlyContinue) {throw 'Close AssetEditor first.'};" ^
  "$start=[Diagnostics.ProcessStartInfo]::new((Join-Path $dir 'AssetEditor.exe')); $start.WorkingDirectory=$dir; $start.UseShellExecute=$false;" ^
  "$start.EnvironmentVariables['ASSETEDITOR_PLUGIN_PATHS']=$plugin; [void][Diagnostics.Process]::Start($start)"
exit /b %errorlevel%
