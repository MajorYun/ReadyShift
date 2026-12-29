$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
function Start-Art($id){
 $script:id=$id
 [void][IO.Directory]::CreateDirectory("$v/$id")
 $file=switch($id){Court{'Kits/Views/CourtTop'} Mat{'Views/MatTop'} Lane{'Views/LaneTop'} default{"Views/${id}Front"}}
 $script:a=[Drawing.Bitmap]::new("$v/../$file.png")
 $a.Save("$v/$id/Idle.png",[Drawing.Imaging.ImageFormat]::Png)
}
function Layer{
 $script:b=[Drawing.Bitmap]::new($a.Width,$a.Height)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.InterpolationMode='HighQualityBicubic'
}
function Save-Art($name){
 $g.Dispose();$b.Save("$v/$id/$name.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()
}
function Clip-Part($name,$shape){
 Layer
 $p=[Drawing.Drawing2D.GraphicsPath]::new()
 $p.AddPolygon([Drawing.Point[]]($shape -split ' '))
 $g.SetClip($p);$g.DrawImageUnscaled($a,0,0);$p.Dispose()
 Save-Art $name
}
function Pen($color,$w){return [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($color),$w)}
Start-Art Target
Clip-Part Plate '76,22 96,5 179,5 197,22 197,87 184,102 184,107 204,123 233,123 266,151 266,197 254,213 254,321 222,353 52,353 18,320 18,213 6,197 6,151 39,123 69,123 89,107 89,101 75,87'
Clip-Part Base '90,349 182,349 182,362 194,365 205,387 225,387 248,418 248,451 224,463 49,463 24,451 24,418 47,387 68,387 80,365 90,362'
Layer
$g.FillEllipse([Drawing.Brushes]::LightYellow,114,214,44,44)
foreach($r in 44,71){$p=Pen '#FFF4AB' 7;$g.DrawEllipse($p,(136-$r),(236-$r),(2*$r),(2*$r));$p.Dispose()}
Save-Art Hit
$a.Dispose()
Start-Art Rail
Clip-Part Carriage '221,44 246,17 396,17 420,44 420,54 405,60 405,105 383,134 348,134 331,115 309,115 292,134 253,134 236,106 236,61 221,56'
Layer
$g.DrawImageUnscaled($a,0,0)
$g.CompositingMode='SourceCopy'
foreach($x in 218,323){
 $g.SetClip([Drawing.Rectangle]::new($x,10,105,125))
 $g.DrawImageUnscaled($a,($x-100),0)
 $g.ResetClip()
}
Save-Art Base
$a.Dispose()
Start-Art Dummy
Clip-Part Body '125,27 144,8 219,8 237,27 237,101 221,113 222,119 246,124 267,140 279,135 331,135 348,144 356,164 356,192 346,208 331,215 267,211 253,228 254,281 244,304 222,317 145,317 119,304 106,282 106,230 94,211 30,215 12,207 6,185 6,157 19,138 93,135 101,140 119,126 141,118 141,113 125,101'
Clip-Part Spring '144,312 220,312 220,327 212,329 213,373 209,384 151,384 148,330 143,327'
Clip-Part Base '148,373 150,381 213,381 215,373 252,378 269,385 287,407 287,451 265,463 100,463 75,451 75,405 93,383'
$a.Dispose()
Start-Art Weights
Layer
$g.DrawImageUnscaled($a,0,0)
$g.CompositingMode='SourceCopy'
$g.FillRectangle([Drawing.Brushes]::Transparent,261,87,126,65)
$g.DrawImage($a,[Drawing.Rectangle]::new(261,152,126,21),200,153,4,21,[Drawing.GraphicsUnit]::Pixel)
Save-Art Base
Clip-Part Free '261,121 282,102 368,102 387,121 387,158 373,173 278,173 261,158'
$a.Dispose()
Start-Art Stop
$damage=[Drawing.Bitmap]::new("$v/DamageSource.png")
foreach($name in 'Worn','Broken'){
 Layer
 $g.DrawImageUnscaled($a,0,0)
 $g.SetClip([Drawing.Rectangle]::new(64,80,314,276))
 if($name -eq 'Worn'){$p=[Drawing.Drawing2D.GraphicsPath]::new();$p.AddPolygon([Drawing.Point[]]("64,80 378,80 378,165 64,202" -split " "));$g.SetClip($p);$p.Dispose()}
 $g.DrawImage($damage,[Drawing.Rectangle]::new(0,0,440,429))
 Save-Art $name
}
$damage.Dispose();$a.Dispose()
Start-Art Lane
foreach($n in 'Busy','Active'){
 Layer
 $color=if($n -eq 'Busy'){'#FFC244'}else{'#51FFEE'}
 $p=Pen $color 10
 foreach($x in 58,329){$g.DrawLine($p,$x,123,$x,267)}
 if($n -eq 'Active'){$g.DrawLines($p,[Drawing.Point[]]('135,109 194,51 253,109' -split ' '))}
 $p.Dispose();Save-Art $n
}
$a.Dispose()
foreach($n in 'Mat','Court','Seats'){
 Start-Art $n
 foreach($side in 'Left','Right'){
  $left=$side -eq 'Left'
  Layer
  $color=if($left){'#FFAC35'}else{'#69DAFF'}
  if($n -eq 'Seats'){
   $x=if($left){169}else{392}
   $p=Pen '#111922' 19;$g.DrawLine($p,($x-45),215,($x+45),215);$p.Dispose()
   $p=Pen '#72FFF3' 9;$g.DrawLine($p,($x-39),215,($x+39),215);$p.Dispose()
  }else{
   $x=if($n -eq 'Mat'){if($left){129}else{476}}else{if($left){234}else{622}}
   $y=[int]($a.Height/2);$r=if($n -eq 'Mat'){64}else{79}
   $p=Pen $color 9
   foreach($angle in 12,102,192,282){$g.DrawArc($p,($x-$r),($y-$r),($r*2),($r*2),$angle,66)}
   $p.Dispose()
  }
  Save-Art $side
 }
 $a.Dispose()
}


