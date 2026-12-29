using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ReadyShift;

public sealed class JobDriver_Fitting:JobDriver {
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>pawn.Reserve(job.targetC,job);
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOn(()=>job.targetA.Thing is not Pawn artisan||!Service.Active(artisan.CurJob)||
            artisan.CurJob.targetB.Thing!=job.targetB.Thing||pawn.Drafted||!OutfitOrders.Ready(pawn)||
            pawn.IsHashIntervalTick(30)&&OutfitOrders.Unsafe(pawn));
        yield return Toils_Goto.GotoCell(TargetIndex.C,PathEndMode.OnCell);
        yield return Toils_General.Wait(15000,TargetIndex.A);
    }
}

public sealed class JobDriver_Service:JobDriver {
    Thing Gear=>job.targetB.Thing;
    Thing Origin=>job.targetQueueB?.FirstOrDefault().Thing;
    IntVec3 Home=>job.targetQueueB?.Count>=2?job.targetQueueB[1].Cell:IntVec3.Invalid;
    Building Bench=>job.targetA.Thing as Building;
    Building Factory=>job.targetQueueA?.FirstOrDefault().Thing as Building;
    bool Oil=>job.def.defName=="RS_Oil";
    bool Stored=>Origin is Building;
    Pawn Client=>Origin as Pawn;
    bool Visiting=>Client!=null&&Client!=pawn;
    bool collected,paid;
    int initial;
    ThingDef requiredPart;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref collected,"rsCollected");
        Scribe_Values.Look(ref paid,"rsPaid");
        Scribe_Values.Look(ref initial,"rsInitial");
        Scribe_Defs.Look(ref requiredPart,"rsPart");
    }
    public override bool TryMakePreToilReservations(bool errorOnFailed){
        if(Gear==null||Origin==null||!Service.AtSource(Gear,Origin)||pawn.carryTracker.CarriedThing!=null)return false;
        initial=Gear.HitPoints;
        requiredPart=job.targetC.Thing?.def;
        if(requiredPart==null||job.count<=0||!Home.InBounds(pawn.Map))return false;
        bool Lock(Building b)=>Service.Working(b)&&pawn.Reserve(b,job)&&pawn.Reserve(b.InteractionCell,job);
        return Lock(Bench)&&(Oil||Lock(Factory))&&pawn.Reserve(job.targetC,job)&&
            (Origin is PersonalStore box?pawn.Reserve(box,job):!Stored||pawn.Reserve(Gear,job)&&pawn.Reserve(Home,job));
    }
    public static bool CanSettle(bool done,int initial,int hp,int held,int count,bool present)=>
        !done&&initial>0&&hp==initial&&count>0&&held==count&&present;
    bool HasEquipment()=>Gear!=null&&!Gear.Destroyed&&(collected?pawn.inventory.innerContainer.Contains(Gear):Service.AtSource(Gear,Origin));
    bool Together()=>!Visiting||Client.Map==pawn.Map&&Client.Position==Home&&Client.CurJobDef?.defName=="RS_Fitting"&&
        Client.CurJob.targetA.Thing==pawn&&Client.CurJob.targetB.Thing==Gear&&!OutfitOrders.Unsafe(Client);
    bool Workable(){
        var net=pawn.Map.GetComponent<HallNetwork>();
        return Service.Working(Bench)&&net.Has(Bench)&&(Oil||Service.Working(Factory)&&net.Has(Factory));
    }
    void Abort()=>EndJobWith(JobCondition.Incompletable);
    void ReleaseItems(JobCondition condition){
        if(Visiting&&Client.Spawned&&Client.CurJobDef?.defName=="RS_Fitting"&&Client.CurJob.targetA.Thing==pawn&&Client.CurJob.targetB.Thing==Gear)
            Client.jobs.EndCurrentJob(paid?JobCondition.Succeeded:JobCondition.InterruptForced);
        if(!pawn.Spawned)return;
        if(!paid&&pawn.carryTracker.CarriedThing!=null&&pawn.carryTracker.CarriedThing==job.targetC.Thing)
            pawn.carryTracker.TryDropCarriedThing(pawn.Position,ThingPlaceMode.Near,out _);
        if(collected&&Gear!=null&&pawn.inventory.innerContainer.Contains(Gear)){
            if(pawn.inventory.innerContainer.TryDrop(Gear,pawn.Position,pawn.Map,ThingPlaceMode.Near,out var placed))
                Messages.Message(Service.T("Dropped"),placed,MessageTypeDefOf.NeutralEvent,false);
            else Messages.Message(Service.T("Held"),pawn,MessageTypeDefOf.NeutralEvent,false);
        }
    }
    Toil Visit(){
        var t=ToilMaker.MakeToil();
        t.initAction=()=>{
            if(Origin is not Building b||!b.Spawned||b.Map!=pawn.Map||b.IsForbidden(pawn)){Abort();return;}
            if(b is PersonalStore)pawn.pather.StartPath(b,PathEndMode.InteractionCell);
            else pawn.pather.StartPath(Home,PathEndMode.Touch);
        };
        t.defaultCompleteMode=ToilCompleteMode.PatherArrival;
        return t;
    }
    bool AtRack()=>Origin is PersonalStore b?pawn.Position==b.InteractionCell:
        ReachabilityImmediate.CanReachImmediate(pawn.Position,Home,pawn.Map,PathEndMode.Touch,pawn);
    void Pickup(){
        if(!AtRack()||!Service.AtSource(Gear,Origin)||Origin.IsForbidden(pawn)){Abort();return;}
        if(Origin is PersonalStore box)collected=box.stock.TryTransferToContainer(Gear,pawn.inventory.innerContainer,false);
        else if(Gear.Position==Home&&!Gear.IsForbidden(pawn)&&pawn.carryTracker.TryStartCarry(Gear))
            collected=pawn.carryTracker.innerContainer.TryTransferToContainer(Gear,pawn.inventory.innerContainer,false);
        if(!collected)Abort();
    }
    void Return(){
        if(!AtRack()||!paid||!HasEquipment()){Abort();return;}
        if(Origin is PersonalStore b){
            if(b.stock.Count<b.Limit&&pawn.inventory.innerContainer.TryTransferToContainer(Gear,b.stock,false))collected=false;
        }else if(Origin is Building_Storage rack&&rack.Accepts(Gear)&&rack.GetSlotGroup().CellsList.Contains(Home)){
            var manager=pawn.Map.reservationManager;
            if(manager.ReservedBy(Home,pawn,job))manager.Release(Home,pawn,job);
            if(StoreUtility.IsGoodStoreCell(Home,pawn.Map,Gear,pawn,Faction.OfPlayer)&&
               pawn.inventory.innerContainer.TryDrop(Gear,Home,pawn.Map,ThingPlaceMode.Direct,out _))collected=false;
        }
        if(collected)Abort();
    }
    void TakePart(){
        var t=job.targetC.Thing;
        if(t==null||t.def!=requiredPart||!t.Spawned||t.Map!=pawn.Map||t.IsForbidden(pawn)||t.stackCount<job.count||!t.IsInAnyStorage()||
           !pawn.Map.reservationManager.ReservedBy(t,pawn,job)){Abort();return;}
        int n=pawn.carryTracker.TryStartCarry(t,job.count,false);
        if(n>0)job.targetC=pawn.carryTracker.CarriedThing;
        if(n!=job.count)Abort();
    }
    void Finish(){
        var t=pawn.carryTracker.CarriedThing;
        if(!Workable()||!Together()||!HasEquipment()||OutfitOrders.Unsafe(pawn)||pawn.Position!=Bench.InteractionCell||
           !CanSettle(paid,initial,Gear.HitPoints,t?.stackCount??0,job.count,t!=null&&t.def==requiredPart&&t==job.targetC.Thing)||
           !Service.Allowed(Oil,initial,Gear.MaxHitPoints)){Abort();return;}
        paid=true;
        pawn.carryTracker.DestroyCarriedThing();
        job.targetC=LocalTargetInfo.Invalid;
        if(Oil)Armory.DB.Maintain(Gear,Find.TickManager.TicksGame);
        else Gear.HitPoints=Service.Goal(Gear.MaxHitPoints);
    }
    protected override IEnumerable<Toil> MakeNewToils(){
        AddFinishAction(ReleaseItems);
        this.FailOn(()=>pawn.Drafted||!OutfitOrders.Ready(pawn)||Origin==null||Origin.Destroyed||!Home.InBounds(pawn.Map)||Origin.Map!=pawn.Map||
            pawn.IsHashIntervalTick(30)&&(OutfitOrders.Unsafe(pawn)||!HasEquipment()||!paid&&(!Workable()||Gear.HitPoints!=initial))||
            !paid&&Visiting&&(Client.Drafted||Client.Downed||Client.Map!=pawn.Map||
                Find.TickManager.TicksGame-job.startTick>5&&(Client.CurJobDef?.defName!="RS_Fitting"||Client.CurJob.targetB.Thing!=Gear)));
        if(Stored){
            yield return Visit();
            yield return Toils_General.Do(Pickup);
        }
        yield return Toils_Goto.GotoThing(TargetIndex.C,PathEndMode.Touch);
        yield return Toils_General.Do(TakePart);
        int time=Service.Duration(Oil,job.count);
        if(!Oil){
            var go=ToilMaker.MakeToil();
            go.initAction=()=>{if(!Workable()){Abort();return;}pawn.pather.StartPath(Factory,PathEndMode.InteractionCell);};
            go.defaultCompleteMode=ToilCompleteMode.PatherArrival;
            yield return go;
            yield return Toils_General.Wait(time/2).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(()=>{if(!Workable()||pawn.Position!=Factory.InteractionCell)Abort();});
        }
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.InteractionCell);
        if(Visiting){
            var wait=ToilMaker.MakeToil();
            wait.defaultCompleteMode=ToilCompleteMode.Never;
            wait.tickAction=()=>{if(Together())ReadyForNextToil();else if(Client.CurJobDef?.defName!="RS_Fitting")Abort();};
            yield return wait;
        }
        yield return Toils_General.Wait(Oil?time:time-time/2,TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(Finish);
        if(Stored){
            yield return Visit();
            yield return Toils_General.Do(Return);
        }
    }
}
