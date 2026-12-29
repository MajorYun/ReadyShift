using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
namespace ReadyShift;

public sealed class Slot : IExposable {
    public string id, label, type, material;
    public int quality=-1, hp;
    public bool Exact => !string.IsNullOrEmpty(id);
    public bool Empty => string.IsNullOrEmpty(type);
    public void ExposeData(){
        Scribe_Values.Look(ref id,"id"); Scribe_Values.Look(ref label,"label");
        Scribe_Values.Look(ref type,"type"); Scribe_Values.Look(ref material,"material");
        Scribe_Values.Look(ref quality,"quality",-1); Scribe_Values.Look(ref hp,"hp");
    }
    public static Slot For(Thing t,bool exact) => new Slot {
        id=exact?t.GetUniqueLoadID():null, type=t.def.defName,
        label=exact?t.LabelCap.ToString():t.def.LabelCap.ToString()
    };
    public bool Matches(Thing t){
        if(t==null || t.Destroyed || t.def.defName!=type) return false;
        if(Exact) return id==t.GetUniqueLoadID();
        return (material==null || t.Stuff?.defName==material)
            && (quality<0 || (t.TryGetQuality(out var q) && (int)q>=quality))
            && (hp==0 || t.HitPoints*100>=t.MaxHitPoints*hp);
    }
}
public sealed partial class Kit : IExposable {
    public Pawn pawn;
    public Slot ranged=new Slot(), melee=new Slot(), daily=new Slot(), battle=new Slot();
    public Loadouts outfits=new();
    public Conditioning training=new();
    public string locked;
    public CombatMode mode;
    public int nextSwitch;
    internal int nextCheck;
    internal bool switching, disabled;
    public HashSet<int> wearJobs=new(), lockJobs=new();
    public void PruneJobs(){
        bool Invalid(int id)=>pawn.CurJob?.loadID!=id && !pawn.jobs.jobQueue.Any(q=>q.job.loadID==id);
        wearJobs.RemoveWhere(Invalid);lockJobs.RemoveWhere(Invalid);
    }
    public void ExposeData(){
        Scribe_References.Look(ref pawn,"pawn");
        ExposePosting();
        Scribe_Deep.Look(ref training,"rsTraining");training??=new();
        Scribe_Deep.Look(ref outfits,"loadouts"); outfits ??= new();
        Scribe_Deep.Look(ref daily,"dailyPack"); Scribe_Deep.Look(ref battle,"battlePack");
        daily ??= new Slot(); battle ??= new Slot();
        Scribe_Deep.Look(ref ranged,"ranged"); Scribe_Deep.Look(ref melee,"melee");
        Scribe_Collections.Look(ref wearJobs,"wearJobs",LookMode.Value);
        Scribe_Collections.Look(ref lockJobs,"lockJobs",LookMode.Value);
        wearJobs ??= new(); lockJobs ??= new();
        Scribe_Values.Look(ref locked,"locked");
        Scribe_Values.Look(ref mode,"combatMode",CombatMode.Off);
        Scribe_Values.Look(ref nextSwitch,"nextSwitch");
        ranged ??= new Slot(); melee ??= new Slot();
    }
    public bool Owns(string id)=>id!=null && (outfits.Owns(id) || locked==id || daily.id==id || battle.id==id || ranged.id==id || melee.id==id);
    public bool ActiveLock => locked!=null && pawn.equipment?.Primary?.GetUniqueLoadID()==locked;
    public void Set(bool gun, Slot slot){if(gun) ranged=slot; else melee=slot;}
}
public sealed partial class Armory : GameComponent {
    public Armory(Game game){}
    public Kit Resident(Thing locker)=>kits.FirstOrDefault(k=>k.pawn!=null && !k.pawn.Dead && k.outfits.Claims(locker.GetUniqueLoadID()));
    public override void GameComponentTick(){
        int now=Find.TickManager.TicksGame;
        for(int i=kits.Count-1;i>=0;i--){
            var k=kits[i];
            if(k.outfits.draftNext){
                k.outfits.draftNext=false;
                if(OutfitOrders.Ready(k.pawn) && !k.pawn.Drafted && k.pawn.CurJob?.playerForced!=true)OutfitOrders.Draft(k);
            }
            if(k.outfits.battleOn&&k.pawn!=null)k.outfits.ObserveDraft(k.pawn.Drafted);
            if(now%60==0 && k.outfits.loans.Count!=0)k.outfits.Deliver(k,now);
            if(now%30==0 && k.outfits.returnPending)OutfitOrders.Tick(k,now);
        }
    }
    public override void FinalizeInit(){
        base.FinalizeInit();
        foreach(var k in kits)if(k.pawn?.Spawned==true)k.outfits.Migrate(k.pawn);
        var tab=InspectTabManager.GetSharedInstance(typeof(ITab_ReadyShift));
        foreach(var def in DefDatabase<ThingDef>.AllDefsListForReading){
            var tabs=def.inspectorTabsResolved;
            if(def.race?.Humanlike!=true || tabs==null || tabs.Any(t=>t is ITab_ReadyShift))continue;
            def.inspectorTabsResolved=new List<InspectTabBase>(tabs){tab};
        }
    }
    public static Armory DB => Current.Game?.GetComponent<Armory>();
    List<Kit> kits=new List<Kit>();
    int schema=1;
    public override void ExposeData(){
        ExposeCare();
        ExposeTemplates();
        Scribe_Values.Look(ref schema,"schema",1);
        Scribe_Collections.Look(ref kits,"kits",LookMode.Deep);
        kits ??= new List<Kit>();
        if(Scribe.mode==LoadSaveMode.PostLoadInit) kits.RemoveAll(k=>k?.pawn==null);
    }
    public Kit Get(Pawn p,bool create=false){
        var k=kits.FirstOrDefault(v=>v.pawn==p);
        if(k==null && create){ k=new Kit{pawn=p}; kits.Add(k); }
        return k;
    }
    public Kit Owner(Thing t){
        if(t==null || kits.Count==0)return null;
        string id=t.GetUniqueLoadID();
        return kits.FirstOrDefault(k=>k.pawn!=null && !k.pawn.Dead && k.pawn.Faction==Faction.OfPlayer && k.Owns(id));
    }
    public static bool Weapon(Thing t)=>t!=null && !t.Destroyed && t.def.IsWeapon && t.def.equipmentType==EquipmentType.Primary;
    public static bool Eligible(Pawn p)=>p!=null && p.IsColonistPlayerControlled && p.equipment!=null && !p.Dead;
    public static void Reject(string text)=>Messages.Message(text,MessageTypeDefOf.RejectInput,false);
    public bool Blocked(Pawn p,Thing t,bool equip) {
        if(!Weapon(t) || p?.Faction!=Faction.OfPlayer || kits.Count==0)return false;
        var owner=Owner(t);
        return (owner!=null && owner.pawn!=p) || (equip && Get(p)?.ActiveLock==true && p.equipment.Primary!=t);
    }
    public void Assign(Pawn p,Thing t,bool exact){
        if(!Eligible(p)||!Weapon(t))return;
        if(exact && (t.stackCount!=1 || Blocked(p,t,false))){ Reject(L.Claimed);return; }

        bool gun=t.def.IsRangedWeapon;
        var kit=Get(p,true);
        kit.Set(gun,Slot.For(t,exact));
        Messages.Message(p.LabelShortCap+" · "+(gun?L.Ranged:L.Melee)+"  "+t.LabelCap,MessageTypeDefOf.TaskCompletion,false);
    }
    public static bool CanOrder(Pawn p,Thing t){
        if(!t.Spawned || p.Map!=t.Map || !p.CanReach(t,PathEndMode.Touch,Danger.Deadly)){
            Reject(L.NoPath);return false;
        }
        return true;
    }
}



