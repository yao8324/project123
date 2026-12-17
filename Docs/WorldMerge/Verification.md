# 云端记忆图书馆 · 双世界融合 Verification

- 结论取值仅限：**通过 / 失败 / 未验证**。
- 环境：Unity 6000.3.25f1，Windows 11，编辑器 Play 模式（真实虚拟键盘设备 `QueueStateEvent` + UI Button `onClick` 驱动）与 Windows x64 构建包独立启动。
- 证据路径均相对于工程根目录 `E:\unity_project\CloudMemoryLibrary`。
- 编译/Console：全部新增与修改脚本编译通过；每次改动后读取 Unity Console 均为 0 Error（仅保留项目原有的无关 warning）。

## 1. 构建、回归与端到端汇总

| 编号 | 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- | --- |
| B-01 | Windows x64 构建 | 新建子目录、构建成功、5 个启用场景顺序正确 | `win64-20261217-224552`，`result=Succeeded`，0 errors / 5 warnings，6 分 11 秒，1.4GB，场景 Menu→Visit→Room→ThreeBoss_Book→SoulbinderComplete | 通过 | `Logs/WorldMerge/build/build_log.txt`、`Builds/WorldMerge/win64-20261217-224552/` |
| B-02 | 构建包独立启动 | 主菜单出现、进程存活、日志无异常 | 窗口化 1280×720 启动 22s 存活（pid 30840），截图显示「云端记忆图书馆 / 开始游戏 / 自由体验 / 设置」，`player_smoke.log` 无 Error/Exception | 通过 | `Logs/WorldMerge/build/smoke_screen.jpg`、`player_smoke.log` |
| R-01 | MemoryLibraryAcceptance 回归 | 原断言逐项通过、无 Error | 58 PASS / 0 FAIL / `RESULT PASS` | 通过 | `Logs/MemoryLibraryAcceptance/Results.txt`、`Logs/WorldMerge/acceptance_results_phase5.txt` |
| R-02 | ThreeBossCampaignAcceptance 回归 | 原战役逻辑不回退 | 384 PASS / `Failure: none`；非主线练习/自由体验期间 `purify-progress.json` 未被改动 | 通过 | `Logs/RiftwatchAcceptance/Acceptance.txt`、`Logs/WorldMerge/threeboss_acceptance_after.txt` |
| E-01 | 主线端到端探针（干净存档） | 开始游戏→开场→三章→三修复→结局→重生→明亮图书馆，污染 100→70→40→10→0 | 16 项 PASS 检查 + 全流程事件日志，`RESULT PASS` | 通过 | `Logs/WorldMerge/mainline/mainline_log.txt`、`m0_menu.jpg`–`m25_recovered_menu.jpg` |

## 2. Phase 0 基线与 Phase 1 统一主线

| 编号 | 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- | --- |
| P0-01 | 5 个启用场景、首场景为主菜单 | 不改动工程结构、不重置 | `EditorBuildSettings.asset` 保持 5 启用场景，首场景 `MemoryLibraryMenu` | 通过 | `ProjectSettings/EditorBuildSettings.asset`、`Progress.md` Phase 0 |
| P0-02 | 既有功能基线（导入/书架/阅读/检索/引导/书单/章节/跳过/重试/报告/房间） | 全部保留 | R-01 58 项、R-02 384 项回归通过 | 通过 | 同 R-01/R-02 |
| P1-01 | 主菜单品牌与主按钮 | 显示「云端记忆图书馆」，主按钮「开始游戏」，次级「自由体验」、设置 | 构建包截图与探针菜单检查一致 | 通过 | `Logs/WorldMerge/build/smoke_screen.jpg`、`mainline_log.txt` |
| P1-02 | 「开始游戏」一次点击进入开场并接入主线 | 播放开场后直接进入原战役序章，不闪旧封面 | 进入 `IMMonster_ThreeBoss_Book`，`MainLineRun=True Sequential=True ChapterIndex=0 ShowingStory=True`，`story=序章 · 封印破裂` | 通过 | `Logs/WorldMerge/mainline/mainline_log.txt` |
| P1-03 | 自由体验入口保留 | 「辉煌的图书馆」「主角房间」「污染后的图书馆（练习）」可用且不写主线 | R-01 覆盖辉煌/房间；R-02 覆盖练习不写主线 | 通过 | `acceptance_results_phase5.txt`、`threeboss_acceptance_after.txt` |

