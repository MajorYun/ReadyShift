$ErrorActionPreference="Stop"
$g='D:/Steam/steamapps/common/RimWorld'
[void][Reflection.Assembly]::LoadFrom("D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll")
[void][Reflection.Assembly]::LoadFrom("$g/UnityStubs.dll")
[void][Reflection.Assembly]::LoadFrom("$g/Assembly-CSharp.dll")
$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path ReadyShift/Build/ReadyShift/Assemblies/ReadyShift.dll).Path)
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
$root=(Resolve-Path 'ReadyShift/Build/ReadyShift').Path
[xml]$xml=Get-Content -Raw "$root/Defs/LoadCarriers.xml"
Add-Type -AssemblyName System.Drawing
[xml]$cn=Get-Content -Raw "$root/Languages/ChineseSimplified/DefInjected/ThingDef/LoadCarriers.xml"
[xml]$lang=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Armory.xml"
function Render-BoardSample([bool]$over){
 $b=[ReadyShift.Board]::new(888)
 $b.Head('个人战备','莉莉娅   /   READYSHIFT   A3','智能切换','紧急征召','')
 $b.Card(0,2,'远程武器','尚未指定','点击选择','UI/Rifle','tab0')
 $b.Card(1,2,'近战武器','尚未指定','点击选择','UI/Blade','tab1')
 if($over){
  $b.Card(2,2,'负重背具','未穿戴背具','点击选择','UI/Pack','tab2')
  $b.Gauge(39.5,35,'负重  39.5 / 35 kg','超重 4.5 kg','', $false)
 }else{
  $b.Card(2,2,'负重背具','复合纤维战术背具','净增 +13.5 kg','Gear/Tactical','tab2')
  $b.Gauge(32.5,50,'负重  32.5 / 50 kg','剩余 17.5 kg','',$false)
 }
 $b.Tab('tab0','远程',0,$false);$b.Tab('tab1','近战',1,$false);$b.Tab('tab2','背具',2,$false);$b.Tab('catalogue','制造图鉴',3,$true)
 $b.Label('未征召 · 近战 / 远程距离   2 / 5',495,221,392,'B6CBDA','R')
 $i=0
 foreach($t in $xml.Defs.ThingDef){
  $n=$t.defName.Substring(3)
  $bonus=[double]$t.modExtensions.li.capacity-[double]$t.statBases.Mass
  $b.PackTile($i,$cn.LanguageData.($t.defName+'.label'),"Gear/$n","净增 +$bonus kg",'',($i -eq 3))
  $i++
 }
 $b.Box(0,418,888,139,'121E2A')
 $b.Icon('Gear/Tactical',12,432,108)
 $b.Label('复合纤维战术背具    +15 kg    自重 1.5 kg',134,426,703,'FFBD5A')
 $b.Label('研究   防弹装甲',134,459,742)
 $b.Label('工位   机械加工台    ·    手工 7',134,489,742)
 $b.Label('魔鬼布 ×30    布 ×20    钢铁 ×12    零部件 ×3',134,518,742,'B6CBDA')
 $b.Label($lang.LanguageData.ReadyShift_Guide,0,592,888,'B6CBDA')
 $bitmap=[Drawing.Bitmap]::new(924,662)
 $g=[Drawing.Graphics]::FromImage($bitmap)
 $g.Clear([Drawing.ColorTranslator]::FromHtml('#192632'));$g.TranslateTransform(18,18)
 $g.TextRenderingHint='AntiAliasGridFit';$g.InterpolationMode='HighQualityBicubic'
 $font=[Drawing.Font]::new('Microsoft YaHei UI',15,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
 foreach($op in $b.items){
   if($op.kind -eq 'hit'){continue}
   $rect=[Drawing.RectangleF]::new($op.x,$op.y,$op.w,$op.h)
   $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$op.color))
   if($op.kind -eq 'box'){$g.FillRectangle($brush,$rect)}
   if($op.kind -eq 'text'){
     $fmt=[Drawing.StringFormat]::new();$fmt.LineAlignment='Center'
     if($op.align -eq 'C'){$fmt.Alignment='Center'}elseif($op.align -eq 'R'){$fmt.Alignment='Far'}
     if($g.MeasureString($op.value,$font).Width -gt ($op.w+5)){Write-Output "Wide: $($op.value)"}
     $g.DrawString($op.value,$font,$brush,$rect,$fmt);$fmt.Dispose()
   }
   if($op.kind -eq 'image'){
    $art=[Drawing.Image]::FromFile("$root/Textures/ReadyShift/$($op.value).png")
    $g.DrawImage($art,$rect);$art.Dispose()
   }
   $brush.Dispose()
 }
 $g.Dispose();$font.Dispose()
 $out=if($over){'Overload'}else{'Armory'}
 $bitmap.Save("$PSScriptRoot/Art/A3-$out.png",[Drawing.Imaging.ImageFormat]::Png)
 $bitmap.Dispose()
}
Render-BoardSample $false
Render-BoardSample $true

