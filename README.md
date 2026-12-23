# BlenderControls

**English** · [简体中文](README.zh.md)　|　[Install](#install-the-plugin) · [Try it](#practice-with-a-box) · [Controls](#everyday-controls) · [Troubleshooting](#troubleshooting)

Want to see the back of a model? Press down on the mouse wheel and drag. Want to move the model? Click it, tap `G`, then move the mouse.

**BlenderControls** adds Blender-style controls to the **Kitbash Tool** in **AssetEditor** for Windows. Other editors keep their usual controls. You can use it without installing Blender.

## Install the plugin

Look in the bottom left of AssetEditor for your version. This guide uses **[AssetEditor v0.80](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.80)** and **BlenderControls 1.0.0**. The plugin list shows v0.80 as `0.80.0`. Still on v0.79? Use [BlenderControls 0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0).

**You can install it right inside AssetEditor.** If you already have an older version, [make a backup first](#updates-and-rollback).

1. Click **File → Settings** in the top left.
2. Click **Plugins**, then **Browse**.
3. Type `BlenderControls` in the search box. Click the row that appears below it.
4. On the right, check that the author is **Szy-Cathay** and the version is **1.0.0**. Click **Install**. If you have an older version, click **Update**.
5. Wait for **Needs a restart**, then click **Save** in the bottom right.
6. Save your work, close AssetEditor completely, then open it again.

<details>
<summary>Where is the Install button? Click for a screenshot</summary>

Select the row on the left. The button appears under the plugin details on the right. This screenshot uses the Chinese interface and shows **Update** (更新) where a first-time user sees **Install**.

![Plugin browser with search at the top, plugin details and action buttons on the right, and Save at the bottom](docs/images/plugin-browser.png)

</details>

<details>
<summary>Can't find the plugin? Click to install from a ZIP file</summary>

1. [Download blender-controls-1.0.0.zip](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.0.0/blender-controls-1.0.0.zip). Leave it in Downloads. **Keep it zipped.** You can skip the green Code button on GitHub.
2. In AssetEditor, click **File → Settings → Plugins → Browse**.
3. Click **Install from file…** in the top right. Select the ZIP you just downloaded and click **Open**.
4. When the plugin appears in the list of pending changes at the bottom, click **Save**. Close AssetEditor and open it again. It puts the files in the right place for you.

</details>

**Did it work?** Click **View → Blender Shortcuts…** at the top of the window. If you see a list of keys, the plugin has loaded. Close the list and give it a try.

## Practice with a box

Start in a blank tab. You can try everything here without opening a model file or saving anything.

1. Click **Tools → Kitbash Tool** at the very top of the window. A **Kitbash Tool** tab opens.
2. In the menu just below that tab, click **Debug → Geometry → Create box**. A little box appears in the middle of the grid.
3. Point at the box. **Press the mouse wheel down like a button** and move the mouse. You'll see different sides of the box. Let go of the wheel. The box is still in the same spot.
4. **Left-click the box once** and let go. Tap `G`, then move the mouse. The box follows your pointer.
5. Press `Esc` to put it back. Try again, but this time left-click to keep the box in its new spot. Press `Ctrl + Z` to undo the move.

![Kitbash with a practice box in the middle, colored axes and the X-Ray checkbox at the top right. The screenshot uses the Chinese interface.](docs/images/kitbash-box.png)

**Now make the box twice as big.** Select it and press `S` → `2` → `Enter`, one key at a time. Press `Ctrl + Z` to return it to its original size.

**Ready for your own model?** Click **File → Open** inside the Kitbash tab. Pick a model from the files you've loaded, such as a `.rigid_model_v2` file.

## Everyday controls

A `+` means hold the keys or buttons together. An arrow `→` means press one key, let go, then press the next.

### Look around

These controls move your view. **The wheel brings you closer. The `S` key changes the size of the model.**

| I want to… | What to do |
| --- | --- |
| Look around the model | Hold the wheel down and drag. No middle button? Hold `Alt` and drag with the left button |
| Slide the view sideways or up and down | Hold `Shift` and drag with the wheel pressed down, or hold `Alt` and drag with the right button |
| Zoom in or out | Scroll the wheel, or hold `Ctrl` and drag with the wheel pressed down. Drag up to get closer or down to move away |
| Center what I picked | Press `Ctrl + F` or the decimal point on the number pad |
| Look from the front, right or top | Click an axis on the colored ball at the top right, or press number pad `1`, `3` or `7`. Hold `Ctrl` with the number for the opposite side |
| Switch between perspective and orthographic views | Press number pad `5` to change whether distant objects look smaller |

### Pick what to change

Click an object to work on the whole thing. To change just part of it, press `Tab` to enter edit mode. Confirm your changes, then press `Tab` again to go back.

| I want to… | What to do |
| --- | --- |
| Pick a point, edge or face | In edit mode, press `1`, `2` or `3` **above the letters**, then left-click the part you want |
| Pick an area | Drag with the left button to draw a box. In edit mode, tap `W` to switch to a circle and paint with the left button. Tap `W` again to go back |
| Resize the circle | Press `+` or `-` on the number pad |
| Add or remove parts | Hold `Shift` while dragging a box to add parts, or `Ctrl` to remove them. Hold `Shift` and click one item to toggle it |
| Pick parts on the far side too | Check **X-Ray** at the top right. Uncheck it to pick only what you can see |

### Move, rotate and resize

Select something first. **Left-click or press `Enter` to keep a change. Right-click or press `Esc` to cancel.** After confirming, press `Ctrl + Z` to undo or `Ctrl + Shift + Z` to redo.

| I want to… | What to do |
| --- | --- |
| Move, rotate or resize | Tap `G`, `R` or `S`, then move the mouse. Tap `R` twice to rotate freely |
| Move in one direction | Press `G` → `X`, then move the mouse. You can also use `Y` or `Z` |
| Rotate exactly 45 degrees | Press `R` → `Z`, type `45`, then press `Enter` |
| Make small changes or move in steps | While moving the mouse, hold `Shift` to slow down or `Ctrl` to snap to fixed steps |
| Let the plugin do the math | Press `S`, type `=1/2`, then press `Enter` to make the object half its size |

**What about the two menus at the top right?** You can leave them at their defaults while you practice.

- **World / Local** sets the direction. Choose **World** to move along the scene's axes or **Local** to follow the object's own axes.
- **Object Center / Selection Center / World Origin** sets the point you rotate or scale around. Choose **Selection Center** to rotate around the middle of what you picked.

## Troubleshooting

- **No results, or only an older version?** Click **Refresh** beside the search box. Check your AssetEditor version in the bottom left. If the list won't load, try the ZIP instructions above.
- **ZIP won't install?** Check that the file is named `blender-controls-1.0.0.zip`. GitHub's `Source code` and `Code → Download ZIP` contain the project files. AssetEditor needs the plugin ZIP.
- **No shortcuts menu after restarting?** Open **File → Settings → Plugins → Installed**. Check both **Kitbash Tool** and **BlenderControls 1.0.0**. If you changed anything, click **Save** and restart. Both should now say **Loaded**. If you see a safe mode message, release `Shift` and start AssetEditor normally.
- **G does nothing?** Go back to Kitbash, left-click the model and keep the pointer over the model area. Try again. If it still doesn't move, check the modeling option below.
- **What happened to Q, W, E and R?** Blender-style modeling turns off those four original Kitbash tool shortcuts. You can still click the tools on the left. To get the old keys back, turn off the second option below.

### Keep only the controls you like

Click **View → BlenderControls…** at the top. All three boxes start checked. Click **Apply** to change the controls in open tabs right away.

![BlenderControls settings in Chinese, with all three options checked and Apply in the bottom right](docs/images/controls.png)

- **Enable Blender-style viewport navigation** controls how you look around, including dragging with the wheel pressed down.
- **Enable Blender-style Kitbash modeling** controls how you select and change things with keys like `Tab`, `G`, `R` and `S`.
- **Keep Alt mouse controls** lets you hold `Alt` and drag with the left or right button while navigation is on.

To turn the whole plugin off, go to **File → Settings → Plugins → Installed**, uncheck **BlenderControls**, click **Save** and restart AssetEditor.

## Updates and rollback

1. **Back up before updating.** Close AssetEditor. Press `Win + R`, type `%USERPROFILE%\AssetEditor` and press `Enter`. Copy `ApplicationSettings.json` and the `blender-controls` folder inside `Plugins` to a backup folder on your desktop.
2. **Update.** Reopen AssetEditor and follow the [installation steps](#install-the-plugin), choosing **Update**. Avoid loading the old `ae-blender-controls` test build alongside this plugin.
3. **Go back to an older version.** Close AssetEditor. Move the current `blender-controls` folder outside `Plugins`, then copy the backed-up folder back into `Plugins`. Start the matching version of AssetEditor. You can usually leave the settings file alone. It contains other preferences too.

<details>
<summary>Developer reference · Manual installation, verification and local builds</summary>

For a locally built ZIP with a top-level `blender-controls/` folder, close AssetEditor, back up and move out the old version, then put that folder in `%USERPROFILE%\AssetEditor\Plugins\`. Check that `blender-controls\plugin.json` sits next to `Editors.BlenderControls.dll`. The GitHub release ZIP has `plugin.json` at the root. Use **Install from file** for that ZIP.

[Release 1.0.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.0.0) · [Build provenance](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/80907472) · [Plugin list](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json) · [Host source c4e82b8](https://github.com/donkeyProgramming/TheAssetEditor/tree/c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd)

Release ZIP SHA-256 `08668D62C13F567B9FFF6C88665CD79ABC45A6836827738DB3E9848BD85E4C81`. Plugin ID `blender-controls` depends on the built-in `kitbash` plugin.

To reproduce the release, check out `v1.0.0` and run `git submodule update --init`. Run `run.cmd --build-only` to build or `run.cmd` to build and launch. The launcher sets `ASSETEDITOR_PLUGIN_PATHS` only for the child process. AssetEditor also reads installed plugins. Run `dotnet test BlenderControls.sln -c Release` for the test suite. See [build instructions (中文)](TECHNICAL.md#依赖与本地重建).

</details>

[Technical notes (中文)](TECHNICAL.md) · [Progress (中文)](PROGRESS.md) · [MIT license](LICENSE)
