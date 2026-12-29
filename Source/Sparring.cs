using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ReadyShift;

public sealed partial class Session {
    public Pawn partner,coach,watch;
    public DrillStation bench;
    public IEnumerable<Pawn> Team {
        get {yield return pawn;if(partner!=null)yield return partner;if(coach!=null)yield return coach;if(watch!=null)yield return watch;}
    }
    bool SharesRole(Session other)=>(coach!=null||watch!=null)&&(other.coach!=null||other.watch!=null)&&bench!=null&&bench==other.bench||Team.Any(p=>p!=null&&other.Team.Any(q=>ReferenceEquals(p,q)));
    void ExposePair(){
        Scribe_References.Look(ref partner,"partner");Scribe_References.Look(ref coach,"coach");
        Scribe_References.Look(ref watch,"watch");Scribe_References.Look(ref bench,"bench");
    }
}

public sealed partial class DrillStation {
    public bool PairSite=>Kind is "Court" or "Mat";
    void DrawPractice(Vector3 loc,int now){
        if(now-flash>75||!Spawned)return;
        var first=Place(false).GetFirstPawn(Map);
        var second=Place(true).GetFirstPawn(Map);
        if(first?.CurJobDef?.defName!="RS_Spar"||second?.CurJobDef?.defName!="RS_Spar"||
           first.CurJob.targetA.Thing!=this||second.CurJob.targetA.Thing!=this)return;
        var q=Quaternion.AngleAxis(Rotation.AsAngle,Vector3.up);
        for(int side=-1;side<=1;side+=2){
            float reach=.5f+.5f*Mathf.Sin(now*Mathf.PI/35f+side*Mathf.PI/2f);
            bool armed=Kind=="Court";
            float length=armed?.76f:.14f;
            float offset=armed?.56f-.17f*reach:.30f-.18f*reach;
            var point=loc+q*new Vector3(side*offset,0,side*.105f);
            point.y=AltitudeLayer.PawnState.AltitudeFor();
            var angle=q*Quaternion.AngleAxis(armed?48f-60f*reach:0f,Vector3.up);
            Graphics.DrawMesh(MeshPool.plane10,Matrix4x4.TRS(point,angle,new Vector3(length,1,armed?.065f:.14f)),side<0?HallArt.Light:HallArt.Amber,0);
        }
    }
    Command_Action PairCommand()=>new(){defaultLabel=C4.L("Title"),defaultDesc=C4.L("Help"),
        icon=ContentFinder<Texture2D>.Get(C4.Path+"Duel"),action=()=>Find.WindowStack.Add(new SparWindow(null,this))};
    public static IntVec3 Spot(IntVec3 center,Rot4 rot,bool court,bool right){
        var size=new IntVec2(court?5:2,court?3:1);
        var rect=GenAdj.OccupiedRect(center,rot,size);
        var dir=IntVec3.East.RotatedBy(rot);
        if(court)return center+(right?dir:dir*-1);
        return new IntVec3(right==(dir.x>0)?rect.maxX:rect.minX,center.y,right==(dir.z>0)?rect.maxZ:rect.minZ);
    }
    public IntVec3 Place(bool right)=>Spot(Position,Rotation,Kind=="Court",right);
}

