# 《第六声钟响》1.1.3 沉浸式接力进度

- 日期 2026-12-18 22:54（Asia/Shanghai），基线 `a6a50ffa9fac10fe656737a612b33db4809b20a0`；独立接力分支 `sixth-chime-immersion-20261218`。前一轮 `a2ad44d` 已合入 `main`，随后组员提交 1.1.3。基线工作区、暂存区干净，922 个 LFS 文件，`git lfs fsck OK`。
- 交接包六个文件均已解码读取。01、02、03 的 SHA-256 与此前逐行阅读的原件一致；完整阅读新增 04（Markdown、HTML）和 05（283 行）。03 历史参考，执行 05 Phase 0–7。规范只读。
- 1.1.3 新增两个角色模型更新、站点肖像、骷髅魂弹与 Warden/Knight/Soulbinder 动作保留，不回滚。Unity 6000.3.25f1、URP17.3.0、Input System1.20.0，当前工程与新规范路径对应。
- 环境 Mac Apple Silicon，Windows 原生执行、物理输入及实际系统监听无法在本机直接获得。正式验收与编辑器合成输入分列。历史构建和证据保留。

## Phase 0 · 基线（进行中）

01 24项、02 36项和 K01–K07 已逐项建立映射表。新规则明确取消练习、自由体验、选关、接收站旁路，保留当前战斗和演出的真实跳过。

### 真实入口和返回链（a6a50ff 现状）

| 入口 | 当前路径 | 本轮动作 |
|---|---|---|
| 标题/新故事/继续/存档 | MemoryLibraryMenu > MemoryLibraryScreen.Language > StorySlots > WorldMergeDirector / MemoryLibraryFlow | 最初三按钮，之后真实存档；新故事放存档页 |
| 回忆档案、练习、接收站、电脑 | ShowFreeExploreChoices > MemoryLibraryFlow.EnterRiftwatchFromMenu / EnterRiftwatch、MemoryLibraryScreen.Desktop > RecoveryMenu.BuildCampaignBook | 正式路径停用，开发夹具保留 |
| 手册与大厅 | BookCampaign.Show、BeginField、TryUseFieldStation、ContinueStory；点击「先调查大厅」或「前往井底」 | 手册读完返原地、靠近井口 E、直接探索 |
| 探索/检视/背包 | WorldMergePurifier.UpdateWorldInput、FindTargets、OnBackpackRowClicked、TryPurify | 单行目标，Tab查看，自动收包与方向，真实渐变 |
| 暂停/战败/战后 | RecoveryMenu.BuildMenu/BuildCampaignResult；BossFightSkip、SoulbinderLevel.OnGUI；BookCampaign.ReturnToBook；SoulbinderCampaignBridge | 继续／设置／保存标题，战斗可跳过，失败重试；战后留现场 |
| 封藏 | RecoveryMenu.ForbiddenArchive.TryUseMemoryCircle > Upload > ImportArchiveSample > SealCarriedBook | 现场记录 E，持书 E 封藏，恢复持书状态，直接中继 |
| 中继 | BookCampaign.BeginField > TryUseFieldStation > RelayComic | 保留实体站点，指向明确，污染与章分离 |
| 描线与签字 | CoreSealSequence.Open > BookCampaign.CompleteEnding > WorldMergeDirector.PlayRebirth | 三维高潮，签字原子化，重生一次 |
| 白馆/报告/文件选择器 | MemoryLibraryScreen.Start > Desk/Index/Reading/Lounge/Epilogue，VisitorCatalogue；旧报告在污染练习入口 | 白馆主动登记、纸桥与其他馆藏、在台面查报告 |

### 现场测试

