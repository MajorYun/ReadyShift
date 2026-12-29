$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
$out="$v/Textures/Things/Building/RS"
[void][IO.Directory]::CreateDirectory($out)
function New-Board($width,$height){
 $script:b=[Drawing.Bitmap]::new($width,$height)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='HighQuality'
 $g.SmoothingMode='AntiAlias'
}
function Place-Component($file,$x,$y,$width,$height){
 $im=[Drawing.Bitmap]::new($file)
 $g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,$width,$height))
 $im.Dispose()
}
function Export-Views($name){
 $g.Dispose()
 foreach($dir in 'north','east','south','west'){
  $b.Save("$out/${name}_$dir.png",[Drawing.Imaging.ImageFormat]::Png)
  $b.RotateFlip([Drawing.RotateFlipType]::Rotate90FlipNone)
 }
 $b.Dispose()
}

foreach($name in 'Wardrobe','Locker'){
 $h=if($name -eq 'Locker'){256}else{128}
 foreach($state in 'Closed','Open'){
  $x=if($state -eq 'Closed'){0}else{-128}
  New-Board 128 $h
  Place-Component "$v/$name.png" $x 0 256 $h
  Export-Views "$name$state"
 }
 New-Board 128 128
 $w=16384/$h
 Place-Component "$out/${name}Closed_north.png" (64-$w/2) 0 $w 128
 $g.Dispose()
 $b.Save("$v/${name}Icon.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
New-Board 128 256
$g.FillRectangle([Drawing.Brushes]::Orange,55,25,18,4)
foreach($x in 53,71){$g.FillEllipse([Drawing.Brushes]::Orange,$x,25,4,4)}
Export-Views LockerBusy
New-Board 1120 920
$g.Clear([Drawing.Color]::FromArgb(21,29,35))
$font=[Drawing.Font]::new('Consolas',13)
$pen=[Drawing.Pen]::new([Drawing.Color]::Orange,2)
$i=0
foreach($dir in 'north','east','south','west'){
 $x=140+280*$i
 $g.DrawString($dir.ToUpper(),$font,[Drawing.Brushes]::LightSteelBlue,$x-27,12)
 $j=0
 foreach($name in 'WardrobeClosed','WardrobeOpen','LockerClosed','LockerOpen'){
  $h=if($j -lt 2){64}else{128}
  $y=@(130,310,520,770)[$j]
  $g.TranslateTransform($x,$y)
  $g.RotateTransform(90*$i)
  Place-Component "$out/${name}_north.png" -32 (-$h/2) 64 $h
  if($j -eq 3){Place-Component "$out/LockerBusy_north.png" -32 -64 64 128}
  $g.DrawRectangle($pen,-29,($h/2+3),58,58)
  $g.FillEllipse([Drawing.Brushes]::SlateGray,-20,($h/2+12),40,40)
  $g.FillEllipse([Drawing.Brushes]::Cyan,-4,($h/2+14),8,8)
  $g.ResetTransform()
  $j++
 }
 $i++
}
$g.Dispose()
$b.Save("$v/Views.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
$font.Dispose()
$pen.Dispose()