static class C4 {
    public const string Path="ReadyShift/C4/";
    public static string L(string key)=>("RSC4_"+key).Translate().ToString();
    public static void Icon(Rect r,string key)=>GUI.DrawTexture(r,ContentFinder<Texture2D>.Get(Path+key));
    public static bool Free(Pawn p,Map map,bool auto,bool spectator=false){
        if(!C2.Eligible(p)||p.Map!=map||!C3.Fit(p,spectator?Course.Lift:Course.Fist)||C3.Busy(p)||OutfitOrders.Busy(p)||
           p.CurJob?.playerForced==true||p.jobs.jobQueue.AnyPlayerForced||p.CurJobDef==JobDefOf.Rescue||
           Armory.DB.Get(p)?.outfits.returnPending==true||map.GetComponent<HallNetwork>().roster.Any(r=>r.pawn==p&&r.stage!=RallyStage.Interrupted))return false;
        return !auto||p.timetable?.CurrentAssignment!=TimeAssignmentDefOf.Sleep&&
            (p.mindState.IsIdle||p.CurJobDef==JobDefOf.GotoWander||p.CurJobDef==JobDefOf.Wait_Wander||
             p.timetable?.CurrentAssignment==TimeAssignmentDefOf.Joy&&p.CurJobDef?.joyKind!=null);
    }
    internal static bool Reach(Pawn p,IntVec3 cell)=>cell.InBounds(p.Map)&&cell.Standable(p.Map)&&!cell.IsForbidden(p)&&
        (cell.GetFirstPawn(p.Map)==null||cell.GetFirstPawn(p.Map)==p)&&p.CanReserveAndReach(cell,PathEndMode.OnCell,Danger.None);
    public static string Validate(Session s){
        if(s.site==null||!s.site.PairSite||!s.site.Usable)return C3.T("Fault");
        if(s.pawn==null||s.partner==null||s.Team.Distinct().Count()!=s.Team.Count())return L("Distinct");
        if(s.coach!=null&&(s.coach.skills?.GetSkill(SkillDefOf.Melee)?.Level??0)<8)return L("Rank");
        if(s.coach!=null||s.watch!=null){
            if(s.bench==null||!s.bench.Usable||s.bench.Map!=s.site.Map||s.bench.Kind!="Seats"||
               !s.bench.Position.InHorDistOf(s.site.Position,10f))return L("Seat");
        }
        return null;
    }
    internal static bool Order(Pawn p,Job job){
        bool accepted=p.jobs.TryTakeOrderedJob(job);
        if(accepted&&p.CurJob==job)return true;
        p.jobs.jobQueue.RemoveAll(p,j=>ReferenceEquals(j,job));
        return false;
    }
    public static bool Launch(Session s,bool auto){
        bool Reject(string t){if(!auto)Messages.Message(t,MessageTypeDefOf.RejectInput,false);return false;}
        var site=s.site;
        if(site==null||!site.Usable||!Free(s.pawn,site.Map,auto))return Reject(C3.T("Busy"));
        var map=site.Map;
        if(auto&&(s.coach!=null||s.watch!=null)&&!map.GetComponent<HallNetwork>().Has(s.bench))return false;
        if(auto&&(s.partner==null||s.partner.Dead||!s.partner.Spawned||s.partner.Map!=map)){
            var dummy=map.GetComponent<HallNetwork>().Active.OfType<DrillStation>().FirstOrDefault(b=>b.Kind=="Dummy"&&C3.Check(s.pawn,b,out _,out _)==null);
            return dummy!=null&&C3.Start(s.pawn,dummy,true);
        }
        var reason=Validate(s);
        if(reason!=null)return Reject(reason);
        if(!Free(s.partner,map,auto)||!s.pawn.CanReserve(site))return Reject(C3.T("Busy"));
        var kit=site.Kind=="Court"?map.listerBuildings.allBuildingsColonist.OfType<DrillStation>()
            .Where(b=>b.Kind=="SparKit"&&C3.Available(s.pawn,b)).OrderBy(b=>b.Position.DistanceToSquared(site.Position)).FirstOrDefault():null;
        if(site.Kind=="Court"&&kit==null)return Reject(C3.T("SparKit"));
        var people=new[]{s.pawn,s.partner,s.coach,s.watch};
        var places=new[]{site.Place(false),site.Place(true),s.bench?.Place(false)??IntVec3.Invalid,s.bench?.Place(true)??IntVec3.Invalid};
        for(int i=0;i<4;i++){
            var p=people[i];
            if(p==null)continue;
            if(i>=2&&(!Free(p,map,auto,i==3)||!GenSight.LineOfSight(places[i],site.Position,map,true)))return Reject(L("Seat"));
            if(!Reach(p,places[i]))return Reject(C3.T("Taken"));
        }
        var started=new List<(Pawn pawn,Job job)>();
        bool ok=false;
        try{
            for(int i=0;i<4;i++){
                var p=people[i];
                if(p==null)continue;
                var j=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RS_Spar"),site,places[i],i==0?s.partner:s.pawn);
                j.count=i+1;
                var item=i==0?kit:i>=2?s.bench:null;
                if(item!=null)j.targetQueueA=new List<LocalTargetInfo>{item};
                if(i==0&&s.coach!=null)j.targetQueueB=new List<LocalTargetInfo>{s.coach};
                if(!Order(p,j))return Reject(C3.T("Taken"));
                started.Add((p,j));
                j.playerForced=false;
            }
            ok=true;
            return true;
        }finally{
            if(!ok)foreach(var x in started)if(x.pawn.CurJob==x.job)x.pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }
    }
}

