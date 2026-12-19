# 接力复测说明 · The Sixth Chime

源代码基于组员的 `a5d1289` 。使用 Unity 6000.3.25f1 打开本仓库。运行前执行 `git lfs pull`。本次修改集中在馆藏地址、主线存档、漫画暂停与画面、白馆修复报告及导入反馈。证据见同目录 `Progress.md` 和 `Evidence/`。

## 开发端自动复测

从 Unity 项目根目录执行，每次使用新测试 case，以免覆盖原结果。

```sh
python3 Tools/TheSixthChime/prepare_test_profile.py stability-20261219-retest catalogue
# 设置 SIXTH_CHIME_TEST_ROOT 为上述命令打印的绝对路径
# 使用 Unity -batchmode -quit -projectPath <project> -executeMethod
# ArcaneArchive.Visuals.Editor.ArchivePlacementVerification.Run
```

- 同样的隔离 profile 流程可运行 `ArcaneArchive.Visuals.Editor.SixthChimeSlotVerification.Run`（另建 case）。
- 在非 batch 的 Unity 编辑器以 `CHIME_ENGLISH=1` 启动 `ArcaneArchive.Visuals.Editor.WorldMergeMainlineProbe.Run`。该测试使用可观察的主线互动和 F6；它不能替代正常战斗通关。
- 白馆数据复测使用新的隔离 profile，并复制上一步已经完成的 synthetic Stories 目录至该 profile，然后执行 `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.RunVisitorData`。文件导入使用模拟选择列表与实际场景互动。
- 首馆真实碎片检查与书架路线可用 `ArcaneArchive.Visuals.Editor.SixthChimeSampleProbe.Run`。

## Windows 人工交接清单

- 原生启动、全屏/分辨率、菜单和英文/中文旁白试听。
- 从全新档进行完整盲测，三场普通战斗不使用 F6；包括失败重试、暂停、技能、控制台和各次中继。
- 检查三书架近距离与远距离导引、碰撞、白馆楼梯/通道、个人书架。
- 实际从本机文件选择器导入混合格式；追加到第 4 与第 11 本 TXT，核对原地址不变；退出重进复查。
- 读取封印修复报告，验证英文和中文，最终尾声近景、音频和手工截图。

交接包 `TheSixthChime_Stability_Windows_x64_WIP_20261219.zip` 包含完整 `win64-20261219-223702` 目录；解压后启动 `TheSixthChime.exe`。日志和 SHA-256 见 Evidence/windows-build.txt。
