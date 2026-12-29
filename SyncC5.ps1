param([switch]$Verify)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$base="$PSScriptRoot/Build/ReadyShift/Textures/ReadyShift/C5"
if(!$Verify){[void][IO.Directory]::CreateDirectory($base)}
$assets=[ordered]@{}
foreach($kind in 'GunBench','MeleeBench','Repair','ThrowBench','TacticalBench','Return'){
 $dir=switch($kind){GunBench{'PrecisionTools'} TacticalBench{'Rapid'} Return{'ReturnRack'} default{'Workshops'}}
 $sub=if($kind -eq 'Return'){'Directions'}else{'Textures/Things/Building/RS'}
 foreach($v in 'north','east','south','west'){$assets["${kind}_$v"]="V2/$dir/$sub/${kind}_$v.png"}
 if($kind -eq 'Return'){
  $assets['ReturnIcon']='V2/ReturnRack/Icons/Return.png'
  foreach($m in 'WaitingL','WaitingR','ReadyL','ReadyR'){$assets[$m]="V2/ReturnRack/$m.png"}
 }else{
  $assets["${kind}Icon"]="V2/$dir/${kind}Icon.png"
  foreach($layer in Get-ChildItem "$PSScriptRoot/Art/V2/BenchLayers/$kind" -Filter *.png){
   if($layer.BaseName -ne 'Idle'){$assets[$kind+$layer.BaseName]="V2/BenchLayers/$kind/$($layer.Name)"}
  }
 }
}
$assets['Service']='V2/UI/Commands/Service.png'
foreach($name in 'Mend','Oil','Buff','Expired'){$assets[$name]="V2/UI/Care/$name.png"}
$manifest="$PSScriptRoot/Planning/C5-Assets.csv"
$rows=foreach($k in $assets.Keys){
 $src="$PSScriptRoot/Art/$($assets[$k])"
 $file="$base/$k.png"
 $im=[Drawing.Bitmap]::new($src)
 try{
 if($k -match '(Service|Mend|Oil|Buff|Expired)$' -and ($im.Width -ne 128 -or $im.Height -ne 128)){throw "$k UI size"}
 if($im.Width -lt 64 -or $im.Height -lt 64){throw "$k size"}
 $ink=$empty=0
 for($x=0;$x -lt $im.Width;$x+=7){for($y=0;$y -lt $im.Height;$y+=7){
 $alpha=$im.GetPixel($x,$y).A
 if($alpha -gt 80){$ink++}elseif($alpha -lt 10){$empty++}
 }}
 if($ink -lt 1 -or $empty -lt 1){throw "$k transparency"}
 }finally{$im.Dispose()}
 if(!$Verify){Copy-Item -LiteralPath $src -Destination $file}
 $hash=(Get-FileHash -LiteralPath $src).Hash
 if((Get-FileHash -LiteralPath $file).Hash -ne $hash){throw "$k version mismatch"}
 [pscustomobject]@{Name=$k;Source=$assets[$k];Hash=$hash}
}
if(!$Verify){$rows|Export-Csv $manifest -Encoding utf8BOM}
if(Compare-Object (Import-Csv $manifest) $rows -Property Name,Source,Hash){throw 'Manifest mismatch'}
"PASS C5: $($rows.Count) artwork files."
