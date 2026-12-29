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
New-Board 1024 1024
Place-Component "$v/../V1.1/Table.png" 0 0 1024 1024
Place-Component "$v/../V1.2/Console.png" 253 858 518 161
Export-Views Table
New-Board 256 256
Place-Component "$out/Table_north.png" 0 0 256 256
$g.Dispose()
$b.Save("$v/TableIcon.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
New-Board 720 720
$g.Clear([Drawing.Color]::FromArgb(21,29,35))
$i=0
foreach($dir in 'north','east','south','west'){
 $x=40+360*($i%2);$y=40+360*[math]::Floor($i/2)
 for($j=0;$j -le 7;$j++){
  $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(39,49,55))
  $g.DrawLine($pen,$x+40*$j,$y,$x+40*$j,$y+280)
  $g.DrawLine($pen,$x,$y+40*$j,$x+280,$y+40*$j)
  $pen.Dispose()
 }
 Place-Component "$out/Table_$dir.png" ($x+40) ($y+40) 200 200
 $cx=$x+140+@(0,-120,0,120)[$i];$cy=$y+140+@(120,0,-120,0)[$i]
 $g.DrawRectangle([Drawing.Pen]::new([Drawing.Color]::Orange,2),$cx-17,$cy-17,34,34)
 $g.FillEllipse([Drawing.Brushes]::SlateGray,$cx-11,$cy-11,22,22)
 $g.FillEllipse([Drawing.Brushes]::Cyan,$cx-3+@(0,8,0,-8)[$i],$cy-3+@(-8,0,8,0)[$i],6,6)
 $g.DrawString("RS   /   "+$dir.ToUpper(),[Drawing.Font]::new('Consolas',11),[Drawing.Brushes]::LightSteelBlue,$x,$y-26)
 $i++
}
$g.Dispose()
$b.Save("$v/Views.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()

New-Board 512 256
Place-Component "$v/GunBench.png" 0 0 512 256
Export-Views GunBench
New-Board 256 256
Place-Component "$out/GunBench_north.png" 0 64 256 128
$g.Dispose()
$b.Save("$v/GunBenchIcon.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
New-Board 1040 360
$g.Clear([Drawing.Color]::FromArgb(21,29,35))
$i=0
foreach($dir in 'north','east','south','west'){
 $x=130+260*$i
 $g.DrawString($dir.ToUpper(),[Drawing.Font]::new('Consolas',11),[Drawing.Brushes]::LightSteelBlue,$x-24,28)
 $g.TranslateTransform($x,180)
 $g.RotateTransform(90*$i)
 Place-Component "$out/GunBench_north.png" -76 -38 152 76
 $g.DrawRectangle([Drawing.Pen]::new([Drawing.Color]::Orange,2),-72,42,68,68)
 $g.FillEllipse([Drawing.Brushes]::SlateGray,-61,53,46,46)
 $g.FillEllipse([Drawing.Brushes]::Cyan,-43,55,10,10)
 $g.ResetTransform()
 $i++
}
$g.Dispose()
$b.Save("$v/BenchViews.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()

