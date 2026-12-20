# 第六声钟响 · VR 报告素材

[5 段录像](video) · [16 张原图](images) · [逐图说明](图注.md) · [录制方法](../VRRecording-20261220.md)

画面由 Unity 编辑器模拟头部姿态、摇杆与手柄射线后录制。报告中建议标注 **Unity 编辑器 VR 交互模拟**。各段从独立测试位置开始，未使用 PICO Space Pro 实机采集。

| 视频 | 时长 | 报告配图 |
| --- | ---: | --- |
| [01　白馆入馆与登记](video/01-entry.mp4) | 12.50 秒 | [01 白馆入口](images/01-entry.png) · [02 指向登记终端](images/02-entry.png) · [03 选择入馆方式](images/03-entry.png) |
| [02　馆藏检索与中文输入](video/02-search.mp4) | 9.47 秒 | [04 检索馆藏](images/04-search.png) · [05 手柄输入汉字](images/05-search.png) · [06 定位《纸桥》](images/06-search.png) |
| [03　选书、阅读与归还](video/03-shelf.mp4) | 13.20 秒 | [07 书籍展廊](images/07-shelf.png) · [08 瞄准实体书](images/08-shelf.png) · [09 从书架取书](images/09-shelf.png) · [10 双手展开阅读](images/10-shelf.png) |
| [04　任务记录归档](video/04-file.mp4) | 8.50 秒 | [11 找到目标格口](images/11-file.png) · [12 对准格口归档](images/12-file.png) · [13 归档完成](images/13-file.png) |
| [05　核心中继与剧情衔接](video/05-relay.mp4) | 10.10 秒 | [14 靠近核心登记台](images/14-relay.png) · [15 确认中继目标](images/15-relay.png) · [16 进入后续分镜](images/16-relay.png) |

视频为无声 MP4，1920 × 1080，30 帧/秒。截图为同尺寸 PNG。打开视频文件后可用 GitHub 的 **Download raw file** 下载。已拉取项目的组员可以直接打开本目录的 `index.html`，离线选图并播放视频。

如需单独发给组员，在已同步的仓库根目录运行以下命令，生成只包含报告素材与图注的压缩包。

```sh
git archive --format=zip --prefix=VR-Report/ --output=VR-Report.zip HEAD:Docs/TheSixthChime/VR-Report
```

## 画面预览

[![双手展开《纸桥》](images/10-shelf.png)](images/10-shelf.png)

[![手柄指向核心中继](images/15-relay.png)](images/15-relay.png)
