# 云端记忆图书馆 · 双世界融合 Runbook

本文件说明如何打开、体验、验证、构建与清理本项目。历史事实记录见 `Progress.md`，逐条验证结论见 `Verification.md`。

## 1. 环境

- Unity 版本：6000.3.25f1（URP 17.3.0、Input System、uGUI、TextMeshPro）。
- 工程目录：`E:\unity_project\CloudMemoryLibrary`（唯一目标工程；不要使用旧归档 `E:\unity_project\My project`）。
- 启用场景（`ProjectSettings/EditorBuildSettings.asset`，共 5 个，顺序固定）：
  1. `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`（首场景，主菜单）
  2. `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryVisit.unity`（可操作图书馆）
  3. `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryRoom.unity`（主角房间）
  4. `Assets/Scenes/IMMonster_ThreeBoss_Book.unity`（《裂隙守望》战役书）
  5. `Assets/Scenes/SoulbinderComplete.unity`（第一章外部场景）

## 2. 打开与最快看到核心效果

1. 用 Unity 6000.3.25f1 打开工程，打开首场景 `MemoryLibraryMenu`，点击 Play。
2. 主菜单点击 **「开始游戏」**：开场约 51.8s 带配音/音效（可用右上角「跳过 Space」按钮、Space 或 Enter 跳过），随后直接进入主线战役。
3. 进入 `IMMonster_ThreeBoss_Book` 后：读序章 → 继续（或按界面按钮）→ 在大厅正前方档案台按 E 打开档案馆 → 按提示继续阅读维护手册 → 进入第一章。
4. 污染大厅里可随时看到右上角 **污染值**（100 起）与 **记忆背包 [Tab]**：
   - 靠近发光的记忆碎片，准星对准后按 **E** 检视（左键拖动旋转、滚轮缩放、Esc 取消不消失），按 **F** 收进背包；
   - 按 **Tab** 打开背包点击行选中碎片（显示「已选」）；
   - 走到对应书架前按 **E** 净化：黑纹退去、红光熄灭、破损书变满排书、暖灯点亮、金尘飘起，污染值 100 → 97 → 94 → 90（三架）。
5. 主线推进：三章战斗均可按 **F6** 跳过（或正常战斗）→ 战后阅读 → 回到大厅按 E 使用修复中继站 → 污染值依次降至 70 / 40 / 10 → 第三章修复后继续到结局 →「回到书页」触发重生（馆徽纹路熄灭→金色重燃、灰烬逆聚、暗馆变白馆、IRIS 收尾台词）→ 进入明亮图书馆的入馆登记（导入本地文件 / 载入示例馆藏 / 体验扩建 3+1 / IRIS 向导 / 减少动效 / 返回主菜单 / 设置）。
6. 自由体验：主菜单「自由体验」→「辉煌的图书馆」体验导入/示例/检索/阅读/书单；「主角房间」回卧室；也可从主菜单进入污染后的图书馆练习（不写主线污染进度）。

### 污染大厅内键位

| 操作 | 键位 |
| --- | --- |
| 检视记忆碎片 / 净化书架 / 使用档案台·中继站 | E（站点范围内站点优先） |
| 收进记忆背包（检视面板内） | F |
| 记忆背包 | Tab |
| 取消检视 / 关闭面板 / 暂停菜单 | Esc |
| 跳过当前战斗 | F6（战斗界面左上角有提示） |
| 跳过开场 / 重生 | 右上角「跳过 Space」按钮，或 Space / Enter |

### 可直接编辑的配置

