# BlenderControls 技术手册

## 最终需求与实现

`BlenderControls` 1.1.0 为 AssetEditor 自带的 9 个 3D 编辑器提供 Blender 式导航，建模操作仅适用于 Kitbash。沿用 v0.80 构建基线，v0.81 会提示构建版本差异。仓库名是 `TheAssetEditor-Plugin-BlenderControls`，插件 ID 为 `blender-controls`，入口程序集为 `Editors.BlenderControls.dll`。插件列表和设置窗口使用 `BlenderControls`。菜单项为「BlenderControls…」和「Blender 快捷键…」，快捷键帮助和操作提示按 AE 语言显示。

- 导航默认开启。9 个编辑器的新视口统一采用 yaw 26°、pitch −24°。Ctrl + 中键上拉靠近、下拉远离，轻点轴球平滑切换视图。切换导航开关时保留各标签页的相机状态。
- Kitbash 建模默认开启。G、R、RR、S 执行模态变换。普通鼠标拖动不显示悬浮数字，键盘数值和表达式显示在顶部状态区域。支持约束轴、精调、吸附、确认和取消。
- Tab 与 1/2/3 切换对象、点、独立边和面选择，空选区保留基础边线。编辑模式按 W 切换圈选，悬停显示半径，圈选与原生 Gizmo 互斥。支持 X-Ray 选取与高亮。建模开启时屏蔽 Kitbash 原生 Q/W/E/R 工具快捷键，工具栏仍可点击。
- 仅 Kitbash 右上角有建模控制条，快捷键窗口按组对齐键帽。设置窗口跟随 AE 主题，导航、建模和保留 Alt 三个开关默认开启，点击应用后对现有标签页生效。
- 保留已知边界。未增加原生平面柄小方块和已旋转对象的局部轴非等比缩放。

## 技术路线

插件通过 AE 的文件夹插件加载器进入进程。`PluginInfo.Id`、生成的 `plugin.json.id`、导航和建模提供程序 ID 以及用户设置都使用 `blender-controls`。AE 以 ID 区分插件设置。本项目没有自动迁移或删除旧 `ae-blender-controls` 的设置。新旧版使用同名 DLL，请勿同时加载。

导航提供程序按编辑器 ID 判断适用范围。建模提供程序接入 Kitbash 交互接口，由宿主管理选择状态、撤销和重做。变换预览与选择笔划进行期间屏蔽历史快捷键，结算后恢复。语种资源使用 `Plugins.blender-controls.` 前缀，宿主 `Directory.Build.props` 按文件名嵌入英、中、法 JSON。`Editors/Plugin.props` 生成清单并排除由宿主提供的程序集。

[独立解决方案](BlenderControls.sln)仅含插件与测试项目。默认从子模块引用 AE 源码，构建参数向宿主的间接项目引用传递 Release 配置，避免解决方案外的项目退回 Debug。`AssetEditorBuiltInPlugin` 和 `CopyToDevPlugins` 均为 `false`。Release 直接输出到本仓库的 `DevPlugins/blender-controls/`，在官方工作流中只有一个清单。

### 视口范围与聚焦

[导航提供程序](Editors.BlenderControls/Navigation/BlenderNavigationProvider.cs) 通过 AE 的 `IViewportNavigationProvider` 逐视口生效。按注册 ID 精确匹配，不接管 TWUI、纹理查看器或未知编辑器。插件仍只依赖 `kitbash`。Kitbash 插件须启用，标签页可关闭。建模仍通过 `AddKitbashInteractionProvider` 注册。

| 编辑器 | AE v0.80 注册 ID | 聚焦与相机 |
| --- | --- | --- |
| Kitbash 工具 | `Kitbash_Editor` | 复用原有对象、点、边、面选区 |
| 骨架工具 | `VisualSkeletonEditor` | 按 `SelectedBoneDisplayPosition` 对准显示中的骨骼，保持缩放 |
| 关键帧编辑器 | `AnimationKeyFrame_Editor` | 宿主返回的选区含动画骨骼 |
| 骑乘者动画编辑器 | `MountTool_Editor` | 支持宿主选中的坐骑顶点 |
| 动画重定向工具 | `AnimationRetarget_Editor` | 使用宿主提供的 3D 选区 |
| SuperView | `SuperView_Editor` | 当前标记可聚焦时调用 `FocusSelectedTagCommand` |
| BMD 编辑器 | `BMD_Editor` | 使用宿主选中的可选网格 |
| 复合场景编辑器 | `Csc_Editor` | 自由视角下可调用 `FocusSelectedCommand`。通过场景相机观察时，AE 暂停插件导航，退出后重新接管 |
| VFX 编辑器 | `Vfx_Editor` | 打开或新建特效后显示视口。特效树条目本身不提供 3D 选区 |

