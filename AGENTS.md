# BlenderControls 项目约定

- 这是 `TheAssetEditor-Plugin-BlenderControls` 独立仓库，每个发布版本只提供一个插件。插件 ID 固定为 `blender-controls`，AE 显示名为 `BlenderControls`。插件工程为 `Editors.BlenderControls`，测试工程为 `Test.BlenderControls`。
- 使用简体中文沟通。先核对项目路径、分支、工作区和 [PROGRESS.md](PROGRESS.md)。按用户确认的范围执行，改代码、同步和安装前遵循用户的分步确认要求。
- 使用仓库内的 `TheAssetEditor` 子模块作为 AE 基线。外部宿主仓库默认只读。构建前核对还原、编译、复制的路径。除经确认的宿主升级外，不改子模块版本或宿主源码。
- 依赖 `kitbash`。工程配置、插件入口、清单、三语资源键、打包和加载检查须一致。实际验证范围以 [TECHNICAL.md](TECHNICAL.md) 为准。分清本地编译、单元测试、离线加载、用户实机和线上发布的结果。
- 开发输出仅限仓库内的 `DevPlugins/blender-controls/`、`.build/`、项目构建目录和 `packages/`。开发时不安装、覆盖或清理用户插件目录。仅为 AE 子进程设 `ASSETEDITOR_PLUGIN_PATHS`。AE 可正常读取当前账户已有插件，有待处理的安装或移除时停止开发启动。
- 本地手动包带单层 `blender-controls/`，测试包放在 `packages/test/`，打包暂存放在 `packages/_staging/`。禁止覆盖已有版本。市场包由官方共享工作流在版本标签上生成，根目录直接包含清单，保留来源证明。不要把本机 ZIP 上传替换发布资产。
- 转正时锁定实测源码和宿主提交，记录版本、输入差异、测试结果及回读 SHA-256。正式安装前确认用户授权和 AE 已关闭。备份旧版，核对安装文件，保留回退途径。清理前核对路径、目录联接和用途，用户授权后将可清理产物移到原盘回收站并核实可恢复性。
- 收尾更新 [进度](PROGRESS.md)、[英文说明](README.md)、[中文说明](README.zh.md) 和[技术手册](TECHNICAL.md)。复核两份 README 的功能、依赖、安装、回退及链接。技术手册按最终需求与实现、技术路线、改动位置与行为、依赖与本地重建、AssetEditor 升级后的适配步骤记录。
- 提交前核对源码、测试、脚本、模板工作流、许可、文档、`.gitmodules` 和子模块提交。不要提交本地缓存、宿主文件副本、私人配置或安装备份。创建公开仓库、推送、打版本标签、提交插件市场 PR 和调整总目录均按用户授权执行。
