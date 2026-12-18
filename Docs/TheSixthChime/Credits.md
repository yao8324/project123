# The Sixth Chime · Credits / 资产与工具来源

现有工程来自 `yao8324/project123` 的 `main` 分支，提交 `8b346e9067d05b890683d272b984b220d107a379`。旧素材和工具沿用仓库原有归属，详见 `Docs/WorldMerge/Verification.md`。

本轮使用 Unity 6000.3.25f1、Git、Git LFS；尚未新增游戏资产、音频、字体或代码。后续逐项登记来源与许可。

## Phase 1 新增或复用

- 剧情标题、对白与画面动作依据用户提供的 01、02、03 规范。
- 现有 `Assets/Art/ThreeBoss/Fonts/NotoSansCJKsc-Regular.otf` 复制到 Resources 以实现离线中英界面，许可保留于 `Assets/Art/ThreeBoss/Fonts/OFL.txt`。
- `CampaignHall.prefab` 直接从原战役场景的 904 个真实建筑网格和原光源导出，复用原材质资产，未添加外部模型。
- 塔钟五状态、机械眼、作品图标使用 Python Pillow 本地程序绘制；三枚记忆实物、铜灯及书架细节由本轮 C# 网格生成。

## Phase 3

- 铜钟、截断钟声、铜顶针敲击、硬币与摇篮曲等 7 个 WAV 由 `Tools/TheSixthChime/build_story_audio.py` 本地合成。配音为临时预览版本，经 macOS `say` 的 Tingting、Flo、Eddy、Samantha、Daniel 与 FFmpeg 本地生成，108 个中英文 WAV（44.1 kHz 单声道，累计 456.9 秒，每个文件均非静音）；正式发布前需核对语音素材许可和真人试听。未改动已有配音源文件。
- `SixthChime_Rescue.png`、`SixthChime_Records.png` 使用 ImageGen，由用户原工程中的 NPC 角色设定、旧救援画册及典狱长画册作为风格与角色参考。本轮新绘 8 个关键分镜，原资源保留。
