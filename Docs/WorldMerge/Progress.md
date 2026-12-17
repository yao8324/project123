# World Merge — 进展记录

> 按提示词文档执行，每个阶段只追加必要事实。换 Agent 或上下文中断时先对照本文件、当前代码与 `git diff`，复验后再继续。

## Phase 0 基线（2026-12-17）

- 目标工程（唯一）：`E:\unity_project\CloudMemoryLibrary`。分支 `main`，HEAD `ac91090 引导修正`。旧归档 `E:\unity_project\My project` 不修改；提示词目录只读。
- 执行前本地已有改动（原样保留，不回退）：
  - `Docs/MilanV6Unity/console_errors.log`（MCP 启动失败的日志追加，非本次开发内容）
  - `ProjectSettings/EditorBuildSettings.asset`（仅换行差异）
- 工程版本：Unity `6000.3.25f1`（`D:\UnityHubEditor\6000.3.25f1\Editor\Unity.exe`）；URP `17.3.0`、Input System `1.20.0`、uGUI `2.0.0`、TMP、Timeline `1.8.13`、Unity MCP（`com.coplaydev.unity-mcp`）。
- 编辑器实例：通过 Unity MCP 连接 `CloudMemoryLibrary@011487a48e1f1d04`（编辑器已打开），Console 无 Error/Warning。
- 启用场景（Build Settings，5 个）：`Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`（首场景）、`MemoryLibraryVisit.unity`、`MemoryLibraryRoom.unity`、`Assets/Scenes/IMMonster_ThreeBoss_Book.unity`（战役/污染大厅）、`Assets/Scenes/SoulbinderComplete.unity`（第一章外部关卡场景）。`MilanLibrary_Magic_V6.unity` 与 `LibraryMain.unity` 未启用。
- 现有入口梳理：
  - 主菜单 `MemoryLibraryMenu`：`MemoryLibraryScreen(Mode.Menu)` → `ShowMainChoices()`，现有按钮「参观图书馆」→ Visit 场景、「进入主角房间」→ Room 场景、设置（语言）。
  - 参观/辉煌图书馆 `MemoryLibraryVisit`：`MemoryLibraryScreen(Mode.Visitor)` → `InstallArchive()`（实例化 `Resources/WhiteArchive/WhiteArchive`）→ `ShowVisitMenu()`（入馆登记：导入/打开上次馆藏/示例/体验扩建 3+1/IRIS 向导/减少动效），馆藏检索、阅读、书单、展廊沿用 `VisitorCatalogue` + `ArchivePlacement`。
  - 主角房间 `MemoryLibraryRoom`：`MemoryLibraryScreen(Mode.Bedroom)`，电脑桌面 `MemoryLibraryScreen.Desktop.cs` 中「打开《裂隙守望》」调用 `MemoryLibraryFlow.EnterRiftwatch()`（设置 `enteredFromBedroom`）。
  - 战役/污染大厅 `IMMonster_ThreeBoss_Book`：同一物体上挂 `RecoveryMenu`（`DefaultExecutionOrder(-100)`）、`BookCampaign`、`BossEncounter` 等；`BookCampaign.Start()` 现有逻辑为回到入口并 `menu.ShowBook(definition.book)`（书页含「开始故事」`StartChapter(0,true)`、单章练习、在线档案馆、查看修复报告、返回房间/退出游戏、记忆上传阵、检索馆藏、设置）。第六章依赖 `Campaign.asset`（`Assets/Art/ThreeBoss/Campaign.asset`）定义：第一章 `externalScene = SoulbinderComplete`，第二、三章场景内 Boss（knight），第三章含「完成核心封印」relayComic 与 ending。
  - 战役结束链：`AdvanceChapter()`（最后一章）→ `Complete=true` → `SaveReport()` → `Show(ending, StoryStep.Ending, true)`；结局页 `ReturnsToBook == true`，按钮/`ContinueStory()` 目前直接 `ReturnToBook()`。`OpenReport()` 也会走 `StoryStep.Report`（同样 `ReturnsToBook`，不能据此触发重生）。
  - `MemoryLibraryFlow` 静态状态：`enteredFromBedroom`、`returningFromRiftwatch`，`SubsystemRegistration` 复位。
  - 编辑器验收脚本：`ArcaneArchive.Visuals.Editor.MemoryLibraryAcceptance.Run()`（Play 模式 UI 流程）；`ArchiveWindowsBuild.Run()` 输出到 `Builds/ArchiveStory/IMMonster.exe` 并调用 `EditorApplication.Exit`，只能在独立批处理中调用。
- 语音：Windows SAPI 可用语音 `Microsoft Huihui Desktop`（zh-CN，Female，enabled）、`Microsoft Zira Desktop`（en-US，Female，enabled），可离线导出 WAV。
- 构建支持：`windowsstandalonesupport` 已安装；当前工程尚无 `Builds/` 目录。
- 已知注意：`Assets` 含 5.2 GB 资源，均为本地已检出（非 LFS 指针占位）；`MemoryLibraryAcceptance` 依赖旧按钮名「参观图书馆」「进入主角房间」，进入 Phase 1 需同步更新为新的入口流程。

## Phase 1 主线先跑通（已完成，2026-12-17）

