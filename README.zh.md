# BlenderControls

[English](README.md) · **简体中文**

在 AssetEditor 的 **Kitbash** 视口里使用 Blender 式导航和建模。可以用中键环绕模型、单独选边、圈选和穿透选取，也可以直接键入精确的变换数值。其他编辑器沿用原生操作。

**版本 1.0.0** · 插件 ID 为 `blender-controls`，需要 [Windows 版 AssetEditor v0.80](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.80) 和启用的内置 `kitbash`。对应[宿主源码 c4e82b8](https://github.com/donkeyProgramming/TheAssetEditor/tree/c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd)，清单中的宿主版本为 `0.80.0`。

## 常用操作

| 操作 | 按键或鼠标 |
| --- | --- |
| 环绕、平移 | 中键拖动、Shift + 中键拖动 |
| 缩放 | 滚轮或 Ctrl + 中键。向上拉近，向下拉远 |
| 轴向视图 | 轻点右上角轴球，或按小键盘 1、3、7。按住 Ctrl 查看反向 |
| 聚焦选区、切换投影 | 小键盘小数点或 Ctrl + F、小键盘 5 |
| 对象与编辑模式 | Tab 切换，编辑模式按 1、2、3 分别选点、边、面 |
| 移动、旋转、轨迹球旋转、缩放 | G、R、连续两次 R、S |
| 锁轴、精调、吸附 | X/Y/Z、Shift、Ctrl |
| 数值与表达式 | 输入数字或用 `=` 开始表达式。Enter 或左键确认，Esc 或右键取消 |
| 框选与圈选 | 编辑模式按 W 切换，小键盘 +/− 调整圈选半径 |
| 追加、减选、穿透 | Shift、Ctrl、顶部工具栏的 X-Ray 开关 |
| 撤销、重做 | Ctrl + Z、Ctrl + Shift + Z |

在 **视图 → BlenderControls…** 调整导航、Kitbash 建模和保留 Alt 鼠标操作。三个选项默认开启，点击「应用」后当前标签页立即生效。**视图 → Blender 快捷键…** 提供完整按键表。启用建模时，Kitbash 窗口屏蔽原生 Q/W/E/R 工具快捷键，左侧工具栏仍可点击。

## 获取、安装与回退

**[下载 BlenderControls 1.0.0（Windows）](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.0.0/blender-controls-1.0.0.zip)** · [发布说明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.0.0) · [本地重建](TECHNICAL.md#依赖与本地重建)

正式 ZIP 的 SHA-256 为 `08668D62C13F567B9FFF6C88665CD79ABC45A6836827738DB3E9848BD85E4C81`。[构建来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/80907472)

- 升级前将配置和原插件备份到 Plugins 目录外。新版沿用独立版的 ID 和设置。
- 在 AE 的「设置 → 插件 → 浏览」中搜索 **BlenderControls**。确认[插件市场](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json)显示版本 **1.0.0**、适配版本 **0.80.0**，点击「安装」或「更新」，然后重启 AE。列表仍显示旧版时，点击「刷新」。
- 使用正式 ZIP 安装时，在同一页点击「从文件安装」，直接选中 `blender-controls-1.0.0.zip` 并重启 AE。发布包根目录包含 `plugin.json`。
- **本机手动包** 内含 `blender-controls/` 目录。先关闭 AE，将已安装的旧版备份到 Plugins 目录外，再把手动包解压到 `%USERPROFILE%\AssetEditor\Plugins\`。最终应为 `%USERPROFILE%\AssetEditor\Plugins\blender-controls\plugin.json`，与 `Editors.BlenderControls.dll` 同级。
- 在「设置 → 插件 → 已安装」确认 **BlenderControls 1.0.0** 和 Kitbash 已启用。不要同时加载旧测试版 `ae-blender-controls`。
- 回退时关闭 AE，将当前插件目录移出 Plugins，再还原备份。仅需停用时，在「已安装」中关闭后重启 AE。

## 本地开发

重建发布版时，先检出 `v1.0.0` 并运行 `git submodule update --init`。运行 `run.cmd --build-only` 仅构建，运行 `run.cmd` 构建并启动。启动命令只给本次 AE 子进程设置 `ASSETEDITOR_PLUGIN_PATHS`，AE 仍会读取已安装插件。用 `dotnet test BlenderControls.sln -c Release` 执行测试。

[技术手册](TECHNICAL.md) · [进度与验收](PROGRESS.md) · [MIT 许可](LICENSE)
