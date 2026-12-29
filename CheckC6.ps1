$ErrorActionPreference='Stop'
& "$PSScriptRoot/SyncC6.ps1" -Verify
$g='D:/Steam/steamapps/common/RimWorld'
foreach($file in 'D:/Steam/steamapps/workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll',"$g/UnityStubs.dll","$g/Assembly-CSharp.dll"){[void][Reflection.Assembly]::LoadFrom($file)}
$root=Join-Path $PSScriptRoot 'Build/ReadyShift'
$asm=[Reflection.Assembly]::LoadFrom("$root/Assemblies/ReadyShift.dll")
[Verse.DeepProfiler].GetField('enabled','Static,NonPublic,Public').SetValue($null,$false)
function Assert-Command($ok,$label){if(!$ok){throw $label}}
$k=[ReadyShift.Kit]::new()
$k.squad='Charlie';$k.duty='Marksman';$k.authority='Orders';$k.mode='Ranged'
$u=$k.outfits.combat;$u.saved=$true;$u.keep=$true
$u.preserved.Add('Skin')
foreach($name in 'TestGun','Missing_Mod.TestBlade','TestHat'){
 $s=[ReadyShift.Slot]::new();$s.id='unique'+$name;$s.type=$name;$u.items.Add($s)
}
$u.primary='uniqueTestGun';$k.battle.type='TestPack';$k.battle.id='uniqueBag'
$card=[ReadyShift.RoleCard]::Capture($k)
$raw=$card.Encode()
Assert-Command ($raw -notmatch 'unique' -and $raw -eq 'RS6|Marksman|Ranged|1|0|TestPack|TestGun,Missing_Mod.TestBlade,TestHat|Skin') 'item identity leaked'
Assert-Command ([ReadyShift.RoleCard]::Decode($raw).Encode() -eq $raw) 'portable template'
foreach($bad in '', 'RS6|Marksman|Ranged|1|0|||','RS6|Unknown|Off|1|-1|Pack||','RS6|Worker|Off|1|7||Rifle|','RS6|Guard|Off|2|0||Rifle|','RS6|Worker|Off|0|-1||<bad>|',('X'*16001)){
 Assert-Command ($null -eq [ReadyShift.RoleCard]::Decode($bad)) 'malformed input'
}
$used=[Collections.Generic.HashSet[string]]::new()
Assert-Command ([ReadyShift.Allocation]::Claim($used,[string[]]@('A','B'))) 'first assignment'
Assert-Command (![ReadyShift.Allocation]::Claim($used,[string[]]@('C','B'))) 'double allocation'
Assert-Command (!$used.Contains('C') -and ![ReadyShift.Allocation]::Claim($used,[string[]]@('C','C'))) 'partial claims'
Assert-Command ([ReadyShift.Allocation]::Claim($used,[string[]]@('C','D')) -and $used.Count -eq 4) 'reuse after failure'
foreach($access in 'Full','Orders','Personal'){foreach($change in $true,$false){
 $want=$access -eq 'Full' -or ($access -eq 'Orders' -and !$change)
 Assert-Command ([ReadyShift.C6]::Permitted($access,$change) -eq $want) 'permissions'
}}
foreach($i in 0..31){
 $q=[bool]($i -band 1);$f=[bool]($i -band 2);$ours=[bool]($i -band 4);$idle=[bool]($i -band 8);$rescue=[bool]($i -band 16)
 Assert-Command ([ReadyShift.C6]::Interruptible($q,$f,$ours,$idle,$rescue) -eq (!$q -and !$rescue -and (!$f -or $ours -or $idle))) 'player override'
}
foreach($stage in 'March','Changing','Returning','Arrived','Interrupted'){foreach($mine in $true,$false){foreach($here in $true,$false){
 $want=if($stage -eq 'Arrived'){$here}else{$mine -and $stage -in 'March','Changing'}
 Assert-Command ([ReadyShift.C6]::CanRecall($stage,$mine,$here) -eq $want) "recall $stage"
}}}
foreach($level in 1..5){foreach($action in 0..2){foreach($errors in 0,1){
 Assert-Command ([ReadyShift.C6]::Hold($level,$action,$errors) -eq ($level -ge 4 -and $action -eq 0 -and $errors -gt 0)) 'readiness'
}}}
$mapA=[ReadyShift.HallNetwork]::new($null)
$mapB=[ReadyShift.HallNetwork]::new($null)
$plan=$mapA.PlanFor('Charlie');$plan.level=4;$plan.rally=[Verse.IntVec3]::new(20,0,40)
Assert-Command ($mapB.PlanFor('Charlie').level -eq 1 -and !$mapB.PlanFor('Charlie').rally.IsValid -and $mapA.HighestAlert -eq 4) 'map isolation'
$db=[ReadyShift.Armory]::new($null)
$db.SaveCard($card);$db.SaveCard($card)
Assert-Command ($db.cards.Count -eq 1) 'role replacement'
$row=[ReadyShift.RallyEntry]::new();$row.bySquad='Charlie';$row.draftedHere=$true
$loan=[ReadyShift.Loan]::new();$loan.byRole=$true;$loan.item.id='TestStock'
$k.outfits.loans.Add($loan)
$u.roleLoans.Add($loan.item.id)
function Test-CommandSave($source,$copy){
 $file=Join-Path $env:TEMP ("rs-c6-"+[guid]::NewGuid()+'.xml')
 try{
  [Verse.Scribe]::saver.InitSaving($file,'command');$source.ExposeData();[Verse.Scribe]::saver.FinalizeSaving()
  [Verse.Scribe]::loader.InitLoading($file);$copy.ExposeData();[Verse.Scribe]::loader.FinalizeLoading()
 }finally{if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}}
}
$person=[ReadyShift.Kit]::new();Test-CommandSave $k $person
Assert-Command ($person.squad -eq 'Charlie' -and $person.duty -eq 'Marksman' -and $person.authority -eq 'Orders' -and $person.outfits.loans[0].byRole) 'posting save'
Assert-Command (!$person.outfits.combat.MissingRoleLoan($person.outfits.loans)) 'required gear'
$person.outfits.loans.Clear()
Assert-Command ($person.outfits.combat.MissingRoleLoan($person.outfits.loans)) 'missing returned gear'
$roster=[ReadyShift.RallyEntry]::new();Test-CommandSave $row $roster
Assert-Command ($roster.bySquad -eq 'Charlie' -and $roster.draftedHere) 'order tag'
$load=[ReadyShift.Armory]::new($null);Test-CommandSave $db $load
Assert-Command ($load.Card('Marksman').Encode() -eq $raw) 'template save'
$net=[ReadyShift.HallNetwork]::new($null);Test-CommandSave $mapA $net
Assert-Command ($net.PlanFor('Charlie').level -eq 4 -and $net.PlanFor('Charlie').rally.Equals($plan.rally)) 'rally save'
[xml]$en=Get-Content -Raw "$root/Languages/English/Keyed/Command.xml"
[xml]$zh=Get-Content -Raw "$root/Languages/ChineseSimplified/Keyed/Command.xml"
Assert-Command (!(Compare-Object $en.LanguageData.ChildNodes.Name $zh.LanguageData.ChildNodes.Name)) 'locale'
$code=(Get-Content "$PSScriptRoot/Source/Command.cs","$PSScriptRoot/Source/CommandWindow.cs","$PSScriptRoot/Source/RoleCard.cs" -Raw) -join ' '
$keys=@([regex]::Matches($code,'\bTitle\("([A-Za-z]+)"\)')|ForEach-Object {$_.Groups[1].Value})
foreach($type in [ReadyShift.Squad],[ReadyShift.Duty],[ReadyShift.Authority],[ReadyShift.CombatMode]){$keys+=[enum]::GetNames($type)}
foreach($n in 1..5){$keys+="Hint$n";$keys+="L$n"}
foreach($n in 0..2){$keys+="Action$n";$keys+="Explain$n"}
foreach($key in $keys){Assert-Command ($en.LanguageData.ChildNodes.Name -contains "RSC6_$key") $key}
"PASS C6: role import, item claims, 6 permissions, 32 interrupt cases, 20 recalls, 30 readiness checks, map isolation, Scribe and $($en.LanguageData.ChildNodes.Count) locale pairs."
$legacy=Join-Path $env:TEMP ("rs-c6-old-"+[guid]::NewGuid()+'.xml')
try{
 '<kit><combatMode>Adaptive</combatMode><locked>existing-id</locked><loadouts><combat><saved>true</saved></combat></loadouts></kit>' |Set-Content -LiteralPath $legacy -Encoding utf8
 [Verse.Scribe]::loader.InitLoading($legacy)
 $old=[ReadyShift.Kit]::new()
 $old.ExposeData()
 [Verse.Scribe]::loader.FinalizeLoading()
 Assert-Command ($old.squad -eq 'None' -and $old.mode -eq 'Adaptive' -and $old.locked -eq 'existing-id' -and $old.outfits.combat.saved -and $old.outfits.combat.roleLoans.Count -eq 0) 'legacy kit'
}finally{if(Test-Path -LiteralPath $legacy){Remove-Item -LiteralPath $legacy}}
foreach($role in [enum]::GetNames([ReadyShift.Duty])){
 foreach($mode in [enum]::GetNames([ReadyShift.CombatMode])){
  $c=[ReadyShift.RoleCard]::Decode("RS6|$role|$mode|0|-1|ExamplePack||")
  Assert-Command ($null -ne $c -and $c.Encode() -eq "RS6|$role|$mode|0|-1|ExamplePack||") 'role / switch mode'
 }
}
"PASS legacy kit defaults and 40 role / mode combinations."
