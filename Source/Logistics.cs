using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ReadyShift;
static class C2 {
    public static string T(string key)=>("RSC2_"+key).Translate().ToString();
    public const string Path="ReadyShift/C2/";
    public static bool Eligible(Pawn p)=>Armory.Eligible(p)&&p.Spawned&&p.apparel!=null&&p.inventory!=null;
    public static bool Borrowable(Thing t)=>t!=null&&!t.Destroyed&&t.stackCount==1&&(Armory.Weapon(t)||t is Apparel);
}
public sealed class Loan:IExposable {
    public Slot item=new();
    public string origin;
    public IntVec3 cell=IntVec3.Invalid;
    public bool taken,byRole;
    public void ExposeData(){
        Scribe_Deep.Look(ref item,"loanItem");item??=new Slot();
        Scribe_Values.Look(ref origin,"origin");
        Scribe_Values.Look(ref cell,"cell",IntVec3.Invalid);
        Scribe_Values.Look(ref taken,"taken");
        Scribe_Values.Look(ref byRole,"rsByRole");
    }
    public Building_Storage Rack(Map m)=>m==null?null:m.listerBuildings.allBuildingsColonist.OfType<Building_Storage>()
        .FirstOrDefault(b=>b.Spawned&&A4.Id(b)==origin);
    public Thing Stock(Map m)=>Rack(m)?.GetSlotGroup()?.HeldThings.FirstOrDefault(item.Matches);
    public Thing Locate(Kit k){
        var p=k.pawn;
        if(!C2.Eligible(p))return null;
        return ChangePlan.Carried(p).FirstOrDefault(item.Matches)??k.outfits.Bound(p)?.stock.FirstOrDefault(item.Matches)
             ??Stock(p.Map)??p.Map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon).FirstOrDefault(item.Matches)
             ??p.Map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel).FirstOrDefault(item.Matches);
    }
}
public sealed partial class Loadouts {
    public List<Loan> loans=new();
    internal int nextDelivery;
    public bool Borrowed(string id)=>id!=null&&loans.Any(l=>l.item.id==id);
    public bool ReserveLoan(Loan loan){
        if(loan?.item?.Exact!=true||string.IsNullOrEmpty(loan.origin)||Borrowed(loan.item.id)||Returning)return false;
        loans.Add(loan);return true;
    }
    public static string Allocate(CommandPost desk,Pawn p,Building_Storage rack,Thing t){
        if(!desk.Online||!desk.Network.Has(rack)||!C2.Eligible(p)||desk.Map!=p.Map||
           Service.Worker(p.Map,t)!=null||!C2.Borrowable(t)||!rack.GetSlotGroup().HeldThings.Contains(t)||t.IsForbidden(p)||
           OutfitOrders.Busy(p)||!p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some))return L.NoPath;
        var k=Armory.DB.Get(p,true);
        if(k.outfits.Returning||Armory.DB.Owner(t)!=null)return L.Taken;
        var loan=new Loan{item=Slot.For(t,true),origin=A4.Id(rack),cell=t.Position};
        return k.outfits.ReserveLoan(loan)?null:L.Taken;
    }
    public void MarkPicked(Pawn p){
        foreach(var l in loans)if(p.inventory.innerContainer.Any(l.item.Matches))l.taken=true;
    }
    public void Deliver(Kit k,int now){
        if(loans.Count==0||now<nextDelivery||Returning)return;
        nextDelivery=now+180;
        var p=k.pawn;
        if(!OutfitOrders.Ready(p)||OutfitOrders.Unsafe(p)||p.InBed()||p.CurJob?.playerForced==true||
           p.jobs.jobQueue.AnyPlayerForced||OutfitOrders.Busy(p)||p.CurJobDef?.defName=="RS_Reshelve")return;
        for(int i=loans.Count-1;i>=0;i--){
            var loan=loans[i];
            if(!loan.taken)continue;
            if(loan.Stock(p.Map)!=null){loans.RemoveAt(i);continue;}
            var rack=loan.Rack(p.Map);
            var box=Bound(p);
            if(rack==null||box==null||rack.IsForbidden(p)||box.IsForbidden(p))continue;
            var item=box.stock.FirstOrDefault(loan.item.Matches)??p.inventory.innerContainer.FirstOrDefault(loan.item.Matches);
            if(item==null||!rack.Accepts(item)||!p.CanReserveAndReach(box,PathEndMode.InteractionCell,Danger.Some))continue;
            if(box.stock.Contains(item)&&MassUtility.GearAndInventoryMass(p)+item.GetStatValue(StatDefOf.Mass)>MassUtility.Capacity(p))continue;
            foreach(var cell in rack.GetSlotGroup().CellsList.OrderBy(c=>c==loan.cell?0:1)){
                if(!p.CanReserveAndReach(cell,PathEndMode.Touch,Danger.Some)||!StoreUtility.IsGoodStoreCell(cell,p.Map,item,p,Faction.OfPlayer))continue;
                var j=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RS_Reshelve"),box,cell,rack);
                j.count=item.thingIDNumber;
                p.jobs.TryTakeOrderedJob(j);
                return;
            }
        }
    }
}
public sealed class JobDriver_Reshelve:JobDriver {
    PersonalStore Box=>job.targetA.Thing as PersonalStore;
    Building_Storage Rack=>job.targetC.Thing as Building_Storage;
    IntVec3 Cell=>job.targetB.Cell;
    Thing Parcel=>pawn.inventory.innerContainer.FirstOrDefault(t=>t.thingIDNumber==job.count)??
        Box?.stock.FirstOrDefault(t=>t.thingIDNumber==job.count);
    Loan Record=>Armory.DB.Get(pawn)?.outfits.loans.FirstOrDefault(l=>l.taken&&l.origin==A4.Id(Rack)&&l.item.Matches(Parcel));
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(Box,job,1,-1,null,errorOnFailed)&&pawn.Reserve(Cell,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnDespawnedNullOrForbidden(TargetIndex.C);
        this.FailOn(()=>pawn.Drafted||!OutfitOrders.Ready(pawn)||pawn.IsHashIntervalTick(30)&&OutfitOrders.Unsafe(pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.InteractionCell);
        yield return Toils_General.Do(()=>{
            var t=Parcel;
            if(Record==null||pawn.Position!=Box.InteractionCell||t==null||
                (Box.stock.Contains(t)&&!Box.stock.TryTransferToContainer(t,pawn.inventory.innerContainer,false)))
                EndJobWith(JobCondition.Incompletable);
        });
        yield return Toils_Goto.GotoCell(TargetIndex.B,PathEndMode.Touch);
        yield return Toils_General.Do(()=>{
            var t=Parcel;
            var loan=Record;
            var reservations=pawn.Map.reservationManager;
            if(t==null||loan==null||!Rack.GetSlotGroup().CellsList.Contains(Cell)||!Rack.Accepts(t)||
               !pawn.inventory.innerContainer.Contains(t)||!reservations.ReservedBy(Cell,pawn,job)||
               !ReachabilityImmediate.CanReachImmediate(pawn.Position,Cell,pawn.Map,PathEndMode.Touch,pawn)){
                EndJobWith(JobCondition.Incompletable);return;
            }
            // In 1.7 IsGoodStoreCell calls CanReserveNew, which rejects our own reservation.
            // Revalidate and drop synchronously without yielding between those operations.
            reservations.Release(Cell,pawn,job);
            if(!StoreUtility.IsGoodStoreCell(Cell,pawn.Map,t,pawn,Faction.OfPlayer)||
                !pawn.inventory.innerContainer.TryDrop(t,Cell,pawn.Map,ThingPlaceMode.Direct,out Thing dropped)){
                EndJobWith(JobCondition.Incompletable);return;
            }
            if(dropped==t)Armory.DB.Get(pawn).outfits.loans.Remove(loan);
        });
    }
}