已修改/新增脚本：
- `Assets/Scripts/Core/MemoryLibraryFlow.cs`：新增一次性到达意图 `Arrival { None, MainStory, RecoveredLibrary }`、菜单来源标记 `enteredFromMenu`、`CanReturnToMenu / ReturnToMenu()`、`EnterRiftwatchFromMenu()`（自由体验入口，返回目标为主菜单）、`BeginMainStory()`（开场自然结束/跳过共用交接）、`ConsumeMainStoryArrival()`、`BeginRecoveredLibrary()` / `ConsumeRecoveredLibraryArrival()`。保留 `EnterRiftwatch()`（卧室来源）与 `CanReturnToBedroom` 语义，`SubsystemRegistration` 复位全部静态字段。
- `Assets/Scripts/Core/WorldMergeSettings.cs`（新增）：`ReducedMotion` 偏好，存 `PlayerPrefs`（`CloudMemoryLibrary.ReducedMotion`），独立于馆藏/存档。
- `Assets/Scripts/Visuals/WorldMergeDirector.cs`（新增，Phase 1 临时转场版）：`PlayOpening()` / `PlayRebirth()` 单例入口，黑场淡入淡出后统一走 `Handoff()`（防重入）→ `MemoryLibraryFlow.BeginMainStory()` / `BeginRecoveredLibrary()`。Phase 2 将替换为完整 3D 舞台演出，但交接函数保持不变。
- `Assets/Scripts/Core/BookCampaign.cs`：`Start()` 先 `ConsumeMainStoryArrival()`，成功且入口就绪时调用 `StartChapter(0,true,true)` 直接进入序章并跳过旧书页，失败回退 `ShowBook`；`StartChapter(index,sequential)` 保留原签名，`mainLine` 仅在主线直达时为 true；新增 `CompleteEnding()`：仅 `step==Ending && mainLine` 时触发一次 `WorldMergeDirector.PlayRebirth()`，其余（Report、自由体验、单章练习）走 `ReturnToBook()`；`ReturnToBook()` 清除 `mainLine/rebirthRequested`。
- `Assets/Scripts/UI/RecoveryMenu.Campaign.cs`：战役书页在 `CanReturnToMenu` 时显示「返回主菜单」→ `MemoryLibraryFlow.ReturnToMenu()`；结局/报告文本页的「回到书页」改为调用 `Campaign.CompleteEnding`。分页漫画最后一页仍走 `ContinueStory()` → `CompleteEnding()`。
- `Assets/Scripts/UI/MemoryLibraryScreen.Language.cs`：主菜单改为品牌 + 主按钮「开始游戏」+ 次级入口「自由体验」+ 设置；新增自由体验子页（辉煌的图书馆 / 污染后的图书馆 / 主角房间 / 设置 / 返回）；设置面板加入「减少动效」开关（片头播放前可开）。`MemoryLibraryFlow.EnterRiftwatchFromMenu`（自由体验）。`ReturnFromLanguageSettings` 记住来向。
- `Assets/Scripts/UI/MemoryLibraryScreen.cs` / `.Desk.cs`：Visitor 模式在恢复到达时调用 `ShowRecoveredArrival()`（Phase 1 直接显示入馆登记，Phase 2 接入 IRIS 提示后再弹登记）。
- `Assets/Scripts/Core/RiftText.cs`：新增英文条目「开始游戏 / 自由体验 / 辉煌的图书馆 / 污染后的图书馆 / 返回主菜单」。

验证方法：Unity MCP 进入 Play 模式，用 `execute_code` 实际触发按钮 `onClick`（编辑器失焦时需先设 `Application.runInBackground = true`），检查活动场景与 `BookCampaign` 状态。

实测结果（全部通过）：
- Play 模式主菜单按钮：开始游戏 / 自由体验 / 设置。
- 开始游戏（并连按两次）：经淡出后进入 `IMMonster_ThreeBoss_Book`，`ShowingStory=True, ChapterIndex=0, Sequential=True, MainLineRun=True, StoryTitle=序章 · 封印破裂, CinematicPlaying=True, menuPage=CampaignStory`，未显示旧书页；`CanReturnToMenu=True, CanReturnToBedroom=False`。
- 战役书页（主线直达）含「返回主菜单」，点击回到 `MemoryLibraryMenu`。
- 自由体验子页按钮：辉煌的图书馆 / 污染后的图书馆 / 主角房间 / 设置 / 返回。
- 自由体验 → 污染后的图书馆：进入战役场景旧书页（含「开始故事」、单章按钮、「返回主菜单」）；点「开始故事」后 `Sequential=True, MainLineRun=False`。
- 主线结局路由（反射将 `step` 置为 `Ending` 且 `MainLineRun=True` 后调用 `CompleteEnding` 两次）：经转场进入 `MemoryLibraryVisit` 并弹出访客登记菜单，未重复触发，Director 已销毁。
- 自由体验结局、`Report` 页调用 `CompleteEnding`：均返回书页（`menuPage=DeepExplore`），未触发重生。
- `EnterRiftwatch()`（卧室来源）：书页显示「返回房间」、无「返回主菜单」；点击后回到 `MemoryLibraryRoom`。
- 编译：Console 0 Error（仅保留原有 2 条 warning：`SealRepairCinematic.light` 隐藏、`archiveRelicsPrepared` 未使用）。

遗留/待办：主线结局目前仅为 0.4 秒临时黑场（Phase 2 替换真实开场与重生演出）；`MemoryLibraryAcceptance` 仍引用旧按钮名待更新；《污染后的图书馆》入口名称待后续在战役界面统一。

## Phase 2 开场与重生演出（已完成，2026-12-17）

