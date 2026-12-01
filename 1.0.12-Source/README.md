# Riftwatch 1.0.12 · 完整 Unity 源工程

2026 年 12 月 1 日 · 本版采用守望者修复封印主线，整合 1.0.11 新增内容，并保留三章统一剑盾、逐格漫画与中文说明、原有图书馆禁书封藏及 2 倍圣骑士模型与受击判定。

## 下载工程

下载此目录下三个源码分卷，以及 restore_source.py、manifest.json、source-files.sha256，放到同一文件夹。

- [Riftwatch_1.0.12_Source.zip.001](Riftwatch_1.0.12_Source.zip.001) · 1,400,000,000 字节
- [Riftwatch_1.0.12_Source.zip.002](Riftwatch_1.0.12_Source.zip.002) · 1,400,000,000 字节
- [Riftwatch_1.0.12_Source.zip.003](Riftwatch_1.0.12_Source.zip.003) · 137,784,369 字节
- [还原脚本](restore_source.py)
- [分卷校验信息](manifest.json)
- [源码文件校验清单](source-files.sha256)

打开分卷文件页后，点击 Download 下载实体文件。安装 Python 3.8 或更新版本，在该文件夹打开 PowerShell，运行以下命令。还原脚本会校验三个分卷、完整 ZIP 以及全部 9,486 个源码文件，然后生成完整工程。

    python restore_source.py

也可指定一个尚不存在的输出目录。

    python restore_source.py --output D:/UnityProjects/Riftwatch-1.0.12

使用 Git 克隆时，在仓库目录运行以下命令获取源码分卷。

    git lfs pull --include="1.0.12-Source/*.zip.*"
    python 1.0.12-Source/restore_source.py

## 用 Unity 打开

在 Unity Hub 中添加还原后的 IMMonster_1.0.12 目录，使用 Unity 6000.3.24f1。等待首次导入完成，打开 Assets/Scenes/IMMonster_ThreeBoss_Book.unity，点击 Play，再选择「开始故事」。

完整工程包含 Assets、Packages、ProjectSettings、Docs、Tools、项目规则和 README。Library、Temp 和其他生成缓存由 Unity 自动创建。

本版发布完整源工程，三关回归通过 340 项，独立补召模型回归通过 49 项。具体改动见 [整合说明](整合说明.md)，完整三关记录见 [验收结果](Acceptance.txt)。

完整 ZIP 的 SHA-256 为 cdbf814500e17be349f8934a8145f719b1e5336dad1edbf12cf987c8e1fcfc77。
