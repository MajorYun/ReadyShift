using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ReadyShift;

public sealed partial class DrillStation:Building {
    public string Kind=>def.defName.Substring(3);
    public Course Lesson=>Kind switch{"Lane"=>Course.Aim,"Dummy"=>Course.Fist,"Weights"=>Course.Lift,_=>Course.Rest};
    public IntVec3 Seat=>def.hasInteractionCell?InteractionCell:Position;
    public string Title=>LabelCap+" "+Position;
    public bool Usable=>Spawned&&Faction==Faction.OfPlayer&&HitPoints==MaxHitPoints&&!this.IsForbidden(Faction.OfPlayer)&&
        (!def.hasInteractionCell||Seat.InBounds(Map)&&Seat.Standable(Map));
    public int flash=-100;
    protected override void DrawAt(Vector3 loc,bool flip=false){
        base.DrawAt(loc,flip);
        int now=Find.TickManager.TicksGame;
        if(PairSite){DrawPractice(loc,now);return;}
        if(now-flash>20)return;
        var rot=Quaternion.AngleAxis(Rotation.AsAngle,Vector3.up);
        float x=Kind=="Rail"?Mathf.Sin(now*.04f):0;
        Graphics.DrawMesh(MeshPool.plane10,Matrix4x4.TRS(loc+rot*new Vector3(x,.06f,0),rot,new Vector3(.19f,1,.08f)),HallArt.Light,0);
    }
    public override string GetInspectString(){
        var msg=base.GetInspectString();
        if(!Usable)return (msg+"\n"+C3.T("Fault")).Trim();
        if(Lesson==Course.Aim)return (msg+"\n"+(C3.Line(this)==null?C3.T("Blocked"):C3.T("Clear"))).Trim();
        return msg;
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var g in base.GetGizmos())yield return g;
        if(PairSite&&Faction==Faction.OfPlayer)yield return PairCommand();
        if(Lesson==Course.Rest||Faction!=Faction.OfPlayer)yield break;
        yield return new Command_Action{defaultLabel=C3.T("Now"),defaultDesc=C3.T("Once"),
            icon=ContentFinder<Texture2D>.Get(C3.Path+Lesson),action=()=>{
                var options=new List<FloatMenuOption>();
                foreach(var p in Map.mapPawns.FreeColonistsSpawned){
                    var why=C3.Check(p,this,out _,out _);
                    options.Add(new FloatMenuOption(p.LabelShortCap+(why==null?"":"  "+why),why==null?()=>C3.Start(p,this,false):null));
                }
                if(options.Count>0)Find.WindowStack.Add(new FloatMenu(options));
            }};
    }
}

