# 1.0.12 整合记录

2026 年 12 月 1 日

## 整合依据

基础为 main_1.0.10 下已接入三章统一剑盾、逐格漫画、禁书封藏和 2 倍圣骑士的完整本地工程。新增内容取自 program 的 05adbfd（1.0.11）。主线采用用户确定的守望者修复封印版本。

## 改动

- Core/BookCampaign.cs、CampaignDefinition.cs 与 Campaign.asset 接入守望者主线、地窟过场、读档台、战后修复、终幕和本机报告，并挂接对应漫画。
- UI/RecoveryMenu.cs、RecoveryMenu.Campaign.cs、CampaignBookCover.cs 接入书封界面和野外任务暂停，保留馆内上传、检索、阅读与装备入口。
- Visuals/SealRepairCinematic.cs、SealRepairCinematic.Vault.cs 和 CampaignFieldStation.cs 接入 1.0.11 的封印及修复演出。
- UI/CombatImpactFeedback.cs、Core/IPlayerCombatEncounter.cs、BossEncounter.cs、SoulbinderLevel.PlayerCombat.cs、SoulbinderLevel.cs 与 Player/PlayerCombat.cs 把来袭方向、格挡和实际命中反馈接入两种关卡控制器。
- Soulbinder/EncounterModel.cs 和 Editor/SoulbinderAcceptance.cs 接入 24 秒补召与 12 秒打断后冷却。
- RecoveryMenu.ForbiddenArchive.cs 把第一章现场记录封藏、护印和外环中继接通串在同一条主线。BookPreviewInteractor.cs 在任务期间优先处理读档台与中继交互。
- KnightR3.asset 合入新的对话，保留 bodyScale=2 与原技能数值。
- 新漫画保存在 Assets/Art/ThreeBoss/Comics/Riftwatch112.png，使用内置 ImageGen 生成。提示词见同目录的说明文档。
- Tools/RiftwatchArchive 包含 1.0.11 的在线档案服务。
- ProjectSettings 设置版本号 1.0.12，Unity 版本为本机已验证的 6000.3.24f1。

## 验证

Unity 6000.3.24f1 编译与 Play Mode 回归通过 340 项，完整原始结果见 Acceptance.txt。覆盖守望者主线、封印破裂与修复演出、漫画与字幕、WASD 和 E 交互、第一章装备页和四个技能、真实剑击获胜、原有魔法阵成书和书架封藏、第二章护印、伤害反馈、圣骑士 2 倍模型和受击判定，以及原连斩 5.4 米、突刺宽度和距离、落雷 2.8 米半径。

这份验收使用了真实输入与受控战斗，属于自动回归。源工程本轮未构建独立 EXE。

独立补召模型回归通过 49 项，记录见 SummonModel.txt。