新增/修改脚本与资产：
- Shader（`Assets/CloudMemoryLibrary/Resources/WorldMerge/`）：`HoloScreen.shader`（全息屏展开/扫描线/玻璃/故障横带与缺行/猩红侵蚀/收拢）、`StageComposite.shader`（明亮世界 RT + 腐化世界 RT 合成：`_Mix/_Mask` 裂纹空间遮罩/`_Distort` 全屏扭曲/`_Split`/`_Tear`/`_Corrupt`/`_Rim`/`_Vignette`/`_Fade`/`_Brightness`）、`StageParticle.shader`（加法软点粒子）、`CorruptedSurface.shader`（腐化大厅：暗紫基底 + 细脉络红色发光 `_GoldVein` 可转金）、`Emblem.shader`（金/暗馆徽）。
- 配置：`Assets/CloudMemoryLibrary/Resources/WorldMerge/opening.json`（可编辑：全部时间节点、台词窗口与中英文文本、警告/标题/IRIS/收尾台词）；`Assets/Scripts/Core/WorldMergeConfig.cs`（读取与默认值）。
- `Assets/Scripts/Visuals/WorldMergeMesh.cs`（程序化面板/四边面/梁/环网格与馆徽网格，含残破版）。
- `Assets/Scripts/Visuals/WorldMergeStage.cs`、`WorldMergeStage.Particles.cs`（新增）：运行时构建双摄像机舞台（BrightLayer=29、DarkLayer=28；两台相机各渲染 layer 到 RenderTexture 并关闭后处理/阴影；实例化 `Resources/WhiteArchive/WhiteArchive` 两次：明亮态用原 `Sunlit` 材质按部件映射 `_Part`/`_Daylight`/`_Sun`/`_Atlas`，腐化态统一 `CorruptedSurface`；馆徽（悬挂链+金馆徽 / 残破暗馆徽）、3D 全息屏玻璃面板、三组确定性粒子：虚空尘、重组粒子 460、灰烬 250（`convergence` 0→1 逆向汇聚并转金））。
- `Assets/Scripts/UI/WorldMergeWaveform.cs`（新增）：波形条 `MaskableGraphic`（能量/故障/速度/种子/采样数可调）。
- `Assets/Scripts/UI/WorldMergeOverlay.cs`（新增）：屏幕空间 Canvas（排序 32000，1280×720 Expand）：StageComposite 全屏 RawImage、底部字幕区/警告副字幕、标题卡、跳过按钮（右上角）、黑场 Fade；世界空间 "Holo Canvas"（840×456，贴在全息屏玻璃上）：IRIS 头/角色行/主台词/主波形/信号条/页脚/顶部猩红警告横幅与暗底。文字使用运行时创建的 Microsoft YaHei TMP 动态字体。
- `Assets/Scripts/Visuals/WorldMergeDirector.cs`（重写为 partial）、`WorldMergeDirector.Opening.cs`、`WorldMergeDirector.Rebirth.cs`（新增/重写）：开场 51.8s 分镜（0–4s 虚空+屏幕展开；4.3–25.2s 七句 IRIS 台词逐句配音+字幕+波形；25.6s 起顶部猩红「污染值增高！传送中…」完整可读（底部副字幕全程完整）；28.6s 起故障碎字/缺行/红色侵蚀/屏幕向中心收拢；32.0–33.0s 硬切纯黑+全部停音；33.0–39.5s 粒子沿地板/书架/楼梯/窗框汇聚并分阶段显露白馆（0.34/0.52/0.74），39.5s 起干净全景≥2s；40.6s 起 辉煌→污染 glimpse→龟裂→交叠→转暗（≥2 次往返、空间遮罩/全屏扭曲波及四角与中央），47.15s 峰值骤停到稳定污染大厅；47.9–50.6s「污染后的图书馆」淡入淡出；51.2–51.8s 淡出→`Handoff(BeginMainStory)`）。减少动效分支：无手持抖动/roll/碎屏收拢（缩放 1→0.74）、扭曲≤0.08 无 mask/split/tear、温和 glimpse+交叉淡入。重生 11.9s：灰烬逆向汇聚变金、暗馆徽 `_GoldVein` 0→1、白馆 3.0–7.6s 显露（`_Mix=1-reveal`）、扭曲衰减、IRIS 收尾配音 4.2s 起、标题「辉煌的图书馆」7.2–10.4s、结束 `Handoff(BeginRecoveredLibrary)`；全程可跳过（按钮/Space/Enter，与自然结束共用 `Handoff` 防重入）。
- 音频：`Tools/WorldMerge/synth_voice.ps1`（SAPI 离线合成 16 句中英文原始语音，`voice_lines.json` 存文本）、`Tools/WorldMerge/build_audio.py`（机械音色处理 + 第 7 句故障版 3.36s + 12 个合成音效）。产物在 `Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/`（本机 SAPI 合成，无第三方素材，许可：系统自带语音离线生成/自写脚本生成）。
- `WorldMergeSettings.ReducedMotion` 读取在 `Begin()`；`RiftText` 已含开场/重生所需中文对应英文由 config 提供。

