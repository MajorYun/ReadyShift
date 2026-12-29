using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
namespace ReadyShift;

[StaticConstructorOnStartup]
static class Startup {
    static Startup(){
        var h=new Harmony("major.readyshift");
        h.PatchAll(typeof(Startup).Assembly);
        Service.AttachLegacy(h);
        var type=AccessTools.TypeByName("PeteTimesSix.SimpleSidearms.Utilities.WeaponAssingment");
        if(type!=null){
            Quickdraw.Connect(h,type);
            foreach(var m in type.GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)){
                if(m.Name!="equipSpecificWeapon" && m.Name!="equipSpecificWeaponFromInventory" && m.Name!="EquipSpecificWeaponFromInventoryAsOffhand")continue;
                var args=m.GetParameters();
                if(m.ReturnType==typeof(bool) && args.Length>=2 && args[0].ParameterType==typeof(Pawn) && args[1].ParameterType==typeof(ThingWithComps))
                    h.Patch(m,prefix:new HarmonyMethod(typeof(Startup),nameof(GuardSidearm)));
            }
        }
        Log.Message("[ReadyShift] C6 Command loaded.");
    }
    static bool GuardSidearm(Pawn __0,ThingWithComps __1){
        var db=Armory.DB;
        if(db==null || __0==null)return true;
        if(__1==null)return db.Get(__0)?.ActiveLock!=true;
        return !db.Blocked(__0,__1,true);
    }
}

[HarmonyPatch(typeof(FloatMenuOptionProvider),"GetOptionsFor",new Type[]{typeof(Thing),typeof(FloatMenuContext)})]
static class Orders {
    static IEnumerable<FloatMenuOption> Postfix(IEnumerable<FloatMenuOption> __result,FloatMenuOptionProvider __instance,Thing __0,FloatMenuContext __1){
        if(!(__instance is FloatMenuOptionProvider_Wear || __instance is FloatMenuOptionProvider_Equip)){
            foreach(var item in __result)yield return item;
            yield break;
        }
        var p=__1.FirstSelectedPawn;
        var t=__0;
        var db=Armory.DB;
        bool managed=db!=null && Armory.Eligible(p) && t!=null && t.Spawned;
        foreach(var original in __result){
            if(original==null || !managed || original.Disabled){yield return original;continue;}
            if(__instance is FloatMenuOptionProvider_Wear && Carriers.Claimed(p,t)){yield return new FloatMenuOption(L.Taken,null);continue;}
            if(Options.normalWear && __instance is FloatMenuOptionProvider_Wear && t is Apparel clothing && p.outfits!=null){
                yield return original;
                yield return new FloatMenuOption(L.NormalWear+t.LabelCap,()=>Wear(p,clothing));
            }else if(__instance is FloatMenuOptionProvider_Equip && Armory.Weapon(t)){
                if(db.Blocked(p,t,true)){
                    yield return new FloatMenuOption(db.Blocked(p,t,false)?L.Taken:L.UnlockFirst,null);
                }else{
                    yield return original;
                    if(Options.assignments && t.stackCount==1 && EquipmentUtility.GetPersonaWeaponConfirmationText(t,p).NullOrEmpty() && !EquipmentUtility.AlreadyBondedToWeapon(t,p)){
                        yield return new FloatMenuOption(L.ForceEquip+t.LabelCap,()=>{
                            if(!Armory.CanOrder(p,t) || db.Blocked(p,t,true))return;
                            var before=p.jobs.jobQueue.Select(q=>q.job.loadID).ToHashSet();
                            if(p.CurJob!=null)before.Add(p.CurJob.loadID);
                            original.action();
                            var pending=p.jobs.jobQueue.Select(q=>q.job).Prepend(p.CurJob)
                                .FirstOrDefault(j=>j?.def==JobDefOf.Equip && j.targetA.Thing==t && !before.Contains(j.loadID));
                            if(pending!=null){
                                var kit=db.Get(p,true); kit.PruneJobs();kit.lockJobs.Add(pending.loadID);
                            }
                            else if(p.equipment.Primary==t)db.Get(p,true).locked=t.GetUniqueLoadID();
                            else Armory.Reject(L.LockHint);
                        });
                    }
                }
                if(Options.assignments && t.stackCount==1 && !db.Blocked(p,t,false))
                    yield return new FloatMenuOption((t.def.IsRangedWeapon?L.ClaimGun:L.ClaimBlade)+t.LabelCap,()=>db.Assign(p,t,true));
            }else yield return original;
        }
    }
    internal static void Wear(Pawn p,Apparel t){
        if(!Armory.CanOrder(p,t))return;
        foreach(var old in p.apparel.WornApparel)
            if((p.outfits.forcedHandler.IsForced(old) || p.apparel.IsLocked(old)) && !ApparelUtility.CanWearTogether(t.def,old.def,p.RaceProps.body)){
                Armory.Reject(L.Conflict+old.LabelCap);return;
            }
        void Order(){
            if(!t.Spawned || p.Map!=t.Map)return;
            var k=Armory.DB.Get(p,true);
            k.PruneJobs();
            t.SetForbidden(false);
            var job=JobMaker.MakeJob(JobDefOf.Wear,t);
            int id=job.loadID; k.wearJobs.Add(id);
            if(!p.jobs.TryTakeOrderedJob(job))k.wearJobs.Remove(id);
        }
        if(ModsConfig.BiotechActive && MechanitorUtility.TryConfirmBandwidthLossFromDroppingThing(p,ApparelUtility.GetApparelReplacedByNewApparel(p,t),Order))return;
        Order();
    }
}

[HarmonyPatch(typeof(JobDriver),nameof(JobDriver.Cleanup))]
static class Finished {
    static void Prefix(JobDriver __instance,JobCondition __0){
        if(!(__instance is JobDriver_Wear || __instance is JobDriver_Equip))return;
        var p=__instance.pawn; var job=__instance.job;
        if(job==null || p==null)return;
        var k=Armory.DB?.Get(p);
        if(k==null)return;
        if(__instance is JobDriver_Wear && k.wearJobs.Remove(job.loadID)){
            if(job.targetA.Thing is Apparel t && t.Wearer==p)p.outfits?.forcedHandler.SetForced(t,false);
        }
        if(__instance is JobDriver_Equip && k.lockJobs.Remove(job.loadID)){
            if(__0==JobCondition.Succeeded && p.equipment?.Primary is Thing w && w==job.targetA.Thing)
                k.locked=w.GetUniqueLoadID();
        }
    }
}
[HarmonyPatch]
static class Reservations {
    static IEnumerable<MethodBase> TargetMethods(){
        yield return AccessTools.Method(typeof(JobDriver_Equip),"TryMakePreToilReservations");
        yield return AccessTools.Method(typeof(JobDriver_TakeInventory),"TryMakePreToilReservations");
    }
    static bool Prefix(JobDriver __instance){
        return !Carriers.Claimed(__instance.pawn,__instance.job.targetA.Thing) && Armory.DB?.Blocked(__instance.pawn,__instance.job.targetA.Thing,__instance is JobDriver_Equip)!=true;
    }
}


