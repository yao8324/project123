# 第六声钟响 · 12 月 20 日制作交接

起点为 project123 的 3bb6f95a。项目使用 Unity 6000.3.25f1，目标为 Windows x64。契约和尾声状态按故事槽保存，个人馆藏沿用独立目录。所有生成的测试进度都保留在独立测试目录。

## 玩家可见的变化

1. 三场击败镜头增加短暂停顿、低频冲击声、配乐让位和分段动作。[缚魂者](victory-1-B.png)的紫色裂纹向控制台飞去，[典狱长](Defeat2-2.png)随原动画俯身并松开法杖，[圣骑士](victory-3-C.png)用 5.6 秒完成收翼、持剑和下跪。近距离击杀的运镜仍受场地边界限制。
2. [首关大厅](m6_ch1_soulbinder.png)补充高处冷光、空气微粒、暖色灯光变化和 Boss 背光。杂兵贴近摄像机时逐渐淡出。画面保留暗部。
3. [契约](Assist.png)在主线第二、三章共提供一次救援。一次受击预计会把生命降到 20% 或更低时，自动恢复至 50% 并保护 2 秒。原有封藏护印优先。救援消费与契约写入同一份独立槽位存档。安置灵魂后会在登记桌铜灯旁看见紫色光点。尾声增加与选择匹配的一条文字。
4. [白馆](m24_recovered_prompt.png)调整窗外云层移动、冷暖色、投影明暗和亮部。辉煌标题期间压暗背景，字幕带浅色描边。去掉电脑上方绿色 Library PC 浮标，保留左上指引、地面路线、登记桌提示与近距离操作。
5. 长按 F6 约 0.72 秒跳过战斗，可看进度。也可以按住左 Alt 点击，或使用暂停菜单中的单一入口。基础操作提示约 13 秒后隐藏，预警、阶段转换、技能就绪和受伤提示加强。
6. 书封主菜单增加秒针、门光、浮尘、鼠标视差、悬停细线与轻翻页声。海报原图保留。
7. 通关后打开入馆登记，进入[记忆档案](memories.png)，可以回放开场、[各章漫画](comic-replay.png)和[明天见](letter-47.png)。有对应修复报告时也能查阅。观看和跳过尾声均可再次回放。
8. 白馆增加杯口热气、入架动画、IRIS 看书动作及坐下时的柔光和配乐减弱。批量导入仅展示最后一本的飞行动画，避免大量遮挡。真实上架按原馆藏流程处理。
9. 完成尾声后开放《被束缚的灵魂》《典狱长的巡检记录》《最后的誓言》《明天见》。在登记菜单内可以切换个人馆藏，四本剧情读物不会写入个人文件库。记忆档案里可再次定位这些书。
10. 构建方法为 ArcaneArchive.Visuals.Editor.WorldMergeBuild.Build()，每次输出到新的 Builds/TheSixthChime/win64-* 目录。交付时应保留整个目录中的运行文件。

## 配音与音乐

- 取自项目上一级的 12月19日(3).mp3，替换此前（4）的 13 个资源，含 7 段开场、1 段断联和 5 段尾声。英文录音在两种界面语言中通用。按原速切分，开场约 62 秒，尾声约 59 秒。[开场画面](OpeningNew.png) / [独立播放采样](opening-audio.txt)
- 菜单 cover、房间与漫画 paper、污染馆探索 stacks、三场战斗 chains / watch / oath、净化及白馆 dawn。室内使用 room，移动触发三种脚步。断联、击败镜头及告别保留演出专用音轨。专用音轨不计入下面日志的背景音乐列。
- 7 首循环和 4 个环境音文件位于 Assets/CloudMemoryLibrary/Resources/WorldMerge/Score。生成脚本为 Tools/TheSixthChime/compose_score.py，使用 Python 和 NumPy。切换场景或暂停时平滑改变音量，沿用系统总音量。

## 已做验证与复验步骤

