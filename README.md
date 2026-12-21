# 第六声钟响 / The Sixth Chime

一座总是在天亮前重来的图书馆。循着 IRIS 的求救，找回记忆，救出失踪的馆员，修复三重封印，听见第六声钟响。

**接手开发请先读[开发交接与试玩路线](Docs/TheSixthChime/Handoff.md)和[PICO Space Pro 操作与验收说明](Docs/TheSixthChime/PicoOptimization-20261220.md)。** 本轮面向 Windows PC VR 串流和两只运动手柄。已用 Unity 模拟跟踪输入，真机映射和双眼画面仍待现场确认。此前的[模型与跟踪交互](Docs/TheSixthChime/ReadingAndTracking/README.md)、[展柜对照](Docs/TheSixthChime/BindingReview/README.md)和[角色与阅读动作](Docs/TheSixthChime/MotionVR/README.md)保留供参考。

前期记录包括[沉浸体验](Docs/TheSixthChime/Immersion05-Progress.md)、[执行进度](Docs/TheSixthChime/Progress.md)、[36 项验收表](Docs/TheSixthChime/Verification.md)、[运行说明](Docs/TheSixthChime/Runbook.md)与[实际画面](Docs/TheSixthChime/Evidence/README.md)。

## 下载与打开

1. 克隆 `yao8324/project123` 的 main 分支。仓库根目录包含 `Assets`、`Packages` 和 `ProjectSettings`。
2. 在仓库运行 `git lfs pull` 下载大型游戏资源。
3. 用 Unity Hub 打开项目，等待首次资源导入、脚本编译完成。
4. 打开 `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`，点击 Play，进入作品主菜单。

## 玩法

- 主线从 IRIS 求救开始，通过大厅查阅维护手册。可以调查、检视并收集记忆碎片，也可以直接进入井底。
- 镇压缚魂者，处理残留灵魂，在大厅封藏现场记录。依次修复外环、内环及圣堂核心，污染值逐步下降。
- 完成核心最后一笔，观看钟面和交接，在末页确认「迎接天亮」。
- 白馆可自由探索、使用示例或本地资料。「接续《纸桥》」从三本 TXT 开始，第四本开启新展廊。个人 TXT / Markdown 仅保存到本机，每份最多 256 KB。

## 操作

`WASD` 移动，鼠标观察，空格跳跃，Shift 冲刺，E 交互，Esc 菜单，I 装备，Tab 记忆背包。检视碎片时拖动旋转，F 收集。战斗使用左键连斩、右键格挡或弹反及 1–4 技能。F6 快速跳战用于可选体验及回归测试。

白馆使用 F 检索、B 书单、G 向导，点击书本阅读。末段描线可以鼠标按住顺方向拖动，或以 Enter 请馆员引导。

## PICO Space Pro

先在电脑上连接头显和两只手柄、进入 PC VR 串流，再启动游戏。默认在启动时检测 OpenXR，头显未就绪会进入桌面模式。可在封面 **设置 → 显示模式 / PC VR** 重试或切回桌面。在封面按 F10 也能回到桌面模式。

用右手射线指向目标，扣右扳机确认。左摇杆移动，右摇杆分段转向，金色路线带你绕过大厅障碍。左扳机挥剑，右握把持盾，按住左握把并拨右摇杆施放技能。阅读时左握把调整书的位置，右握把配合横扫翻页。

## 测试与构建

写报告可直接使用 [VR 素材库](Docs/TheSixthChime/VR-Report/README.md)，包含 5 段模拟录像、16 张高清原图和中文图注。

[English VR report materials](Docs/TheSixthChime/VR-Report-EN/README.md) include five recordings of the English edition, 16 screenshots and English figure captions.

组员补拍可用 **Arcane Archive → 跟踪交互预览 → 录制白馆导览**。会在独立目录保存一段入馆视频和五张画面。详见 [VR 模拟素材、操作步骤与报告图注](Docs/TheSixthChime/VRRecording-20261220.md)。

真机测试从 **Arcane Archive → PC VR 真机测试 → 白馆 / 主线** 进入。两个入口均使用独立测试资料，不会载入正式馆藏。

Unity 顶栏的 **Arcane Archive → 跟踪交互预览** 可选「白馆」或「主线」。进入白馆后按 `N`，鼠标指向「浏览示例」再按中键，加载 33 本示例书。用 `J/L` 转头，`Y` 重新居中。预览使用独立存档。退出 Play 后可从 **Arcane Archive → 构建 Windows x64** 生成本地运行版。

参阅 [运行说明](Docs/TheSixthChime/Runbook.md)。测试探针必须预先生成专用资料根，禁止指向正式玩家数据。脱离真实键鼠、采用定位夹具或使用 F6 的回归均在证据中明确标记。

[原版本历史与协作索引](Docs/RepositoryGuide.md) · [素材许可与来源](Docs/TheSixthChime/Credits.md)
