# 战后控制台与伊莱恩主线

2026 年 11 月 12 日 · 本地 Unity 1.0.10

## 游戏里的路线

1. 在书页选择「翻开故事 · 连续挑战三关」。序章控制伊莱恩，沿目标指引到登记台，按交互键封好最后一封遗赠。破封通过剧情页切换到从封印中醒来的主角。
2. 缚魂官试图招揽主角。获胜后，沿小精灵和白色粉尘前往北侧控制台，白色标记和悬浮名牌指向交互位置。按交互键，点击「带上缚魂装置」，再点「带着装置回守藏院」。
3. 按照白光、名称、粉尘和小地图，依次整理散落的书籍、安置裹尸袋、收好蓝绳遗物与工作牌。目标随后切到已有的记忆上传阵。
4. 在原有地面魔法阵内按交互键，选择示例记忆或本地文件。禁书显现在手中，指引切换到现有木书架。封藏后获得护印，进入典狱长章。
5. 典狱长通过工作牌和掌纹揭示真伊莱恩的死因，以及主角为何拥有她的记忆。

连续故事主线采用「带走装置」。第一关的单独挑战保留原控制台选项。三关分支的具体选择、代价与结局规则待后续接入。

## 修改位置

- `Campaign.asset`、`CampaignDefinition.cs`、`BookCampaign.cs` 与 `RecoveryMenu.Campaign.cs` 管理序章、视角切换、章节文本和回馆推进。
- `SoulbinderComplete.unity`、`SoulbinderLevel.ConsoleGuide.cs`、`SoulbinderLevel.cs` 与 `SoulbinderCampaignBridge.cs` 接入战后控制台标记、路线及连续故事的装置交接。
- `IMMonster_ThreeBoss_Book.unity`、`ArchiveStoryProp.cs`、`RecoveryMenu.ArchiveStory.cs`、`RecoveryMenu.ForbiddenArchive.cs`、`RecoveryMenu.WorldGuidance.cs` 与 `RecoveryMenu.cs` 接入登记台、回馆遗物及当前任务指引。
- `BookPreviewInteractor.cs` 与 `InteractionSight.cs` 接入绑定键和视线检测。交互射线会跳过玩家自身碰撞体。
- `ThreeBossCampaignAcceptance.cs` 验证正常书页、键盘移动、控制台交互、整理遗物、回馆封藏和后两关。 `ArchiveWindowsBuild.cs` 与 `ArchiveNativePickerSmoke.cs` 用于 Windows 文件选择验收。

## 验收

- Unity 6000.3.24f1 Play Mode 通过 322 项，覆盖从登记台走到破封、胜利后走到控制台并用绑定键打开、回馆逐项整理、进魔法阵上传示例、封藏以及三关通关。运行记录在 `Logs/ThreeBossArchiveAcceptance.txt`。
- Windows 本地验收包位于 `Builds/ArchiveNativeQA/IMMonster.exe`，双击可正常进入游戏。带 `--archive-native-smoke` 参数启动可复查原生文件选择，测试使用单独的馆藏目录。
- 实测先取消系统文件窗口，确认仍可重选且馆藏没有新增记录。再选中文路径下的 UTF-8 Markdown，核对原文、手持禁书、书架封藏、检索和阅读。验收记录见 `Builds/ArchiveNativeQA/NativePickerQA/result.txt`。
