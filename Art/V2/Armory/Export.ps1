Add-Type -AssemblyName System.Drawing
function Save-Part($name,$x,$y,$w,$h){
 $b=$a.Clone([Drawing.Rectangle]::new($x,$y,$w,$h),[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $b.Save("$pwd/$name.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()
}
$a=[Drawing.Bitmap]::FromFile("$pwd/Gear.png")
Save-Part Sword 171 25 204 459
Save-Part Axe 670 54 220 420
Save-Part Baton 1226 27 90 461
Save-Part Olive 71 538 398 444
Save-Part Blue 574 539 389 441
Save-Part Pouch 1111 619 325 290
$a.Dispose()
$a=[Drawing.Bitmap]::FromFile("$pwd/Chest.png")
Save-Part Lid 146 0 1220 350
Save-Part Tray 146 350 1220 242
Save-Part Face 146 592 1220 449
$a.Dispose()
$a=[Drawing.Bitmap]::FromFile("$pwd/../Storage/StationFront.png")
Save-Part Left 40 91 65 447
Save-Part Right 105 91 65 447
$g=[Drawing.Graphics]::FromImage($a)
$g.FillRectangle([Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(27,30,36)),40,91,130,447)
foreach($y in 107,335,512){$g.FillRectangle([Drawing.Brushes]::DimGray,41,$y,128,7)}
$g.Dispose()
$a.Save("$pwd/Base.png",[Drawing.Imaging.ImageFormat]::Png);$a.Dispose()
