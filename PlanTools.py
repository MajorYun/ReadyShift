from pathlib import Path
import csv,zipfile,shutil
p=Path('ReadyShift')
q=p/'Planning'
q.mkdir(exist_ok=True)
old=q/'Previous'
old.mkdir(exist_ok=True)
for f in ['README.md','TacticalHall.md','Acceptance.csv']:
 if not (old/f).exists():shutil.copy2(p/f,old/f)
def save(f,rows):
 with f.open('w',encoding='utf-8-sig',newline='') as h:csv.writer(h).writerows(rows)
r=list(csv.reader((old/'Acceptance.csv').open(encoding='utf-8-sig')))
stages=r[:5]
def step(code,en,cn,test):
 stages.append([code,en,cn,test,'规划中','','Planning/Design.md'])
step('V1','Art Direction','统一美术','核对尺寸、朝向与状态。用沙盘、枪架、靶台和一枚命令图标做基准，按原版缩放检查后再批量生产。')
step('V2','Asset Library','资源制作','按清单交齐地图、图标、状态和动效素材。静态资源全部可追溯，动态项目有示例与参数。')
step('A4','Loadouts','个人整备','不建沙盘即可保存两套衣服、紧急应战、个人柜换装和战后归还。柜满、读档、倒地不中断物品归属。')
step('C1','Command Post','战术大厅','多元分析仪研究后可造沙盘。总览、连接、供电和多基地隔离有效。断电时个人战备可用。')
step('C2','Armory Logistics','军械调度','三人共享库房、账实一致。领取、借用、换装、集结、归还、遇袭中止均无争抢。')
step('C3','Drill','训练设施','独立靶场、格斗和体能训练可用。日程、娱乐、疲劳、免疫和体型上限按实际时长生效。')
step('C4','Sparring','对练专精','有无近战动画和技能专精分别验证。不重复发经验，观众不获实操经验。')
step('C5','Maintenance','军械维保','维修与保养分账。验证材料预留、工作台、期限、备用武器、袭击中断与读档。单独验证原维修模组移除。')
step('C6','Command','小队指挥','职业模板批量应用不复制实物。战备等级、教官、权限、跨地图和紧急召回服从玩家指令。')
for orig,new in [('A5','T1'),('A6','T2'),('A7','T3'),('B1','B1'),('B2','B2')]:
 row=next(x[:] for x in r if x[0]==orig);row[0]=new;stages.append(row)
save(p/'Acceptance.csv',stages)
assets=[]
def art(stage,group,key,name,size,views,state,method='新绘',batch='V2'):
 assets.append([key,name,stage,group,size,views,state,method,batch,'待制作' if method=='新绘' else '待接入' if method!='已有' else '待实机复核'])
for f in sorted((p/'Build/ReadyShift/Textures/ReadyShift/Gear').glob('*.png')):
 assert len(list((f.parent.parent/'Worn').glob(f.stem+'_*.png')))==4
 art('A3','背具',f.stem,dict(Basket='编织背篓',Satchel='皮革行囊',Frame='钢架行军背包',Tactical='战术背具',Powered='动力承重架')[f.stem],'256 px','物品及四向','五张','已有','复核')
art('P0','封面','Cover','战备时刻','方形','单张','保留原封面','已有','复核')
for line in """C1 Table 全息战术沙盘 5×5 底座、投影面、桌沿灯
A4 Wardrobe 个人衣柜 1×1 关闭、开门
A4 Locker 个人战备柜 1×2 关闭、开门、占用灯
C2 Rack 长枪架 2×1 空架、挂点
C2 Blades 短兵架 1×1 空架、挂点
C2 Armor 护甲柜 2×1 空柜、挂点
C2 Crate 战术补给箱 1×1 开盖、合盖
C2 Station 综合战备柜 2×2 关闭、开门、占用灯
C3 Target 固定靶台 1×1 靶板、命中标记
C3 Rail 移动靶台 3×1 滑轨、活动靶板
C3 Lane 射手位 1×1 方向、占用
C3 Stop 挡弹板 1×1 完好、破损
C3 Dummy 训练假人 1×1 底座、假人
C3 Weights 负重训练架 2×1 空闲、使用
C4 Mat 对练软垫 2×1 边界、中心标记
C4 Seats 观战长凳 2×1 空置
C5 GunBench 枪械保养台 2×1 台面、工具、工作灯
C5 Repair 护甲维修台 2×2 台架、工具、工作灯
C5 Return 返修架 2×1 空架、挂点""".splitlines():
 stage,key,name,size,state=line.split()
 art(stage,'建筑',key,name,size,'四向＋建造图标',state,batch='V1' if key in ['Table','Rack','Target'] else 'V2')
for stage,group,icons in [
 ('C1','沙盘命令','Overview战备总览 Link设施连接'),('C2','沙盘命令','Muster整备集结 Depot军械库'),('C3','沙盘命令','Train训练计划'),('C5','沙盘命令','Service维修保养'),
 ('A4','个人动作','Dress换装 ReturnKit归还集装 Rally集合点'),('C3','课程','Aim射击 Fist格斗 Lift体能 Rest休整'),('C4','课程','Duel双人对练 Watch观战'),
 ('C5','维保','Mend维修 Oil保养 Buff已保养 Expired保养到期'),
 ('C6','职业','Assault突击 Guard盾卫 Saber剑士 Marksman狙击 Grenadier掷弹 Medic医疗 Worker工人 Coach教官'),
 ('C6','队徽','Alpha突击组 Bravo重装组 Charlie火力组 Delta特勤组 Echo医疗组'),
 ('T1','战斗模式','Auto智能 Shield持盾 Far远程 Near近战 Hold阵地 Manual手动'),('T2','战斗模式','Twin双持'),
 ('T3','投掷','Permit许可 Deny禁止 Smoke烟雾 Emp电磁 Frag破片 Fire燃烧'),
 ('C1','共用状态','Ready就绪 Missing缺件 Reserved已预留 Busy占用 Unreachable不可达')]:
 import re
 for a in icons.split():
  key,name=re.fullmatch('([A-Za-z]+)(.+)',a).groups()
  art(stage,group,key,name,'128 px','透明单图','禁用、选中由游戏绘制',batch='V1' if key=='Overview' else 'V2')
for stage,key,name,desc in [
 ('C1','Holo','沙盘投影','地形线、分队点、集结灯、断电熄灭'),('C2','Display','装备陈列','读取架上实物图，按挂点缩放'),('C3','Motion','训练动作','靶板移动、命中、假人摆动、无伤动作'),('C4','Pair','对练动作','原框架对练和观众位置'),('C5','Tools','工位动作','工作灯、工具运动、火花'),('C6','Alert','战备等级','五级文字、灯带和形状'),('T1','Block','盾牌状态','格挡弧、方向、耐久、命中'),('T2','Hands','双持动作','双枪、双刀、枪盾、剑盾各四向，握点与攻击时序'),('T3','Area','投掷提示','落点、轨迹、散布、危险区、友军警告'),('A4','KitView','人物预览','使用游戏角色与实际服装'),('C1','Native','原版控件','信息卡、列表、窗口、开关、滚动条、断电和故障提示')]:
 art(stage,'动态与复用',key,name,'按游戏缩放','运行时',desc,'游戏复用' if key in ['Pair','Native','KitView','Display'] else '程序绘制与动画','联调')
assert len(set(a[0] for a in assets))==len(assets)
save(q/'Art.csv',[['资源ID','名称','阶段','分类','建议尺寸','视图','分层或表现','方式','批次','状态']]+assets)
from collections import Counter
print(Counter(a[7] for a in assets),Counter(a[3] for a in assets))
