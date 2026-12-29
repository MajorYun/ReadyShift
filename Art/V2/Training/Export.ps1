$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
foreach($dir in 'Icons','Views','Directions'){[void][IO.Directory]::CreateDirectory("$v/$dir")}
function Canvas($w,$h){
 $script:b=[Drawing.Bitmap]::new($w,$h)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='HighQuality'
 $g.SmoothingMode='AntiAlias'
}
function Save-Panel($file){
 $g.Dispose()
 $b.Save("$v/$file.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
function Place($file,$x,$y,$w,$h){
 $a=[Drawing.Bitmap]::new("$v/$file.png")
 $s=[math]::Min($w/$a.Width,$h/$a.Height)
 $r=[Drawing.RectangleF]::new(($x-$a.Width*$s/2),($y-$a.Height*$s/2),($a.Width*$s),($a.Height*$s))
 $g.DrawImage($a,$r)
 $a.Dispose()
}
$names='Target','Dummy','Rail','Stop','Weights','Seats','Lane','Mat'
$labels='装甲人形靶','训练假人','移动靶轨道','挡弹板','负重训练架','观战长凳','射手位','对练软垫'
$widths=1,1,3,1,2,2,1,2
$dirs='north','east','south','west'
$cuts=@(
 @(150,423,680,855,1114,1390,22,490),
 @(104,467,674,864,1069,1435,532,1007),
 @(50,690,807,968,1087,1727,128,287),
 @(150,590,812,952,1180,1623,394,823),
 @(30,673,782,1009,1106,1744,52,446),
 @(68,629,744,1012,1141,1704,522,857),
 @(154,543,726,1124,1279,1676,43,433),
 @(26,629,674,1174,1246,1742,508,850))
for($i=0;$i -lt 8;$i++){
 $n=$names[$i];$q=$cuts[$i]
 $sheet=@('Vertical','Range','Gym','Floor')[[math]::Floor($i/2)]
 $a=[Drawing.Bitmap]::new("$v/$sheet.png")
 $faces=if($i -lt 6){'Front','Side','Back'}else{'Top','Front','Side'}
 for($j=0;$j -lt 3;$j++){
  $k=2*$j
  $y=$q[6];$bottom=$q[7]
  if($i -ge 6 -and $j -gt 0){$y=@(204,650)[$i-6];$bottom=@(274,717)[$i-6]}
  $r=[Drawing.Rectangle]::new($q[$k],$y,($q[$k+1]-$q[$k]),($bottom-$y))
  $im=$a.Clone($r,$a.PixelFormat)
  $im.Save("$v/Views/$n$($faces[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
  $im.Dispose()
 }
 $a.Dispose()
 Canvas 128 128
 Place "Views/$n$($faces[0])" 64 64 126 126
 Save-Panel "Icons/$n"
 for($j=0;$j -lt 4;$j++){
  $w=128*$widths[$i]
  if($i -ge 6){
   Canvas $w 128
   Place "Views/${n}Top" ($w/2) 64 $w 128
   $g.Dispose()
   $b.RotateFlip([Drawing.RotateFlipType]$j)
  }else{
   $side=$j%2
   $face=@('Front','Side','Back','Side')[$j]
   if($side -and $n -eq "Rail"){Canvas 128 $w;$g.TranslateTransform(64,($w/2));$g.RotateTransform(90);Place "Views/RailFront" 0 0 $w 128} elseif($side){Canvas 128 $w;Place "Views/$n$face" 64 ($w/2) 128 128}
   else{Canvas $w 128;Place "Views/$n$face" ($w/2) 64 $w 128}
   $g.Dispose()
   if($j -eq 3){$b.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)}
  }
  $b.Save("$v/Directions/$($n)_$($dirs[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
  $b.Dispose()
 }
}
$font=[Drawing.Font]::new('Microsoft YaHei',13)
function Label($x,$y,$s){$g.DrawString($s,$font,[Drawing.Brushes]::LightSteelBlue,$x,$y)}
$groups=@(@(0,2,3,6),@(1,4,5,7))
for($z=0;$z -lt 2;$z++){
 $key=@('Range','Gym')[$z]
 Canvas 1040 940
 $g.Clear([Drawing.Color]::FromArgb(19,28,35))
 Label 16 14 (@('射击训练','格斗与体能')[$z])
 for($r=0;$r -lt 4;$r++){
  $i=$groups[$z][$r];$n=$names[$i];$y=153+220*$r
  $g.DrawLine([Drawing.Pens]::DarkSlateGray,14,($y-110),1026,($y-110))
  Label 16 ($y-15) $labels[$i]
  Label 16 ($y+12) "$($widths[$i]) × 1"
  $faces=if($i -lt 6){'Front','Side','Back'}else{'Top','Front','Side'}
  for($j=0;$j -lt 3;$j++){
   $x=281+$j*296
   if($r -eq 0){Label ($x-22) 14 (@('正面','侧面','背面')[$j])}
   $h=190;$w=275
   if($i -lt 6 -and $j -eq 1){$h=@(190,190,64,190,166,155)[$i]}
   if($i -ge 6){
    Label ($x-22) ($y-101) (@('俯视','正面','侧面')[$j])
    $h=152
    if($j -eq 2 -or $i -eq 6){$w=152}
   }
   Place "Views/$n$($faces[$j])" $x ($y+5) $w $h
  }
 }
 Save-Panel "${key}Sheet"
}
Canvas 1080 1380
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
for($j=0;$j -lt 4;$j++){
 $x=246+231*$j
 Label ($x-15) 12 (@('北','东','南','西')[$j])
 for($r=0;$r -lt 8;$r++){
  $i=@(0,2,3,6,1,4,5,7)[$r];$n=$names[$i];$y=118+166*$r
  if(!$j){Label 14 ($y-14) $labels[$i]}
  $w=$widths[$i]*50
  $g.TranslateTransform($x,$y);$g.RotateTransform(90*$j)
  for($a=0;$a -lt $w;$a+=50){$g.DrawRectangle([Drawing.Pens]::DarkSlateGray,($a-$w/2),-25,50,50)}
  $g.ResetTransform()
  Place "Directions/$($n)_$($dirs[$j])" $x $y $w $w
  $g.TranslateTransform($x,$y);$g.RotateTransform(90*$j)
  function Mark-Spot([int]$u,[int]$v,[int]$dx,[int]$dy){
   $g.DrawEllipse([Drawing.Pens]::Orange,($u-17),($v-17),34,34)
   $g.FillEllipse([Drawing.Brushes]::Cyan,($u+$dx-4),($v+$dy-4),8,8)
  }
  switch($n){
   Dummy {Mark-Spot 0 50 0 -13}
   Weights {Mark-Spot -25 50 0 -13}
   Seats {Mark-Spot -25 0 0 13;Mark-Spot 25 0 0 13}
   Mat {Mark-Spot -25 0 13 0;Mark-Spot 25 0 -13 0}
   Lane {Mark-Spot 0 0 0 -13}
  }
  $g.ResetTransform()
 }
}
Save-Panel Positions
$font.Dispose()

