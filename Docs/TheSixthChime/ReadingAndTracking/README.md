# 第六声钟响 · 白馆细节、角色动作与跟踪交互

本轮基于主分支 `73d42eab`，使用 Unity 6000.3.25f1。保留主线与白馆的两个使用目标、现有场景顺序、存档结构、敌人判定和键鼠操作。手柄沿用原有交互和战斗方法。工程未添加设备专用 SDK，也没有修改 Packages、ProjectSettings、场景和预制体。

## 从哪里看变化

| 展柜近景 · 调整前 | 展柜近景 · 调整后 |
| --- | --- |
| ![原展台与封面](../BindingReview/before1.jpg) | ![书脊、纸页、金边与固定书托](../BindingReview/after1.jpg) |

| 翻页中的正文 | IRIS 在架边阅读 |
| --- | --- |
| ![书页上的字随纸张弯曲](inkA.png) | ![IRIS 托着小册子翻页](irisLeaf.png) |

| 圣骑士落膝 · 桌面近景 | 圣骑士落膝 · 模拟头显站在场边 |
| --- | --- |
| ![桌面镜头切到骑士前侧](../MotionVR/victory-3-C.png) | ![玩家仍站在触发战斗的位置](xrKnight.png) |

| 场景 | 改动与检查方法 |
| --- | --- |
| 白馆 | 用两份虚构的 TXT、Markdown 文件测试。用[手柄射线选中检索结果](xrResult.png)，核对封面书名、装帧配色、书架号和正文，试着从侧面看书托、书脊与封边。[展柜对照](../BindingReview/README.md)记录主馆和扩展书架。 |
| 取书和阅读 | [取出](jacket.png)后观察拇指压住封面、左手托起书板，再翻页。[曲面原文](inkA.png)沿真实纸页弯曲，翻回时保留原文字号。试试翻页中途合书，书架应只出现一本原书。减少动效时直接切页。 |
| 阅读角 | [红椅、茶具和桌面书堆](cornerA.png)补了椅面压扣、包边、书签和封饰，热气对齐杯口。坐下、阅读、合书、起身时检查视角和脚下碰撞，主角房间的座椅也需复验。 |
| IRIS | 引导结束后停在书架侧面，观察眨眼、低头、托书和[翻页](irisLeaf.png)。关闭向导或切到阅读时检查小册子是否收起。 |
| 近战 | [举盾](soulGuard.png)时观察护臂长度、盾背铆钉和皮革包边。走停、落地和连续挥剑时观察双手的错开运动。普通格挡和弹反的回弹力度不同。装备页可旋转到背面。 |
| 三场战斗 | [动作分解与之前的检查记录](../MotionVR/README.md)涵盖断链、卸杖、落膝、五种召唤物退场及衣摆惯性。桌面模式保留击败运镜，跟踪时由玩家自己看向目标。 |
| 跟踪模式 | [书与文字](xrSpread.png)固定在空间中。看向别处再回头，书仍应留在原位。[剧情银幕](xrScreen.png)承接序章和终章的原有镜头运动，字幕在画面前方。最后一笔可用扳机逐点描出，也可请馆员引导。[钟声段落](xrBells.png)可以跳过。 |
| 《明天见》 | 跟踪模式下，尾声在固定的银幕中依次播放[钟楼](cinB03.png)、[纸页](cinB15.png)和 [IRIS 挥手](cinB17.png)。[信件](cinB35.png)单独显示，避开玩家原地站立时的角色遮挡。纯文字段暂停额外镜头，点击“跳过演出”或自然播完后释放纹理。 |

以上图片均来自 Windows 上的 Unity Game 视图，文件和进度均取自隔离样例。跟踪画面使用输入模拟。

## 没有头显时怎么试

在 Unity 菜单中打开 **Arcane Archive → 跟踪交互预览**，选 **白馆** 或 **主线**。待场景载入，在 Game 窗口操作。建议先试白馆，按 `N` 打开入馆登记，指向“浏览示例”并按鼠标中键，加载 33 本项目自带的示例书。按 `F` 可打开检索。选一本书、走近书架、取书后左右转头，检查纸页和菜单是否留在原处。再试主线，观察银幕、切场和三场战斗。

