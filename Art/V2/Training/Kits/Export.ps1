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

$names='RangeKit','SparKit','Court'
$dirs='north','east','south','west'
$cuts=@(@(40,775,803,995,1010,1740,95,813),@(18,792,810,998,1010,1762,68,814),@(2,856,862,1420,1440,1616,227,742))
for($i=0;$i -lt 3;$i++){
 $n=$names[$i];$q=$cuts[$i]
 $src=if($i -eq 1){'SparClean'}else{$n}
 $a=[Drawing.Bitmap]::new("$v/$src.png")
 "$n $($a.Width)x$($a.Height) $($a.GetPixel(0,0).A)"
 $faces=if($i -eq 2){'Top','Front','Side'}else{'Front','Side','Back'}
 for($j=0;$j -lt 3;$j++){
  $k=$j*2;$y=$q[6];$bottom=$q[7]
  if($i -eq 2 -and $j){$y=463;$bottom=514}
  $im=$a.Clone([Drawing.Rectangle]::new($q[$k],$y,($q[$k+1]-$q[$k]),($bottom-$y)),$a.PixelFormat)
  $im.Save("$v/Views/$n$($faces[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
  $im.Dispose()
 }
 $a.Dispose()
 Canvas 128 128
 Place "Views/$n$($faces[0])" 64 64 126 126
 Save-Panel "Icons/$n"
 for($j=0;$j -lt 4;$j++){
  if($i -eq 2){
   Canvas 640 384
   Place Views/CourtTop 320 192 640 384
   $g.Dispose()
   $b.RotateFlip([Drawing.RotateFlipType]$j)
  }else{
   Canvas 128 128
   $face=@('Front','Side','Back','Side')[$j]
   Place "Views/$n$face" 64 64 128 128
   $g.Dispose()
   if($j -eq 3){$b.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)}
  }
  $b.Save("$v/Directions/$($n)_$($dirs[$j]).png",[Drawing.Imaging.ImageFormat]::Png)
  $b.Dispose()
 }
}
$font=[Drawing.Font]::new('Microsoft YaHei',14)
Canvas 1030 868
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
for($i=0;$i -lt 3;$i++){
 $n=$names[$i];$y=160+280*$i
 $g.DrawString(@('靶场器材台','近战器材台','持械对练场')[$i],$font,[Drawing.Brushes]::LightSteelBlue,12,$y)
 $faces=if($i -eq 2){'Top','Front','Side'}else{'Front','Side','Back'}
 for($j=0;$j -lt 3;$j++){
  $x=287+290*$j
  $g.DrawString(@{Front='正面';Back='背面';Side='侧面';Top='俯视'}[$faces[$j]],$font,[Drawing.Brushes]::LightSteelBlue,($x-22),($y-151))
  $w=if($i -eq 2 -and $j -eq 2){156}else{272}
  Place "Views/$n$($faces[$j])" $x $y $w 236
 }
}
Save-Panel Sheet
Canvas 1200 1000
$g.Clear([Drawing.Color]::FromArgb(19,28,35))
for($j=0;$j -lt 4;$j++){
 $x=150+300*$j
 $g.DrawString(@('北','东','南','西')[$j],$font,[Drawing.Brushes]::White,($x-10),10)
 for($i=0;$i -lt 3;$i++){
  $y=@(192,496,820)[$i];$n=$names[$i]
  $w=if($i -eq 2){232}else{104}
  Place "Directions/$($n)_$($dirs[$j])" $x $y $w $w
  $g.TranslateTransform($x,$y);$g.RotateTransform(90*$j)
  if($i -eq 2){
   foreach($u in -53,53){
    $g.DrawEllipse([Drawing.Pens]::White,($u-18),-18,36,36)
    $g.FillEllipse([Drawing.Brushes]::Cyan,($u-[math]::Sign($u)*13-4),-4,8,8)
   }
  }else{
   $g.DrawRectangle([Drawing.Pens]::Orange,-44,55,88,88)
   $g.FillEllipse([Drawing.Brushes]::SlateGray,-24,75,48,48)
   $g.FillEllipse([Drawing.Brushes]::Cyan,-5,77,10,10)
  }
  $g.ResetTransform()
 }
}
Save-Panel Positions