- `Logs/TheSixthChime/immersion-20261218-2254/` 为本轮证据目录。已核对 `LibraryDataPaths.RequireIsolatedTestRoot`、偏好、旧探针存储路径；从唯一标记的测试根启动。
- 正在运行 1.1.3 实际基线样板，随后采集战后、中继、终幕及白馆基线。保留现状缺陷截图，不将前一轮证据算本轮通过。
- 04 草图已在本地回环页面实际操作：开始、E 检视、F 收、Tab、选用、E 归还、同机位切白馆。截图 `reference/inspect.png`、`one-shelf.png`、`recovered.png`；网页只有 favicon 404，未改规范或将 HTML 作为 Unity 实现。
- 1.1.3 实机 Game View：`profiles/baseline-sample/first-shelf-sample/runtime.txt` 完整片头到首书架 97，401 张连续帧，合成鼠标键盘 PASS、0 游戏 Error、1 QuickSearch 编辑器 Error。`profiles/baseline-mainline/mainline-probe/mainline_log.txt` F6 + 定位夹具 + UI 回调快速集成 PASS，0 游戏 Error；有三战、登记 10、钟响、签字 0、白馆图。普通战斗未验证。
- `profiles/baseline-storage/phase-zero-result.txt` 13 项隔离/合成兼容检查通过。`immersion-slot-audit.txt` 实际复现 K05：无效 selected ID 与不兼容版本都抛 `InvalidDataException`，健康档和原坏档字节尚存。K06 代码确认恒假；K01 源码事件先于 `BeginPurifyAnimation`，K02 选用不收包；K04 旧练习和书页仍在，K03 错误读档重开逻辑和 K07 暂停/跳过需 Phase1 定点复验。
- 基线摄像机／画质的完整性能统计尚欠；所记录画面为 1249×683 Game View，实际连续帧为采样，不据此推断运行帧率。正式 Windows 实测仍受环境限制。后续各阶段单独记录指标。

## Phase 1 · 主线入口、检查点及输入（开始）

第一项：修复坏档和原子写失败；统一标题入口，保留所有已合入的 1.1.3 人物和敌人优化。旧入口仅在隔离测试中可用。

- 新增 `WellEntrance/SoulConsole/ArchiveCarried/CoreTrace` 检查点，旧枚举值不变。坏档与选档标识异常不影响健康档；原子写失败可恢复，保存退出会阻止假成功。
- `profiles/phase1-slot-regression/immersion-slot-fixed.txt` 新版 12 项实际隔离存储测试 PASS，包括健康档、三类坏档、旧枚举、写失败时旧数据字节一致、持续失败不退出及重试后恢复。
- `profiles/phase1-menu-final/menu-verification/runtime.txt` 实际 Game View 合成鼠标通过中英空档标题、主音量实际监听器数值、语言、按键设置、返回链与无意外存档。前一轮同名减号定位错到灵敏度，已修正探针后重跑。最终 0 游戏 Error、1 Unity QuickSearch 编辑器 Error。保留失败与修复证据。
- F6 仅作用于当前可战斗状态；暂停设置屏蔽 F6，井底胜利需要玩家在控制台确认自己的选择；外环、圣堂胜利自动沿真实剧情继续。保存退出与手册后井口的路径已改，仍以回归证据为准。
- `phase1-soul-pending`、`phase1-soul-chosen` 各实际 Play Mode 冷启动 PASS：缚魂者保持已败、选择保持原值、必须 E 打开北控制台，援助资格不重复。`phase1-archive-carried` PASS：持书恢复、实体封藏 E、护印解锁、中继检查点且记录文件只有一个。三个运行均 0 游戏 Error、1 QuickSearch 编辑器 Error；接近目标使用定位夹具。
- `phase1-mainline/mainline-probe/mainline_log.txt` 快速集成 PASS：首战 F6 后需 E 控制台和选择，设置屏蔽 F6、第二战暂停按钮、第三战 F6，三次修复 70/40/10，签字后 0，抵达白馆。集成使用 UI 回调与定位夹具，未证明普通战斗或物理输入。Phase 1 的相关编辑器回归通过；正式 Windows/实体输入、各分支失败重试与完整设置冷启仍待验。

## Phase 2 · 首书架样板（进行中）