| 预览输入 | 对应操作 |
| --- | --- |
| 鼠标移动，中键或 `V` | 指向、选取或按住描线。输入文字时使用中键选取。 |
| `WASD`，`J/L`，`U/O` | 行走，向左或向右看，向上或向下看。 |
| `Y`，`N`，`P` | 重新居中，返回或暂停，打开书单或记忆背包。 |
| 方向键 | 上下滚动、左右翻页，或在检视页转动展示物。 |
| `Q`，`K`，`1–4` | 挥剑，举盾，使用原键盘技能键。 |

预览入口由 [TrackedPreview.cs](../../../Assets/Scripts/Visuals/Editor/TrackedPreview.cs) 提供，仅在编辑器中可用。每次预览都会新建独立的 `Logs/TheSixthChime/Preview-…` 目录，退出 Play 后恢复原启动场景和数据路径。预览存档和导入的文本留在本机测试目录，不会出现在正式馆藏或提交中。请使用示例资料。普通 Play 入口不启用这套模拟输入。

## 后续设备接入

设备未定，保留 Unity XR 基础模块。当前可以在编辑器里模拟走动、选书、持书、座椅请求、菜单、故事与战斗。真实设备仍需配置对应的 XR 加载器、跟踪原点与相机位姿驱动。请按设备校准坐姿、手腕朝向、手柄按键、投影和文本输入，并实测双眼遮挡、字体大小、帧时间、舒适度与追踪丢失后的恢复。

| 默认输入 | 用途 |
| --- | --- |
| 左摇杆 | 以头部水平朝向为基准走动。模拟量按死区处理，摇杆速度上限 1.65 米每秒。 |
| 右手指向和右扳机 | 选择界面、开书、入座、与中继和控制台交互。最后一笔从起点按住，依次经过各节点。没有有效手柄位姿时使用视线方向，仍需要确认输入。 |
| 右摇杆 | 阅读时上下滚动、左右翻页。翻页需回中后才能再次触发。在检视页旋转碎片或装备。 |
| 左手主键 | 白馆打开书单，调查时打开记忆背包。 |
| 右手主键 | 把书、菜单或剧情银幕重新放到面前。挂接外部书托后由书托决定位置。 |
| 右手次键 | 返回、合书、起身、暂停或跳过支持跳过的演出。 |
| 左扳机、右握把 | 左手连斩，右手格挡、弹反和吞印。 |
| 左握把加右摇杆 | 上、右、下、左分别触发技能 1、2、3、4。摇杆回中后再选下一招。 |

在白馆设置中打开[手柄操作](xrControls.png)。接入点在 [TrackedView.cs](../../../Assets/Scripts/Core/TrackedView.cs) 与 [TrackedControls.cs](../../../Assets/Scripts/Core/TrackedControls.cs)，命名空间为 `ArcaneArchive.Core`。

1. 设备在场景建立前激活，或在加载目标场景前设置 `TrackedView.UseTracking=true`。在一次阅读、就坐或战斗中保持模式一致。头部跟踪由设备端驱动，出生点、碰撞和关卡切换沿用原角色控制器。
2. 默认读取左右手的 Unity XR 设备特征。自定义适配器可提供 `ReadControls(Camera)`，用世界空间射线、摇杆向量、按钮的持续按下状态和技能槽号填充 `TrackedControls`。输入按帧缓存，技能闲置为 0。外部模块若已发送同一 UI 点击，应禁用重复的点击来源。
3. 订阅 `SeatRequested` 取得目标眼位与朝向，空值表示离座。在设备层保存并恢复 XR 原点，结合真实坐姿处理高度。没有订阅者时仅变更游戏中的就坐状态，保留原视角。
4. `ReadingAnchor` 可绑定书托或双手之间的位置，正 Z 指向书背。`SwordGrip`、`ShieldGrip` 可接两个已校准的世界空间手腕锚点。原剑柄沿局部正 Y。外部手模可通过 `HideReadingHands`、`HideCombatHands` 分别隐藏原有手套。战斗仍使用游戏已有的动作时序和命中判定。
5. `ReadingCanvasReady` 提供书上的画布。`SearchInputReady` 提供搜索框，设备软键盘可以给现有 TMP 输入框传值。当前 Windows 文本输入和文件选择仍使用系统能力。设备端自行管理外部引用和订阅的生命周期。

## 复验

