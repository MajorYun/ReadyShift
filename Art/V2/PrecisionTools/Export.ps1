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


