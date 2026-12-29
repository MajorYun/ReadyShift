$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$src="$PSScriptRoot/Build/ReadyShift/Textures/ReadyShift/C1"
$img=[Drawing.Bitmap]::new(904,430)
$g=[Drawing.Graphics]::FromImage($img)
$g.Clear([Drawing.ColorTranslator]::FromHtml('#10181F'))
$g.InterpolationMode='HighQualityBicubic'
$g.SmoothingMode='AntiAlias'
$g.TextRenderingHint='AntiAliasGridFit'
$face=[Drawing.Font]::new('Microsoft YaHei UI',11)
function Draw-Title($x,$y,$s){$g.DrawString($s,$face,[Drawing.Brushes]::LightSteelBlue,$x,$y)}
function Draw-Asset($key,$x,$y,$w,$h){
 $b=[Drawing.Bitmap]::new("$src/$key.png")
 $g.DrawImage($b,[Drawing.Rectangle]::new($x,$y,$w,$h))
 $b.Dispose()
}
Draw-Title 22 12 'RS   /   C1      战术大厅      ·      运行包素材校对'
Draw-Asset 'Table_north' 15 63 326 326
Draw-Asset 'Holo' 40 88 276 276
$g.DrawLine([Drawing.Pens]::Cyan,92,230,264,230)
foreach($x in 133,178,223){$g.FillRectangle([Drawing.Brushes]::Cyan,$x-9,354,18,2)}
Draw-Title 32 392 '全息战术沙盘    /    静态叠层示意'
Draw-Title 385 64 '01    战备总览'
Draw-Title 526 64 '02    设施连接'
Draw-Asset 'Overview' 393 99 78 78
Draw-Asset 'Link' 541 99 78 78
Draw-Title 384 217 '个人战备柜    /    关闭与使用中'
Draw-Asset 'LockerClosed_north' 393 251 74 148
Draw-Asset 'LockerOpen_north' 505 251 74 148
Draw-Asset 'LockerBusy_north' 505 251 74 148
Draw-Title 697 64 '卧室木衣柜'
foreach($mode in 'Closed','Open'){
 $y=if($mode -eq 'Closed'){100}else{253}
 $file=if(Test-Path "$src/Wardrobe$mode.png"){"Wardrobe$mode"}else{"Wardrobe${mode}_north"}
 Draw-Asset $file 695 $y 134 134
}
$g.Dispose()
$face.Dispose()
$img.Save("$PSScriptRoot/Planning/C1-Preview.png",[Drawing.Imaging.ImageFormat]::Png)
$img.Dispose()
