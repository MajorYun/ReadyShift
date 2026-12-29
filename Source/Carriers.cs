using System;
using System.Text;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
namespace ReadyShift;

public sealed class LoadBonus : DefModExtension {
    public float capacity, mass;
    public float CapacityFor(float size){
        if(size<=0 || capacity<=mass)return 0;
        return mass+Math.Min(capacity-mass,21f*size);
    }
}
public static class Carriers {
    public static readonly string[] Names={"RS_Basket","RS_Satchel","RS_Frame","RS_Tactical","RS_Powered"};
    static readonly HashSet<string> legacy=new(StringComparer.OrdinalIgnoreCase){
        "Wolfein_MilitaryBackpack","RK_Backpack","RK_OutdoorBackpack","UFC_Backpack","UFC_Backpack_RB",
        "KT_Backpack","ElectricBackpack","TurbojetBackpack","TurbojetBackpack_Armed","TurbojetBackpack_kindseal",
        "Apparel_PackJump","BackPack"
    };
    public static LoadBonus Bonus(ThingDef d)=>d?.GetModExtension<LoadBonus>();
    public static bool IsPack(ThingDef d)=>d?.apparel!=null && (Bonus(d)!=null || legacy.Contains(d.defName));
    public static Apparel Worn(Pawn p){
        var worn=p?.apparel?.WornApparel;
        if(worn!=null)foreach(var a in worn)if(IsPack(a.def))return a;
        return null;
    }
    public static bool Claimed(Pawn p,Thing t){
        if(t is not Apparel || p?.Faction!=Faction.OfPlayer)return false;
        var owner=Armory.DB?.Owner(t);
        return owner!=null && owner.pawn!=p;
    }
    public static void Assign(Kit k,Apparel item,int role){
        if(item.Destroyed || Claimed(k.pawn,item)){Armory.Reject(L.Taken);return;}
        var s=Slot.For(item,true);
        if(role!=2)k.daily=s;
        if(role!=1)k.battle=Slot.For(item,true);
    }
}
[HarmonyPatch(typeof(MassUtility),nameof(MassUtility.Capacity))]
static class CarrierCapacity {
    [HarmonyPriority(Priority.Last)]
    static void Postfix(Pawn __0,StringBuilder __1,ref float __result){
        if(__result<=0 || __0?.apparel==null)return;
        var fitness=Armory.DB?.Get(__0)?.training;
        if(fitness!=null){
            float trained=fitness.Capacity(Math.Min(__result,35f*__0.BodySize));
            if(trained>0){
                __result+=trained;
                __1?.AppendLine().Append("  - ").Append("RSC3_Fitness".Translate().ToString()).Append("  +").Append(trained.ToString("0.##")).Append(" kg");
            }
        }
        LoadBonus found=null;
        Apparel item=null;
        foreach(var a in __0.apparel.WornApparel){
            var bonus=Carriers.Bonus(a.def);
            if(bonus==null){if(Carriers.IsPack(a.def))return; continue;}
            if(found==null || bonus.capacity>found.capacity){found=bonus;item=a;}
        }
        if(found==null)return;
        float add=found.CapacityFor(__0.BodySize);
        __result+=add;
        if(__1!=null)__1.AppendLine().Append("  - ").Append(item.LabelCap.ToString()).Append("  +").Append(add.ToString("0.##")).Append(" kg");
    }
}
[HarmonyPatch(typeof(PawnRenderUtility),nameof(PawnRenderUtility.RenderAsPack))]
static class CarrierGraphics {
    static void Postfix(Apparel __0,ref bool __result){
        if(!__result && Carriers.Bonus(__0?.def)!=null)__result=true;
    }
}
[HarmonyPatch(typeof(ApparelUtility),nameof(ApparelUtility.CanWearTogether))]
static class SharedBack {
    static void Postfix(ThingDef __0,ThingDef __1,ref bool __result){
        if(__result && Carriers.IsPack(__0) && Carriers.IsPack(__1) &&
           (Carriers.Bonus(__0)!=null || Carriers.Bonus(__1)!=null))__result=false;
    }
}
[HarmonyPatch(typeof(JobDriver_Wear),nameof(JobDriver_Wear.TryMakePreToilReservations))]
static class PackReservation {
    static bool Prefix(JobDriver_Wear __instance)=>!Carriers.Claimed(__instance.pawn,__instance.job.targetA.Thing);
}

