param([switch]$Verify)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$base="$PSScriptRoot/Build/ReadyShift/Textures/ReadyShift/C2"
if(!$Verify){[void][IO.Directory]::CreateDirectory($base)}
$assets=[ordered]@{}
foreach($kind in 'Rack','Blades','Armor','Station','Crate'){
 foreach($v in 'Front','Side','Back','Icon'){$assets["$kind$v"]="V2/Storage/$kind$v.png"}
}
foreach($name in 'Depot','Muster'){$assets[$name]="V2/UI/Commands/$name.png"}
foreach($name in 'Dress','Rally','ReturnKit'){$assets[$name]="V2/UI/Actions/$name.png"}
$manifest="$PSScriptRoot/Planning/C2-Assets.csv"
$rows=foreach($k in $assets.Keys){
 $src="$PSScriptRoot/Art/$($assets[$k])"
 $file="$base/$k.png"
 $im=[Drawing.Bitmap]::new($src)
 try{
 if($k -match '(Icon|Muster|Depot|Dress|Rally|ReturnKit)$' -and ($im.Width -ne 128 -or $im.Height -ne 128)){throw "$k UI size"}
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
"PASS C2: $($rows.Count) artwork files."
