# 裂隙守望 / Riftwatch 1.0.11

版本类型为剧情试玩修订版，基于 1.0.10 源工程。

守望塔下的封印已多年无人维护。一场地震撕开了外环，异界生物从裂隙涌出。玩家扮演受命驻守的守望者，在修复小组重接符文时守住现场。

## Windows 试玩

构建 Windows 试玩包后，在 `Builds/Riftwatch-1.0.11-Windows/` 中双击 Riftwatch.exe，再在书页点「开始故事」。请保留 EXE 同目录的游戏数据。在线档案馆可以从书页左下打开，主线也可直接读内置维护手册。

## 打开工程

1. 用 Unity Hub 添加本目录，使用 **Unity 6000.3.25f1**。
2. 等待资源导入和脚本编译，打开 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity`，点击 Play。
3. 在书页点「开始故事」。看完序章后点「进入守望塔大厅」，沿大厅走到发光档案台，在同一楼面走到档案台两米左右，见到「按 E 查阅维护手册」后按键。随后在书页中点「查阅维护手册」，再点「前往修复现场」。想练 Boss 时可从「单章练习」选关。
4. 第一章胜利后前往北侧控制台，按 E 交互，选择收容或契约，再点「完成第一章 · 继续故事」。每章读完战后记录后，点「返回大厅修复」，走到提示的中继或登记台并按 E。完成第三章的登记后播放终幕。

第一章使用左键秘文弹、右键吞印或格挡。第二、三章使用左键连斩、右键格挡或弹反、数字键 1–4 施放技能。三关都可用 WASD 移动、鼠标环视、空格跳跃、Shift 冲刺和 Esc 暂停。

## 剧情和战斗反馈

- **固定锚点** · 镇压缚魂者，给小组发出安全信号，使修复进度达到 35%。
- **重启封锁环** · 解除典狱长的攻击术式，让小组接回内环符文，修复进度达到 90%。
- **坚守核心** · 将占据圣堂卫士盔甲的裂隙化身挡在修复台外，直到核心合拢。
- 序章和终幕在独立地窟取景。石封约 6.7 米宽，由有厚度的石块和两片可分离的封芯组成。镜头在低位斜拍、裂缝近景和侧面全景之间切换。破裂时碎石落下，终幕的修复人员和灯光为石封提供大小参照。
- 开场出生和剧情任务入口都在大厅中轴通道，面向档案台一侧。剧情、暂停、设置、档案、结算使用书封框架，第一章单独的控制台和暂停菜单也采用深色封面、书脊和暗金线条。
- 连续通关后，「查看修复报告」会出现在书页。报告写入 `Application.persistentDataPath/Riftwatch/seal-repair-report.txt`。在「在线档案馆」中，可以选择上传这份报告或其他试玩资料。
- 实际扣血时，屏幕边缘短暂泛红。有明确攻击来源时，准心外侧的红线标出方向。格挡或弹反成功时边缘泛蓝，攻击造成伤害时准心显示金色命中标记。首关使用原有镜头震动，三关沿用原有音效。

## 在线档案馆

在工程目录运行下面的命令，即可在本机试玩档案上传、搜索、预览和下载。服务保存文件和上传时间，关闭并重新运行后仍可找到资料。支持 TXT、Markdown、PDF、PNG、JPEG、WebP、MP4 和 WebM，单个文件上限 64 MiB。视频在浏览器里播放。

```powershell
python Tools/RiftwatchArchive/archive.py
```

默认地址为 [本机档案馆](http://127.0.0.1:8765/)，数据存放在 `%LOCALAPPDATA%\Riftwatch\SharedArchive`。此试玩服务在本机运行。团队远程使用时，把服务部署到已有主机，通过 HTTPS 反向代理转发并保留 Host 请求头。服务端设置 `RIFTWATCH_ARCHIVE_PUBLIC_ORIGIN` 和 `RIFTWATCH_ARCHIVE_PASSWORD`，登录名为 `keeper`。启动游戏前设置 `RIFTWATCH_ARCHIVE_URL` 指向该 HTTPS 地址。

## 基线

本地开发工程基于 GitHub `main` 的 1.0.10 源码交接包（提交 `7cb5d4a0d7e6e5305795dbd9d39528232258b292`）。合并三个 Git LFS 分卷后，SHA-256 与发布说明一致。采用源码包的三关场地和操作，修复进度由章节事件推进。

[GitHub 1.0.10 源码交接说明](https://github.com/yao8324/project123/tree/7cb5d4a0d7e6e5305795dbd9d39528232258b292/1.0.10-Source)

## 脚本与复验

| 路径（相对 `Assets/Scripts/`） | 变更 |
| --- | --- |
| `Core/BookCampaign.cs`、`Core/CampaignDefinition.cs` | 大厅调查、战后修复、剧情推进、转场镜头及报告归档 |
| `Visuals/SealRepairCinematic.cs`、`Visuals/SealRepairCinematic.Vault.cs` | 巨型石封、地窟、分镜、碎石和修复演出 |
| `Visuals/CampaignFieldStation.cs` | 大厅的档案台、中继与登记台 |
| `Interaction/BookPreviewInteractor.cs` | 大厅任务优先响应交互键 |
| `Visuals/Editor/ThreeBossBuilder.cs` | 场景制作入口使用大厅安全站位 |
| `Visuals/Editor/RiftwatchPlaytestBuild.cs` | Windows 试玩包构建入口，纳入两张主线场景 |
| `UI/RecoveryMenu.cs`、`UI/RecoveryMenu.Campaign.cs` | 书封界面、任务暂停、目标提示、剧情阅读和档案入口 |
| `UI/CombatImpactFeedback.cs`、`UI/BossCombatHUD.cs` | 受击方向、格挡和命中提示，更新最终 Boss 名称 |
| `Player/PlayerCombat.cs` | 从扣血与防御结算发出反馈 |
| `Core/BossEncounter.cs`、`Core/Bosses/Knight/KnightEncounter.cs` | 典狱长和圣堂战斗反馈、重试与退场清理、战中提示 |
| `Core/Soulbinder/SoulbinderLevel.cs` | 首章伤害、控制台剧情和书封式暂停与结算 |
| `Visuals/Editor/ThreeBossCampaignAcceptance.cs` | 转场、三章流程、字形、档案与战斗反馈验证 |

手动复验时，从书页连续通关一遍，用 WASD 走到档案台和各章修复台，再按 E 推进，确认终幕后可读报告。战斗中分别测试未格挡受击、成功格挡、攻击命中及失败后重试。自动回归入口为 `ArcaneArchive.Visuals.Editor.ThreeBossCampaignAcceptance.Run`，结果写入 `Logs/RiftwatchAcceptance/`。


## 书页主菜单

主菜单使用深色书封、左侧书脊、底边和右侧叠页、四边压印线及角花。「开始故事」使用暗金底色，三个章节竖排，档案馆、修复报告和返回位于底部。修复报告在通关并保存后出现。

涉及 `UI/RecoveryMenu.cs`、`UI/RecoveryMenu.Campaign.cs`、`UI/CampaignBookCover.cs` 和 `Visuals/Editor/ThreeBossCampaignAcceptance.cs`，路径相对 `Assets/Scripts/`。打开游戏书页，检查开始故事、单章练习、返回。进入主线后检查档案与任务暂停也显示书封边框。在线档案馆会继续使用已配置的档案地址。

## 第一章补召节奏

缚魂者开场进入战斗后，或一次补召的收招结束后，至少间隔 24 秒才会再次尝试补召。打断补召后，从硬直结束起等待 12 秒。复验时留一座锚点，击倒其对应的小怪，再观察下一次群体召唤的时间。模型回归覆盖首次补召、收招后冷却和打断后的冷却。

修改的脚本为 `Core/Soulbinder/EncounterModel.cs` 和 `Core/Soulbinder/Editor/SoulbinderAcceptance.cs`，路径相对 `Assets/Scripts/`。

## 第一章秘文弹复验

进入「固定锚点」后，先对大厅远处射击，再贴近石柱对着柱面射击。短尾迹应从玩家一侧向准心推进，贴脸命中时应停在柱面前。再瞄准缚魂者，确认命中后生命条下降。

本次修改的脚本为 `Core/Soulbinder/SoulbinderLevel.cs` 和 `Visuals/Editor/ThreeBossCampaignAcceptance.cs`，路径相对 `Assets/Scripts/`。

## 验证结果

Unity 6000.3.25f1 使用 Direct3D 11 完成编译与 Play Mode 回归，313 项检查通过。覆盖大厅出生净空、WASD 路线、从档案台侧面低头时的交互提示、E 键读档与修复、三关连续通关、单独重玩、过场输入锁定、封印破裂和修复动画、字形、报告保存与重读，以及实际伤害、格挡、方向提示、秘文弹近距离弹道和重试清理。编辑器启动时记录过一次 Unity Search 索引异常，游戏 Play Mode 回归无运行错误。

- [回归报告](Docs/Riftwatch1.0.11/Acceptance.txt)
- [档案服务验证](Docs/Riftwatch1.0.11/ArchiveAcceptance.txt)
- [封印破裂](Docs/Riftwatch1.0.11/PrologueCinematic.png)
- [守印人修复封印](Docs/Riftwatch1.0.11/RepairCinematic.png)
- [裂隙化身登场](Docs/Riftwatch1.0.11/RiftAvatarReveal.png)
- [受击方向与屏幕反馈](Docs/Riftwatch1.0.11/DirectionalDamage.png)

Windows x64 试玩包已构建并完成启动检查，构建报告记录 0 个错误、2 个警告。试玩包的 `Archive/` 目录包含可选的档案服务脚本，本机可从游戏书页左下进入当前运行的档案馆。

- [Windows 构建报告](Docs/Riftwatch1.0.11/WindowsBuild.txt)
