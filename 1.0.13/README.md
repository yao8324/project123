# 裂隙守望 / Riftwatch 1.0.13

2026 年 12 月 2 日 · 馆藏技能修复版，基于 GitHub `main` 的 1.0.12 源码。

进入馆藏探索后，普通攻击、格挡、四个技能和战斗突进会停用。跑步、记忆上传、书架封藏、检索和阅读仍可使用。退出第一关后进入馆藏，以及第一章胜利后的剧情封藏，都采用这一规则。

## 还原 Unity 工程

`program` 发布本版文件和还原脚本，复用 [1.0.12 的三个完整源码分卷](https://github.com/yao8324/project123/tree/c20761dffb583f796b6313719faaa8fc0fabe7eb/1.0.12-Source)。还原时会校验全部 9,486 个源码文件。此版提供 Unity 源码交付。

安装 Git、Git LFS 和 Python 3.8 或更新版本，在 PowerShell 运行：

```powershell
git -c filter.lfs.smudge= -c filter.lfs.process= -c filter.lfs.required=false clone --single-branch --branch program https://github.com/yao8324/project123.git
cd project123
python 1.0.13/restore_source.py --output ../Riftwatch-1.0.13
```

已有还原后的 1.0.12 工程时，可加 `--base-project <工程目录>` 复用本地源码。已有三个分卷或合并后的 ZIP 时，可分别使用 `--parts-dir <分卷目录>` 或 `--base-zip <ZIP 文件>`。

用 Unity Hub 打开还原目录，选择 **Unity 6000.3.24f1**，打开 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity` 并进入 Play。

## 复验

在书页选择第一章练习，战败后退出到书页，再点「记忆上传阵」。验证左键、右键和数字键 1–4 不会触发攻击、格挡或技能，Shift 可随移动跑步，E 仍可在魔法阵和书架交互。

本版使用的四份 C# 文件已在 Unity 6000.3.24f1 编译并通过三关自动回归，共 346 项，通过了战败退出后在馆藏按技能键的回归。 [验收记录](Acceptance.txt)

修改文件为 `FirstPersonController.cs`、`PlayerMelee.cs`、`PlayerDash.cs`、`ThreeBossCampaignAcceptance.cs`，以及版本设置和工程说明。 [源码更新](Overlay)
