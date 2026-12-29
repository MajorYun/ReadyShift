param([switch]$Verify)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$base="$PSScriptRoot/Build/ReadyShift/Textures/ReadyShift/C4"
if(!$Verify){[void][IO.Directory]::CreateDirectory($base)}
$assets=[ordered]@{}
foreach($kind in 'Mat','Court','Seats'){
 $dir='V2/Training'
 if($kind -eq 'Court'){$dir+='/Kits'}
 foreach($v in 'north','east','south','west'){$assets["${kind}_$v"]="$dir/Directions/${kind}_$v.png"}
 $assets["${kind}Icon"]="$dir/Icons/$kind.png"
}
$assets['Coach']='V2/UI/Roles/Coach.png'
foreach($name in 'Duel','Watch'){$assets[$name]="V2/UI/Courses/$name.png"}
$manifest="$PSScriptRoot/Planning/C4-Assets.csv"
$rows=foreach($k in $assets.Keys){
 $src="$PSScriptRoot/Art/$($assets[$k])"
 $file="$base/$k.png"
 $im=[Drawing.Bitmap]::new($src)
 try{
 if($k -match '(Icon|Coach|Duel|Watch)$' -and ($im.Width -ne 128 -or $im.Height -ne 128)){throw "$k UI size"}
 if($im.Width -lt 64 -or $im.Height -lt 64){throw "$k size"}
 $ink=$empty=0
 for($x=0;$x -lt $im.Width;$x+=7){for($y=0;$y -lt $im.Height;$y+=7){
 $alpha=$im.GetPixel($x,$y).A
 if($alpha -gt 80){$ink++}elseif($alpha -lt 10){$empty++}
 }}
 if($ink -lt 8 -or $empty -lt 1){throw "$k transparency"}
 }finally{$im.Dispose()}
 if(!$Verify){Copy-Item -LiteralPath $src -Destination $file}
 $hash=(Get-FileHash -LiteralPath $src).Hash
 if((Get-FileHash -LiteralPath $file).Hash -ne $hash){throw "$k version mismatch"}
 [pscustomobject]@{Name=$k;Source=$assets[$k];Hash=$hash}
}
if(!$Verify){$rows|Export-Csv $manifest -Encoding utf8BOM}
if(Compare-Object (Import-Csv $manifest) $rows -Property Name,Source,Hash){throw 'Manifest mismatch'}
"PASS C4: $($rows.Count) artwork files."