static class C3 {
    public const string Path="ReadyShift/C3/";
    public static string T(string k)=>("RSC3_"+k).Translate().ToString();
    public static bool Busy(Pawn p)=>p.CurJobDef?.defName is "RS_Drill" or "RS_Spar" or "AM_DoFriendlyDuel" or "AM_SpectateFriendlyDuel";
    public static bool Fit(Pawn p,Course c)=>OutfitOrders.Ready(p)&&!OutfitOrders.Unsafe(p)&&!p.InBed()&&
        !(p.needs.rest?.CurLevelPercentage<=.25f)&&!(p.needs.food?.CurLevelPercentage<=.25f)&&
        (c==Course.Lift||!p.WorkTagIsDisabled(WorkTags.Violent)&&p.skills?.GetSkill(Skill(c))?.TotallyDisabled==false);
    static SkillDef Skill(Course c)=>c==Course.Aim?SkillDefOf.Shooting:SkillDefOf.Melee;
    public static DrillStation Line(DrillStation lane){
        var map=lane.Map;
        var dir=lane.Rotation.FacingCell;
        var cell=lane.Position;
        for(int i=1;i<=12;i++){
            cell+=dir;
            if(!cell.InBounds(map)||cell.GetFirstPawn(map)!=null)return null;
            
            var b=cell.GetEdifice(map);
            if(b is DrillStation t&&t.Kind is "Target" or "Rail"){
                var back=cell+dir;
                return i>=3&&t.Position==cell&&t.Usable&&t.Rotation.IsHorizontal==lane.Rotation.IsHorizontal&&
                    back.InBounds(map)&&back.GetEdifice(map) is DrillStation stop&&stop.Kind=="Stop"&&stop.Usable?t:null;
            }
            if(b!=null||!cell.CanBeSeenOverFast(map)||!cell.Standable(map)||cell.Fogged(map))return null;
        }
        return null;
    }
    internal static bool Available(Pawn p,DrillStation b)=>b.Usable&&!b.IsForbidden(p)&&!b.Seat.IsForbidden(p)&&
        p.CanReserveAndReach(b,b.def.hasInteractionCell?PathEndMode.InteractionCell:PathEndMode.OnCell,Danger.None)&&p.CanReserve(b.Seat);
    public static string Check(Pawn p,DrillStation s,out DrillStation kit,out DrillStation target){
        kit=target=null;
        if(s==null||!s.Usable||s.Lesson==Course.Rest)return T("Fault");
        if(!C2.Eligible(p)||s.Map!=p.Map||!Fit(p,s.Lesson))return T("Unfit");
        if(Busy(p)||OutfitOrders.Busy(p)||p.jobs.jobQueue.AnyPlayerForced||p.CurJob?.playerForced==true||
           Armory.DB.Get(p)?.outfits.returnPending==true||p.CurJobDef==JobDefOf.Rescue||p.Map.GetComponent<HallNetwork>().roster.Any(r=>r.pawn==p&&r.stage!=RallyStage.Interrupted))return T("Busy");
        if(!Available(p,s)||s.Seat.GetFirstPawn(p.Map) is Pawn occupant&&occupant!=p)return T("Taken");
        if(s.Lesson==Course.Lift)return null;
        if(s.Lesson==Course.Aim){
            target=Line(s);
            if(target==null)return T("Blocked");
            if(!p.CanReserve(target))return T("Taken");
        }
        var name=s.Lesson==Course.Aim?"RangeKit":"SparKit";
        kit=p.Map.listerBuildings.allBuildingsColonist.OfType<DrillStation>().Where(b=>b.Kind==name&&Available(p,b))
            .OrderBy(b=>b.Position.DistanceToSquared(s.Position)).FirstOrDefault();
        return kit==null?T(name):null;
    }
    public static bool Start(Pawn p,DrillStation s,bool auto){
        var why=Check(p,s,out var kit,out var target);
        if(why==null){
            var j=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RS_Drill"),s);
            if(kit!=null)j.targetB=kit;
            if(target!=null)j.targetC=target;
            if(p.jobs.TryTakeOrderedJob(j)){
                if(p.CurJob==j)j.playerForced=false;
                return true;
            }
        }
        if(!auto)Messages.Message(why??T("Taken"),MessageTypeDefOf.RejectInput,false);
        return false;
    }
    public static void Gain(Pawn p,Course c,int ticks,float guidance=1f){
        int now=Find.TickManager.TicksGame;
        float credit=Armory.DB.Get(p,true).training.Apply(c,ticks,now);
        if(credit>0&&c!=Course.Lift)p.skills.GetSkill(Skill(c)).Learn(180f*credit*guidance/2500);
        p.needs.joy?.GainJoy(.16f*ticks/2500,DefDatabase<JoyKindDef>.GetNamed("Gaming_Dexterity"));
        if(p.needs.rest!=null)p.needs.rest.CurLevel-=(c==Course.Lift?.08f:c==Course.Fist?.05f:.03f)*ticks/2500;
    }
}

public sealed class JobDriver_Drill:JobDriver {
    int spent;
    public override void ExposeData(){base.ExposeData();Scribe_Values.Look(ref spent,"rsSpent");}
    DrillStation Site=>job.targetA.Thing as DrillStation;
    DrillStation Kit=>job.targetB.Thing as DrillStation;
    public override bool TryMakePreToilReservations(bool errorOnFailed){
        bool Seat(DrillStation s)=>s!=null&&pawn.Reserve(s,job)&&pawn.Reserve(s.Seat,job);
        return Seat(Site)&&(Site.Lesson==Course.Lift||Seat(Kit))&&(Site.Lesson!=Course.Aim||pawn.Reserve(job.targetC,job));
    }
    protected override IEnumerable<Toil> MakeNewToils(){
        var site=Site;
        if(site==null)yield break;
        var c=site.Lesson;
        this.FailOn(()=>!site.Usable||pawn.Drafted||site.Map!=pawn.Map||
            c!=Course.Lift&&(Kit==null||!Kit.Usable||Kit.Map!=pawn.Map)||
            c==Course.Aim&&(!job.targetC.HasThing||C3.Line(site)!=job.targetC.Thing)||
            pawn.IsHashIntervalTick(30)&&!C3.Fit(pawn,c));
        if(c!=Course.Lift){
            yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.InteractionCell);
            yield return Toils_General.Wait(45,TargetIndex.B);
        }
        yield return Toils_Goto.GotoThing(TargetIndex.A,c==Course.Aim?PathEndMode.OnCell:PathEndMode.InteractionCell);
        var train=ToilMaker.MakeToil();
        train.defaultCompleteMode=ToilCompleteMode.Never;
        train.handlingFacing=true;
        train.tickIntervalAction=delta=>{
            if(pawn.Position!=site.Seat||!C3.Fit(pawn,c)){EndJobWith(JobCondition.Incompletable);return;}
            var focus=c==Course.Aim?(DrillStation)job.targetC.Thing:site;
            pawn.rotationTracker.FaceCell(focus.Position);
            int ticks=Math.Min(delta,Conditioning.Hour-spent);
            if(ticks>0)C3.Gain(pawn,c,ticks);
            spent+=ticks;
            if(spent%60<20)focus.flash=Find.TickManager.TicksGame;
            if(spent>=Conditioning.Hour)ReadyForNextToil();
        };
        yield return train.WithProgressBar(TargetIndex.A,()=>spent/2500f);
        if(c!=Course.Lift){
            yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.InteractionCell);
            yield return Toils_General.Wait(45,TargetIndex.B);
        }
    }
}
