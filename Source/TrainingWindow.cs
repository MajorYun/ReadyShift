using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using static ReadyShift.C3;

namespace ReadyShift;

public sealed partial class Session:IExposable {
    public Pawn pawn;
    public DrillStation site;
    public int hour,last=-1;
    public bool paused;
    public bool Conflicts(Session other)=>this!=other&&hour==other.hour&&(pawn==other.pawn||site==other.site||SharesRole(other));
    public void ExposeData(){
        ExposePair();
        Scribe_References.Look(ref pawn,"pawn");Scribe_References.Look(ref site,"site");
        Scribe_Values.Look(ref hour,"hour");Scribe_Values.Look(ref paused,"paused");Scribe_Values.Look(ref last,"last",-1);
    }
}

public sealed partial class HallNetwork {
    public List<Session> sessions=new();
    void ExposeTraining(){
        Scribe_Collections.Look(ref sessions,"rsLessons",LookMode.Deep);
        sessions??=new();
        if(Scribe.mode==LoadSaveMode.PostLoadInit)sessions.RemoveAll(s=>s?.pawn==null||s.site==null);
    }
    void TickTraining(){
        int now=Find.TickManager.TicksGame;
        if(sessions.Count==0||now%120!=0)return;
        sessions.RemoveAll(s=>s.pawn==null||s.pawn.Dead||s.site==null||s.site.Destroyed);
        int hour=GenLocalDate.HourInteger(map);
        if(!sessions.Any(s=>!s.paused&&s.hour==hour)||!map.listerBuildings.allBuildingsColonist.OfType<CommandPost>().Any(b=>b.Online))return;
        foreach(var s in sessions){
            var p=s.pawn;
            if(s.paused||s.hour!=hour||s.Team.Any(TrainingHeld)||s.last>=0&&now-s.last<2500||!Has(s.site)||p.Map!=map||!p.Spawned||
               p.timetable?.CurrentAssignment==TimeAssignmentDefOf.Sleep||p.CurJob?.playerForced==true||
               !(p.mindState.IsIdle||p.CurJobDef==JobDefOf.GotoWander||p.CurJobDef==JobDefOf.Wait_Wander||
                 p.timetable?.CurrentAssignment==TimeAssignmentDefOf.Joy&&p.CurJobDef?.joyKind!=null))continue;
            if(s.site.PairSite?C4.Launch(s,true):Start(p,s.site,true))s.last=now;
        }
    }
}