## 3. Phase 2 开场与重生演出

| 编号 | 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- | --- |
| P2-01 | 开场分镜 51.8s | 虚空→全息屏→对白→猩红警告→故障→黑场→粒子汇聚白馆→扭曲→稳定污染大厅→标题→交接 | 25 个时间点截图与状态采样一致；自然播放 53.13s 交接 | 通过 | `Logs/WorldMerge/opening/debug/sheet.jpg`、`t*.jpg`、`debug/audio_log.txt` |
| P2-02 | 带声音完整开场 | 配音/音效随分镜触发、无叠加 | 实时采样（每 0.25s）：`sfx_boot_hum`→`sfx_screen_open`→`voice_zh_01..07`→`sfx_alarm`→`voice_zh_07` 故障段+`glitch_burst`→`sfx_twist_tone`→`sfx_dark_ambience` | 通过 | `Logs/WorldMerge/opening/debug/audio_log.txt` |
| P2-03 | 音频文件非静音 | WAV 时长/峰值合理 | 31 个 WAV：44.1kHz 单声道，时长 0.07–10.0s，峰值 0.40–0.84 | 通过 | 下表 3.1 与 `Tools/WorldMerge/` |
| P2-04 | 跳过按钮 | 点击/连点/重复触发只进入一次，无报错 | 4 次触发仅进入一次，无 Error | 通过 | `Logs/WorldMerge/opening/skip_log.txt` |
| P2-05 | Space 键跳过 | 开场中按 Space 跳过 | `skip_space_log.txt`：`directorGone=True`，`RESULT PASS` | 通过 | `Logs/WorldMerge/opening/debug/skip_space_log.txt` |
| P2-06 | Enter 键跳过 | 开场中按 Enter 跳过 | 未单独用键盘事件验证（与 Space 同一判断分支，代码已审阅） | 未验证 | `WorldMergeDirector.cs` Update |
| P2-07 | 减少动效 | 无抖动/碎屏收拢、扭曲≤0.08、温和 glimpse | `reduced_motion/*.jpg`：稳态全息屏、仅 glimpse→交叉淡入暗馆 | 通过 | `Logs/WorldMerge/opening/reduced_motion/` |
| P2-08 | 英文界面开场 | 全息屏/字幕/警告/标题/按钮均为英文 | `english/*.jpg` 6 个时间点均为英文 | 通过 | `Logs/WorldMerge/opening/english/` |
| P2-09 | 重生演出 | 11.9s 灰烬逆聚、裂隙红转金、暗馆→白馆、IRIS 配音与字幕、可跳过、只交接一次 | Phase 2 10 个时间点截图 + `audio_log.txt`；E-01 主线实际触发并自然交接 `MemoryLibraryVisit` | 通过 | `Logs/WorldMerge/rebirth/`、`Logs/WorldMerge/mainline/m21–m24` |
| P2-10 | 全程实时录屏 | 带声音实录文件 | 未生成视频文件（无录屏工具）；以分镜截图 + 运行中 AudioSource 采样 + WAV 离线分析替代 | 未验证 | `Logs/WorldMerge/opening/debug/audio_log.txt`、`rebirth/audio_log.txt` |
| P2-11 | 真实鼠标点击跳过按钮 | 人工鼠标点击 | 使用 UGUI Button `onClick` 等价路径 | 未验证 | — |

### 3.1 WAV 离线核查表（`Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/`）

