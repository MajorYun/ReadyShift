using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
namespace ReadyShift;

public enum CombatMode { Off, Manual, Adaptive, Ranged, Melee }
public enum Swap { Hold, Gun, Blade }

public static class Policy {
    public static bool Automatic(CombatMode mode)=>mode==CombatMode.Adaptive || mode==CombatMode.Melee || mode==CombatMode.Ranged;
    public static int Near(CombatMode m,int near)=>m==CombatMode.Ranged?1:m==CombatMode.Melee?near+2:near;
    public static int Far(CombatMode m,int near,int far)=>Math.Max(Near(m,near)+1, m==CombatMode.Ranged?far-2:m==CombatMode.Melee?far+1:far);
    public static bool Allow(bool drafted,bool fire,bool waiting,bool moving,bool commanded,bool locked)=>
        drafted && fire && waiting && !moving && !commanded && !locked;
    public static bool InRange(int distanceSquared,float minimum,float maximum,bool clear)=>
        clear && maximum>0 && distanceSquared>=minimum*minimum && distanceSquared<=maximum*maximum;
    public static Swap Choose(CombatMode mode,bool contact,bool approaching,bool inBuffer,bool shot,bool cooling,bool busy,bool warmup,bool canBlade,bool canGun){
        if(!Automatic(mode) || busy)return Swap.Hold;
        if(contact)return canBlade?Swap.Blade:Swap.Hold;
        if(cooling || warmup)return Swap.Hold;
        if(approaching && mode!=CombatMode.Ranged && canBlade)return Swap.Blade;
        if(inBuffer || !shot || !canGun)return Swap.Hold;
        return Swap.Gun;
    }
}

[HarmonyPatch(typeof(JobDriver_Wait),"CheckForAutoAttack")]
static class AutoAttack {
    [HarmonyPriority(Priority.First)]
    static bool Prefix(JobDriver_Wait __instance){
        var p=__instance.pawn;
        if(p==null || !p.Drafted)return true;
        var kit=Armory.DB?.Get(p);
        if(kit==null || !Policy.Automatic(kit.mode) || kit.disabled)return true;
        // Cancelling a warmup synchronously invokes CheckForAutoAttack again.
        if(kit.switching)return false;
        try { Quickdraw.Check(kit); }
        catch(Exception ex){Quickdraw.Fail(kit,ex);}
        return true;
    }
}

