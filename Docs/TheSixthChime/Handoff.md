# 第六声钟响 · 开发交接

本轮从 main 的 `73b9b588` 开始，沿用原有场景、画风、剧情和存档体系。先看[PICO Space Pro 操作、优化清单和验收记录](PicoOptimization-20261220.md)。模型与动作的早期对照见[上轮交接](ReadingAndTracking/README.md)。首次打开仍从主菜单开始。

## 第一次打开

1. 用 GitHub Desktop 克隆 https://github.com/yao8324/project123 的 main，或在已有仓库检查本地修改后 Fetch、Pull。在仓库根目录运行 `git lfs pull`。如果只看到 README，先用 `git sparse-checkout list` 检查稀疏检出。确认磁盘空间足够后，可在自己的克隆中用 `git sparse-checkout disable` 恢复完整工作区，再拉 LFS。
2. Unity Hub 添加同时含 Assets、Packages、ProjectSettings 的目录。等导入和编译结束。若模型或中文字体缺失，先检查 LFS，避免直接保存缺资源的场景。
3. 打开 [MemoryLibraryMenu.unity](../../Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity)，点击 Play。用空槽开始，已有进度请另选槽。空档不直接显示白馆，勿跳过菜单单开战斗场景判断故障。

想直接看改动，可以从 Unity 顶栏的 **Arcane Archive → 跟踪交互预览 → 白馆** 进入。按 `N`，鼠标指向“浏览示例”后按中键。`J/L` 转头，`Y` 将面板移回面前。预览数据与正式存档分开，退出 Play 后恢复原来的启动场景。[完整预览操作和头显接入说明](ReadingAndTracking/README.md)也涵盖主线。

有 PICO Space Pro 和两只运动手柄时，先启动 Windows PC VR 串流，再用 **Arcane Archive → PC VR 真机测试 → 白馆 / 主线**。正式游玩默认自动检测，在封面设置里可以切回桌面。

## 玩家实际会经历什么

图书馆在黎明前反复重置。玩家跟随 IRIS 的求救找到档案台，调查失踪的馆员，修复三道封印。通关后可以继续在恢复的白馆中阅读个人文件。

|阶段|操作和通过标准|
|---|---|
|开场|看钟塔序章，调查档案台。核对《门后第三下》的敲击、字幕、手部画面，再翻到维护手册。切换语言后检查文字是否溢出。|
|探索|WASD 移动，鼠标观察，E 交互。检视时拖动旋转、滚轮缩放、R 复位、F 收集，Tab 打开记忆背包。试一次选错书架，确认碎片还在。|
|战斗与封藏|依次面对缚魂者、典狱长、圣骑士。左键连斩、右键防御、Shift 冲刺、1–4 技能、I 装备。首战后处理灵魂，领取现场记录，按指引带回大厅封藏。保存退出并继续，确认没有丢书或重复发书。|
|修复与终幕|依次修复外环、内环及核心。不做可选净化时污染依次为 100、70、40、10、0。末段按住鼠标沿线拖动或按 Enter 请求引导，确认「迎接天亮」。|
|白馆|使用测试用 TXT 或 Markdown，每份不超过 256 KB。核对第四本开启新展廊，用 F 检索、B 看书单、G 找向导，点击阅读。重启核对馆藏。个人文件保留在本机，勿提交。|

## 改哪一块，先读哪里

下列脚本均以 Assets/Scripts 为根。修改前先看 [项目协作规则](../../AGENTS.md)。

|目标|入口及注意事项|
|---|---|
|入口、双语、存档|UI/MemoryLibraryScreen.Desktop.cs、MemoryLibraryScreen.Language.cs，Core/StorySlots.cs、WorldMergeSettings.cs。坏档不能被自动覆盖。|
|战役和首战续接|Core/BookCampaign.cs、SoulbinderCampaignBridge.cs、Knowledge/ForbiddenBookArchive.cs。分别验证未选择、选完未领书、持书重启。|
|漫画与声音|UI/ChimeStoryFrame.cs 负责左右分格，RecoveryMenu.Campaign.cs 管翻页，SixthChimeStoryAudio.cs 管声音。13 组 55 页对白复用画片。修改页序要同步 Scenes 映射，分别测试有、无纸桥记忆。旧插画不再显示，仍有资源引用，清理前先查依赖。|
|净化、寻路、保存|Visuals/WorldMergePurifier.cs 及 .Ui、.World、.Route 分文件，Core/WorldMergeProgress.cs。写盘成功才推进，失败须能重试。|
|白馆与文件|从 UI/MemoryLibraryScreen.cs 及同名分文件跟进入口。不要把玩家资料写入 Assets。|
|PC VR 与输入|Core/PcVrSession.Launch.cs、PcVrSession.cs、TrackedControls.cs、PcVrQuality.cs、HeadClearance.cs 管运行时、输入、画质和头部遮挡。UI/TrackedCataloguePanel.cs 与 Knowledge/CatalogueKeys.cs 管头显内选文件和输入。|

新漫画资源在 [InkStory](../../Assets/CloudMemoryLibrary/Resources/WorldMerge/InkStory)。正常游玩无须 Python。重绘时修改 KnockPreview 下的 plates.js、scenes.js 和 preview.html。安装 Python Playwright 并具备 Edge 后，从项目根运行 `python Docs/TheSixthChime/KnockPreview/export_plates.py`，将重写画片和敲击声。保留 sound.wav 和 Unity 的 .meta，检查生成差异再提交。

## 下一位同学建议先做什么

1. **手动跑一遍三场战斗。** 关闭快捷跳战，试不同距离、靠墙和盾牌格挡。记录失败重试、暂停、退出续玩和击败演出是否衔接，附存档槽、复现步骤和实测结果。
2. **再验收漫画和声音。** 分别走收齐与跳过纸桥两条路线，检查双语、配音结束点、敲击、快翻和返回。缺图先查画片名与 Resources 路径。尚未人工逐页验收。
3. **在 PICO Space Pro 上验收。** 换电脑后先检查 LFS、Console 和启动场景。确认 PC 串流、OpenXR 运行时及左右手柄映射，复测双眼画面、转身、贴墙、真实坐姿、文件选择、中文输入与持续帧时间。

[主线测试](../../Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs)提供桌面和模拟跟踪两条路径。使用独立测试目录和标记文件，严禁指向玩家存档。以日志 RESULT PASS 和实际覆盖范围判断。此前的[分阶段修改和测试记录](Immersion05-Progress.md)保留供追溯。Logs 路径仅指开发机。

提交时同步资源和 .meta，保留队友改动。不要提交 Library、Temp、Logs、UserSettings、个人文件或测试存档。请在交接记录追加姓名、改动文件、已测步骤及遗留问题。
