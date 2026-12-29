$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
function Board($w,$h){
 $script:b=[Drawing.Bitmap]::new($w,$h)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='HighQuality'
}
function Save-Art($id){
 $g.Dispose()
 $b.Save("$v/$n/$id.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
function Part($id,$coords){
 Board 512 $h
 $path=[Drawing.Drawing2D.GraphicsPath]::new()
 $path.AddPolygon([Drawing.Point[]]$coords)
 $g.SetClip($path)
 $g.DrawImageUnscaled($a,0,0)
 $path.Dispose()
 Save-Art $id
}
function Stroke($col,$size,$x,$y,$u,$z){
 $p=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($col),$size)
 $g.DrawLine($p,[single]$x,[single]$y,[single]$u,[single]$z);$p.Dispose()
}
function Light($x,$y,$r,$col){
 $color=[Drawing.ColorTranslator]::FromHtml($col)
 for($j=4;$j -gt 0;$j--){
 $br=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(@(0,255,80,36,16)[$j],$color))
 $d=$r*$j
 $g.FillEllipse($br,[single]($x-$d),[single]($y-$d),[single](2*$d),[single](2*$d));$br.Dispose()
 }}
function Sweep($x,$y,$w){
 for($j=1;$j -lt 24;$j++){
 $p=[Drawing.Pen]::new([Drawing.Color]::FromArgb((92-4*$j),0,248,245),1)
 $g.DrawLine($p,$x,($y-$j),($x+$w),($y-$j));$p.Dispose()
 }
 Stroke '#AEFFFF' 2 $x $y ($x+$w) $y
 Light $x $y 2 '#46FFF7';Light ($x+$w) $y 2 '#46FFF7'
}
$rand=[Random]::new(123)
foreach($n in 'GunBench','MeleeBench','Repair','ThrowBench','TacticalBench'){
 [void][IO.Directory]::CreateDirectory("$v/$n")
 $folder=switch($n){GunBench{'PrecisionTools'} TacticalBench{'Rapid'} default{'Workshops'}}
 $a=[Drawing.Bitmap]::new("$v/../$folder/Textures/Things/Building/RS/${n}_north.png")
 $h=$a.Height
 $a.Save("$v/$n/Idle.png",[Drawing.Imaging.ImageFormat]::Png)
 if($n -eq 'Repair'){
  $pts='37,280 49,277 51,247 60,237 40,218 40,193 65,192 82,207 81,199 111,197 121,207 121,218 150,216 195,245 194,260 180,275 149,264 131,282 120,282 120,304 135,304 150,322 177,314 187,324 185,341 151,359 119,359 119,374 109,386 81,384 81,372 62,389 39,388 39,359 60,340 51,333 51,316 36,315' -split ' '
  Part Left $pts
  Part Right ($pts | ForEach-Object {$xy=$_ -split ',';"$(511-[int]$xy[0]),$($xy[1])"})
 }
 if($n -eq 'GunBench'){
  Part Brush ('49,96 79,96 88,98 132,97 136,103 132,110 84,110 78,112 49,112' -split ' ')
  Part Vise ('73,125 83,125 89,132 90,144 93,144 93,122 104,122 104,178 93,178 93,156 88,156 88,168 82,174 73,174' -split ' ')
 }
 if($n -eq 'MeleeBench'){
  Board 512 $h
  $g.DrawImageUnscaled($a,0,0)
  Save-Art Base
  Board 512 $h
  $p=[Drawing.Drawing2D.GraphicsPath]::new()
  $p.AddEllipse(95,129,32,33);$g.SetClip($p);$g.DrawImageUnscaled($a,0,0);$p.Dispose()
  Save-Art Hub
 }else{
  Board 512 $h
  $g.DrawImageUnscaled($a,0,0)
  if($n -eq 'Repair'){
   $back=[Drawing.Bitmap]::new("$v/RepairBacking.png")
   $g.SetClip([Drawing.Rectangle]::new(32,185,448,212))
   $g.DrawImage($back,[Drawing.Rectangle]::new(0,0,512,512));$g.ResetClip();$back.Dispose()
  }
  if($n -eq 'GunBench'){
   foreach($rect in @(@(48,95,90,18,145,95),@(73,119,36,62,124,119))){
   $g.DrawImage($a,[Drawing.Rectangle]::new($rect[0],$rect[1],$rect[2],$rect[3]),$rect[4],$rect[5],$rect[2],$rect[3],[Drawing.GraphicsUnit]::Pixel)
   }
   $g.FillPolygon([Drawing.Brushes]::Black,[Drawing.Point[]]('69,116 104,116 112,124 112,175 104,183 69,183' -split ' '))
   $g.FillPolygon([Drawing.Brushes]::DarkSlateGray,[Drawing.Point[]]('72,119 103,119 109,125 109,173 103,180 72,180' -split ' '))
   $g.FillRectangle([Drawing.Brushes]::Black,73,127,33,45)
   foreach($y in 132,165){Stroke '#75787C' 4 73 $y 104 $y}
   Stroke '#14171B' 11 69 149 94 149
   Stroke '#B2B1AF' 6 69 149 94 149
   Stroke '#202125' 3 72 125 72 174
  }
  Save-Art Base
 }
 Board 512 $h
 $x=if($n -eq 'Repair'){257}else{255}
 $y=if($n -eq 'Repair'){131}else{89}
 for($j=0;$j -lt 72;$j++){
  $p=[Drawing.Pen]::new([Drawing.Color]::FromArgb([int](47*(1-$j/72)),180,241,255),1)
  $g.DrawLine($p,($x-38-$j),($y+$j),($x+38+$j),($y+$j));$p.Dispose()
 }
 Stroke '#18383E' 6 ($x-37) $y ($x+37) $y
 Stroke '#C7FBFF' 3 ($x-36) $y ($x+36) $y
 Save-Art Lamp
 $a.Dispose()
 Board 2048 ($h*4)
 for($i=0;$i -lt 16;$i++){
  $g.ResetTransform();$g.TranslateTransform((512*($i%4)),($h*[math]::Floor($i/4)))
  $t=$i/16
  $s=[math]::Sin($t*6.283)
  $cx=if($n -eq 'Repair'){370}else{356}
  $cy=if($n -eq 'Repair'){54}else{47}
  Light ($cx-26+52*$t) ($cy+11) 2 '#44FFFF'
  switch($n){
   GunBench{
    for($k=0;$k -lt 12;$k++){
     $x=332+4*$k
     Stroke '#42FFEE' 2 $x 54 $x (52-11*[math]::Abs([math]::Sin($k*0.61+6.283*$t)))
    }
    Light 98 149 2 '#FFCD56'
   }
   MeleeBench{
    foreach($r in 21,28,31){
     $p=[Drawing.Pen]::new([Drawing.Color]::FromArgb(156,255,248,218),1.6)
     $g.DrawArc($p,(111-$r),(145-$r),($r*2),($r*2),[int]($i*45+$r*31),59);$p.Dispose()
    }
    if($i -in 2..6 -or $i -in 10..13){
     Light 146 149 5 '#FFB328'
     for($j=0;$j -lt 14;$j++){
      $x=$rand.Next(3,59);$y=$rand.Next(-31,32)
      Stroke (@('#FFE6A3','#FF912F','#FFCB4F')[$j%3]) 1.5 (146+$x) (149+$y) (146+$x*1.32) (149+$y*1.32)
     }
    }
   }
   Repair{Sweep 159 (182+[int](207*$t)) 194}
   ThrowBench{
    $x=@(114,174,114,174)[[int][math]::Floor($i/4)]
    $y=if($i -lt 8){125}else{176}
    if($i -lt 12){Light $x $y 4 '#65FFBC';$g.DrawEllipse([Drawing.Pens]::Aquamarine,($x-24),($y-24),48,48)}
    Sweep 249 (123+[int](72*$t)) 196
   }
   TacticalBench{
    for($k=0;$k -lt 23;$k++){
     Stroke '#65FFFA' 1.5 (60+$k) (131+4*[math]::Sin($k*.55+$t*6.283)) (61+$k) (131+4*[math]::Sin(($k+1)*.55+$t*6.283))
    }
    Light 386 163 2 '#3BFFD0';Light 417 163 2 '#3BFFD0'
    Light 448 (129+32*$t) 3 '#FFCE32'
   }
  }
 }
 Save-Art FX
}

