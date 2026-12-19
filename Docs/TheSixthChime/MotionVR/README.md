# 第六声钟响 · 角色动作、互动阅读和 VR 接入准备

工程为 project123，Unity 6000.3.25f1。以 main 的 73d42eab 及工作区的[书架调整](../BindingReview/README.md)为起点。下文的 01–08 替代之前文档末尾的待办状态。测试数据位于 Logs/TheSixthChime 下的隔离目录，均使用虚构书名。

## 演出和交互

| 顺序 | 此轮行为 | 复验重点 |
| --- | --- | --- |
| 01 | 典狱长先松开持杖手，左右臂随身体前倾先后下垂。 | [旧姿势](../Dawn1220/Defeat2-2.png) · [松杖](victory-2-B.png) · [收尾](victory-2-C.png)。检查法杖落地后不再被手腕带回。 |
| 02 | 圣骑士先踏出前脚，再抬后脚跟，骨盆下降量跟随实际腿长。持盾臂外让，击败镜头偏向持剑侧。 | [旧姿势](../Dawn1220/victory-3-C.png) · [落膝](victory-3-B.png) · [收尾](victory-3-C.png)。还应从侧后方和墙边查看盔甲与地面的接触。 |
| 03 | 缚魂者胸前出现锁链，链环由中央向两侧断落。身体失力，袍摆跟随，消散边缘由上向下移动。 | [束缚](victory-1-A.png) · [断链](victory-1-B.png)。检查胜利后能走到控制台、选择契约并存档。 |
| 04 | 第一关砍刀兵、剑盾兵、弓箭手、重锤兵、幽灵分别侧倒、卸盾、收肩、下沉、上浮。致命伤当帧清空战斗槽，独立残影无碰撞，寿命跟随战斗时钟。 | 隔离测试中同时击败五种召唤物，暂停时 5 个残影，恢复后 0 个。[重锤兵](residue0.jpg) · [剑盾兵](residue2.jpg)。开启减少动效时略过残影。 |
| 05 | 第一人称剑击、格挡、弹反分开处理。格挡后盾缘偏转、回弹，手腕和武器同步。 | 直接调用表现接口，挥剑命中、普通格挡、弹反的盾牌偏转权重依次为 0、0.57、1。这些是动画权重，伤害和判定时间沿用原逻辑。 |
| 06 | IRIS 引导期间回望，接近目标时按目标高度抬臂。空闲时移动到书架一侧读小册子、翻页和抬头。 | [近景](irisClose1.jpg)。引导关闭、减少动效、阅读或坐下时应收起小册子。 |
| 07 | [伸手取书](holdA.png)、[抬书](book-lift.png)、[打开书封](book-open.png)、[阅读](reading.png)、[合书](book-close.png)、[放下](book-lower.png)、[放回](putB.png)、[松手](putD.png)。翻页用 18 段双面曲面和左右手不同的手腕动作。 | [单帧检查纸页曲率](paperTurn.png)。手套沿用整块导入网格，受力点近似落在拇指处，没有新增独立手指骨骼。 |
| 07 补充 | 主角房间和白馆都使用转身、前倾、下沉与轻微回稳。起身前先验证落脚点。 | [书桌椅](roomB.png) · [红椅](chair-settle.png)。坐下时避免从游戏菜单夺取输入。确认 Esc 起身，起身后再按 Esc 打开菜单。 |
| 08 | 拉开织物、皮革、旧金和金边的反光差别，提高缚魂者面具和暗袍辨识度。典狱长八片衣摆随连续移动摆动，瞬移时清空惯性。 | 从强光和暗处观察，重试时检查裙摆复位。改动保留已有骨架、贴图和模型比例。 |

## VR 接入边界

此节记录第一阶段的接口。后续的控制器输入、战斗、书页文字和测试覆盖见[最新接入与验证说明](../ReadingAndTracking/README.md)。

设备尚未选定。当前工程有 Unity XR 基础模块，未安装特定设备的运行时，未改变构建平台。本轮在普通显示器上模拟跟踪信号，不能据此判断立体视觉、帧率或实际佩戴舒适度。

