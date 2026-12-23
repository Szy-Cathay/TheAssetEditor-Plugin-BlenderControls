# BlenderControls

[English](README.md) · **简体中文**　|　[安装](#安装插件) · [试一试](#拿小方块练手) · [常用操作](#常用操作) · [遇到问题](#遇到问题)

想看模型的背面？按住鼠标滚轮，拖一拖。想在 Kitbash 里挪动模型？点一下模型，按 `G`，再移动鼠标。

**BlenderControls** 为 Windows 版 **AssetEditor** 提供 Blender 式视角导航。建模快捷键只在 **Kitbash 工具** 里生效。电脑上不用装 Blender。

**BlenderControls 1.1.0** 将导航扩展到 AE v0.80 自带的 9 个 3D 编辑器，包括 Kitbash 工具、骨架工具、关键帧编辑器、骑乘者动画编辑器、动画重定向工具、SuperView、BMD 编辑器、复合场景编辑器（CSC）和 VFX 编辑器。请保持 Kitbash 插件启用，无需打开 Kitbash 标签页。

本版按 AssetEditor v0.80 构建。v0.81 会提示插件按较早的版本构建。两个版本都已通过插件市场全新安装和从 1.0.0 升级的测试。

## 安装插件

先看 AssetEditor 窗口左下角。本教程用的是 **[AssetEditor v0.80](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.80)** 和 **BlenderControls 1.1.0**。列表里的 `0.80.0` 就是 v0.80。还在用 v0.79 的话，选 [BlenderControls 0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0)。

**第一次安装，直接在 AssetEditor 里点几下就行。** 已经装过旧版的朋友，请先[备份](#更新和回退)。

1. 点窗口左上角的 **文件 → 设置**。
2. 点 **插件**，再点 **浏览**。
3. 在搜索框里输入 `BlenderControls`，点一下下面搜到的那一行。
4. 看右边，确认作者是 **Szy-Cathay**，版本是 **1.1.0**。点 **安装**。装过旧版就点 **更新**。
5. 等到出现 **需要重启**，点右下角的 **保存**。
6. 保存手头的工作，关掉整个 AssetEditor，再打开它。

<details>
<summary>找不到安装按钮？点这里看图</summary>

先选左边那一行，右边的插件介绍下方就会出现 **安装** 按钮。

![插件浏览页显示 BlenderControls 1.1.0 未安装，右侧有安装按钮，右下角是保存](docs/images/plugin-browser.png)

已安装 1.0.0 时，同一位置会显示 **更新**。如果列表还停在旧版本，点搜索框右侧的 **刷新**。

![插件市场显示已安装 1.0.0，可更新至 1.1.0](docs/images/plugin-update.png)

</details>

<details>
<summary>搜不到插件？点这里用 ZIP 安装</summary>

1. [下载 blender-controls-1.1.0.zip](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.1.0/blender-controls-1.1.0.zip)，放在「下载」文件夹就行。**不要解压**，也不用点 GitHub 的绿色 Code 按钮。
2. 在 AssetEditor 里点 **文件 → 设置 → 插件 → 浏览**。
3. 点右上角的 **从文件安装…**，选中刚下载的 ZIP，点 **打开**。
4. 等窗口底部列出要安装的插件，点 **保存**，关掉整个 AssetEditor 再打开。程序会自己把文件放好。

</details>

**怎么知道装好了？** 点最上面的 **视图 → Blender 快捷键…**。能看到按键表，插件就加载好了。关掉按键表，下面试试手感。

## 拿小方块练手

不用先找模型文件。我们在一个空白标签页里做个小方块，练完可以直接关掉，不用保存。

1. 点窗口最上面的 **工具 → Kitbash 工具**。会打开一个叫 **Kitbash Tool** 的标签页。
2. 看标签页下面那排菜单，点 **调试 → 几何体 → 创建立方体**。网格中间会出现一个小方块。
3. 把鼠标放在方块上。像按按钮一样**按住滚轮**，移动鼠标。你会看到方块的其他几面。松开滚轮，方块还在原地。
4. **左键点一下方块**，松开鼠标。轻按一下 `G`，再移动鼠标。方块会跟着走。
5. 按 `Esc`，方块就回到原处。再试一次，这回点一下左键，方块就留在新位置。想退回去，按 `Ctrl + Z`。

![Kitbash 练习画面，中间是小方块，右上角有彩色方向球和 X-Ray 穿透开关](docs/images/kitbash-box.png)

**再试一次，把方块变成两倍大。** 选中方块，依次按 `S` → `2` → `Enter`。想缩回去就按 `Ctrl + Z`。

**换成自己的模型** 时，在 Kitbash 标签页里点 **文件 → 打开**，从已加载的资源中选一个模型，例如 `.rigid_model_v2` 文件。

## 常用操作

`+` 表示一起按，例如按住 `Shift` 再按滚轮。`→` 表示按完一个，松开，再按下一个。

### 看模型

这些操作只改变视角。在 Kitbash 里，**滚轮拉近画面，`S` 改变模型大小。**

| 想做什么 | 怎么做 |
| --- | --- |
| 绕着模型看 | 按住滚轮拖动。没有中键时，按住 `Alt` 用左键拖动 |
| 把画面挪到旁边 | 按住 `Shift` 和滚轮拖动，或按住 `Alt` 用右键拖动 |
| 拉近、拉远 | 滚动滚轮，或按住 `Ctrl` 和滚轮，向上拖近、向下拖远 |
| 让选中的部分回到画面中间 | 按 `Ctrl + F` 或小键盘的 `.` |
| 从正面、右面、上面看 | 点右上角彩色小球上的轴，或分别按小键盘的 `1`、`3`、`7`。按住 `Ctrl` 再按数字看反面 |
| 切换透视和正交 | 按小键盘的 `5`，看看远处的物体是显得更小，还是和近处一样大 |

VFX 需要先打开或新建特效。CSC 使用场景相机时，退出相机视图后即可继续自由导航。聚焦快捷键优先使用 3D 选区，也支持骨架工具的选中骨骼、SuperView 的空间标记和 CSC 的选中元素。没有可聚焦目标时视角不变。

### 选中要改的地方（仅 Kitbash）

左键点一下就能选中整个物体。只想改其中一部分，按 `Tab` 进入编辑模式，确认改动后再按 `Tab` 返回。

| 想做什么 | 怎么做 |
| --- | --- |
| 选一个点、一条边或一块面 | 编辑模式下按**字母上方**的 `1`、`2` 或 `3`，再左键点目标 |
| 一次选一片 | 按住左键拖出方框。在编辑模式按 `W` 换成圆圈，按住左键刷过去。再按 `W` 换回方框 |
| 调整圆圈大小 | 按小键盘的 `+` 或 `-` |
| 多选或少选 | 按住 `Shift` 拖框追加，按住 `Ctrl` 拖框减去。按住 `Shift` 点一下可切换那一项是否选中 |
| 连背面一起选 | 勾选画面右上角的 **X-Ray 穿透**。只想选看得见的部分就取消勾选 |

### 移动、旋转和缩放（仅 Kitbash）

先选好东西，再按键。**左键或 `Enter` 确认，右键或 `Esc` 取消。** 已经确认了，用 `Ctrl + Z` 撤销，`Ctrl + Shift + Z` 重做。

| 想做什么 | 怎么做 |
| --- | --- |
| 移动、旋转、改变大小 | 按 `G`、`R` 或 `S`，再移动鼠标。连续按两次 `R` 可以自由转动 |
| 只沿一个方向移动 | 按 `G` → `X`，再移动鼠标。也可以换成 `Y` 或 `Z` |
| 精确转 45 度 | 按 `R` → `Z`，输入 `45`，按 `Enter` |
| 慢慢调或一格一格地调 | 移动鼠标时按住 `Shift` 放慢，按住 `Ctrl` 按固定步长变化 |
| 让插件帮你算 | 按 `S`，输入 `=1/2`，按 `Enter`，物体就缩到原来的一半 |

**右上角两个下拉框怎么用？** 刚开始保留默认值就好。

- **世界 / 局部** 决定方向。选「世界」就沿场景的轴移动，选「局部」就沿物体自己的轴移动。
- **对象中心 / 选区中心 / 世界原点** 决定绕哪个点转、从哪个点缩放。想绕着选中的部分转，就选「选区中心」。

## 遇到问题

- **搜不到，或者只看到旧版？** 点搜索框右边的 **刷新**，再核对左下角的 AssetEditor 版本。列表下载失败时，可以用上面的 ZIP 安装。
- **ZIP 装不上？** 检查文件名是不是 `blender-controls-1.1.0.zip`。GitHub 的 `Source code` 和 `Code → Download ZIP` 都是源码，不能直接装。
- **重启后没有快捷键菜单？** 打开 **文件 → 设置 → 插件 → 已安装**。找到 **Kitbash Tool** 和 **BlenderControls 1.1.0**，两项都要勾选。改完点 **保存**，重启后看两项是否都显示 **已加载**。如果窗口提示安全模式，松开 `Shift` 再正常启动。
- **按 G 没反应？** 回到 Kitbash，左键点一下模型，让鼠标停在模型画面里再按。还不行就检查下面的建模开关。
- **原来的 Q、W、E、R 怎么变了？** 开启 Blender 建模后，Kitbash 会停用这四个原生工具快捷键。左侧工具按钮仍然能点。想恢复原来的按键，关掉下面第二项。

### 只用自己喜欢的操作

点最上面的 **视图 → BlenderControls…**。三个选项默认都开着，改完点 **应用**，当前标签页马上生效。

![BlenderControls 设置窗口，三个选项均已勾选，右下角是应用按钮](docs/images/controls.png)

- **启用 Blender 式视口导航** 管你怎么看模型，比如按住滚轮绕着看。
- **启用 Blender 式 Kitbash 建模操作** 管你怎么选和改模型，比如 `Tab`、`G`、`R`、`S`。
- **保留 Alt 鼠标操作** 让你在开启导航时也能用 `Alt` 加左键或右键拖动画面。

想完全停用插件，在 **文件 → 设置 → 插件 → 已安装** 里取消勾选 **BlenderControls**，点 **保存**，重启 AssetEditor。

## 更新和回退

1. **更新前备份。** 关掉 AssetEditor，按 `Win + R`，输入 `%USERPROFILE%\AssetEditor`，按 `Enter`。把 `ApplicationSettings.json` 和 `Plugins` 里的 `blender-controls` 文件夹复制到桌面上的备份文件夹。
2. **更新。** 重新打开 AssetEditor，按[安装步骤](#安装插件)点 **更新**。不要同时加载旧测试版 `ae-blender-controls`。
3. **想换回旧版。** 关掉 AssetEditor，把现在的 `blender-controls` 文件夹移到 `Plugins` 外面，再把备份的同名文件夹复制回 `Plugins`。用与旧版插件匹配的 AssetEditor 启动。配置文件还包含其他设置，通常不用替换。

<details>
<summary>开发者参考 · 手动安装、文件校验与本地构建</summary>

仅当你自己打的包里有一层 `blender-controls/` 文件夹时，关闭 AssetEditor，备份并移出旧版，把这层文件夹放进 `%USERPROFILE%\AssetEditor\Plugins\`。检查 `blender-controls\plugin.json` 和 `Editors.BlenderControls.dll` 在同一目录。GitHub 正式包的 `plugin.json` 直接在 ZIP 根目录，请用「从文件安装」。

[正式版 1.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.1.0) · [构建来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/85883795) · [插件市场列表](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json) · [宿主源码 c4e82b8](https://github.com/donkeyProgramming/TheAssetEditor/tree/c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd)

正式 ZIP 的 SHA-256 为 `C0F6D57A94090132E2DC5B488F4DD05E7EED82D7AADD2449C48703DEF7C3E8B7`。插件 ID 为 `blender-controls`，依赖内置的 `kitbash`。

复现发布版时先检出 `v1.1.0`，运行 `git submodule update --init`。用 `run.cmd --build-only` 仅构建，或用 `run.cmd` 构建并启动。启动脚本仅为子进程设置 `ASSETEDITOR_PLUGIN_PATHS`，AssetEditor 仍会读取已安装插件。用 `dotnet test BlenderControls.sln -c Release` 运行测试。详见[本地重建](TECHNICAL.md#依赖与本地重建)。

</details>

[技术手册](TECHNICAL.md) · [进度与验收](PROGRESS.md) · [MIT 许可](LICENSE)
