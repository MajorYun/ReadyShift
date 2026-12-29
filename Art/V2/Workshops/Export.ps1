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

$names='MeleeBench','Repair','ThrowBench'
foreach($name in $names){
 $h=if($name -eq 'Repair'){512}else{256}
 New-Board 512 $h
 Place-Component "$v/$name.png" 0 0 512 $h
 Export-Views $name
 New-Board 256 256
 Place-Component "$out/${name}_north.png" 0 (128-$h/4) 256 ($h/2)
 $g.Dispose()
 $b.Save("$v/${name}Icon.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
New-Board 1320 1000
$g.Clear([Drawing.Color]::FromArgb(21,29,35))
$font=[Drawing.Font]::new('Consolas',13)
$pen=[Drawing.Pen]::new([Drawing.Color]::Orange,2)
$i=0
foreach($dir in 'north','east','south','west'){
 $x=165+330*$i
 $g.DrawString($dir.ToUpper(),$font,[Drawing.Brushes]::LightSteelBlue,$x-27,12)
 $j=0
 foreach($name in $names){
  $y=180+320*$j
  $h=if($name -eq 'Repair'){160}else{80}
  $g.TranslateTransform($x,$y)
  $g.RotateTransform(90*$i)
  Place-Component "$out/${name}_north.png" -80 (-$h/2) 160 $h
  $g.DrawRectangle($pen,-77,($h/2+3),74,74)
  $g.FillEllipse([Drawing.Brushes]::SlateGray,-65,($h/2+15),50,50)
  $g.FillEllipse([Drawing.Brushes]::Cyan,-45,($h/2+17),10,10)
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

