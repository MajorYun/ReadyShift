# ReadyShift 美术资源

[讨论核对与待决事项](../Planning/Decisions.md)

[资源状态表](../Planning/Art.csv) · [当前游戏贴图](../Build/ReadyShift/Textures/ReadyShift/) · [C6 美术清单](../Planning/C6-Assets.csv)

## 从哪里看

| 内容 | 图稿与离线预演 |
| --- | --- |
| 军械库 | [扩容柜体](V2/Armory/Expanded/Preview.html) ·  [柜体三视图](V2/Storage/ThreeViews.png) · [陈列与开合](V2/Armory/Preview.html) · [12 件短兵柜](V2/Armory/Blades12/Preview.html) · [衣柜与枪架](V2/Layers/Preview.html) |
| 快速整备 | [整备舱](V2/Rapid/Preview.html) · [无人机](V2/DroneLayers/Preview.html) · [地下机库](V2/DroneDock/Preview.html) · [运输](V2/Transit/Preview.html) · [穿戴](V2/Delivery/Preview.html) |
| 训练 | [器材借还与对练](V2/Training/Kits/Preview.html) · [设施状态](V2/Training/Motion/Preview.html) |
| 维保 | [工作台](V2/BenchLayers/Preview.html) · [返修架](V2/ReturnRack/Preview.html) |
| 指挥与界面 | [五级战备沙盘](V2/Command/Preview.html) ·  [沙盘主控席](V1.2/Station.html) · [建筑朝向](V2/Views.png) · [图标](V2/UI/Review.png) · [矢量源稿](V2/UI/Source/) |

克隆项目后在本地浏览器打开 HTML，保留相邻文件夹。图稿中的容量和动画为美术方案。游戏当前使用的版本以各阶段清单为准，例如 12 件短兵柜仍是候选稿。

## 文件归属

- 在 Art/V2 对应主题目录保存当前原画、分层、导出脚本和 Preview.html。旧版沙盘和复用图标保留在 V1 系列目录。
- 在 Planning/Art.csv 更新设计进度。Planning/C1-Assets.csv 至 C6-Assets.csv 的 Source 相对 Art 解析，脚本生成项除外。
- Build/ReadyShift/Textures/ReadyShift 下 C1 至 C6 存放清单贴图，Gear 和 Worn 存放背具。封面原图与运行副本分别为 [About/Preview.png](../About/Preview.png) 和 [Build/ReadyShift/About/Preview.png](../Build/ReadyShift/About/Preview.png)。
- SyncC1.ps1 至 SyncC6.ps1 和 PackC6.py 依赖现有路径。替换运行贴图时同步核对源图及清单。只更新概念图时无需改动运行包。

## 本地核对

从仓库根目录运行 `python Art/CheckGitArt.py`。脚本把已跟踪文件及 Git 可见的候选资源复制到临时目录，检查清单哈希、源图、背具四向、封面、XML 和静态链接。它不执行网页脚本，不改动暂存区。

提交前用 `git status --short --untracked-files=all` 检查新增内容。历史资料已移出仓库。打包输出集中到 Dist，压缩包、DLL 和旧备份不提交。此仓库为开发工程，运行时程序集需另行构建。
