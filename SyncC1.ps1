param([switch]$Verify)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$art="$PSScriptRoot/Art"
$base="$PSScriptRoot/Build/ReadyShift/Textures/ReadyShift/C1"
$inputs=[ordered]@{}
foreach($dir in 'north','east','south','west'){$inputs["Table_$dir"]="V2/Textures/Things/Building/RS/Table_$dir.png"}
$inputs.WardrobeClosed='V2/Personal/Home/WardrobeClosed.png'
$inputs.WardrobeOpen='V2/Personal/Home/WardrobeOpen.png'
foreach($k in 'LockerClosed','LockerOpen','LockerBusy'){
 foreach($dir in 'north','east','south','west'){
  $key="${k}_$dir"
  $inputs[$key]="V2/Personal/Textures/Things/Building/RS/$key.png"
 }
}
foreach($k in 'HomeIcon','LockerIcon','HomeSide','HomeBack','LockerSide','LockerBack'){$inputs[$k]="V2/Storage/$k.png"}
$inputs.TableIcon='V2/TableIcon.png'
$inputs.Overview='V1/Textures/Overview.png'
$inputs.Holo='V1/Textures/Holo.png'
foreach($k in 'Overview','Link','Ready','Missing','Reserved','Busy','Unreachable'){
 $group=if($k -in 'Overview','Link'){'Commands'}else{'Status'}
 $candidate="V2/UI/$group/$k.png"
 if(Test-Path -LiteralPath "$art/$candidate"){$inputs[$k]=$candidate}
}
function New-Symbol([string]$name){
 $canvas=[Drawing.Bitmap]::new(128,128)
 $g=[Drawing.Graphics]::FromImage($canvas)
 $g.SmoothingMode='AntiAlias'
 $g.TranslateTransform(64,64)
 $g.RotateTransform(-43)
 foreach($x in -26,26){
  $path=[Drawing.Drawing2D.GraphicsPath]::new()
  $path.AddArc($x-32,-21,42,42,90,180)
  $path.AddArc($x-10,-21,42,42,270,180)
  $path.CloseFigure()
  foreach($width in 21,14,6){
   $color=if($width -eq 21){'#08111B'}elseif($width -eq 14){'#537383'}else{'#DAF4F6'}
   $p=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($color),$width)
   $g.DrawPath($p,$path);$p.Dispose()
  }
  $path.Dispose()
 }
 foreach($width in 18,10){
  $color=if($width -eq 18){'#071E28'}else{'#41E9FC'}
  $p=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($color),$width)
  $p.StartCap=$p.EndCap='Round'
  $g.DrawLine($p,-24,0,24,0);$p.Dispose()
 }
 $g.Dispose()
 $canvas.Save($name,[Drawing.Imaging.ImageFormat]::Png)
 $canvas.Dispose()
}
if(!$Verify){[void][IO.Directory]::CreateDirectory($base)}
$records=foreach($k in $inputs.Keys){
 $path="$art/$($inputs[$k])"
 $b=[Drawing.Bitmap]::new($path)
 $size=if($k.StartsWith('Table_')){1024}elseif($k -eq 'TableIcon'){256}elseif($k -eq 'Holo'){640}else{128}
 try{
 $w=$h=$size
 if($k -match '^Locker.*_(north|south)$'){$h=256}
 if($k -match '^Locker.*_(east|west)$'){$w=256}
 if($k -match '^(Home|Locker)(Side|Back)$'){
  if($b.Height -lt 128 -or $b.Width -lt 80 -or $b.Width -gt $b.Height){throw "Unexpected storage view: $path"}
  $w=$b.Width;$h=$b.Height
 }
 if($b.Width -ne $w -or $b.Height -ne $h -or $b.GetPixel(0,0).A -gt 20){throw "C1 size or alpha: $path"}
 $ink=0
 for($x=0;$x -lt $w;$x+=2){for($y=0;$y -lt $h;$y+=2){if($b.GetPixel($x,$y).A -gt 32){$ink++}}}
 if($ink -lt 10){throw "Empty: $path"}
 }finally{$b.Dispose()}
 [pscustomobject]@{Name=$k;Source=$inputs[$k];Hash=(Get-FileHash -LiteralPath $path).Hash}
}
foreach($r in $records){
 $out="$base/$($r.Name).png"
 if(!$Verify){Copy-Item -LiteralPath "$art/$($r.Source)" -Destination $out}
 if((Get-FileHash -LiteralPath $out).Hash -ne $r.Hash){throw "C1 mismatch: $out"}
}
if(!$inputs.Contains('Link')){
 if(!$Verify){New-Symbol "$base/Link.png"}
 $records+=[pscustomobject]@{Name='Link';Source='SyncC1.ps1';Hash=(Get-FileHash -LiteralPath "$base/Link.png").Hash}
}
$manifest="$PSScriptRoot/Planning/C1-Assets.csv"
if(!$Verify){$records|Export-Csv -LiteralPath $manifest -Encoding utf8BOM}
if(Compare-Object (Import-Csv $manifest) $records -Property Name,Source,Hash){throw 'C1 art changed. Sync again.'}
"PASS C1 assets: $($records.Count) linked. Link: $(($records|Where-Object Name -eq Link).Source)"

