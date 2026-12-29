$ErrorActionPreference='Stop'
$g='D:/Steam/steamapps/common/RimWorld'
foreach($file in 'D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll',"$g/UnityStubs.dll","$g/Assembly-CSharp.dll"){[void][Reflection.Assembly]::LoadFrom($file)}
$root=Join-Path $PSScriptRoot 'Build/ReadyShift'
$asm=[Reflection.Assembly]::LoadFrom("$root/Assemblies/ReadyShift.dll")
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
function Assert-Loadout($ok,$label){if(!$ok){throw $label}}
$pack=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ModContentPack])
$handler=[Verse.ModAssemblyHandler]::new($pack)
[Verse.ModContentPack].GetField('assemblies').SetValue($pack,$handler)
[Verse.ModAssemblyHandler].GetField("loadedAssemblies","Public,NonPublic,Instance").GetValue($handler).Add($asm)
[Verse.LoadedModManager]::RunningModsListForReading.Add($pack)
try{
 foreach($s in 'PersonalStore','JobDriver_Change'){foreach($ns in $null,'','Verse','RimWorld','ReadyShift'){[void][Verse.GenTypes]::GetTypeInAnyAssembly("ReadyShift.$s",$ns)}}

[xml]$xml=Get-Content -Raw "$root/Defs/Loadouts.xml"
$job=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.JobDef]($xml.Defs.JobDef,$false)
Assert-Loadout ($job.driverClass -eq [ReadyShift.JobDriver_Change]) 'driver'
[void][Verse.ParseHelper]::FromString[type]("ReadyShift.PersonalStore")
} finally {[void][Verse.LoadedModManager]::RunningModsListForReading.Remove($pack)}
$base=$xml.Defs.ThingDef[0]
foreach($node in $xml.Defs.ThingDef[1,2,3]){
 foreach($child in @($base.ChildNodes)){[void]$node.AppendChild($child.CloneNode($true))}
 $def=[Verse.DirectXmlToObject]::ObjectFromXml[Verse.ThingDef]($node,$false)
 Assert-Loadout ([Verse.ThingDef].GetField("thingClass").GetValue($def) -eq [ReadyShift.PersonalStore] -and [Verse.ThingDef].GetField("hasInteractionCell").GetValue($def) -and [Verse.ThingDef].GetField("interactionCellOffset").GetValue($def).z -eq -1) 'locker type or station'
 $expected=if($node.defName -eq "RS_Wardrobe"){[Verse.Graphic_Single]}else{[Verse.Graphic_Multi]}
 Assert-Loadout ([Verse.ThingDef].GetField("graphicData").GetValue($def).graphicClass -eq $expected) 'cabinet graphic' 
}