| 文件 | 时长(s) | 峰值 | 文件 | 时长(s) | 峰值 |
| --- | --- | --- | --- | --- | --- |
| sfx_alarm | 4.80 | 0.50 | voice_en_01 | 2.51 | 0.84 |
| sfx_beep | 0.77 | 0.50 | voice_en_02 | 1.82 | 0.84 |
| sfx_boot_hum | 4.20 | 0.62 | voice_en_03 | 4.45 | 0.84 |
| sfx_crack_low | 4.80 | 0.70 | voice_en_04 | 2.16 | 0.84 |
| sfx_dark_ambience | 8.00 | 0.55 | voice_en_05 | 2.83 | 0.84 |
| sfx_glitch_burst | 0.55 | 0.62 | voice_en_06 | 2.60 | 0.84 |
| sfx_iris_noise | 6.00 | 0.50 | voice_en_07 | 3.47 | 0.84 |
| sfx_pageflip | 0.30 | 0.45 | voice_en_07_glitch | 3.36 | 0.84 |
| sfx_rebirth_sweep | 10.00 | 0.70 | voice_en_08 | 6.13 | 0.84 |
| sfx_reform_pad | 7.00 | 0.62 | voice_zh_01 | 2.55 | 0.84 |
| sfx_screen_open | 2.20 | 0.55 | voice_zh_02 | 2.22 | 0.84 |
| sfx_twist_tone | 7.60 | 0.50 | voice_zh_03 | 5.02 | 0.84 |
| sfx_ui_click | 0.07 | 0.40 | voice_zh_04 | 2.89 | 0.84 |
| | | | voice_zh_05 | 3.43 | 0.84 |
| | | | voice_zh_06 | 2.67 | 0.84 |
| | | | voice_zh_07 | 3.66 | 0.84 |
| | | | voice_zh_07_glitch | 3.36 | 0.84 |
| | | | voice_zh_08 | 7.60 | 0.84 |

所有文件 44.1kHz、单声道、16-bit PCM。

## 4. Phase 3 可交互净化示例

| 编号 | 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- | --- |
| P3-01 | 三个独立 3D 记忆碎片（独立轮廓+符文）生成于过道侧、不挡档案台 | 污染大厅进入后可见、位于第一场战斗前必经路线附近 | 3 个晶体+描边+符环悬浮于两侧过道，HUD 污染 100/背包 ×0 | 通过 | `purify/p3d_prompt_shard.jpg`、`stageB_log.txt` |
| P3-02 | 准星+近距离+无遮挡提示 | 对准并靠近时显示「[E] 检视记忆碎片 · 名称」 | 显示白色高亮符环与提示；`ClearSight` 用 RaycastAll 忽略玩家自身碰撞体 | 通过 | `purify/p3d_prompt_shard.jpg`、`p3c2_prompt_paperbridge.jpg` |
| P3-03 | E 检视 UI：拖动旋转、滚轮缩放、正背面 | 独立检视渲染，名称+一行记忆+操作提示+按钮 | 正面/背面/放大/缩小截图，`inspectYaw/Pitch/Zoom` 变化 | 通过 | `purify/p3d_inspect_front/back/zoom_in/zoom_out.jpg`、`p3c2_inspect_paperbridge.jpg` |
| P3-04 | 取消检视物体不消失 | Esc 关闭后碎片仍在、未收集 | `collected=0`，世界碎片 active，`BlocksGameMenu=false` | 通过 | `purify/p3d_after_cancel.jpg`、`stageB_log.txt` |
| P3-05 | 收进记忆背包 | F 后物体消失、背包图标/名称/数量/已选状态正确；关闭再开仍在 | ×1 计数、行选中高亮「已选」、重开保留；重启 Play 后仍持久 | 通过 | `purify/p3d_after_collect/backpack_one/backpack_selected/backpack_reopen/backpack_persisted.jpg`、`stageC2_log.txt` |
| P3-06 | 不与书单 B/战斗键位冲突 | Tab 背包、E 交互、Esc 均不误触暂停菜单/战斗 | RecoveryMenu 在 `BlocksGameMenu` 时跳过暂停输入；书单与键位未改 | 通过 | `stageB_log.txt`、`stageC2_log.txt` |
| P3-07 | 靠近对应书架选中后 E 净化 | 黑纹退去/红光熄灭/灰烬变金尘/破损书修复+暖灯，至少两种持久可见 | 同机位前/中/后：暗化去饱和+红脉络+破损书+红灯→暖木+满排书+暖灯+金尘，2.6s 后仍保持 | 通过 | `purify/p3d_shelf_before/mid/after.jpg`、`p3c_bridge_before/mid/after.jpg`、`p3c_dawn_before/after.jpg`、`p3c2_all_restored_hall.jpg` |
| P3-08 | 仅成功后消耗、异常不扣不重复 | 未收集/选错/已净化/未选中均不消耗 | 未收集与不匹配显示缺少/不匹配提示，污染值/已选/库存不变；重复净化返回 false、污染值不再降；未选中不清耗 | 通过 | `purify/p3d_prompt_mismatch.jpg`、`p3d_purify_mismatch.jpg`、`p3c2_sel_mismatch_prompt/toast.jpg`、`stageC2_log.txt`、`node_test_log.txt` |
| P3-09 | 主线不因漏捡卡住 | 漏捡仅提示寻找碎片，不阻挡主线 | 提示文案引导寻找；未收集不阻断任何主线流程 | 通过 | `stageC2_log.txt`、主线 E-01 |
| P3-10 | 数据可编辑配置 | `purify.json` 控制位置/名称/记忆/阈值，缺失回落默认 | 配置加载与 `WorldMergePurifyConfig.Defaults()` 同步 | 通过 | `Resources/WorldMerge/purify.json`、`WorldMergePurifyConfig.cs` |
| P3-11 | 真实鼠标拖动旋转/滚轮/点击背包行 | 人工真实指针事件 | 用直接改写检视参数与调用行点击回调验证渲染/状态；输入读取代码已审阅 | 未验证 | `Progress.md` Phase 3 未验证项 |
| P3-12 | 英文界面碎片/书架/背包逐屏截图 | 全部英文 | 文案内置英文，未逐屏截图 | 未验证 | `purify.json` 英文名称、`WorldMergePurifyConfig` |
| P3-13 | 选错不匹配分支的游戏内实机触发 | 游戏内先选 A 再对准需要 B 的书架 | Phase 3 当时以提示/toast 截图覆盖了「未收集/已收集未选」分支；「选了 A 瞄准需要 B」分支主要经逻辑审阅与 `stageC2` 记录 | 未验证 | `purify/p3c2_sel_mismatch_prompt.jpg`、`stageC2_log.txt` |

