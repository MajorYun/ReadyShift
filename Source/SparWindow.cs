using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static ReadyShift.C4;

namespace ReadyShift;

static class TrainingMods {
    static Type FindType(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name,false)).FirstOrDefault(t=>t!=null);
    static readonly MethodInfo tracker=FindType("VSE.ExpertiseTrackers")?.GetMethod("Expertise",new[]{typeof(Pawn)});
    static readonly MethodInfo allowed=FindType("AM.AutoDuel.AutoFriendlyDuelMapComp")?.GetMethod("CanPawnDuel",new[]{typeof(Pawn)});
    public static string Skills(Pawn p){
        if(p?.skills==null)return "—";
        string basic=C4.L("Melee")+" "+p.skills.GetSkill(SkillDefOf.Melee).Level+"    "+C4.L("Aim")+" "+p.skills.GetSkill(SkillDefOf.Shooting).Level;
        if(tracker==null)return basic;
        try{
            var data=tracker.Invoke(null,new object[]{p});
            if(data?.GetType().GetProperty("AllExpertise")?.GetValue(data) is not IEnumerable records)return basic;
            var labels=new List<string>();
            foreach(var r in records){
                if(r?.GetType().GetField("def")?.GetValue(r) is not Def def)continue;
                var skill=def.GetType().GetField("skill")?.GetValue(def) as SkillDef;
                if(skill==SkillDefOf.Melee||skill==SkillDefOf.Shooting)labels.Add(def.LabelCap+" "+r.GetType().GetProperty("Level")?.GetValue(r));
            }
            return basic+"    VSE · "+(labels.Count==0?C4.L("Base"):string.Join(" / ",labels));
        }catch(Exception){return basic;}
    }
    public static IEnumerable<Building> Native(Map map)=>map.listerBuildings.allBuildingsColonist.Where(b=>b.def.defName=="AM_DuelSpot");
    public static bool Duel(Building b,Pawn a,Pawn p){
        bool Reject(){Messages.Message(C4.L("NativeFail"),MessageTypeDefOf.RejectInput,false);return false;}
        if(b==null||!b.Spawned||a==p||allowed==null||b.IsForbidden(Faction.OfPlayer)||!Free(a,b.Map,false)||!Free(p,b.Map,false))return Reject();
        Job first=null,second=null;
        bool ok=false;
        try{
            var make=b.GetType().GetMethod("MakeDuelJob",new[]{typeof(Pawn),typeof(bool)});
            if(make==null||allowed.Invoke(null,new object[]{a}) is not true||allowed.Invoke(null,new object[]{p}) is not true)return Reject();
            first=make.Invoke(b,new object[]{p,true}) as Job;
            second=make.Invoke(b,new object[]{a,false}) as Job;
            bool Safe(Job j,Pawn user,Pawn opponent)=>j?.def?.defName=="AM_DoFriendlyDuel"&&j.targetA.Thing==opponent&&
                j.targetC.Thing==b&&b.OccupiedRect().Contains(j.targetB.Cell)&&Reach(user,j.targetB.Cell);
            if(!Safe(first,a,p)||!Safe(second,p,a)||first.targetB.Cell==second.targetB.Cell)return Reject();
            if(!Order(a,first)||!Order(p,second)||a.CurJob!=first)return Reject();
            ok=true;return true;
        }catch(Exception e){Log.WarningOnce("[ReadyShift] AM "+e.GetType().Name,4378091);return Reject();}
        finally{
            if(!ok){
                if(first!=null&&a.CurJob==first)a.jobs.EndCurrentJob(JobCondition.InterruptForced);
                if(second!=null&&p.CurJob==second)p.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }
    }
}

