$ErrorActionPreference='Stop'
& "$PSScriptRoot/SyncC2.ps1" -Verify
$g='D:/Steam/steamapps/common/RimWorld'
foreach($file in 'D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll',"$g/UnityStubs.dll","$g/Assembly-CSharp.dll"){[void][Reflection.Assembly]::LoadFrom($file)}
$root=Join-Path $PSScriptRoot 'Build/ReadyShift'
$asm=[Reflection.Assembly]::LoadFrom("$root/Assemblies/ReadyShift.dll")
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
function Assert-Logistics($ok,$label){if(!$ok){throw $label}}
$pack=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ModContentPack])
$handler=[Verse.ModAssemblyHandler]::new($pack)
[Verse.ModContentPack].GetField('assemblies').SetValue($pack,$handler)
[Verse.ModAssemblyHandler].GetField("loadedAssemblies","Public,NonPublic,Instance").GetValue($handler).Add($asm)
[Verse.LoadedModManager]::RunningModsListForReading.Add($pack)
try{
 foreach($kind in 'JobDriver_Reshelve','PublicRack'){[void][Verse.ParseHelper]::FromString[type]("ReadyShift.$kind")}
}finally{[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)}
[xml]$xml=Get-Content -Raw "$root/Defs/Logistics.xml"
$job=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.JobDef]($xml.Defs.JobDef,$false)
Assert-Logistics ($job.driverClass -eq [ReadyShift.JobDriver_Reshelve]) 'driver'
[xml]$cats=Get-Content -Raw "$g/Data/Core/Defs/ThingCategoryDefs/ThingCategories.xml"
$expected=@{RS_Rack=6;RS_Armor=2;RS_Station=4;RS_Blades=3;RS_Crate=3}
foreach($node in $xml.Defs.ThingDef){
 foreach($cat in $node.building.fixedStorageSettings.filter.categories.li){
  Assert-Logistics ($null -ne $cats.SelectSingleNode("//defName[text()='$cat']")) "category $cat"
 }
 $d=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
 Assert-Logistics ([Verse.ThingDef].GetField('thingClass').GetValue($d) -eq [ReadyShift.PublicRack]) 'rack type'
 $size=[Verse.ThingDef].GetField('size').GetValue($d)
 $b=[Verse.ThingDef].GetField('building').GetValue($d)
 Assert-Logistics ($size.x*$size.z*$b.maxItemsInCell -eq $expected[$node.defName]) "capacity $($node.defName)"
 foreach($i in 0..3){
  $rot=[Verse.Rot4]::new([int]$i)
  $spot=[Verse.IntVec3Utility]::RotatedBy([Verse.ThingDef].GetField('interactionCellOffset').GetValue($d),$rot)
  $rect=[Verse.GenAdj]::OccupiedRect([Verse.IntVec3]::Zero,$rot,$size)
  Assert-Logistics (!$rect.Contains($spot) -and $rect.Contains([Verse.IntVec3]::op_Addition($spot,$rot.FacingCell))) "station $($node.defName) $i"
 }
}
$set=[Collections.Generic.HashSet[Verse.IntVec3]]::new()
foreach($i in 1..60){
 $spot=[Verse.IntVec3]::new($i,0,50)
 Assert-Logistics ([ReadyShift.HallNetwork]::Claim($set,$spot) -and ![ReadyShift.HallNetwork]::Claim($set,$spot)) 'duplicate rally'
}
Assert-Logistics (![ReadyShift.HallNetwork]::Claim($set,[Verse.IntVec3]::Invalid)) 'invalid position'
foreach($a in $true,$false){foreach($b in $true,$false){foreach($c in $true,$false){foreach($d in $true,$false){
 $result=if(!$a -or !$c){'Interrupted'}elseif($d){'Arrived'}elseif($b){'March'}else{'Interrupted'}
 Assert-Logistics ([ReadyShift.RallyEntry]::Observe($a,$b,$c,$d).ToString() -eq $result) 'rally status'
}}}}
$k=[ReadyShift.Kit]::new()
$l=[ReadyShift.Loan]::new();$l.item.id='loan-1';$l.item.type='Rifle';$l.origin='rack-1';$l.cell=$spot
Assert-Logistics ($k.outfits.ReserveLoan($l) -and !$k.outfits.ReserveLoan($l) -and $k.Owns('loan-1')) 'lease'
$l.taken=$true;$k.outfits.once=$true;$k.outfits.auto=$false;$k.outfits.returnPending=$true
$r=[ReadyShift.RallyEntry]::new();$r.stage='March';$r.cell=$spot;$r.jobId=72
$file=Join-Path $env:TEMP ("rs-c2-"+[guid]::NewGuid()+'.xml')
try{
 [Verse.Scribe]::saver.InitSaving($file,'state');$k.ExposeData();$r.ExposeData();[Verse.Scribe]::saver.FinalizeSaving()
 [Verse.Scribe]::loader.InitLoading($file)
 $copy=[ReadyShift.Kit]::new();$copy.ExposeData()
 $row=[ReadyShift.RallyEntry]::new();$row.ExposeData()
 [Verse.Scribe]::loader.FinalizeLoading()
 Assert-Logistics ($row.stage -eq 'March' -and $row.cell.Equals($spot) -and $row.jobId -eq 72) 'order save'
 $out=$copy.outfits
 Assert-Logistics ($copy.Owns('loan-1') -and $out.loans[0].taken -and $out.loans[0].origin -eq 'rack-1' -and $out.loans[0].cell.Equals($spot)) 'loan persist'
 Assert-Logistics (!$out.Safe(0,$true) -and $out.Safe(900,$true)) 'one off return'
 $out.ForgetReturn()
 Assert-Logistics (!$out.auto -and !$out.once -and $copy.Owns('loan-1')) 'post-change tracking'
}finally{Remove-Item -LiteralPath $file}
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/Logistics.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Logistics.xml"
Assert-Logistics (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'translations'
foreach($key in [enum]::GetNames([ReadyShift.RallyStage])){Assert-Logistics ($en.LanguageData.ChildNodes.Name -contains "RSC2_$key") $key}
"PASS C2 XML, 5 rack capacities, 20 access cells, 60 distinct targets, 16 movement states, loan and rally save, single return, $($en.LanguageData.ChildNodes.Count) locale pairs."
