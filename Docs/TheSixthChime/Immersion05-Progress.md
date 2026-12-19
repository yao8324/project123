# 第六声钟响 05 执行记录

## Phase 0   2026年12月19日
main a6a50ff，1.1.3。完整工程根为本文件上两级。仅本机隔离测试，未触碰玩家档。通过基线采集，以下问题带入对应整改阶段。
- Logs/TheSixthChime/z0 复现 Windows 合成旧报告路径斜线比较失败。修正 Visuals/Editor/SixthChimePhaseZeroVerification.cs 的夹具路径后 z4 存储与偏好隔离通过。
- Visuals/Editor/ImmersionBaseline.cs 只在隔离批处理且 CHIME_BASELINE=1 记录镜头和退出播放。z1/first-shelf-sample 使用合成键鼠，540 帧。封面现有五按钮，大厅 65°，2556×1422 Ultra，详见 z1/camera.tsv。K01 净化从100到97，前后可见，未证明渐变。K02 选择后仍需 Tab 收包。
- z2/mainline-probe 以定位、回调和 F6 跑到通关，非正常手打。K03 首战胜利与选择已测，冷启风险见审计。K04 封面有练习入口。K06 主线桥接恒假。K07 三场 F6 前进，未覆盖暂停竞争。
- z3 空档进入白馆测试失败，白馆脚本要求通关档。改用 z2 同档冷启，white-hall/runtime.txt 通过，包含第四本、搜索与阅读。旧记录器在同档重启时覆盖 z2 的相机日志，已改为独立文件，需重录战场镜头。
- z5 双档及旧测试损坏 JSON 通过。z6/bad-id.txt 复现 K05 无效 ID 抛出异常。阶段一先修复并复验。

## Phase 1   2026年12月19日
入口、存档、战斗跳过的隔离测试通过。人工实机试音、全部设备失焦组合和最终包留待回归。证据均在 Logs/TheSixthChime。
- Core/StorySlots.cs、UI/MemoryLibraryScreen.Language.cs、MemoryLibraryScreen.Desktop.cs、Core/WorldMergeSettings.cs。无档仅开始、设置、退出。新故事移入存档页；停用自由练习与回放；坏档不覆盖。p1a、p1b、p1j 核验坏 ID、双档、空与截断 JSON、锁文件模拟保存失败。p1c 暴露音量和灵敏度控件同名，p1e 改用 MasterVolumeDown 后音量和双语设置实测通过。
- Core/SoulbinderCampaignBridge.cs、Core/Soulbinder/SoulbinderLevel.cs、Core/BookCampaign.cs、Knowledge/ForbiddenBookArchive.cs、UI/RecoveryMenu.ForbiddenArchive.cs。c1 测试键盘未初始化，修正后 c2 同档四进程，依次击败后未选、已选未发、已发并持书、重启持书。通过。场景定位、按钮回调及 F6 均属测试辅助。
- UI/BossFightSkip.cs、UI/RecoveryMenu.cs、UI/RecoveryMenu.Campaign.cs、Core/BossEncounter.cs。p1h 旧自动化模式屏蔽暂停输入，p1i 解除后合成 Esc 与鼠标点击三场均通过。p1k 三场 F6；二三章注入失败、按钮重试后进入战后。禁用旧版强制补胜路径。第一章战斗重试基线见旧 83 项，仍须最终包复验。
- Visuals/Editor/SixthChimeSampleProbe.cs、SixthChimeSlotVerification.cs、ImmersionBaseline.cs、WorldMergeMainlineProbe.cs。使用带标记隔离根，CHIME_BASELINE=1。冷启设置 CHIME_COLD_STEP 从 0 到 3，暂停路线 CHIME_PAUSE_ROUTE=1，失败夹具 CHIME_RETRY=1。每条路线独立目录，冷启动除外。以 RESULT 而非退出码判断。