实测（Play 模式 + `DebugSeek(t)` 逐时刻截图 + 音频状态采样，证据见 `Logs/WorldMerge/`）：
- 开场 25 个时间点帧见 `Logs/WorldMerge/opening/debug/sheet.jpg` 与 `t*.jpg`；音频采样见 `Logs/WorldMerge/opening/debug/audio_log.txt`（0.25s boot、0.55s screen_open、2.5s beep、4.3–25.2 各句 voice_zh_01..07、25.9s alarm 循环、28.6s 起 voice_zh_07_glitch + glitch_burst、32.5s 无任何音源在播、33s reform_pad、40.6s twist_tone、42.7s crack_low、骤停时停 twist/crack 并起 dark_ambience）。
- 重生 10 个时间点帧见 `Logs/WorldMerge/rebirth/sheet.jpg` 与 `r*.jpg`；音频采样 `Logs/WorldMerge/rebirth/audio_log.txt`（sweep 0s 起、voice_zh_08 4.2s 起）。
- 自然结束交接：`DebugSeek(51.9)` → `IMMonster_ThreeBoss_Book`，`BookCampaign mainLine=True MainLineRun=True ChapterIndex=0 ShowingStory=True`，Director 已销毁；日志 `Logs/WorldMerge/opening/flow_log.txt`。
- 跳过：点击跳过按钮 + 连点两次 + `RequestSkip` 两次共 4 次触发，仅进入一次战役，无报错；日志 `Logs/WorldMerge/opening/skip_log.txt`。
- 减少动效（`Logs/WorldMerge/opening/reduced_motion/*.jpg`）：全息屏不倾斜不抖动、稳态构图；扭曲段仅温和 glimpse（42.8s 明亮）→ 交叉淡入暗馆（45.6s 半混合）→ 稳定暗馆（47.4s），无龟裂遮罩/撕裂/色散。
- 英文（先切 English 再启动，`Logs/WorldMerge/opening/english/*.jpg`）：全息屏台词/角色行/警告（两行完整）/页脚/标题「The Corrupted Library」/跳过按钮均为英文，底字幕英文；`en_04_8/16_0/26_6/29_8/48_6/50_0`。
- 修复记录：全息屏透明层改用 layer 29（原 layer 30 `TemporalAfterimages` 被 URP 渲染器 transparent 遮罩排除导致不渲染）；全息玻璃边框与文字对齐；合成遮罩在 `_Mask=0` 时为 0；腐化材质脉络由大块改为细纹；跳过按钮移至右上角；AudioSource 不再重命名 Director 物体。
- 未验证/限制：无法真人试听（音频仅验证了 WAV 时长/峰值非静音、触发时机与无叠加）；手动真实鼠标点击用 `onClick.Invoke`/输入事件代替；真实整段 51.8s 实时播放未逐帧录屏（用时间采样覆盖）；UHD 4K 分辨率下渲染 RT 3840×2160 偏重未做性能基准。
- Console：0 Error（仅原有 2 条 warning）。

## Phase 3 污染大厅交互碎片与净化（已完成）

新增/修改：
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/purify.json`（新增，可编辑配置）：`hallScene`、`collectibleRange:3.6`、`inspectAimDegrees:9`、`shelfRange:3.4`、`shelfAimDegrees:16`；`nodes`（side1=97、side2=94、side3=91、sideAll=90、repair1=70、repair2=40、repair3=10、finalSeal=0）；`shards` 3 条（id/中英名称/一行记忆/对应 shelfId/颜色/位置）：晨光碎片 dawn（-2.9,1.02,6.55 → west_dawn）、摇篮曲碎片 lullaby（2.9,1.02,5.75 → east_lullaby）、纸桥碎片 paperbridge（-2.85,1.02,4.75 → west_bridge）；`shelves` 3 条（西侧旧书架·晨读 -4.05,6.45,yaw90；东侧旧书架·童谣 4.05,5.35,yaw-90；西侧旧书架·手工 -4.05,4.35,yaw90；中英名称与修复描述）。
- `Assets/Scripts/Core/WorldMergePurifyConfig.cs`（新增）：配置模型 + `Load()`（缺失/解析失败回落内置默认值）+ 取名/取记忆/颜色解析等辅助。
- `Assets/Scripts/Core/WorldMergeProgress.cs`（新增）：节点式污染与碎片背包持久化（`persistentDataPath/WorldMerge/purify-progress.json`，与其他存档隔离；`Load/ReloadFromDisk/Normalize/Persist/SaveFilePath`、`Evaluate/IsNodeSatisfied/NodeTarget`、`Collect/Select/Purify/MarkRepair/MarkFinalSeal`、`PurifiedShelfCount/CollectedCount/IsCollected/IsUsed/IsShardAvailable/IsSelected`，`Changed` 事件）。
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/` 新 shader（全部 `ShaderUtil.ShaderHasError=false`）：`MemoryShard.shader`（晶体分面着色+程序刻纹）、`ShardOutline.shader`（反壳描边）、`ShardRune.shader`（加法符环）、`CorruptedShelf.shader`（顶点色=修复后颜色；`_Purify` 0→1：暗化去饱和+3D 细黑纹/红光脉络自下而上退去+冷色高亮）、`ShelfLamp.shader`（灯球红→暖金）。
- `Assets/Scripts/Visuals/WorldMergeMesh.cs`：`WorldMergeMeshBuilder.Crystal(...)` 新增不规则双锥晶体网格。
- `Assets/Scripts/Visuals/WorldMergePurifier.cs`、`WorldMergePurifier.World.cs`、`WorldMergePurifier.Ui.cs`（新增）：仅 `IMMonster_ThreeBoss_Book` 场景且主线（`BookCampaign.MainLineRun`）时生效。程序化搭建：3 个腐化书架（柜体+破损书/散落书页+修复后满排书+红/暖灯球与点光）、3 个悬浮记忆碎片（晶体+描边+符文环+点光）、大厅灰烬粒子（随污染变化密度/透明度/由灰变金）、净化金尘爆发、IRIS 静电噪声（音量/音高随污染）；HUD「污染值」数值+进度条+「记忆背包 [Tab] ×N」；准星锥角+距离+遮挡（RaycastAll 忽略玩家自身碰撞体）选中提示；`E` 检视 / 净化；`Tab` 背包；检视面板（512×512 RT 独立相机 layer 27 渲染 3D 晶体，左键拖动旋转、滚轮缩放、正背面、名称+一行记忆、「收进记忆背包 F」/「取消 Esc」）；背包面板（图标/名称/×1/对应书架/「已选」高亮，点击行选中/取消，关闭重开保留）；净化动画（黑纹退去、破损书切到修复书、灯红→暖金、金尘）；`BlocksGameMenu/ClaimsInteract` 静态守卫；减少动效时碎片不自旋/浮动且净化动画缩短。
- `Assets/Scripts/Core/BookCampaign.cs`：`TryUseFieldStation()` 非档案分支主线时 `WorldMergeProgress.MarkRepair(ChapterIndex)`；`CompleteEnding()` 主线时 `MarkFinalSeal()`；`OnFieldInteract` 增加 `!WorldMergePurifier.ClaimsInteract` 守卫。
- `Assets/Scripts/Interaction/BookPreviewInteractor.cs`：主线 `TryUseFieldStation()` 同样增加 `!WorldMergePurifier.ClaimsInteract` 守卫（避免准星对准碎片/书架按 E 时同时触发维护手册/修复中继站）。
- `Assets/Scripts/UI/RecoveryMenu.cs`：`Update/LateUpdate` 在 `WorldMergePurifier.BlocksGameMenu` 时跳过暂停菜单输入/光标处理（避免与 Tab/E/Esc 冲突；战斗/剧情键位不改）。