## 5. Phase 4 污染进度与结局呼应

| 编号 | 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- | --- |
| P4-01 | 节点式污染初始与支线 | 初始 100；三架净化分别至多 97/94/90（第三架 sideAll=90） | 干净存档 100→97→94→90；游戏内 HUD 同值 | 通过 | `purify/node_test_log.txt`、`stageB_log.txt`、`stageC2_log.txt` |
| P4-02 | 防重复累减/幂等/重载一致 | 重复调用 false 且数值不变；磁盘重载一致 | `MarkRepair`/`MarkFinalSeal`/`Collect`/`Purify` 重复均 false；重载后 `pollution=0 purified=3` 一致 | 通过 | `purify/node_test_log.txt` |
| P4-03 | 三次战后修复降至最多 70/40/10、最终封印 0 | 主线各章修复后 70/40/10；结局后 0 | E-01 实测：repair1 100→70，repair2 70→40，repair3 40→10，finalSeal 10→0 | 通过 | `mainline/mainline_log.txt` |
| P4-04 | 独立练习/自由体验不写主线进度 | 非主线不调用 MarkRepair/MarkFinalSeal/重生 | `TryUseFieldStation` 仅 `mainLine` 调用 `MarkRepair`；`CompleteEnding` 仅主线触发；R-02 前后存档未变 | 通过 | `BookCampaign.cs`、`threeboss_acceptance_after.txt` |
| P4-05 | 灰烬/局部灯光/IRIS 杂音随阶段变化且不干扰战斗预警 | 污染下降时密度/透明度/灯光/噪声减弱；剧情/战斗期间隐藏 HUD、杂音淡出、交互禁用 | `UpdateAsh/UpdateGold/UpdateAtmosphere` 随污染插值；`ShowingStory` 1.3s 期间 HUD 隐藏、噪声 0.000、交互禁用，恢复后还原 | 通过 | `stageC2_log.txt` C26–C28、`purify/p3c_after_restore.jpg` |
| P4-06 | 结局呼应同一馆徽纹路熄灭→重新点亮 | `EmblemDarkMaterial` 先熄灭再金色重燃 | DebugSeek 时间采样 + 主线实时截图 `m22_rebirth_reignite` | 通过 | `purify/rd_0_4/1_3_extinguished/3_1_reignite/5_2/7_6/10_2.jpg`、`mainline/m21–m23` |
| P4-07 | 灰烬停止下落逆向汇聚、裂隙红转金、暗厅显露白厅 | 重生中全部发生 | 重生分镜与主线截图（`m23_rebirth_white` 白馆显露） | 通过 | `Logs/WorldMerge/rebirth/r*.jpg`、`mainline/m23_rebirth_white.jpg` |
| P4-08 | IRIS 收尾台词 | 显示「你把光带回来了。这里还有空着的书架……愿意留下一段你世界里的记忆吗？」 | 重生字幕与到达后底部提示均显示该台词（`modal=False`，未自动弹窗/文件选择器） | 通过 | `purify/rd_recovered_prompt.jpg`、`mainline/m24_recovered_prompt.jpg` |
| P4-09 | 重生后原入馆选择且不清空真实馆藏 | 显示导入/示例/扩建 3+1/向导/减少动效/返回/设置；既有馆藏保留 | 按钮齐全；无任何清理/覆盖馆藏逻辑；本机此前无已保存个人馆藏，未创建/清空真实馆藏 | 通过 | `purify/rd_recovered_menu.jpg`、`mainline/m25_recovered_menu.jpg`、`stageD_log.txt` |
| P4-10 | 重生自然结束 11.9s 完整逐秒录屏 | 全时段录像 | 用 DebugSeek 6 点 + 主线实时 3 帧采样覆盖，未逐秒录屏 | 未验证 | `purify/rd_*.jpg`、`mainline/m21–m23` |
| P4-11 | 重生跳过按钮/Space | 中途跳过进入明亮图书馆 | 沿用 Phase 2 同一 `RequestSkip/Handoff`，本次未在重生中重复按键 | 未验证 | `WorldMergeDirector.cs`、`skip_log.txt` |

