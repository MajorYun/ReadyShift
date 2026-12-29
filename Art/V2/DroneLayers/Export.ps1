$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
$src=[Drawing.Bitmap]::new("$v/../Rapid/DressingDroneIcon.png")
$parts=@{}
foreach($key in 'Body','RotorL','RotorR','ClawL','ClawR','Eye'){
 $parts[$key]=[Drawing.Bitmap]::new(256,256)
}
for($y=0;$y -lt 256;$y++){
 for($x=0;$x -lt 256;$x++){
  $side=if($x -lt 128){'L'}else{'R'}
  $xx=if($x -lt 128){$x}else{255-$x}
  $key='Body'
  if(([math]::Pow(($xx-52),2)+[math]::Pow(($y-100),2)) -lt 28*28){$key="Rotor$side"}
  elseif($y -ge 171 -or ($y -gt 147 -and $xx -lt 98 -and [math]::Pow(($xx-84),2)+[math]::Pow(($y-163),2) -le 144)){$key="Claw$side"}
  elseif($y -gt 124 -and $y -lt 134 -and $x -gt 108 -and $x -lt 147 -and $src.GetPixel($x,$y).G -gt 120){$key='Eye'}
  $parts[$key].SetPixel($x,$y,$src.GetPixel($x,$y))
 }
}
foreach($key in $parts.Keys){
 $parts[$key].Save("$v/$key.png",[Drawing.Imaging.ImageFormat]::Png)
 $parts[$key].Dispose()
}
$src.Dispose()
foreach($id in 'Vest','Case'){
 $b=[Drawing.Bitmap]::new(256,256)
 $g=[Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias'
 function Paint($coords,$hex){
  $p=[Drawing.Point[]]($coords -split ' ')
  $br=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($hex))
  $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(8,14,20),2)
  $g.FillPolygon($br,$p);$g.DrawPolygon($pen,$p);$pen.Dispose();$br.Dispose()
 }
 if($id -eq 'Vest'){
 Paint '116,183 104,188 96,202 106,209 110,234 128,240 146,234 150,209 160,202 152,188 140,183 136,192 120,192' '#596978'
 Paint '109,198 128,203 147,198 143,218 128,222 113,218' '#B5C6CA'
 Paint '117,224 139,224 139,232 117,232' '#273749'
 $g.FillRectangle([Drawing.Brushes]::Orange,123,226,10,4)
 }else{
 Paint '79,195 177,195 182,200 182,218 177,223 79,223 74,218 74,200' '#697989'
 Paint '83,200 173,200 173,218 83,218' '#26313C'
 foreach($x in 88,160){$g.FillRectangle([Drawing.Brushes]::Orange,$x,196,7,26)}
 $g.FillRectangle([Drawing.Brushes]::LightCyan,118,207,20,4)
 }
 $g.Dispose();$b.Save("$v/$id.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()
}
