$ErrorActionPreference="Stop"
$g='D:/Steam/steamapps/common/RimWorld'
[void][Reflection.Assembly]::LoadFrom("D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll")
[void][Reflection.Assembly]::LoadFrom("$g/UnityStubs.dll")
[void][Reflection.Assembly]::LoadFrom("$g/Assembly-CSharp.dll")
$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path ReadyShift/Build/ReadyShift/Assemblies/ReadyShift.dll).Path)
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
$root=(Resolve-Path 'ReadyShift/Build/ReadyShift').Path
[xml]$xml=Get-Content -Raw "$root/Defs/LoadCarriers.xml"
$pack=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ModContentPack])
$handler=[Verse.ModAssemblyHandler]::new($pack)
[Verse.ModContentPack].GetField('assemblies').SetValue($pack,$handler)
[Verse.ModAssemblyHandler].GetField("loadedAssemblies","Public,NonPublic,Instance").GetValue($handler).Add($asm)
[Verse.LoadedModManager]::RunningModsListForReading.Add($pack)
foreach($ns in $null,'','Verse','RimWorld','ReadyShift'){[void][Verse.GenTypes]::GetTypeInAnyAssembly("ReadyShift.LoadBonus",$ns)}
[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)
Add-Type -AssemblyName System.Drawing
function Assert-Pack([bool]$ok,[string]$reason){if(!$ok){throw $reason}}
$names=[ReadyShift.Carriers]::Names
$net=3,6,10,13.5,20
$cn=[xml](Get-Content -Raw "$root/Languages/ChineseSimplified/DefInjected/ThingDef/LoadCarriers.xml")
$defs=[Collections.Generic.List[Verse.ThingDef]]::new()
for($i=0;$i -lt 5;$i++){
 $node=$xml.Defs.ThingDef[$i]
 $name=$names[$i]
 $t=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
 $defs.Add($t)
 $bonus=[ReadyShift.Carriers]::Bonus($t)
 Assert-Pack ([ReadyShift.Carriers]::IsPack($t)) "$name detection"
 Assert-Pack ($bonus.capacity -eq [float]$node.modExtensions.li.capacity) "$name bonus"
 Assert-Pack ($bonus.mass -eq [float]$node.statBases.Mass) "$name mass"
 Assert-Pack (($bonus.CapacityFor(1)-$bonus.mass) -eq $net[$i]) "$name net"
 Assert-Pack ($bonus.CapacityFor(0) -eq 0) "$name zero"
 Assert-Pack (($bonus.CapacityFor(0.25)-$bonus.mass) -le 5.25) "$name size"
 $recipe=[Verse.ThingDef].GetField('recipeMaker').GetValue($t)
 Assert-Pack ($recipe.skillRequirements.Count -eq 1) "$name skills"
 Assert-Pack ($recipe.skillRequirements[0].minLevel -eq [int]$node.recipeMaker.skillRequirements.Crafting) "$name requirement"
 $wear=[Verse.ThingDef].GetField('apparel').GetValue($t)
 Assert-Pack ($wear.wornGraphicPath -eq $node.apparel.wornGraphicPath) "$name wear path"
 Assert-Pack ($null -ne $wear.drawData -and $null -ne $wear.wornGraphicData) "$name draw"
 Assert-Pack ($cn.LanguageData.($name+'.label').Length -gt 0 -and $cn.LanguageData.($name+'.description').Length -gt 0) "$name translation"
 foreach($dir in 'north','east','south','west'){
  Assert-Pack (Test-Path -LiteralPath "$root/Textures/$($wear.wornGraphicPath)_$dir.png") "$name $dir"
 }
 Assert-Pack (Test-Path -LiteralPath "$root/Textures/$($node.graphicData.texPath).png") "$name icon"
}
$files=@(Get-ChildItem "$root/Textures/ReadyShift/Gear","$root/Textures/ReadyShift/Worn" -Recurse -Filter '*.png')
Assert-Pack ($files.Count -eq 25) "sprite count"
foreach($f in $files){
 $im=[Drawing.Bitmap]::new($f.FullName)
 $opaque=0;$clear=0
 for($x=0;$x -lt $im.Width;$x+=6){for($y=0;$y -lt $im.Height;$y+=6){
    $alpha=$im.GetPixel($x,$y).A
    if($alpha -gt 220){$opaque++}elseif($alpha -lt 5){$clear++}
 }}
 $im.Dispose()
 Assert-Pack ($opaque -gt 20 -and $clear -gt 20) $f.Name
}
"PASS: five game-parsed carrier defs, capacity, crafting skills, sizes, wearable paths and 25 nonempty alpha textures."

$tab=[Verse.InspectTabManager]::GetSharedInstance([ReadyShift.ITab_ReadyShift])
$gear=[Verse.InspectTabManager]::GetSharedInstance([RimWorld.ITab_Pawn_Gear])
$size=[Verse.InspectTabBase].GetField("size","Instance,NonPublic,Public")
if(!$size.GetValue($gear).Equals($size.GetValue($tab))){throw 'Unexpected tab size'}
$human=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ThingDef])
$race=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.RaceProperties])
[Verse.RaceProperties].GetField('intelligence').SetValue($race,[Verse.Intelligence]::Humanlike)
[Verse.ThingDef].GetField('race').SetValue($human,$race)
$tabs=[Collections.Generic.List[Verse.InspectTabBase]]::new()
$tabs.Add($gear)
[Verse.ThingDef].GetField('inspectorTabsResolved').SetValue($human,$tabs)
[Verse.DefDatabase[Verse.ThingDef]]::AllDefsListForReading.Add($human)
$c=[ReadyShift.Armory]::new($null)
$c.FinalizeInit()
$c.FinalizeInit()
$found=[Verse.ThingDef].GetField('inspectorTabsResolved').GetValue($human)
if($found.Count -ne 2 -or $found[0] -ne $gear -or $found[1] -ne $tab){throw 'Tab registration'}
"PASS: vanilla Gear and Loadout $($size.GetValue($tab)) after two FinalizeInit calls."