$k=[ReadyShift.Kit]::new()
$o=$k.outfits
$o.day.saved=$o.combat.saved=$true
$o.combat.keep=$true
$o.day.preserved.Add('OnSkin')
$o.locker='test-locker'
$o.returnPending=$o.managed=$o.battleOn=$true
$o.safeSince=125
foreach($u in $o.day,$o.combat){
 $s=[ReadyShift.Slot]::new();$s.id='Shared';$s.type='SharedType';$u.items.Add($s)
}
$s=[ReadyShift.Slot]::new();$s.id='Gun1';$s.type='Gun';$o.combat.items.Add($s);$o.combat.primary='Gun1'
$o.home='bedroom'
$o.day.name='Work'
$k.daily.type='pack';$k.daily.id='daypack'
$work=$o.day
$evening=$o.Create($k,'Evening')
$evening.saved=$true
$k.daily.type='pack';$k.daily.id='otherpack'
Assert-Loadout ($k.Owns('daypack') -and $o.others.Count -eq 1) 'inactive pack ownership'
$o.Select($k,$work)
Assert-Loadout ($k.daily.id -eq 'daypack' -and $k.Owns('otherpack')) 'active pack restore'
$snapshot=[ReadyShift.Uniform]::new();$snapshot.saved=$true
$coat=[ReadyShift.Slot]::new();$coat.type='Coat';$coat.id='actualCoat';$snapshot.items.Add($coat)
$o.CommitDeparture($snapshot,'test-locker',[string[]]@('issuedGun'))
$o.CommitDeparture($evening,'another-box',[string[]]@('issuedGun','blade'))
Assert-Loadout ($o.before.Contains('actualCoat') -and $o.issued.Count -eq 2 -and $o.returnBox -eq 'test-locker') 'preserve original after rearm'
$file=Join-Path $env:TEMP ("rs-"+[guid]::NewGuid()+'.xml')
try{
 [Verse.Scribe]::saver.InitSaving($file,'kit')
 $k.ExposeData()
 [Verse.Scribe]::saver.FinalizeSaving()
 [Verse.Scribe]::loader.InitLoading($file)
 $r=[ReadyShift.Kit]::new();$r.ExposeData();[Verse.Scribe]::loader.FinalizeLoading()
 Assert-Loadout ($r.Owns('Shared') -and $r.Owns('Gun1') -and !$r.Owns('Unrelated') -and $r.outfits.combat.primary -eq 'Gun1') 'item binding'
 $o=$r.outfits
 Assert-Loadout ($o.Claims('bedroom') -and $o.Claims('test-locker') -and !$o.Claims('other')) 'independent ownership'
 Assert-Loadout ($o.Destination($false) -eq 'test-locker' -and $o.Destination($true) -eq 'test-locker') 'return directly to field'
 Assert-Loadout ($o.day.name -eq 'Work' -and $o.others[0].name -eq 'Evening' -and $r.Owns('otherpack')) 'saved profiles'
 Assert-Loadout ($o.before.saved -and $r.Owns('actualCoat') -and $r.Owns('issuedGun')) 'snapshot ownership'
 $o.locker=$null
 Assert-Loadout ($o.Destination($false) -eq 'test-locker' -and $o.before.saved) 'lost locker does not redirect home'
 $o.locker='test-locker'
 Assert-Loadout ($o.day.saved -and $o.day.preserved.Contains('OnSkin') -and $o.combat.keep -and $o.managed -and $o.battleOn -and $o.locker -eq 'test-locker') 'loadout save'
 Assert-Loadout (!$o.Safe(1024,$true) -and $o.Safe(1025,$true)) '15s threshold'
 Assert-Loadout (!$o.Safe(1030,$false) -and !$o.Safe(2500,$true) -and !$o.Safe(3399,$true) -and $o.Safe(3400,$true)) 'unsafe restart'
 $o.auto=$false
 Assert-Loadout (!$o.Safe(4000,$true)) 'disabled'
 $o.returnPending=$false
 $o.ObserveDraft($true)
 Assert-Loadout (!$o.returnPending) 'auto disabled'
 $o.ObserveDraft($false)
 $o.auto=$true
 Assert-Loadout (!$o.returnPending) 'standby'
 $o.ObserveDraft($true)
 Assert-Loadout ($o.returnPending) 'vanilla draft after standby'
 $o.returnPending=$false
 $o.ObserveDraft($true)
 Assert-Loadout (!$o.returnPending) 'manual cancellation survives same draft'
 $o.ForgetReturn()
 Assert-Loadout (!$o.Returning -and !$r.Owns('issuedGun') -and !$r.Owns('actualCoat') -and $o.Destination($false) -eq 'bedroom' -and $o.Destination($true) -eq 'test-locker') 'finish'
 $raw=Get-Content -Raw $file
 $legacy=[xml]$raw
 $node=$legacy.kit.loadouts
 foreach($key in 'homeCabinet','returnBox','departureGear','dailyProfiles','issuedWeapons','legacySingleCabinet','battleOn','returnPending'){
  $child=$node.SelectSingleNode($key)
  if($child){[void]$node.RemoveChild($child)}
 }
 $legacy.Save($file)
 [Verse.Scribe]::loader.InitLoading($file)
 $c1=[ReadyShift.Kit]::new();$c1.ExposeData();[Verse.Scribe]::loader.FinalizeLoading()
 Assert-Loadout ($c1.outfits.legacy -and $null -eq $c1.outfits.before -and $c1.outfits.others.Count -eq 0 -and $c1.outfits.day.saved -and $c1.outfits.Destination($false) -eq 'test-locker') 'C1 migration'
 $txt=$raw -replace '(?s)<loadouts>.*?</loadouts>',''
 Set-Content -LiteralPath $file -Value $txt
 [Verse.Scribe]::loader.InitLoading($file)
 $old=[ReadyShift.Kit]::new();$old.ExposeData();[Verse.Scribe]::loader.FinalizeLoading()
 Assert-Loadout ($old.outfits.auto -and !$old.outfits.managed -and !$old.outfits.returnPending -and $old.outfits.day.items.Count -eq 0) 'A3 defaults'
}finally{Remove-Item -LiteralPath $file}
$n=0
foreach($limit in 12,24){foreach($stock in 0..$limit){foreach($taken in 0..$stock){foreach($add in 0..25){
 Assert-Loadout ([ReadyShift.ChangePlan]::Fits($stock,$taken,$add,$limit) -eq ($add -le $limit-$stock+$taken)) 'capacity'
 $n++
}}}}
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/Loadouts.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Loadouts.xml"
Assert-Loadout (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'translations'
$code=(Get-Content "$PSScriptRoot/Source/Loadout*.cs","$PSScriptRoot/Source/OutfitOrders.cs" -Raw) -join ' '
foreach($m in [regex]::Matches($code,'(?:Text\(|Btn\([^\n"]*?,)"(\w+)"')){
 Assert-Loadout ($en.LanguageData.ChildNodes.Name -contains ('RS4_'+$m.Groups[1].Value)) $m.Value
}
"PASS A4B: named presets, independent lockers, restore snapshot, rearm, missing locker, C1 migration, game XML parser, 3 cabinet defs including legacy, job, Scribe, A3 defaults, ownership, 900 ticks, interruption, $n capacity cases, $($en.LanguageData.ChildNodes.Count) translation pairs."



