using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;
using static ReadyShift.C6;

namespace ReadyShift;

public sealed class CommandWindow:Window {
    readonly CommandPost desk;
    Squad team;
    bool library;
    Vector2 scroll;
    List<Kit> members;
    Dictionary<Kit,string> warnings=new();
    List<Allocation> preview;
    HallNetwork Net=>desk.Network;
    TeamPlan Plan=>Net.PlanFor(team);
    Armory DB=>Armory.DB;
    static readonly Color steel=new(.10f,.15f,.19f),cyan=new(.32f,.91f,.97f),amber=new(1f,.73f,.32f);
    public override Vector2 InitialSize=>new(1040,697);
    public CommandWindow(CommandPost post,Squad squad=Squad.Alpha){
        desk=post;team=squad;forcePause=true;doCloseX=true;closeOnClickedOutside=true;Refresh();
    }
    void Refresh(){
        if(!desk.Online)return;
        preview=null;warnings.Clear();
        members=DB.Members(team).OrderBy(k=>k.pawn.thingIDNumber).ToList();
        foreach(var k in members){
            if(!Local(k.pawn,desk.Map))warnings[k]=Title("Away");
            else if(k.authority==Authority.Personal)warnings[k]=Title("Personal");
            else if(Plan.level>=2)warnings[k]=Readiness(k);
        }
    }
    static void Label(Rect r,string text,Color? color=null){
        var old=GUI.color;GUI.color=color??old;Widgets.LabelEllipses(r,text);GUI.color=old;TooltipHandler.TipRegion(r,text);
    }
    static void Icon(float x,float y,string key,float size=32)=>GUI.DrawTexture(new Rect(x,y,size,size),ContentFinder<Texture2D>.Get(C6.Path+key));
    static void Menu(List<FloatMenuOption> list){
        if(list.Count==0)Armory.Reject(Title("Empty"));else Find.WindowStack.Add(new FloatMenu(list));
    }
    static void Confirm(string text,Action doIt)=>Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text,doIt,true));
    static void Info(string text)=>Find.WindowStack.Add(new Dialog_MessageBox(text));
    public override void PreClose(){base.PreClose();preview=null;}
    bool Current=>desk.Online&&desk.Map==Find.CurrentMap;
    void Add(){
        var list=new List<FloatMenuOption>();
        foreach(var p in desk.Map.mapPawns.FreeColonistsSpawned.Where(C2.Eligible)){
            var k=DB.Get(p);
            if(k?.squad==team)continue;
            string name=p.LabelShortCap+"    "+Title((k?.squad??Squad.None).ToString());
            list.Add(new FloatMenuOption(name,()=>Post(DB.Get(p,true),team)));
        }
        Menu(list);
    }
    void Post(Kit k,Squad next){
        if(!Current||!Local(k.pawn,desk.Map)||Net.roster.Any(r=>r.pawn==k.pawn&&r.stage!=RallyStage.Interrupted)){Armory.Reject(C2.T("Occupied"));return;}
        Net.roster.RemoveAll(r=>r.pawn==k.pawn&&r.stage==RallyStage.Interrupted);
        k.squad=next;Refresh();
    }
    void Role(Kit k)=>Menu(Enum.GetValues(typeof(Duty)).Cast<Duty>().Select(d=>new FloatMenuOption(Title(d.ToString()),()=>{
        k.duty=d;Refresh();
    })).ToList());
    void Rights(Kit k)=>Menu(Enum.GetValues(typeof(Authority)).Cast<Authority>().Select(a=>new FloatMenuOption(Title(a.ToString())+" · "+Title(a+"Tip"),()=>{
        if(Net.roster.Any(r=>r.pawn==k.pawn)){Armory.Reject(C2.T("Occupied"));return;}
        k.authority=a;Refresh();
    })).ToList());
    void Card(RoleCard card){
        if(card==null){Armory.Reject(Title("Invalid"));return;}
        var old=DB.Card(card.duty);
        Confirm(Title("Replace")+"\n\n"+(old?.Summary()??Title("NoCard"))+"\n↓\n"+card.Summary(),()=>{
            if(Current){DB.SaveCard(card);Refresh();}
        });
    }
    void Capture(Duty duty){
        var options=new List<FloatMenuOption>();
        foreach(var k in members.Where(k=>Local(k.pawn,desk.Map)&&k.outfits.combat.saved)){
            options.Add(new FloatMenuOption(k.pawn.LabelShortCap,()=>{
                var card=RoleCard.Capture(k);
                if(card!=null)card.duty=duty;
                Card(card);
            }));
        }
        Menu(options);
    }
    void Mark(){
        Close();
        var param=new TargetingParameters{canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,canTargetItems=false,
            validator=t=>Current&&t.Cell.InBounds(desk.Map)&&t.Cell.Standable(desk.Map)&&!t.Cell.Fogged(desk.Map)};
        Find.Targeter.BeginTargeting(param,t=>{
            if(!Current)return;
            Plan.rally=t.Cell;
            Find.WindowStack.Add(new CommandWindow(desk,team));
        });
    }
    void Dispatch(int action){
        if(action!=2&&!Plan.rally.IsValid){Armory.Reject(Title("Mark"));return;}
        Confirm(Title(team.ToString())+"   /   "+Title("Action"+action)+"\n\n"+Title("Explain"+action)+
            (action==2?"":"\n"+Plan.rally),()=>{
            if(!Current)return;
            var reason=Net.GroupOrder(desk,team,action);
            Close();Find.WindowStack.Add(new DispatchWindow(desk,true));
            if(reason!=null)Info(reason);
        });
    }
    void Apply(){
        if(preview==null)return;
        var pending=preview.Where(r=>r.error==null).ToList();
        if(pending.Count==0){Armory.Reject(Title("NoSuccess"));return;}
        Confirm(Title("Confirm")+"   "+pending.Count+" / "+preview.Count,()=>{
            if(!Current)return;
            var check=Allocation.Preview(desk,team).Where(r=>r.error==null).ToList();
            if(check.Count!=pending.Count||check.Where((v,i)=>v.member!=pending[i].member||!v.ids.SequenceEqual(pending[i].ids)).Any()){
                preview=Allocation.Preview(desk,team);Armory.Reject(Title("Changed"));return;
            }
            foreach(var line in check)line.Commit();
            Refresh();Messages.Message(Title("Applied")+"  "+check.Count,MessageTypeDefOf.NeutralEvent,false);
        });
    }
    void Header(float w){
        Widgets.DrawBoxSolid(new Rect(0,0,w-34,41),steel);
        Label(new Rect(12,7,w-490,30),"RS    /    "+C2.T("Muster")+"    /    "+Title("Command"),cyan);
        int local=members.Count(k=>Local(k.pawn,desk.Map));
        int arrived=Net.roster.Count(r=>r.bySquad==team&&r.stage==RallyStage.Arrived);
        Label(new Rect(w-472,8,422,26),Title("Here")+"  "+local+" / "+members.Count+"       "+C2.T("Arrived")+"  "+arrived+"       "+Title("Away")+"  "+(members.Count-local));
        float width=(w-24)/5;
        for(int i=0;i<5;i++){
            var t=(Squad)(i+1);
            float x=i*(width+6);
            if(Widgets.ButtonText(new Rect(x,50,width,50),"")){
                team=t;scroll=Vector2.zero;library=false;Refresh();
            }
            Icon(x+7,54,t.ToString(),41);
            Label(new Rect(x+53,63,width-55,28),Title(t.ToString())+"   "+DB.Members(t).Count());
            if(t==team)Widgets.DrawBoxSolid(new Rect(x,98,width,3),cyan);
        }
        for(int i=1;i<=5;i++){
            float x=(i-1)*65;
            var box=new Rect(x,114,60,36);
            if(Widgets.ButtonText(box,i.ToString("00"))){Plan.level=i;Refresh();}
            TooltipHandler.TipRegion(box,Title("L"+i)+" · "+Title("Hint"+i));
            Widgets.DrawBoxSolid(new Rect(x,152,60,4),i<=Plan.level?Plan.level>=4?amber:cyan:steel);
        }
        Label(new Rect(332,116,w-573,30),Title("L"+Plan.level)+"   /   "+Title("Hint"+Plan.level),Plan.level>=4?amber:cyan);
        if(Widgets.ButtonText(new Rect(w-234,114,234,37),Title("Point")+"  "+(Plan.rally.IsValid?Plan.rally.ToString():"—")))Mark();
    }
    void Library(float w,float h){
        var view=new Rect(0,0,w-19,8*62);
        Widgets.BeginScrollView(new Rect(0,216,w,h-286),ref scroll,view);
        int i=0;
        foreach(Duty d in Enum.GetValues(typeof(Duty))){
            float y=i++*62;
            if(i%2==1)Widgets.DrawBoxSolid(new Rect(0,y,view.width,60),steel);
            Icon(8,y+9,d.ToString(),40);
            var c=DB.Card(d);
            Label(new Rect(59,y+6,view.width-348,26),Title(d.ToString()),cyan);
            Label(new Rect(59,y+31,view.width-348,25),c?.Summary()??Title("NoCard"));
            if(Widgets.ButtonText(new Rect(view.width-273,y+12,144,35),Title("Capture")))Capture(d);
            if(c!=null&&Widgets.ButtonText(new Rect(view.width-122,y+12,115,35),Title("Export"))){
                GUIUtility.systemCopyBuffer=c.Encode();Messages.Message(Title("Copied"),MessageTypeDefOf.NeutralEvent,false);
            }
        }
        Widgets.EndScrollView();
        Label(new Rect(0,h-54,w-211,40),Title("LibraryTip"),amber);
        if(Widgets.ButtonText(new Rect(w-203,h-58,203,42),Title("Import")))Card(RoleCard.Decode(GUIUtility.systemCopyBuffer));
    }
    void Roster(float w,float h){
        var view=new Rect(0,0,w-19,Math.Max(1,members.Count*62));
        if(members.Count==0)Label(new Rect(12,238,w-24,33),Title("Start"),amber);
        Widgets.BeginScrollView(new Rect(0,216,w,h-296),ref scroll,view);
        for(int i=0;i<members.Count;i++){
            var k=members[i];var p=k.pawn;float y=i*62;
            if(i%2==0)Widgets.DrawBoxSolid(new Rect(0,y,view.width,59),steel);
            Icon(9,y+8,k.duty.ToString(),42);
            Label(new Rect(59,y+5,170,26),p.LabelShortCap);
            var row=Net.roster.FirstOrDefault(e=>e.pawn==p);
            warnings.TryGetValue(k,out string why);
            string status=row!=null?C2.T(row.stage.ToString()):why??(Plan.level==1?Title("Here"):C1.T("Ready"));
            Label(new Rect(59,y+30,view.width-76,25),status,why!=null?amber:cyan);
            if(preview!=null){
                var line=preview.FirstOrDefault(v=>v.member==k);
                if(line!=null)Label(new Rect(236,y+5,view.width-243,27),line.error??line.detail,line.error==null?cyan:amber);
                continue;
            }
            if(!Local(p,desk.Map)){
                Label(new Rect(236,y+7,view.width-246,28),Title(k.duty.ToString())+"     "+(p.Map?.Parent?.LabelCap.ToString()??Title("Transit")),amber);
                continue;
            }
            float step=(view.width-232)/5;
            bool Btn(int n,string label)=>Widgets.ButtonText(new Rect(232+n*step,y+3,step-5,29),label);
            if(Btn(0,Title(k.duty.ToString())))Role(k);
            if(Btn(1,Title(k.authority.ToString())))Rights(k);
            if(Btn(2,A4.Text("Short"))){Close();Find.WindowStack.Add(new LoadoutWindow(k,desk));}
            if(Btn(3,A4.Text("Locate"))){Close();CameraJumper.TryJumpAndSelect(p);}
            if(Btn(4,Title("Remove")))Post(k,Squad.None);
        }
        Widgets.EndScrollView();
        if(preview!=null){
            Label(new Rect(0,h-60,w-350,42),Title("PreviewTip")+"  "+preview.Count(v=>v.error==null)+" / "+preview.Count,amber);
            if(Widgets.ButtonText(new Rect(w-340,h-60,160,43),C2.T("Cancel")))preview=null;
            if(Widgets.ButtonText(new Rect(w-172,h-60,172,43),Title("Apply")))Apply();
            return;
        }
        float b=(w-18)/4;
        for(int i=0;i<4;i++){
            if(i==0&&Plan.level==5){
                Label(new Rect(0,h-52,b,32),Title("Hint5"),amber);continue;
            }
            if(!Widgets.ButtonText(new Rect(i*(b+6),h-61,b,45),Title(i==3?"Back":"Action"+i)))continue;
            if(i==3){Close();Find.WindowStack.Add(new DispatchWindow(desk,true));}
            else Dispatch(i);
        }
    }
    public override void DoWindowContents(Rect rect){
        if(!Current){Close();return;}
        float w=rect.width,h=rect.height;
        Header(w);
        if(Widgets.ButtonText(new Rect(0,170,162,36),Title(library?"People":"Library"))){library=!library;preview=null;scroll=Vector2.zero;}
        if(!library&&preview==null){
            if(Widgets.ButtonText(new Rect(169,170,153,36),Title("Add")))Add();
            if(Widgets.ButtonText(new Rect(329,170,189,36),Title("Preview"))){preview=Allocation.Preview(desk,team);scroll=Vector2.zero;}
            Label(new Rect(528,176,w-530,27),Title("Policy"),amber);
        }else Label(new Rect(174,176,w-175,27),Title(library?"CaptureTip":"CheckTip"),amber);
        if(library)Library(w,h);else Roster(w,h);
    }
}
