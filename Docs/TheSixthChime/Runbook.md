# The Sixth Chime · 运行说明

## Unity 项目

- Unity 6000.3.25f1；首次导入请先执行 `git lfs pull`。
- 正常入口 `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`。
- 开始故事建立独立故事档。「继续故事」载入最近安全检查点；通关档可回到辉煌的图书馆。
- 原生用户资料由 `LibraryDataPaths` 和 `LibraryPreferences` 读取和写入。正常启动不设置测试环境变量，旧资料以只读兼容方式访问。

## 独立测试资料

在仓库根运行 `python3 Tools/TheSixthChime/prepare_test_profile.py <round> <case>`，每次选择唯一 `case`。将输出绝对路径作为 Unity 启动进程环境变量 `SIXTH_CHIME_TEST_ROOT`。运行探针前确认该目录具有隔离标记。旧玩家数据不能用于测试。

编辑器探针（逐项运行，使用独立测试资料）：

| 方法 | 测试范围 |
|---|---|
| `ArcaneArchive.Visuals.Editor.SixthChimePhaseZeroVerification.Run` | 旧档迁移读取、偏好及写入路径逻辑 |
| `ArcaneArchive.Visuals.Editor.SixthChimeSlotVerification.Run` | 故事档/练习档隔离与继续 |
| `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.Run` | 合成键鼠，完整开场到第一处实体书架修复 |
| `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.RunMenu` | 合成键鼠，主菜单、英文设置、回忆档案 |
| `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.RunContinue` | 已存在的样板测试槽冷启动继续 |
| `ArcaneArchive.Visuals.Editor.WorldMergeMainlineProbe.Run` | F6 快速集成，使用定位夹具及 UI 回调，不作为普通战斗验收 |
| `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.RunCoreTrace` | 独立终幕界面夹具，合成指针与键盘 |
| `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.RunVisitor` | 已完成的测试槽进入白馆、3+1、实体取书、书单 |

## Windows x64 构建

安装 Unity Windows Build Support，运行静态编辑器入口 `ArcaneArchive.Visuals.Editor.WorldMergeBuild.Build`。每次使用新的 `Builds/TheSixthChime/win64-YYYYMMDD-HHMMSS/`，检查其中 `build_log.txt` 的 `result`、`totalErrors`、`totalWarnings`。保留整个输出目录，Windows 启动 `TheSixthChime.exe`。

*正式验收仍需 Windows 环境实际启动。* 编辑器画面、合成输入测试、构建产物及 Windows 实机运行是不同证据。完整项目的阶段性验证见 [36 项验收表](Verification.md)。

本轮已生成包 `TheSixthChime_Windows_x64_WIP_20261218.zip`，完整 Windows x64 目录可解压启动。构建日志及 SHA-256 见 [Windows 构建证据](Evidence/phase-5-windows-build.txt)。
