using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using RimWorld;
namespace ReadyShift;
public enum RallyStage { Changing, March, Arrived, Interrupted, Returning }
public sealed class RallyEntry:IExposable {
    public Pawn pawn;
    public IntVec3 cell=IntVec3.Invalid;
    public RallyStage stage;
    public int jobId=-1;
    public bool draftedHere;
    public Squad bySquad;
    public void ExposeData(){
        Scribe_References.Look(ref pawn,"pawn");
        Scribe_Values.Look(ref cell,"cell",IntVec3.Invalid);
        Scribe_Values.Look(ref stage,"stage");
        Scribe_Values.Look(ref jobId,"jobID",-1);
        Scribe_Values.Look(ref bySquad,"rsOrderedBy");
        Scribe_Values.Look(ref draftedHere,"draftedHere");
    }
    public static RallyStage Observe(bool available,bool mine,bool drafted,bool there){
        if(!available||!drafted)return RallyStage.Interrupted;
        if(there)return RallyStage.Arrived;
        return mine?RallyStage.March:RallyStage.Interrupted;
    }
    public bool Mine=>jobId>=0&&pawn.CurJob?.loadID==jobId;
    public void Move(){
        if(!pawn.Drafted||pawn.jobs.jobQueue.AnyPlayerForced||pawn.CurJob?.playerForced==true&&pawn.CurJobDef!=JobDefOf.Wait_Combat||
            !cell.Standable(pawn.Map)||!pawn.CanReach(cell,PathEndMode.OnCell,Danger.Deadly)){
            stage=RallyStage.Interrupted;return;
        }
        if(pawn.Position==cell){stage=RallyStage.Arrived;jobId=-1;return;}
        var j=JobMaker.MakeJob(JobDefOf.Goto,cell);
        int id=j.loadID;
        stage=pawn.jobs.TryTakeOrderedJob(j)?RallyStage.March:RallyStage.Interrupted;
        jobId=id;
    }
    public void Update(Map map){
        if(stage==RallyStage.Interrupted)return;
        if(!C2.Eligible(pawn)||pawn.Map!=map||pawn.Downed||pawn.InMentalState){stage=RallyStage.Interrupted;return;}
        var o=Armory.DB.Get(pawn)?.outfits;
        if(stage==RallyStage.Returning){
            if(o?.Returning==true&&!o.returnPending)stage=RallyStage.Interrupted;
            return;
        }
        if(stage==RallyStage.Changing){
            if(Mine||o?.draftNext==true)return;
            if(o?.battleOn==true&&pawn.Drafted)Move();else stage=RallyStage.Interrupted;
            return;
        }
        stage=Observe(true,Mine,pawn.Drafted,pawn.Position==cell);
    }
}
public sealed partial class HallNetwork {
    public List<RallyEntry> roster=new();
    public IntVec3 rally=IntVec3.Invalid;
    public int Arrived=>roster.Count(r=>r.stage==RallyStage.Arrived);
    public override void MapComponentTick(){
        TickTraining();
        if(roster.Count==0||Find.TickManager.TicksGame%15!=0)return;
        roster.RemoveAll(r=>r.pawn==null||r.pawn.Dead||r.pawn.Map!=map||
            r.stage==RallyStage.Returning&&Armory.DB.Get(r.pawn)?.outfits.Returning!=true);
        foreach(var r in roster)r.Update(map);
    }
    public static bool Claim(HashSet<IntVec3> cells,IntVec3 target)=>target.IsValid&&cells.Add(target);
    public string Send(CommandPost desk,IEnumerable<Pawn> selected,IntVec3 target,bool equipped,Squad source=Squad.None){
        if(!Local(desk)||!desk.Online||!target.InBounds(map)||!target.Standable(map))return C2.T("BadCell");
        var taken=new HashSet<IntVec3>(roster.Where(e=>e.stage!=RallyStage.Interrupted).Select(e=>e.cell));
        var failures=new List<string>();
        int sent=0;
        foreach(var p in selected.Distinct()){
            var prior=source==Squad.None||!equipped?null:roster.FirstOrDefault(e=>e.pawn==p&&e.bySquad==source);
            bool redirect=prior!=null&&C6.CanRecall(prior.stage,prior.Mine,p.Position==prior.cell);
            if(redirect)taken.Remove(prior.cell);
            if(!C2.Eligible(p)||p.Map!=map||p.Downed||p.InMentalState||p.jobs.jobQueue.AnyPlayerForced||
                roster.Any(e=>e.pawn==p&&e.stage!=RallyStage.Interrupted&&(!redirect||e!=prior))||!redirect&&!C3.Busy(p)&&!Service.Busy(p)&&p.CurJob?.playerForced==true&&p.CurJobDef!=JobDefOf.Wait_Combat){
                if(redirect)taken.Add(prior.cell);
                failures.Add(p.LabelShortCap+" · "+C2.T("Occupied"));continue;
            }
            var spot=IntVec3.Invalid;
            foreach(var c in GenRadial.RadialCellsAround(target,8,true)){
                if(!c.InBounds(map)||!c.Standable(map)||c.Fogged(map)||c.GetFirstPawn(map) is Pawn other&&other!=p||
                   !p.CanReserveAndReach(c,PathEndMode.OnCell,Danger.Deadly)||!Claim(taken,c))continue;
                spot=c;break;
            }
            if(!spot.IsValid){if(redirect)taken.Add(prior.cell);failures.Add(p.LabelShortCap+" · "+C2.T("BadCell"));continue;}
            if(redirect)Cancel(prior,false);
            if(Service.Busy(p))p.jobs.EndCurrentJob(JobCondition.InterruptForced);
            var k=Armory.DB.Get(p,true);
            var row=new RallyEntry{bySquad=source,pawn=p,cell=spot,draftedHere=redirect?prior.draftedHere:!p.Drafted};
            string error=null;
            if(equipped){
                if(!p.Drafted)OutfitOrders.Draft(k);
                row.Move();
                if(row.stage==RallyStage.Interrupted){
                    if(row.draftedHere&&p.Drafted)p.drafter.Drafted=false;
                    error=C2.T("Occupied");
                }
            }else{
                error=OutfitOrders.Start(k,OutfitOrder.Mobilize);
                if(error==null){row.jobId=p.CurJob?.loadID??-1;row.stage=RallyStage.Changing;}
            }
            if(error!=null){taken.Remove(spot);failures.Add(p.LabelShortCap+" · "+error);continue;}
            roster.RemoveAll(e=>e.pawn==p);roster.Add(row);sent++;
        }
        if(sent>0)rally=target;
        return failures.Count==0?null:string.Join("\n",failures);
    }
    public void Cancel(RallyEntry row,bool restore){
        var p=row.pawn;
        if(!C2.Eligible(p)||p.Map!=map){roster.Remove(row);return;}
        var k=Armory.DB.Get(p,true);
        if(row.Mine&&row.stage==RallyStage.Changing)OutfitOrders.Cancel(k);
        if(row.Mine&&row.stage==RallyStage.March)p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        if(!restore && row.stage==RallyStage.Returning)OutfitOrders.Cancel(k);
        if(restore){
            if(p.Drafted)p.drafter.Drafted=false;
            if(k.outfits.Returning){
                k.outfits.once=true;k.outfits.returnPending=true;k.outfits.safeSince=-1;
                row.stage=RallyStage.Returning;row.jobId=-1;return;
            }
        }
        roster.Remove(row);
    }
}
