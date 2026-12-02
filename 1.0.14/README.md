# 裂隙守望 / Riftwatch 1.0.14

2026 年 12 月 2 日 · 剧情与界面试玩修订版，上一版为 1.0.13。使用 GitHub `main` 的 1.0.12 完整源码和本版更新文件还原工程。

## 本版改动

- 三场 Boss 战新增左上角「跳过」。战斗中按 F6 可直接跳过，或按 Esc 暂停后点击。战败后也可点击。正常获胜和跳过都会播放各自的落败演出，再进入战后剧情。
- 修复领队在档案台和中继旁出场，馆员先通过传声印回讯，最后在核心登记台现身。回讯、开书库门和归还旧巡检簿用可前后翻页的大图漫画呈现。
- 菜单沿用大号书封，任务和对话使用中号，按键提示与按钮使用小号。三种框均采用暗金细边，并提供 [Unity 预制件](Overlay/Assets/Prefabs/BookPanels)。

[实机预览](Preview) · [NPC 概念图和 Blender 源模型](Overlay/Docs/RiftwatchNPCConcept)

## 还原完整 Unity 工程

安装 Git、Git LFS 和 Python 3.8 或更新版本，在 PowerShell 运行：

```powershell
git -c filter.lfs.smudge= -c filter.lfs.process= -c filter.lfs.required=false clone --single-branch --branch program https://github.com/yao8324/project123.git
cd project123
python 1.0.14/restore_source.py --output ../Riftwatch-1.0.14
```

脚本从 [1.0.12 源码交接包](https://github.com/yao8324/project123/tree/c20761dffb583f796b6313719faaa8fc0fabe7eb/1.0.12-Source) 取三个分卷，应用本版更新并校验 9,576 个文件。若已有本地完整工程，可加 `--base-project <工程目录>`。已有分卷或合并的 ZIP 时，也可分别指定 `--parts-dir` 或 `--base-zip`。

用 Unity Hub 添加还原目录，选择 **Unity 6000.3.24f1**，打开 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity`，点击 Play，再点「开始故事」。本次 GitHub 交付为 Unity 源码和还原脚本。

## 验证

Unity 编译成功，三关 Play Mode 自动回归通过 384 项，覆盖正常战斗、三场战斗跳过、NPC 登场、大图漫画翻页、战后修复与最终报告。还原后可从书页进入第一章练习，按 F6 看落败演出，或从「开始故事」体验完整剧情。 [验收记录](Acceptance.txt)
