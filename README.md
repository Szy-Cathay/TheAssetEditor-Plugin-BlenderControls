# BlenderControls

**English** · [简体中文](README.zh.md)

Use Blender-style navigation and modeling in AssetEditor's **Kitbash** viewport. Orbit a model with the middle mouse button, select edges independently, or type a precise transformation without leaving the viewport. Other editors keep their usual controls.

**Version 0.1.0** · ID `blender-controls` · Requires the built-in `kitbash` plugin on Windows. The verified host baseline is [AssetEditor 0.79.0 at a75b9511d](https://github.com/donkeyProgramming/TheAssetEditor/tree/a75b9511d7c9af00b74640695cb1a8b5098e490a). The older [v0.79 download](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.79) lacks the required plugin interfaces.

## Controls

| Action | Input |
| --- | --- |
| Orbit, pan, zoom | Middle drag, Shift + middle drag, Ctrl + middle drag (up zooms in) or wheel |
| Switch views | Click the axis gizmo or use Numpad 1, 3, 7. Hold Ctrl for the opposite view |
| Frame selection, toggle projection | Numpad decimal or Ctrl + F, Numpad 5 |
| Edit mode, vertex, edge, face | Tab, then 1, 2 or 3 |
| Move, rotate, trackball, scale | G, R, R twice, S |
| Constrain, fine tune, snap | X/Y/Z, Shift, Ctrl |
| Enter a value or expression | Type a number or start with `=`. Enter confirms and Esc cancels |
| Box or circle select | W in edit mode. Numpad +/− adjusts the circle |
| Add, subtract, select through | Shift, Ctrl, or the X-Ray toggle on the toolbar |
| Undo, redo | Ctrl + Z, Ctrl + Shift + Z |

Open **View → BlenderControls…** to change navigation, modeling and Alt mouse controls. All three start enabled. **Apply** affects open Kitbash tabs immediately. **View → Blender Shortcuts…** shows the full key map. While modeling is enabled, native Q/W/E/R tool shortcuts are suppressed in Kitbash. The toolbar remains available.

## Install and roll back

**[Download BlenderControls 0.1.0 for Windows](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v0.1.0/blender-controls-0.1.0.zip)** · [Release notes](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0) · [Build from source](TECHNICAL.md#依赖与本地重建)

The SHA-256 of `blender-controls-0.1.0.zip` from GitHub is `624a136acccc4a7e28cadb8f8f22673c964365a5b0504ade009ce3ed8759c106`.

- Select the downloaded ZIP in **Settings → Plugins → Browse → Install from file**, then restart AssetEditor. After listing, the plugin can also be installed from [the AssetEditor plugin directory](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/).
- For a manual build, close AssetEditor. Back up any previous plugin outside the Plugins folder. Extract the ZIP containing the `blender-controls/` folder into `%USERPROFILE%\AssetEditor\Plugins\`. The final path must be `%USERPROFILE%\AssetEditor\Plugins\blender-controls\plugin.json`, alongside `Editors.BlenderControls.dll`.
- Confirm **BlenderControls 0.1.0** and **Kitbash Tool** in **Settings → Plugins → Installed**. Do not load the earlier `ae-blender-controls` test build alongside this plugin. The new ID starts with its own settings.
- To roll back, close the app, move the current folder out of Plugins and restore the backup. To disable only, switch off the plugin in **Installed** and restart.

## Development

Clone with submodules, then run `run.cmd --build-only` to build or `run.cmd` to build and launch a development instance. The launcher sets `ASSETEDITOR_PLUGIN_PATHS` for the child process. AssetEditor also reads installed plugins. Run `dotnet test BlenderControls.sln -c Release` for the test suite.

[Technical notes (中文)](TECHNICAL.md) · [Progress (中文)](PROGRESS.md) · [MIT license](LICENSE)
