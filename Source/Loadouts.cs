using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using RimWorld;
using HarmonyLib;
namespace ReadyShift;

static class A4 {
    internal static string Text(string key)=>("RS4_"+key).Translate().ToString();
    internal static string Id(Thing t)=>t?.GetUniqueLoadID();
}
public sealed class Uniform : IExposable {
    public List<Slot> items=new();
    public bool saved, keep;
    public string name;
    public Slot storedPack=new();
    public List<string> preserved=new();
    public List<string> roleLoans=new();
    public bool MissingRoleLoan(List<Loan> current)=>roleLoans.Any(id=>!current.Any(l=>l.item.id==id));
    public bool Preserve(Apparel a)=>keep || a.def.apparel.layers.Any(l=>preserved.Contains(l.defName));
    public string primary;
    public void ExposeData(){
        Scribe_Values.Look(ref name,"name");
        Scribe_Deep.Look(ref storedPack,"profilePack");
        storedPack??=new();
        Scribe_Collections.Look(ref roleLoans,"rsRequiredLoans",LookMode.Value);
        roleLoans??=new();
        Scribe_Collections.Look(ref preserved,"preserved",LookMode.Value);
        preserved??=new();
        Scribe_Collections.Look(ref items,"items",LookMode.Deep);
        items??=new();
        Scribe_Values.Look(ref primary,"primary");
        Scribe_Values.Look(ref saved,"saved");
        Scribe_Values.Look(ref keep,"keep");
    }
    public bool Contains(string id)=>id!=null && (storedPack.id==id || items.Any(s=>s.id==id));
}
public sealed partial class Loadouts : IExposable {
    public Uniform day=new(), combat=new();
    public string locker,home,returnBox;
    public List<Uniform> others=new();
    public Uniform before;
    public List<string> issued=new();
    public bool legacy,once;
    bool lastDraft;
    public void ObserveDraft(bool drafted){
        if(drafted&&!lastDraft&&auto&&managed&&battleOn){
            returnPending=true;safeSince=-1;retry=0;lastError=null;
        }
        lastDraft=drafted;
    }
    public bool Returning=>before!=null || battleOn;
    public bool Claims(string id)=>id!=null&&(id==locker||id==home||id==returnBox);
    public void Select(Kit k,Uniform next){
        if(next==null||next==day||!others.Remove(next))return;
        day.storedPack=k.daily;
        others.Add(day);
        day=next;
        k.daily=day.storedPack;
        day.storedPack=new Slot();
    }
    public Uniform Create(Kit k,string name){
        var next=new Uniform{name=name};
        others.Add(next);Select(k,next);return next;
    }
    public void ForgetReturn(){
        before=null;returnBox=null;issued.Clear();lastDraft=once=false;
        battleOn=returnPending=draftNext=false;safeSince=-1;retry=0;lastError=null;
    }
    public void CommitDeparture(Uniform actual,string location,IEnumerable<string> weapons){
        if(before==null){before=actual;returnBox=location;}
        foreach(var id in weapons)if(id!=null&&!issued.Contains(id))issued.Add(id);
        battleOn=true;
    }
    public string Destination(bool battle){
        if(Returning&&returnBox!=null)return returnBox;
        if(!battle&&!Returning)return home??(legacy?locker:null);
        return locker??(legacy?home:null);
    }
    public bool draftNext;
    public bool battleOn,returnPending,managed,auto=true;
    public int safeSince=-1;
    internal int retry;
    internal string lastError;
    public bool Owns(string id)=>id!=null&&(day.Contains(id)||combat.Contains(id)||before?.Contains(id)==true||
        others.Any(u=>u.Contains(id))||issued.Contains(id)||Borrowed(id));
    public void ExposeData(){
        Scribe_Deep.Look(ref day,"day"); Scribe_Deep.Look(ref combat,"combat");
        day??=new();combat??=new();
        Scribe_Values.Look(ref locker,"locker");
        Scribe_Collections.Look(ref loans,"rsLoans",LookMode.Deep);loans??=new();
        Scribe_Values.Look(ref home,"homeCabinet");
        Scribe_Values.Look(ref returnBox,"returnBox");
        Scribe_Deep.Look(ref before,"departureGear");
        Scribe_Collections.Look(ref others,"dailyProfiles",LookMode.Deep);
        Scribe_Collections.Look(ref issued,"issuedWeapons",LookMode.Value);
        others??=new();issued??=new();
        Scribe_Values.Look(ref legacy,"legacySingleCabinet",true);
        if(Scribe.mode==LoadSaveMode.LoadingVars && locker==null && home==null)legacy=false;
        Scribe_Values.Look(ref once,"singleReturn");
        Scribe_Values.Look(ref lastDraft,"wardrobeLastDraft");
        Scribe_Values.Look(ref draftNext,"draftNext");
        Scribe_Values.Look(ref battleOn,"battleOn");
        Scribe_Values.Look(ref returnPending,"returnPending");
        Scribe_Values.Look(ref managed,"managed");
        Scribe_Values.Look(ref auto,"auto",true);
        Scribe_Values.Look(ref safeSince,"safeSince",-1);
    }
    public bool Safe(int tick,bool allowed){
        if(!allowed||!returnPending||(!auto&&!once)){safeSince=-1;return false;}
        if(safeSince<0||safeSince>tick)safeSince=tick;
        return tick-safeSince>=900;
    }
    public static IEnumerable<PersonalStore> Stores(Pawn p)=>p.Map.listerBuildings.allBuildingsColonist.OfType<PersonalStore>();
    public PersonalStore FindBox(Pawn p,string id)=>id==null||p.Map==null?null:Stores(p).FirstOrDefault(t=>A4.Id(t)==id);
    public PersonalStore Bound(Pawn p,bool battle=true)=>FindBox(p,Destination(battle));
    public void Migrate(Pawn p){
        if(!legacy||home!=null||locker==null)return;
        if(FindBox(p,locker)?.def.defName=="RS_Wardrobe"){home=locker;locker=null;}
    }
}
public sealed class PersonalStore : Building,IThingHolder {
    public ThingOwner<Thing> stock;
    Graphic opened,indicator;
    UnityEngine.Material side,back;
    void SideView(UnityEngine.Vector3 loc,bool field,bool occupied){
        bool rear=Rotation==Rot4.South;
        string prefix=C1.Path+(field?"Locker":"Home");
        var mat=rear?(back??=MaterialPool.MatFrom(prefix+"Back",ShaderDatabase.Cutout)):
            (side??=MaterialPool.MatFrom(prefix+"Side",ShaderDatabase.Cutout));
        float h=field?2f:1f;
        float w=rear?1f:field ? .55f : .42f;
        var mesh=Rotation==Rot4.West?MeshPool.plane10Flip:MeshPool.plane10;
        var transform=UnityEngine.Matrix4x4.TRS(loc,UnityEngine.Quaternion.identity,new UnityEngine.Vector3(w,1,h));
        UnityEngine.Graphics.DrawMesh(mesh,transform,mat,0);
        if(occupied){
            var marker=loc+new UnityEngine.Vector3(0,.025f,h*.34f);
            UnityEngine.Graphics.DrawMesh(MeshPool.plane10,UnityEngine.Matrix4x4.TRS(marker,UnityEngine.Quaternion.identity,
                new UnityEngine.Vector3(.15f,1,.04f)),HallArt.Amber,0);
        }
        Comps_PostDraw();
    }
    protected override void DrawAt(UnityEngine.Vector3 loc,bool flip=false){
        bool field=def.defName=="RS_FieldLocker";
        if(!Spawned || (!field && def.defName!="RS_Wardrobe") || !InteractionCell.InBounds(Map)){
            base.DrawAt(loc,flip);return;
        }
        var p=InteractionCell.GetFirstPawn(Map);
        bool occupied=p!=null&&OutfitOrders.Busy(p)&&p.CurJob.targetA.Thing==this;
        if(Rotation!=Rot4.North){SideView(loc,field,occupied);return;}
        if(!occupied){
            base.DrawAt(loc,flip);return;
        }
        opened??=field?GraphicDatabase.Get<Graphic_Multi>(C1.Path+"LockerOpen",
            ShaderDatabase.Cutout,def.graphicData.drawSize,UnityEngine.Color.white):
            GraphicDatabase.Get<Graphic_Single>(C1.Path+"WardrobeOpen",ShaderDatabase.Cutout,def.graphicData.drawSize,UnityEngine.Color.white);
        opened.Draw(loc,field?Rotation:Rot4.North,this);
        if(field){
            indicator??=GraphicDatabase.Get<Graphic_Multi>(C1.Path+"LockerBusy",
                ShaderDatabase.TransparentPostLight,def.graphicData.drawSize,UnityEngine.Color.white);
            indicator.Draw(loc+UnityEngine.Vector3.up*.025f,Rotation,this);
        }
        Comps_PostDraw();
    }
    public PersonalStore(){stock=new ThingOwner<Thing>(this,false,LookMode.Deep);}
    public int Limit=>def.defName=="RS_Wardrobe"?12:24;
    public ThingOwner GetDirectlyHeldThings()=>stock;
    public void GetChildHolders(List<IThingHolder> list)=>ThingOwnerUtility.AppendThingHoldersFromThings(list,stock);
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Deep.Look(ref stock,"stock",this);
        stock??=new ThingOwner<Thing>(this,false,LookMode.Deep);
    }
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        if(Spawned && stock.Count>0 && !stock.TryDropAll(Position,Map,ThingPlaceMode.Near))
            Log.Warning("[ReadyShift] Could not unload all locker contents at "+Position);
        base.Destroy(mode);
    }
    public override string GetInspectString(){
        var k=Armory.DB?.Resident(this);
        return (base.GetInspectString()+"\n"+(k?.pawn.LabelShortCap.ToString()??A4.Text("Free"))+"   "+stock.Count+"/"+Limit+
            string.Concat(stock.Select(t=>"\n"+t.LabelCap+"  "+t.HitPoints+"/"+t.MaxHitPoints))).Trim();
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var g in base.GetGizmos())yield return g;
        if(Faction!=Faction.OfPlayer)yield break;
        var k=Armory.DB.Resident(this);
        if(k!=null && Armory.Eligible(k.pawn) && k.pawn.Map==Map)
            yield return new Command_Action{defaultLabel=A4.Text("Short"),defaultDesc=A4.Text("Title"),icon=def.uiIcon,
                action=()=>Find.WindowStack.Add(new LoadoutWindow(k))};
        if(stock.Count>0)yield return new Command_Action{defaultLabel=A4.Text("Eject"),defaultDesc=A4.Text("EjectTip"),icon=def.uiIcon,
            action=()=>Find.WindowStack.Add(new FloatMenu(stock.Select(t=>new FloatMenuOption(t.LabelCap,()=>{
                if(Spawned&&stock.Contains(t))stock.TryDrop(t,Position,Map,ThingPlaceMode.Near,out Thing dropped);
            })).ToList()))};
    }
}
// Avoid vanilla immediately replacing a saved uniform. Manual orders still work.
[HarmonyPatch(typeof(JobGiver_OptimizeApparel),"TryGiveJob")]
static class UniformGuard {
    static bool Prefix(Pawn __0)=>Armory.DB?.Get(__0)?.outfits.managed!=true;
}

