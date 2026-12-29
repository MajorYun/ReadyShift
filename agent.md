# ReadyShift 项目协作说明

[讨论核对与待决事项](Planning/Decisions.md)

当前为私人 RimWorld 1.7 项目，开发基线为 C6。先读 [进度与差异](Planning/Progress.md)，再读任务对应阶段。版本、容量和实测结果以当前代码、各阶段资产清单和验收证据为准。禁止把预演当作已接入，把离线检查当作游戏实测。

## 工作边界

- 美术任务维护 Art、Planning/Art.csv 及相关进度。先读 [资源索引](Art/README.md) 和阶段联调说明。保留透明原画、分层、挂点、四向与操作格，避免在底图固定文字、库存或角色。新方案另存，保留现行源图路径。
- 规划任务维护 Planning/Design.md、TacticalHall.md 和 Acceptance.csv。将提议、已确认、已接入、已局内验证分开。扩容柜体和地下整备尚属候选。
- 开发任务维护 Source、Build、脚本和阶段报告。确认需求后再改功能。不要将工作区外的旧副本当成源码。保留 TestArmory.xml、TestLegacy.xml 与现行 Build 目录。
- 共享工作区先查 Git 变动和相关文件，保留其他对话的未提交工作。用户明确要求跨领域整理时按任务范围处理。未经指示不部署、不改存档或模组排序、不推送或发布。

## 本地验证

以下命令从 ReadyShift 仓库根目录执行。先确认 PowerShell 7、Python、游戏、Harmony 和 SDK 实际路径。

- 资源检查用 `python Art/CheckGitArt.py` 和 `1..6 | ForEach-Object { & "./SyncC$_.ps1" -Verify }`。Sync 不带 -Verify 会写入运行贴图和清单。
- 构建用 `./build.ps1`。它会执行六次同步。仅做美术预演时无需构建。
- 玩法测试从仓库的上一级 RS 目录运行，分别启动独立进程执行 `pwsh -File ./ReadyShift/test.ps1`、增加 `-Standalone` 的变体、CheckPacks、CheckLoadouts、CheckC1 至 CheckC6。可选依赖检查见 [C6](C6.md)。
- 在已编译的工作区运行 `python PackC6.py`，当前整合包和源码包输出到 Dist。不要把本地压缩包、历史归档或 DLL 加入 Git。新克隆的仓库先构建再打包。
- 更新 [验收表](Acceptance.csv) 时记录测试环境、复现步骤、结果和证据。同步更新 [进度文档](Planning/Progress.md) 与对应美术状态。局内验证用存档副本，记录旧档迁移和中断恢复情况。