- 接入层为 `ArcaneArchive.Core.TrackedView`。设备激活或外部适配器设置 `UseTracking` 时启用。建议在进入场景前选择模式，在读书或就坐期间维持一致。退出模拟时清理引用和事件订阅。不要把跟踪开关当成 XR 加载器。
- 角色的鼠标视角和蹲伏镜头、近战震动与冲刺变焦、首战抖动、Boss 击败移镜和黑边、章节揭示、封印运镜、座椅插值及告别转头会让出跟踪相机。角色本身的移动和关卡出生点仍由现有控制器管理。
- 订阅 `SeatRequested` 取得目标眼位和朝向，空值代表离座。头显端应根据实际坐姿和安全区域处理 XR Origin，并保存离座恢复点。当前没有设备适配器时，跟踪视角保持原地，只切换游戏就坐状态。
- 阅读时不使用桌面叠加相机。默认在打开书本时采样一次朝向，书本放在前方约 0.66 米、下方约 0.115 米，正文与控件使用书本上的世界空间 Canvas。可将 `ReadingAnchor` 设为书托或双手中点，局部正 Z 指向书背。每次创建阅读画布时，`ReadingCanvasReady` 供后续射线输入模块绑定。
- [跟踪阅读](worldRead.png) · [模拟转头](worldTurn.png) · [外部锚点接管并翻页](worldAnchor.png)。模拟坐下时相机位移、旋转和 FOV 变化均为 0。头向变化 25.18° 后，书本位置与旋转变化均为 0。锚点向右移动 0.10 米后，书本中心和锚点位置误差为 0。起身时收到释放请求，输入恢复。第一关额外施加致命伤后，在击败演出中逐帧采样，镜头位移、转角、FOV 最大变化均为 0。
- 书页、白馆和消散着色器已加立体渲染所需的实例与眼索引宏。下一阶段需选择 XR 运行时，实装头手跟踪和输入，处理主菜单、剧情字幕及屏幕演出转呈、实体书架前的遮挡和阅读距离，实测双眼画面、碰撞范围、控制器握持与帧时间。当前桌面操作和按键保留。

## 验证办法

1. 使用新的隔离测试目录并设置 `SIXTH_CHIME_TEST_ROOT`，在编辑器执行 `ArcaneArchive.Visuals.Editor.WorldMergeMainlineProbe.Run()`。它模拟输入、调整角色位置、调用界面按钮、用长按 F6 进入三场击败演出，再走到白馆。覆盖首读《纸桥》、完整尾声、起身、记忆档案、漫画和回放。该路径不能代替手动战斗平衡测试。
2. 直接进入 MemoryLibraryVisit，导入三页测试文本和 Markdown，检查上一页、下一页、合书和再取书。桌面实测翻页结束后的位置为 (0, -0.018, 0.328)。在 MemoryLibraryRoom 验证眼位与 chairEye 重合、离座后移动输入开启。
3. 进入隔离档后在开发测试中设置 `TrackedView.UseTracking = true`。记录玩家相机姿态和 FOV，申请坐下、转动测试相机、指定阅读锚点并翻页。离座后检查相机仍归外部跟踪，书架物件可见，临时书托已销毁。测试结束退出播放，清空测试目录变量并恢复 Play 模式入口。模拟测试通过脚本调用交互回调，没有连接控制器。

最终一轮桌面主线回归的 [94 项检查记录](verification.txt) 全部通过。Unity 控制台错误数为 0。编辑器已退出播放，恢复主菜单场景，清除了测试目录变量、启动场景覆盖和模拟跟踪状态。

## 工作区文件

列表涵盖本轮及前一轮白馆展示区相对 73d42eab 的工程文件。新增脚本及着色器有同名 Unity .meta。

- `Assets/Art/Bosses/Knight/SanctuaryR3/Materials/R3_Armor_IvoryEnamel.mat`
- `Assets/Art/Bosses/Knight/SanctuaryR3/Materials/R3_Armor_ShadowSteel.mat`
- `Assets/Art/ForbiddenWarden/CombatV2/Materials/Warden_01.mat`
- `Assets/Art/ForbiddenWarden/CombatV2/Materials/Warden_02.mat`
- `Assets/Art/ForbiddenWarden/CombatV2/Materials/Warden_05.mat`
- `Assets/Art/ForbiddenWarden/CombatV2/Materials/Warden_06.mat`
- `Assets/Art/SoulbinderRuntime/Materials/Soulbinder_V2_R8_BossAgedIvory.mat`
- `Assets/Art/SoulbinderRuntime/Materials/Soulbinder_V2_R8_BossMidnightVelvet.mat`
- `Assets/CloudMemoryLibrary/Resources/WhiteArchive/Paper.shader`
- `Assets/CloudMemoryLibrary/Resources/WhiteArchive/Sunlit.shader`
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/SoulVeil.shader`
- `Assets/Scripts/Core/BookCampaign.cs`
- `Assets/Scripts/Core/Soulbinder/SoulRemnant.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderActor.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderLevel.cs`
- `Assets/Scripts/Core/TrackedView.cs`
- `Assets/Scripts/Player/FirstPersonController.cs`
- `Assets/Scripts/Player/FirstPersonViewModel.cs`
- `Assets/Scripts/Player/MeleeFeedback.cs`
- `Assets/Scripts/Player/PlayerMelee.cs`
- `Assets/Scripts/Player/SwordShieldView.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Bindings.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Directions.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Docent.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Leaf.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Lounge.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Memories.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Seat.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Sunlit.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Tracked.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.cs`
- `Assets/Scripts/Visuals/BossDefeatCinematic.Finale.cs`
- `Assets/Scripts/Visuals/BossDefeatCinematic.cs`
- `Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs`
- `Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs`
- `Assets/Scripts/Visuals/SoulVeil.cs`
- `Assets/Scripts/Visuals/WardenAnimationDriver.cs`