从 [MemoryLibraryMenu](../../../Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity) 开始。自动测试使用全新的隔离目录，避免影响玩家资料。每次测试先结束 Play，保留原场景和自定义 Play Mode 启动场景。新建 `Logs/TheSixthChime/<本次测试名>`，放入内容为 `The Sixth Chime isolated test profile` 的 `.sixth-chime-test-root` 文件。当前 Unity 进程的 `SIXTH_CHIME_TEST_ROOT` 指向该目录的绝对路径。测试后清除该进程的变量并恢复原有启动场景。

- [WorldMergeMainlineProbe](../../../Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs) 的 `Run()` 走键鼠与按钮回调路径，`RunTracked()` 走模拟跟踪射线。两次使用不同的新目录。检查 `mainline-probe/mainline_log.txt` 末尾的 `RESULT PASS` 和 Unity Console。两条主线都会移动角色到检查点并用 F6 触发击败流程，全程战斗难度需另行人工评估。
- 用完成主线的隔离进度执行 [SixthChimeSampleProbe](../../../Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs) 的 `RunVisitorData()`，检查 `visitor-data/runtime.txt`。另用模拟手柄反复改变搜索词，检查无结果后再选有效书名，定位应指向刚选的架号。
- 受控战斗测试覆盖攻击、防御、突刺、暂停时按住攻击再恢复、手腕锚点、装备旋转、失败重试、胜利和控制台契约。测试用伤害注入触发胜负分支。描线测试另行用连续射线经过六个节点，检查收笔与跳过演出各执行一次。
- 在同一编辑器进程中设置 `CHIME_NORMAL_TRIAL=1` 再执行桌面主线，可额外验证第一战的移动、鼠标挥剑命中、暂停和敌人攻击。主线测试的普通出招环节结束后会走 F6 流程。另一次可设置 `CHIME_ENGLISH=1` 测试英文界面。测试结束后恢复这两个环境变量的原值。
- 在跟踪预览中打开尾声回放，检查中央字幕、时钟、翻书、IRIS 和手柄跳过。转头时银幕应固定，居中应由玩家触发。自然播完和中途跳过后，确认 Hierarchy 中没有残留的 `Reading corner lens`。
- 从主菜单开始，依次进入首战、回到大厅并进入结尾。检查监听器没有缺失或重复，跳过开场时不会短暂回到标题曲。第五声与第六声之间只保留钟声演出本身的声音。到达“六点零一分的交接”后，背景音乐和房间底噪恢复。复测用钟面着色器的拍数和指针位置定位截图。
- 退出 Play 后选择 **Arcane Archive → 构建 Windows x64**。[WorldMergeBuild.Build()](../../../Assets/Scripts/Visuals/Editor/WorldMergeBuild.cs) 会写入新的 `Builds/TheSixthChime/win64-*` 目录。核对 `build_log.txt` 的结果、场景与错误数。保留整个构建目录才能运行。构建文件和测试存档不进仓库。
- 工程中曾有 8 条 C# 编译警告。此次移除两个只写标志和从未启用的遗物准备分支，改名两个与 Unity 基类成员同名的私有字段，更新启动时的对象查找和旧版图标工具。复测标题页钟面、首战 F6、战后封藏、修复动画和封印进度。当前 Unity 里新旧图标接口返回的默认尺寸都是 128，Windows 的 8 档尺寸也一致。检查时仅查询尺寸，未运行会改写剧情资产的旧版修订工具。
- 圣骑士的 [R3URP 渲染配置](../../../Assets/Art/Bosses/Knight/SanctuaryR3/Lighting/R3URP.asset) 仅同步了内部名称与既有文件名。检查其 GUID、渲染参数和文件位置均保持原样，再复看圣骑士场景的高光和盾边。
- 双眼渲染检查使用 `ShaderUtil.GetShaderData` 枚举 `WhiteArchive`、`WorldMerge`、`ForbiddenWarden/CombatV2` 和 `PlayerSwordShield` 下的着色器。传入 `STEREO_INSTANCING_ON` 和 Windows x64 目标，用 `Pass.CompileVariant` 分别检查 D3D 顶点与片元程序的字节码和编译消息。用 `Pass.PreprocessVariant` 确认输出含 `SV_RenderTargetArrayIndex`。向导路径还要核对片元阶段读取当前眼睛的相机位置。

