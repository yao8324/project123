# 第六声钟响 · 36 项验收记录

规范 02 的 A01–D07。Phase 0 基线已完成，Phase 1 开始执行。现状列为规范所述旧版问题，以下补充已复现的原状。
每行的目标和验收动作来自规范，后续追加构建、语言、输入、实机结果及复验记录。逐项结论只采用有证据的实际测试，部分验证与完整通过分别登记。

| 编号／级别 | 现状（规范旧版） | 目标 | 复验操作 | 修改文件 | 结论 | 证据 |
|---|---|---|---|---|---|---|
| A01 P0 启动与产品名 | 主菜单旧名、项目产品名 Riftwatch、旧包 CloudMemoryLibrary.exe，白馆墙上有旧招牌 | 游戏窗口、启动图、图标、封面和包统一。图标用六刻钟圈与书页缺口，缩小仍可认。开头不插多轮工作室标志 | 冷启动并对照任务栏、窗口、Esc 页、章节页、结局与墙面，英文再走一遍 | ProjectSettings、MemoryLibraryScreen、Illuminated.png | 部分验证 | Phase 1 封面、Phase 4 完成封面与白馆新徽章；Windows 运行待验证 |
| A02 P0 主菜单 | 现版晴空宣传图提前展示完整结局，没有时间悬念 | 按第 2 节制作同机位三状态。让第一盏灯与第五声后的停顿形成呼应。背景轻微运动，正文稳定 | 分别载入空档、第一次中继后、通关档，核对按钮、时间和下一地点 | StorySlots、ChimeDial、MemoryLibraryScreen | 部分验证 | Phase 1 新档 05:50，Phase 4 06:01 完成封面；第一次中继后封面待验 |
| A03 P0 继续与重开 | 当前开始按钮进开场，净化状态另行从磁盘加载，可能开场污染已为 0 | 继续显示章节、地点与最近目标。重开新档另存，原档仍可选。无可恢复点不显示虚假继续。坏档保留原件并提示 | 取两枚碎片后退出，再启动能继续；另开新档为 100，返回原档仍有两枚 | StorySlots、BookCampaign、LibraryDataPaths | 部分验证 | Phase 1 11 项逻辑与冷启动 97；新增档及旧档保护逻辑通过 |
| A04 P1 回忆档案 | 自由体验仍写“原《裂隙守望》”，书页重复开始，底部按钮拥挤 | 只保留地点、章节练习、已解锁回放、记录。每页一个主动作，明确返回来源。旧战役封面退出主线 | 由标题进入练习，退出仍回同一选择；报告题名完整，无第二个“开始故事” | MemoryLibraryScreen.Language、RecoveryMenu.Campaign | 部分验证 | phase2-menu 英文档案、练习返回，无重复开始；报告重读待测 |
| A05 P1 馆外房间 | 虚拟桌面双击多层目录再次打开旧游戏 | 书桌摆着接收器、灯和一张缺口纸桥，电脑直接打开 IRIS 来信与回放。坐下和起身各有提示，避免文件夹迷宫 | 从房间播放旧回忆，再回原座位；不改主线、不困在桌面、不显示旧名 | MemoryLibraryScreen.Desktop | 未完整验证 | 接收站入口已改，原座位重放/实际返回待验 |
| A06 P0 设置与退出 | 主菜单与战役、入馆页各有设置，需核对实际共享情况 | 统一音量、语言、字幕、减少动效、镜头晃动、画质和输入设置。片头前能选。音量可试听，返回原来页面及焦点 | 改动后跨场景和重启复查；换绑后检查提示；未保存时退出有明确后果 | WorldMergeSettings、LibraryPreferences、LibraryInputBindings | 部分验证 | 菜单音量90%实际 AudioListener、英文、控件和默认恢复；跨重启等未全验 |
| A07 P0 虚空接入 | 屏内与屏底重复对白，故障时文字与玻璃分离，画面长时间只有平板 | 让 IRIS 先寻找焦点再注视玩家。三层玻璃随深度移动。每句话配一个图形变化，玻璃上留波形和身份，字幕独立。先清楚显示顶端「污染值增高！传送中...」再损坏 | 逐帧看首句、故障、末帧。只一份正文和一个警告。音画同时切断约一秒 | WorldMergeOverlay、WorldMergeDirector.Opening、LibraryFonts | 部分验证 | 真实开场截图警告；物理试听与全部跳过位置待测 |
| A08 P0 传送 | 两次实例化 WhiteArchive，暗馆仅换表面 | 沿 01 时间表从粒子到亮馆、真实哥特大厅侵入两次以上、扭曲到峰值后停在可玩大厅。同一馆徽和铜灯保持锚点 | 暂停比对楼梯、彩窗、木地板与门。镜头交接前后不能突变为另一座建筑。减少动效下两馆仍可辨 | CampaignHallStageBuilder、WorldMergeStage、CampaignHall.prefab | 部分验证 | opening-41.3、43.5、49.5 真实不同大厅；同机位交接与低动效待复验 |
| A09 P0 接管与加载 | 战役独立加载，首帧、输入恢复及黑屏时长需实测 | 在可见的档案台、盾面与铜灯之间完成交接。卡顿时用钟圈表达真实等待状态。避免闪旧书页或重复亮 UI | 自然播完与四处跳过都只到同一序章；加载失败有恢复路径；连续开始两次无重音 | MemoryLibraryFlow、StorySlots、BookCampaign | 部分验证 | 实际游戏从开始到战役，合成指针；失败恢复/连按多位置待验 |
| A10 P0 漫画和对白 | 旧页眉、首屏空框、细小图文与两种翻页方式混在一起 | 一幅完整主图配短字幕。新格出现才重排。识别角色用灯、顶针、服装轮廓；传声印标声源。旧剧情“受命赶来”改为现场接盾。留读完时间 | 上一格、下一格、末页、跳过、语言切换可用，无遮挡空框；读完能指出“昨夜”和“多年”的矛盾 | Campaign.asset、RiftText、RecoveryMenu.Campaign | 部分验证 | 实际 UI 分页第一轮通过，新对白正在复验 |
| A11 P0 教学与手册 | 手册作为文本页读完就进战斗，容易错过探索 | 展开三幅可读示意图，最后一张缺箭头。提供「前往井底」与「先调查大厅」，返回档案台能继续，附近碎片明确可选 | 初见玩家不靠说明可找到第一件可操作物；没捡碎片也可出发 | BookCampaign、RecoveryMenu.Campaign、Campaign.asset | 部分验证 | 模拟指针打开手册并选择先调查大厅，真实鼠标未验证 |
| B01 P0 污染大厅 | 污染 100 时地面过净，门外空，新增书架与旧馆脱节，人物旁有亮色块需辨认 | 从门外远景、倾倒书架、裂损彩窗、逆流纸张到桌面刻痕，建立前中远景。补完整的过门空间与远景雾。手册、灯、碎片能认形，清掉穿插和占位几何 | 第一次能动时原地环视 360°，看不到空白地平线、背面缺口、无来源光球；遮住 HUD 仍有方向 | WorldMergePurifier.World、铜灯、真实大厅材质 | 部分验证 | 阶段样板 02-hall.png；360° 与远景仍未全验 |
| B02 P0 发现 | 晶体和浮环相似，容易忽略目标 | 晨光有窗影，童谣有四音水滴，纸桥有折痕与硬币。放进对应生活痕迹里，远看轮廓不同，近看才亮出细纹 | 灰度截图仍能区分三种；走到背墙后不弹提示，靠近任务站不会抢 E | WorldMergePurifier、MemoryArtifactGeometry | 部分验证 | 三件实体轮廓、真正反面图可见；所有近远灰度未全验 |
| B03 P0 检视 | 正面一块亮色多面体，旋转说明重复三次 | 昏暗背景隔开旧 HUD。实物占主视野，光源固定，旋转才显露背面细节。精简为一条操作提示；打开时有聚焦，支持复位。记忆短句在发现后出现 | 真实拖动、松手、滚轮极值、复位与取消。能看见窗边手影、第四音和桥面硬币。取消不拾取 | WorldMergePurifier、MemoryArtifactGeometry | 部分验证 | 实际合成输入三碎片检视及反面，F收集全部通过；物理输入待测 |
| B04 P0 背包 | 标题越框，数量和已使用状态易混，选中后不知去哪 | 三个带剪影的物件位，区分未发现、携带、已选、归位。展示配对书架和小图案。按钮「选用并定位」，另有取消定位。已用物可回看记忆 | 只收一件、持两件选错、全部归位和重开背包四种状态都无错位。选择有反馈，关闭后指向正确目标 | WorldMergePurifier.Ui、WorldMergeProgress | 部分验证 | 实际三件背包选用及冷启动已收集保持；物理输入待测 |
| B05 P0 净化 | 纯色积木书、灰盒架和红白球，修复前后主要是变色 | 用现有木作比例和材质，书脊有皮纹、纸边和题签，灯有罩与投影。碎片嵌入 → 红纹退去 → 书页归位 → 暖灯稳定。晨读桌移动、童谣补页、纸桥承币各有一个独特动作 | 同机位看前中后，局部几何和光同时改变。错误提示立即跟随目标变化，重复操作不再扣物 | WorldMergePurifier.World、WorldMergeProgress、BookCampaign | 部分验证 | 97→94→90，实际模拟输入错配不消耗，重复E不改变数值 |
| B06 P0 世界反馈 | 有节点值和部分灰烬与灯光变化，未充分表现整体恢复 | 按第 3.2 节从同一组环境状态驱动大门、钟、彩窗、照明、低频和引导。保留支线最低值逻辑 | 三种碎片顺序、少捡、后补和过章返回均验证；主线 70 后补碎片不回到 90 | WorldMergeProgress、WorldMergePurifier.World | 部分验证 | 实际三个净化节点与70/40/10/0主线各自验证；跨章节后补未全验 |
| B07 P1 探索提示 | 屏顶目标、右上数值、左上任务和下方弹条可能同时出现 | 任务收在同一位置。底部一次一条上下文动作，成功信息短时取代原提示。切换到剧情、背包或检视彻底收起旧层 | 快速转向两架与一个站点，提示对象和按下去实际对象一致；无两条矛盾指令 | BookCampaign、WorldMergePurifier、RecoveryMenu | 部分验证 | 第三碎片被手册抢E的失败复现并修正；实际三个交互复验通过，中继优先保留 |
| C01 P0 井底与外环 | 有三锚、召唤和战斗。血条名、旧设置台词与章节称呼有差异 | 首次进场让看得见的光束连接敌人与锚点，站位安全时再给控制。每关一锚熄一束线、减一组声音。用具体行动取代纯数字列表 | 不看攻略能知道先做什么。检查入场变亮时机，三处锚点、Boss 战与战后目标不混淆 | Campaign.asset、BookCampaign、SoulbinderLevel | 部分验证 | F6 路线进入缚魂者并返回，未验证普通实战锚点逐个关闭 |
| C02 P0 战斗 HUD | 「跳过」常驻抢视线，技能栏、武器与说明重叠风险；不同战场有独立界面 | 顶部目标与敌人状态，左下生命体力，底部收紧技能，方向受击短时出现。技能图标、冷却与禁用分开。跳战放暂停页，保留 F6。装备页说清已装备、增益和护印剩余 | 开盾、弹反、低血、落雷与最亮特效同时出现仍能看地面。跳过标为跳过，练习不写主线 | BossFightSkip、RecoveryMenu、SoulbinderLevel | 部分验证 | 跳战被隐藏在战斗视线外，F6路径运行；普通过盾/弹反/低血待验 |
| C03 P0 北侧控制台 | 中文里出现 Pending，两个选择后果含糊，完成按钮先禁用却少原因 | 未选时写「尚未决定」。收容解除束缚，契约保留一次援助资格。选中后明确确认和保存状态，无现成援助不许暗示可马上召唤。失败可重试或明确不保存 | 两路各走一遍；未选择、保存失败、恢复旧决定均是玩家语言；结果不因连点重复 | SoulbinderLevel、SoulbinderCheckpoint | 部分验证 | F6路径收容与契约资格×1均实际处理器回归通过；正式实操、保存失败待测 |
| C04 P0 封藏 | 旧文字“上传／禁书”与真实文件导入易混，站位可能面向空门 | 回馆视线先落向法阵。显示「记录现场记忆」，确认“门外只有一盏灯。你那边呢？”手中实体书与目标同一菱形标记。完成后出现护印并亮起中继线路 | 没有私人文件也能完成。不能通过直接发护印代替持书和归位。无需进入菜单找下一步骤 | RecoveryMenu.ForbiddenArchive、BookCampaign、StorySlots | 部分验证 | 现场记录确认、实体E封藏和护印授予后直接中继，F6定位夹具；无私人文件 |
| C05 P0 外环与典狱长 | 有中继与护印；出现“归档编号零”等旧身世暗示 | 听到馆员针对新记录的回应后才进封锁环。统一典狱长错误指令，玩家首伤护印有碎裂和明确挡伤。战后展示记录纸出现新字 | 不跳实战验证护印生效一次。玩家能解释为何馆员这次可信 | Campaign.asset、KnightEncounter | 部分验证 | 外环回应到典狱长、战后回路路径运行；普通首伤护印待测 |
| C06 P0 内环手柄 | 关键决定主要在漫画中 | 把光落在领队的手上。两敲一答后再松开手柄，纸条露出门和双灯。可用漫画局部镜头配现场声。领队去救人，玩家去圣堂 | 不提供无意义的生死选择。关声音仍能从动作、来源字幕和目标看出分工 | Campaign.asset、SixthChimeStoryAudio | 部分验证 | 手柄故事实际分页连接；临时音频和真实动作仍待试听 |
| C07 P0 圣堂空甲 | 有金翼与多段攻击，剧情目标易被伤害数字盖住 | 先看见修复台和空甲扑向它的方向。化身复述玩家那一句，门后敲击辨明真伪。机动攻击留轮廓和落点。刻写九成仅为工序，不放第二个误导性血条 | 使用原胜负条件也能讲清掩护。手动战败重试一次，污染不提前下降，守台无隐藏倒数 | Campaign.asset、SixthChimeStoryAudio | 部分验证 | F6 快速回归圣堂到修复台，未验证守台战斗实操、失败重试 |
| C08 P0 暂停／战败／胜利 | 旧书条遮挡设置，部分结果页重返旧书皮，危险动作和普通继续并列 | 暂停只给继续、任务回顾、装备或设置、适用时跳战、保存退出。失败给针对性提示与重试。战后主按钮直接写“去北侧控制台”“返回中继站”等 | 鼠标和键盘各试一次。Esc 不清主线，返回时焦点、时间倍率和视角正确。弹窗无旧书名浮条 | RecoveryMenu、BossFightSkip、SoulbinderLevel | 部分验证 | 设置菜单回归、F6 战后路径；正常暂停/战败重试待验 |
| C09 P0 登记与救人 | 救人、报告、末页和重生已有路径，旧探针曾绕过实际按钮 | 给“片刻之前”时间标识。点名“书库，到”，两灯并排，原始巡检簿标出缺失的箭头。集齐时才出现缺口硬币。报告只读，放到档案里 | 两种支线完成度看不同镜头。玩家能区分手册、封藏书、巡检簿。重看报告不触发通关 | BookCampaign、Campaign.asset、StorySlots | 部分验证 | 救人、末页、报告写入路径已走通（无支线）；集齐镜头待测 |
| C10 P0 最后一笔 | 原流程按「完成核心封印」后翻页，片名尚未兑现 | 允许玩家亲手从门内向外拖出最后一道光线。方向错时光线退回并亮起箭头，不惩罚。提供点击或按键沿正确方向自动描线的等效操作。防连点 | 朝反方向、半途松开、键盘确认分别试。成功后才进入钟声。支线完成度不改变生死 | CoreSealSequence | 部分验证 | 独立核心界面合成指针与键盘全部通过，需物理实机 |
| C11 P0 第六声与签字 | 旧入口「回到书页」无法预告结果 | 按 01 第 14–16 幕播放。第五声截断，迟一拍，第六声响，指针走到 06:01，再由玩家签字「迎接天亮」。重生时同机位倒放空间变化，IRIS 声音恢复 | 默认播放实际听数六下，静音看刻痕，手动点末页一次。跳过演出仍到签字或相应落点，报告、练习与反复读页不重复发奖 | CoreSealSequence、WorldMergeDirector.Rebirth、StorySlots | 部分验证 | F6 签字 10→0 到白馆；独立完整与跳过路径通过，真人试听/Windows 待验 |
| D01 P0 重生落地 | 结尾几秒后自动打开登记表，身后仍有旧名 | 让 IRIS 完整现身，先看双灯和真正的白馆。把登记改为靠近台面或接受邀请后才打开，给「先逛逛」。进入空馆也知道怎么回到登记台 | 不点击可自由看馆，能直接找到台面，语音不被打断。没有强制选文件、遮全屏提示或强制摄像机回转 | MemoryLibraryScreen、MemoryLibraryScreen.Desk、Epilogue | 部分验证 | 冷回白馆等7秒不自动登记、有双灯和 IRIS、E 登记均通过 |
| D02 P0 登记与资料 | 个人馆藏、示例、扩建和设置挤在一张表；替换易误伤 | 首推「接续《纸桥》」，可选「我的馆藏」「浏览示例」「暂不登记」。在个人页再分追加、打开上次、替换。明确“仅保存到本机”。把格式、大小、容量放到相关动作旁，失败列文件与原因 | 原生选择器取消、空文件、无效格式、重复、超限和部分成功均有结果；测试样本与个人列表完全分开 | MemoryLibraryScreen.Desk、VisitorCatalogue | 部分验证 | 3+1实际路径，合成文件混合格式、空文件、不支持、超限、同名异文、重复及取消夹具全部通过；原生选择器待验 |
| D03 P0 馆藏电脑与扩建 | 已有 3 + 1 和新展廊，玩家操作完还在看屏幕，易错过身后变化 | 放入《纸桥》后收起终端，书页和地面光带向身后延伸，IRIS 回望并让路。玩家走近雾幕再让展廊按地面、书架、灯具顺序展开。给方向提示，不强扭镜头 | 使用三本 TXT 再加第四本 TXT。混合格式按各自容量分配。可走入、可返回、无碰撞困住、下次追加不重复首轮对白 | MemoryLibraryScreen.Archive、Directions、Epilogue | 部分验证 | 三本TXT→第四本生成一段展廊，定位夹具；自由动线待验 |
| D04 P0 检索与导航 | 已有正文命中、定位、星尘与地图，提示与数值可能压住画面 | 让玩家记住“摇篮曲”并去寻找。命中行显示书名、匹配原文、位置与明确行动。零结果提供改词或清空，多结果允许切换。地图、星尘、机器人只让一个成为主引导 | F 输入「摇篮曲」或英文 lullaby，在完整示例中手动选《纸桥》。走错、上楼、取消、恢复都能找到书。首次跨新廊 IRIS 先跟随再带路 | MemoryLibraryScreen.Index、Epilogue | 部分验证 | 正文关键词夹具筛选与实体定位通过，合成中文输入未进入TMP |
| D05 P0 持书阅读 | 有取书、翻页、缩放和书单。旧验收截图空页，需确认正式包是否复现 | 实体书、手、文字不滑位。左页题名、位置与收藏，右页正文。减少动效可直接打开。按内容滚动或分页，不吞 Markdown 原文。书落到手上时再播四音句 | 短篇、长标题、长文、中英混排、特殊字符分别看。取书动画结束能读首行到末行。缩放后位置合理，合书后模型归位 | MemoryLibraryScreen.Reading、Epilogue | 部分验证 | 实体《纸桥》正文清晰，四音触发；长文/混合文本未全部验 |
| D06 P1 书单与阅读角 | B 书单、入座和续读存在。换馆藏时内存列表可能清空 | 明确区分书单与记忆背包。保存个人书单与阅读位置，用稳定的书籍身份隔离同名文件、示例与个人。站立点书定位，坐下点书阅读；起身回到安全位置 | 收藏、重开、重启、切换示例再回来、同名不同内容分别测。不会误打开另一份文件，不出现幽灵条目 | VisitorReadingProgress、MemoryLibraryScreen.Reading | 部分验证 | 实际书单保存和冷重开样本保留；同名异文导入正确，个人书签/坐下续读待验 |
| D07 P2 双灯彩蛋与片尾 | 《灯语》《回信》已有文本，新增联动待做 | 只有完整示例的两本指定资源都读过才播倒序乐句。两灯仍亮，IRIS 轻声收尾。制作名单可重看，保留署名与许可 | 两种阅读顺序均触发一次。自带同名文件不触发，没读彩蛋也能结束。回封面看 06:01 | MemoryLibraryScreen.Epilogue | 未完整验证 | 完成封面与双灯实际截图通过；两书倒序彩蛋实现待实测 |

