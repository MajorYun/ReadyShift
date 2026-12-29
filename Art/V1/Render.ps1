$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=$PSScriptRoot
$tex="$root/Textures"
function Start-Canvas($w,$h){
 $script:canvas=[Drawing.Bitmap]::new($w,$h)
 $script:g=[Drawing.Graphics]::FromImage($canvas)
 $g.SmoothingMode='AntiAlias';$g.InterpolationMode='HighQualityBicubic';$g.TextRenderingHint='AntiAliasGridFit'
}
function Save-Canvas($f){$g.Dispose();$canvas.Save("$f.png",[Drawing.Imaging.ImageFormat]::Png);$canvas.Dispose()}
function Paint($img,$x,$y,$w,$h){
 $im=[Drawing.Bitmap]::new($img)
 $g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,$w,$h))
 $im.Dispose()
}
function Fill-Box($x,$y,$w,$h,$c){
 $b=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$c"))
 $g.FillRectangle($b,[Drawing.RectangleF]::new($x,$y,$w,$h));$b.Dispose()
}
function Caption($x,$y,$msg,$size,$c){
 $b=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$c"))
 $f=[Drawing.Font]::new('Microsoft YaHei UI',$size,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString($msg,$f,$b,$x,$y);$f.Dispose();$b.Dispose()
}
foreach($k in 'Table','Rack','Target','Overview'){
 $w=if($k -eq 'Table'){640}elseif($k -eq 'Rack'){256}else{128}
 $h=if($k -eq 'Table'){640}else{128}
 Start-Canvas $w $h;Paint "$root/Source/$k.png" 0 0 $w $h
 if($canvas.GetPixel(0,0).A -gt 20){throw "Opaque corner $k"}
 Save-Canvas "$tex/$k"
}
Start-Canvas 640 640
$g.SetClip([Drawing.Rectangle]::new(114,114,412,412))
$glow=[Drawing.Pen]::new([Drawing.Color]::FromArgb(60,0,195,255),6)
$line=[Drawing.Pen]::new([Drawing.Color]::FromArgb(200,51,218,251),1.8)
foreach($v in @(@(201,229,154,110),@(458,400,165,142),@(188,515,82,65),@(470,120,113,80))){
 for($n=1;$n -le 10;$n++){
 $pts=for($j=0;$j -lt 72;$j++){
 $a=$j*[Math]::PI/36;$r=$n*.11*(1+.13*[Math]::Sin(3*$a+$v[0])+.07*[Math]::Cos(6*$a)+.045*[Math]::Cos(10*$a))
 [Drawing.PointF]::new(($v[0]+$r*$v[2]*[Math]::Cos($a)),($v[1]+$r*$v[3]*[Math]::Sin($a)))
 }
 $g.DrawPolygon($glow,[Drawing.PointF[]]$pts);$g.DrawPolygon($line,[Drawing.PointF[]]$pts)
 }}
$g.ResetClip()
$g.DrawRectangle($line,114,114,412,412)
$path=[Drawing.Pen]::new([Drawing.Color]::White,3);$path.DashStyle='Dash'
$g.DrawLines($path,[Drawing.Point[]]@('161,429','274,368','344,303','366,241','466,209'))
foreach($pos in @(@(161,429),@(274,368),@(344,303),@(466,209))){
 $x=$pos[0];$y=$pos[1];$g.FillEllipse([Drawing.Brushes]::DarkSlateGray,($x-11),($y-11),22,22)
 $g.DrawEllipse([Drawing.Pens]::White,($x-12),($y-12),24,24);$g.FillEllipse([Drawing.Brushes]::Gold,($x-7),($y-7),14,14)
}
$g.DrawEllipse([Drawing.Pens]::Gold,440,183,52,52)
Save-Canvas "$tex/Holo"
Start-Canvas 640 640
foreach($v in @(@(276,67,88,7),@(276,566,88,7),@(69,277,7,86),@(565,277,7,86))){
 Fill-Box $v[0] $v[1] $v[2] $v[3] '59F7FF'
}
Save-Canvas "$tex/Lights"
Start-Canvas 128 128
$g.FillEllipse([Drawing.Brushes]::Black,60,45,6,6)
$g.DrawEllipse([Drawing.Pens]::Gray,59,44,8,8)
Save-Canvas "$tex/Hit"
Start-Canvas 1100 670
$g.Clear([Drawing.ColorTranslator]::FromHtml('#151e24'))
Caption 28 19 'READYSHIFT    /    V1      战术大厅' 24 'F9F2DD'
Caption 848 27 '比例测试    ·    每格 80 px' 16 'A5C0CA'
for($i=0;$i -lt 13;$i++){for($j=0;$j -lt 7;$j++){
 $col=@('595E60','555B5D','575D60')[($i*7+$j*5+$j*$i)%3]
 Fill-Box (30+$i*80) (75+$j*80) 79 79 $col
}}
foreach($k in 'Table','Holo','Lights'){Paint "$tex/$k.png" 110 155 400 400}
Paint "$tex/Rack.png" 590 155 160 80
Paint "$tex/Target.png" 590 315 80 80
Paint "$tex/Target.png" 670 315 80 80
Paint "$tex/Hit.png" 670 315 80 80
Paint "$tex/Rack.png" 590 475 160 80
foreach($y in 505,525){
 Fill-Box 614 ($y-5) 82 11 '101419'
 Fill-Box 695 ($y-3) 30 6 '101419'
 Fill-Box 615 ($y-3) 24 7 'C58546'
 Fill-Box 640 ($y-3) 53 6 'ABB9BF'
 Fill-Box 697 ($y-1) 26 2 'B6C2C5'
 Fill-Box 648 ($y+2) 5 6 '1D2124'
 Fill-Box 665 ($y+2) 8 6 'A4AAAB'
 Fill-Box 650 ($y-8) 15 4 '0E1519'
}
Caption 598 562 '挂点示意  /  双层' 15 'F7F3EB'
Fill-Box 830 75 240 560 '24323A'
Caption 850 96 '断电    /    远景' 17 'DCE6E8'
Paint "$tex/Table.png" 856 135 180 180
Paint "$tex/Rack.png" 855 340 96 48
Paint "$tex/Target.png" 978 340 48 48
Caption 850 427 '战备总览    /    48 · 32 px' 16 'DCE6E8'
Paint "$tex/Overview.png" 855 470 48 48
Paint "$tex/Overview.png" 938 478 32 32
Caption 850 581 '美术预览    /    非游戏截图' 15 'AFC2CC'
Save-Canvas "$root/Preview"