- `Assets/CloudMemoryLibrary/Resources/WorldMerge/purify.json`：碎片/书架位置、名称、一行记忆、对应关系、交互距离/角度、污染节点目标值（默认 side1=97…finalSeal=0）。缺失或解析失败时回落到 `WorldMergePurifyConfig.Defaults()`。
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/opening.json`：开场/重生时间轴、字幕与语音键。
- `Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/*.wav`：全部语音与音效（31 个）。

### 进度存档与重置

- 净化/背包进度：`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Riftwatch\WorldMerge\purify-progress.json`（与读者馆藏/其他存档隔离）。
- 想从 100 重新体验：把该文件改名为 `purify-progress.json.bak`（或改回 `{"shelvesPurified":[],"shardCollected":[],"shardUsed":[],"selected":-1}`）。不要删除读者自己的馆藏/存档。
- 净化进度不会重置或清空读者的真实馆藏；入馆登记与入馆流程也不会自动弹出系统文件选择器。

## 3. 自动化验证（编辑器 Play 模式）

以下脚本均在 `Assets/Scripts/Visuals/Editor/`，经 Unity 的 `-executeMethod` 或 MCP `execute_code` 反射调用。`*Acceptance` 默认会调用 `EditorApplication.Exit`（只应在独立批处理里直接 `Run()`）；在已被用户打开的编辑器里调试时，先经反射把 `KeepEditorOpen` 置 true 再调用 `Run()`（`MemoryLibraryAcceptance`、`ThreeBossCampaignAcceptance` 均支持）。

| 脚本 | 入口 | 输出 |
| --- | --- | --- |
| `MemoryLibraryAcceptance` | `Run()` | `Logs/MemoryLibraryAcceptance/Results.txt`（末行 `RESULT PASS/FAIL`） |
| `ThreeBossCampaignAcceptance` | `Run()` | `Logs/RiftwatchAcceptance/Acceptance.txt` |
| `WorldMergeMainlineProbe` | `Run()`（自动重置本功能净化存档并备份） | `Logs/WorldMerge/mainline/mainline_log.txt` + 截图 |
| `WorldMergeAudioProbe` | `Run()`（`SpaceSkipCheck=true` 时只测 Space 跳过，日志 `skip_space_log.txt`） | `Logs/WorldMerge/opening/debug/audio_log.txt` |

调用示例（PowerShell，在 Unity 编辑器未打开或独立批处理时运行编辑器）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" -batchmode -quit -projectPath "E:\unity_project\CloudMemoryLibrary" -executeMethod ArcaneArchive.Visuals.Editor.MemoryLibraryAcceptance.Run -logFile "E:\unity_project\CloudMemoryLibrary\Logs\WorldMerge\acceptance_batch.log"
```

> 注意：`ArchiveWindowsBuild.Run` 与任何调用 `EditorApplication.Exit` 的脚本**不要**在用户打开的编辑器里运行（会直接关闭编辑器）。

## 4. 构建 Windows x64

- 入口：`ArcaneArchive.Visuals.Editor.WorldMergeBuild.Build`（不调用 `EditorApplication.Exit`；既可在已打开的编辑器用 MCP `execute_code` 反射调用，也可批处理 `-executeMethod`）。
- 行为：写入 `Builds/WorldMerge/win64-<时间戳>/`（已存在则追加 `-2` 等后缀，绝不覆盖既有目录），可执行文件 `CloudMemoryLibrary.exe`；把结果、场景顺序、耗时写入 `Logs/WorldMerge/build/build_log.txt` 并追加到 `build_history.txt`。
- 本次产物：`Builds/WorldMerge/win64-20261217-224552/`。构建耗时约 6 分 11 秒（编辑器主线程阻塞，MCP 调用可能先超时，轮询 `Logs/WorldMerge/build/build_log.txt` 即可）。
- 独立启动核查（窗口化并记录日志，核查后只结束自己启动的进程）：

```powershell
$exe = "E:\unity_project\CloudMemoryLibrary\Builds\WorldMerge\win64-20261217-224552\CloudMemoryLibrary.exe"
$p = Start-Process -FilePath $exe -ArgumentList "-screen-fullscreen","0","-screen-width","1280","-screen-height","720","-logFile","E:\unity_project\CloudMemoryLibrary\Logs\WorldMerge\build\player_smoke.log" -PassThru
Start-Sleep -Seconds 22
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }
```

## 5. 证据与日志索引

- `Logs/WorldMerge/opening/`：开场分镜 `debug/t*.jpg` + `sheet.jpg`、真实播放音频采样 `debug/audio_log.txt`、`skip_log.txt`、`flow_log.txt`、`english/`、`reduced_motion/`、`debug/skip_space_log.txt`。
- `Logs/WorldMerge/rebirth/`：重生分镜 `r*.jpg`、`audio_log.txt`。
- `Logs/WorldMerge/purify/`：Phase 3/4 实测截图 `p3d_*`/`p3c_*`/`p3c2_*`/`rd_*`、日志 `stageB_log.txt`/`stageC2_log.txt`/`stageD_log.txt`/`node_test_log.txt`。
- `Logs/WorldMerge/mainline/`：全主线端到端 `mainline_log.txt`、`m0_menu.jpg`–`m25_recovered_menu.jpg`、`save_before_probe.json`。
- `Logs/WorldMerge/build/`：`build_log.txt`、`build_history.txt`、`player_smoke.log`、`smoke_screen.jpg`。
- `Logs/WorldMerge/acceptance_results_phase5.txt`、`threeboss_acceptance_after.txt`。

## 6. 已知限制

- 无法在本机做真人试听/真实鼠标拖拽/真实系统文件选择器交互：分别用运行中 AudioSource 采样 + WAV 离线分析、直接改写检视参数、既有导入回调等价路径替代（详见 `Verification.md` 的「未验证」项）。
- 构建包的运行核查只覆盖启动到主菜单；完整交互在编辑器 Play 模式用同一套脚本验证。
