# RS · 桌面工作区
私人 RimWorld 1.7 项目。桌面 RS 下的 ReadyShift 是主副本。旧 RimCrow 目录只作迁移备份。命令从 RS 目录运行。工作区为 C2 军械调度开发包。美术和开发先核对 Planning/C1.md 与 Planning/C1-Assets.csv。未经要求不部署、不改排序、不发布。PlanTools.py 是旧版生成器，运行会覆盖手工更新的规划。

三个对话可共用同一个 RS 文件夹。新对话仅按需读取下列文件，避免加载历史压缩包和内嵌图片的 HTML 源码。各自只写负责的文件。跨领域变更由规划记录，实施前核对最新版本。

## RS 美术
开场指令「你负责 RS 美术。先读 ReadyShift/Art/V2/README.md 和 Planning/Art.csv 中相关行，看 Views.png 与 V1.2/Station.png。沿用科幻军事工业风，下一批做衣柜和个人战备柜，四向都留操作格。」
负责 Art 和 Planning/Art.csv。透明底、厚轮廓、钛灰装甲、琥珀警示、青色投影。保留可动层与原稿。按批次更新资源状态。

## RS 规划
开场指令「你负责 RS 玩法和阶段规划。读 ReadyShift/Planning/Design.md 与 ReadyShift/TacticalHall.md。先讨论沙盘值班员职责，区分待定和已确认事项。」
负责 Planning/Design.md、TacticalHall.md 和 Acceptance.csv。沙盘承载主要 UI，个人保留应急入口。保留可指定的持续值班岗位，不预设强制值班或加成。

## RS 开发
开场指令「你负责 RS 开发和测试。先读 ReadyShift/Acceptance.csv、A3.md 和对应阶段设计，仅实现我指定的已确认功能，记录测试结果。」
负责 Source、Build、脚本和阶段测试报告。编译用 ./ReadyShift/build.ps1，测试用 ./ReadyShift/test.ps1 和 ./ReadyShift/CheckPacks.ps1。核对本机游戏、Harmony 与外部 SDK 路径。V2 贴图接入前检查朝向、通行及断电效果。
