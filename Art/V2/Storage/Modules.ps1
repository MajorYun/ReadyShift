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



function Save-Panel($n){
 $g.Dispose()
 $b.Save("$v/$n.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
foreach($n in 'Crate','Blades'){
 $a=[Drawing.Bitmap]::new("$v/$n.png")
 $cuts=if($n -eq 'Crate'){35,886,925,1267,1300,2142,170,654}else{78,762,844,1018,1098,1788,78,796}
 for($j=0;$j -lt 3;$j++){
  $k=$j*2
  $im=$a.Clone([Drawing.Rectangle]::new($cuts[$k],$cuts[6],($cuts[$k+1]-$cuts[$k]),($cuts[7]-$cuts[6])),$a.PixelFormat)
  $im.Save("$v/$n$(@('Front','Side','Back')[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
  $im.Dispose()
 }
 $a.Dispose()
}
foreach($f in 'Front','Back'){
 New-Board 600 600
 Place-Component "$v/Locker$f.png" 0 0 210 600
 Place-Component "$v/Armor$f.png" 210 0 390 384
 Place-Component "$v/Crate$f.png" 210 384 390 216
 Save-Panel "Station$f"
}
New-Board 216 600
Place-Component "$v/ArmorSide.png" 0 0 216 384
Place-Component "$v/CrateSide.png" 0 384 216 216
Save-Panel StationSide
New-Board 1060 864
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
$font=[Drawing.Font]::new('Microsoft YaHei',14)
for($i=0;$i -lt 3;$i++){
 $n=@('Blades','Crate','Station')[$i]
 $g.DrawString(@('短兵架','补给箱','综合柜')[$i],$font,[Drawing.Brushes]::LightSteelBlue,16,(158+270*$i))
 for($j=0;$j -lt 3;$j++){
  $cx=274+302*$j
  if(!$i){$g.DrawString(@('正面','侧面','背面')[$j],$font,[Drawing.Brushes]::LightSteelBlue,($cx-24),8)}
  $w=if($j -eq 1){@(55,106,90)[$i]}else{@(236,270,248)[$i]}
  $h=@(248,154,248)[$i]
  Place-Component "$v/$n$(@('Front','Side','Back')[$j]).png" ($cx-$w/2) (170+270*$i-$h/2) $w $h
 }
}
Save-Panel Modules
foreach($n in 'Blades','Crate','Station'){
 New-Board 128 128
 $h=if($n -eq 'Crate'){72}else{128}
 Place-Component "$v/${n}Front.png" 0 (64-$h/2) 128 $h
 Save-Panel "${n}Icon"
}
$names='Blades','Crate','Station'
function Title($x,$y,$s){$g.DrawString($s,$font,[Drawing.Brushes]::LightSteelBlue,$x,$y)}
New-Board 1120 790
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
$pen=[Drawing.Pen]::new([Drawing.Color]::Orange,2)
for($j=0;$j -lt 4;$j++){
 $cx=140+280*$j
 Title ($cx-24) 12 (@('朝北','朝东','朝南','朝西')[$j])
 for($i=0;$i -lt 3;$i++){
  $n=$names[$i];$cy=150+240*$i
  $w=@(64,64,128)[$i];$h=@(64,64,128)[$i]
  $g.TranslateTransform($cx,$cy)
  $g.RotateTransform(90*$j)
  for($u=0;$u -lt $w;$u+=64){for($z=0;$z -lt $h;$z+=64){
   $g.DrawRectangle([Drawing.Pens]::DarkSlateGray,($u-$w/2),($z-$h/2),64,64)
  }}
  $dx=if($i -eq 2){-32}else{0}
  $g.DrawRectangle($pen,($dx-29),($h/2+3),58,58)
  $g.FillEllipse([Drawing.Brushes]::SlateGray,($dx-20),($h/2+12),40,40)
  $g.FillEllipse([Drawing.Brushes]::Cyan,($dx-4),($h/2+14),8,8)
  $g.ResetTransform()
  $im=[Drawing.Bitmap]::new("$v/$n$(@('Front','Side','Back','Side')[$j]).png")
  if($j -eq 3){$im.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)}
  $dw=if($j%2){[int]($h*$im.Width/$im.Height)}else{$w}
  if($i -eq 1){$h=36;if($j%2){$dw=26}}; $g.DrawImage($im,[Drawing.Rectangle]::new(($cx-$dw/2),($cy-$h/2),$dw,$h))
  $im.Dispose()
 }
}
Save-Panel ModuleViews