## Phase 2   2026年12月19日   1.1.3 本地工作区
- Core/WorldMergeProgress.cs 和 Visuals/WorldMergePurifier.cs、.Ui.cs、.World.cs、.Route.cs。K01 通过。阻止同步存档事件提前把动画改成终态，写入失败回退。K02 当前层背对目标通过，选完自动收包，指向下一转折或目标。无完整导航路径且被遮挡时不穿墙指向。UI/RecoveryMenu.Campaign.cs 的远距离目标在首次出现五秒后淡出，接近才恢复。打开背包撤掉过时的收集提示。
- Visuals/ChimeGate.cs、MemoryArtifactGeometry.cs、CampaignFieldStation.cs、WorldMergeStage.cs 及 UI/MemoryLibraryScreen.Language.cs、.Epilogue.cs、MemoryLibraryScreen.cs。入口采用同一门钟、实物灯、破损和完整侧窗。档案台、晨光书桌、白馆双灯台共用镶边桌体。档案台的手册替代旋转立方体。碎片加陈列底座，发光圈仅在瞄准时激活。
- 复现方式为隔离测试根下运行 Visuals/Editor/SixthChimeSampleProbe.Run。进入新故事，接盾，W 行至档案台，E 打开手册，选择先调查大厅。晨光物件 E 检视，Esc 取消，再 E，鼠标拖到背面，滚轮缩放，F 收集。转身，Tab 选择晨光，按方向找到西侧书架，E 修复。RunAllShelves 在同一根冷启测试另外两架。CHIME_SURVEY=1 启用无 HUD 相机，CHIME_LOW=1 低动效，CHIME_LIGHT_CAPTURE=1 只做稀疏抽帧，默认按 0.2 秒采样。所有按键均为 Unity 输入系统合成。
- p2a 首架通过，536 张落盘帧，日志有中间进度 0.40、0.73、0.95。p2b 新门钟通过，p2c 低动效能落地。p2d、p2e 背对选取、找到目标通过，p2e/all-shelves 选错不扣、重复不扣、污染值 97 → 94 → 90 通过。c2 是持书档，没有通关入口，误用作双灯测试超时，改回 z2 通关档。z2/white-hall-lamps 测到书单保存，搜索使用预填降级，仅验证过滤逻辑。未计真实输入。
- 两馆测量使用桌心为原点，镜头 62 度。survey-0 为 2.72 米远景，暗馆门钟居中，白馆大钟在楼梯右侧。survey-1 为 2 米，暗馆摊开的手册和领队，白馆桌上双灯。survey-2 为 0.5 米，核查书页、包角和灯框。survey-3 至 10 每 45 度检查环视。首轮白馆远景透过雾幕，调整桌位后 z2/white-hall-gallery 清晰，背向未扩展区仍可见雾幕。
- p2g/first-shelf-sample 新门窗版本正常开场至晨光通过，07、07b、08 三张同机位。z2/white-hall-window 06:01 双灯亮馆通过。两馆仍有书墙和楼梯位置差异。p2a/first-shelf-sample/sequence.mp4 是较早版本的无声采样回放，不能代表新造型。

## Phase 3   2026年12月19日   1.1.3 本地工作区
- Visuals/WorldMergePurifier.cs、.Ui.cs、.World.cs 增加 1–3 数字键、实物嵌入、逐层书籍归位、缺页与硬币动作、三灯接力和硬币提示。Core/WorldMergeProgress.cs、BookCampaign.cs 保存失败回滚，修复点保存成功后才清除，结尾写入成功后才播放重生。
- Visuals/Editor/SixthChimeSlotVerification.CheckOrders 在独立根执行。p3a 失败为预期错误，原断言把单架效果误设为按数量计算。依据 05 调整为晨光 97、摇篮曲 94、纸桥 91、全齐 90 的最低值。p3b、p3e 六种顺序各步重读、70 后补做、完全不做、锁档失败回退和重试通过。p3e 含中继及最终封印回滚。只属于存档逻辑测试。
- Visuals/Editor/SixthChimeSampleProbe.Run 与 RunAllShelves。p3c 转背再取消、松手不转、滚轮双限、R、F、Tab、点击、数字键、错配不消耗、重复按键均通过。p2g/all-shelves 三时点灰度查看可区分谱页和硬币。p2f/all-shelves 从晨光完成档冷启，先纸桥再摇篮曲，转背取消、不看背面直接收集、选错再修好两架通过。sequence.mp4 为 202 张落盘截图按 5 fps 编码的无声回放，日志计数 204 次采样请求，不作连续实时时间证明。保存的序列均为测试资料，不加入 Assets。
- p3f 主线回归通过，含位置夹具、按钮回调及 F6。污染 100 → 70 → 40 → 10 → 0，未按手动战斗验收。

