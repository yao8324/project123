# 仓库分支与交付索引

**当前可还原的最新剧情修订是《裂隙守望》1.0.14。** 它使用 `main` 的 1.0.12 完整源码分卷和 `program` 的更新文件。双模式原型的可复现提交登记在确认交接后更新。

## 分支索引

下表对应 2026 年 12 月 9 日核对的远端分支。提交号用于定位这次核对的版本。

| 分支 | 提交 | 内容与用途 |
| --- | --- | --- |
| [`main`](https://github.com/yao8324/project123/tree/main) | `c20761d` | 默认分支。包含 1.0.12 完整源码分卷，以及 1.0.10 和早期项目交接。 |
| [`program`](https://github.com/yao8324/project123/tree/program) | `2838bf1` | 1.0.11、1.0.13 和 1.0.14 剧情修订。1.0.14 用还原脚本组合源码底包和更新文件。 |
| [`exe`](https://github.com/yao8324/project123/tree/exe) | `ae22dd8` | Windows 构建归档。「当前完整版」目录内的下载是 1.0.10。 |
| [`lixiang`](https://github.com/yao8324/project123/tree/lixiang) | `c87b41c` | 1.0.1–1.0.8 独立 Unity 工程的历史归档。按该分支的 [版本归档规则](https://github.com/yao8324/project123/blob/lixiang/AGENTS.md) 管理。 |
| [`art`](https://github.com/yao8324/project123/tree/art) | `0cb81db` | 场景与美术资产交付，包含召唤者及五类亡灵模型。含独有提交，核对资产来源时保留。 |
| [`planner`](https://github.com/yao8324/project123/tree/planner) | `bb047cf` | 剧情与 Boss 设定，包含召唤者设计与参考资料。含独有提交，核对设计来源时保留。 |
| [`codex/contest-feedback-20261104`](https://github.com/yao8324/project123/tree/codex/contest-feedback-20261104) | `de003e6` | 赛事反馈验证。提交已包含在 `main`，可列入历史归档候选。 |
| [`codex/crystal-arena-review-20261104`](https://github.com/yao8324/project123/tree/codex/crystal-arena-review-20261104) | `ec365aa` | 水晶斗场评审。提交已包含在 `main`，可列入历史归档候选。 |
| [`codex/team-submit`](https://github.com/yao8324/project123/tree/codex/team-submit) | `b984c5d` | 早期团队提交入口。提交已包含在 `main`。协作入口切换完成后再归档。 |
| [`codex/knight-sanctuary-20261107`](https://github.com/yao8324/project123/tree/codex/knight-sanctuary-20261107) | `0bab7d1` | 圣骑士场地试玩。含 `main` 未包含的提交，整理时核对构建和素材引用。 |
| [`codex/three-boss-book-20261107`](https://github.com/yao8324/project123/tree/codex/three-boss-book-20261107) | `e003967` | 三 Boss 书页整合与 Windows 交付。含 `main` 未包含的提交，整理时核对交付来源。 |

## 确认双模式原型

1. 登记工程所在分支、提交 SHA、Unity 版本和项目根目录。项目根目录应包含 `Assets`、`Packages` 和 `ProjectSettings`。
2. 打开 `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`，确认首页能分别进入参观图书馆和主角房间。
3. 在 Windows 构建里换两批脱敏 TXT／MD，核对实际成书、阅读、检索高亮和返回首页。再从房间电脑打开内置《裂隙守望》，从故事书页返回电脑附近。
4. 在整合 PR 中记录实际测试的构建、提交和结果。确认后把 [仓库首页](../README.md) 的原型入口指向该提交。

## 后续维护

- 通过整合 PR 确认新的协作基线，让团队从同一个可启动的项目和提交开始。每项开发提交说明任务、入口、验证结果和待联调的部分。
- Unity 场景、Prefab 和资源的 `.meta` 随资源提交。Git LFS 跟踪大型源资产，工作目录缓存留在本机。
- 每次发布用标签记录构建对应的源码提交。Windows 下载放在 [GitHub Releases](https://github.com/yao8324/project123/releases)，交付说明标注版本和设备测试结果。
- 维护者确认没有未交付工作、公开下载或文档依赖后，再处理归档候选。逐项确认含独有提交的分支，保留仍用于回溯的版本与引用。

[返回仓库首页](../README.md)
