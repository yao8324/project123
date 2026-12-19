# 第六声钟响 · 开发交接

基于 main 的 1.1.3（a6a50ff）继续开发。本次没有另编版本号。请先从主菜单跑一遍流程，再按下表找脚本。此前报告里的截图和入口可能属于旧版。

## 第一次打开

1. 用 GitHub Desktop 克隆 https://github.com/yao8324/project123 的 main，或在已有仓库检查本地修改后 Fetch、Pull。在仓库根目录运行 `git lfs pull`。如果只看到 README，先用 `git sparse-checkout list` 检查稀疏检出。确认磁盘空间足够后，可在自己的克隆中用 `git sparse-checkout disable` 恢复完整工作区，再拉 LFS。
2. Unity Hub 添加同时含 Assets、Packages、ProjectSettings 的目录。等导入和编译结束。若模型或中文字体缺失，先检查 LFS，避免直接保存缺资源的场景。
3. 打开 [MemoryLibraryMenu.unity](../../Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity)，点击 Play。用空槽开始，已有进度请另选槽。空档不直接显示白馆，勿跳过菜单单开战斗场景判断故障。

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

新漫画资源在 [InkStory](../../Assets/CloudMemoryLibrary/Resources/WorldMerge/InkStory)。正常游玩无须 Python。重绘时修改 KnockPreview 下的 plates.js、scenes.js 和 preview.html。安装 Python Playwright 并具备 Edge 后，从项目根运行 `python Docs/TheSixthChime/KnockPreview/export_plates.py`，将重写画片和敲击声。保留 sound.wav 和 Unity 的 .meta，检查生成差异再提交。

## 下一位同学建议先做什么

1. **先手动通关一次。** 自动主线已借助定位、按钮回调和 F6 跳战到白馆，最终污染为 0。最后一次笔尖与构图微调后仅复测开场。请不用 F6 跑三战，覆盖失败重试、暂停、退出续玩。记录存档槽、复现步骤、预期和实测。
2. **再验收漫画和声音。** 分别走收齐与跳过纸桥两条路线，检查双语、配音结束点、敲击、快翻和返回。缺图先查画片名与 Resources 路径。尚未人工逐页验收。
3. **最后测交付包。** 在干净克隆检查 LFS、Console、启动场景及 Windows 构建。测试第四本、重名文件、空文件、超限和重启。当前交付为工程，未验证新 EXE。

自动测试入口为 Visuals/Editor/WorldMergeMainlineProbe.cs。使用独立测试目录和标记文件，严禁指向玩家存档。以日志 RESULT PASS 和实际覆盖范围判断，不能只看退出码。详见 [分阶段修改和测试记录](Immersion05-Progress.md)。记录中的 Logs 路径仅指开发机，仓库不含本轮日志。

提交时同步资源和 .meta，保留队友改动。不要提交 Library、Temp、Logs、UserSettings、个人文件或测试存档。请在交接记录追加姓名、改动文件、已测步骤及遗留问题。