## 6. Phase 5 回归与端到端细节

| 编号 | 用例 | 预期 | 实际 | 结论 | 证据 |
| --- | --- | --- | --- | --- | --- |
| P5-01 | 本地导入（取消/空文件/成功/TXT+Markdown 原文/不支持格式跳过/部分导入详情） | 提示准确、生成两本书、`Saved/catalogue.json` 落盘 | 全部断言 PASS；`Import details` 列出被拒文件 | 通过 | `acceptance_results_phase5.txt`、`Logs/MemoryLibraryAcceptance/00_Import_Feedback.png` |
| P5-02 | 示例馆藏/重新打开上次馆藏 | 示例全部载入并提示；重开显示「已重新打开 N 本书」 | PASS（示例 33 本：15 txt + 18 md） | 通过 | `acceptance_results_phase5.txt` |
| P5-03 | 检索 F → 输入 Cloudlight 命中 Windows 且高亮、Esc 关闭 | 原语义保持 | PASS | 通过 | `acceptance_results_phase5.txt` |
| P5-04 | 卧室：落地、台灯/屏幕/外壳不重叠、座椅、桌面文件窗口、打开《裂隙守望》、返回房间 | 原语义保持 | PASS（含 `CanReturnToBedroom` 状态清除） | 通过 | `acceptance_results_phase5.txt`、`Logs/MemoryLibraryAcceptance/02_*.png`、`04_Riftwatch_Return.png` |
| P5-05 | 主线修复中继站 E 与净化准星冲突 | 站到中继站前按 E 能修复，不被背后书架抢占 | 修复前：被书架提示「缺少纸桥碎片」抢占；修复后（站点优先让出交互）：三处中继站 E 均成功 | 通过 | `WorldMergePurifier.cs` `UpdatePrompt`、`BookCampaign.FieldStationReachable`、`mainline_log.txt` |
| P5-06 | 真实系统文件选择器 | 用户手动打开对话框选择文件/取消 | 测试走 `ImportCollection` 等价回调与取消路径，未驱动原生 OS 对话框 | 未验证 | `MemoryLibraryAcceptance.cs` |
| P5-07 | 主线中真实行走/战斗（不使用 F6 跳过/传送站位） | 真人式全程 | 使用按钮/键盘/真实 E/F6，但站位用 `TryReturnToSpawn`、档案推进用 `UnlockArchiveWard/AdvanceAfterArchive`，未手打 Boss | 未验证 | `mainline_log.txt` |
| P5-08 | 构建包内完整交互回放 | 构建包内跑完整流程 | 仅验证构建包启动到主菜单；交互在编辑器 Play 模式验证 | 未验证 | `build/player_smoke.log`、`smoke_screen.jpg` |

