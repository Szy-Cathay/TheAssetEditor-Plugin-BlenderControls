# BlenderControls 进度

## 进度

2026-12-12 已在[独立公开仓库 TheAssetEditor-Plugin-BlenderControls](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls)完成迁移并发布 [v0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0)。[下载正式包](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/download/v0.1.0/blender-controls-0.1.0.zip) · [发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/48954319863)

插件 ID 为 `blender-controls`，AE 插件列表、设置窗口和视图菜单使用 `BlenderControls`。保留英、中、法三语和 `kitbash` 依赖。

宿主为官方 [AssetEditor a75b9511d7c9af00b74640695cb1a8b5098e490a](https://github.com/donkeyProgramming/TheAssetEditor/tree/a75b9511d7c9af00b74640695cb1a8b5098e490a)，工程版本 `0.79.0`，目标 `net10.0-windows`。Git 子模块 `TheAssetEditor` 锁定该提交。已复核 MIT 许可、提交范围和宿主子模块。

## 验收结论

| 构建 | 已验证范围 |
| --- | --- |
| 原 ID `ae-blender-controls` 的 `0.1.0-test.5` | 上游重构前完成两阶段功能和手感验收，147 项单测通过 |
| 原 ID 的 `0.1.0-test.6` | 上述官方宿主，插件 Release 零警告和零错误，153 项测试全部通过。2026-12-12 用户实机反馈一切正常，启动日志确认 Kitbash 与测试插件注册 |
| 独立 ID `blender-controls` 的 `0.1.0` | 插件和测试工程严格编译零警告、零错误。源码引用和预编译引用两种模式各通过 154 项测试。手动包和模拟市场布局通过回读，两个同提交的宿主构建均通过离线加载检查 |
| [GitHub Release v0.1.0](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/releases/tag/v0.1.0) | 标签指向 [9669dd7](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/commit/9669dd7754c6d6e210ad5ded64ae46809bc6e2d7)。[发布工作流](https://github.com/Szy-Cathay/TheAssetEditor-Plugin-BlenderControls/actions/runs/48954319863) 通过 154/154 项测试。已验证 ZIP 的来源证明、SHA-256、清单、DLL 和三语资源，下载版通过同基线 AE 加载器的离线验证 |

正式 ZIP 的 SHA-256 为 `624a136acccc4a7e28cadb8f8f22673c964365a5b0504ade009ce3ed8759c106`。[发布包与本地手动包的区别](TECHNICAL.md#github-release-v010)

用户实机验收对应 `test.6`。独立版的菜单、设置持久化和实机加载还未由用户复核。尚未安装或上架。原测试目录和历史包仍保留。

## 待办

1. 建议在开发加载下简短复核新名称、三个开关的保存与重新启动、Kitbash 手感。新 ID 不继承测试 ID 的设置。
2. 经确认后核对正式安装范围、备份与逐文件校验。
3. 经确认后向 [AE 插件市场](https://github.com/TheAssetEditorGroup/TheAssetEditor-Plugins#add-your-plugin)提交 `plugins/blender-controls.json`，跟进登记检查。
4. 将 GitHub 总仓库整理为插件目录。核实各插件源码、历史文档、备份及本地独有内容的去向后，再按授权处理原本地总仓库。

## 接续入口

[本地输入与重建](TECHNICAL.md#依赖与本地重建) · [升级适配](TECHNICAL.md#asseteditor-升级后的适配步骤) · [验收和校验值](TECHNICAL.md#验收与校验值) · [用户说明](README.zh.md)

换设备时先初始化子模块，核对宿主提交，再按手册重建。缓存、手动包和离线测试日志留在原机器。通过上方下载链接获取正式包并核对 SHA-256。
