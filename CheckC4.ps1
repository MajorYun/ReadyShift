param([switch]$WithMods)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/SyncC4.ps1" -Verify
$g='D:/Steam/steamapps/common/RimWorld'
foreach($file in 'D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll',"$g/UnityStubs.dll","$g/Assembly-CSharp.dll"){[void][Reflection.Assembly]::LoadFrom($file)}
$root=Join-Path $PSScriptRoot 'Build/ReadyShift'
$asm=[Reflection.Assembly]::LoadFrom("$root/Assemblies/ReadyShift.dll")
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
function Assert-Drill($ok,$label){if(!$ok){throw $label}}
$pack=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ModContentPack])
$handler=[Verse.ModAssemblyHandler]::new($pack)
[Verse.ModContentPack].GetField('assemblies').SetValue($pack,$handler)
[Verse.ModAssemblyHandler].GetField("loadedAssemblies","Public,NonPublic,Instance").GetValue($handler).Add($asm)
[Verse.LoadedModManager]::RunningModsListForReading.Add($pack)
try{
 foreach($kind in 'JobDriver_Spar','DrillStation'){[void][Verse.ParseHelper]::FromString[type]("ReadyShift.$kind")}
}finally{[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)}
[xml]$xml=Get-Content -Raw "$root/Defs/Sparring.xml"
$job=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.JobDef]($xml.Defs.JobDef,$false)
Assert-Drill ($job.driverClass -eq [ReadyShift.JobDriver_Spar]) 'driver'
Assert-Drill ($xml.Defs.ThingDef.Count -eq 3) 'count'
foreach($node in $xml.Defs.ThingDef){
 $d=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
 Assert-Drill ([Verse.ThingDef].GetField('thingClass').GetValue($d) -eq [ReadyShift.DrillStation]) 'type'
 $size=[Verse.ThingDef].GetField('size').GetValue($d)
 foreach($i in 0..3){
  $rot=[Verse.Rot4]::new([int]$i)
  $rect=[Verse.GenAdj]::OccupiedRect([Verse.IntVec3]::Zero,$rot,$size)
  $court=$node.defName -eq 'RS_Court'
  $a=[ReadyShift.DrillStation]::Spot([Verse.IntVec3]::Zero,$rot,$court,$false)
  $b=[ReadyShift.DrillStation]::Spot([Verse.IntVec3]::Zero,$rot,$court,$true)
  $distance=if($court){4}else{1}
  Assert-Drill ($rect.Contains($a) -and $rect.Contains($b) -and (($a.x-$b.x)*($a.x-$b.x)+($a.z-$b.z)*($a.z-$b.z)) -eq $distance) "stand $($node.defName) $i"
  $side=@('north','east','south','west')[$i]
  $image=[Drawing.Bitmap]::new("$root/Textures/$($node.graphicData.texPath)_$side.png")
  try{Assert-Drill ($image.Width -eq 128*$rect.Width -and $image.Height -eq 128*$rect.Height) "footprint $($node.defName) $side"}finally{$image.Dispose()}
 }
}
foreach($level in 0..20){foreach($coach in 0..20){
 $expected=if($coach -ge 8 -and $coach -gt $level){[float]1.1}else{1}
 Assert-Drill ([ReadyShift.JobDriver_Spar]::Guidance($level,$coach) -eq $expected) 'coach'
}}
foreach($n in 0,1,600,2499,2500,2501){
 foreach($delta in 1,5,30,2500){
  Assert-Drill ([ReadyShift.JobDriver_Spar]::Credit($n,$delta,$false) -eq 0) 'absent'
  Assert-Drill ([ReadyShift.JobDriver_Spar]::Credit($n,$delta,$true) -eq [math]::Max(0,[math]::Min($delta,2500-$n))) 'credit'
 }
}
function New-Stub($type){[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)}
$x=[ReadyShift.Session]::new()
$y=[ReadyShift.Session]::new()
$x.site=New-Stub ([ReadyShift.DrillStation]);$y.site=New-Stub ([ReadyShift.DrillStation])
$x.bench=New-Stub ([ReadyShift.DrillStation])
$fields='pawn','partner','coach','watch'
foreach($f in $fields){$x.$f=New-Stub ([Verse.Pawn]);$y.$f=New-Stub ([Verse.Pawn])}
Assert-Drill (!$x.Conflicts($y)) 'different'
foreach($f in $fields){foreach($v in $fields){
 $old=$y.$v;$y.$v=$x.$f
 Assert-Drill ($x.Conflicts($y) -and $y.Conflicts($x)) "$f vs $v"
 $y.$v=$old
}}
$y.bench=$x.bench
Assert-Drill ($x.Conflicts($y)) 'shared bench'
$y.hour=8
Assert-Drill (!$x.Conflicts($y)) 'hours'
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/Sparring.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Sparring.xml"
Assert-Drill (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'locale'
$code=(Get-Content "$PSScriptRoot/Source/Sparring.cs","$PSScriptRoot/Source/SparWindow.cs" -Raw) -join ' '
foreach($m in [regex]::Matches($code,'\bL\("([A-Za-z]+)"\)')){Assert-Drill ($en.LanguageData.ChildNodes.Name -contains ('RSC4_'+$m.Groups[1].Value)) $m.Value}
"PASS C4 XML, 24 positions, 441 coaching levels, 48 timing checks, 16 role overlaps, bench lock, $($en.LanguageData.ChildNodes.Count) locale pairs."
$bridge=$asm.GetType('ReadyShift.TrainingMods')
$flags='NonPublic,Static'
if($WithMods){
 $ws="D:/Steam/steamapps/workshop/content/294100"
 $am=[Reflection.Assembly]::LoadFrom("$ws/2944488802/1.7/Assemblies/zAnimationMod.dll")
 $vse=[Reflection.Assembly]::LoadFrom("$ws/3400246558/1.7/Assemblies/VSE.dll")
 $make=$am.GetType('AM.Buildings.Building_DuelSpot').GetMethod('MakeDuelJob',[type[]]@([Verse.Pawn],[bool]))
 Assert-Drill ($make.ReturnType -eq [Verse.AI.Job]) 'AM job factory'
 Assert-Drill ($null -ne $vse.GetType('VSE.ExpertiseTracker').GetProperty('AllExpertise')) 'VSE list'
 Assert-Drill ($null -ne $vse.GetType('VSE.ExpertiseRecord').GetField('def')) 'VSE record'
 Assert-Drill ($null -ne $vse.GetType('VSE.Expertise.ExpertiseDef').GetField('skill')) 'VSE skill'
}
foreach($n in 'allowed','tracker'){
 $found=$bridge.GetField($n,$flags).GetValue($null)
 Assert-Drill (($null -ne $found) -eq [bool]$WithMods) "bridge $n"
}
"PASS C4 optional assembly discovery, AM and VSE loaded = $([bool]$WithMods)"

$id=7000
$file=Join-Path $env:TEMP ("rs-c4-"+[guid]::NewGuid()+'.xml')
try{
 foreach($f in 'pawn','partner','watch','coach','site','bench'){
  $id++
  $def=New-Stub ([Verse.ThingDef])
  [Verse.Def].GetField('defName').SetValue($def,"Test$f")
  [Verse.Thing].GetField('def').SetValue($x.$f,$def)
  [Verse.Thing].GetField('thingIDNumber').SetValue($x.$f,$id)
 }
 [Verse.Scribe]::saver.InitSaving($file,'session')
 $x.ExposeData()
 [Verse.Scribe]::saver.FinalizeSaving()
 [xml]$doc=Get-Content $file -Raw
 foreach($f in 'pawn','partner','watch','coach','site','bench'){
  $target=[Verse.Thing].GetMethod('GetUniqueLoadID').Invoke($x.$f,$null)
  Assert-Drill ($doc.session.$f -eq $target) "save $f"
 }
 "PASS C4 Scribe: both trainees, coach, viewer, station and bench IDs."
}finally{if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}}