实测（Play 模式，真实 InputSystem 键盘事件 `QueueStateEvent` 驱动 E/F/Tab/Esc，日志 `Logs/WorldMerge/purify/stageB_log.txt`、`stageC2_log.txt`；截图统一 1280×720 jpg 于 `Logs/WorldMerge/purify/`）：
- 默认大厅：HUD 污染值 100（红条）+ 背包 ×0；3 个碎片/书架生成于两侧过道；`p3d_prompt_shard.jpg`（准星对准摇篮曲碎片出现白色高亮符环与提示「[E] 检视记忆碎片 · 摇篮曲碎片」）。
- 检视：`p3d_inspect_front.jpg`（名称「摇篮曲碎片」+一行记忆+提示+按钮）、`p3d_inspect_back.jpg`（旋转到背面，轮廓/切面不同）、`p3d_inspect_zoom_in.jpg`（滚动放大 0.7×）、`p3d_inspect_zoom_out.jpg`（缩小 1.75×）、`p3c2_inspect_paperbridge.jpg`（纸桥碎片）。
- 取消：Esc 关闭后 `collected=0`、世界碎片仍 active、`BlocksGameMenu=false`，`p3d_after_cancel.jpg`。
- 收集：E 重新打开 → F「收进记忆背包」→ `collected=1`、世界碎片隐藏、toast 提示，`p3d_after_collect.jpg`（HUD 背包 ×1）。
- 背包：`p3d_backpack_one.jpg`（图标/名称/×1/对应书架/「点击选中」）、`p3d_backpack_selected.jpg`（点击行 → 「已选」金框）、`p3d_backpack_reopen.jpg`（关闭再开仍为已选）、`p3c2_backpack_two.jpg`（2 个碎片，晨光已选/纸桥可点）、`p3d_backpack_after_purify.jpg`（净化后空背包提示）。
- 净化与同机位前后对比（东侧旧书架·童谣）：`p3d_shelf_before.jpg`（暗化去饱和木色+红色脉络+稀疏/倾斜书+散落书页+红灯光晕，提示「[E] 净化书架 · 东侧旧书架 · 童谣」）→ 按 E → `p3d_shelf_mid.jpg`（0.72s：暖木色+满排彩色书+暖灯光+金尘，toast「净化成功 · 东侧旧书架 · 童谣 · 污染值 100 → 94」，HUD 94）→ `p3d_shelf_after.jpg`（2.6s 后仍为修复态，污染值 94）。黑纹退去、红光熄灭→暖灯亮起、破损书→满排书、金尘四类变化同机位持久可见。
- 其余书架：`p3c_bridge_before.jpg` → `p3c_bridge_mid.jpg` → `p3c_bridge_after.jpg`（西侧旧书架·手工，94 → 91）；`p3c_dawn_before.jpg` → `p3c_dawn_after.jpg`（西侧旧书架·晨读，91 → 90）；`p3c2_all_restored_hall.jpg`（三书架全部修复后）。
- 异常路径：未收集对应碎片（已选摇篮曲瞄准西侧晨读 / 晨读已收集时瞄准手工）→ 提示「缺少「X」——在大厅中寻找发光的记忆碎片」，toast「缺少对应的记忆碎片——需要「X」」，污染值/已选/库存不变（`p3c2_sel_mismatch_prompt.jpg`、`p3c2_sel_mismatch_toast.jpg`、`stageC2_log.txt` C1–C3）；已净化书架重复按 E 或重复调用 `Purify` 返回 false、污染值不再下降（stageB_log S29–S30）；`Purify` 未选中时返回 false 且不消耗（`node_test_log.txt`）；`Collect` 重复调用返回 false。
- 持久化：净化摇篮曲后关闭 Play 重新进入主线，起始 `pollution=94 purified=1 collected=0 selected=-1`，东侧书架保持修复态、HUD 94、`p3c_persisted_hall.jpg`，背包为空 `p3c_backpack_persisted.jpg`；随后收集晨光/纸桥、选纸桥净化手工、选晨光净化晨读均成功（`stageC2_log.txt`）。
- 剧情/战斗不干扰：`ShowingStory=true` 持续 1.3s 期间 HUD 隐藏、IRIS 杂音淡出至 0.000、交互禁用（`worldRoot` 保留，供剧情镜头）；恢复后 HUD 与杂音（0.185）恢复（`stageC2_log.txt` C26–C28、`p3c_after_restore.jpg`）。
- 兼容：明亮图书馆书单仍为 B；战斗/交互键位未改；E 冲突通过 `ClaimsInteract` 消除（修复前 E 会同时弹出维护手册，「守望档案馆」剧情面板开启并暂停净化，见修复记录）。
- 修复记录：碎片世界可见性误用「背包可用」导致未收集碎片被隐藏；`ClearSight` 改为 RaycastAll 忽略玩家自身碰撞体（原先 Linecast 被自身碰撞体遮挡）；`worldRoot` 原先挂在玩家下随玩家移动导致碎片/书架漂移，改为场景根节点；HUD Canvas 排序 390→420 且检视/背包打开时隐藏 HUD；碎片目标判定/提示对「未收集/未选/选错」区分文案；`BookPreviewInteractor` 中隐藏的 `TryUseFieldStation` 调用导致按 E 同时打开维护手册（已加 `ClaimsInteract` 守卫）；背包行点击/按钮 `onClick` 用真实 `Button` 组件但测试中直接调用 `OnBackpackRowClicked`（未做真实鼠标指针点击）。
- 未验证/限制：真实鼠标拖动旋转与滚轮缩放用直接改写 `inspectYaw/inspectPitch/inspectZoom` 验证渲染结果（输入读取代码路径已审阅但未用真实鼠标事件驱动）；真实指针点击背包行/按钮未模拟；英文界面下碎片/书架/背包文案已内置英文但未逐屏截图。

