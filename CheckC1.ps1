$ErrorActionPreference='Stop'
& "$PSScriptRoot/SyncC1.ps1" -Verify
$g='D:/Steam/steamapps/common/RimWorld'
foreach($file in 'D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll',"$g/UnityStubs.dll","$g/Assembly-CSharp.dll"){[void][Reflection.Assembly]::LoadFrom($file)}
$root=Join-Path $PSScriptRoot 'Build/ReadyShift'
$asm=[Reflection.Assembly]::LoadFrom("$root/Assemblies/ReadyShift.dll")
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
function Assert-Hall($ok,$label){if(!$ok){throw $label}}
$pack=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ModContentPack])
$handler=[Verse.ModAssemblyHandler]::new($pack)
[Verse.ModContentPack].GetField('assemblies').SetValue($pack,$handler)
[Verse.ModAssemblyHandler].GetField("loadedAssemblies","Public,NonPublic,Instance").GetValue($handler).Add($asm)
[Verse.LoadedModManager]::RunningModsListForReading.Add($pack)
try{
 Assert-Hall ([Verse.ParseHelper]::FromString[type]("ReadyShift.CommandPost") -eq [ReadyShift.CommandPost]) 'class'
}finally{[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)}
[xml]$xml=Get-Content -Raw "$root/Defs/CommandPost.xml"
$node=$xml.Defs.ThingDef
$def=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
function Get-HallField($name){[Verse.ThingDef].GetField($name).GetValue($def)}
Assert-Hall ((Get-HallField 'thingClass') -eq [ReadyShift.CommandPost]) 'building'
Assert-Hall ((Get-HallField 'size').x -eq 5 -and (Get-HallField 'size').z -eq 5 -and (Get-HallField 'hasInteractionCell')) 'size'
Assert-Hall ((Get-HallField 'drawerType').ToString() -eq 'RealtimeOnly' -and (Get-HallField 'graphicData').graphicClass -eq [Verse.Graphic_Multi]) 'drawing'
Assert-Hall ((Get-HallField 'constructionSkillPrerequisite') -eq 8 -and $node.researchPrerequisites.li -eq 'MultiAnalyzer') 'research'
$components=Get-HallField 'comps'
Assert-Hall ($components.Count -eq 3 -and $components[0].compClass -eq [RimWorld.CompPowerTrader] -and $components[0].GetType().GetField("basePowerConsumption",52).GetValue($components[0]) -eq 500) 'power'
Assert-Hall ($components[1].compClass -eq [RimWorld.CompFlickable] -and $components[2].compClass -eq [RimWorld.CompBreakdownable]) 'switch'
$offset=Get-HallField 'interactionCellOffset'
foreach($i in 0..3){
 $rot=[Verse.Rot4]::new([int]$i)
 $cell=[Verse.IntVec3Utility]::RotatedBy($offset,$rot)
 Assert-Hall ($cell.x -eq @(0,-3,0,3)[$i] -and $cell.z -eq @(-3,0,3,0)[$i]) "rotation $i"
}
$maps=1..2|ForEach-Object {[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.Map])}
$homeNet=[ReadyShift.HallNetwork]::new($maps[0])
$away=[ReadyShift.HallNetwork]::new($maps[1])
$links=[ReadyShift.HallNetwork].GetField('links','Instance,NonPublic')
$box=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([ReadyShift.PersonalStore])
$links.GetValue($homeNet).Add($box)
Assert-Hall ($links.GetValue($away).Count -eq 0 -and $links.GetValue($homeNet).Count -eq 1 -and !$homeNet.Has($box)) 'map isolation or despawn'
$post=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([ReadyShift.CommandPost])
Assert-Hall (![ReadyShift.CommandPost].GetProperty("Online").GetValue($post) -and !$homeNet.Set($post,$box,$true)) 'unspawned guard'
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/CommandPost.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/CommandPost.xml"
Assert-Hall (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'translations'
$code=(Get-Content "$PSScriptRoot/Source/HallWindow.cs","$PSScriptRoot/Source/CommandPost.cs" -Raw) -join ' '
[xml]$drillEn=Get-Content -Raw "$root/Languages/English/Keyed/Drill.xml"
[xml]$drillZh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Drill.xml"
[xml]$careEn=Get-Content -Raw "$root/Languages/English/Keyed/Maintenance.xml"
[xml]$careZh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Maintenance.xml"
foreach($m in [regex]::Matches($code,'\b(C3\.|Service\.)?T\("([A-Za-z]+)"\)')){
 if($m.Groups[1].Value -eq 'Service.'){
  $key='RSC5_'+$m.Groups[2].Value
  Assert-Hall ($careEn.LanguageData.ChildNodes.Name -contains $key -and $careZh.LanguageData.ChildNodes.Name -contains $key) $m.Value
 }elseif($m.Groups[1].Success){
  $key='RSC3_'+$m.Groups[2].Value
  Assert-Hall ($drillEn.LanguageData.ChildNodes.Name -contains $key -and $drillZh.LanguageData.ChildNodes.Name -contains $key) $m.Value
 }else{
  Assert-Hall ($en.LanguageData.ChildNodes.Name -contains ('RSC1_'+$m.Groups[2].Value)) $m.Value
 }
}
"PASS C1: XML, class, power, switch, breakdown, 4 operator cells, separate network instances, unspawned guard, $($en.LanguageData.ChildNodes.Count) key pairs."



foreach($power in $true,$false){foreach($broken in $true,$false){foreach($on in $true,$false){
 Assert-Hall ([ReadyShift.CommandPost]::CanOperate($power,$broken,$on) -eq ($power -and !$broken -and $on)) 'power truth table'
}}}
[xml]$clothes=Get-Content -Raw "$root/Defs/Loadouts.xml"
$buildable=@($clothes.Defs.ThingDef|Where-Object designationCategory -eq 'Furniture')
Assert-Hall ($buildable.Count -eq 2) 'legacy and new cabinets in same menu'
foreach($cab in $buildable){
 $dims=($cab.size.Trim('()')).Split(',')
 $offset=$clothes.Defs.ThingDef[0].interactionCellOffset.Trim('()').Split(',')
 $orig=[Verse.IntVec3]::new([int]$offset[0],0,[int]$offset[2])
 foreach($i in 0..3){
  $rot=[Verse.Rot4]::new([int]$i)
  $cell=[Verse.IntVec3Utility]::RotatedBy($orig,$rot)
  $rect=[Verse.GenAdj]::OccupiedRect([Verse.IntVec3]::Zero,$rot,[int]$dims[0],[int]$dims[1])
  Assert-Hall (!$rect.Contains($cell) -and $rect.Contains([Verse.IntVec3]::op_Addition($cell,$rot.FacingCell))) "cabinet interaction $i"
 }
 if($cab.defName -eq 'RS_Wardrobe'){
  Assert-Hall (Test-Path "$root/Textures/$($cab.graphicData.texPath).png") 'home cabinet'
  Assert-Hall ($cab.graphicData.drawRotated -eq 'false') 'fixed home face'
  continue
 }
 foreach($dir in 'north','east','south','west'){
  Assert-Hall (Test-Path "$root/Textures/$($cab.graphicData.texPath)_$dir.png") "Missing cabinet sprite $dir"
 }
}
"PASS: 8 power states and 8 cabinet interaction cells"
