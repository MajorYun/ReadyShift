Add-Type -AssemblyName System.Drawing
$a=[Drawing.Bitmap]::FromFile("$pwd/Sides.png")
function Save-Sprite($b,$n){$b.Save("$pwd/$n.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()}
foreach($i in 0,1){
 $b=$a.Clone([Drawing.Rectangle]::new((105+851*$i),0,710,887),[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 if($i){Save-Sprite $b Back}else{$b.Save("$pwd/Side.png");$b.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX);Save-Sprite $b Opposite}
}
$a.Dispose()
$base=[Drawing.Bitmap]::FromFile("$pwd/Front.png")
function New-Board {
 $script:b=[Drawing.Bitmap]::new(1254,1254)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.InterpolationMode='HighQualityBicubic'
 $g.SmoothingMode='AntiAlias'
}
foreach($i in 0,1,2){
 $x=@(365,627,889)[$i]
 $name=@('Sword','Axe','Baton')[$i]
 $a=[Drawing.Bitmap]::FromFile("$pwd/../$name.png")
 New-Board
 if($i -eq 0){$a.RotateFlip([Drawing.RotateFlipType]::Rotate180FlipNone);$g.DrawImage($a,268,292,194,577)}
 if($i -eq 1){$g.DrawImage($a,537,298,191,573)}
 if($i -eq 2){$g.DrawImage($a,838,303,102,569)}
 $g.SetClip([Drawing.Rectangle]::new(($x-98),852,196,60))
 $g.DrawImageUnscaled($base,0,0)
 $g.Dispose();$a.Dispose();Save-Sprite $b "Item$i"
}
New-Board
$g.DrawImageUnscaled($base,0,0)
foreach($i in 0,1,2){
 $a=[Drawing.Bitmap]::FromFile("$pwd/Item$i.png");$g.DrawImageUnscaled($a,0,0);$a.Dispose()
 foreach($j in 0..3){
 $x=294+262*$i+39*$j
 $g.FillPolygon([Drawing.Brushes]::Cyan,[Drawing.Point[]]@([Drawing.Point]::new($x,1022),[Drawing.Point]::new(($x+10),997),[Drawing.Point]::new(($x+33),997),[Drawing.Point]::new(($x+23),1022)))
 }
}
$g.Dispose()
$icon=[Drawing.Bitmap]::new(256,256)
$g=[Drawing.Graphics]::FromImage($icon);$g.InterpolationMode='HighQualityBicubic';$g.DrawImage($b,0,0,256,256);$g.Dispose()
Save-Sprite $icon Icon
Save-Sprite $b Full
$base.Dispose()