## 过场与漫画视觉调整   2026年12月19日
按用户最新要求，优先画风，减少重复检查。WorldMerge/ChimeInk.hlsl、ChimePanel.shader、StageComposite.shader 统一纸白、墨蓝、赭金及明暗分层。UI/RecoveryMenu.Campaign.cs 调整格子取景、人物视线、对话排版，RecoveryMenu.cs 释放材质，WorldMergeOverlay.cs 修复字幕底色透明，WorldMergePurifier.cs 隐藏剧情时叠加提示。保留原插画、剧情、配音、战斗与存档。ink1 缺 Color.hlsl 编译失败，补入后 ink2、ink3 开场及档案台短预览通过，样图见 Logs/TheSixthChime/ink3/mainline-probe。Visuals/Editor/WorldMergeMainlineProbe.Run 设置 CHIME_ART_PREVIEW=1 只跑这两节。尚未逐格重绘、全篇检查或打正式包。Phase 3 证据仍为部分验证，后续按 05 继续。

### 《门后第三下》全篇替换
本条更新前一条“保留原插画”的决定。旧图只留在工程内，剧情播放不再使用，原资源引用仍可能影响包体。13 组共 55 页对白复用线稿组合，按原页匹配，纸桥支线可跳过。原剧情、配音、战斗及存档逻辑沿用。
- Assets/Scripts/UI 下 ChimeStoryFrame.cs、RecoveryMenu.cs、RecoveryMenu.Campaign.cs、SixthChimeStoryAudio.cs 负责分格、翻页、对白及敲击时序。
- Assets/CloudMemoryLibrary/Resources/WorldMerge/InkStory 存放新画片和音效。Docs/TheSixthChime/KnockPreview 下 plates.js、scenes.js、export_plates.py 用于生成。
- Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs 增加取景检查。Logs/TheSixthChime/spread3 为自动主线通过记录，使用定位和跳战，终局污染归零。微调笔尖与手册等构图后 spread4 编译及开场短测通过。
- 手测从 MemoryLibraryMenu 进入剧情，翻过钟塔序章，调查档案台听敲门声、查看笔尖，翻到手册及第一章。继续检查各章战前、战后、修复回访和终局，比较有无纸桥记忆时的页序，并切换中英文检查语音同步。尚未人工逐页核验。

