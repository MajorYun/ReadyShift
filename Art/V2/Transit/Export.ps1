$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
function Canvas($w,$h){
 $script:b=[Drawing.Bitmap]::new($w,$h)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.InterpolationMode='HighQualityBicubic';$g.PixelOffsetMode='HighQuality';$g.SmoothingMode='AntiAlias'
}
function Save-Art($name){
 $g.Dispose();$b.Save("$v/$name.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()
}
$a=[Drawing.Bitmap]::new("$v/../Rapid/Textures/Things/Building/RS/RapidBay_north.png")
$back=[Drawing.Bitmap]::new("$v/Backing.png")
Canvas 768 768
$g.DrawImageUnscaled($a,0,0)
foreach($x in 107,521){
 $g.SetClip([Drawing.Rectangle]::new($x,335,140,128))
 $g.DrawImage($back,[Drawing.Rectangle]::new(0,0,768,768))
 $g.ResetClip()
}
Save-Art Bay
$back.Dispose()
foreach($side in 'L','R'){
 Canvas 768 768
 $pts='108,365 135,344 185,395 193,399 202,385 212,382 239,390 241,402 235,405 214,400 208,411 210,434 215,439 235,430 242,436 241,443 214,458 204,457 189,445 168,441 160,427 150,427 107,384' -split ' '
 if($side -eq 'R'){$pts=$pts|ForEach-Object {$xy=$_ -split ',';"$(767-[int]$xy[0]),$($xy[1])"}}
 $p=[Drawing.Drawing2D.GraphicsPath]::new();$p.AddPolygon([Drawing.Point[]]$pts)
 $g.SetClip($p);$g.DrawImageUnscaled($a,0,0);$p.Dispose();Save-Art "Arm$side"
}
$a.Dispose()
Canvas 768 768
for($j=0;$j -lt 32;$j++){
 $p=[Drawing.Pen]::new([Drawing.Color]::FromArgb((128-4*$j),0,253,242),1)
 $g.DrawLine($p,290,(390-$j),478,(390-$j));$p.Dispose()
}
$g.FillRectangle([Drawing.Brushes]::LightCyan,290,390,188,3)
Save-Art Scan
$a=[Drawing.Bitmap]::new("$v/../Rapid/LiftClosed.png")
$open=[Drawing.Bitmap]::new("$v/../Rapid/LiftOpen.png")
foreach($part in 'DoorL','DoorR','DoorMask','Shaft'){
 Canvas 256 256
 if($part -eq 'Shaft'){$g.DrawImageUnscaled($a,0,0)}
 $p=[Drawing.Drawing2D.GraphicsPath]::new()
 $p.AddPolygon([Drawing.Point[]]('53,69 69,47 187,47 203,69 203,188 184,209 72,209 53,189' -split ' '))
 $g.SetClip($p)
 if($part -eq 'Shaft'){$g.DrawImageUnscaled($open,0,0)}
 elseif($part -eq 'DoorMask'){$g.FillRectangle([Drawing.Brushes]::White,0,0,256,256)}
 else{$x=if($part -eq 'DoorL'){0}else{128};$g.IntersectClip([Drawing.Rectangle]::new($x,0,128,256));$g.DrawImageUnscaled($a,0,0)}
 $p.Dispose();Save-Art $part
}
$a.Dispose();$open.Dispose()
foreach($name in 'Straight','Elbow','Tee','Cross','End'){
 Canvas 128 128
 $sides=switch($name){Straight{1,3} Elbow{0,1} Tee{0,1,2} Cross{0,1,2,3} End{3}}
 foreach($band in @(@(56,'#090F17'),@(48,'#83919D'),@(38,'#283646'),@(16,'#14202D'),@(4,'#54CFDE'))){
 $p=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($band[1]),$band[0]);$p.StartCap='Round'
 foreach($j in $sides){$g.ResetTransform();$g.TranslateTransform(64,64);$g.RotateTransform(90*$j);$g.DrawLine($p,0,0,0,-68)}
 $p.Dispose()
 }
 foreach($j in $sides){
 $g.ResetTransform();$g.TranslateTransform(64,64);$g.RotateTransform(90*$j)
 $g.FillRectangle([Drawing.Brushes]::Black,-30,-53,60,12)
 $g.FillRectangle([Drawing.Brushes]::SlateGray,-27,-51,54,8)
 $g.FillRectangle([Drawing.Brushes]::Orange,-9,-51,18,8)
 }
 if($name -eq 'End'){$g.ResetTransform();$g.FillRectangle([Drawing.Brushes]::Black,41,29,56,70);$g.FillRectangle([Drawing.Brushes]::SlateGray,45,33,48,62);$g.FillRectangle([Drawing.Brushes]::Gold,60,41,14,46)}
 Save-Art $name
}
