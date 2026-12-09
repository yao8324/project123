# 仓库分支与历史版本

## 当前开发入口

`main` 的仓库根目录是可直接打开的《裂隙守望》1.0.14 Unity 工程，使用 Unity `6000.3.24f1`。克隆并获取 Git LFS 资源后，从 `Assets/Scenes/IMMonster_ThreeBoss_Book.unity` 进入故事书页。团队日常开发从这个基线创建任务分支。

本次布局迁移的工程源文件来自 [已发布的 1.0.14](https://github.com/yao8324/project123/tree/2838bf11b97dfc873c314fa5a1daac5a3796d3ec/1.0.14)。原 1.0.12 `main`、更早的目录和说明可从 [迁移前快照](https://github.com/yao8324/project123/tree/c20761dffb583f796b6313719faaa8fc0fabe7eb) 查看。

## 其他入口

| 分支 | 用途 |
| --- | --- |
| [`program`](https://github.com/yao8324/project123/tree/program) | 保留 1.0.11、1.0.13、1.0.14 的还原脚本、更新记录和验收证据。 |
| [`lixiang`](https://github.com/yao8324/project123/tree/lixiang) | 1.0.1–1.0.8 完整历史工程归档。 |
| [`exe`](https://github.com/yao8324/project123/tree/exe) | 历史 Windows 构建。「当前完整版」目录中的包是 1.0.10。 |
| [`art`](https://github.com/yao8324/project123/tree/art) · [`planner`](https://github.com/yao8324/project123/tree/planner) | 美术交付、剧情和 Boss 设计参考。 |
| [历史评审与交付分支](https://github.com/yao8324/project123/branches) | 赛事反馈、斗场评审、圣骑士场地、三 Boss 交付和早期团队提交。 |

## 双模式原型交接

参观与房间原型独立开发中。接入时登记工程所在分支、提交、Unity 版本和入口场景，验证参观导入和阅读流程，以及房间电脑与故事书页往返。验收后更新 [仓库首页](../README.md) 的启动说明。
