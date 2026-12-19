# 第六声钟响 · 试玩修改与复测记录

使用 Unity 6000.3.25f1、英文隔离测试档。下列图均为编辑器运行截图，测试中通过脚本推进剧情、移动角色、调用交互或技能入口。不是独立玩家盲测。没有修改正式玩家存档、项目版本或原报告，未提交 Git。对照图请看原报告图 1–3，机位不完全相同。

## 按报告指定的顺序复测

|编号|复测操作和结果|证据|
|---|---|---|
|01|在第三战调用全部 11 个技能，逐个刷新 HUD 并检查 TMP 溢出。11 个均未溢出。421 条资源预警（含各版重复配置）通过英文汉字残留检查。切回中文验证贯门突刺。|[贯门突刺](Playtest-Knight-EN.png)|
|07|新档进入序章，核对 IRIS 01–07 和 07 故障音，7 个英语主音频均短于各自字幕窗口。档案旁白 1、2 使用已有英文录音，连翻到第 3 页确认上一句停播。其余图页保持环境声。|[档案旁白](Playtest-Prologue-EN.png)|
|04|三战分别在齐射、禁页预警、贯门突刺期间暂停，进入设置并返回，生命值未变。首战额外推进 100 次模拟步，仍在蓄力，模拟 Esc 后视角重新锁定。第二、三战使用菜单处理函数。|[首战](Playtest-Pause1-EN.png) · [二战](Playtest-Pause2-EN.png) · [三战](Playtest-Pause3-EN.png)|
|03|进入白馆，指向兼作登记桌的馆藏电脑。选择《纸桥》后定位第 4 本书，打开扩展展廊，阅读并合书。个人路线取消后仍有 4 本示例书，导入独立测试 Lantern.md 后定位第 1 本个人书，G 开关正常。|[登记](Playtest-Register-EN.png) · [纸桥](Playtest-Bridge-EN.png)|
|02|查看手册后在井口保存节点重新载入，确认可以进入首战。通过测试伤害结算首战，操作控制台后领取记录，返回书页再读档仍持书。封藏后持书清空，检查点变为 Relay。|[手册](Playtest-Manual-EN.png) · [井口](Playtest-Well-EN.png) · [预警](Playtest-Volley-EN.png) · [控制台](Playtest-Console-EN.png)|
|06|首战收尾加入接书动作，结尾再看钟面。敲击声实测位于 0.07、0.55 秒，笔尖按音频播放时钟切换。保留按原始图页身份选择镜头的逻辑。|[战后](Playtest-Record-EN.png)|
|05|紫球改为透明外壳、流动内核和托架，锚点仍仅有原碰撞体。补充回廊连接、桌腿接合、拉手及台座层次，收窄封藏高亮，降低封藏附近地面红纹亮度。|[紫球](Playtest-Anchor.png) · [封藏](Playtest-Shelf-EN.png) · [中继站](Playtest-Relay-EN.png)|

## 仍需人工复测

- 从英文全新档开始让未参与开发的同学独立体验，记录首次停顿和实际按键。切换中英文各试听一次完整开场，再中途跳过。
- 三战各自用物理键鼠检查继续时不误攻击、保存退出再进。首关沿墙闪避、绕装置一圈并手动完成封藏。
- 通关档阅读《纸桥》后在阅读角重读，确认《明天见》、跳页和字幕节奏。用系统文件选择器各试一次 UTF-8 TXT、Markdown、取消和无效文件。脚本验证用了导入接口。
- 本轮以现有美术资源和程序绘制补镜头，未逐格重绘人物，未进行全分辨率及独立构建验收。

## 修改文件

- `Assets/CloudMemoryLibrary/Resources/WhiteArchive/Guide.shader`
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/HallInk.shader`
- `Assets/Scripts/Core/BookCampaign.cs`
- `Assets/Scripts/Core/RiftText.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderLevel.ConsoleGuide.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderLevel.cs`
- `Assets/Scripts/Core/StorySlots.cs`
- `Assets/Scripts/Interaction/ForbiddenBookSealStand.cs`
- `Assets/Scripts/UI/BossCombatHUD.cs`
- `Assets/Scripts/UI/ChimeStoryFrame.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Desk.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Directions.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Language.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.cs`
- `Assets/Scripts/UI/RecoveryMenu.Campaign.cs`
- `Assets/Scripts/UI/RecoveryMenu.ForbiddenArchive.cs`
- `Assets/Scripts/UI/RecoveryMenu.WorldGuidance.cs`
- `Assets/Scripts/UI/RecoveryMenu.cs`
- `Assets/Scripts/UI/SixthChimeStoryAudio.cs`
- `Assets/Scripts/Visuals/CampaignFieldStation.cs`
- `Assets/Scripts/Visuals/WorldMergeDirector.Opening.cs`
- `Assets/Scripts/Visuals/WorldMergePurifier.World.cs`
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/AnchorGlass.shader`
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/AnchorGlass.shader.meta`
- `Assets/Scripts/UI/RecordInHand.cs`
- `Assets/Scripts/UI/RecordInHand.cs.meta`
- `Assets/Scripts/Visuals/SoulbinderHallDetail.cs`
- `Assets/Scripts/Visuals/SoulbinderHallDetail.cs.meta`

截图说明：封藏截图保留了手持书遮挡部分高亮框的复测现场。最后将框移到对侧书格，未重新截图。
