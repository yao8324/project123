# 云端记忆图书馆 / 裂隙守望

本仓库保存 Unity 工程、Windows 试玩包和历史交付。按用途选择入口，再跟随对应版本的说明。

| 用途 | 版本与入口 | 打开方式 |
| --- | --- | --- |
| 继续开发《裂隙守望》剧情 | [1.0.14 剧情试玩修订](https://github.com/yao8324/project123/blob/program/1.0.14/README.md) | 按说明把 `program` 上的更新应用到 1.0.12 源码底包，使用 Unity `6000.3.24f1` 打开还原后的工程 |
| 获取完整 Unity 底包 | [1.0.12 源码分卷](1.0.12-Source/README.md) | 下载 Git LFS 分卷和校验文件，再运行还原脚本 |
| 在 Windows 直接试玩 | [1.0.10 Windows x64 完整版](https://github.com/yao8324/project123/blob/exe/完整版/当前完整版/README.md) | 下载并完整解压 ZIP，从解压目录运行游戏 |
| 查历史版本与发布 | [1.0.1–1.0.8 源码归档](https://github.com/yao8324/project123/tree/lixiang) · [GitHub Releases](https://github.com/yao8324/project123/releases) | 按对应版本的 README 查 Unity 版本、入口和验收记录 |

还原 1.0.14 后，从 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity` 进入《裂隙守望》故事书页。**云端记忆图书馆双模式原型的工程与提交待登记**。认领馆藏、首页、引导或房间电脑任务时，先确认交接版本包含 `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`。

[分支、版本和协作索引](Docs/RepositoryGuide.md) · [历史协作说明](协作说明.md)

<details>
<summary>查看历史 main 的开发、玩法与验收记录</summary>

# 最新完整 Unity 源码 · 1.0.12

2026 年 12 月 1 日 · [下载完整工程与查看还原步骤](1.0.12-Source/README.md)

采用守望者修复封印主线，整合 1.0.11 的地窟演出、书封界面、档案服务和战斗反馈，保留三章剑盾、带中文字幕的逐格漫画、馆内禁书封藏及 2 倍圣骑士。Unity 6000.3.24f1 的三关回归通过 340 项，独立补召模型回归通过 49 项。

# IM MONSTER · 当前 main

三 Boss 1.0.10 开发交接：[下载完整 Unity 源工程](1.0.10-Source/README.md)。

**2026-11-06：main 已统一 1.0.8 的整套剑盾战斗操作与界面。** 保留原剧情、三水晶斗场、锁链与分类音效。原 1.0.8 归档保持不变。

## 获取与试玩

```bash
git clone --branch main https://github.com/yao8324/project123.git
cd project123
git lfs install
git lfs pull origin main
```

已有仓库先保存本地工作，再切换 main，执行 `git pull --ff-only origin main` 和 `git lfs pull origin main`。

Unity Hub 添加仓库内的 **`1.0.6/`**，使用 **Unity 6000.3.24f1**。目录名沿用历史路径，新战斗已接入其中。等待导入完成，打开 `Assets/Scenes/IMMonster_FullDelivery.unity` 进入 Play Mode，选择剧情探索或 Boss 斗场；直接战斗场景为 `SealedDuelArena_Showcase.unity`。

| 操作 | 输入 |
| --- | --- |
| 移动 / 环视 / 跳跃 / 蹲下 | WASD / 鼠标 / Space / C |
| 剑术三段连斩 | 左键，可按住 |
| 举盾、弹反、吞印 | 右键 |
| 破誓重斩 / 缄眼盾击 / 踏影突刺 / 回旋封印 | 1 / 2 / 3 / 4 |
| 突进 / 装备页 / 暂停 | Shift / I / Esc |

攻击、防御和突进共用体力；I 装备页暂停战斗。水晶需先断链再碎晶，全碎打断供能。目前可进入的战斗仍为典狱长；保留的圣骑士公共代码依赖不表示增加了新 Boss 入口。

## 本次交付

- [工程说明](1.0.6/README.md)
- [操作、整合范围、团队拉取、构建和验证步骤](1.0.6/Docs/CombatUnification20261106/README.md)
- [验收摘要：84 项战斗、171 项剧情、13 项独立包检查通过](1.0.6/Docs/CombatUnification20261106/delivery-validation.json)
- [修改脚本清单](1.0.6/Docs/CombatUnification20261106/changed-scripts.json)

**本次推送包含源码、资源、场景和验收文档。** 新 Windows 包已在本机构建，位于 `1.0.6/Builds/MainCombat108_20261106/`，该目录被 Git 忽略。队友请按文档从源码构建。原 [2026-11-04 Release](https://github.com/yao8324/project123/releases/tag/full-2026-11-04) 和历史分卷包不包含本次剑盾统一。

已完成自动化检查与部分实际窗口画面检查；真人手感平衡、目标设备帧率和课程资料导入业务闭环不属于本次验收范围。

## 历史基线记录

<details>
<summary>展开原 main 第一版说明（旧操作和测试数字仅对应历史版本）</summary>

# IM MONSTER · main 第一版

本分支新增2026-11-04剧情交互与声音反馈：常驻准心、可用状态、分类音效和动态环境声。运行 `1.0.6/Assets/Scenes/IMMonsterContest20261107.unity`，详见[反馈改进与验证](1.0.6/Docs/Feedback20261104/README.md)。以下v0.1.0团队基线记录保留其历史状态。

团队整合版本：**v0.1.0**，2026-10-29。此次由管理者明确要求将当前程序、场景与剧情资料纳入main，作为后续共同开发基线。

## 打开工程

```bash
git lfs install
git clone https://github.com/yao8324/project123.git
cd project123
git lfs pull
```

在Unity Hub添加仓库内的 **`1.0.6/`**，使用 **Unity 6000.3.25f1**。项目采用 **URP 17.3.0**，等待Packages解析和资源导入完成。

打开 `Assets/Scenes/MilanLibrary_Magic_V6.unity`，进入Play Mode。图书馆为现有漫游/交互原型；Esc菜单中的“深入探索”进入现有Boss技术演示，使用本次接入的圆形厅。该入口不是已完成的新剧情开场。

团队整合版本v0.1.0与程序原有目录名1.0.6分别表示团队基线与历史工程目录，本次保留原目录以避免资源路径变更。GitHub自动生成的Source ZIP不保证含Git LFS实体；优先使用上述克隆方式。

## 当前包含

- 完整程序工程、现有图书馆与UI、第一人称操作、书籍预览、自动门、按键换绑及Boss技能。
- 圆形封印厅美术已装配到运行中的BossArena；替换旧Architecture，保留Boss、出生点和技能引用，停用原8个点光并保留新厅6盏点光。
- 场景制作源保留在 `ArtStudies/SealChamberSample/`；它是独立制作/审阅工程，实际游戏从`1.0.6/`运行。
- 故事框架v0.2、后续第一人称反转的制作约束、三人的当前任务及历史提交说明。

## 本周任务

周期仍为2026-10-28至11-03，**11月3日20:00（北京时间）**交付。任务已派发，不重新编号或重复派单。

| 成员 | 本周重点 | 任务入口 |
| --- | --- | --- |
| 程序 | 接入和往返、暂停/遮挡修复、最小剧情流程、候选运行包 | [程序任务](团队任务/程序/当前任务.md) |
| 场景 | 出入口、维护节点、墙裙碰撞、灯光及伏笔道具 | [场景任务](团队任务/场景/当前任务.md) |
| 剧情 | 分场脚本、三份档案、事件字幕表、反转分镜 | [剧情任务](团队任务/剧情/当前任务.md) |

图书馆计划承载“记忆档案馆”，圆厅计划承载“下层封印维护厅”。**工作→受袭→匿名睁眼→维护→返回**是本周要制作的候选流程，目前尚未实现。既有Boss战保留为非剧情技术资源，不代表典狱长刚救人就与主角决战。

## 验证与已知问题

本次实际运行结果见 [v0.1.0发布说明](发布记录/v0.1.0/发布说明.md) 与 [运行验收记录](1.0.6/Docs/MainV1/README.md)。该版本发布源码；未随版本提供独立运行包，未完成目标设备性能和完整真人试玩验收。

现有空中暂停下落、隔墙吞印、近墙发射越墙、墙裙碰撞不包络及旧UI身份泄露问题保留在[已知问题](发布记录/v0.1.0/已知问题.md)，由本周任务处理。原36项检查通过不能覆盖这些已确认缺陷。

协作入口：[任务总览](团队任务/README.md) · [本周总计划](团队任务/周计划/20261028/本周总计划.md) · [简单协作说明](协作说明.md)。个人分支以本版main为共同起点，历史分支`lixiang`保持归档。

</details>

</details>
