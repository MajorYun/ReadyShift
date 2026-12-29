$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$out=Join-Path $PSScriptRoot 'Build/ReadyShift/Textures/ReadyShift'
foreach($folder in 'Gear','Worn'){[void][IO.Directory]::CreateDirectory("$out/$folder")}
function Export-AtlasCell($sheet,$x,$y,$w,$h,$size,$path,$mirror=$false){
    $tile=[Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $draw=[Drawing.Graphics]::FromImage($tile)
    $draw.InterpolationMode='HighQualityBicubic'
    $scale=($size-4)/[Math]::Max($w,$h)
    $rect=[Drawing.Rectangle]::new(($size-$scale*$w)/2,($size-$scale*$h)/2,$w*$scale,$h*$scale)
    $draw.DrawImage($sheet,$rect,$x,$y,$w,$h,[Drawing.GraphicsUnit]::Pixel)
    $draw.Dispose()
    if($mirror){$tile.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)}
    $tile.Save("$out/$path.png",[Drawing.Imaging.ImageFormat]::Png)
    $tile.Dispose()
}
$sheet=[Drawing.Bitmap]::new("$PSScriptRoot/Art/Packs.png")
$names='Basket','Satchel','Frame','Tactical','Powered'
for($i=0;$i -lt 5;$i++){
 $n=$names[$i];$x=324*$i
 Export-AtlasCell $sheet $x 0 323 331 256 "Gear/$n"
 foreach($face in 'north','south'){Export-AtlasCell $sheet $x 331 323 296 256 "Worn/${n}_$face"}
 Export-AtlasCell $sheet $x 627 323 344 256 "Worn/${n}_east"
 Export-AtlasCell $sheet $x 627 323 344 256 "Worn/${n}_west" $true
}
$sheet.Dispose()

