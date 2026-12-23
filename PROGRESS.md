# BlenderControls 进度

## 2026-12-24 · BlenderControls 1.1.0 已发布，市场安装与升级通过

[GitHub Release](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.1.0) · [正式 ZIP](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.1.0/blender-controls-1.1.0.zip) · [发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/51370170213) · [构建来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/85883795)

用户已在 AssetEditor v0.81 验收通过 1.1.0-test.1。新版将导航扩展到全部 9 个内置 3D 编辑器，建模操作和控制条仍限于 Kitbash。新增骨架工具、SuperView 和 CSC 的聚焦适配，保留三个开关和 kitbash 依赖。

- 实测源码锁定在 d78fed7。正式工程版本提交 989f4b8 只改了版本号，继续使用 AE v0.80 的子模块提交 c4e82b8。在 v0.81 上加载成功，会提示构建版本差异。
- 预编译、源码引用、候选 DLL 配合官方 0.80 和 0.81 程序集均通过 187/187。0.80 原版加载器通过 Kitbash 依赖检查。测试版另通过 9 视口离屏验证。详见[验收与校验值](TECHNICAL.md#验收与校验值)和[视口映射](TECHNICAL.md#视口范围与聚焦)。
- 标签 `v1.1.0` 指向 `348e1d58f7c45ed0b23a8dada0576e914e9c980f`。正式 ZIP 的 SHA-256 为 `C0F6D57A94090132E2DC5B488F4DD05E7EED82D7AADD2449C48703DEF7C3E8B7`。已核对下载件与来源证明，保留在 `packages/github/v1.1.0/`。
- 发布工作流和下载版搭配 AE 0.80、0.81 各通过 187/187。正式包通过 0.80 的 9 视口离屏回归、Kitbash 历史操作及 0.81 的两条隔离升级路径。
- [市场登记](https://github.com/TheAssetEditorGroup/TheAssetEditor-Plugins/blob/main/plugins/blender-controls.json)与 [AE 在线列表](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json)均已核实。2026-12-24 用 AE 0.80 和 0.81 的插件浏览页分别完成全新安装、从 1.0.0 升级和重启。四组都加载 1.1.0，待处理项清空，安装文件逐一匹配正式 ZIP。升级保留了旧版关闭的 Alt 导航设置。[市场验证记录](TECHNICAL.md#插件市场)
- 日用 AE 0.81 已安装正式包，启动日志确认 Kitbash 与 1.1.0 已注册。本轮界面验证在独立测试配置中完成，日用插件和设置文件的 SHA-256 不变。旧版及设置备份保存在本机插件目录外。
- 收尾将 15 个重复测试输出或临时目录移入原盘回收站，已逐项核对原路径、恢复记录及目录内容。保留正式下载件、来源证明、回退包、验收测试包、候选包、构建输入、测试工具和通过的验证记录。

## 1.0.0 发布、市场与验证

2026-12-14 已核实[市场登记](https://github.com/TheAssetEditorGroup/TheAssetEditor-Plugins/blob/main/plugins/blender-controls.json)和 [AE 在线列表](https://theasseteditorgroup.github.io/TheAssetEditor-Plugins/plugins.json)。AssetEditor v0.80 提供 BlenderControls **1.0.0**，旧版 **0.1.0** 仍对应 v0.79。市场中的提交、依赖、下载地址、大小和 SHA-256 均与正式发布一致。

- 原版 EXE 在隔离目录中通过市场服务联网全新安装，加载零警告。另用独立桌面的官方托管入口，从「设置 → 插件 → 浏览」将 0.1.0 更新至 1.0.0。测试实例重启后插件和 Kitbash 均加载成功，两个测试目录的四个安装文件均与正式 ZIP 逐字节一致。[验证记录](TECHNICAL.md#插件市场)
- 收尾时已将本次 9 个临时目录移到原盘回收站，并核对恢复记录和内容。保留正式下载件、来源证明、候选 ZIP、旧版回退包、宿主构建输入、测试工具、截图和日志。日用环境未变更。

### 发布与回归

2026-12-14 已推送分支 `codex/asseteditor-080-v1` 并发布 [v1.0.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v1.0.0)。[官方共享工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/49262108439)从标签提交 `6b71af3686f70a05627004aa73ab669d4df0bd90` 构建，测试 162/162 通过。与候选提交 `bb33b74bf053c7f29f566dd1fffac8d032e6bb26` 之间只有四份文档差异。[AssetEditor v0.80](https://github.com/donkeyProgramming/TheAssetEditor/releases/tag/v0.80) 的 gitlink、源码和正式 EXE 均对应 `c4e82b8c1e552ff5e7cadd789fe5c1e48e2cbfbd`。

- [下载正式 ZIP](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v1.0.0/blender-controls-1.0.0.zip)，SHA-256 为 `08668D62C13F567B9FFF6C88665CD79ABC45A6836827738DB3E9848BD85E4C81`。已核对 GitHub 摘要、包内外清单和[构建来源证明](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/attestations/80907472)。本机副本在 `packages/github/v1.0.0/`。
- 正式包 DLL 配合官方宿主程序集复测通过 162/162。正式 ZIP 通过下述原版 EXE 加载和独立桌面回归，详情见[技术手册](TECHNICAL.md#验收与校验值)。
- 本机候选包为 `packages/test/blender-controls-1.0.0-candidate.zip`，SHA-256 为 `9BE32006AC9B53283B94EDFB03688B1CBFBE25896D3D16F0CC166390A3580450`。根层 `plugin.json` 记录 `blender-controls`、`1.0.0` 和 `0.80.0`。
- 源码引用、预编译引用和换用官方发布程序集的候选 DLL 回归各通过 162/162。原版 EXE 进程内验证安装服务、加载器和 Kitbash 依赖状态。
- 在独立桌面使用正式包的托管入口验证三开关重启、中文菜单、Kitbash 变换与原生分组交错撤销、取消预览保留重做、停用建模和停用插件后原生 Q/W/E/R。物理鼠标捕获使用测试回调，详情见[技术手册](TECHNICAL.md#验收与校验值)。

## 0.1.0 发布记录

2026-12-12 已在[独立公开仓库 TheAssetEditor-Plugin-BlenderControls](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls)完成迁移并发布 [v0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0)。[下载正式包](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v0.1.0/blender-controls-0.1.0.zip) · [发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/48954319863)

插件 ID 为 `blender-controls`，AE 插件列表、设置窗口和视图菜单使用 `BlenderControls`。保留英、中、法三语和 `kitbash` 依赖。

宿主为官方 [AssetEditor a75b9511d7c9af00b74640695cb1a8b5098e490a](https://github.com/donkeyProgramming/TheAssetEditor/tree/a75b9511d7c9af00b74640695cb1a8b5098e490a)，工程版本 `0.79.0`，目标 `net10.0-windows`。Git 子模块 `TheAssetEditor` 锁定该提交。已复核 MIT 许可、提交范围和宿主子模块。

### 旧版验收结论

| 构建 | 已验证范围 |
| --- | --- |
| 原 ID `ae-blender-controls` 的 `0.1.0-test.5` | 上游重构前完成两阶段功能和手感验收，147 项单测通过 |
| 原 ID 的 `0.1.0-test.6` | 上述官方宿主，插件 Release 零警告和零错误，153 项测试全部通过。2026-12-12 用户实机反馈一切正常，启动日志确认 Kitbash 与测试插件注册 |
| 独立 ID `blender-controls` 的 `0.1.0` | 插件和测试工程严格编译零警告、零错误。源码引用和预编译引用两种模式各通过 154 项测试。手动包和模拟市场布局通过回读，两个同提交的宿主构建均通过离线加载检查 |
| [GitHub Release v0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0) | 标签指向 [9669dd7](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/commit/9669dd7754c6d6e210ad5ded64ae46809bc6e2d7)。[发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/48954319863) 通过 154/154 项测试。已验证 ZIP 的来源证明、SHA-256、清单、DLL 和三语资源，下载版通过同基线 AE 加载器的离线验证 |

正式 ZIP 的 SHA-256 为 `624a136acccc4a7e28cadb8f8f22673c964365a5b0504ade009ce3ed8759c106`。[发布包与本地手动包的区别](TECHNICAL.md#github-release-v010)

旧版用户实机验收仅覆盖 `test.6`。独立版 0.1.0 的正式包保留用于 v0.79 回退和市场升级验证。

## 接续入口

[本地输入与重建](TECHNICAL.md#依赖与本地重建) · [升级适配](TECHNICAL.md#asseteditor-升级后的适配步骤) · [验收和校验值](TECHNICAL.md#验收与校验值) · [用户说明](README.zh.md)

换设备时先读 `main` 上的文档。复现 1.1.0 时检出 `v1.1.0`，初始化子模块、核对宿主提交并按手册重建。原始截图、缓存、候选包和测试日志仅存本机，安装示例图随文档同步。旧版回退可检出 `v1.0.0` 或 `v0.1.0`，后者对应 AE v0.79。当前版本没有待修复的市场安装或升级问题。
