# 第六声钟响 · VR 模拟录制与交付

2026-12-21 · Unity 6000.3.25f1

## 给报告撰写者

这组素材取自 Unity Game 视图。程序模拟头部朝向、摇杆幅度、手柄指向与按键，交互和视觉反馈由游戏本身处理。各段从相应的测试位置开始，主线片段使用隔离存档。没有采集 PICO Space Pro 头显画面、真人动作或真机帧率。

[英文 VR 素材库](VR-Report-EN/README.md) 提供 5 段无声 MP4（1920 × 1080，30 帧/秒）和 16 张同尺寸 PNG。解压 `TheSixthChime-VR-EN.zip` 后，打开 `VR-Report-EN/index.html` 可离线选图。逐图说明见 [Captions.md](VR-Report-EN/Captions.md)。

| 文件 | 图号 | 时长 | 可观察到的内容 |
| --- | --- | --- | --- |
| 01-entry.mp4 | 01–03 | 12.50 秒 | 进入白馆，目光从悬书转向登记桌，射线对准电脑并打开入馆面板 |
| 02-search.mp4 | 04–06 | 15.30 秒 | 用右扳机逐字输入 PAPER BRIDGE，查看书名、架位和摘录 |
| 03-shelf.mp4 | 07–10 | 14.20 秒 | 跟随 IRIS 到 G01 · T01，取下 Paper Bridge，双手展开，合书归还 |
| 04-file.mp4 | 11–13 | 8.50 秒 | 观察书格的嵌线，扣右扳机归档，护印生效后目标切换 |
| 05-relay.mp4 | 14–16 | 10.80 秒 | 观察修复队员，转向水晶，确认并进入后续漫画 |

## 在 Unity 里补拍

1. 退出 Play，确保没有正在运行的头显或其他录屏工具。打开 Game 视图，选 1920 × 1080，录制时保持 Game 视图可见且分辨率固定。
2. 点击 **Arcane Archive → 跟踪交互预览 → 录制白馆导览**。该入口自动录制第一段，使用独立资料目录。角色会环视、走近登记桌、放慢脚步并停下确认。正常播放和真机输入不使用这套自动动作。
3. 等 Console 出现“VR 模拟导览录制完成”。本次 `Logs/TheSixthChime/Preview-…` 中有 `VR-preview.mp4` 和 5 张关键帧 PNG。编码用时会随电脑性能变化。完整录制后可以继续手动操作。切换分辨率或提前停止 Play 会中断本次录制。
4. 若需自由操作，使用 **跟踪交互预览 → 白馆 / 主线**。用 WASD 行走，J/L 左右转头，U/O 抬头低头，鼠标指向，中键或 V 确认，N 返回。短按作小幅修正，长按加速，松开后减速。其余四段为分场景测试录制，自动导览菜单只复现白馆入馆片段。
5. 测试实际头显请按 [PICO 操作与验收](PicoOptimization-20261220.md) 连接 PC VR，使用另外的真机测试入口。

## 工程与运行版

- Unity 工程压缩包收录 `Assets`、`Packages`、`ProjectSettings` 和必要说明，含实际大文件。解压到较短路径后，用 Unity Hub 添加包含这三个目录的文件夹。首次导入需重建 Library，包管理器可能需要联网与 Git。打开 `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`。
- Windows x64 压缩包使用此前验证过的 `038d337d` 游戏构建，未包含本次英文检索键盘调整。完整解压后启动 `TheSixthChime.exe`。PC VR 使用 Windows 串流与两只运动手柄。
- 本地英文素材包位于 `Builds/TheSixthChime/Delivery-20261221-EN/TheSixthChime-VR-EN.zip`。原有工程和 Windows 运行包留在 `Builds/TheSixthChime/Delivery-20261220`。

## 脚本与复测

- [TrackedPreview.cs](../../Assets/Scripts/Visuals/Editor/TrackedPreview.cs) 增加录制入口和手动预览加减速。检查普通预览中短按、长按、松手、反向及输入框焦点，再退出 Play 验证初始场景与存档路径恢复。
- [TrackedTourRecorder.cs](../../Assets/Scripts/Visuals/Editor/TrackedTourRecorder.cs) 及同名 `.meta` 实现独立输入、录制、关键帧和停止清理。检查视频中的金色射线与入馆面板，确认结束后恢复手动输入和时钟。
- 英文重录覆盖登记桌、英文检索、取还书、归档和核心中继。五段通过 Unity 逐帧解码，分别为 375、459、426、255、324 帧。退出后已恢复主菜单场景并解除模拟输入。英文键盘改动与验证步骤见[英文录制说明](VR-Report-EN/README.md#reproducing-the-search-demonstration)。
