$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
foreach($dir in 'Icons','Views','Directions'){[void][IO.Directory]::CreateDirectory("$v/$dir")}
function Canvas($w,$h){
 $script:b=[Drawing.Bitmap]::new($w,$h)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='HighQuality'
 $g.SmoothingMode='AntiAlias'
}
function Save-Panel($file){
 $g.Dispose()
 $b.Save("$v/$file.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
function Place($file,$x,$y,$w,$h){
 $a=[Drawing.Bitmap]::new("$v/$file.png")
 $s=[math]::Min($w/$a.Width,$h/$a.Height)
 $r=[Drawing.RectangleF]::new(($x-$a.Width*$s/2),($y-$a.Height*$s/2),($a.Width*$s),($a.Height*$s))
 $g.DrawImage($a,$r)
 $a.Dispose()
}

$a=[Drawing.Bitmap]::new("$v/Source.png")
"$($a.Width) x $($a.Height)"
foreach($view in 'Front','Side','Back'){
 $x,$w=switch($view){Front{22,952} Side{993,186} Back{1199,952}}
 $p=$a.Clone([Drawing.Rectangle]::new($x,20,$w,688),$a.PixelFormat)
 $p.Save("$v/Views/$view.png",[Drawing.Imaging.ImageFormat]::Png);$p.Dispose()
}
$a.Dispose()
Canvas 128 128
Place Views/Front 64 64 128 128
Save-Panel Icons/Return
$dirs='north','east','south','west'
for($j=0;$j -lt 4;$j++){
 if($j%2){
 Canvas 128 256
 Place Views/Side 64 128 128 128
 }else{
 Canvas 256 128
 $face=if($j){'Back'}else{'Front'}
 $a=[Drawing.Bitmap]::new("$v/Views/$face.png")
 $g.DrawImage($a,[Drawing.Rectangle]::new(0,0,256,128));$a.Dispose()
 }
 $g.Dispose()
 if($j -eq 3){$b.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)}
 $b.Save("$v/Directions/Return_$($dirs[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
foreach($side in 'L','R'){
 $x=if($side -eq 'L'){74}else{183}
 Canvas 256 128
 $g.FillRectangle([Drawing.Brushes]::White,($x-47),35,94,70)
 Save-Panel "Mask$side"
 foreach($state in 'Waiting','Ready'){
  Canvas 256 128
  $g.TranslateTransform($x,0)
  $g.FillRectangle([Drawing.Brushes]::Black,-26,108,52,6)
  $g.FillPolygon([Drawing.Brushes]::Black,[Drawing.Point[]]('-14,89 14,89 14,112 0,119 -14,112' -split ' '))
  if($state -eq 'Waiting'){
   foreach($k in -23,-17,17,23){$g.FillRectangle([Drawing.Brushes]::Orange,($k-2),109,4,4)}
   $p=[Drawing.Pen]::new([Drawing.Brushes]::Orange,4)
   foreach($k in -6,1,8){$g.DrawLine($p,$k,96,($k-4),110)}
  }else{
   $g.FillRectangle([Drawing.Brushes]::Turquoise,-25,109,11,4)
   $g.FillRectangle([Drawing.Brushes]::Turquoise,14,109,11,4)
   $p=[Drawing.Pen]::new([Drawing.Brushes]::Turquoise,5)
   $g.DrawLines($p,[Drawing.Point[]]('-9,102 -3,109 9,96' -split ' '))
  }
  $p.Dispose()
  Save-Panel "$state$side"
 }
}
Canvas 1080 360
$g.Clear([Drawing.Color]::FromArgb(20,30,39))
$font=[Drawing.Font]::new('Microsoft YaHei',13)
for($j=0;$j -lt 4;$j++){
 $x=135+270*$j
 $g.DrawString(@('北','东','南','西')[$j],$font,[Drawing.Brushes]::LightSteelBlue,($x-10),12)
 Place "Directions/Return_$($dirs[$j])" $x 184 160 160
 $g.TranslateTransform($x,184);$g.RotateTransform(90*$j)
 $g.DrawRectangle([Drawing.Pens]::Orange,-77,43,74,74)
 $g.FillEllipse([Drawing.Brushes]::SlateGray,-65,55,50,50)
 $g.FillEllipse([Drawing.Brushes]::Cyan,-45,57,10,10)
 $g.ResetTransform()
}
Save-Panel Positions
$font.Dispose()