小键盘小数点和 Ctrl + F 优先使用 `TryGetSelectionBounds`。无边界时，[选中项聚焦](Editors.BlenderControls/Navigation/EditorSelectionFocus.cs) 通过 `ScopeToken` 查找当前视口所属编辑器，按需读取上表中的公开属性和命令，避免额外的插件程序集依赖。无目标时不移动相机。升级 AE 时需核对注册 ID、公开属性名和命令可用条件。Ctrl + Shift + F 留给宿主搜索。

## 改动位置与行为

| 入口 | 作用 |
| --- | --- |
| [工程](Editors.BlenderControls/Editors.BlenderControls.csproj) 和 [插件入口](Editors.BlenderControls/BlenderControlsPlugin.cs) | 声明 ID、名称、版本、`kitbash` 依赖，注册服务、菜单与设置 |
| [导航](Editors.BlenderControls/Navigation/BlenderViewportNavigation.cs) 和 [过渡](Editors.BlenderControls/Navigation/BlenderViewTransition.cs) | 处理开场相机、捕获、平移、缩放、轴向过渡与聚焦 |
| [交互](Editors.BlenderControls/Modeling/BlenderKitbashInteraction.cs)、[选择](Editors.BlenderControls/Modeling/BlenderKitbashInteraction.Selection.cs)、[覆盖绘制](Editors.BlenderControls/Modeling/BlenderKitbashInteraction.Overlay.cs) | 模态输入、独立边、圈选与高亮 |
| [变换](Editors.BlenderControls/Modeling/BlenderTransform.cs) 和 [输入](Editors.BlenderControls/Modeling/TransformNumericInput.cs) | 变换计算、数值字段和算术表达式 |
| [控制条](Editors.BlenderControls/Modeling/BlenderViewportWidget.cs)、[设置](Editors.BlenderControls/Settings/BlenderControlsSettingsWindow.xaml)、[快捷键](Editors.BlenderControls/Settings/BlenderShortcutsWindow.xaml) | 视口选项、主题化窗口和帮助 |
| [英文](Editors.BlenderControls/Language_En.json)、[中文](Editors.BlenderControls/Language_Cn.json)、[法文](Editors.BlenderControls/Language_Fr.json) | 各 129 个键。设置和快捷键帮助区分视口导航与 Kitbash 建模 |
| [跨编辑器测试](Test.BlenderControls/EditorNavigationTests.cs) | 验证 9 个注册 ID、排除项、建模注册、聚焦优先级和组合键 |
| [测试](Test.BlenderControls/SettingsAndResourcesTests.cs) 和 [交互回归](Test.BlenderControls/KitbashInteractionTests.cs) | 校验新身份、两种提供程序、资源、实时设置及历史快捷键 |
| [历史栈回归](Test.BlenderControls/KitbashHistoryTests.cs) 和 [设置回读](Test.BlenderControls/ModelingSettingsTests.cs) | 使用宿主变换会话、原生分组、命令栈和设置序列化器验证 v0.80 行为 |
| [构建配置](Directory.Build.props)、[宿主核验](scripts/Get-BlenderControlsHost.ps1)、[开发启动](scripts/launch-dev-ae.ps1)、[本机打包](scripts/pack-plugin.ps1) | 核对宿主和插件版本、路径、依赖及包内文件 |

独立迁移沿用原测试工程的 38 个输入。10 个文件有变动，包含构建属性、两个工程、入口常量、三份译文、两份脚本和一份测试。与 `0.1.0-test.6` 比对，导航、建模、设置实现和窗口 XAML 内容保持一致。

## 依赖与本地重建

### 宿主与本地输入

