$ErrorActionPreference='Stop'
& "$PSScriptRoot/SyncC3.ps1" -Verify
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
 foreach($kind in 'JobDriver_Drill','DrillStation'){[void][Verse.ParseHelper]::FromString[type]("ReadyShift.$kind")}
}finally{[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)}
[xml]$xml=Get-Content -Raw "$root/Defs/Drill.xml"
$job=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.JobDef]($xml.Defs.JobDef,$false)
Assert-Drill ($job.driverClass -eq [ReadyShift.JobDriver_Drill]) 'driver'
Assert-Drill ($xml.Defs.ThingDef.Count -eq 8) 'count'
foreach($node in $xml.Defs.ThingDef){
 $d=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
 Assert-Drill ([Verse.ThingDef].GetField('thingClass').GetValue($d) -eq [ReadyShift.DrillStation]) 'type'
 $size=[Verse.ThingDef].GetField('size').GetValue($d)
 foreach($i in 0..3){
  $rot=[Verse.Rot4]::new([int]$i)
  $rect=[Verse.GenAdj]::OccupiedRect([Verse.IntVec3]::Zero,$rot,$size)
  if($node.hasInteractionCell){
   $spot=[Verse.IntVec3Utility]::RotatedBy([Verse.ThingDef].GetField('interactionCellOffset').GetValue($d),$rot)
   Assert-Drill (!$rect.Contains($spot) -and $rect.Contains([Verse.IntVec3]::op_Addition($spot,$rot.FacingCell))) "station $($node.defName) $i"
  }
  $side=@('north','east','south','west')[$i]
  $image=[Drawing.Bitmap]::new("$root/Textures/$($node.graphicData.texPath)_$side.png")
  try{Assert-Drill ($image.Width -eq 128*$rect.Width -and $image.Height -eq 128*$rect.Height) "footprint $($node.defName) $side"}finally{$image.Dispose()}
 }
}
$k=[ReadyShift.Kit]::new()
$c=$k.training
foreach($i in 1..5){
 $n=$c.Apply("Lift",2500,($i*2500))
 $expected=if($i -le 2){2500}elseif($i -le 4){625}else{0}
 Assert-Drill ($n -eq $expected) "credit $i"
}
Assert-Drill ($c.hours -eq 2.5 -and $c.streak -eq 1) 'day'
foreach($i in 1..6){[void]$c.Apply('Aim',2500,($i*60000+2500))}
Assert-Drill ($c.hours -eq 4 -and $c.Steps(420000) -eq 5 -and $c.Steps(480000) -eq 4 -and $c.Steps(780000) -eq 0) 'decay'
Assert-Drill ([ReadyShift.Conditioning]::Multiplier(1,$true,8) -eq [float]1.05 -and [ReadyShift.Conditioning]::Multiplier(-1,$true,5) -eq -1 -and [ReadyShift.Conditioning]::Multiplier(1,$false,4) -eq 1) 'immune'
$c.hours=30
Assert-Drill ($c.Capacity(35) -eq 2) '30h'
$c.hours=90
Assert-Drill ($c.Capacity(35) -eq 3 -and $c.Capacity(10) -le 1.201) '90h'
$s=[ReadyShift.Session]::new();$t=[ReadyShift.Session]::new()
$s.hour=$t.hour=9;$s.last=700;$s.paused=$true
$t.pawn=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.Pawn])
Assert-Drill ($s.Conflicts($t)) 'seat'
$t.site=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([ReadyShift.DrillStation])
Assert-Drill (!$s.Conflicts($t)) 'separate'
$t.pawn=$null
Assert-Drill ($s.Conflicts($t)) 'person'
$t.hour=10
Assert-Drill (!$s.Conflicts($t)) 'other hour'
$file=Join-Path $env:TEMP ("rs-c3-"+[guid]::NewGuid()+'.xml')
try{
 [Verse.Scribe]::saver.InitSaving($file,'state');$k.ExposeData();$s.ExposeData();[Verse.Scribe]::saver.FinalizeSaving()
 [Verse.Scribe]::loader.InitLoading($file)
 $copy=[ReadyShift.Kit]::new();$copy.ExposeData()
 $row=[ReadyShift.Session]::new();$row.ExposeData()
 [Verse.Scribe]::loader.FinalizeLoading()
 Assert-Drill ($row.paused -and $row.last -eq 700 -and $row.hour -eq 9 -and $copy.training.hours -eq 90 -and $copy.training.streak -eq 5) 'save'
}finally{Remove-Item -LiteralPath $file}
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/Drill.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Drill.xml"
Assert-Drill (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'translations'
"PASS C3 XML, 8 stations, 32 footprints, 16 access cells, credit, decay, capacity, slot conflicts, saved progression, $($en.LanguageData.ChildNodes.Count) locale pairs."