### 《明天见》尾声与片尾（2026-12-19）
- `Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs`（新增）：首次在阅读角坐定读完并合上示例《纸桥》、且该槽 `checkpoint=Complete` 时播放约 49.7 秒《明天见》片尾——0–20s 白馆实景（抬头看 06:01 钟面与三声滴答、双灯、书架、纸桥空页翻书、IRIS 挥手）→ 20–40s 纯黑暖白宋体五段信（前四段淡入淡出，停顿两秒后金色「明天见。」与「— IRIS」，39.85s 翻书声）→ 40–49s 片名与「图书馆已重新开放…」自由探索提示 → 回阅读角坐姿，IRIS 留在身旁；右下角低透明度「跳过演出」（Space/Enter 也可跳过）。无配音，只有 `tomorrow.wav` 钢琴曲、翻页声与钟表滴答。
- 接入：`UI/MemoryLibraryScreen.Reading.cs`（PutBookBack 在合书动画前判定 `FinishBridge` 并 `yield return PlayFarewell()`）、`UI/MemoryLibraryScreen.Lounge.cs`（片尾后 3.2s 不显示续读提示）、`UI/MemoryLibraryScreen.Directions.cs`（`farewellDone && seated` 时 `SitWithIris()`）、`UI/MemoryLibraryScreen.cs`（到达白馆时 `PrepareFarewell()`，片尾期间屏蔽输入）、`Core/StorySlots.cs`（`farewellSeen` 与 `MarkFarewellSeen(id)` 仅写当前已完成槽；`Save` 的 `File.Replace` 增加有限重试，失败不删除旧档）。
- 资源：`Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/tomorrow.wav`（`Tools/TheSixthChime/build_farewell.py` 用 numpy 合成：49.0s、32kHz 立体声 16-bit、峰值 0.598；C-D-E-G 摇篮曲动机变奏，7/8/9s 三声钟摆滴答）；书页翻动沿用 `sfx_pageflip`。
- 书籍面板直角修正：用户指出持书与书架上的书是圆角，书应为直角。`Visuals/Editor/MemoryLibraryBookModels.cs` 的 `BuildRoundedPanel` 改为 `BuildBookPanel`（Unity 内置 Cube 的 1×1×1 方盒网格，硬边 90°），并覆盖 `Assets/CloudMemoryLibrary/BookPanelMesh.asset`（24 顶点/36 索引，GUID 不变），`HeldLibraryBook.prefab` 与 `VisitorBook.prefab` 共用该网格，因此持书、合上的书、书架书同步变为直角。生成函数保留 `RebuildPanelMesh()` 供以后重建。
- 验收工具：`Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs` 的 `RunVisitor` 加入片尾流程断言与第二槽跳过路线（`VerifySkipOnAnotherSlot`；批处理 `Application.isBatchMode` 时 `Exit`，编辑器内只用 `ExitPlaymode`）。隔离副本 `E:\unity_project\ChimeQA_1797671559871` 中连续运行 `fare2`、`fare3`、`fare4`（`fare4` 含直角书籍修正），全部 `RESULT PASS gameErrors=0`（editorErrors=1 为 Unity 自带 SearchDatabase 索引异常，与本功能无关）。断言覆盖：在书架合书不触发；阅读角入座续读《纸桥》合书后进入片尾且无 HUD；自然播完（逐时点截图与 `tomorrow` 播放采样）、`farewellSeen` 落盘；跳过按钮立即结束并同样写档；片尾结束相机/书恢复、IRIS 留在座位旁、可起身、重读不再播放、回主菜单再「回到图书馆」记住已看；第二存档槽跳过不影响第一槽完成状态。
- 证据（主工程归档）：`Logs/TheSixthChime/Farewell-20261219/`（`fare4/runtime.txt`、`fare4/*.png` 与 `fare2`/`fare3` 日志副本）；关键帧 `09-seated.png`（直角持书）、`t049/t074`（抬头与 06:01 钟面）、`t130/t160/t184`（双灯/空白书页/IRIS 挥手）、`t218–t470`（五段信、明天见、片名、自由探索）、`10-back/11-skipped`（回到阅读角、IRIS 在旁）、`t493`（片尾后）。
- 未验证：真人试听、人工完整实机、构建包内片尾回放（英文界面片尾已在下节“英文版补齐与全流程英文实机”中补测通过）。

