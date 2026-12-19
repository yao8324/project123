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