## 正式包 R1–R6

| 路线 | 结论 | 证据 |
|---|---|---|
| R1 | 未验证 | 待运行 |
| R2 | 未验证 | 待运行 |
| R3 | 未验证 | 待运行 |
| R4 | 未验证 | 待运行 |
| R5 | 未验证 | 待运行 |
| R6 | 未验证 | 待运行 |

## Phase 0 证据

- A01/A02：`profiles/baseline-editor/baseline-capture/00-title.png` 复现旧品牌和旧封面；Mac 存在缺字。
- A07：`opening-06.0.png` 复现全息字幕与屏底重复、缺字。
- A08：`opening-39.5.png`、`opening-43.5.png`、`opening-49.5.png` 显示旧版亮暗厅使用同一白馆。
- A09：`runtime.txt` 记录实际进入 `IMMonster_ThreeBoss_Book`，0 个 Play 运行时 Error；`09-landing.png` 为序章画面。
- 安全基线：两轮 `phase-zero-result.txt` 各 13 项断言通过；`Git LFS fsck OK`。
- 证据为编辑器实际画面和 UI 回调，实体鼠标及真人试听未验证。

## 《明天见》片尾与直角书籍（2026-12-19）

隔离副本 `E:\unity_project\ChimeQA_1797671559871` 与主工程同源文件逐字节一致（运行时脚本、shader、`tomorrow.wav`、`BookPanelMesh.asset`；副本测试入口直接以批处理退出；主工程已同步同一套片尾断言，并在编辑器内运行时用 `ExitPlaymode` 退出），使用合成键鼠驱动编辑器 Play 模式。运行记录归档于 `Logs/TheSixthChime/Farewell-20261219/`（`fare4/runtime.txt`、`fare3`、`fare2` 及截图）。