## Phase 4 污染进度系统与结局呼应（已完成）

实测与补充：
- 节点式污染（`Logs/WorldMerge/purify/node_test_log.txt`，干净存档）：初始 100；依次收集→选中→净化书架 0/1/2：100 → 97 → 94 → 90（第三架同时满足 sideAll=90）；`MarkRepair(0/1/2)` 分别降至 70 / 40 / 10，重复调用返回 false 且数值不变；`MarkFinalSeal()` → 0，重复 false；磁盘重载后 `pollution=0 purified=3` 一致；`Collect` 重复 false、`Purify` 未选中 false 不消耗。游戏内 HUD 实测 100 → 94 → 91 → 90（`stageB_log.txt`、`stageC2_log.txt`），与节点取 min 规则一致。
- 灰烬/灯光/IRIS 杂音随阶段变化：`UpdateAsh` 密度与透明度随 `pollution/100` 变化、颜色在污染 <0.1 区间由灰紫渐变金色；书架红灯光晕随净化暖化、腐化灯随 `corruptPart` 衰减；IRIS 噪声目标音量 `(0.05+0.15*pollution01)`、pitch `0.82+0.28*pollution01` 随污染下降而降低；剧情/战斗（`ShowingStory` 等 `CombatOrCinematic`）期间灰烬 alpha=0、IRIS 噪声淡出停播、HUD 隐藏（`stageC2_log.txt` C26–C28）。修复 `ParticleSystem` 被停用后粒子清空的问题（不再停用灰烬系统，仅在 `particleCount < capacity` 时补发）。
- 三次战后修复：`BookCampaign.TryUseFieldStation` 非档案分支在 `mainLine` 时调用 `MarkRepair(ChapterIndex)`（仅主线；自由体验/独立练习不写主线进度）；最终封印 `CompleteEnding` 在 `mainLine=false` 后调用 `MarkFinalSeal()`。主线战役完整跑到三次修复并验证 UI 数值留待 Phase 5 端到端回归（本次以静态节点测试 + 代码路径确认）。
- 结局呼应（`WorldMergeDirector.Rebirth.cs`）：新增「同一馆徽纹路先熄灭再点亮」——`EmblemDarkMaterial`（同一悬挂馆徽的腐蚀态）`_Corruption/_Emission` 在 t=0.15–1.45s 熄灭至 0，随后 t=1.7–5.4s 以 `_GoldVein` 0→1、`_Emission` 0→1.35×脉动重新点亮为金色脉络；原有灰烬逆向汇聚变金、暗厅→白厅显露、裂隙红→金、扭曲衰减、IRIS 配音（4.2s 起 voice_08）与字幕保留。证据：`Logs/WorldMerge/purify/rd_0_4.jpg`、`rd_1_3_extinguished.jpg`（暗厅红光被压暗）、`rd_3_1_reignite.jpg`（白厅显露+金色馆徽+字幕「你把光带回来了。这里还有空着的书架……愿意留下一段你世界里的记忆吗？」）、`rd_5_2.jpg`、`rd_7_6.jpg`、`rd_10_2.jpg`；日志 `stageD_log.txt`。
- Rebirth 自然结束交接 → `MemoryLibraryVisit`：到达 1s 时 `recoveredPrompt=True`、`modal=False`（未自动弹任何系统文件选择器或面板），画面底部显示 IRIS 收尾台词「IRIS：你把光带回来了。这里还有空着的书架……愿意留下一段你世界里的记忆吗？」（`rd_recovered_prompt.jpg`）；3.6s 后自动进入原有「入馆登记」面板（`modal=True`），可见按钮：导入本地文件 / 载入示例馆藏 / 体验扩建 3 + 1 / IRIS 向导 / 减少动效 / 返回主菜单 / 设置（`rd_recovered_menu.jpg`、`stageD_log.txt`）；未调用任何清理/覆盖馆藏逻辑（`VisitorCatalogue` 原逻辑未改；本机此前无已保存个人馆藏，未创建或清空任何真实馆藏文件）。
- 未验证/限制：Rebirth 中段 `rd_1_3_extinguished.jpg` 因相机距离较远，馆徽熄灭细节观感有限（材质参数变化已由代码与前后帧对比确认）；Rebirth 实时完整 11.9s 未逐秒录屏（用 DebugSeek 采样 6 个时间点）；跳过 Rebirth 的按钮/Space 路径沿用 Phase 2 验证的同一 `RequestSkip`/`Handoff`（本次未重复点击测试）。


