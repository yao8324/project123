# 第六声钟响 · PICO Space Pro 与剧情界面交接

2026-12-20　Unity 工程 project123　Windows PC VR 串流

下方记录保留本日早期回归结果。启动方式、路线、阅读手势和检索功能已更新，详见[最新操作与验证](PicoOptimization-20261220.md)。

## 现场准备

[PICO Space Pro 规格](https://www.picoxr.com/cn/products/pico-space-pro/specs)列出的默认操作是眼手交互，两只 6DoF 运动手柄为选配。本次接入以两只运动手柄为前提。没有实现裸手捏合、眼动确认、头显系统键盘或安卓独立安装包。

1. 在 Windows 上启动适配 Space Pro 的 [PICO 互联](https://www.picoxr.com/cn/software/pico-connect)，连接头显与两只运动手柄，进入 PC VR 串流。先在 PC VR 环境中确认头部和两只手柄都能跟踪。若走 SteamVR，确认 SteamVR 是当前 OpenXR 运行时。
2. 在 Unity 中使用 **Arcane Archive → PC VR 真机测试 → 白馆**。先测试转头、指向、确认、返回、取书与坐下。**主线**入口用于菜单、剧情和战斗。两个入口都会创建独立测试目录，停止播放后恢复原启动场景。每次重新进入测试会创建新的进度。
3. 普通 Play 与 Windows 版现在默认在启动时检测头显。封面 **设置 → 显示模式 / PC VR** 可以选择自动、桌面或 PC VR。未连接时回到桌面，可在串流就绪后点 PC VR 重试。命令行可用 `-chime-vr` 请求连接，或用 `-chime-desktop` 临时以桌面启动。
4. 没有头显时使用 **Arcane Archive → 跟踪交互预览 → 白馆 / 主线**。鼠标指向，中键或 V 确认，WASD 移动，J/L 左右看，U/O 上下看，方向键滚动或翻页，Y 居中，P 书单或背包，N 返回。此入口模拟指向与按键，不能校验双眼画面和设备映射。

## 手柄引导

| 操作 | 默认映射 |
| --- | --- |
| 指向与确认 | 右手射线指向目标，右扳机确认一次。青色为指向，金色为可用，按住为浅色。按住不连续翻页 |
| 移动、突进、跳跃 | 左摇杆随视线方向移动，按下左摇杆突进，左次键跳跃 |
| 书单或记忆背包 | 左主键，按当前场景分配 |
| 翻页与滚动 | 右摇杆左右翻页，上下滚动 |
| 面板或书本回正 | 右主键 |
| 返回、起身、暂停 | 右次键，封印演出期间可跳过 |
| 挥剑与格挡 | 左扳机挥剑，右握把防御或弹反 |
| 技能 | 按住左握把，右摇杆上、右、下、左依次对应技能 1 至 4 |

金色地面线与手柄射线独立。白馆沿现有寻路结果定位，主线大厅会检查地面与净空，避开书架、桌子和墙壁。路线只引导行走，不会传送。中继的水平触发距离为 2.55 米，跟踪模式同时检查视线和手柄指向。

## 本日早期回归记录

| 检查项 | 本机结果 |
| --- | --- |
| 编译、控制台与 OpenXR | Unity 脚本编译成功，最后一次预览 Console Error 为 0，Standalone OpenXR 项目验证为 0 项。已注册 OpenXR 加载器，默认不自动启动 |
| 外环中继首次操作 | 独立测试存档进入第一章 Relay 检查点。桌面模拟按一次 E，跟踪预览模拟扣一次右扳机，均进入 RelayComic 并写入 RelayStory。跟踪模式中英文分别显示“右扳机 · 外环中继”和“Right trigger · Outer Ring Relay” |
| 提示和菜单 | 预览中核对了中文设置、英文操作指南、存档选择、路线、射线及命中颜色。进场画质快捷键在跟踪模式和现场任务期间隐藏 |
| 过场 | 英文长标题在下边框，跳过在右上边框。核对了桌面序章与跟踪预览结局。跟踪模式将封印镜头渲染到独立画面，避免移动头部相机 |
| 漫画 | 档案首格采样 0.07、0.55、3.0 秒，英文用 pen 和 door 底图加 TAP、TAP、SCRR...，中文保留原字图。第一章战后第 3 格检查了新记录册、手指、装帧和灯笼分镜 |
| 存档 | 新增手账样式与当前存档标记，保留原存档结构。测试了英文双存档和射线选择，测试结束已退出 Play 并恢复 MemoryLibraryMenu |

**待实机验证**　测试电脑未检测到活动的 Windows OpenXR 运行时，也没有连接 PICO。请在头显复测左右眼、头部位姿、手柄实际键位、瞄准方向、视距、阅读起坐、完整战斗和串流帧率。PC 运行时需提供对应控制器映射。当前启用 Touch、Index、Vive、Microsoft Motion 和 KHR Simple 兼容配置，简化配置可能缺少摇杆或按键。未验证或构建独立安装包。

## 修改文件

脚本路径以 `Assets/Scripts/` 为根目录。新增的三个脚本及 XR 资源均带 Unity 生成的 .meta 文件。

- `Core/BookCampaign.cs`
- `Core/PcVrSession.cs`
- `Core/TrackedAimGuide.cs`
- `Core/TrackedControls.cs`
- `Interaction/BookPreviewInteractor.cs`
- `Interaction/DemoBookTarget.cs`
- `Player/FirstPersonController.cs`
- `Player/SwordShieldView.cs`
- `UI/ChimeStoryFrame.cs`
- `UI/MemoryLibraryScreen.Archive.cs`
- `UI/MemoryLibraryScreen.Desk.cs`
- `UI/MemoryLibraryScreen.Directions.cs`
- `UI/MemoryLibraryScreen.Epilogue.cs`
- `UI/MemoryLibraryScreen.Index.cs`
- `UI/MemoryLibraryScreen.Language.cs`
- `UI/MemoryLibraryScreen.Lounge.cs`
- `UI/MemoryLibraryScreen.Memories.cs`
- `UI/MemoryLibraryScreen.cs`
- `UI/PanelPointer.cs`
- `UI/RecordInHand.cs`
- `UI/RecoveryMenu.Campaign.cs`
- `UI/RecoveryMenu.cs`
- `Visuals/CampaignFieldStation.cs`
- `Visuals/Editor/TrackedPreview.cs`
- `Visuals/SealRepairCinematic.Inlay.cs`
- `Visuals/SealRepairCinematic.Vault.cs`
- `Visuals/SealRepairCinematic.cs`
- `Visuals/WorldMergePurifier.Ui.cs`
- `Visuals/WorldMergePurifier.cs`

工程配置与资源

- `Packages/manifest.json` 和 `Packages/packages-lock.json`，引入 com.unity.xr.openxr 1.19.0 及依赖
- `ProjectSettings/EditorBuildSettings.asset`
- `Assets/XR/Loaders/OpenXRLoader.asset`
- `Assets/XR/Settings/OpenXR Package Settings.asset`
- `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`
- `Docs/TheSixthChime/PicoAndStory-20261220.md`