public sealed class SparWindow:Window {
    readonly CommandPost desk;
    readonly DrillStation local;
    Map Home=>desk!=null?desk.Map:local.Map;
    HallNetwork Net=>Home.GetComponent<HallNetwork>();
    IEnumerable<DrillStation> Sites=>(desk==null?Home.listerBuildings.allBuildingsColonist.AsEnumerable():Net.Active).OfType<DrillStation>();
    IEnumerable<Pawn> People=>Home.mapPawns.FreeColonistsSpawned.Where(C2.Eligible);
    Session edit=new();
    Vector2 scroll;
    Building native;
    string skillsA,skillsB;
    public override Vector2 InitialSize=>new(900,620);
    public SparWindow(CommandPost desk,DrillStation local){
        this.desk=desk;this.local=local;forcePause=true;doCloseX=true;closeOnClickedOutside=true;
        edit.site=local??Sites.FirstOrDefault(s=>s.PairSite);
        edit.pawn=People.FirstOrDefault();edit.partner=People.Skip(1).FirstOrDefault();
        edit.bench=Sites.FirstOrDefault(s=>s.Kind=="Seats");
        edit.hour=GenLocalDate.HourInteger(Home);
        native=TrainingMods.Native(Home).FirstOrDefault();Refresh();
    }
    void Refresh(){skillsA=TrainingMods.Skills(edit.pawn);skillsB=TrainingMods.Skills(edit.partner);}
    void Pick<T>(Rect r,string title,IEnumerable<T> items,Func<T,string> label,Action<T> set,bool optional=false){
        if(!Widgets.ButtonText(r,title))return;
        var list=items.Select(x=>new FloatMenuOption(label(x),()=>{set(x);Refresh();})).ToList();
        if(optional)list.Insert(0,new FloatMenuOption(L("None"),()=>{set(default);Refresh();}));
        if(list.Count>0)Find.WindowStack.Add(new FloatMenu(list));
        else Messages.Message(L("Empty"),MessageTypeDefOf.RejectInput,false);
    }
    static string Name(Pawn p)=>p==null?L("None"):p.LabelShortCap.ToString();
    void Assign(){
        var why=Validate(edit);
        if(edit.watch==null&&edit.coach==null)edit.bench=null;
        if(why==null&&Net.sessions.Any(s=>s.Conflicts(edit)))why=C3.T("Conflict");
        if(why!=null){Messages.Message(why,MessageTypeDefOf.RejectInput,false);return;}
        Net.sessions.Add(new Session{pawn=edit.pawn,partner=edit.partner,site=edit.site,hour=edit.hour,coach=edit.coach,watch=edit.watch,
            bench=edit.watch==null&&edit.coach==null?null:edit.bench});
    }
    void Role(float x,float y,string icon,string role,Pawn p,Action<Pawn> set,bool optional=false){
        Icon(new Rect(x,y,34,34),icon);
        if(role=="Coach"){
            Pick(new Rect(x+42,y,216,36),L(role)+" · "+Name(p),People.OrderByDescending(t=>C6.IsCoach(t,edit.pawn)),
                t=>Name(t)+(C6.IsCoach(t,edit.pawn)?" · "+C6.Title("Coach"):""),set,optional);
        }else Pick(new Rect(x+42,y,216,36),L(role)+" · "+Name(p),People,Name,set,optional);
    }
    public override void DoWindowContents(Rect r){
        if(desk!=null?!desk.Online:!local.Spawned){Close();return;}
        float w=r.width;
        Icon(new Rect(0,0,40,40),"Duel");
        Text.Font=GameFont.Medium;Widgets.Label(new Rect(51,3,w-110,35),L("Title"));Text.Font=GameFont.Small;
        Widgets.Label(new Rect(0,49,w,45),L("Help"));
        Widgets.DrawMenuSection(new Rect(0,96,w,210));
        Role(12,108,"Duel","First",edit.pawn,p=>edit.pawn=p);
        Role(12,152,"Duel","Second",edit.partner,p=>edit.partner=p);
        Role(12,203,"Coach","Coach",edit.coach,p=>edit.coach=p,true);
        Role(12,250,"Watch","Watch",edit.watch,p=>edit.watch=p,true);
        void Line(float y,string text){var box=new Rect(289,y,w-308,30);Widgets.LabelEllipses(box,text);TooltipHandler.TipRegion(box,text);}
        Line(116,skillsA);Line(160,skillsB);
        Pick(new Rect(288,203,w-302,36),edit.site?.Title??L("Empty"),Sites.Where(s=>s.PairSite&&(local==null||s==local)),s=>s.Title,s=>edit.site=s);
        Pick(new Rect(288,250,w-302,36),edit.bench?.Title??L("Seat"),Sites.Where(s=>s.Kind=="Seats"),s=>s.Title,s=>edit.bench=s,true);
        if(desk!=null){
            Pick(new Rect(0,317,94,36),edit.hour.ToString("00")+":00",Enumerable.Range(0,24),i=>i.ToString("00")+":00",i=>edit.hour=i);
            if(Widgets.ButtonText(new Rect(103,317,144,36),C3.T("Add")))Assign();
        }
        if(Widgets.ButtonText(new Rect(255,317,153,36),C3.T("Now"))&&Launch(edit,false)){Close();return;}
        if(native!=null){
            Pick(new Rect(416,317,w-595,36),native.LabelCap+" "+native.Position,TrainingMods.Native(Home),b=>b.LabelCap+" "+b.Position,b=>native=b);
            if(Widgets.ButtonText(new Rect(w-170,317,170,36),L("Native"))&&TrainingMods.Duel(native,edit.pawn,edit.partner)){Close();return;}
        }
        Widgets.Label(new Rect(0,361,w,49),native==null?L("NoAM"):L("AM"));
        if(desk==null)return;
        var rows=Net.sessions.Where(s=>s.site.PairSite).OrderBy(s=>s.hour).ToArray();
        var view=new Rect(0,0,w-20,Math.Max(1,rows.Length*57));
        Widgets.BeginScrollView(new Rect(0,413,w,r.height-413),ref scroll,view);
        int i=0;
        foreach(var s in rows){
            int y=i++*57;
            if(i%2==1)Widgets.DrawLightHighlight(new Rect(0,y,view.width,55));
            var info=s.hour.ToString("00")+":00   "+Name(s.pawn)+" / "+Name(s.partner)+"   "+s.site.Title+
                (!Net.Has(s.site)||s.bench!=null&&!Net.Has(s.bench)?"   "+C3.T("Detached"):"");
            Widgets.LabelEllipses(new Rect(9,y+3,view.width-230,26),info);
            Widgets.LabelEllipses(new Rect(9,y+27,view.width-230,26),L("Coach")+" · "+Name(s.coach)+"       "+L("Watch")+" · "+Name(s.watch));
            if(Widgets.ButtonText(new Rect(view.width-207,y+8,99,36),C3.T(s.paused?"Resume":"Pause")))s.paused=!s.paused;
            if(Widgets.ButtonText(new Rect(view.width-103,y+8,99,36),C3.T("Delete")))Net.sessions.Remove(s);
        }
        Widgets.EndScrollView();
    }
}
