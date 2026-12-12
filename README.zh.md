# BlenderControls

[English](README.md) · **简体中文**

在 AssetEditor 的 **Kitbash** 视口里使用 Blender 式导航和建模。可以用中键环绕模型、单独选边、圈选和穿透选取，也可以直接键入精确的变换数值。其他编辑器沿用原生操作。

**版本 0.1.0** · 插件 ID 为 `blender-controls`，依赖 Windows 版 AE 自带的 `kitbash`。当前验证基线为 [AssetEditor 0.79.0 的 a75b9511d 提交](https://github.com/donkeyProgramming/TheAssetEditor/tree/a75b9511d7c9af00b74640695cb1a8b5098e490a)。较早的 [v0.79 下载版](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.79) 缺少所需接口，同名版本需要核对提交。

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

**[下载 BlenderControls 0.1.0（Windows）](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v0.1.0/blender-controls-0.1.0.zip)** · [发布说明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0) · [本地重建](TECHNICAL.md#依赖与本地重建)

GitHub 发布包 `blender-controls-0.1.0.zip` 的 SHA-256 为 `624a136acccc4a7e28cadb8f8f22673c964365a5b0504ade009ce3ed8759c106`。

- **市场或 GitHub Release** 的 ZIP 根目录直接包含 `plugin.json`。在 AE 的「设置 → 插件 → 浏览」中选择「从文件安装」，直接选中下载的 ZIP 并重启 AE。上架后也可从[插件目录](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/)查找。
- **本机手动包** 内含 `blender-controls/` 目录。先关闭 AE，将已安装的旧版备份到 Plugins 目录外，再把手动包解压到 `%USERPROFILE%\AssetEditor\Plugins\`。最终应为 `%USERPROFILE%\AssetEditor\Plugins\blender-controls\plugin.json`，与 `Editors.BlenderControls.dll` 同级。
- 在「设置 → 插件 → 已安装」确认 **BlenderControls 0.1.0** 和 Kitbash 已启用。不要同时加载旧测试版 `ae-blender-controls`。新 ID 使用独立设置，首次启动恢复三个开关的默认值。
- 回退时关闭 AE，将当前插件目录移出 Plugins，再还原备份。仅需停用时，在「已安装」中关闭后重启 AE。

## 本地开发

克隆时包含子模块，运行 `run.cmd --build-only` 仅构建，运行 `run.cmd` 构建并启动。启动命令只给本次 AE 子进程设置 `ASSETEDITOR_PLUGIN_PATHS`，AE 仍会读取已安装插件。用 `dotnet test BlenderControls.sln -c Release` 执行测试。

[技术手册](TECHNICAL.md) · [进度与验收](PROGRESS.md) · [MIT 许可](LICENSE)
