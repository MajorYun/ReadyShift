using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ReadyShift;

public sealed partial class Armory {
    Dictionary<string,int> care=new();
    void ExposeCare(){
        Scribe_Collections.Look(ref care,"rsCareUntil",LookMode.Value,LookMode.Value);
        care??=new();
    }
    public int Until(Thing item)=>care!=null&&care.Count>0&&item!=null&&care.TryGetValue(item.GetUniqueLoadID(),out int end)?end:0;
    public void Maintain(Thing item,int now)=>care[item.GetUniqueLoadID()]=Service.Expiry(now);
}

[HarmonyPatch(typeof(StatWorker),nameof(StatWorker.FinalizeValue))]
static class MaintainedEquipment {
    static void Postfix(StatRequest __0,ref float __1,StatDef ___stat){
        if(__1<=0||!__0.HasThing||Current.Game==null)return;
        bool aim=___stat==StatDefOf.AimingDelayFactor,melee=___stat==StatDefOf.MeleeCooldownFactor;
        Thing gear;
        if(aim||melee){
            gear=(__0.Thing as Pawn)?.equipment?.Primary;
            if(gear==null||!(aim?gear.def.IsRangedWeapon:gear.def.IsMeleeWeapon))return;
        }else{
            if(___stat!=StatDefOf.ArmorRating_Sharp&&___stat!=StatDefOf.ArmorRating_Blunt&&___stat!=StatDefOf.ArmorRating_Heat)return;
            if(__0.Thing is not Apparel worn||worn.Wearer==null)return;
            gear=worn;
        }
        var db=Armory.DB;
        if(db!=null)__1=Service.Effect(__1,!aim&&!melee,db.Until(gear),Find.TickManager.TicksGame);
    }
}