public sealed class TrainingWindow:Window {
    readonly CommandPost desk;
    HallNetwork Net=>desk.Network;
    Pawn selected;
    DrillStation site;
    Vector2 scroll;
    int hour;
    public override Vector2 InitialSize=>new(910,624);
    IEnumerable<Pawn> People=>desk.Map.mapPawns.FreeColonistsSpawned.Where(C2.Eligible);
    IEnumerable<DrillStation> Sites=>Net.Active.OfType<DrillStation>().Where(b=>b.Lesson!=Course.Rest);
    public TrainingWindow(CommandPost post){
        desk=post;forcePause=true;doCloseX=true;closeOnClickedOutside=true;
        selected=People.FirstOrDefault();site=Sites.FirstOrDefault();hour=GenLocalDate.HourInteger(post.Map);
    }
    static void Menu<TItem>(IEnumerable<TItem> items,Func<TItem,string> title,Action<TItem> pick){
        var opts=items.Select(i=>new FloatMenuOption(title(i),()=>pick(i))).ToList();
        if(opts.Count>0)Find.WindowStack.Add(new FloatMenu(opts));
    }
    void Assign(Session replace=null){
        if(!desk.Online||selected==null||site==null||!Net.Has(site))return;
        var s=new Session{pawn=selected,site=site,hour=hour};
        if(Net.sessions.Any(v=>v!=replace&&s.Conflicts(v))){Messages.Message(T("Conflict"),MessageTypeDefOf.RejectInput,false);return;}
        if(replace!=null){
            if(replace.hour==s.hour)s.last=replace.last;
            s.paused=replace.paused;
            Net.sessions.Remove(replace);
        }
        Net.sessions.Add(s);
    }
    static void Icon(Rect r,string name)=>GUI.DrawTexture(r,ContentFinder<Texture2D>.Get(C3.Path+name));
    public override void DoWindowContents(Rect r){
        if(!desk.Online){Close();return;}
        float w=r.width;
        Icon(new Rect(0,0,36,36),"Train");
        Text.Font=GameFont.Medium;Widgets.Label(new Rect(46,2,w-90,36),T("Train"));Text.Font=GameFont.Small;
        C4.Icon(new Rect(w-242,0,36,36),"Duel");
        if(Widgets.ButtonText(new Rect(w-200,0,150,36),C4.L("Title")))Find.WindowStack.Add(new SparWindow(desk,null));
        Widgets.Label(new Rect(0,44,w,48),T("Tip"));
        if(selected==null||site==null){Widgets.Label(new Rect(0,106,w,80),T("Empty"));}
        else {
        if(Widgets.ButtonText(new Rect(0,98,164,36),selected.LabelShortCap))Menu(People,p=>p.LabelShortCap.ToString(),p=>selected=p);
        Icon(new Rect(175,98,36,36),site.Lesson.ToString());
        if(Widgets.ButtonText(new Rect(215,98,w-568,36),site.Title))Menu(Sites,b=>b.Title,b=>site=b);
        if(Widgets.ButtonText(new Rect(w-345,98,80,36),hour.ToString("00")+":00"))Menu(Enumerable.Range(0,24),i=>i.ToString("00")+":00",i=>hour=i);
        if(Widgets.ButtonText(new Rect(w-260,98,126,36),T("Add")))Assign();
        if(Widgets.ButtonText(new Rect(w-128,98,128,36),T("Now"))&&Start(selected,site,false)){Close();return;}
        var a=Armory.DB.Get(selected)?.training??new Conditioning();
        int now=Find.TickManager.TicksGame;
        float done=a.Done(now/60000*60000)/2500f;
        Widgets.DrawMenuSection(new Rect(0,144,w,119));
        Icon(new Rect(9,157,32,32),"Rest");
        string rest=selected.needs.rest?.CurLevelPercentage.ToString("P0")??"—";
        Widgets.Label(new Rect(50,155,w-60,28),T("Rest")+" "+rest+"     "+T("Fitness")+" +"+a.Capacity(35*selected.BodySize).ToString("0.00")+" kg     "+T("Immune")+" +"+a.Steps(now)+"%     "+T("Hours")+" "+a.hours.ToString("0.0")+" h");
        Widgets.Label(new Rect(15,189,w-30,28),T("Left")+"   100%   "+Math.Max(0,2-done).ToString("0.00")+" h      25%   "+Math.Min(2,Math.Max(0,4-done)).ToString("0.00")+" h      "+T(done>=4?"Joy":site.Lesson==Course.Lift?"Lift":"XP"));
        Widgets.Label(new Rect(15,223,w-30,32),Check(selected,site,out _,out _)??T("Clear"));
        }
        Widgets.Label(new Rect(0,276,w,35),T("Plan"));
        var list=Net.sessions.Where(s=>!s.site.PairSite).OrderBy(s=>s.hour).ToArray();
        var view=new Rect(0,0,w-20,Math.Max(1,list.Length*48));
        Widgets.BeginScrollView(new Rect(0,310,w,r.height-310),ref scroll,view);
        int i=0;
        foreach(var s in list){
            float y=48*i++;
            if(i%2==1)Widgets.DrawLightHighlight(new Rect(0,y,view.width,46));
            Icon(new Rect(5,y+5,34,34),s.site.Lesson.ToString());
            string info=s.hour.ToString("00")+":00   "+s.pawn.LabelShortCap+"    "+s.site.Title+"    "+(!Net.Has(s.site)?T("Detached"):s.paused?T("Paused"):Busy(s.pawn)&&s.pawn.CurJob.targetA.Thing==s.site?T("Doing"):"");
            var rect=new Rect(48,y+10,view.width-352,30);
            Widgets.LabelEllipses(rect,info);TooltipHandler.TipRegion(rect,info);
            if(Widgets.ButtonText(new Rect(view.width-300,y+5,95,35),T(s.paused?"Resume":"Pause")))s.paused=!s.paused;
            if(selected!=null&&site!=null&&Widgets.ButtonText(new Rect(view.width-200,y+5,95,35),T("Swap")))Assign(s);
            if(Widgets.ButtonText(new Rect(view.width-100,y+5,98,35),T("Delete")))Net.sessions.Remove(s);
        }
        Widgets.EndScrollView();
    }
}
