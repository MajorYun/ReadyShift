using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using RimWorld;

namespace ReadyShift;
public enum Squad { None,Alpha,Bravo,Charlie,Delta,Echo }
public enum Duty { Assault,Guard,Saber,Marksman,Grenadier,Medic,Worker,Coach }
public enum Authority { Full,Orders,Personal }

public sealed partial class Kit {
    public Squad squad;
    public Duty duty;
    public Authority authority;
    void ExposePosting(){
        Scribe_Values.Look(ref squad,"rsSquad");
        Scribe_Values.Look(ref duty,"rsDuty");
        Scribe_Values.Look(ref authority,"rsAuthority");
    }
}
public sealed partial class Armory {
    public List<RoleCard> cards=new();
    void ExposeTemplates(){
        Scribe_Collections.Look(ref cards,"rsRoleCards",LookMode.Deep);
        cards??=new();
        if(Scribe.mode==LoadSaveMode.PostLoadInit)cards.RemoveAll(c=>c==null||!c.Valid());
    }
    public RoleCard Card(Duty d)=>cards.FirstOrDefault(c=>c.duty==d);
    public void SaveCard(RoleCard card){
        if(!card.Valid())return;
        cards.RemoveAll(c=>c.duty==card.duty);cards.Add(card);
    }
    public IEnumerable<Kit> Members(Squad squad)=>kits.Where(k=>squad!=Squad.None&&k.squad==squad&&k.pawn!=null&&!k.pawn.Dead&&k.pawn.Faction==Faction.OfPlayer);
}
public sealed class TeamPlan:IExposable {
    public Squad squad;
    public int level=1;
    public IntVec3 rally=IntVec3.Invalid;
    public void ExposeData(){
        Scribe_Values.Look(ref squad,"squad");
        Scribe_Values.Look(ref level,"level",1);
        Scribe_Values.Look(ref rally,"rally",IntVec3.Invalid);
        level=Math.Max(1,Math.Min(5,level));
    }
}
public sealed partial class HallNetwork {
    List<TeamPlan> teams=new();
    void ExposeCommand(){
        Scribe_Collections.Look(ref teams,"rsTeams",LookMode.Deep);
        teams??=new();
        if(Scribe.mode==LoadSaveMode.PostLoadInit)teams.RemoveAll(t=>t==null||t.squad==Squad.None);
    }
    public TeamPlan PlanFor(Squad squad){
        var plan=teams.FirstOrDefault(t=>t.squad==squad);
        if(plan==null){plan=new TeamPlan{squad=squad};teams.Add(plan);}
        return plan;
    }
    public int HighestAlert {
        get{
            int n=0;
            foreach(var t in teams)if(t.level>n)n=t.level;
            return n;
        }
    }
    internal bool TrainingHeld(Pawn p){
        var k=Armory.DB.Get(p);
        return k!=null&&k.authority!=Authority.Personal&&teams.Any(t=>t.squad==k.squad&&t.level>=3);
    }
    public string GroupOrder(CommandPost desk,Squad squad,int action){
        if(squad==Squad.None||!Local(desk)||!desk.Online||map!=Find.CurrentMap)return C1.T("Offline");
        var plan=PlanFor(squad);
        if(action==0&&plan.level==5)return C6.Title("Hint5");
        var point=plan.rally;
        if(action!=2&&(!point.InBounds(map)||!point.Standable(map)||point.Fogged(map)))return C6.Title("Mark");
        var send=new List<Pawn>();
        var errors=new List<string>();
        int stopped=0,excluded=0;
        foreach(var k in Armory.DB.Members(squad).ToList()){
            var p=k.pawn;
            var row=roster.FirstOrDefault(r=>r.pawn==p);
            if(action==2&&(row==null||row.bySquad!=squad))continue;
            if(!C6.Local(p,map)||k.authority==Authority.Personal){
                excluded++;errors.Add(p.LabelShortCap+" · "+C6.Title(k.authority==Authority.Personal?"Personal":"Away"));continue;
            }
            if(row!=null&&row.bySquad!=squad){errors.Add(p.LabelShortCap+" · "+C6.Title("Manual"));continue;}
            var reason=C6.Blocked(k,map,row,action);
            if(reason!=null){errors.Add(p.LabelShortCap+" · "+reason);continue;}
            if(action==2){
                Cancel(row,row.draftedHere);
                stopped++;
                continue;
            }
            if(row!=null){
                if(action!=1){errors.Add(p.LabelShortCap+" · "+C2.T("Occupied"));continue;}
            }
            if(action==0&&plan.level>=2){
                string issue=C6.Readiness(k);
                if(issue!=null){errors.Add(p.LabelShortCap+" · "+issue);continue;}
            }
            send.Add(p);
        }
        if(send.Count>0){
            if(C6.Hold(plan.level,action,errors.Count-excluded))return C6.Title("Hold")+"\n"+string.Join("\n",errors);
            var reason=Send(desk,send,point,action==1,squad);
            if(reason!=null)errors.Add(reason);
        }else if(stopped==0&&errors.Count==0)return C6.Title("NoOrders");
        return errors.Count==0?null:string.Join("\n",errors);
    }
}
public static class C6 {
    public const string Path="ReadyShift/C6/";
    public static string Title(string key)=>("RSC6_"+key).Translate().ToString();
    public static bool CanRecall(RallyStage stage,bool mine,bool arrived)=>stage==RallyStage.Arrived?arrived:mine&&(stage==RallyStage.March||stage==RallyStage.Changing);
    public static string Readiness(Kit k){
        var p=k.pawn;
        if(!OutfitOrders.Ready(p)||p.InBed()||OutfitOrders.Unsafe(p))return A4.Text("Cannot");
        return ChangePlan.Make(k,true).error;
    }
    public static bool IsCoach(Pawn p,Pawn trainee){
        var db=Armory.DB;
        var k=db.Get(p);
        return k!=null&&k.squad!=Squad.None&&k.squad==db.Get(trainee)?.squad&&k.duty==Duty.Coach&&
            k.authority!=Authority.Personal&&p.skills?.GetSkill(SkillDefOf.Melee)?.Level>=8;
    }
    public static bool Hold(int level,int action,int failures)=>action==0&&level>=4&&failures>0;
    public static bool Permitted(Authority a,bool template)=>a==Authority.Full||!template&&a==Authority.Orders;
    public static bool Interruptible(bool queued,bool forced,bool ours,bool combatWait,bool rescue)=>
        !queued&&!rescue&&(!forced||ours||combatWait);
    public static bool Local(Pawn p,Map map)=>C2.Eligible(p)&&p.Map==map&&p.Spawned;
    public static string Blocked(Kit k,Map map,RallyEntry row,int action){
        var p=k.pawn;
        if(!Local(p,map))return Title("Away");
        if(!Permitted(k.authority,action==3))return Title("Personal");
        if(p.Downed||p.InMentalState||p.drafter==null||p.Deathresting)return C1.T("Check");
        bool ours=row?.Mine==true&&row.stage is RallyStage.March or RallyStage.Changing;
        if(!Interruptible(p.jobs.jobQueue.AnyPlayerForced,p.CurJob?.playerForced==true,ours||Service.Busy(p)&&action==1,p.CurJobDef==JobDefOf.Wait_Combat,p.CurJobDef==JobDefOf.Rescue))return Title("Manual");
        if(action==3&&(row!=null||k.outfits.Returning||p.Drafted||OutfitOrders.Busy(p)||Service.Busy(p)||k.ActiveLock))return C2.T("Occupied");
        if(action==2&&(row==null||!CanRecall(row.stage,ours,p.Position==row.cell)))return Title("Manual");
        if(action==1&&row!=null&&(row.stage is RallyStage.Returning or RallyStage.Interrupted||!ours&&row.stage!=RallyStage.Arrived))return C2.T("Occupied");
        if(action!=2&&p.Drafted&&row==null&&p.CurJobDef!=JobDefOf.Wait_Combat)return Title("Manual");
        return null;
    }
}
