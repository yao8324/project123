# 回馆封藏

## 2026 年 11 月 12 日更新

- 连续挑战击败缚魂者并完成控制台交互后，从战后页回到可走动的守藏院。若原位置在门外，回馆流程从门内通道开始。
- 沿小精灵和粉尘路线走到大厅中轴深处的原有金色魔法阵。在白色光圈内按交互键（默认 E），可选择示例记忆或本地文件。上传成功后，禁书在第一人称右手边显现。
- 白色亮框、悬浮名牌、小精灵、粉尘和右上角小地图切到入口附近左侧第一组高木书架。靠近「禁书封藏架」并按交互键，封藏后显示护印奖励及「前往典狱长关卡」。
- 书页的「记忆上传阵」可单独体验上传与封藏流程。馆藏提供检索和阅读。数据仍写入 `Application.persistentDataPath/ForbiddenArchive`，支持 UTF-8 TXT 与 Markdown，每份不超过 256 KB，相同内容共用一条记录。

### 本轮改动与验收

- `IMMonster_ThreeBoss_Book.unity` 引用原有地面法阵和原有书架，添加书架交互区域。 `ArchiveShelfNavigation.asset` 和 `ArchiveShelfWhiteLight.mat` 分别提供图书馆可走路线及白光。
- `BookCampaign.cs`、`RecoveryMenu.Campaign.cs`、`RecoveryMenu.cs`、`RecoveryMenu.ForbiddenArchive.cs` 接入回馆、记忆上传、持书与关卡推进。
- `BookPreviewInteractor.cs`、`ForbiddenBookSealStand.cs` 接入法阵内按键和原有书架交互。 `RecoveryMenu.WorldGuidance.cs`、`ArchiveShelfMap.cs`、`ArchiveShelfGuide.cs`、`SwordShieldView.cs` 提供引导与持书画面。
- Unity 6000.3.24f1 Play Mode 的 `ThreeBossCampaignAcceptance.cs` 共通过 298 项。测试用移动按键走到两处目标，在阵外验证无法打开上传，在阵内用重绑键打开上传，通过示例记忆验证成书，然后在书架前按 E 封藏并打通后两关。报告见 `Logs/ThreeBossArchiveAcceptance.txt`，画面见 `Logs/ArchiveGuideRoute.png` 与 `Logs/ArchiveGuideShelf.png`。
- 当前主线与 Windows 文件选择验收结果见 [战后控制台与伊莱恩主线](StoryConsole20261112.md)。

## 2026 年 11 月 11 日首轮记录

本地工程从 main 的 `1d289d5` 交付包解压。三个分卷合并字节流的 SHA-256 与发布说明一致。正式场景入口为 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity`，工程指定 Unity `6000.3.25f1`。

## 当前做法

- 连续挑战时，第一关战后通过原控制台返回守藏院。看完战后文字进入封藏工作台，完成一次封藏后进入典狱长章。单独挑战仍走原来的战后返回书页。
- 工作台提供示例和本地文件选择。首轮接受 UTF-8 TXT 与 Markdown，每份不超过 256 KB。实际导入的内容保存在 `Application.persistentDataPath/ForbiddenArchive`，相同内容共享同一条记录。
- 导入后可阅读，或选择「带书去封藏架」。回到场景时顶部显示当前目标。看向发亮的封藏架，按当前的交互键放入禁书。馆藏检索支持书名和正文，阅读窗口长文本显示前 12,000 个字符。
- 连续挑战中首次封藏获得护印。第二关每次开战或重试可抵消第一笔实际伤害。原格挡、弹反和无敌保护优先处理。
- 本轮只更新回馆封藏及典狱长身份揭示的文本。裹尸袋与遗物的可交互建模、完整序章、三关选项和多结局仍属于后续工作。

## 涉及的文件

- `Assets/Scripts/Knowledge/ForbiddenBookArchive.cs`、`ForbiddenBookFilePicker.cs`：文本导入、去重、检索、封藏持久化和 Windows 文件选择。
- `Assets/Scripts/UI/RecoveryMenu.ForbiddenArchive.cs`、`RecoveryMenu.cs`、`RecoveryMenu.Campaign.cs`：工作台、检索、阅读和书页入口。
- `Assets/Scripts/Interaction/ForbiddenBookSealStand.cs`、`BookPreviewInteractor.cs`：封藏架与现有交互键。
- `Assets/Scripts/Core/BookCampaign.cs`、`Assets/Scripts/Player/PlayerCombat.cs`：战后推进和典狱长战中的护印。
- `Assets/Scripts/Visuals/Editor/ThreeBossCampaignAcceptance.cs`：在原三关验收中检查封藏进度和战斗奖励。
- `Assets/Art/ThreeBoss/Campaign.asset`、`Assets/Resources/ForbiddenArchive/封印术残卷.txt`：本轮剧情文字和内置示例。

## 手动复查

1. 在书页打开「封藏工作台」，选择示例，再用本地 UTF-8 TXT 或 Markdown 导入一次。试一次取消、重复选择和检索阅读。
2. 从书页选择连续挑战，击败缚魂官并完成原有控制台交互。继续战后剧情，在回馆工作台导入并封藏一本书。
3. 点「前往典狱长关卡」。进入战斗后检查第一次实际受击弹出护印提示且生命未下降，再检查之后受击正常扣血。
4. 确认单独选关、失败重试和连续模式后三关推进。批处理验收记录写入 `Logs/ThreeBossArchiveAcceptance.txt`。

## 已完成的验证

- 导入数据检查 10 项通过，包括中文文本、相同内容去重、重新打开归档库后读取封藏标记、空文件、文件大小、编码、格式和检索。
- 本机 Unity `6000.3.24f1` 编译无 C# 错误，D3D11 Play Mode 自动验收通过 259 项。覆盖缚魂者召唤与胜利返回、回馆示例封藏、典狱长护印与重试、圣骑士战斗及连续通关。报告中没有游戏运行异常。
- 验证时临时使用锁定提交的本地编辑器依赖，结束后已恢复发布包的 Packages 配置和 `6000.3.25f1` 版本声明。两份正式场景及构建场景列表与源包相同。
- 自动验收使用内置示例和受控战斗，本地文件导入核心单独通过数据检查。还需真人检查完整引导和 Windows 打包版的文件选择窗口。
