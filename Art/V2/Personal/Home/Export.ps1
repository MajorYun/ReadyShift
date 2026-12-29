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

foreach($state in 'Closed','Open'){
 $x=if($state -eq 'Closed'){0}else{-128}
 New-Board 128 128
 Place-Component "$v/Wardrobe.png" $x 0 256 128
 $g.Dispose()
 $b.Save("$v/Wardrobe$state.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