### 英文版补齐与全流程英文实机（2026-12-19 续）
- 静态核查结论：工程本身已是同一套游戏内中/英切换（`LibraryLanguage.IsEnglish` + `L(zh,en)` / `RiftText.T()`，设置页与暂停页均可切换；开场英文台词与 `voice_en_*`；主线 `RiftText` 453 条 + `story-translation.json` 89 条；示例馆藏 33/33 有英文；`purify.json` 与《明天见》均有英文）。剩余缺口集中在：骑士 R3 资产（`SanctuaryR3/KnightR3.asset`）的 4 条对白、2 条结算叙述、8 个招式名未入 `RiftText`；第一章战后档案探索 4 个遗物标题/动作（场景序列化）未翻译且显示未走 `T()`；“现场记忆”禁书标题/正文在档案列表、携书提示、阅读预览未翻译；`WorldGuidance` 的目标/书名名牌未走 `T()`；英文背包状态列 “Undiscovered” 折行、HUD “Memory Backpack [Tab]” 与 “×1” 重叠。
- 修改：`Core/RiftText.cs` 补 25 条英文词条（上述遗物/对白/招式/现场记忆及正文/典狱长默认文案）；`UI/RecoveryMenu.ArchiveStory.cs`、`RecoveryMenu.ForbiddenArchive.cs`、`RecoveryMenu.WorldGuidance.cs` 显示书名/目标/动作/正文前统一经 `T()`（个人导入文本不在词条中，原样返回）；`Knowledge/ForbiddenBookArchive.cs` 检索同时匹配译文；`Visuals/WorldMergePurifier.Ui.cs` 英文背包状态列宽 120→176、居中 272→250，HUD 英文改为 “Backpack  [Tab]”。测试探针 `WorldMergeMainlineProbe.cs`、`SixthChimeSampleProbe.cs` 增加 `CHIME_ENGLISH=1`（在隔离根内 `LibraryLanguage.SelectEnglish(true)`）与英文按钮标签/片尾英文断言；修正过期断言 “Inlaid direction” → 新的 “Drifting cinders” 余烬引导（目标书架 1.5 m 内按设计隐藏），`Review` 开场等待超时 85→170 s、探针总超时 330→450 s（5 fps 截图拖慢自然开场）。
- 实机验收（隔离副本 `E:\unity_project\ChimeQA_1797671559871`，与主工程运行时源码/资源逐字节一致；Unity 6000.3.24f1 批处理编辑器 Play 模式，合成键鼠；英文偏好写隔离测试目录 `test-preferences.json` 的 `.Batch` 键，不触玩家存档/偏好）：
  - `en-menu`（`SixthChimeSampleProbe.RunMenu`）：`RESULT PASS gameErrors=0`；中文设置页→English→Controls→Start Game 标题，`02-english-settings.png`、`03-english-controls.png`、`04-english-title.png`。
  - `en-first6`（`SixthChimeSampleProbe.Run`，CHIME_ENGLISH=1）：`RESULT PASS gameErrors=0`；英文标题 Start Game→开场→英文漫画/档案台→先调查大厅→晨光碎片英文检视（正/背/缩放）、F 收集、Tab 背包（Undiscovered 单行）、Row 0 选中、书架净化 100→97、中间帧与修复态；`03-inspect-front.png`、`06-backpack.png`、`08-shelf-after.png`。日志记录“Route ember trail hidden as designed: selected shelf is already within 1.5 m”（目标书架距玩家 <1.5 m，按新设计隐藏余烬轨迹）。
  - `en-main`（`WorldMergeMainlineProbe.Run`，CHIME_ENGLISH=1）：`RESULT PASS`；英文标题→开场（6.2s 英文全息屏/字幕，Space 跳过）→序章→档案台→档案页/维护手册→缚魂者（英文 HUD）→灵魂卷轴（Let it rest / Form a pact / Send the safety signal）→战后→档案探索/确认现场记录→三处中继站（English 目标提示）→第二章 Silent Warden→第三章 Rift Avatar（新增英文对白实测显示）→The Last Stroke→第五/六声钟→终幕→重生→英文入馆登记；污染 100→70→40→10→0；`mainline/` 下 m0–m25 共 45 张截图。
  - `en-visit2`（`SixthChimeSampleProbe.RunVisitor`，CHIME_ENGLISH=1，完成档夹具）：`RESULT PASS gameErrors=0`；英文通关封面（Return to the Library / 06:01）→白馆自由探索（IRIS 英文字幕）→Visitor register→Library PC→Add Paper Bridge→新展廊→检索 “lullaby” 命中 “04 Paper Bridge”→阅读角续读《纸桥》（英文正文，直角书页）→《明天见》英文片尾自然播完（新增断言：英文第 2/3 段信、See you tomorrow.、THE SIXTH CHIME 标题卡、The library is open again. 全部出现）→关闭/重读不重播/起身→返回主菜单再进记住已看→第二槽点击英文 “Skip” 跳过→第一槽状态不受影响；`white-hall/` 下 31 张截图。
- 证据归档：`Logs/TheSixthChime/English-20261219/`（`index.html` 图解、`menu/`、`first-hall/`、`mainline/`、`white-hall/`，共 212MB）。逐张人工核对的英文画面未发现中文残留；英文片尾使用 Georgia 衬线、中文副标题按设计保留；两个英文布局问题（Undiscovered 折行、HUD 背包条重叠）已在 `en-first6` 复测修复。
- 未验证/限制：真人英文配音试听、人工完整实机与手打 Boss、Windows 构建包英文回放；英文界面下个别既有翻译的标点间距（如序章引号前后空格）为原文数据，未逐句润色；`WorldMergeOverlay` 跳过按钮初始文本等内部瞬时文案由运行时代码覆盖，未单独截图。