- K01 修复：发布同步 `Changed` 事件之前预留正在动画的书架，持久状态即时写入，视觉从原值渐进至恢复值。K02：选用/取消自动关包；屏幕内目标菱形定位，转身时有方向提示；成功归位清除标记。主线常驻污染/背包角落卡片收起，背包页保留时钟、污染和地点；实体站点只在可交互距离显示一行 E。保留战斗 HUD。
- `phase2-shelf/first-shelf-sample/runtime.txt` 实际 Game View 首书架完整片头、步行、E 检视、Esc 取消、合成鼠标拖拽、F、Tab、点击和 E 动作 PASS；首次采样视觉进度 0.04426173，中间 0.444661，最终 1，污染 97。393 张连续帧和中间态截图；0 游戏 Error、1 QuickSearch 编辑器 Error。仍需补测其他书架、冷启动与切换/取消引导。
- 两种演出状态统一实例化真实 `CampaignHall` 网格；同机位、同几何、两套材质与灯光。实际污染大厅、标题、恢复大厅、片头和重生使用 `ChimeHallLandmarks` 同一实体时钟、双铜灯和台座。探索阶段收起战斗剑盾，持封藏书及战斗仍保留对应手部表现。书架补木纹、镶边、裂木、散页和更接近大厅的铜灯。
- `phase2-shared-stage` 首书架第二轮实际 Play Mode 通过，397 张连续帧；中态 0.06649198、0.5083815、1。肉眼截图确认探索剑盾收起、角落 HUD 收起；首次检查发现钟面底盘偏大，随后修复几何比例、指针朝向和标题构图。
- 导出原始战役大厅 419 个真实碰撞体，`CampaignHallCollision.prefab`。恢复后的主馆使用同一建筑和碰撞资源、原始入口坐标（整体移位以与展廊隔离），接入实体登记桌；直接 E 或 Esc 不越过登记。馆藏以现有白色展廊作为新展区，登记后进入，原三 TXT 示例与个人馆藏处理逻辑复用；目前展廊接入为登记后位置切换，仍欠连续空间过渡。
- `phase2-recovered-mainline/mainline-probe/mainline_log.txt` 快速主线 PASS，包含远离登记桌 E 不打开、接近实体桌 E、两项登记动作、接续《纸桥》进入原展廊。定位夹具及 UI 回调集成；首次恢复落点截图曾偶发青色建筑缺失（外部位置超出白馆烘焙遮挡范围），已为恢复大厅关闭该相机的烘焙遮挡并保留展廊原状态，正在冷启动复验。
- `phase2-recovered-cold/recovered-hall-cold/runtime.txt` 实际完成档冷启动 PASS（0 游戏 Error、1 QuickSearch 编辑器 Error）：恢复主馆画面正常；入口 E 无效，Esc 暂停进入设置后返回，合成步行与瞄准到实际登记桌再 E，其他馆藏含个人和示例两个子入口，接续《纸桥》进入既有展廊三本示例。截图记录恢复后的同源主馆及实际登记页，非定位夹具。当前未完整验收白馆自由参观的所有角落与后续四本扩建路线。
- `phase2-all-shelves/all-shelves/runtime.txt` PASS（0 游戏 Error、1 QuickSearch 编辑器 Error）。从首书架存档冷启动保持 97；另外两枚反面记忆、F、Tab、鼠标选用自动收包、取消选择、来回切换、错书架不扣、正确书架 94/90、重复 E 不重复扣减，均在真实 Game View 合成输入验证。三枚支线全净化支线状态可运行。

## 冻结与续作

本轮五小时额度剩余约 15–16% 时冻结功能，进入 Windows 构建和 GitHub 交接。Phase 0/1 主要实际编辑器回归，Phase 2 同源双馆及三书架的阶段性实现已经完成；主线快速集成与恢复后的实际登记冷启已通过。完整 Phase 2 高品质视觉和连续展廊过渡、性能统计仍需继续；Phase 3 的精细美术和音频、Phase 4 正常三战与现场记忆简化、Phase 5 三维高潮与签字原子化、Phase 6 全部馆藏和报告、Phase 7 Windows R1–R6 全路线均有未完成或未验事项。不得将 WIP 当最终验收版。

## 本轮打包交接

- Windows x64 构建 `win64-20261218-233858` 成功，0 Errors。完整 ZIP `TheSixthChime_Immersion_Windows_x64_WIP_20261218.zip`，1047656397 bytes，完整性与中文 TXT 文件名检查通过。SHA-256 `c02032b8867a333ee3f8fb85d6fb40337d8be246fe01d5b47661c1db0914e4d6`。macOS 无原生 Windows 运行环境，正式 R1–R6 仍未通过验收。
