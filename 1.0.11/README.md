# 裂隙守望 / Riftwatch 1.0.11

2026-11-30 发布到 `program`。这是基于 1.0.10 的剧情试玩修订版。

- 主线从序章、大厅调查和维护手册开始，经三章镇守与战后修复，抵达终幕与修复报告。
- 放大石封，在地窟加入低位斜拍、裂缝近景、碎石和侧面全景。剧情、档案、暂停及结算等界面采用暗金书封风格。
- 将开场出生点移到大厅通道，修正维护手册的交互。战斗中补充扣血、来袭方向、格挡与命中反馈。

## 还原完整 Unity 工程

本版复用 [1.0.10 的三个 Git LFS 源码分卷](https://github.com/yao8324/project123/tree/7cb5d4a0d7e6e5305795dbd9d39528232258b292/1.0.10-Source)。还原脚本校验基础源码的 SHA-256，再应用 [1.0.11 更新文件](Overlay)。

安装 Git、Git LFS 和 Python 3.8 或更新版本，在 PowerShell 运行：

```powershell
git -c filter.lfs.smudge= -c filter.lfs.process= -c filter.lfs.required=false clone --single-branch --branch program https://github.com/yao8324/project123.git
cd project123
python 1.0.11/restore_source.py --output ../Riftwatch-1.0.11
```

如果手边已有上游分卷，可带 `--parts-dir` 指定分卷目录。若已合并，可传 `--base-zip` 指定 ZIP。用 Unity Hub 打开还原的目录，选择 **Unity 6000.3.25f1**，打开 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity`，进入 Play 后点「开始故事」。

Windows 试玩包已在发布机本地构建并验证。需要在其他电脑生成试玩包时，可以使用还原工程内的 `-executeMethod ArcaneArchive.Visuals.Editor.RiftwatchPlaytestBuild.Run` 构建入口。详细流程和操作见[工程说明](Overlay/README.md)。

## 验证

自动验收通过 313 项，覆盖开场出生、档案台交互、章节衔接、结局及战斗反馈。Windows 构建完成，构建报告记录 0 个错误、2 个警告。[验收记录与构建摘要](Overlay/Docs/Riftwatch1.0.11)