## 7. 新增资产来源与许可

| 资产 | 位置 | 来源 | 许可/说明 |
| --- | --- | --- | --- |
| 中英文 IRIS 语音（16 条 + 故障版） | `Assets/CloudMemoryLibrary/Resources/WorldMerge/Audio/voice_*.wav` | `Tools/WorldMerge/synth_voice.ps1` 调用 Windows 自带 SAPI 离线语音合成（Microsoft Huihui/Yaoyao 等系统语音）后由 `Tools/WorldMerge/build_audio.py` 做机械音色处理 | 系统自带语音离线生成；无第三方素材/无外部上传；文本见 `Tools/WorldMerge/voice_lines.json` |
| 12 个合成音效 | `.../Audio/sfx_*.wav` | `Tools/WorldMerge/build_audio.py` 纯脚本合成（噪声/正弦/包络） | 自写脚本生成，无第三方许可问题 |
| 开场/重生 shader | `Resources/WorldMerge/{HoloScreen,StageComposite,StageParticle,CorruptedSurface,Emblem}.shader` | 本工程自写 HLSL/ShaderLab | 自研，无外部来源 |
| 净化示例 shader | `Resources/WorldMerge/{MemoryShard,ShardOutline,ShardRune,CorruptedShelf,ShelfLamp}.shader` | 本工程自写 | 自研，无外部来源 |
| 3D 网格（晶体/书架/符环/UI 形状/图标） | 代码生成于 `WorldMergeMesh.cs`、`WorldMergeStage*.cs`、`WorldMergePurifier*.cs` | 程序化网格与程序化纹理 | 自研 |
| 字体 | 运行时 `TMP_FontAsset.CreateFontAsset("Microsoft YaHei", …)` | 系统自带字体 Microsoft YaHei | 使用本机系统字体渲染，不随工程分发字体文件 |
| 配置文件 | `Resources/WorldMerge/opening.json`、`purify.json` | 本工程编写 | 自研 |

未引入任何新插件、付费服务或外部账号；未上传任何文本到外部服务。

## 8. 未验证 / 已知限制汇总

1. 无真人试听与带声音视频实录；音频以 WAV 离线分析 + 运行中 AudioSource 采样日志核查（P2-02/03/10）。
2. Enter 键跳过开场未单独测（与已验证的 Space 共用判断）；重生过程中的跳过未重复按键（P2-06、P4-11）。
3. 真实鼠标拖拽检视/滚轮缩放/点击背包行与按钮用等价回调或参数改写验证（P3-11）；英文碎片界面未逐屏截图（P3-12）；「选错不匹配」游戏内分支主要经逻辑审阅（P3-13）。
4. 原生系统文件选择器未驱动（P5-06）；主线未做真人式完整实时战斗/行走（P5-07）；构建包仅验证启动到主菜单（P5-08）。
5. 自动化探针中开场 Space 首次未触发（随后点击真实「跳过」按钮成功），已用独立 `skip_space_log.txt` 验证 Space 键生效；剧情页在按标签未匹配到可见按钮时直接调用 `BookCampaign.ContinueStory()`（与按钮同一回调）。
