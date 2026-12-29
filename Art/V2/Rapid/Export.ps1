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
New-Board 512 256
Place-Component "$v/TacticalBench.png" 0 0 512 256
Export-Views TacticalBench
New-Board 256 256
Place-Component "$out/TacticalBench_north.png" 0 64 256 128
$g.Dispose()
$b.Save("$v/TacticalBenchIcon.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
New-Board 1040 360
$g.Clear([Drawing.Color]::FromArgb(21,29,35))
$i=0
foreach($dir in 'north','east','south','west'){
 $x=130+260*$i
 $g.DrawString($dir.ToUpper(),[Drawing.Font]::new('Consolas',11),[Drawing.Brushes]::LightSteelBlue,$x-24,28)
 $g.TranslateTransform($x,180)
 $g.RotateTransform(90*$i)
 Place-Component "$out/TacticalBench_north.png" -76 -38 152 76
 $g.DrawRectangle([Drawing.Pen]::new([Drawing.Color]::Orange,2),-72,42,68,68)
 $g.FillEllipse([Drawing.Brushes]::SlateGray,-61,53,46,46)
 $g.FillEllipse([Drawing.Brushes]::Cyan,-43,55,10,10)
 $g.ResetTransform()
 $i++
}
$g.Dispose()
$b.Save("$v/BenchViews.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()



New-Board 768 768
Place-Component "$v/RapidBay.png" 0 0 768 768
Export-Views RapidBay
foreach($name in 'RapidBay','DressingDrone'){
 New-Board 256 256
 Place-Component "$v/$name.png" 0 0 256 256
 $g.Dispose()
 $b.Save("$v/${name}Icon.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
foreach($state in 'Closed','Open'){
 New-Board 256 256
 $x=if($state -eq 'Closed'){0}else{-256}
 Place-Component "$v/LiftPort.png" $x 0 512 256
 $g.Dispose()
 $b.Save("$v/Lift$state.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
New-Board 1120 350
$g.Clear([Drawing.Color]::FromArgb(21,29,35))
$i=0
foreach($dir in 'north','east','south','west'){
 $x=140+280*$i
 $g.DrawString($dir.ToUpper(),[Drawing.Font]::new('Consolas',12),[Drawing.Brushes]::LightSteelBlue,$x-25,10)
 $g.TranslateTransform($x,185)
 $g.RotateTransform(90*$i)
 Place-Component "$out/RapidBay_north.png" -84 -84 168 168
 $g.DrawRectangle([Drawing.Pen]::new([Drawing.Color]::Orange,2),-26,86,52,52)
 $g.FillEllipse([Drawing.Brushes]::SlateGray,-20,-20,40,40)
 $g.FillEllipse([Drawing.Brushes]::Cyan,-5,-19,10,10)
 $g.ResetTransform()
 $i++
}
$g.Dispose()
$b.Save("$v/BayViews.png",[Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