public sealed class JobDriver_Spar:JobDriver {
    int spent,waiting;
    bool finished;
    public override void ExposeData(){
        base.ExposeData();Scribe_Values.Look(ref spent,"rsDrillTime");Scribe_Values.Look(ref waiting,"rsWait");Scribe_Values.Look(ref finished,"rsFinished");
    }
    DrillStation Site=>job.targetA.Thing as DrillStation;
    DrillStation Item=>job.targetQueueA?.FirstOrDefault().Thing as DrillStation;
    Pawn Peer=>job.targetC.Thing as Pawn;
    bool Leader=>job.count==1;
    bool Sticks=>Leader&&Site?.Kind=="Court";
    bool Here=>pawn.Position==job.targetB.Cell;
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        (!Leader||pawn.Reserve(Site,job))&&pawn.Reserve(job.targetB,job)&&
        (!Sticks||Item!=null&&pawn.Reserve(Item,job)&&pawn.Reserve(Item.Seat,job));
    JobDriver_Spar Match(Pawn p,int role){
        if(p?.Spawned!=true||p.Map!=pawn.Map||p.jobs.curDriver is not JobDriver_Spar d||d.job.count!=role||d.Site!=Site||d.finished)return null;
        return d;
    }
    public static float Guidance(int student,int tutor)=>tutor>=8&&tutor>student?1.1f:1f;
    public static int Credit(int elapsed,int delta,bool both)=>both?Math.Max(0,Math.Min(delta,Conditioning.Hour-elapsed)):0;
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOn(()=>Site==null||!Site.Usable||pawn.Drafted||pawn.Map!=Site.Map||
            (Sticks||job.count>=3)&&(Item==null||!Item.Usable||Item.Map!=pawn.Map)||
            (!finished&&(Peer==null||!Peer.Spawned||Peer.Map!=pawn.Map||Peer.Drafted||Peer.Downed))||
            pawn.IsHashIntervalTick(30)&&!C3.Fit(pawn,job.count==4?Course.Lift:Course.Fist));
        if(Sticks){
            yield return WalkKit();
            yield return Toils_General.Wait(45);
        }
        yield return Toils_Goto.GotoCell(TargetIndex.B,PathEndMode.OnCell);
        var act=ToilMaker.MakeToil();
        act.handlingFacing=true;act.defaultCompleteMode=ToilCompleteMode.Never;
        act.tickIntervalAction=delta=>{
            var other=Match(Peer,Leader?2:1);
            if(other==null||!Here||job.count<=2&&other.Peer!=pawn){EndJobWith(JobCondition.Succeeded);return;}
            pawn.rotationTracker.FaceCell(job.count>=3?Site.Position:other.job.targetB.Cell);
            if(!Leader){
                if(job.count==4&&other.spent>0&&other.Match(other.Peer,2)?.Here==true&&GenSight.LineOfSight(pawn.Position,Site.Position,pawn.Map,true))
                    pawn.needs.joy?.GainJoy(.12f*delta/2500,DefDatabase<JoyKindDef>.GetNamed("Gaming_Dexterity"));
                return;
            }
            if(!other.Here||other.pawn.pather.Moving){
                waiting+=delta;
                if(waiting>2500)EndJobWith(JobCondition.Incompletable);
                return;
            }
            if(!C3.Fit(pawn,Course.Fist)||!C3.Fit(Peer,Course.Fist)){EndJobWith(JobCondition.Incompletable);return;}
            var coach=Match(job.targetQueueB?.FirstOrDefault().Thing as Pawn,3);
            int level=coach!=null&&coach.Here&&coach.Peer==pawn&&GenSight.LineOfSight(coach.pawn.Position,Site.Position,pawn.Map,true)
                ?coach.pawn.skills.GetSkill(SkillDefOf.Melee).Level:0;
            int n=Credit(spent,delta,true);
            void Teach(Pawn p)=>C3.Gain(p,Course.Fist,n,Guidance(p.skills.GetSkill(SkillDefOf.Melee).Level,level));
            Teach(pawn);Teach(Peer);
            spent+=n;
            if(spent%70<12)Site.flash=Find.TickManager.TicksGame;
            if(spent>=Conditioning.Hour){finished=true;ReadyForNextToil();}
        };
        yield return Leader?act.WithProgressBar(TargetIndex.A,()=>spent/2500f):act;
        if(Sticks){
            yield return WalkKit();
            yield return Toils_General.Wait(45);
        }
    }
    Toil WalkKit(){
        var t=ToilMaker.MakeToil();
        t.initAction=()=>pawn.pather.StartPath(Item,PathEndMode.InteractionCell);
        t.defaultCompleteMode=ToilCompleteMode.PatherArrival;
        return t;
    }
}