| 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- |
| F01 触发条件 | 仅当已通关存档、在阅读角坐下续读示例《纸桥》、读完并合书时进入片尾 | 合书后进入 `farewellPlaying`；在书架合书不触发（`Closing at shelf does not start finale`）；阅读角入座续读《纸桥》合书后触发 | 通过 | `Farewell-20261219/fare4/runtime.txt`、`09-seated.png` |
| F02 片尾期间界面 | 无 HUD/常驻 UI，仅右下角低透明度「跳过演出」 | `No HUD over film`；截图中只有黑场/场景与右下角「跳过演出」 | 通过 | `t006`–`t493.png`、`10-back.png` |
| F03 第一幕实景 | 0–20s 阅读角起坐→抬头看 06:01 钟面（无沙发靠背遮挡）→三声滴答→双灯→书架→空白书页翻过→IRIS 挥手 | 19 个时间点截图：`t049/t074` 钟面清晰且钟针 06:01、`t130` 双灯、`t160` 空白书页、`t184` IRIS 挥手；`tomorrow` 音轨全程播放 | 通过 | `t049.png`、`t074.png`、`t130.png`、`t160.png`、`t184.png`、`runtime.txt` 中 `audio tomorrow sample … playing True` |
| F04 第三幕信件 | 纯黑背景、暖白宋体居中五段文字（含「明天见。」「— IRIS」），逐段淡入淡出，停顿两秒 | `t218/t250/t297/t336/t366/t394/t430/t470` 分别对应五段信、停顿、片名与自由探索提示，无边框装饰 | 通过 | 同目录对应 PNG |
| F05 第四幕回馆 | 片尾结束回到阅读角，IRIS 留在身旁，无强制登记/任务/奖励框 | `Film and book camera cleaned up`、`IRIS stays beside the chair`、`Can stand up`；`10-back.png` 显示回到阅读角且 IRIS 在旁 | 通过 | `runtime.txt`、`10-back.png`、`t493.png` |
| F06 跳过 | 点「跳过演出」（或 Space/Enter）立即结束并回到阅读角，IRIS 在旁，同样记录已看 | 第二槽 `POINTER click 跳过演出` 后 `Same completed story marked seen`、`Film and book camera cleaned up`、`IRIS stays beside the chair` | 通过 | `runtime.txt`、`11-skipped.png` |
| F07 只播一次 | `farewellSeen` 写入当前完成槽；重读不再重播；返回标题再「回到图书馆」不重播 | `No replay on reread`、`Return to library remembers farewell`；第二槽跳过不改变第一槽完成状态（`First slot still complete after skip on second slot`） | 通过 | `runtime.txt`、`Core/StorySlots.cs` |
| F08 片尾音频 | 49s 无配音钢琴曲（摇篮曲动机）+ 7/8/9s 三声滴答 + 翻页声 | `tomorrow.wav` 49.0s/32kHz/立体声/峰值 0.598；生成脚本可见三声 tick 与 14.55/39.85s 翻页触发；运行采样 `playing True` 至片尾 | 通过 | `Tools/TheSixthChime/build_farewell.py`、`runtime.txt` |
| F09 书籍直角 | 持书/合上的书/书架书的面板四角为 90° 直角 | `BookPanelMesh.asset` 改为 24 顶点方盒（1×1×1）；`fare4` 中 `07-reading/09-seated/t160` 显示封面与书页均为直角 | 通过 | `fare4/07-reading.png`、`09-seated.png`、`t160.png`、`Assets/CloudMemoryLibrary/BookPanelMesh.asset` |
| F10 回归边界 | 其他流程不受影响（菜单、白馆到达、纸桥四音、检索、扩建） | `fare4` 前段同一路线通过（`Recovered visit remains freely explorable…`、`Fourth TXT opens one actual gallery`、`Authored Paper Bridge page triggered the four-note cue` 等） | 通过 | `fare4/runtime.txt` |
| F11 运行错误 | 游戏运行 Error = 0 | `RESULT PASS gameErrors=0 editorErrors=1`（唯一编辑器错误为 Unity 自带 `SearchDatabase` 索引越界，与本功能无关） | 通过 | `runtime.txt` |
| F12 真人试听/人工完整实机/构建包回放 | 人工与正式包验收 | 仅合成输入与编辑器隔离实测；构建包尚未重新打包或回放片尾 | 未验证 | — |