## 本轮验证结果

桌面和两次模拟跟踪测试均在全新隔离存档中运行。计数包括状态检查和按钮选择。白馆和战斗分项使用独立测试。头显和真实手柄的表现仍待设备选定后验证。

| 检查 | 结果 |
| --- | --- |
| 中文桌面主线 | 106 项通过。模拟键鼠移动、左键命中，缚魂者生命从 1800 降至 1770。检查暂停、战败和重试，之后用 F6 经过三场击败演出，完成封印、白馆、告别信和回放。 |
| 中文跟踪主线 | 173 项通过，包含 71 次模拟射线选取。检查剧情、封藏、跟踪模式下的三场退场、阅读角、《明天见》、跳过回放和存档。战斗胜利用 F6 触发。 |
| 英文跟踪主线 | 173 项通过，包含 71 次模拟射线选取。确认英文剧情、收集和封藏、手动跳过回放及最终进度保存。三场胜利用 F6 触发。 |
| 场景与声音 | 三次主线检查均回到白馆，最终污染值 0 已落盘。切场期间未出现缺失或重复监听器警告。第五声至第六声的音乐和房间底噪暂停，交接时恢复。尾声 5 段台词都有播放采样记录，朗读时配乐从 0.82 降到 0.39。 |
| 馆藏持久化 | 17 项通过。通过模拟鼠标打开入口，导入方法接收构造好的路径。先导入两份不同内容的同名 TXT 和两份 Markdown，拒绝空文件、不支持的格式和超大文件。扩展至 13 份、两个展廊，退出白馆再进，13 本书的位置全部一致。验证取消和重复追加没有改写原有数据，阅读修复报告没有改写报告。 |
| 扩展书架 | [展柜测试](../BindingReview/README.md)另用 84 本书满载 6 段展廊。目录中有 84 个不同书位，逐本检查碰撞选择和书托分离。 |
| 手柄检索 | 7 项通过。正文搜索、无结果、切换新书名后重新选取及定位、软键盘回调和设置页返回。 |
| 取书与翻页 | 桌面版从第 1 页翻到第 2 页再翻回，第 1 页的 110 个可见字形随书页弯曲。模拟跟踪版 16 项通过，包含射线选书、滚动、长推摇杆只翻一页、反向翻回、字号、转头、归位、书托接管和关闭。 |
| 中断和减少动效 | 37 项通过。弯页时合书，架上原书恢复。隐藏默认手套后反复取放 6 次，反向翻页交替测试书签。无额外书页或持书物体残留。 |
| 演出与座位 | 开场投影、重定位、监听恢复、六点手动描线与跳过共 13 项通过。另一次完整告别信回放约 59 秒，收到一次坐下和一次离座请求，相机未被强制移动、旋转或变焦。 |
| 战斗输入 | 22 项受控检查通过，覆盖手柄攻击、格挡、突刺、装备预览、按住攻击跨越暂停、外部握持锚点、重新挑战和首战控制台。 |
| 编辑器预览 | 白馆 8 项、主线 5 项通过。使用 Unity Input System 模拟键盘和鼠标，验证指向与独立转头、样例馆藏、从片头进入第一章、停止 Play 后还原场景与输入状态。 |
| 跟踪版告别信 | 14 个时点，共 31 项自然播放检查和 7 项转头、主动居中与射线跳过检查。相机位置偏差小于 0.001 毫米，未改写角度和视野，结束后银幕相机和纹理释放，角色图层还原。 |
| 编译与渲染 | Unity 脚本编译未报错，三次主线测试结束时控制台均无错误。29 个相关着色器均受当前平台支持。启用 `STEREO_INSTANCING_ON`，在 Windows D3D 后端单独编译 29 个顶点程序和 29 个片元程序，全部获得字节码，无警告。向导光路渐隐按当前眼睛的位置计算。 |
| Vulkan 双眼渲染 | 在 Windows x64 目标下分别以 `STEREO_INSTANCING_ON` 和 `STEREO_MULTIVIEW_ON` 编译 29 个着色器。Vulkan 按整套阶段返回字节码，58 份编译结果均成功，预处理后的输出均包含对应的眼睛索引。没有运行 Android 构建或真机测试。 |
| Windows x64 | 5 个启用场景，构建用时 约 88 秒，构建报告 0 错误、0 警告。独立程序以 Direct3D 11 在隔离目录中启动，主菜单和标题曲正常，启动日志无异常。程序内 18 份 Markdown、15 份 TXT 示例和工程文件逐个比对一致。 |

