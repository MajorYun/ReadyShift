param([switch]$Standalone)
$ErrorActionPreference="Stop"
$g='D:/Steam/steamapps/common/RimWorld'
[void][Reflection.Assembly]::LoadFrom("D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll")
[void][Reflection.Assembly]::LoadFrom("$g/UnityStubs.dll")
[void][Reflection.Assembly]::LoadFrom("$g/Assembly-CSharp.dll")
$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path ReadyShift/Build/ReadyShift/Assemblies/ReadyShift.dll).Path)
# Headless process has no game preferences. Disable profiling only for this test.
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
if(!$Standalone){[void][Reflection.Assembly]::LoadFrom("$g/Mods/_Link_3852840657/v1.7/Assemblies/SimpleSidearms.dll")}
[Runtime.CompilerServices.RuntimeHelpers]::RunClassConstructor($asm.GetType("ReadyShift.Startup").TypeHandle)
$patches=@([HarmonyLib.Harmony]::new("major.readyshift").GetPatchedMethods())
$expected=if($Standalone){13}else{20}
if ($patches.Count -ne $expected){throw 'Harmony hook count mismatch'}
function New-TestItem([int]$id,[string]$name){
 $t=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ThingWithComps])
 $d=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ThingDef])
 [Verse.Def].GetField("defName").SetValue($d,$name)
 [Verse.Thing].GetField("def").SetValue($t,$d)
 [Verse.Thing].GetField("thingIDNumber").SetValue($t,$id)
 return $t
}
$t=New-TestItem 77 TestSword
$k=[ReadyShift.Kit]::new()
$k.daily.id='RS_TestPack1'
$k.battle.id='RS_TestPack2'
$k.melee.type='TestSword'
$k.melee.id=[Verse.Thing].GetMethod("GetUniqueLoadID").Invoke($t,$null)
$k.mode=[ReadyShift.CombatMode]::Adaptive
$k.nextSwitch=912
$k.ranged.type='TestGun'
$k.ranged.quality=3
$k.ranged.material='Steel'
$k.ranged.hp=60
$k.locked='otherLock'
[void]$k.wearJobs.Add(29)
[void]$k.wearJobs.Add(28)
[void]$k.lockJobs.Add(47)
$p=(Resolve-Path ReadyShift).Path+'/TestArmory.xml'
[Verse.Scribe]::saver.InitSaving($p,"kit")
$k.ExposeData()
[Verse.Scribe]::saver.FinalizeSaving()
[Verse.Scribe]::loader.InitLoading($p)
$r=[ReadyShift.Kit]::new();$r.ExposeData();[Verse.Scribe]::loader.FinalizeLoading()
if($r.mode -ne 'Adaptive' -or $r.nextSwitch -ne 912){throw 'Combat persistence'}
if(!$r.Owns('RS_TestPack1') -or !$r.Owns('RS_TestPack2')){throw 'Pack assignment'}
if(!$r.melee.Matches($t) -or $r.melee.Matches((New-TestItem 78 TestSword))){throw 'Exact match'}
if(!$r.Owns($k.melee.id) -or !$r.Owns('otherLock') -or $r.Owns('other')){throw 'Ownership'}
if($r.ranged.quality -ne 3 -or $r.ranged.material -ne 'Steel' -or $r.ranged.hp -ne 60){throw 'Rule persistence'}
if(!$r.wearJobs.Contains(28) -or !$r.wearJobs.Contains(29) -or !$r.lockJobs.Contains(47)){throw 'Queue persistence'}
$r.melee.id=$null
if($r.mode -ne 'Adaptive' -or $r.nextSwitch -ne 912){throw 'Combat persistence'}
if(!$r.Owns('RS_TestPack1') -or !$r.Owns('RS_TestPack2')){throw 'Pack assignment'}
if(!$r.melee.Matches((New-TestItem 78 TestSword)) -or $r.melee.Matches((New-TestItem 77 TestGun))){throw 'Type match'}
$r.melee.material='Wood'
if($r.melee.Matches($t)){throw 'Material filter'}
$z=[xml](Get-Content -Raw ReadyShift/Build/ReadyShift/Languages/ChineseSimplified/Keyed/Armory.xml)
$e=[xml](Get-Content -Raw ReadyShift/Build/ReadyShift/Languages/English/Keyed/Armory.xml)
if(Compare-Object $z.LanguageData.ChildNodes.Name $e.LanguageData.ChildNodes.Name){throw 'Localization'}
"PASS: $($patches.Count) Harmony hooks, Scribe roundtrip, exact item / type / material, ownership, job IDs, $($z.LanguageData.ChildNodes.Count) localization pairs."


$checks=0
function Assert-Quickdraw($ok,$name){
 if(!$ok){throw "A2 failed: $name"}
 $script:checks++
}
foreach($mask in 0..63){
 $a=0..5|ForEach-Object {($mask -band (1 -shl $_)) -ne 0}
 Assert-Quickdraw ([ReadyShift.Policy]::Allow($a[0],$a[1],$a[2],$a[3],$a[4],$a[5]) -eq ($mask -eq 7)) "control $mask"
}
foreach($mode in [Enum]::GetValues([ReadyShift.CombatMode])){
 foreach($mask in 0..511){
   $a=0..8|ForEach-Object {($mask -band (1 -shl $_)) -ne 0}
   $result=[ReadyShift.Policy]::Choose($mode,$a[0],$a[1],$a[2],$a[3],$a[4],$a[5],$a[6],$a[7],$a[8])
   $expect='Hold'
   if($mode.ToString() -notin 'Manual','Off' -and !$a[5]){
     if($a[0]){
       if($a[7]){$expect='Blade'}
     }elseif(!$a[4] -and !$a[6]){
       if($a[1] -and $a[7] -and $mode.ToString() -ne 'Ranged'){$expect='Blade'}
       elseif(!$a[2] -and $a[3] -and $a[8]){$expect='Gun'}
     }
   }
   Assert-Quickdraw ($result.ToString() -eq $expect) "mode $mode $mask"
 }
}
foreach($m in 'Ranged','Melee','Adaptive'){
 foreach($near in 2..5){
   foreach($far in ($near+1)..12){
     Assert-Quickdraw ([ReadyShift.Policy]::Near($m,$near) -lt [ReadyShift.Policy]::Far($m,$near,$far)) "gap $m"
   }
 }
}
foreach($d in 0,3,4,5,399,400,401){
 foreach($clear in $true,$false){
    Assert-Quickdraw ([ReadyShift.Policy]::InRange($d,2,20,$clear) -eq ($clear -and $d -ge 4 -and $d -le 400)) "range $d"
 }
}
$oldXml=(Get-Content -Raw $p) -replace '<combatMode>.*?</combatMode>|<nextSwitch>.*?</nextSwitch>',''
$oldPath=(Resolve-Path ReadyShift).Path+'/TestLegacy.xml'
$oldXml=$oldXml -replace '(?s)<dailyPack>.*?</dailyPack>|<battlePack>.*?</battlePack>',''
$oldXml|Set-Content $oldPath
[Verse.Scribe]::loader.InitLoading($oldPath)
$legacy=[ReadyShift.Kit]::new()
$legacy.ExposeData()
[Verse.Scribe]::loader.FinalizeLoading()
Assert-Quickdraw ($legacy.daily.Empty -and $legacy.battle.Empty) 'A2 migration'
Assert-Quickdraw ($legacy.mode.ToString() -eq 'Off' -and $legacy.nextSwitch -eq 0 -and $legacy.melee.Matches($t)) 'A1 migration'
"PASS: $checks policy and migration cases. Standalone = $Standalone"