public sealed class Service {
    public const string Path="ReadyShift/C5/";
    public static string T(string key)=>("RSC5_"+key).Translate().ToString();
    public static int Expiry(int now)=>now+120000;
    public static float Effect(float value,bool armor,int end,int now)=>end>now&&value>0?value*(armor?1.02f:.97f):value;
    public static int Goal(int max)=>(int)Math.Ceiling(max*.9);
    public static bool Report(int hp,int max)=>max>0&&hp*100L<max*65L;
    public static bool Allowed(bool oil,int hp,int max)=>hp>0&&hp<=max&&(oil?hp*100L>=85L*max:hp<Goal(max));
    public static int Duration(bool oil,int count)=>oil?750:1250+Math.Min(2500,80*count);
    public static int Cost(bool oil,int raw,int hp,int max)=>!Allowed(oil,hp,max)||raw<1?0:oil?1:
        Math.Max(1,(int)Math.Ceiling(raw*.4*(Goal(max)-hp)/max));
    public static bool Busy(Pawn p)=>p?.CurJobDef?.defName is "RS_Mend" or "RS_Oil" or "RS_Fitting";
    public static bool Active(Job j)=>j?.def?.defName is "RS_Mend" or "RS_Oil";
    public static Pawn Worker(Map m,Thing t)=>m.mapPawns.FreeColonistsSpawned.FirstOrDefault(p=>Active(p.CurJob)&&p.CurJob.targetB.Thing==t);
    static bool Legacy(Map m,Thing t)=>m.mapPawns.FreeColonistsSpawned.Any(p=>p.CurJobDef?.defName=="OgRepairGearJob"&&p.CurJob.targetB.Thing==t);
    public static void AttachLegacy(Harmony h){
        var type=AccessTools.TypeByName("OgRepairGear.JobDriver_OgRepairGear");
        var method=type?.GetMethod("TryMakePreToilReservations",new[]{typeof(bool)});
        if(method!=null&&method.DeclaringType==type)h.Patch(method,prefix:new HarmonyMethod(typeof(Service),nameof(GuardLegacy)));
    }
    static bool GuardLegacy(JobDriver __instance,ref bool __result){
        var p=__instance.pawn;
        if(p?.Map==null||Worker(p.Map,__instance.job.targetB.Thing)==null)return true;
        __result=false;return false;
    }
    public Thing item,source,material;
    public ThingDef part;
    public Pawn worker;
    public bool oil;
    public int count,ticks;
    public ServiceBench bench;
    public Building_WorkTable factory;
    public string kind,requirement,error;
    public IntVec3 customer=IntVec3.Invalid;
    public static bool Eligible(Thing t)=>C2.Borrowable(t)&&t.def.useHitPoints&&t.HitPoints>0&&t.def.stackLimit==1&&
        !t.def.destroyOnDrop&&!t.def.IsIngestible&&t.def.Verbs?.Any(v=>v.verbClass?.Name.Contains("OneUse")==true)!=true;
    public static bool Working(Building b)=>b!=null&&b.Spawned&&b.Faction==Faction.OfPlayer&&!b.IsForbidden(Faction.OfPlayer)&&
        !b.IsBurning()&&b.TryGetComp<CompBreakdownable>()?.BrokenDown!=true&&b.TryGetComp<CompPowerTrader>()?.PowerOn!=false&&
        b.TryGetComp<CompRefuelable>()?.HasFuel!=false&&(!(b is Building_WorkTable table)||table.CurrentlyUsableForBills());
    public static bool Ready(Pawn p)=>C2.Eligible(p)&&OutfitOrders.Ready(p)&&!OutfitOrders.Unsafe(p)&&!p.InBed()&&
        !Busy(p)&&!C3.Busy(p)&&!OutfitOrders.Busy(p)&&p.CurJob?.playerForced!=true&&!p.jobs.jobQueue.AnyPlayerForced&&p.CurJobDef!=JobDefOf.Rescue&&
        Armory.DB.Get(p)?.outfits.returnPending!=true&&!p.Map.GetComponent<HallNetwork>().roster.Any(r=>r.pawn==p&&r.stage!=RallyStage.Interrupted);
    public static string Kind(Thing t)=>t is Apparel?(Carriers.IsPack(t.def)||t.def.comps?.Any(c=>c.compClass?.Name.Contains("Reloadable")==true)==true?"TacticalBench":"Repair"):
        t.def.IsMeleeWeapon?"MeleeBench":t.def.thingCategories?.Any(c=>c.defName=="Grenades")==true?"ThrowBench":"GunBench";
    public static string Factory(string kind,bool advanced,bool fabric)=>advanced?"FabricationBench":kind=="Repair"&&fabric?"Tailor":
        kind=="MeleeBench"||kind=="Repair"?"Smith":"TableMachining";
    public static bool Matches(string key,string name)=>key switch{
        "Tailor"=>name is "ElectricTailoringBench" or "HandTailoringBench",
        "Smith"=>name is "FueledSmithy" or "ElectricSmithy",_=>name==key};
    public static bool AtSource(Thing t,Thing from)=>from switch{
        Pawn p=>C2.Eligible(p)&&ChangePlan.Carried(p).Contains(t),
        PersonalStore box=>box.Spawned&&box.stock.Contains(t),
        Building_Storage rack=>rack.Spawned&&rack.GetSlotGroup().HeldThings.Contains(t),_=>false};
    public Service(CommandPost desk,Thing t,Thing origin,Pawn p,bool maintain){
        item=t;source=origin;worker=p;oil=maintain;
        error=Plan(desk);
    }
    string Plan(CommandPost desk){
        if(!Eligible(item)||!AtSource(item,source)||source.Map!=desk.Map)return T("Invalid");
        kind=Kind(item);
        int hp=item.HitPoints,max=item.MaxHitPoints;
        if(!Allowed(oil,hp,max))return T(oil?"Low":"Full");
        var costs=item.def.CostList;
        var raw=costs?.Where(c=>c.thingDef!=null&&!c.thingDef.IsWeapon&&!c.thingDef.IsApparel&&c.count>0)
            .OrderByDescending(c=>c.count).FirstOrDefault();
        bool stuff=item.Stuff!=null&&item.def.CostStuffCount>0;
        part=stuff?item.Stuff:raw?.thingDef;
        if(part==null)return T("Unknown");
        count=Cost(oil,stuff?item.def.CostStuffCount:raw.count,hp,max);
        ticks=Duration(oil,count);
        bool advanced=item.def.techLevel>=TechLevel.Spacer||costs?.Any(c=>c.thingDef==ThingDefOf.ComponentSpacer)==true;
        bool fabric=part.stuffProps?.categories?.Any(c=>c.defName is "Fabric" or "Leathery")==true;
        requirement=oil?null:Factory(kind,advanced,fabric);
        var map=desk.Map;
        if(!desk.Online||!Ready(worker)||worker.Map!=map||worker.skills?.GetSkill(SkillDefOf.Crafting)?.TotallyDisabled!=false||
            worker.WorkTagIsDisabled(WorkTags.Crafting))return T("Busy");
        if(Worker(map,item)!=null||Legacy(map,item))return T("Conflict");
        bool Access(Building b)=>Working(b)&&!b.IsForbidden(worker)&&worker.CanReserveAndReach(b,PathEndMode.InteractionCell,Danger.None)
            &&worker.CanReserve(b.InteractionCell);
        var active=desk.Network.Active.ToArray();
        bench=active.OfType<ServiceBench>().FirstOrDefault(b=>b.def.defName=="RS_"+kind&&Access(b));
        if(bench==null)return T("NeedBench")+" · "+DefDatabase<ThingDef>.GetNamed("RS_"+kind).label;
        if(!oil){
            factory=active.OfType<Building_WorkTable>().FirstOrDefault(b=>Matches(requirement,b.def.defName)&&Access(b));
            if(factory==null)return T("NeedBench")+" · "+T(requirement);
        }
        if(source is Pawn owner){
            if(owner!=worker){
                if(!Ready(owner))return T("Busy");
                foreach(var c in GenAdj.CellsAdjacentCardinal(bench)){
                    if(c==bench.InteractionCell||c==factory?.InteractionCell||!C4.Reach(owner,c))continue;
                    customer=c;break;
                }
                if(!customer.IsValid)return T("Space");
            }
        }else{
            var storage=source as Building;
            if(!desk.Network.Has(storage)||storage.IsForbidden(worker)||!worker.CanReserveAndReach(storage,storage.def.hasInteractionCell?PathEndMode.InteractionCell:PathEndMode.Touch,Danger.None)||
               item.Spawned&&(item.IsForbidden(worker)||!worker.CanReserveAndReach(item,PathEndMode.Touch,Danger.None))||
               MassUtility.GearAndInventoryMass(worker)+item.GetStatValue(StatDefOf.Mass)>MassUtility.Capacity(worker))return T("Space");
        }
        material=map.listerThings.ThingsOfDef(part).Where(t=>t!=item&&t.Spawned&&t.stackCount>=count&&!t.IsForbidden(worker)&&
            !t.IsBurning()&&t.IsInAnyStorage()&&t.def.stackLimit>=count&&worker.CanReserveAndReach(t,PathEndMode.Touch,Danger.None))
            .OrderBy(t=>t.Position.DistanceToSquared(worker.Position)).FirstOrDefault();
        return material==null?T("Short"):null;
    }
    public bool Issue(){
        if(error!=null)return false;
        var j=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed(oil?"RS_Oil":"RS_Mend"),bench,item,material);
        j.count=count;
        if(factory!=null)j.AddQueuedTarget(TargetIndex.A,factory);
        j.AddQueuedTarget(TargetIndex.B,source);
        j.AddQueuedTarget(TargetIndex.B,customer.IsValid?customer:source is Building_Storage?item.Position:source.Position);
        if(!C4.Order(worker,j))return false;
        if(customer.IsValid){
            var meet=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RS_Fitting"),worker,item,customer);
            if(!C4.Order((Pawn)source,meet)){
                if(worker.CurJob==j)worker.jobs.EndCurrentJob(JobCondition.InterruptForced);
                return false;
            }
        }
        return true;
    }
}