构建后另行检查了编辑器状态。当前中文目录下，Unity 的编辑器类型缓存生成曾因路径转换失败，玩家程序仍成功产出。构建菜单在这种情况下会请求 Unity 重新编译编辑器脚本。复测已自动恢复 Play 和预览。Unity Connect 曾记录一条 `services-gateway` 配置异常，来自编辑器的云服务模块。独立程序启动和随后的本地场景测试没有复现该异常。

## 本次修改的脚本

共 66 个 C# 文件。新增脚本和着色器的 Unity 元数据同时提交。

### 核心进度与输入

- [`Assets/Scripts/Core/BookCampaign.cs`](../../../Assets/Scripts/Core/BookCampaign.cs)
- [`Assets/Scripts/Core/LibraryInputBindings.cs`](../../../Assets/Scripts/Core/LibraryInputBindings.cs)
- [`Assets/Scripts/Core/Soulbinder/SoulRemnant.cs`](../../../Assets/Scripts/Core/Soulbinder/SoulRemnant.cs)
- [`Assets/Scripts/Core/Soulbinder/SoulbinderActor.cs`](../../../Assets/Scripts/Core/Soulbinder/SoulbinderActor.cs)
- [`Assets/Scripts/Core/Soulbinder/SoulbinderLevel.cs`](../../../Assets/Scripts/Core/Soulbinder/SoulbinderLevel.cs)
- [`Assets/Scripts/Core/SoulbinderCampaignBridge.cs`](../../../Assets/Scripts/Core/SoulbinderCampaignBridge.cs)
- [`Assets/Scripts/Core/TrackedControls.cs`](../../../Assets/Scripts/Core/TrackedControls.cs)
- [`Assets/Scripts/Core/TrackedView.cs`](../../../Assets/Scripts/Core/TrackedView.cs)

### 第一人称与交互

- [`Assets/Scripts/Interaction/BookPreviewInteractor.cs`](../../../Assets/Scripts/Interaction/BookPreviewInteractor.cs)
- [`Assets/Scripts/Player/FirstPersonController.cs`](../../../Assets/Scripts/Player/FirstPersonController.cs)
- [`Assets/Scripts/Player/FirstPersonViewModel.cs`](../../../Assets/Scripts/Player/FirstPersonViewModel.cs)
- [`Assets/Scripts/Player/MeleeFeedback.cs`](../../../Assets/Scripts/Player/MeleeFeedback.cs)
- [`Assets/Scripts/Player/PlayerCombat.cs`](../../../Assets/Scripts/Player/PlayerCombat.cs)
- [`Assets/Scripts/Player/PlayerMelee.cs`](../../../Assets/Scripts/Player/PlayerMelee.cs)
- [`Assets/Scripts/Player/SwordShieldView.cs`](../../../Assets/Scripts/Player/SwordShieldView.cs)

### 图书馆与阅读

