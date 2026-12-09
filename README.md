# 裂隙守望 / Riftwatch 1.0.14

2026 年 12 月 2 日 · 剧情与界面试玩修订版，承接 1.0.13。

修复领队在档案台出现，馆员通过中继传声，最后在登记台与领队会合。对话、开门救援和归还巡检簿用大图连环画呈现，可前后翻页。

三场 Boss 战可按 F6，或按 Esc 暂停后点左上角「跳过」。战败后也可跳过。正常获胜和跳过都会播放相应的落败演出，再进入战后剧情与修复任务。

菜单沿用大号书封样式。任务和对话为中号，按钮与物件标签为小号。三种预制件位于 `Assets/Prefabs/BookPanels`，可将内容放入预制件的 Content 节点。

## 下载与打开

1. 在 GitHub Desktop 克隆 `yao8324/project123`，使用 `main` 作为当前开发基线。仓库根目录包含 `Assets`、`Packages` 和 `ProjectSettings`。
2. 确认 Git LFS 已下载大型游戏资源。如果文件仍是 LFS 指针，在仓库目录运行 `git lfs pull`。
3. 在 Unity Hub 添加仓库根目录，选择 **Unity 6000.3.24f1**。等待资源导入和脚本编译完成。
4. 打开 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity`，点击 Play，再从书页选择「开始故事」。也可单独练习各章。

## 团队协作

每位成员在自己的电脑上克隆同一个仓库。开始新任务前更新 `main`，再从该提交创建任务分支。提交时一起保留 Unity 资源和对应的 `.meta`。完成后推送任务分支并提交 PR，记录测试入口和实际结果。改动同一个场景或 Prefab 前先对齐分工。

参观图书馆与主角房间的双模式原型仍在单独开发。待该交付可启动后，在整合 PR 中登记入口场景和两个流程的验证结果。

[仓库分支和历史版本索引](Docs/RepositoryGuide.md)

## 完整流程

1. 观看地窟封印破裂演出，逐格阅读带中文字幕的漫画。
2. 在大厅找到发光档案台，按 E 查阅维护手册，前往修复现场。
3. 用剑盾镇压缚魂者、关闭锚点。战后跟随白光与小精灵到北侧控制台，处理残留灵魂。
4. 回图书馆，在原有地面法阵导入记录，持书走到已有木书架封藏并获得护印。
5. 接通外环中继，镇压典狱长，回大厅校验内环。
6. 在圣堂阻挡裂隙化身，返回登记台确认核心封印，观看修复演出。
7. 从书页阅读保存在本机的修复报告，也可到在线档案馆归档资料。

## 操作

WASD 移动，鼠标观察，空格跳跃，Shift 突进，E 交互，Esc 暂停，I 查看装备。三章共用左键连斩、右键格挡或弹反及吞印、1–4 技能和体力。

圣骑士模型与身体受击判定为原来的 2 倍。移动碰撞、连斩、突刺和落雷范围沿用原配置。馆内文件导入、持书、书架封藏、白光、小精灵、粉尘、小地图、检索和阅读继续可用。馆内文件支持 UTF-8 TXT 和 Markdown，每份不超过 256 KB。

新增红色受击边缘、来袭方向、蓝色格挡或弹反反馈、金色实际命中标记。第一章补召收招后冷却 24 秒，被打断后从硬直结束冷却 12 秒。

## 在线档案馆

在工程目录运行 python Tools/RiftwatchArchive/archive.py，再从书页打开「在线档案馆」。默认地址为 http://127.0.0.1:8765/。启动游戏前可设置 RIFTWATCH_ARCHIVE_URL 指向已部署服务。格式、容量和 HTTPS 配置见 [1.0.11 原始说明](Docs/Riftwatch1.0.11/README.md)。

## 复验

Unity 批处理入口为 ArcaneArchive.Visuals.Editor.ThreeBossCampaignAcceptance.Run。输出位于 Logs/RiftwatchAcceptance，覆盖三关、修复演出、移动与 E 交互、装备和技能、封藏与护印、圣骑士体型和技能范围、伤害反馈与报告保存。

补召模型检查入口为 ArcaneArchive.Soulbinder.Editor.SoulbinderAcceptance.Run。本地 Windows 构建入口为 ArcaneArchive.Visuals.Editor.ArchiveWindowsBuild.Run。