## Phase 5 回归测试、全主线端到端与交付（2026-12-17）

回归测试（均使用现有测试入口，未削弱断言；仅做必要的 UI 适配与编辑器保护开关）：
- `MemoryLibraryAcceptance`：58 PASS / 0 FAIL / `RESULT PASS`（`Logs/MemoryLibraryAcceptance/Results.txt`，副本 `Logs/WorldMerge/acceptance_results_phase5.txt`）。覆盖菜单→自由体验→辉煌的图书馆、导入取消/空文件/示例/成功/取消/部分导入反馈、两本本地书生成与落盘、W 移动、上层书架站位、E 读书、原文无丢失、合上书、F 检索「Cloudlight」命中「Windows」并高亮、Esc 关闭、重新打开上次本地馆藏、返回主菜单、自由体验→主角房间、卧室落地/台灯显示器不重叠/座椅/电脑桌面/虚拟文件夹/打开《裂隙守望》/返回房间等。适配项：主菜单入口由旧的「参观图书馆/进入主角房间」改为「自由体验→辉煌的图书馆」「自由体验→主角房间」；示例馆藏数量断言按当前 base 版实际载入的全部示例（不再固定 2 本，改为「含本示例书籍且无未载入」且不含 Import details）；`PointPlayer` 从目标高度向下探地以站上上层画廊；书架旁 F 检索改为 4s 内重试窗口（避开合上书 0.85s 归还动画期间输入被吞）；新增 `KeepEditorOpen` 静态开关（默认 false，保持原批处理 `EditorApplication.Exit` 行为），自动化经反射置 true 时仅退出 Play。产品侧修复（使原断言恢复通过）：`ImportCollection/LoadIslandTour/LoadSaved` 恢复「汇总 + \n + 详情」提示与成功文案；`DeskNote` 当有详情时拆分为 Import status / Details area(Import details) / Scroll hint。上轮 `IMPDBG` 临时日志已删除。
- `ThreeBossCampaignAcceptance`：384 PASS / `Failure: none`（`Logs/RiftwatchAcceptance/Acceptance.txt`，副本 `Logs/WorldMerge/threeboss_acceptance_after.txt`）。验证原战役语义未回退：三章数据、开始故事（非主线练习）、单章练习、失败/重试、F6 跳过、战后与结局返回书页、档案探索、非主线不推进主线；该测试前后 `purify-progress.json` 未被改动（仍保持主线探针结束时的状态），说明独立练习/自由体验不写主线污染进度。仅新增 `KeepEditorOpen` 保护开关。
- 全主线端到端（新增编辑器验证工具 `Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs`，`Logs/WorldMerge/mainline/mainline_log.txt`，`RESULT PASS`，16 项 PASS 检查 + 逐步状态日志；截图 `m0_menu.jpg`–`m25_recovered_menu.jpg`）：
  - 干净存档（污染 100，旧状态备份 `save_before_probe.json`）从主菜单点击「开始游戏」→ 开场播放 1.4s 截图 `m1_opening.jpg` → 通过真实界面「跳过」按钮跳过（另用 `WorldMergeAudioProbe` 的 `skip_space_log.txt` 验证真实 Space 键：`directorGone=True`）→ 进入 `IMMonster_ThreeBoss_Book`，`MainLineRun=True, Sequential=True, ChapterIndex=0, ShowingStory=True`（序章「序章 · 封印破裂」），污染 100。
  - 序章 → 进入大厅（档案台生成，`TryReturnToSpawn` 站到台前 1.25m，按真实 E 键）→ 守望档案馆（污染仍 100）→ 维护手册 → 第一章简报过场（自然结束）→ 继续 → 载入 `SoulbinderComplete`（`SoulbinderLevel.Started=True`）→ F6 跳过：败北演出 → 灵魂控制台 → `Choose("Contain")` → `ExitDemo()` → 返回图书馆 → 第一章战后（Victories=1，污染 100，截图 `m8_ch1_aftermath`）。
  - 战后继续 → 进入档案探索（`FilingArchive=True`，截图 `m9_archive_exploration`）→ `UnlockArchiveWard()` + `AdvanceAfterArchive()`（推进档案探索；未逐步行走至上传阵）→ 第一处修复中继站（-2.40, 5.45）真实 E 键 → `repair1=True`，污染 100→70（PASS），直接进入第二章简报。
  - 第二章简报（继续）→ BossEncounter 战斗（截图 `m12_ch2_combat`）→ F6 跳过 →「已跳过战斗」结果页（截图 `m13_ch2_result`，按钮「查看战后记录」）→ 战后 Victories=2（污染 70）→ 继续 → 第二处修复中继站（2.40, 5.45）真实 E 键 → `repair2=True`，污染 70→40（PASS），中继漫画「中继回讯 · 书库还有人」→ 前往下一处裂隙 → 第三章简报。
  - 第三章继续 → 骑士战 +「裂隙化身现身」过场（自然结束，截图 `m17_ch3_knight`）→ F6 跳过 → 查看战后记录 → 战后 Victories=3（污染 40）→ 继续 → 第三处修复中继站（0, 3.55）真实 E 键 → `repair3=True`，污染 40→10（PASS），中继漫画「书库门开了」→ 完成核心封印 → 结局过场 7s（截图 `m20_ending`，`Complete=True`，「终幕 · 新的守望」）→ 回到书页（`CompleteEnding`）→ `mainLine=false`、`MarkFinalSeal()` 污染 10→0（PASS）→ `PlayRebirth()`。
  - 重生实时截图：`m21_rebirth_early`（暗馆红纹/扭曲）、`m22_rebirth_reignite`（3s 前后金纹馆徽开始重燃）、`m23_rebirth_white`（白馆显露 + IRIS 收尾台词）、`m24_recovered_prompt`（明亮图书馆 + 底部 IRIS「你把光带回来了。这里还有空着的书架……愿意留下一段你世界里的记忆吗？」）、`m25_recovered_menu`（入馆登记面板：导入本地文件/载入示例馆藏/体验扩建 3+1/IRIS 向导/减少动效/返回主菜单/设置，未自动弹系统文件选择器、未清空馆藏）。最终存档：`repair1/2/3=true, finalSeal=true, shelves/shard=false, pollution=0`（PASS，`final` 行）。
  - 实测发现并修复的问题：第一处修复中继站（-2.40, 5.45）紧邻 Phase 3 西侧手工书架，玩家站到站前看向中继站时，净化准星会同时选中背后的书架并抢占 E（提示「缺少纸桥碎片」，按 E 不触发修复）。修复：`BookCampaign` 新增 `FieldStationReachable => CanReachFieldStation()`；`WorldMergePurifier.UpdatePrompt` 在 `campaign.FieldStationReachable` 时让出交互（不显示书架/碎片提示、`ClaimsInteract=false`），离开站点范围后恢复。修复后三处中继站真实 E 均成功；ThreeBoss 回归 384 项全过。
  - 说明/限制：端到端中「菜单开始游戏」「开场跳过按钮」「Space 跳过」「各站 E 键」「F6 跳过」「查看战后记录」「入馆面板」为真实 UI/输入事件；站位使用既有 `TryReturnToSpawn`；剧情页在按 `ContinueLabel` 未匹配到可见按钮时直接调用 `BookCampaign.ContinueStory()`（同一回调）；档案探索推进调用 `UnlockArchiveWard/AdvanceAfterArchive` 而未实际走到记忆上传阵；未做真人完整 3 章实时战斗。

