param([switch]$Legacy)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/SyncC5.ps1" -Verify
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
 foreach($kind in 'JobDriver_Service','JobDriver_Fitting','ServiceBench','ReturnRack'){[void][Verse.ParseHelper]::FromString[type]("ReadyShift.$kind")}
}finally{[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)}
[xml]$xml=Get-Content -Raw "$root/Defs/Maintenance.xml"
Assert-Drill ($xml.Defs.JobDef.Count -eq 3) 'jobs'
foreach($jobNode in $xml.Defs.JobDef){
 $job=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.JobDef]($jobNode,$false)
 Assert-Drill ($job.driverClass.FullName -eq $jobNode.driverClass) 'driver'
}
Assert-Drill ($xml.Defs.ThingDef.Count -eq 6) 'count'
foreach($node in $xml.Defs.ThingDef){
 $d=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
 Assert-Drill ([Verse.ThingDef].GetField('thingClass').GetValue($d) -in [ReadyShift.ServiceBench],[ReadyShift.ReturnRack]) 'type'
 $size=[Verse.ThingDef].GetField('size').GetValue($d)
 foreach($i in 0..3){
  $rot=[Verse.Rot4]::new([int]$i)
  $rect=[Verse.GenAdj]::OccupiedRect([Verse.IntVec3]::Zero,$rot,$size)
  if($node.hasInteractionCell){
   $spot=[Verse.IntVec3Utility]::RotatedBy([Verse.ThingDef].GetField('interactionCellOffset').GetValue($d),$rot)
   Assert-Drill (!$rect.Contains($spot) -and $rect.Contains([Verse.IntVec3]::op_Addition($spot,$rot.FacingCell))) "station $($node.defName) $i"
  }
  $px=if($node.defName -eq 'RS_Return'){128}else{256}
  $side=@('north','east','south','west')[$i]
  $image=[Drawing.Bitmap]::new("$root/Textures/$($node.graphicData.texPath)_$side.png")
  try{Assert-Drill ($image.Width -eq $px*$rect.Width -and $image.Height -eq $px*$rect.Height) "footprint $($node.defName) $side"}finally{$image.Dispose()}
 }
}
foreach($max in 1,4,10,25,99,100,150,200,353,500,999){
 $goal=[ReadyShift.Service]::Goal($max)
 foreach($hp in 1..$max){
  $oil=[ReadyShift.Service]::Allowed($true,$hp,$max)
  $repair=[ReadyShift.Service]::Allowed($false,$hp,$max)
  Assert-Drill ($oil -eq (100*$hp -ge 85*$max)) 'oil threshold'
  Assert-Drill ($repair -eq ($hp -lt $goal)) 'repair threshold'
  Assert-Drill ([ReadyShift.Service]::Report($hp,$max) -eq (100*$hp -lt 65*$max)) 'report'
  $n=[ReadyShift.Service]::Cost($false,100,$hp,$max)
  Assert-Drill ((!$repair -and $n -eq 0) -or ($repair -and $n -ge 1 -and $n -le 36)) 'parts'
 }
}
foreach($done in $false,$true){foreach($present in $false,$true){foreach($hp in 47,48,49){foreach($held in 0,2,3,4){
 $want=!$done -and $present -and $hp -eq 48 -and $held -eq 3
 Assert-Drill ([ReadyShift.JobDriver_Service]::CanSettle($done,48,$hp,$held,3,$present) -eq $want) 'double spend'
}}}}
foreach($kind in 'GunBench','MeleeBench','Repair','ThrowBench','TacticalBench'){
 Assert-Drill ([ReadyShift.Service]::Factory($kind,$true,$false) -eq 'FabricationBench') 'advanced'
}
Assert-Drill ([ReadyShift.Service]::Factory('Repair',$false,$true) -eq 'Tailor') 'textile'
Assert-Drill ([ReadyShift.Service]::Factory('MeleeBench',$false,$false) -eq 'Smith') 'melee'
Assert-Drill ([ReadyShift.Service]::Factory('GunBench',$false,$false) -eq 'TableMachining') 'gun'
foreach($name in 'HandTailoringBench','ElectricTailoringBench','TableMachining','ElectricSmithy','FueledSmithy','FabricationBench'){
 $matches=@('Tailor','TableMachining','Smith','FabricationBench'|Where-Object {[ReadyShift.Service]::Matches($_,$name)})
 Assert-Drill ($matches.Count -eq 1) $name
}
foreach($i in 0..15){
 $uv=[ReadyShift.ServiceBench]::Frame($i)
 Assert-Drill ($uv.x -eq (($i%4)/4) -and $uv.y -eq (3-[math]::Floor($i/4))/4) 'fx frame'
}
$end=[ReadyShift.Service]::Expiry(6999)
Assert-Drill ($end -eq 126999 -and [ReadyShift.Service]::Effect(100,$false,$end,$end) -eq 100 -and [ReadyShift.Service]::Effect(100,$true,$end,8000) -eq 102 -and [ReadyShift.Service]::Effect(100,$false,$end,8000) -eq 97) 'duration'
function New-PartTest([int]$id){
 $t=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ThingWithComps])
 $d=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ThingDef])
 [Verse.Def].GetField('defName').SetValue($d,'TestRifle')
 [Verse.Thing].GetField('def').SetValue($t,$d)
 [Verse.Thing].GetField('thingIDNumber').SetValue($t,$id)
 return $t
}
$test=New-PartTest 8
$other=New-PartTest 9
$state=[ReadyShift.Armory]::new($null)
$state.Maintain($test,5);$state.Maintain($test,6999)
$file=Join-Path $env:TEMP ("rs-c5-"+[guid]::NewGuid()+'.xml')
try{
 [Verse.Scribe]::saver.InitSaving($file,'state');$state.ExposeData();[Verse.Scribe]::saver.FinalizeSaving()
 [Verse.Scribe]::loader.InitLoading($file)
 $copy=[ReadyShift.Armory]::new($null);$copy.ExposeData()
 [Verse.Scribe]::loader.FinalizeLoading()
 Assert-Drill ($copy.Until($test) -eq $end -and $copy.Until($other) -eq 0) 'care ownership'
}finally{if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}}
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/Maintenance.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Maintenance.xml"
Assert-Drill (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'locale'
$code=(Get-Content "$PSScriptRoot/Source/Maintenance.cs","$PSScriptRoot/Source/ServiceWindow.cs","$PSScriptRoot/Source/ServiceOrders.cs" -Raw) -join ' '
foreach($m in [regex]::Matches($code,'\bT\("([A-Za-z]+)"\)')){Assert-Drill ($en.LanguageData.ChildNodes.Name -contains ('RSC5_'+$m.Groups[1].Value)) $m.Value}
if($Legacy){
 $og=[Reflection.Assembly]::LoadFrom('D:/Steam/steamapps/workshop/content/294100/3513376486/1.6/Assemblies/OgRepairGear.dll')
 $instance=[HarmonyLib.Harmony]::new('rs.offline.legacy')
 [ReadyShift.Service]::AttachLegacy($instance)
 $patches=@($instance.GetPatchedMethods())
 Assert-Drill ($patches.Count -eq 1 -and $patches[0].Name -eq 'TryMakePreToilReservations') 'Og guard'
}
"PASS C5 6 facilities, 24 orientations, 3 jobs, thresholds, 48 settlement guards, 16 frames, 6 station types, expiry, Scribe, $($en.LanguageData.ChildNodes.Count) locale pairs, legacy hook = $Legacy"