- Unity 编辑器使用隔离新档，WorldMergeMainlineProbe 返回 RESULT PASS，94 条显式检查通过。使用模拟按键、位置夹具、按钮回调和长按 F6，从菜单经三章、三次修复和最终封印到达白馆。污染值从 100 降至 0。检查《纸桥》、完整尾声、存档标记、漫画、跳过回放和记忆书入口。见[主线播放记录](playback.txt)。开场在主线测例中跳过，又单独实测至断联。空白音乐列表示统一配乐已静音，场景演出另有声音。
- 单独在隔离第二章战斗对 100 生命施加 201 点伤害，得到 50 生命，存档 assisted 为 true、assistTokens 为 0。保护期内再次致命伤仍为 50，重置战斗后再受致命伤正常进入失败。另行击败典狱长复核法杖最终位置。
- 重测时从准备过标记的全新 Logs/TheSixthChime 子目录设置 SIXTH_CHIME_TEST_ROOT，再运行上述编辑器探针。不要将测试变量指向真实存档。操作结束清除此变量并恢复 Play 模式入口。
- 手工验收请在中英文分别检查开场断联、正常战斗低血量救援、近墙击杀、手柄以外的真实键鼠、从电脑导入 TXT/Markdown 后检索并阅读、尾声退出与回放。用耳机确认音量平衡。此次编辑器自动化覆盖主线路径，不能替代手打三战或不同硬件上的人工试听。
- 主线测试后调整了法杖落地、盾牌效果定位和断联身份文字淡出。法杖另行复拍。完整测试没有在最后三处微调后再跑一遍。

## Windows 交付与复测

- 本机可直接运行 `Builds/TheSixthChime/win64-20261220-022643/TheSixthChime.exe`。发给组员用 `Builds/TheSixthChime/TheSixthChime_Win64_1220_022643.zip`，完整解压后在 TheSixthChime 文件夹内运行同名程序。构建目录由 Git 忽略，需要单独传递。
- 首次从原工程构建时，Input System 的 LinkFileGenerator 抛出字符串转换错误。使用同版本编辑器在纯英文短路径副本中构建成功。[构建报告](windows-build.txt)记录的是当时的临时路径。共 5 个启用场景、0 个错误和 7 个警告。[编译器日志摘录](compiler-warnings.txt)包括编辑器脚本，涉及成员重名、未使用字段和过时接口。
- 校验了副本与原工程的 91 个改动资源和元数据文件，以及回拷的 210 个文件，SHA-256 全部一致。压缩包排除构建报告和调试目录，共 209 个文件，1,044,833,760 字节。已验证全包 CRC、主程序、运行库与中文文件名。
- 使用独立测试目录在后台以无图形模式启动 Windows 成品，[启动记录](windows-startup.txt)确认已进入 MemoryLibraryMenu 并载入 28.24 秒的 cover 曲目。Windows 成品仅做启动检查，主线测试在 Unity 编辑器中进行。

## 修改的脚本

- `Assets/Scripts/Core/Soulbinder/SoulbinderActor.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderCheckpoint.cs`
- `Assets/Scripts/Core/Soulbinder/SoulbinderLevel.cs`
- `Assets/Scripts/Core/StorySlots.cs`
- `Assets/Scripts/Knowledge/TourTranslations.cs`
- `Assets/Scripts/Player/PlayerCombat.cs`
- `Assets/Scripts/UI/BossCombatHUD.cs`
- `Assets/Scripts/UI/BossFightSkip.cs`
- `Assets/Scripts/UI/CoverClock.cs`
- `Assets/Scripts/UI/CoverHover.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Archive.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Desk.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Directions.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Docent.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Epilogue.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Farewell.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Language.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Memories.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Reading.cs`
- `Assets/Scripts/UI/MemoryLibraryScreen.Sunlit.cs`
- `Assets/Scripts/UI/RecoveryMenu.cs`
- `Assets/Scripts/UI/SkillCooldownBadge.cs`
- `Assets/Scripts/UI/WorldMergeOverlay.cs`
- `Assets/Scripts/Visuals/BossDefeatCinematic.cs`
- `Assets/Scripts/Visuals/BossDefeatCinematic.Finale.cs`
- `Assets/Scripts/Visuals/Editor/SixthChimeSampleProbe.cs`
- `Assets/Scripts/Visuals/Editor/WorldMergeMainlineProbe.cs`
- `Assets/Scripts/Visuals/LibraryAtmosphere.cs`
- `Assets/Scripts/Visuals/LibraryScore.cs`
- `Assets/Scripts/Visuals/SanctuaryR3CombatVisuals.cs`
- `Assets/Scripts/Visuals/WorldMergeDirector.cs`
- `Assets/Scripts/Visuals/WorldMergeDirector.Opening.cs`
- `Assets/Scripts/Visuals/WorldMergeDirector.Rebirth.cs`
- `Assets/Scripts/Visuals/WorldMergeStage.cs`
- `Tools/TheSixthChime/compose_score.py`

## 其他工程文件

- Assets/CloudMemoryLibrary/Scenes/MemoryLibraryVisit.unity 中的章节资料引用。
- Assets/CloudMemoryLibrary/Resources/WhiteArchive/Sunlit.shader。
- Assets/CloudMemoryLibrary/Resources/WorldMerge 下的 SoftLight.shader、Memories.json、opening.json、Audio/iris_*.wav、Score/*.wav 及相应的 Unity 元数据。