## 英文版全流程验收（2026-12-19）

隔离副本 `E:\unity_project\ChimeQA_1797671559871`（运行时源码/资源与主工程逐字节一致），批处理编辑器 Play 模式 + 合成键鼠，`CHIME_ENGLISH=1` 在隔离测试目录启用英文偏好。证据：`Logs/TheSixthChime/English-20261219/index.html` 及 `menu/`、`first-hall/`、`mainline/`、`white-hall/`。

| 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- |
| EN-01 语言切换 | 主菜单设置与暂停设置均可切中/英，立即生效 | Settings→English→Controls→标题变为 THE SIXTH CHIME / Start Game；偏好写入隔离测试文件 | 通过 | `English-20261219/menu/02-english-settings.png`、`03-english-controls.png`、`04-english-title.png`、`runtime.txt` |
| EN-02 英文开场 | 全息屏/警告/字幕/跳过按钮为英文，英文配音 | 英文开场截图为 “The Corrupted Library / Contamination rising! Transferring… / Skip Space”及英文 IRIS 字幕；en-first2 自然播放帧覆盖全段至片名；en-main 运行通过 | 通过 | `mainline/m1_opening.png`、`Logs/TheSixthChime/English-20261219/` 及副本 en-first2 frames |
| EN-03 英文主线章节（标题、档案台、门后第三下、手册、三章、终幕） | 标题/按钮/漫画对白/字幕/目标提示均为英文 | 英文主线探针 `RESULT PASS`：序章、档案页「The Third Knock」、手册、第一章 Soulbinder、第一章战后、外环/内环/核心中继、第二章 Silent Warden、第三章 Rift Avatar、The Last Stroke、第六声钟、终幕 Handover at 06:01 均显示英文；污染 100→70→40→10→0 | 通过 | `mainline/mainline_log.txt`、`mainline/m0_menu.png`–`m25_recovered_menu.png` |
| EN-04 骑士对白/叙述 | R3 资产新增英文词条后，战前/阶段对白与招式提示为英文 | 新增 4 条对白、2 条叙述、8 个招式名进 `RiftText`；m17 截图实测显示 “Repair Lead: It has taken over the warden&#39;s armor! Draw it away from the repair dais.”；`RiftText.T` 反射校验英文值全部返回 | 通过 | `mainline/m17_ch3_knight.png`、`Assets/Scripts/Core/RiftText.cs` |
| EN-05 档案探索/现场记忆 | 遗物标题/动作、现场记忆书名与正文、档案检索在英文下为英文 | 4 个遗物 8 条词条 + 现场记忆标题/正文已入字典并加 `T()` 包裹；确认页显示 “Writing Tomorrow / Confirm Field Record / Only one lamp is lit outside…”；检索匹配译文实现完成（无英文档案检索界面的单独截图） | 通过 | `mainline/m9b_field_record.png`、`RecoveryMenu.ArchiveStory.cs`、`RecoveryMenu.ForbiddenArchive.cs`、`ForbiddenBookArchive.cs` |
| EN-06 净化系统英文 UI | 目标提示、检视（名称/记忆/按钮）、背包、HUD 为英文且布局不破 | 英文第一大厅探针 `RESULT PASS`：Dawnlight Shard 检视正/背/缩放、Store in backpack F / Cancel Esc、Memory Backpack（Undiscovered 单行、Select）、HUD Backpack [Tab] ×1 不再重叠；选后净化 100→97 | 通过 | `first-hall/runtime.txt`、`03-inspect-front.png`、`06-backpack.png`、`08-shelf-after.png` |
| EN-07 白馆与示例馆藏 | 登记、终端、检索、示例书正文/标题为英文 | Visitor register、Library PC、检索 “lullaby”→“04 Paper Bridge”并过滤掉 “01 The First Letter”、阅读角《纸桥》英文正文与直角书页；33 本示例全部有英文标题/正文（TourTranslations 覆盖 33/33） | 通过 | `white-hall/01-completed-title.png`、`03-register.png`、`04-terminal.png`、`06-search-result.png`、`09-seated.png`、`runtime.txt` |
| EN-08 英文《明天见》片尾 | 五段信/See you tomorrow./— IRIS/片名/自由探索提示为英文，字体与换行正常 | 逐时点截图与新增断言全部通过：英文第 2/3 段信、See you tomorrow.、THE SIXTH CHIME + The story ends here. Time goes on.、The library is open again.…；右下角 Skip；片尾后 IRIS 留在身旁、可起身、不重播、回馆记住、第二槽 Skip 不影响第一槽 | 通过 | `white-hall/t218.png`、`t250.png`、`t297.png`、`t336.png`、`t394.png`、`t430.png`、`t470.png`、`10-back.png`、`11-skipped.png`、`runtime.txt` |
| EN-09 英文运行错误 | gameErrors=0 | 四次运行全部 `RESULT PASS gameErrors=0`（editorErrors=1 均为 Unity SearchDatabase 索引越界） | 通过 | 各目录 `runtime.txt`/`mainline_log.txt` |
| EN-10 构建包英文/真人试听/人工通关 | 正式包与真人 | 尚未重新打包构建；未做真人英文配音试听与手打 Boss | 未验证 | — |
