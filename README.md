# 第六声钟响 / The Sixth Chime

一座总是在天亮前重来的图书馆。循着 IRIS 的求救，找回记忆，救出失踪的馆员，修复三重封印，听见第六声钟响。

**接手开发请先读[开发交接与试玩路线](Docs/TheSixthChime/Handoff.md)和[本轮模型、动作与 VR 交互记录](Docs/TheSixthChime/ReadingAndTracking/README.md)。** 当前用 Unity 编辑器模拟跟踪输入，头显设备尚未选定。文档附有[展柜对照](Docs/TheSixthChime/BindingReview/README.md)、[角色与阅读动作](Docs/TheSixthChime/MotionVR/README.md)及测试范围。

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

## 测试与构建

Unity 顶栏的 **Arcane Archive → 跟踪交互预览** 可选「白馆」或「主线」。进入白馆后按 `N`，鼠标指向「浏览示例」再按中键，加载 33 本示例书。用 `J/L` 转头，`Y` 重新居中。预览使用独立存档。退出 Play 后可从 **Arcane Archive → 构建 Windows x64** 生成本地运行版。

参阅 [运行说明](Docs/TheSixthChime/Runbook.md)。测试探针必须预先生成专用资料根，禁止指向正式玩家数据。脱离真实键鼠、采用定位夹具或使用 F6 的回归均在证据中明确标记。

[原版本历史与协作索引](Docs/RepositoryGuide.md) · [素材许可与来源](Docs/TheSixthChime/Credits.md)
