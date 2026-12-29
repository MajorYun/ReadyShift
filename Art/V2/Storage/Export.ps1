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


$names='Home','Locker','Rack','Armor'
$cuts=@(@(0,515,1536),@(0,600,1293),@(0,840,1040,1863),@(0,930,1240,2172))
$heights=222,258,238,232
$front='../Personal/Home/WardrobeClosed.png','../Personal/Textures/Things/Building/RS/LockerClosed_north.png'
function Save-Board($path){
 $g.Dispose()
 $b.Save("$v/$path.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
$font=[Drawing.Font]::new('Microsoft YaHei',14)
function Title($x,$y,$s){$g.DrawString($s,$font,[Drawing.Brushes]::LightSteelBlue,$x,$y)}
New-Board 1150 1160
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
Title 245 16 '正面'
Title 565 16 '侧面'
Title 882 16 '背面'
for($i=0;$i -lt 4;$i++){
 $n=$names[$i];$a=[Drawing.Bitmap]::new("$v/$n.png")
 $cy=188+276*$i
 Title 12 ($cy-15) (@('衣柜','战备柜','长枪柜','护甲柜')[$i])
 $g.DrawLine([Drawing.Pens]::DarkSlateGray,12,($cy+136),1138,($cy+136))
 for($j=0;$j -lt 3;$j++){
  $cx=268+320*$j
  $h=$heights[$i]
  $k=$j
  if($i -lt 2){
   $k--
   if($j -eq 0){
    $w=if($i -eq 0){222}else{129}
    Place-Component "$v/$($front[$i])" ($cx-$w/2) ($cy-$h/2) $w $h
    continue
   }
  }
  $x0=$cuts[$i][$k];$x1=$cuts[$i][$k+1]
  $l=$x1;$r=0;$t=$a.Height;$d=0
  for($y=0;$y -lt $a.Height;$y+=3){
   for($x=$x0;$x -lt $x1;$x+=3){
    if($a.GetPixel($x,$y).A -gt 175){
     if($x -lt $l){$l=$x};if($x -gt $r){$r=$x}
     if($y -lt $t){$t=$y};if($y -gt $d){$d=$y}
    }
   }
  }
  $w=(@(@(214,90,214),@(112,70,112),@(286,52,286),@(290,68,290)))[$i][$j]
  $rect=[Drawing.Rectangle]::new(($l-5),($t-5),($r-$l+11),($d-$t+11))
  $tile=$a.Clone($rect,$a.PixelFormat)
  $tile.Save("$v/$n$(@('Front','Side','Back')[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
  $g.DrawImage($tile,[Drawing.Rectangle]::new(($cx-$w/2),($cy-$h/2),$w,$h))
  $tile.Dispose()
 }
 $a.Dispose()
}
Save-Board 'ThreeViews'
for($i=0;$i -lt 2;$i++){
 Copy-Item "$v/$($front[$i])" "$v/$($names[$i])Front.png" -Force
}
New-Board 1120 1000
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
$pen=[Drawing.Pen]::new([Drawing.Color]::Orange,2)
for($j=0;$j -lt 4;$j++){
 $cx=140+280*$j
 Title ($cx-24) 12 (@('朝北','朝东','朝南','朝西')[$j])
 for($i=0;$i -lt 4;$i++){
  $n=$names[$i];$cy=150+240*$i
  $w=@(64,64,192,128)[$i];$h=@(64,128,128,64)[$i]
  $g.TranslateTransform($cx,$cy)
  $g.RotateTransform(90*$j)
  for($u=0;$u -lt $w;$u+=64){for($z=0;$z -lt $h;$z+=64){
   $g.DrawRectangle([Drawing.Pens]::DarkSlateGray,($u-$w/2),($z-$h/2),64,64)
  }}
  $dx=if($i -eq 3){-32}else{0}
  $g.DrawRectangle($pen,($dx-29),($h/2+3),58,58)
  $g.FillEllipse([Drawing.Brushes]::SlateGray,($dx-20),($h/2+12),40,40)
  $g.FillEllipse([Drawing.Brushes]::Cyan,($dx-4),($h/2+14),8,8)
  $g.ResetTransform()
  $im=[Drawing.Bitmap]::new("$v/$n$(@('Front','Side','Back','Side')[$j]).png")
  if($j -eq 3){$im.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)}
  $dw=if($j%2){[int]($h*$im.Width/$im.Height)}else{$w}
  $g.DrawImage($im,[Drawing.Rectangle]::new(($cx-$dw/2),($cy-$h/2),$dw,$h))
  $im.Dispose()
 }
}
Save-Board Views
$font.Dispose()
$pen.Dispose()
foreach($n in $names){
 $im=[Drawing.Bitmap]::new("$v/${n}Front.png")
 $scale=128/[math]::Max($im.Width,$im.Height)
 $w=[int]($im.Width*$scale);$h=[int]($im.Height*$scale)
 $im.Dispose()
 New-Board 128 128
 Place-Component "$v/${n}Front.png" ((128-$w)/2) ((128-$h)/2) $w $h
 Save-Board "${n}Icon"
}
