# 第六声钟响 · PICO Space Pro 操作与验收

2026-12-20 · Codex · Unity 6000.3.25f1 · 基线 `73b9b588` · Windows x64 PC VR

## 现场怎么启动

1. 确认有两只 6DoF 运动手柄。[PICO Space Pro 规格](https://www.picoxr.com/cn/products/pico-space-pro/specs)将它们列为选配，默认交互为眼手交互。游戏使用手柄位姿、摇杆、扳机和握把，当前没有眼动确认、裸手捏合和独立 APK。
2. 在电脑上用适配 Space Pro 的 [PICO 互联 Windows 版](https://www.picoxr.com/cn/software/pico-connect)进入 PC VR 串流。确认当前 Windows OpenXR 运行时识别头显和左右手柄。若走 SteamVR，先核对当前运行时。项目启用了 Touch、Index、Vive、Microsoft Motion 和 KHR Simple 兼容配置。若只提供简化手柄映射，须特别核对摇杆、握把和按键是否可用。
3. **正式游玩**从 Windows 版或 Unity 的 `MemoryLibraryMenu` 点击 Play 进入。首次为自动检测，已保存的手动选择优先。图形初始化后由游戏请求 XR，等显示子系统运行且头部位姿可用才进入跟踪。连接未就绪会回退桌面。检测期间点击开始或读档，只接收一次请求。实现参考 [Unity XR Plug-in Management 手动初始化](https://docs.unity3d.com/Packages/com.unity.xr.management@4.5/manual/EndUser.html)。
4. **现场重试**用封面 **设置 → 显示模式 / PC VR** 查看状态，选择自动检测、桌面或 PC VR。先连好串流再点 PC VR 可以重试。封面按 F10 可退回桌面。不在战斗、剧情或阅读中途切换。临时启动参数为 `-chime-vr`、`-chime-desktop` 或 `-noXR`，桌面参数优先。
5. **分开测试**用 Unity 顶栏 **Arcane Archive → PC VR 真机测试 → 白馆 / 主线**。没有头显可用 **跟踪交互预览**。这些入口各自创建隔离资料，退出 Play 后恢复启动场景。只有测试收件箱可导入，先把测试用的 TXT 或 MD 放进本次 `Logs/TheSixthChime/Preview-…/Inbox`。正式版可以浏览桌面、文档、下载和资料收件箱。正式馆藏留在 `Application.persistentDataPath`。

## 现场操作

| 想做的事 | 手柄操作 |
| --- | --- |
| 指向与交互 | 右手青色射线指向目标，金色表示可以操作，右扳机确认。金色地面路线引导行走，没有传送功能 |
| 移动、闪避、跳跃 | 左摇杆按视线方向移动，按下左摇杆闪避，左次键跳跃。右摇杆横拨分段转向，回中后再拨一次。设置提供 30°、45° 与关闭 |
| 菜单、背包、书单 | 左主键按场景打开背包或书单，右主键把面板或书移回前方，右次键返回、起身或暂停 |
| 战斗 | 左扳机挥剑，右握把持盾，按住左握把并向上、右、下、左拨右摇杆分别触发技能 1、2、3、4。四个技能只用冷却，技能选择期间不会转身 |
| 找书 | 右扳机选取文件和键盘按键。支持 UTF-8 编码的 TXT 与 MD，每份最多 256 KB。可跨页勾选。汉字来自当前馆藏，支持下一字候选和翻页，英文与数字可切换。汉字键盘不提供拼音输入 |
| 阅读 | 左握把调整捧书位置，松开固定。按住右握把横向扫动，向左下一页、向右上一页，每次握持只翻一页。右摇杆左右翻页、上下滚动 |

## 01 到 10 的修改与复测

保留原有五个启用场景、剧情顺序、两套纸面界面和桌面键鼠操作。手柄位姿用于持物表现和交互。挥剑、格挡、受击、技能与冷却沿用原战斗判定。

| 顺序 | 修改 | 复测重点 |
| --- | --- | --- |
| 01 启动 | 增加自动、桌面、PC VR 三种模式，连接状态和封面重试 | 用未连接、已串流、手动桌面三种启动条件。未连接时确认仍能读档，实际头显接入后核对两只手柄状态 |
| 02 移动 | 行走与闪避共用头部水平朝向，转身补偿眼睛水平位置 | 身体正前、头部右转 90° 时向前闪避。按住右摇杆只转一次。切到技能、阅读和背包后检查没有误转身 |
| 03 交互 | 中继、井口、碎片和书架共用目标排序。检查距离、视线与指向，取消碎片交互后的按键余量 | 分别瞄准碎片、书架、中继和空处。井口与外环前平视时远处未匹配书架不能抢键。VR 要求手柄命中，手和眼都不能隔墙操作 |
| 04 碰撞 | 补齐动态书桌、井口、中继、展示台和柜体边缘。头部过近时画面渐暗，探过遮挡后暂停确认，回到安全位置需松开扳机 | 在中继和记忆台四周走动并左右探头。观察遮挡和恢复，确认没有强推相机。真实探头幅度须在头显检查 |
| 05 文件与检索 | 馆内文件浏览、选取和中英文键盘。长文本检索与候选计算放在后台，翻页复用按键，过期请求不覆盖新词 | 导入同名不同内容和超限文件，跨目录追加，再取消。用标题和正文检索，切换语言、退格和清空。核对高亮与重新进入后的物理地址 |
| 06 持物与阅读 | 左剑右盾分别跟随握持位姿，射线独立瞄准。一侧手柄丢失跟踪时，该侧退回原动作，恢复后平滑接回。捧书位置有距离和碰撞限制 | 左右手分别暂时失去追踪，检查另一只手不跳动。坐下、捧书、翻页、合书、起身并重新定位 |
| 07 路线 | 主线金线与书架引导检查地面和角色宽度，直达、已有导航网格和有限范围绕行依次尝试 | 抵近展台或绕过一段墙，核对每段均可走。没有可行路线时隐藏该段引导，禁止画穿墙捷径 |
| 08 存档 | 增加带场景插画的章节、阶段、最近游玩时间和槽位标记。插画来自现有分镜。旧档缺时间时标注创建时间 | 同一时刻的多个白馆档、未看告别和已完成档分开显示。跨页读档后检查最新排序。旧版 v1 兼容，写入失败保留原档 |
| 09 近景 | 加强书架侧板、桌角、书脊、金属包角、手套关节与握位。共用网格，保持原木、黄铜和纸张材质风格 | 满载书架上从左、中、右瞄准每本，核对封面和书脊。近看手套弯曲、剑盾位置和阅读文字边距 |
| 10 画质 | VR 流畅与清晰独立设置，运行时复制原渲染管线。圣堂保留自己的渲染器。缩减环境粒子、阴影和影片分辨率，保留战斗预警 | 白馆和圣堂各切一轮，回到桌面检查原配置。抬盾时查看左侧体力和右侧技能方向。实机记录每眼清晰度与持续帧时间 |

### 现场记录与中继碰撞

- 原来的白框画在过道中的触发器中心，和书架黄铜面相差约 0.386 米。现在沿格口测量两块横板与两根立柱，用一个薄网格显示白色嵌线。横条贴合现有黄铜，角部的菱形沿用书脊图案。射线触发区贴近木板，手柄瞄空时不借用视线触发。侧面可观察到立柱遮住嵌线。
- 旧中继台只挡到台面。分段补碰撞后，起跳能站到台沿。最终沿底座做连续凸碰撞，覆盖旋转水晶和角色上台阶的余量。工长与馆员补了独立碰撞。靠近并对准后收起重复的方向牌。
- 复测时从第一关井底返回，站到白光阵内确认现场记录。正面和两侧观察亮起的格口。指空扣扳机不应放书。指向格口确认后，嵌线消失、获得护印、出现外环中继。按键鼠路线再走一遍。在三处中继绕行、低头靠近、连续跳、闪避，检查可以交互且进度只推进一次。

## 本机验证

以下为编辑器隔离测试。使用独立存档和合成文件。项目的主线脚本会把角色移到指定位置，部分战斗使用 F6 跳战。手柄由脚本提供模拟输入，部分场景推进仍使用键盘。覆盖的是流程、操作和状态变化，未完成真人连续通关或头显实测。

| 路线 | 结果 |
| --- | --- |
| 主线中文跟踪 | `WorldMergeMainlineProbe.RunTracked` 记录 174 条 PASS。射线选项、三次修复、终章确认、自然告别及跳过回放均通过。告别相机与渲染纹理在退出时释放 |
| 主线英文桌面 | `WorldMergeMainlineProbe.Run` 记录 111 条 PASS。最初复现井口和外环被远处书架抢键，修正后从封面重跑通过。第一战模拟鼠标攻击使 Boss 生命由 1800 降到 1770，暂停时钟停止。第一战承伤失败后重试，第二、三战注入失败后从界面重试 |
| 书架和路线 | `SixthChimeSampleProbe.Run` 和 `RunAllShelves` 分别记录 18、13 条 PASS。碎片旋转、背面、取消、重新进入和错误匹配均通过，污染 97 → 94 → 90，重复确认未重复扣除。额外阻挡测试中，短墙绕行各段可走，无法通过的长墙不画路线 |
| 个人馆藏 | 主线完成后同一隔离目录运行 `RunVisitorData`，17 条 PASS。另用射线核对跨页、多目录选取，超出 256 KB 的文件不可选。84 本测试书扩展六个展廊，三种角度合计 252 次射线均命中相应书本 |
| 输入与定位 | 84 本每本约 8.4 万汉字。查询“星河”和 INDIGO 均定位到第 79 本，快速翻页、退格、切换输入和取消后结果未被过期请求覆盖。提交字符候选任务到后台的主线程单次耗时低于 0.2 ms，首次整理在后台约 67 ms。数值不包含按钮绘制、文件读取和书架生成 |
| 手柄与战斗 | 在第二战中用模拟姿态和输入实测四个技能分别进入冷却，体力保持 100，普攻后 88。格挡、侧向闪避、转向及射线重试通过。失去一侧手部位姿时另一侧保留。阅读时连续保持握把只翻一页，反向手势可翻回 |
| 存档 | `SixthChimeSlotVerification.Run` 通过。另用五个存档测试跨页、旧档继续、最近时间排序和模拟写入失败。旧档读入后保留章节与护印，失败时原文件字节不变 |
| 场景与渲染 | 检查全部五个启用场景，未发现丢失的脚本。模拟靠近、穿过、离开书架，遮挡从透明到全遮挡后恢复。流畅和清晰使用独立运行时副本，切入圣堂后恢复大厅配置，退出跟踪后恢复桌面配置 |
| 中文桌面复测 | 增加中继与放书检查后，主线从空存档开始共 119 条 PASS。三个章节均检查水晶高度八向遮挡。三次失败重试、剧情按钮、最终污染值 0 写盘与回放通过，未发现缺失或重复的监听器 |
| 英文跟踪复测 | 主线共 189 条 PASS。另从交付现场记录前重进，检查手柄未指中时仍持书，指向格口时完整显示 `[Right trigger] Place the field record`，收起重复目标。扣下右扳机后嵌线消失、发放护印并出现外环中继 |
| 碰撞与贴合 | 在核心中继用角色控制器从八个方向模拟走近、起跳、快速冲刺和连续跳。另测 28 组起跳组合，没有穿过立柱或落在台顶。书架处检查高亮上下缘接触实体横板，侧面观察白线与木板深度一致 |
| 菜单与排架 | `SixthChimeSampleProbe.RunMenu` 通过 4 项，`ArchivePlacementVerification.Run` 通过 10 项。遍历 3,655 组两类书籍数量，共 204,680 次分配。连续追加 83 本书没有挪动已有书位，重复、超量、旧版和损坏地址检查通过 |
| 双眼着色器 | 对阅读手套和近墙遮挡调用 Unity 的 `ShaderUtil.GetShaderData`，启用 D3D11 的 `STEREO_INSTANCING_ON` 编译顶点与片元四个程序，均返回有效字节码且无诊断。检查预处理输出含 `SV_RenderTargetArrayIndex`。双眼合成仍需真机验收 |

### 画质与性能

| VR 预设 | 渲染比例 | MSAA | 阴影最远距离 | 主光阴影贴图上限 | 额外灯光上限 | 环境粒子密度 |
| --- | --- | --- | --- | --- | --- | --- |
| 流畅，默认 | 0.88 | 2× | 22 米 | 1024 | 2 | 55% |
| 清晰 | 1.00 | 2× | 34 米 | 2048 | 4 | 78% |

同一 1920 × 1080 白馆阅读视角，Unity 编辑器模拟输入，每组采样 200 帧。原设置、流畅、清晰的帧间隔中位数依次为 16.69、11.44、11.43 ms，P95 依次为 17.63、11.73、11.76 ms。粒子数中位数依次为 166、91、130，批次中位数均为 75。预览帧率上限从 60 改为 90，垂直同步也有变化。不能由此推算真实 GPU 加速比例或头显帧率。真机节奏由 XR 运行时控制，见 [Unity 帧率设置](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/application/targetframerate)。

**真机验收仍需完成。** 检查左右眼一致性、两只手柄的按键和瞄准方向、接近墙面时的遮挡、坐下后的眼高、举盾与读书时的视距。分别在大厅、满载白馆、三场战斗及过场中观察串流掉帧、重投影与延迟。若按 90 Hz 运行，一帧约 11.11 ms。现场记录设备、串流分辨率、预设和帧时间。

### 现场记录 30 秒

1. 从 **PC VR 真机测试** 进入主线或白馆。等到设备状态和画质稳定，打开 Unity 顶栏 **Arcane Archive → PC VR 真机测试 → 记录 30 秒性能**。跟踪交互预览也可以记录，报告会标注模拟输入。
2. 在同一场景、同一预设内完成一次实际操作。切换场景或画质、暂停编辑器或退出 Play 会中止本轮。重复记录流畅与清晰，使用相同视角和动作比较。
3. Console 会显示摘要与文件路径。记录保存在本次隔离目录的 `frames-*.txt`，包含游戏帧间隔中位数、P95、跳过的采样帧数。双眼和叠加相机按游戏帧去重。真机会抽样头显及左右手柄有效性。若运行时支持，额外提供[显示刷新率](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/xr/xrdisplaysubsystem/trygetdisplayrefreshrate)及[应用 GPU 时间](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/xr/xrdisplaysubsystem/trygetappgputimelastframe)。未提供的指标不作估计。记录不包含原始姿态、按键轨迹和书籍正文。

- 单独从编辑器“跟踪交互预览”进入白馆，流畅预设记录 30.0 秒、2,662 帧，游戏帧间隔中位数 11.19 ms、P95 为 14.08 ms，未采样帧为 0。模拟会话的设备刷新率和应用 GPU 时间均标为“未提供”。通过“PC VR 真机测试”启动主线时，本机没有可用的 OpenXR 运行时，封面正确提示使用桌面模式，恢复桌面管线与 60 帧上限。两次退出均恢复原启动场景并清除隔离路径。

## Windows 版与构建注意事项

- `038d337d` 是本次验证的代码与渲染设置版本。从 **Arcane Archive → 构建 Windows x64** 可以再次生成运行目录。保留程序同目录下的 UnityPlayer、Mono 和数据文件夹。构建产物和测试存档不提交到 GitHub。
- 本次使用 Unity 的 Windows x64 非开发构建，LZ4 压缩，沿用现有五个启用场景。构建报告为 0 错误、0 警告。核对了独立版的 OpenXR 加载器、UnityOpenXR 和 XR Management，游戏程序集包含中继碰撞、书架嵌线及新检索面板，编辑器采样工具未进入成品。
- 在独立资料目录用 D3D11 批处理桌面模式启动，日志进入 `MemoryLibraryMenu` 并启动封面曲目。当前电脑没有可用的 OpenXR 运行时，原生预初始化会报告 `XR_ERROR_RUNTIME_UNAVAILABLE`。桌面游戏仍可启动。批处理会略过游戏的自动连接，连接回退另在编辑器真机入口核验。
- 若同一编辑器刚运行过 MCP 的动态 C# 工具，遇到输入系统收集程序集时的 `ExecutionEngineException` 或 `Illegal byte sequence`，先等脚本重新编译和域重载完成，再直接构建。两步之间不要运行动态代码。本次在原中文工程路径验证成功。
- 构建前先为本地已改动的动态字体保留副本。TMP 构建处理会重置中文字体图集。提交时排除自动生成的图集、临时预加载列表和本地 Console 日志。

## 修改文件

本轮 C# 文件共 52 个，各目录从 `Assets/Scripts/` 起算。上表提供按功能复测的步骤，新增脚本与着色器随附 Unity 生成的 `.meta`。

### Core

- [`BookCampaign.cs`](../../Assets/Scripts/Core/BookCampaign.cs)
- [`HallRoute.cs`](../../Assets/Scripts/Core/HallRoute.cs)
- [`HeadClearance.cs`](../../Assets/Scripts/Core/HeadClearance.cs)
- [`PcVrQuality.cs`](../../Assets/Scripts/Core/PcVrQuality.cs)
- [`PcVrSession.Launch.cs`](../../Assets/Scripts/Core/PcVrSession.Launch.cs)
- [`PcVrSession.cs`](../../Assets/Scripts/Core/PcVrSession.cs)
- [`StorySlots.cs`](../../Assets/Scripts/Core/StorySlots.cs)
- [`TrackedAimGuide.cs`](../../Assets/Scripts/Core/TrackedAimGuide.cs)
- [`TrackedControls.cs`](../../Assets/Scripts/Core/TrackedControls.cs)
- [`TrackedView.cs`](../../Assets/Scripts/Core/TrackedView.cs)
- [`WorldMergeSettings.cs`](../../Assets/Scripts/Core/WorldMergeSettings.cs)

### Interaction

- [`BookPreviewInteractor.cs`](../../Assets/Scripts/Interaction/BookPreviewInteractor.cs)
- [`ForbiddenBookSealStand.cs`](../../Assets/Scripts/Interaction/ForbiddenBookSealStand.cs)

### Knowledge

- [`CatalogueKeys.cs`](../../Assets/Scripts/Knowledge/CatalogueKeys.cs)
- [`LocalDocuments.cs`](../../Assets/Scripts/Knowledge/LocalDocuments.cs)

### Player

- [`FirstPersonController.cs`](../../Assets/Scripts/Player/FirstPersonController.cs)
- [`PlayerDash.cs`](../../Assets/Scripts/Player/PlayerDash.cs)
- [`SwordShieldView.cs`](../../Assets/Scripts/Player/SwordShieldView.cs)

### UI

- [`BossCombatHUD.cs`](../../Assets/Scripts/UI/BossCombatHUD.cs)
- [`ChimeStoryFrame.cs`](../../Assets/Scripts/UI/ChimeStoryFrame.cs)
- [`MemoryLibraryScreen.Archive.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs)
- [`MemoryLibraryScreen.Bindings.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Bindings.cs)
- [`MemoryLibraryScreen.Desk.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Desk.cs)
- [`MemoryLibraryScreen.Display.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Display.cs)
- [`MemoryLibraryScreen.Documents.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Documents.cs)
- [`MemoryLibraryScreen.Index.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Index.cs)
- [`MemoryLibraryScreen.Language.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Language.cs)
- [`MemoryLibraryScreen.Reading.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs)
- [`MemoryLibraryScreen.Spatial.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Spatial.cs)
- [`MemoryLibraryScreen.Sunlit.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Sunlit.cs)
- [`MemoryLibraryScreen.Tracked.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.Tracked.cs)
- [`MemoryLibraryScreen.cs`](../../Assets/Scripts/UI/MemoryLibraryScreen.cs)
- [`RecoveryEquipment.cs`](../../Assets/Scripts/UI/RecoveryEquipment.cs)
- [`RecoveryMenu.ForbiddenArchive.cs`](../../Assets/Scripts/UI/RecoveryMenu.ForbiddenArchive.cs)
- [`RecoveryMenu.WorldGuidance.cs`](../../Assets/Scripts/UI/RecoveryMenu.WorldGuidance.cs)
- [`RecoveryMenu.cs`](../../Assets/Scripts/UI/RecoveryMenu.cs)
- [`SkillCooldownBadge.cs`](../../Assets/Scripts/UI/SkillCooldownBadge.cs)
- [`TrackedCataloguePanel.cs`](../../Assets/Scripts/UI/TrackedCataloguePanel.cs)

### Visuals

- [`ArchiveShelfGuide.cs`](../../Assets/Scripts/Visuals/ArchiveShelfGuide.cs)
- [`CampaignFieldStation.cs`](../../Assets/Scripts/Visuals/CampaignFieldStation.cs)
- [`KnightSanctuaryLighting.cs`](../../Assets/Scripts/Visuals/KnightSanctuaryLighting.cs)
- [`LibraryAtmosphere.cs`](../../Assets/Scripts/Visuals/LibraryAtmosphere.cs)
- [`MilanQualityOptions.cs`](../../Assets/Scripts/Visuals/MilanQualityOptions.cs)
- [`WorldMergeDirector.cs`](../../Assets/Scripts/Visuals/WorldMergeDirector.cs)
- [`WorldMergeMesh.cs`](../../Assets/Scripts/Visuals/WorldMergeMesh.cs)
- [`WorldMergePurifier.Route.cs`](../../Assets/Scripts/Visuals/WorldMergePurifier.Route.cs)
- [`WorldMergePurifier.Ui.cs`](../../Assets/Scripts/Visuals/WorldMergePurifier.Ui.cs)
- [`WorldMergePurifier.World.cs`](../../Assets/Scripts/Visuals/WorldMergePurifier.World.cs)
- [`WorldMergePurifier.cs`](../../Assets/Scripts/Visuals/WorldMergePurifier.cs)
- [`WorldMergeStage.Particles.cs`](../../Assets/Scripts/Visuals/WorldMergeStage.Particles.cs)

### Visuals/Editor

- [`TrackedFrameSample.cs`](../../Assets/Scripts/Visuals/Editor/TrackedFrameSample.cs)
- [`WorldMergeMainlineProbe.cs`](../../Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs)

### 资源与文档

- [阅读手套着色器](../../Assets/CloudMemoryLibrary/Resources/WhiteArchive/ReaderGlove.shader)
- [头部遮挡着色器](../../Assets/CloudMemoryLibrary/Resources/WorldMerge/HeadClearance.shader)
- [项目入口](../../README.md)、[开发交接](Handoff.md)、[早期设备与剧情记录](PicoAndStory-20261220.md)及本文。
- [R93ContactLighting.asset](../../Assets/Art/Bosses/Knight/AnatomyReviewR93/R93ContactLighting.asset)
- [R3URP.asset](../../Assets/Art/Bosses/Knight/SanctuaryR3/Lighting/R3URP.asset)
- [MilanV6_Balanced.asset](../../Assets/Art/MilanLibraryV6/Settings/MilanV6_Balanced.asset)
- [MilanV6_URP.asset](../../Assets/Art/MilanLibraryV6/Settings/MilanV6_URP.asset)
- [Library3DURP.asset](../../Assets/Settings/Library3D/Library3DURP.asset)
- [OpenXR Editor Settings.asset](../../Assets/XR/Settings/OpenXR%20Editor%20Settings.asset)
