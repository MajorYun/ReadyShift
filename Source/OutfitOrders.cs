using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
namespace ReadyShift;

public enum OutfitOrder { Daily=1, Mobilize=2, Standby=3, Return=4 }

static class OutfitOrders {
    public static bool Busy(Pawn p)=>p.CurJobDef?.defName is "RS_Change" or "RS_Reshelve";
    public static bool Ready(Pawn p)=>Armory.Eligible(p)&&p.Spawned&&!p.Downed&&!p.InMentalState&&p.Awake()
        &&!p.Deathresting&&p.inventory!=null&&p.apparel!=null&&p.drafter!=null&&p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
    public static bool Unsafe(Pawn p)=>p.Drafted||p.health.HasHediffsNeedingTend(false)||
        p.mindState.lastHarmTick>=0 && Find.TickManager.TicksGame-p.mindState.lastHarmTick<180 ||
        p.Map.attackTargetsCache.TargetsHostileToFaction(p.Faction).Any(a=>a.Thing!=null&&a.Thing.Spawned&&
            a.Thing.Position.InHorDistOf(p.Position,24f)&&GenHostility.IsActiveThreatToPlayer(a));
    public static void Cancel(Kit k){
        var o=k.outfits;
        o.once=false;o.draftNext=false;o.returnPending=false;o.safeSince=-1;o.retry=0;o.lastError=null;
        if(Busy(k.pawn))k.pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }
    public static void Draft(Kit k){
        var p=k.pawn;
        if(!Armory.Eligible(p)||p.Drafted||p.Downed||p.Deathresting){Armory.Reject(A4.Text("Cannot"));return;}
        var draft=p.GetGizmos().OfType<Command_Toggle>().FirstOrDefault(g=>g.hotKey==KeyBindingDefOf.Command_ColonistDraft);
        if(draft==null||draft.Disabled){Armory.Reject(A4.Text("Cannot"));return;}
        Cancel(k);
        draft.toggleAction();
        if(p.Drafted&&k.outfits.battleOn)k.outfits.ObserveDraft(true);
    }
    public static void Tick(Kit k,int now){
        var p=k.pawn;var o=k.outfits;
        if(p==null||p.Dead){o.returnPending=false;return;}
        if(!o.Safe(now,Ready(p)&&!Unsafe(p)&&!p.InBed()&&!Busy(p)&&p.CurJob?.playerForced!=true&&!p.jobs.jobQueue.AnyPlayerForced)
           ||now<o.retry)return;
        o.retry=now+600;
        string reason=Start(k,OutfitOrder.Return);
        if(reason!=null && o.lastError!=reason)Armory.Reject(p.LabelShortCap+" · "+reason);
        o.lastError=reason;
    }
    public static string Start(Kit k,OutfitOrder order){
        var p=k.pawn;
        if(!Ready(p)||Busy(p)||Unsafe(p)||p.jobs.jobQueue.AnyPlayerForced||p.InBed())return A4.Text("Cannot");
        bool battle=order==OutfitOrder.Mobilize||order==OutfitOrder.Standby;
        var plan=ChangePlan.Make(k,battle);
        if(plan.error!=null)return plan.error;
        if(!p.CanReserve(plan.store))return A4.Text("Occupied");
        var j=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RS_Change"),plan.store);
        j.count=(int)order; j.checkEncumbrance=true;
        foreach(var t in plan.collect)j.AddQueuedTarget(TargetIndex.B,t);
        if(!p.jobs.TryTakeOrderedJob(j))return A4.Text("Cannot");
        k.outfits.safeSince=-1;
        if(order!=OutfitOrder.Return)k.outfits.returnPending=false;
        return null;
    }
}
public sealed class JobDriver_Change : JobDriver {
    PersonalStore Store=>job.targetA.Thing as PersonalStore;
    Kit Person=>Armory.DB.Get(pawn);
    OutfitOrder Order=>(OutfitOrder)job.count;
    bool Battle=>Order==OutfitOrder.Mobilize||Order==OutfitOrder.Standby;
    public override bool TryMakePreToilReservations(bool errorOnFailed){
        if(Battle && originalBag==null)originalBag=pawn.inventory.innerContainer.Where(Armory.Weapon).Select(A4.Id).ToList();
        if(Store==null||!pawn.Reserve(Store,job,1,-1,null,errorOnFailed))return false;
        return job.targetQueueB==null||job.targetQueueB.All(t=>pawn.Reserve(t,job,1,-1,null,errorOnFailed));
    }
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(()=>Person==null || Person.outfits.Destination(Battle)!=A4.Id(Store)||!OutfitOrders.Ready(pawn)||
            pawn.Drafted||pawn.IsHashIntervalTick(30)&&OutfitOrders.Unsafe(pawn));
        var walk=Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.InteractionCell);
        var check=Toils_Jump.JumpIf(walk,()=>job.targetQueueB.NullOrEmpty());
        yield return check;
        yield return Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B,false);
        yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        var pickup=Toils_Haul.TakeToInventory(TargetIndex.B,1).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        pickup.AddFinishAction(()=>{if(Battle&&pawn.inventory!=null)Person?.outfits.MarkPicked(pawn);});
        yield return pickup;
        yield return Toils_Jump.Jump(check);
        yield return walk;
        var wait=Toils_General.Wait(60,TargetIndex.A);
        var begin=wait.initAction;
        wait.initAction=()=>{
            begin?.Invoke();
            if(Battle)Person.outfits.MarkPicked(pawn);
            var z=ChangePlan.Make(Person,Battle);
            if(z.error!=null||z.collect.Count!=0){Stop(z.error);return;}
            ticksLeftThisToil=duration=z.ticks;
        };
        yield return wait.WithProgressBar(TargetIndex.A,()=>1f-(float)ticksLeftThisToil/duration)
            .FailOnCannotTouch(TargetIndex.A,PathEndMode.InteractionCell);
        yield return Toils_General.Do(()=>{
            var k=Person;
            var z=ChangePlan.Make(k,Battle);
            if(OutfitOrders.Unsafe(pawn)||z.error!=null||z.collect.Count>0||z.store!=Store||pawn.Position!=Store.InteractionCell){
                Stop(z.error);return;
            }
            // Ground pickups are already in inventory. Only worn items and the original
            // primary belong to the departure snapshot. Preserve it across rearming.
            Uniform actual=null;
            List<string> borrowed=null;
            if(Battle){
                actual=new Uniform{saved=true,primary=A4.Id(pawn.equipment.Primary)};
                foreach(var a in pawn.apparel.WornApparel)actual.items.Add(Slot.For(a,true));
                if(pawn.equipment.Primary!=null)actual.items.Add(Slot.For(pawn.equipment.Primary,true));
                borrowed=k.outfits.combat.items.Concat(k.outfits.loans.Select(l=>l.item)).Where(s=>s.id!=actual.primary&&originalBag?.Contains(s.id)!=true
                    && DefDatabase<ThingDef>.GetNamedSilentFail(s.type)?.IsWeapon==true)
                    .Select(s=>s.id).ToList();
            }
            if(!Apply(z)){
                Stop(A4.Text("Interrupted"));return;
            }
            var o=k.outfits;
            if(Battle)o.CommitDeparture(actual,A4.Id(Store),borrowed);
            else o.ForgetReturn();
            o.managed=true;o.returnPending=false;o.safeSince=-1;
            if(Order==OutfitOrder.Mobilize){
                // Draft only after this job is finished, outside the toil callback.
                o.draftNext=true;
            }
        });
    }
    List<string> originalBag;
    int duration=60;
    public override void ExposeData(){base.ExposeData();Scribe_Collections.Look(ref originalBag,"preOrderInventory",LookMode.Value);Scribe_Values.Look(ref duration,"duration",60);}
    void Stop(string reason){
        Armory.Reject(pawn.LabelShortCap+" · "+(reason??A4.Text("Interrupted")));
        EndJobWith(JobCondition.Incompletable);
    }
    // Snapshot only the containers involved in this exchange. A failed third-party
    // equip hook must not cause a second item to be generated or a remote item moved.
    bool Apply(ChangePlan z){
        var bag=pawn.inventory.innerContainer;
        var bin=Store.stock;
        var clothes=pawn.apparel.GetDirectlyHeldThings();
        var weapons=pawn.equipment.GetDirectlyHeldThings();
        var original=z.incoming.Concat(z.outgoing).Append(z.primary).Append(pawn.equipment.Primary)
            .Where(t=>t!=null).Distinct().ToDictionary(t=>t,t=>t.holdingOwner);
        bool ok=false;
        try{
            ok=Exchange(z);
            return ok;
        }catch(Exception error){
            Log.Warning("[ReadyShift] Equipment change interrupted. "+error);
            return false;
        }finally{
            if(!ok){
                // Free occupied slots before attempting to restore the previous kit.
                foreach(var pair in original.OrderBy(x=>x.Value==bin||x.Value==bag?0:1)){
                    var t=pair.Key;
                    var src=t.holdingOwner;
                    if(t.Destroyed||t.Spawned||src==pair.Value||pair.Value==null)continue;
                    if(src!=bin&&src!=bag&&src!=clothes&&src!=weapons)continue;
                    if(pair.Value==clothes && !pawn.apparel.CanWearWithoutDroppingAnything(t.def))continue;
                    if(pair.Value==weapons && pawn.equipment.Primary!=null)continue;
                    if(!src.TryTransferToContainer(t,pair.Value,false))
                        Log.Warning("[ReadyShift] Could not restore slot for "+t);
                }
            }
        }
    }
    bool Exchange(ChangePlan z){
        var bag=pawn.inventory.innerContainer;
        var bin=Store.stock;
        var clothes=pawn.apparel.GetDirectlyHeldThings();
        var weapons=pawn.equipment.GetDirectlyHeldThings();
        // Only transfer existing items between holders. Preserve identities and avoid ground drops.
        foreach(var t in z.outgoing.OrderBy(t=>Carriers.IsPack(t.def))){
            var src=bag.Contains(t)?bag:t is Apparel?clothes:weapons;
            if(!src.Contains(t)||!src.TryTransferToContainer(t,bin,false))return false;
        }
        foreach(var t in z.incoming.OrderByDescending(t=>Carriers.IsPack(t.def))){
            if(bin.Contains(t)&&!bin.TryTransferToContainer(t,bag,false))return false;
            if(t is Apparel a){
                if(!bag.Contains(a)||!pawn.apparel.CanWearWithoutDroppingAnything(a.def))return false;
                if(!bag.Remove(a))return false;
                try{pawn.apparel.Wear(a,false,false);}
                finally{
                    if(a.holdingOwner==null&&!a.Spawned&&!a.Destroyed&&!bag.TryAdd(a,false)&&!bin.TryAdd(a,false))
                        GenPlace.TryPlaceThing(a,pawn.Position,pawn.Map,ThingPlaceMode.Near);
                }
                if(a.Wearer!=pawn)return false;
            }
        }
        if(z.stow && pawn.equipment.Primary!=null&&!weapons.TryTransferToContainer(pawn.equipment.Primary,bag,false))return false;
        if(z.primary is ThingWithComps weapon && weapon!=pawn.equipment.Primary)
            return Quickdraw.Switch(pawn,pawn.equipment.Primary,weapon);
        return true;
    }
}
