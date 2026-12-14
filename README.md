# BlenderControls

**English** · [简体中文](README.zh.md)

Use Blender-style navigation and modeling in AssetEditor's **Kitbash** viewport. Orbit a model with the middle mouse button, select edges independently, or type a precise transformation without leaving the viewport. Other editors keep their usual controls.

**Version 1.0.0** · ID `blender-controls` · Requires [AssetEditor v0.80 for Windows](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.80) with the built-in `kitbash` plugin enabled. The manifest targets `0.80.0` at [host commit c4e82b8](https://github.com/donkeyProgramming/TheAssetEditor/tree/c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd).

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

**[Download BlenderControls 1.0.0 for Windows](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.0.0/blender-controls-1.0.0.zip)** · [Release notes](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.0.0) · [Build from source](TECHNICAL.md#依赖与本地重建)

ZIP SHA-256 `08668D62C13F567B9FFF6C88665CD79ABC45A6836827738DB3E9848BD85E4C81` · [Build provenance](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/80907472)

- Before upgrading, back up your settings and existing plugin outside the Plugins folder. The standalone plugin retains its ID and settings.
- In **Settings → Plugins → Browse**, search for **BlenderControls**. Check that the [plugin list](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json) offers **1.0.0** for **0.80.0**. Click **Install** or **Update** and restart AssetEditor. If the list is out of date, click **Refresh**.
- To install from the release ZIP, choose **Install from file** on the same tab, select `blender-controls-1.0.0.zip` and restart AssetEditor. The ZIP contains `plugin.json` at the root.
- For a manual build, close AssetEditor. Back up any previous plugin outside the Plugins folder. Extract the ZIP containing the `blender-controls/` folder into `%USERPROFILE%\AssetEditor\Plugins\`. The final path must be `%USERPROFILE%\AssetEditor\Plugins\blender-controls\plugin.json`, alongside `Editors.BlenderControls.dll`.
- Confirm **BlenderControls 1.0.0** and **Kitbash Tool** in **Settings → Plugins → Installed**. Do not load the earlier `ae-blender-controls` test build alongside it.
- To roll back, close the app, move the current folder out of Plugins and restore the backup. To disable only, switch off the plugin in **Installed** and restart.

## Development

To reproduce the release, check out `v1.0.0` and run `git submodule update --init`. Run `run.cmd --build-only` to build or `run.cmd` to build and launch a development instance. The launcher sets `ASSETEDITOR_PLUGIN_PATHS` for the child process. AssetEditor also reads installed plugins. Run `dotnet test BlenderControls.sln -c Release` for the test suite.

[Technical notes (中文)](TECHNICAL.md) · [Progress (中文)](PROGRESS.md) · [MIT license](LICENSE)