static class Quickdraw {
    delegate bool SwapWeapon(Pawn pawn,ThingWithComps weapon,bool dropCurrent,bool intentionalDrop);
    static SwapWeapon sidearms;
    static bool hasSidearms;
    public static void Connect(Harmony h,Type type){
        hasSidearms=true;
        var equip=AccessTools.Method(type,"equipSpecificWeaponFromInventory",new[]{typeof(Pawn),typeof(ThingWithComps),typeof(bool),typeof(bool)});
        if(equip==null || !equip.IsStatic || equip.ReturnType!=typeof(bool))return;
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)){
            if(method.Name!="doCQC" && method.Name!="chooseOptimalMeleeForAttack" &&
                method.Name!="tryCQCWeaponSwapToMelee" && method.Name!="trySwapToMoreAccurateRangedWeapon")continue;
            if(method.GetParameters().FirstOrDefault()?.ParameterType==typeof(Pawn))
                h.Patch(method,prefix:new HarmonyMethod(typeof(Quickdraw),nameof(AllowSidearmsAI)));
        }
        sidearms=(SwapWeapon)equip.CreateDelegate(typeof(SwapWeapon));
    }
    static bool AllowSidearmsAI(Pawn __0){
        if(__0==null || !__0.Drafted)return true;
        var k=Armory.DB?.Get(__0);
        return k==null || k.disabled || k.mode==CombatMode.Off;
    }
    public static void Fail(Kit k,Exception ex){
        k.disabled=true;
        Log.Warning("[ReadyShift] A2 paused for "+k.pawn+" until mode reset. "+ex);
    }
    static bool Ready(Pawn p,Kit k)=>Armory.Eligible(p) && !p.Downed &&
        Policy.Allow(p.Drafted,p.drafter.FireAtWill,p.CurJobDef==JobDefOf.Wait_Combat,p.pather.Moving,p.jobs.jobQueue.AnyPlayerForced,k.ActiveLock) &&
        !p.WorkTagIsDisabled(WorkTags.Violent) && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
        p.inventory!=null && p.equipment.AllEquipmentListForReading.Count<=1 && p.Awake();
    static bool Usable(Pawn p,ThingWithComps t,bool gun){
        if(!Armory.Weapon(t) || t.stackCount!=1 || t.def.stackLimit!=1 || t.def.IsRangedWeapon!=gun ||
           Armory.DB.Blocked(p,t,true) || !EquipmentUtility.CanEquip(t,p) || !EquipmentUtility.QuestLodgerCanEquip(t,p) ||
           !EquipmentUtility.GetPersonaWeaponConfirmationText(t,p).NullOrEmpty() || EquipmentUtility.AlreadyBondedToWeapon(t,p))return false;
        if(!gun)return t.def.IsMeleeWeapon && p.kindDef.canMeleeAttack;
        var v=t.TryGetComp<CompEquippable>()?.PrimaryVerb;
        return v!=null && !v.verbProps.IsMeleeAttack && !(v is Verb_ShootOneUse) &&
            !(v.verbProps.defaultProjectile?.projectile?.explosionRadius>0) && !p.WorkTagIsDisabled(WorkTags.Shooting);
    }
    static ThingWithComps Candidate(Kit k,bool gun){
        var slot=gun?k.ranged:k.melee;
        var p=k.pawn;
        if(k.outfits.managed && k.outfits.battleOn){
            var set=k.outfits.combat;
            var held=p.equipment.Primary;
            if(held!=null && held.def.IsRangedWeapon==gun && (set.Contains(held.GetUniqueLoadID())||k.outfits.Borrowed(held.GetUniqueLoadID())))return null;
            foreach(var t in p.inventory.innerContainer)
                if(t is ThingWithComps configured && Armory.Weapon(t) && t.def.IsRangedWeapon==gun &&
                   (set.Contains(t.GetUniqueLoadID())||k.outfits.Borrowed(t.GetUniqueLoadID())) && Usable(p,configured,gun))return configured;
        }
        if(slot.Empty || slot.Matches(p.equipment.Primary))return null;
        foreach(var thing in p.inventory.innerContainer)
            if(thing is ThingWithComps item && slot.Matches(item) && Usable(p,item,gun))return item;
        return null;
    }
    public static void Check(Kit k){
        var p=k.pawn;
        int now=Find.TickManager.TicksGame;
        if(now<k.nextCheck || !Ready(p,k) || (k.ranged.Empty && k.melee.Empty && !k.outfits.battleOn))return;
        k.nextCheck=now+8;
        var held=p.equipment.Primary;
        if(held!=null && (!Armory.Weapon(held) || held.def.stackLimit!=1 || !EquipmentUtility.QuestLodgerCanUnequip(held,p)))return;
        var warm=p.stances.curStance as Stance_Warmup;
        bool busy=p.stances.FullBodyBusy && warm==null;
        if(busy)return;
        if(warm!=null && (warm.verb==null || warm.verb.EquipmentSource!=held || warm.verb.verbProps.IsMeleeAttack))return;
        if(p.equipment.PrimaryEq?.PrimaryVerb?.Bursting==true)return;
        bool cooling=now<k.nextSwitch;
        bool contact=false,approach=false,buffer=false,shot=false;
        int near=Policy.Near(k.mode,Options.near), far=Policy.Far(k.mode,Options.near,Options.far);
        var targets=p.Map.attackTargetsCache.GetPotentialTargetsFor(p);
        if(targets.Count==0)return;
        var gun=cooling || warm!=null?null:Candidate(k,true);
        var verb=gun?.TryGetComp<CompEquippable>()?.PrimaryVerb;
        float range=verb?.verbProps.AdjustedRange(verb,p)??0f;
        for(int i=0;i<targets.Count;i++){
            var target=targets[i];
            var t=target.Thing;
            if(t==null || !t.Spawned || t.Map!=p.Map || t==p || !t.HostileTo(p))continue;
            int d=p.Position.DistanceToSquared(t.Position);
            if(d>far*far && (gun==null || d>range*range))continue;
            if(t is Pawn enemy && (enemy.Downed || enemy.Dead || enemy.IsPsychologicallyInvisible()))continue;
            if(target.ThreatDisabled(p) || !AttackTargetFinder.IsAutoTargetable(target) || t.Position.Fogged(p.Map))continue;
            if(t is Pawn && d<=2 && ReachabilityImmediate.CanReachImmediate(p,t,PathEndMode.Touch)){contact=true;break;}
            if(cooling || warm!=null)continue;
            bool clear=GenSight.LineOfSightToThing(p.Position,t,p.Map,true);
            if(!clear)continue;
            if(t is Pawn mobile && d<far*far && p.CanReach(t,PathEndMode.Touch,Danger.Deadly)){
                bool closing=mobile.pather?.Moving==true && mobile.pather.nextCell.DistanceToSquared(p.Position)<d;
                bool engaging=mobile.CurJobDef==JobDefOf.AttackMelee && mobile.CurJob.targetA.Thing==p;
                if(d<=near*near && (closing || engaging))approach=true;
                buffer=true;
            }
            if(verb!=null && d<=range*range){
                float min=verb.verbProps.EffectiveMinRange(t,p);
                if(Policy.InRange(d,min,range,clear))shot=true;
            }
        }
        var blade=contact || approach?Candidate(k,false):null;
        var choice=Policy.Choose(k.mode,contact,approach,buffer,shot,cooling,busy,warm!=null,blade!=null,gun!=null);
        if(choice==Swap.Hold)return;
        var next=choice==Swap.Blade?blade:gun;
        k.switching=true;
        try {
            if(warm!=null)p.stances.CancelBusyStanceSoft();
            bool ok=Switch(p,held,next);
            k.nextSwitch=now+Options.cooldown;
            if(!ok)k.nextCheck=now+90;
        } finally {k.switching=false;}
    }
    internal static bool Switch(Pawn p,ThingWithComps old,ThingWithComps next){
        var bag=p.inventory.innerContainer;
        if(!bag.Contains(next) || p.equipment.Primary!=old || old==next)return false;
        if(hasSidearms){
            if(sidearms==null || !sidearms(p,next,false,false))return false;
        }else{
            var equipment=p.equipment.GetDirectlyHeldThings();
            if(old!=null && !equipment.TryTransferToContainer(old,bag,false))return false;
            try {if(!bag.TryTransferToContainer(next,equipment,false))return false;}
            finally {
                if(old!=null && p.equipment.Primary==null && bag.Contains(old) && !bag.TryTransferToContainer(old,equipment,false))
                    Log.Warning("[ReadyShift] Original weapon remains in inventory.");
            }
        }
        return p.equipment.Primary==next && (old==null || bag.Contains(old));
    }
}


