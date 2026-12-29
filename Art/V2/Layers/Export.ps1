$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$v=$PSScriptRoot
function Save-Layer($b,$name){
 $b.Save("$v/$name.png",[Drawing.Imaging.ImageFormat]::Png)
 $b.Dispose()
}
function Sheet($w,$h){return [Drawing.Bitmap]::new($w,$h)}
function Layer($src,$mask,$x0,$x1){
 $dst=Sheet $src.Width $src.Height
 for($x=$x0;$x -lt $x1;$x++){
  for($y=0;$y -lt $src.Height;$y++){
   if($mask.GetPixel($x,$y).A){$dst.SetPixel($x,$y,$src.GetPixel($x,$y))}
  }
 }
 return $dst
}
foreach($n in 'Wardrobe','Locker'){
 $wood=$n -eq 'Wardrobe'
 $h=if($wood){128}else{256}
 $left=if($wood){14}else{24}
 $path=if($wood){'../Personal/Home/Wardrobe'}else{'../Personal/Textures/Things/Building/RS/Locker'}
 $suffix=if($wood){'.png'}else{'_north.png'}
 $closed=[Drawing.Bitmap]::new("$v/$($path)Closed$suffix")
 $opened=[Drawing.Bitmap]::new("$v/$($path)Open$suffix")
 $mask=Sheet 128 $h
 $g=[Drawing.Graphics]::FromImage($mask)
 if($wood){$g.FillRectangle([Drawing.Brushes]::White,14,23,100,92)}
 else{$g.FillPolygon([Drawing.Brushes]::White,[Drawing.Point[]]@('24,42','30,37','98,37','104,42','104,222','98,229','30,229','24,222'))}
 $g.Dispose()
 $empty=$opened
 if($wood){
  $empty=Sheet 128 128
  $g=[Drawing.Graphics]::FromImage($empty)
  $g.InterpolationMode='HighQualityBicubic'
  $a=[Drawing.Bitmap]::new("$v/EmptySource.png")
  $g.DrawImage($a,[Drawing.Rectangle]::new(0,0,128,128));$a.Dispose();$g.Dispose()
  Save-Layer (Layer $opened $mask 0 128) WardrobeDisplay
 }
 $base=$closed.Clone()
 for($x=0;$x -lt 128;$x++){for($y=0;$y -lt $h;$y++){
 if($mask.GetPixel($x,$y).A){$base.SetPixel($x,$y,$empty.GetPixel($x,$y))}
 }}
 Save-Layer $base "${n}Base"
 Save-Layer (Layer $closed $mask 0 64) "${n}Left"
 Save-Layer (Layer $closed $mask 64 128) "${n}Right"
 Save-Layer $mask "${n}Mask"
 $closed.Dispose();$opened.Dispose();if($wood){$empty.Dispose()}
}
Copy-Item "$v/../Personal/Textures/Things/Building/RS/LockerBusy_north.png" "$v/LockerBusy.png" -Force
$points=@()
foreach($n in 'Rack','Armor'){
 $a=[Drawing.Bitmap]::new("$v/../Storage/${n}Front.png")
 $mask=Sheet $a.Width $a.Height
 $g=[Drawing.Graphics]::FromImage($mask)
 $centers=if($n -eq 'Rack'){121,229,337,445,552,660}else{246,608}
 $slot=0
 foreach($cx in $centers){
  $slot++
  $g.ResetTransform();$g.TranslateTransform($cx,0)
  if($n -eq 'Rack'){
   $g.FillRectangle([Drawing.Brushes]::White,-45,120,90,438)
   $g.CompositingMode='SourceCopy'
   $g.FillPolygon([Drawing.Brushes]::Transparent,[Drawing.Point[]]@('-32,133','-19,133','-19,163','-14,168','14,168','19,163','19,133','32,133','32,169','19,183','-19,183','-32,169'))
   $g.FillPolygon([Drawing.Brushes]::Transparent,[Drawing.Point[]]@('-45,482','-25,482','-18,523','18,523','25,482','45,482','45,559','-45,559'))
   $points+="$n,$slot,$cx,325,84,398"
  }else{
   $g.FillRectangle([Drawing.Brushes]::White,-157,196,314,378)
   $points+="$n,$slot,$cx,383,304,368"
  }
 }
 $g.Dispose()
 $fg=$a.Clone()
 for($x=0;$x -lt $a.Width;$x++){for($y=0;$y -lt $a.Height;$y++){
 if($mask.GetPixel($x,$y).A){$fg.SetPixel($x,$y,[Drawing.Color]::Transparent)}
 }}
 Save-Layer $fg "${n}Frame"
 Save-Layer $mask "${n}Mask"
 Save-Layer $a "${n}Base"
}
@('ID,Slot,CenterX,CenterY,MaxWidth,MaxHeight')+$points | Set-Content "$v/Anchors.csv"