- [`Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Bindings.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Bindings.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Desk.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Desk.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Directions.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Directions.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Docent.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Docent.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Folio.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Folio.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Index.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Index.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Language.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Language.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Leaf.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Leaf.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Lounge.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Lounge.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Memories.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Memories.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.ReadingCorner.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.ReadingCorner.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Seat.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Seat.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Spatial.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Spatial.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Sunlit.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Sunlit.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.Tracked.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.Tracked.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.TrackedLetter.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.TrackedLetter.cs)
- [`Assets/Scripts/UI/MemoryLibraryScreen.cs`](../../../Assets/Scripts/UI/MemoryLibraryScreen.cs)

### 战斗、剧情与界面

- [`Assets/Scripts/UI/BossCombatHUD.cs`](../../../Assets/Scripts/UI/BossCombatHUD.cs)
- [`Assets/Scripts/UI/CoreSealSequence.cs`](../../../Assets/Scripts/UI/CoreSealSequence.cs)
- [`Assets/Scripts/UI/CoverClock.cs`](../../../Assets/Scripts/UI/CoverClock.cs)
- [`Assets/Scripts/UI/EquipmentPreview.cs`](../../../Assets/Scripts/UI/EquipmentPreview.cs)
- [`Assets/Scripts/UI/PanelPointer.cs`](../../../Assets/Scripts/UI/PanelPointer.cs)
- [`Assets/Scripts/UI/RecoveryEquipment.cs`](../../../Assets/Scripts/UI/RecoveryEquipment.cs)
- [`Assets/Scripts/UI/RecoveryMenu.ArchiveStory.cs`](../../../Assets/Scripts/UI/RecoveryMenu.ArchiveStory.cs)
- [`Assets/Scripts/UI/RecoveryMenu.Campaign.cs`](../../../Assets/Scripts/UI/RecoveryMenu.Campaign.cs)
- [`Assets/Scripts/UI/RecoveryMenu.ForbiddenArchive.cs`](../../../Assets/Scripts/UI/RecoveryMenu.ForbiddenArchive.cs)
- [`Assets/Scripts/UI/RecoveryMenu.TrackedSoul.cs`](../../../Assets/Scripts/UI/RecoveryMenu.TrackedSoul.cs)
- [`Assets/Scripts/UI/RecoveryMenu.cs`](../../../Assets/Scripts/UI/RecoveryMenu.cs)
- [`Assets/Scripts/UI/TrackedSurface.cs`](../../../Assets/Scripts/UI/TrackedSurface.cs)
- [`Assets/Scripts/UI/WorldMergeOverlay.cs`](../../../Assets/Scripts/UI/WorldMergeOverlay.cs)

### 模型、动作、声音与演出

- [`Assets/Scripts/Visuals/BossDefeatCinematic.Finale.cs`](../../../Assets/Scripts/Visuals/BossDefeatCinematic.Finale.cs)
- [`Assets/Scripts/Visuals/BossDefeatCinematic.cs`](../../../Assets/Scripts/Visuals/BossDefeatCinematic.cs)
- [`Assets/Scripts/Visuals/LibraryScore.cs`](../../../Assets/Scripts/Visuals/LibraryScore.cs)
- [`Assets/Scripts/Visuals/SealRepairCinematic.cs`](../../../Assets/Scripts/Visuals/SealRepairCinematic.cs)
- [`Assets/Scripts/Visuals/SoulVeil.cs`](../../../Assets/Scripts/Visuals/SoulVeil.cs)
- [`Assets/Scripts/Visuals/VeiledEyeLiner.cs`](../../../Assets/Scripts/Visuals/VeiledEyeLiner.cs)
- [`Assets/Scripts/Visuals/WardenAnimationDriver.cs`](../../../Assets/Scripts/Visuals/WardenAnimationDriver.cs)
- [`Assets/Scripts/Visuals/WorldMergeDirector.Opening.cs`](../../../Assets/Scripts/Visuals/WorldMergeDirector.Opening.cs)
- [`Assets/Scripts/Visuals/WorldMergeDirector.cs`](../../../Assets/Scripts/Visuals/WorldMergeDirector.cs)
- [`Assets/Scripts/Visuals/WorldMergePurifier.Ui.cs`](../../../Assets/Scripts/Visuals/WorldMergePurifier.Ui.cs)
- [`Assets/Scripts/Visuals/WorldMergePurifier.cs`](../../../Assets/Scripts/Visuals/WorldMergePurifier.cs)
- [`Assets/Scripts/Visuals/WorldMergeStage.cs`](../../../Assets/Scripts/Visuals/WorldMergeStage.cs)

### 编辑器构建与回归测试

- [`Assets/Scripts/Visuals/Editor/SanctuaryR3SurfacePass.cs`](../../../Assets/Scripts/Visuals/Editor/SanctuaryR3SurfacePass.cs)
- [`Assets/Scripts/Visuals/Editor/SixthChimeOpeningRevision.cs`](../../../Assets/Scripts/Visuals/Editor/SixthChimeOpeningRevision.cs)
- [`Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs`](../../../Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs)
- [`Assets/Scripts/Visuals/Editor/TrackedPreview.cs`](../../../Assets/Scripts/Visuals/Editor/TrackedPreview.cs)
- [`Assets/Scripts/Visuals/Editor/WorldMergeBuild.cs`](../../../Assets/Scripts/Visuals/Editor/WorldMergeBuild.cs)
- [`Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs`](../../../Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs)
