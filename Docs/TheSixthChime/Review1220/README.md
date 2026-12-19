# 《第六声钟响》演出与亮度调整 · 2026-12-20

工作区为 project123，起点为 main 分支 19a51a12。参阅 [12 月 19 日交接](../Stability-20261219/Progress.md)。本轮依据《我的建议》和补充反馈调整，旧试玩报告已另行分工。

## 三场击败镜头

| 场次 | 处理 | 开头 | 中段 | 收尾 |
| --- | --- | --- | --- | --- |
| 缚魂者 | 2.8 秒。先留出头顶空间，绕向侧面，跟随灵魂升起并拉远到祭坛。获胜时清除残留攻击光圈。 | [开头](Defeat1-0.png) | [中段](Defeat1-1.png) | [收尾](Defeat1-2.png) |
| 守卫 | 3.35 秒。随倒地动作降低注视点，升高机位并推近。 | [开头](Defeat2-0.png) | [中段](Defeat2-1.png) | [收尾](Defeat2-2.png) |
| 骑士 | 3 秒。从低角度向后上方拉开，给双翼和盾牌保留空间。 | [开头](Defeat3-0.png) | [中段](Defeat3-1.png) | [收尾](Defeat3-2.png) |

演出时隐藏第一人称武器，加入轮廓光、碎片、黑边和防穿墙检测。结束时恢复视角与武器。“减少动效”使用固定机位，“镜头震动”控制起始震动。

[第一关战斗画面](Hall.png)中，中央点光强度从 16 调到 26，月光从 1.1 调到 1.65，正面补光从 0.8 调到 1.32。场景和重建脚本同步更新，其他关卡常规照明保持原值。

## 菜单、剧情和尾声

- 使用建议文档中的海报，沿用图上英文标题。右侧为文字按钮。[中文菜单](MenuCN.png) · [英文菜单](Menu.png)
- 开场白字取消底板，电影黑边取消金线。污染标题加入错位与碎屑，辉煌标题改用金色扫光配深色字幕。左上任务提示去掉大面积阴影。[开场](Opening1.png) · [污染](Opening3.png) · [辉煌](Glorious.png)
- 三战左上角提示 F6。按住左 Alt 可用鼠标点击跳过，Esc 仍暂停。[暂停界面](Warden.png)也有跳过入口。首战仍须到北侧控制台选择契约结果。
- 首次通关后沿金色星尘前往[红椅和茶几](Table.png)。靠近后按 E 或左键坐下，自动[阅读《纸桥》](Chair.png)。合书进入《明天见》。完整播放或跳过后按 Esc 起身，再按 Esc 打开[馆藏菜单](Visit.png)。
- 中文和英文界面共用提供的英文录音，字幕随语言切换。仅在开场和尾声配音。断联处加入失真，告别处加入钟表节拍和钢琴。漫画保留环境声。[尾声片段](Finale3.png)来自首次完整播放，此后微调了背景亮度和坐姿恢复。

## 验证方式与范围

Windows Unity 6000.3.25f1 编辑器使用隔离存档，通过脚本进入章节、推进战斗、调用按钮和交互逻辑并截图。可按下列步骤手工复验。

1. 从主菜单切换中英文，检查海报、已有存档入口和设置。播放开场，查看断联与转场处的字幕、黑边和标题。
2. 逐章进入三战，检查首战走道、锚点和敌人。分别通过正常击败、F6、左 Alt 点击和暂停菜单复验。观察近墙、背光和不同视野下的构图，确认结束后可操作或进入结算。
3. 用两个未看过尾声的通关测试档，在恢复后的图书馆坐下并合书。分别完整观看和点击跳过，确认五段语音顺序、已观看标记、起身和馆藏入口。重新载入该档复查。
4. 用测试资料验证个人馆藏的导入、上架、检索、阅读和续读。重新打包后复验真实键鼠、不同宽高比、减少动效及震动开关，并用耳机检查混音。

已实测三战跳过回调和击败演出、首战控制台返回、第二战结算、菜单和剧情关键帧、尾声完整播放和跳过、已观看标记及起身后的登记入口。收尾时已退出测试模式，回到 MemoryLibraryMenu。最后一次震动开关改动已通过编译检查，Unity Console Error 为 0。未逐项完成上述手工回归、完整个人馆藏回归或独立包实机验收。12 月 19 日的 Windows 包不含本次修改。

## 场景与资源

- Assets/Scenes/SoulbinderComplete.unity
- Assets/CloudMemoryLibrary/Resources/WhiteArchive/Guide.shader
- Assets/CloudMemoryLibrary/Resources/WorldMerge/opening.json
- Assets/CloudMemoryLibrary/Resources/WorldMerge/SixthChimePoster.png 和对应的 .meta
- Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/ 下新增 iris_01 到 iris_07、iris_07_glitch、iris_farewell_0 到 iris_farewell_4 共 13 个 WAV 和对应的 .meta

接手时已有的 Assets/Art/ThreeBoss/ThreeBossChinese.asset 改动未纳入本轮。

## 修改的脚本

- `Assets/Scripts/Core/Soulbinder/Editor/SoulbinderSceneBuilder.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderLevel.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Desk.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Directions.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Language.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Lounge.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Stardust.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.cs`
- `Assets/Scripts/UI/RecoveryMenu.Campaign.cs`
- `Assets/Scripts/UI/RecoveryMenu.cs`
- `Assets/Scripts/UI/SixthChimeStoryAudio.cs`
- `Assets/Scripts/UI/WorldMergeOverlay.cs`
- `Assets/Scripts/Visuals/BossDefeatCinematic.cs`
- `Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs`
- `Assets/Scripts/Visuals/WorldMergeDirector.Opening.cs`
- `Assets/Scripts/Visuals/WorldMergeDirector.Rebirth.cs`