开场实时音频核查（补齐带声音开场证据）：
- 新增 `Assets/Scripts/Visuals/Editor/WorldMergeAudioProbe.cs`：从主菜单真实点击「开始游戏」，实时播放整段开场（不跳过），每 0.25s 记录所有在播 AudioSource 的音源名:clip@播放时刻，日志 `Logs/WorldMerge/opening/debug/audio_log.txt`（211 行，真实耗时 53.13s 自然交接，`RESULT PASS`）：0.50s `boot_hum` → 1.00s `screen_open` → 约 4.3s 起 `voice_zh_01`…`voice_zh_07` 逐句 → `sfx_alarm` 循环 → 28.6s 起 `voice_zh_07` 故障台词 + `glitch_burst` → 40.6s `twist_tone` → 骤停后 `dark_ambience`。`Logs/WorldMerge/rebirth/audio_log.txt` 记录重生段 `sfx_rebirth_sweep` 与 `voice_zh_08`（4.4s 起）。31 个 WAV 的时长/峰值核查表见 `Verification.md`（均为 44.1kHz 单声道，峰值 0.40–0.84，非静音）；本机无人工试听/无外部录屏软件，以「运行中 AudioSource 采样 + WAV 离线分析」作为音频核查方式。

Windows x64 构建与独立启动核查：
- 新增 `Assets/Scripts/Visuals/Editor/WorldMergeBuild.cs`（不调用 `EditorApplication.Exit`，可在打开的编辑器中经 `Build()` 调用，也可批处理 `-executeMethod ArcaneArchive.Visuals.Editor.WorldMergeBuild.Build`）。未在用户打开的编辑器中运行会 Exit 的 `ArchiveWindowsBuild.Run`。
- 产物：`Builds/WorldMerge/win64-20261217-224552/`（新建子目录，不覆盖既有；`CloudMemoryLibrary.exe` + `CloudMemoryLibrary_Data/` + `MonoBleedingEdge/` + `UnityPlayer.dll` + `D3D12/`，约 1.4GB）。构建日志 `Logs/WorldMerge/build/build_log.txt`：`result=Succeeded`，0 errors，5 warnings，5 个启用场景（顺序 Menu → Visit → Room → IMMonster_ThreeBoss_Book → SoulbinderComplete），耗时 6 分 11 秒。
- 独立启动：以 `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile ...` 启动 `CloudMemoryLibrary.exe`，22s 后进程存活（pid 30840），截图 `Logs/WorldMerge/build/smoke_screen.jpg` 显示主菜单「云端记忆图书馆 / 开始游戏 / 自由体验 / 设置」，`Logs/WorldMerge/build/player_smoke.log` 无 Error/Exception；随后仅结束该进程。未在构建包内做自动化的开场/战斗/输入回放（交互验证均在编辑器 Play 模式 + 同源脚本完成）。
- 收尾：已把 `purify-progress.json` 恢复为干净初始（空数组/selected=-1，污染 100），以便首次从「开始游戏」即可看到完整 100→…→0 变化；未提交任何 git commit/merge/push/tag，未改动旧归档工程与提示词目录。