public sealed class ChangePlan {
    public List<Thing> incoming=new(), outgoing=new(), collect=new();
    public Thing primary;
    public bool stow;
    public float mass,capacity;
    public int ticks;
    public string error;
    public PersonalStore store;
    public static bool Fits(int stock,int taken,int deposited,int limit)=>stock-taken+deposited<=limit;
    public static IEnumerable<Thing> Carried(Pawn p){
        foreach(var t in p.apparel.WornApparel)yield return t;
        if(p.equipment.Primary!=null)yield return p.equipment.Primary;
        foreach(var t in p.inventory.innerContainer)if(t is Apparel || Armory.Weapon(t))yield return t;
    }
    public static IEnumerable<Thing> Choices(Kit k,PersonalStore source=null){
        var p=k.pawn;
        foreach(var t in Carried(p))yield return t;
        if(source!=null){foreach(var t in source.stock)yield return t;}
        else foreach(var box in Loadouts.Stores(p).Where(b=>k.outfits.Claims(A4.Id(b))))
            foreach(var t in box.stock)yield return t;
        foreach(var group in new[]{ThingRequestGroup.Apparel,ThingRequestGroup.Weapon})
            foreach(var t in p.Map.listerThings.ThingsInGroup(group))
                if(t.Spawned && !t.Position.Fogged(p.Map) && !t.IsForbidden(p) && (t is Apparel||Armory.Weapon(t)))yield return t;
    }
    static float Weight(Thing t)=>t.GetStatValue(StatDefOf.Mass)*t.stackCount;
    public static bool Conflict(Thing a,Thing b,Pawn p)=>a is Apparel && b is Apparel &&
        (Carriers.IsPack(a.def)&&Carriers.IsPack(b.def)||!ApparelUtility.CanWearTogether(a.def,b.def,p.RaceProps.body));
    public static ChangePlan Make(Kit k,bool battle,ILookup<string,Thing> ground=null){
        var z=new ChangePlan();
        z.error=z.Check(k,battle,ground);
        return z;
    }
    string Check(Kit k,bool battle,ILookup<string,Thing> ground){
        var p=k.pawn;
        var o=k.outfits;
        bool restore=!battle&&o.before!=null;
        var set=battle?o.combat:restore?o.before:o.day;
        if(battle&&set.MissingRoleLoan(o.loans))return C6.Title("RefreshLoans");
        if(!set.saved && battle && o.loans.Count>0)set=new Uniform{saved=true,keep=true};
        if(!set.saved)return A4.Text("Unsaved");
        store=o.Bound(p,battle);
        if(store==null)return A4.Text(restore?"LostBox":battle||o.Returning?"NeedLocker":"NeedHome");
        if(Armory.DB.Resident(store)!=k)return L.Taken;
        if(store.IsForbidden(p)||!p.CanReach(store,PathEndMode.InteractionCell,Danger.Some))return L.NoPath;
        var bag=p.inventory.innerContainer;
        var gear=Carried(p).ToList();
        var wanted=new List<Thing>();
        var slots=set.items.ToList();
        if(battle)foreach(var loan in o.loans){
            if(!loan.taken && loan.Stock(p.Map)==null)return A4.Text("Missing")+loan.item.label;
            slots.Add(loan.item);
        }
        var pack=battle?k.battle:k.daily;
        if(!restore&&!pack.Empty)slots.Add(pack);
        var needed=new HashSet<string>(slots.Select(s=>s.id));
        // The command table indexes the map once per refresh. Keep ownership, visibility
        // and pawn-specific forbidden checks identical to the individual screen.
        var candidates=ground==null?Choices(k,store):gear.Concat(store.stock).Concat(needed.SelectMany(id=>ground[id])
            .Where(t=>t.Spawned&&t.Map==p.Map&&!t.Position.Fogged(p.Map)&&!t.IsForbidden(p)));
        var pool=candidates.Where(t=>needed.Contains(A4.Id(t))).ToLookup(A4.Id);
        foreach(var slot in slots){
            var t=pool[slot.id].FirstOrDefault(slot.Matches);
            if(t==null){
                if(Loadouts.Stores(p).Any(b=>b!=store&&o.Claims(A4.Id(b))&&b.stock.Any(slot.Matches)))
                    return A4.Text("RouteOther")+" · "+slot.label;
                return A4.Text("Missing")+slot.label;
            }
            if(t.stackCount!=1||t.Destroyed)return A4.Text("Missing")+slot.label;
            if(wanted.Contains(t))continue;
            if(Armory.DB.Owner(t) is Kit owner && owner!=k)return L.Taken+" "+slot.label;
            if(t.Spawned){
                if(!p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some))return L.NoPath+" "+slot.label;
                collect.Add(t);
            }
            if(t is Apparel a){
                if(!a.PawnCanWear(p,false)||!EquipmentUtility.CanEquip(a,p)||!ApparelUtility.HasPartsToWear(p,a.def)||wanted.Any(u=>Conflict(u,a,p)))
                    return L.Conflict+slot.label;
            }else if(!Armory.Weapon(t)||!EquipmentUtility.CanEquip(t,p)||!EquipmentUtility.QuestLodgerCanEquip(t,p)||
                (t!=p.equipment.Primary && (!EquipmentUtility.GetPersonaWeaponConfirmationText(t,p).NullOrEmpty()||EquipmentUtility.AlreadyBondedToWeapon(t,p))))
                return L.Conflict+slot.label;
            wanted.Add(t);
            if(slot.id==set.primary && Armory.Weapon(t))primary=t;
            if(!gear.Contains(t)||t is Apparel && bag.Contains(t))incoming.Add(t);
        }
        primary??=wanted.FirstOrDefault(Armory.Weapon);
        foreach(var t in gear){
            if(wanted.Contains(t))continue;
            if(t is Apparel a){
                if(bag.Contains(t))continue;
                if(set.Preserve(a) && !wanted.Any(x=>Conflict(t,x,p)))continue;
                if(p.apparel.IsLocked(a)||p.outfits?.forcedHandler.IsForced(a)==true||!EquipmentUtility.QuestLodgerCanUnequip(t,p)
                    ||ModsConfig.BiotechActive && a.Wearer==p && t.def.equippedStatOffsets?.Any(s=>s.stat==StatDefOf.MechBandwidth&&s.value>0)==true)return L.Conflict+t.LabelCap;
            }else{
                if(restore){
                    if(!o.issued.Contains(A4.Id(t)))continue;
                }else if(!battle&&!o.Returning&&!wanted.Any(Armory.Weapon))continue;
                if(set.keep || (t!=p.equipment.Primary && !o.Owns(A4.Id(t))))continue;
                if(k.ActiveLock && t==p.equipment.Primary || !EquipmentUtility.QuestLodgerCanUnequip(t,p))return L.UnlockFirst;
            }
            outgoing.Add(t);
        }
        stow=restore&&primary==null&&p.equipment.Primary!=null&&!outgoing.Contains(p.equipment.Primary);
        if(stow&&(k.ActiveLock||!EquipmentUtility.QuestLodgerCanUnequip(p.equipment.Primary,p)))return A4.Text("Stow");
        if(primary!=null&&primary!=p.equipment.Primary&&(k.ActiveLock||p.equipment.Primary!=null&&!EquipmentUtility.QuestLodgerCanUnequip(p.equipment.Primary,p)))return L.UnlockFirst;
        if(collect.Count>0 && MassUtility.GearAndInventoryMass(p)+collect.Sum(Weight)>MassUtility.Capacity(p)+0.01f)
            return A4.Text("Carry");
        if(!Fits(store.stock.Count,incoming.Count(t=>store.stock.Contains(t)),outgoing.Count,store.Limit))return A4.Text("Full");
        float Bonus(Thing t)=>Carriers.Bonus(t.def)?.CapacityFor(p.BodySize)??0;
        capacity=MassUtility.Capacity(p)+incoming.Sum(Bonus)-outgoing.Where(t=>!bag.Contains(t)).Sum(Bonus);
        mass=MassUtility.GearAndInventoryMass(p)+incoming.Where(t=>!bag.Contains(t)).Sum(Weight)-outgoing.Sum(Weight);
        ticks=60+(int)(60*incoming.Concat(outgoing).OfType<Apparel>().Sum(a=>a.GetStatValue(StatDefOf.EquipDelay)));
        if(mass>capacity+0.01f)return A4.Text("Heavy")+(mass-capacity).ToString("0.0")+" kg";
        return null;
    }
}