- Windows、Git、能构建 `net10.0-windows` WPF 的 .NET SDK、NuGet 依赖和 MonoGame 内容工具。实机使用 D3D11。当前本地使用 SDK `11.0.100` 和 .NET 10 桌面运行时，官方工作流安装 .NET 10 SDK。PowerShell 脚本推荐使用 PowerShell 7。
- [官方 v0.80](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.80) 的 Windows 资产为 `AssetEditor_080.rar`。子模块锁定[提交 c4e82b8](https://github.com/donkeyProgramming/TheAssetEditor/tree/c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd)。工程和清单使用 `0.80.0`。Kitbash 自带清单的插件版本为 `1.0.0`，AE 在已安装列表中按内置插件规则显示为宿主版本 `0.80.0`。
- 从独立仓库根目录执行以下命令。先核对 `git submodule status` 的提交。初次构建从 NuGet 还原包。子模块自带 `GameWorld/ContentProject/.config/dotnet-tools.json`。

```powershell
git submodule update --init --depth 1
git submodule status
git rev-parse HEAD:TheAssetEditor
git -C TheAssetEditor rev-parse HEAD
dotnet build TheAssetEditor/AssetEditor/AssetEditor.csproj -c Release
dotnet restore BlenderControls.sln
dotnet build BlenderControls.sln -c Release --no-restore
dotnet test BlenderControls.sln -c Release --no-build
.\scripts\launch-dev-ae.ps1 -ValidateOnly
```

也可执行 `.\run.cmd --build-only`。只读检查宿主和产物时 `-ValidateOnly` 不会创建 AE 进程。预编译模式用于隔离检查插件自身编译警告。它默认读取子模块 Release 输出，可用 `AssetEditorRoot` 和 `AssetEditorBinDir` 指向同一提交的外部预编译宿主。切换引用模式须重新还原，打包前回到源码引用模式。

```powershell
dotnet restore BlenderControls.sln -p:UsePrebuiltAssetEditor=true
dotnet build BlenderControls.sln -c Release --no-restore --no-incremental -p:UsePrebuiltAssetEditor=true -warnaserror
dotnet test BlenderControls.sln -c Release --no-build -p:UsePrebuiltAssetEditor=true
dotnet restore BlenderControls.sln
```

### 开发启动与手动包

关闭已运行的 AE 后，执行 `.\run.cmd`，或在构建后使用 `.\scripts\launch-dev-ae.ps1`。仅本次 AE 子进程接收 `ASSETEDITOR_PLUGIN_PATHS`，指向仓库内 `DevPlugins/blender-controls/`。AE 同时读取当前账户的已安装插件。启动前检查待处理的插件变更，测试期间不要在插件管理器中安装、更新或移除插件。

上节两条 `git rev-parse` 输出均应为 `c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd`。宿主核验脚本检查 EXE 产品和文件版本。源码编译的宿主逐个核对关键程序集提交，官方单文件版本核对 EXE 与 Kitbash DLL 的 SHA-256。

在源码引用模式完成还原后，从独立仓库根目录用 PowerShell 7 打包。脚本会重新构建并测试，核对测试 DLL 和清单，逐文件回读，拒绝覆盖已有包。以下命令生成本地手动包，包内只有一层 `blender-controls/`。

```powershell
.\scripts\pack-plugin.ps1 -NoRestore
Get-FileHash .\packages\blender-controls-1.1.0.zip -Algorithm SHA256
```

加上 `-Candidate` 可生成根层直接放置清单、DLL、PDB 和 `.deps.json` 的候选包。暂存位于 `packages/_staging/`。本机候选包没有线上来源证明。换目录启动 EXE 仍会使用当前账户的设置和插件。开发启动脚本只设置额外的搜索路径，不提供配置隔离。隔离验收应使用独立测试账户，或在宿主处理待安装项之前验证所有测试目录均已重定向。

### 插件市场

[构建工作流](.github/workflows/build.yml)与[宿主更新工作流](.github/workflows/update-asseteditor.yml)沿用[官方模板](https://github.com/TheAssetEditorGroup/TheAssetEditor-PluginTemplate)，固定调用官方共享工作流 `b86c2cfc313e0678e97a37e512a30cb796136851`。推送版本标签会触发发布，只在获准发布后使用与工程版本一致的标签。市场使用工作流生成的 ZIP、同版本清单和来源证明。市场 ZIP 的 `plugin.json` 和 DLL 直接位于根目录，不含手动包的外层文件夹。

[市场登记文件](https://github.com/TheAssetEditorGroup/TheAssetEditor-Plugins/blob/main/plugins/blender-controls.json)已将 `blender-controls` 指向 `Szy-Cathay/TheAssetEditor-Plugin-BlenderControls`。v0.80 的 [PluginListService](https://github.com/donkeyProgramming/TheAssetEditor/blob/c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd/AssetEditor.Hosting/Plugins/PluginListService.cs) 读取[在线列表](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json)。下载列表失败时可能回退到本机缓存。核验新版本时应确认在线读取成功，再按插件 ID 查找发布条目，核对提交、版本、依赖、下载地址、文件大小、SHA-256 和来源证明。

#### 2026-12-24 · 1.1.0 在线安装与升级

AE 在线列表已收录 [1.1.0 正式 ZIP](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.1.0/blender-controls-1.1.0.zip)。仓库、标签提交、入口程序集、`kitbash` 依赖、下载地址、77,152 字节的大小和 SHA-256 均与[发布记录](#验收与校验值)一致。每次从独立的空配置开始，确认设置、缓存、日志、插件目录和待处理路径均已隔离。升级组先用宿主安装服务装入已校验的 1.0.0 正式包。

| 宿主与入口 | 全新安装 | 1.0.0 升级至 1.1.0 |
| --- | --- | --- |
| AE 0.80.0，官方托管入口 | `blender-14`，安装后重启，零加载警告 | `blender-15`，更新后重启，零加载警告 |
| AE 0.81.0，官方托管入口 | `ae081/blender-24`，安装后重启，仅提示构建版本为 0.80.0 | `ae081/blender-23`，更新后重启，同一版本提示 |

四组均在独立桌面用 WPF 控件打开「设置 → 插件 → 浏览」，联网搜索 BlenderControls，触发「安装」或「更新」。确认出现「需要重启」并保存，关闭测试进程后以同一配置启动新进程。检查插件与 Kitbash 已加载、两个视图菜单和设置窗口正常、待处理项清空。全新安装三个开关默认开启。升级组在 1.0.0 中关闭「保留 Alt 鼠标操作」，升级后保持关闭，另两项保持开启。未使用物理键鼠。

另在 0.80 原版单文件 EXE 中以独立目录调用市场服务，确认在线读取成功且未走缓存，下载安装并加载 1.1.0，三语各 129 个键通过。0.79.0 的版本选择结果仍为 0.1.0。上述五个目录里的四个插件文件均与正式 ZIP 逐文件校验一致。测试仅开放市场列表和发布文件下载所需的网络访问，0.80 日志中的 AE 自身版本查询失败不影响市场验证。

记录位于本机 `.build/qa/ae080/release-v1.1.0/market/`，汇总见 `market-verification.txt`。单文件验证见 `blender-10/loader.txt`，界面验证见表中各目录的 `first.txt`、`second.txt`、`first-offer.png` 和 `first-staged.png`。0.80 和 0.81 分别来自 `c4e82b8` 和 `55ccbcb`，托管入口使用 .NET 10.0.15。[安装截图](docs/images/plugin-browser.png) · [更新截图](docs/images/plugin-update.png)

#### 2026-12-14 · 1.0.0 在线安装与升级

当时 v0.80 的版本选择器为宿主 `0.80.0` 选中 `1.0.0`，传入 `0.79.0` 时选中 `0.1.0`。新版条目依赖 `kitbash`，入口为 `Editors.BlenderControls.dll`，指向 [v1.0.0 正式 ZIP](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.0.0/blender-controls-1.0.0.zip)，共 75,225 字节。提交和摘要与[发布记录](#验收与校验值)一致。

| 独立测试配置 | 检查与结果 |
| --- | --- |
| 原版单文件 EXE，`blender-200/` | 在普通启动前以测试专用目录调用市场服务，实时读取列表，确认未走缓存。以 Kitbash 已存在为条件解析下载项，调用宿主服务下载、校验、暂存并应用。加载零警告，两个视图菜单项及三语资源通过。 |
| 正式托管入口，`blender-201/` | 独立桌面的新配置先安装原正式包 0.1.0。自动打开「设置 → 插件 → 浏览」，搜索 BlenderControls，确认显示「有可用更新」和目标 1.0.0。触发界面「更新」按钮后显示「需要重启」。重启该测试实例，确认待处理项清空，插件和 Kitbash 加载零警告，中文菜单与设置可用。 |

两次安装的清单、DLL、PDB 和依赖文件均与 GitHub 正式包逐字节一致。本机目录为 `.build/qa/ae080/`，汇总在 `release-v1.0.0/market-verification.txt`，界面证据为 `blender-201/first-offer.png` 和 `blender-201/first-staged.png`。本轮市场测试使用联网配置，未访问日用 AE 配置。界面检查使用 WPF 控件自动化，未进行物理键鼠验收。

## AssetEditor 升级后的适配步骤

1. 在独立仓库核对正式标签提交、宿主版本、依赖与子模块状态。阅读输入、Kitbash、插件注册、设置、主题和清单接口差异。同步调整宿主核验脚本中的固定提交、版本和官方二进制摘要。
2. 重建新宿主，复核 `Directory.Build.props`、`Editors/Plugin.props`、`PluginInfo`、`dependsOn` 和资源嵌入。确认 `DevPlugins` 内仅有一个目标插件。
3. 跑源码与预编译两种验证，核对测试进程使用的宿主 DLL 与 Release 版本。按实际版本打测试包并回读，检查依赖缺失、停用和正常加载。
4. 用户实机核实视口开场角度、轴球、切回原生、G/R/RR/S、独立边、W 圈选、X-Ray、输入提示、历史操作、快捷键帮助和三个开关。记录实际加载路径、构建号和依赖状态。
5. 经确认后发布新版本，回读并记录最终资产。待[插件市场](#插件市场)列出新版本，复查全新安装、旧版升级和重启后的加载结果。保留验收记录，更新 [进度](PROGRESS.md)、[中文说明](README.zh.md) 和 [英文说明](README.md)。

### 验收与校验值

#### 2026-12-23 · GitHub Release v1.1.0

[发布标签](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.1.0)指向 `348e1d58f7c45ed0b23a8dada0576e914e9c980f`，相对候选提交仅变更四份文档。[发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/51370170213)测试通过 187/187，包含宿主的构建报告 1,104 条警告、0 错误。正式 ZIP 为 77,152 字节。[来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/85883795)通过 GitHub CLI 验证，限定仓库、标签、源码提交、共享工作流及其固定提交，并排除自托管运行器。

| 下载件及包内文件 | SHA-256 |
| --- | --- |
| [blender-controls-1.1.0.zip](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.1.0/blender-controls-1.1.0.zip) | `C0F6D57A94090132E2DC5B488F4DD05E7EED82D7AADD2449C48703DEF7C3E8B7` |
| 包内外 plugin.json | `A1289D92A97F3212B9E580CC39FEA4746015F9BBB6846A1151ABB7B0806E4FC4` |
| Editors.BlenderControls.dll | `EBC211FE82EA4AFE00C09A9438DC43AF4168573BC203777095E914C135D143A5` |
| Editors.BlenderControls.pdb | `F1377AE8C477436C3849793813D8C0BB87386BE7F9EB4141A7C30C09A3A070EE` |
| Editors.BlenderControls.deps.json | `2CB36F172D47FC0FA80FE1B552AFBA0531C3B2C6D1F4F6FEBBE9D1284A4CA0B8` |

下载件与证明保存在 `packages/github/v1.1.0/`，验证记录位于 `.build/qa/ae080/release-v1.1.0/`。DLL 产品版本包含标签提交。正式包的清单与候选包相同，DLL 和 PDB 由发布工作流重新生成。以下结果来自正式下载件。

- `github/ae080.trx` 和 `github/ae081.trx` 各通过 187/187。0.80 原版 EXE 在 `blender-2/` 验证安装、加载、两个菜单项、三语各 129 个键及 Kitbash 三种依赖状态。
- 0.80 托管入口在独立桌面运行，`blender-3/first.txt` 覆盖 9 个视口、特殊选区聚焦和相机状态保留，`third.txt` 覆盖 Kitbash 建模、撤销、重做和切回原生工具。实机验收对应下述测试版，离屏测试的输入限制相同。
- `github/upgrade.log` 记录 0.81 安装服务从 1.0.0 和 1.1.0-test.1 分别升级至正式版，两次均逐文件核对通过，加载仅提示构建版本差异。将正式元数据加入列表副本后，版本选择器为 0.80 和 0.81 选中 1.1.0，为 0.79 选中 0.1.0。此项使用本地模拟列表，在线市场收录情况见[项目进度](PROGRESS.md)。

#### 2026-12-23 · 1.1.0 转正

用户在 AE v0.81 上验收通过 `1.1.0-test.1`，启动日志确认 Kitbash 和该版本已注册。转正前在 `15ad1bf` 工作区重建，DLL 与实测文件的 SHA-256 一致。实测源码和测试锁定在 `d78fed767386a2aa5c032343e78b3471d1ebd34f`，`989f4b8c58ac529fff34f66e9225567eafa7fdc1` 只把工程版本改为 `1.1.0`。宿主仍为 v0.80 的 `c4e82b8`。

候选包 `packages/test/blender-controls-1.1.0-candidate.zip` 的 SHA-256 为 `836D4B781CCF7F1EC116CE3250F3784ED79F15A770F02004FA5F53DA1068AAB3`。预编译与源码引用构建均为 0 警告、0 错误。两种模式及候选 DLL 配合官方 v0.80 和 v0.81 程序集各通过 187/187。v0.80 的安装和加载服务验证了 Kitbash 正常、禁用及缺失三种情况。v0.81 加载器注册成功，两个菜单项可用，仅提示构建版本差异。记录在 `.build/qa/ae080/release-v1.1.0/`。

#### 2026-12-23 · 1.1.0-test.1 跨编辑器导航

本地测试包 `packages/test/blender-controls-1.1.0-test.1.zip`，宿主为 v0.80 的 `c4e82b8`，依赖仍为 `["kitbash"]`。以下记录对应用户验收的测试版。日志和截图位于本机 `.build/qa/ae080/nav-110-test1/`。

| 验证范围 | 结果 |
| --- | --- |
| 构建及自动测试 | Release 源码引用与严格预编译引用均为 0 警告、0 错误。两种模式和测试包 DLL 搭配官方 AE 程序集各通过 187/187。见 `source.trx`、`pre.trx`、`official.trx` 和 `official-inputs.txt` |
| 包与依赖 | 单层目录内 4 个文件回读一致。原版 EXE 进程内调用安装和加载服务，正常加载零警告，Kitbash 停用时联动停用，缺失时拒绝加载。三语各 129 键。见 `pack.log` 和 `blender-2/loader*.txt` |
| 9 个编辑器 | 使用官方托管程序集和隔离配置，实际创建 9 个标签页，逐个向宿主输入组件传递测试帧。旋转、平移、两种缩放、Alt 拖动、正交切换、方向球、轴向视图、F4、空选区及切回原生后保留各自相机通过。仅 Kitbash 有建模交互和控件。见 `blender-6/first.txt`、`blender-7/first.txt` 和 `blender-8/first.txt`，后两轮增加方向球与 Ctrl + 小键盘 3 |
| 特殊聚焦 | 在只读样例上验证骨架工具的 `upperleg_left` 和 SuperView 的 Throt 空间标记。内存 CSC 样例验证选中元素聚焦、进入场景相机及退出后恢复。VFX 使用内存中的空特效文件打开预览 |
| Kitbash 与界面 | 在 726 顶点方块上验证 G/R/S、原生分组、取消预览、撤销和重做，停用后原生 Q/W/E/R 恢复。见 `blender-6/third.txt`。已查看中英法设置与快捷键窗口截图 |

测试包 SHA-256 为 `48066EC9579F5E02A922E340B65985FD982102F86EA88D35BFA7237F6EFAB7E1`。包内 DLL 为 `2F407FAFA518BD0B7E328A0B4C173F4F1D62C899F5D5064E953892B6D50CDF6C`。

离屏测试未使用日用配置。建模捕获采用测试回调，导航拖动用合成输入帧。断网及样例缺少部分特效、相机边框贴图的日志不影响上述相机检查。用户反馈实机使用正常，未逐项记录物理鼠标捕获、连续回绕、编辑手柄及完整游戏资源场景的覆盖范围。

#### 2026-12-14 · 1.0.0 本地候选版

构建提交 `bb33b74bf053c7f29f566dd1fffac8d032e6bb26`。正式 EXE 产品版本为 `0.80.0+c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd`，文件版本为 `0.80.0.0`。插件程序集和文件版本为 `1.0.0.0`，产品版本为 `1.0.0+bb33b74bf053c7f29f566dd1fffac8d032e6bb26`。根层清单为 `blender-controls` · `BlenderControls` · `1.0.0` · `0.80.0` · `Editors.BlenderControls.dll` · `["kitbash"]`。

| 文件 | SHA-256 |
| --- | --- |
| 官方 `AssetEditor_080.rar` | `8E71CA963EE260561749650666BFEE2B50113D7392624544DE0B27C154C74A1B` |
| 官方 `AssetEditor.exe` | `E21A140106A6C6D11B691FA7C27ECDB8FD3391DA0D1110691CFCD0E149EEBD5B` |
| 官方 `Plugins/kitbash/Editors.KitbasherEditor.dll` | `8AA3392538C403F4B3D1517B0482E30E8113804218FCEA6E424CE56EDC0FBFAE` |
| `packages/test/blender-controls-1.0.0-candidate.zip` | `9BE32006AC9B53283B94EDFB03688B1CBFBE25896D3D16F0CC166390A3580450` |
| `plugin.json` | `1B5D4F298AB48425380B77DD2CDA08037E22B0DB4C9C79CE6BF746588BAE1084` |
| `Editors.BlenderControls.dll` | `A152EFBB06C9EA9844EF83537996635B6DB18FE5B5FF61C66EE792ABB3FCD071` |

v0.80 为 `CommandStackUndoEvent` 增加 `IsMutation`，Kitbash 根据该值更新未保存标记。插件沿用宿主变换会话和历史栈。新增回归直接驱动宿主的变换会话和 `GroupObjectsCommand`，检查变换入栈次数、撤销事件及重做保留情况。测试用反射调用内部会话工厂，升级宿主需复核签名。导航、建模算法及原有 ID 未改。

本机记录位于 `.build/qa/ae080/`，汇总见其中的 `verification.txt`。测试工具、官方文件及截图不随插件分发。候选包离线回归时禁止联网，日志中检查更新和下载市场列表的连接失败符合预期。后续[市场验证](#插件市场)使用单独的测试目录。

| 层级 | 方法与结果 | 记录 |
| --- | --- | --- |
| 本地构建与测试 | 宿主源码 Release 有 1,620 条警告、0 错误。插件与测试工程源码引用和严格预编译引用均 0 警告、0 错误，各 162/162。使用包内 DLL 和正式发行版的 AE、Kitbash 等程序集重跑 162/162 | `host-single.log`、`source.trx`、`prebuilt.trx`、`official.trx`、`official-inputs.txt`、`pack.log` |
| 原版 EXE 进程内 | 在进入通常启动流程前，调用官方安装服务解包、暂存、应用到专用目录，并以官方加载器检查三种依赖状态。启用时零加载警告，有两个菜单项，英中法各 129 键。停用 Kitbash 时联动停用，缺少依赖时拒绝加载 | `blender-3/loader*.txt` |
| 隔离 WPF | 从同一 EXE 取出正式托管程序集，以本机 .NET 10.0.15 启动 `AssetEditor.dll`。进程内重定向用户目录，启动前检查设置、日志、插件和待安装路径。仅用专用桌面及测试配置，关闭 IPC、音频及联网查询。中文视图菜单、快捷键窗口、三个开关全关与全开在三次启动间回读一致 | `blender-8/first.txt`、`second.txt`、`third.txt` 和 PNG |
| Kitbash | 从工具菜单打开，补入空 LOD0 后用原生命令创建 726 顶点方块。WPF 键盘和文本事件驱动 G、R、S，宿主按键入口驱动撤销和重做。核对顶点数据、撤销提示及未保存标记。顺序为 G、原生分组、R、S。预览和取消不入栈，取消保留重做，原生分组按 AE 规则仅可撤销 | `blender-8/third.txt`、`third-box.png` |
| 实时停用与重启 | 关闭建模后激活主窗口，键盘焦点回到视口，Q/W/E/R 恢复原生行为。通过已安装列表复选框和宿主的 ApplyTo、Save 保存停用状态。重启后菜单和控件消失，Kitbash 仍可用，原生热键与焦点正常。再启用重启后复测通过 | `blender-8/disable.txt`、`native.txt`、`reenabled.txt`、`focus.txt` |

**验证边界**　完整单文件 EXE 的内置运行时是 .NET 10.0.10，无法采用本次 WPF 测试的目录重定向，故只在该 EXE 中测试安装与加载服务。未操作系统文件选择器。独立桌面不支持物理鼠标捕获，变换测试仅对捕获入口使用测试回调。关闭设置后独立桌面需激活主窗口，未向当前桌面发送键鼠输入。正式 EXE 下的真实键鼠操作、连续拖动回绕、自动窗口激活和用户手感仍需实机验收。候选包未安装到日用环境。

#### 2026-12-14 · GitHub Release v1.0.0

[v1.0.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.0.0) 对应 `6b71af3686f70a05627004aa73ab669d4df0bd90`。相对候选提交 `bb33b74` 仅更新两份 README、进度和技术手册。宿主子模块仍为 `c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd`。[官方工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/49262108439)完成 Windows 构建，162 项测试全部通过，跳过 0 项。正式 DLL 产品版本为 `1.0.0+6b71af3686f70a05627004aa73ab669d4df0bd90`，文件和程序集版本均为 `1.0.0.0`。

| 回读文件 | SHA-256 |
| --- | --- |
| [blender-controls-1.0.0.zip](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.0.0/blender-controls-1.0.0.zip) | `08668D62C13F567B9FFF6C88665CD79ABC45A6836827738DB3E9848BD85E4C81` |
| `plugin.json` | `1B5D4F298AB48425380B77DD2CDA08037E22B0DB4C9C79CE6BF746588BAE1084` |
| `Editors.BlenderControls.dll` | `34440BDDBC18C09B047E9F3995B8A704823AD11409F8A9661504A63F7EE86FB4` |
| `Editors.BlenderControls.pdb` | `9C48CE308884B4FD7579AE554F3B0653453EAED2E3D7D6A4B79449D95EB07FE0` |
| `Editors.BlenderControls.deps.json` | `53A24F2FEA689AC9E4DE8468D4D0355C15C7CF09C5B6CBC79CED3D555D7FCBBE` |

从 GitHub 下载的 ZIP 和清单均与资产摘要一致。ZIP 根层仅含表中四个文件，包内外清单和候选清单逐字节相同。[构建来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/80907472)已核验，签发工作流、工作流提交、源标签和源提交均匹配。下载件和证明在 `packages/github/v1.0.0/`。换设备时可在新的空目录内验证。

```powershell
$repo = 'Szy-Cathay/TheAssetEditor-Plugin-BlenderControls'
$zip = 'blender-controls-1.0.0.zip'
gh release download v1.0.0 --repo $repo --pattern $zip --pattern plugin.json
if ($LASTEXITCODE) { throw 'Download failed' }
if ((Get-FileHash $zip).Hash -ne '08668D62C13F567B9FFF6C88665CD79ABC45A6836827738DB3E9848BD85E4C81') { throw 'ZIP digest mismatch' }
gh attestation verify $zip --repo $repo `
    --signer-workflow TheAssetEditorGroup/TheAssetEditor-Plugins/.github/workflows/build-plugin.yml `
    --signer-digest b86c2cfc313e0678e97a37e512a30cb796136851 `
    --source-ref refs/tags/v1.0.0 --source-digest 6b71af3686f70a05627004aa73ab669d4df0bd90 --deny-self-hosted-runners
if ($LASTEXITCODE) { throw 'Provenance verification failed' }
```

正式 DLL 与 v0.80 官方程序集组合回归通过 162/162。用下载的正式 ZIP 重跑上述隔离验证，两个独立配置内安装的 DLL 均与正式包一致。原版 EXE 进程内的三种 Kitbash 依赖状态通过。托管入口的七个阶段通过，包括三开关跨重启、G → 原生分组 → R → S 的交错撤销、预览取消保留重做、插件停用再启用、激活主窗口后视口焦点及原生 Q/W/E/R。仍适用上文的物理输入和窗口激活限制。测试结果和证明在 `.build/qa/ae080/release-v1.0.0/`，进程日志和界面截图在同级的 `blender-100/` 和 `blender-101/`（截图仅后者）。

#### 0.1.0 历史基线

2026-12-12，`0.1.0-test.6` 在 `0.79.0` 的 `a75b9511d7c9af00b74640695cb1a8b5098e490a` 完成用户实机验收。原开发路径为旧插件目录下 `.build/unpacked/0.1.0-test.6/ae-blender-controls/`，启动命令指定该路径，日志确认原 ID 和版本注册及 Kitbash 开启。插件测试 153/153。测试 ZIP SHA-256 为 `0C0F74280F5628DBF4F6952ED5C90D318871A540811CFD548D26313D9AFD8B5E`。

独立仓库本地 `0.1.0` 使用新 ID 和名称。插件、测试工程严格 Release 构建 0 警告、0 错误，宿主源码首次完整构建有上游警告。源码和预编译两种引用模式各通过 154/154，均无跳过。手动包采用源码引用模式，对应的测试 DLL 与包内 DLL 完全一致。通过 AE 的 PluginDiscovery 和 PluginLoader 离线验证两种布局，依赖开启时无加载警告，禁用时联动停用，缺失时拒绝加载。另在原实测宿主上完成手动包离线加载验证。

| 项目 | 本地结果 |
| --- | --- |
| 清单 | `blender-controls` · `BlenderControls` · `0.1.0` · `0.79.0` · `Editors.BlenderControls.dll` · `["kitbash"]` |
| 手动 ZIP SHA-256 | `02F87162236DED928687A58EC86C27EA0DE67FE1C66B6A3270DF0982FE333220` |
| DLL SHA-256 | `563CD050B7EDC7C0569F4BAD93029E6CD2F3851A0E6DF4012A993450D284A5A7` |
| DLL 版本 | 产品版本 `0.1.0`，文件和程序集版本 `0.1.0.0` |
| 宿主 EXE SHA-256 | `D75AA3A1C1420B61915BBEA8A85C7011A55878062604252A5D997156FF6A0F96` |
| 测试记录 | 本机 `.build/qa/final-source.trx`、`prebuilt.trx`、`load-check.log` 和 `previous-host-load.log` |

### GitHub Release v0.1.0

2026-12-12 发布 [BlenderControls v0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0)。[标签源码](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/commit/9669dd7754c6d6e210ad5ded64ae46809bc6e2d7)为 `9669dd7754c6d6e210ad5ded64ae46809bc6e2d7`，宿主子模块为 `a75b9511d7c9af00b74640695cb1a8b5098e490a`。[发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/48954319863)的 154 项测试全部通过，失败 0，跳过 0。包含 AE 项目引用的线上构建报告 1,105 条警告、0 错误。上文的零警告结果仅指本地插件和测试工程的严格编译。

| 发布文件 | SHA-256 |
| --- | --- |
| [blender-controls-0.1.0.zip](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v0.1.0/blender-controls-0.1.0.zip) | `624a136acccc4a7e28cadb8f8f22673c964365a5b0504ade009ce3ed8759c106` |
| [plugin.json](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v0.1.0/plugin.json) | `f24d596fa4aa41ffeb8988a352e7ba2b727da1742fe7d5e83461f46de04b08d2` |
| ZIP 中的 `Editors.BlenderControls.dll` | `06bc47b1c5821f7b8240de52cc007b7ee050ac4cd2d4c7e5df7d49461e39de7f` |

正式包和本机手动包文件名相同。GitHub 版本在 ZIP 根目录放置 `plugin.json`、DLL、PDB 和 `.deps.json` 四个文件。手动包多一层 `blender-controls/`。安装 GitHub 版时可直接把 ZIP 交给 AE 的「从文件安装」。不要用手动包的校验值验证 GitHub 版。

GitHub 资产摘要与下载结果一致，包内外清单逐字节相同。清单记录 `blender-controls`、`BlenderControls`、`0.1.0`、宿主 `0.79.0` 和依赖 `["kitbash"]`。DLL 的程序集版本为 `0.1.0.0`，产品版本为 `0.1.0+9669dd7754c6d6e210ad5ded64ae46809bc6e2d7`。用 AE 加载器离线回读下载版，Kitbash 开启时插件加载成功且无警告，禁用时联动停用，缺失时拒绝加载。视图菜单的设置与快捷键命令正常注册，三语各 129 个键。

官方共享工作流的[构建来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/80216766)已通过 GitHub CLI 验证。核验时限定签发工作流、工作流提交、源标签、源提交和 GitHub 托管运行器。本机下载件和证明保留在 `packages/github/v0.1.0/`，加载记录在 `.build/qa/v0.1.0-release/load-check.log`。换设备后在新的空目录中运行下列命令。

```powershell
$repo = 'Szy-Cathay/TheAssetEditor-Plugin-BlenderControls'
$zip = 'blender-controls-0.1.0.zip'
gh release download v0.1.0 --repo $repo --pattern $zip --pattern plugin.json
if ($LASTEXITCODE) { throw 'Download failed' }
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne '624a136acccc4a7e28cadb8f8f22673c964365a5b0504ade009ce3ed8759c106') { throw 'ZIP hash mismatch' }
gh attestation verify $zip --repo $repo `
    --signer-workflow TheAssetEditorGroup/TheAssetEditor-Plugins/.github/workflows/build-plugin.yml `
    --signer-digest b86c2cfc313e0678e97a37e512a30cb796136851 `
    --source-ref refs/tags/v0.1.0 --source-digest 9669dd7754c6d6e210ad5ded64ae46809bc6e2d7 --deny-self-hosted-runners
if ($LASTEXITCODE) { throw 'Provenance verification failed' }
```

旧版用户实机验收对应原 ID 的 `0.1.0-test.6`。独立 ID 的 0.1.0 已用于验证升级至 1.0.0 的市场流程。[接续入口](PROGRESS.md#接续入口)
