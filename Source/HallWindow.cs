using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using RimWorld;
using UnityEngine;
using static ReadyShift.C1;

namespace ReadyShift;
public sealed class HallWindow : Window {
    readonly CommandPost desk;
    bool facilities,onlyIssues;
    Vector2 scroll;
    sealed class Entry {
        public Thing target;
        public string state,detail,symbol;
        public bool issue,linked;
    }
    readonly List<Entry> list=new();
    static readonly Color cyan=new(.36f,.94f,.98f),amber=new(1f,.73f,.36f),steel=new(.105f,.15f,.18f);
    public override Vector2 InitialSize=>new Vector2(936,640);
    public HallWindow(CommandPost post,bool links){
        desk=post;facilities=links;doCloseX=true;forcePause=true;closeOnClickedOutside=true;
        Refresh();
    }
    void Refresh(){
        list.Clear();
        if(!desk.Online)return;
        if(facilities){
            foreach(var b in desk.Map.listerBuildings.allBuildingsColonist.Where(desk.Network.Accepts)){
                bool connected=desk.Network.Has(b);
                var store=b as PersonalStore;
                var power=b.TryGetComp<CompPowerTrader>();
                string fault=!desk.Network.Connected(desk,b)?T("Blocked"):b.IsForbidden(Faction.OfPlayer)?T("Forbidden"):
                    b.TryGetComp<CompBreakdownable>()?.BrokenDown==true?T("Broken"):power!=null&&!power.PowerOn?T("Offline"):null;
                var info=store==null?b.Position.ToString():(Armory.DB.Resident(store)?.pawn.LabelShortCap.ToString()??A4.Text("Free"))+
                    "   "+store.stock.Count+"/"+store.Limit;
                list.Add(new Entry{target=b,linked=connected,issue=fault!=null,symbol=fault==T("Blocked")?"Unreachable":fault==null&&connected?"Ready":null,state=connected?T("Linked"):T("Unlinked"),detail=(fault==null?"":fault+"   ")+info});
            }
        }else{
            var ground=desk.Map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel)
                .Concat(desk.Map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon))
                .Where(t=>t is Apparel||Armory.Weapon(t)).ToLookup(A4.Id);
            foreach(var p in desk.Map.mapPawns.FreeColonistsSpawned){
                var k=Armory.DB.Get(p);
                var box=k?.outfits.Bound(p);
                string reason=p.Downed?T("Down"):p.InMentalState?T("Mental"):p.health.HasHediffsNeedingTend(false)?T("Medical"):
                    p.Drafted?T("Drafted"):Service.Busy(p)?Service.T("Work"):C3.Busy(p)?C3.T("Doing"):OutfitOrders.Busy(p)?T("Changing"):!OutfitOrders.Ready(p)||p.InBed()?T("Rest"):
                    k?.outfits.combat.saved!=true?A4.Text("Unsaved"):box==null?A4.Text(k.outfits.before==null?"NeedLocker":"LostBox"):
                    OutfitOrders.Unsafe(p)?T("Danger"):!p.CanReserve(box)?A4.Text("Occupied"):ChangePlan.Make(k,true,ground).error;
                bool busy=p.Drafted||Service.Busy(p)||C3.Busy(p)||OutfitOrders.Busy(p);
                list.Add(new Entry{target=p,issue=reason!=null&&!busy,
                    symbol=busy?"Busy":reason==null?"Ready":reason==A4.Text("Occupied")?"Reserved":
                        reason.StartsWith(L.NoPath)?"Unreachable":reason.StartsWith(A4.Text("Missing"))?"Missing":null,state=reason==null?T("Ready"):busy?T("Busy"):T("Check"),
                    detail=reason??(box.LabelCap+"   "+box.Position)});
            }
        }
        list.Sort((a,b)=>a.issue!=b.issue?b.issue.CompareTo(a.issue):a.linked!=b.linked?b.linked.CompareTo(a.linked):
            a.target.thingIDNumber.CompareTo(b.target.thingIDNumber));
    }
    void SelectSeat(){
        var opts=new List<FloatMenuOption>{new(T("Clear"),()=>desk.Assign(null))};
        foreach(var p in desk.Map.mapPawns.FreeColonistsSpawned.Where(Armory.Eligible))
            opts.Add(new FloatMenuOption(p.LabelShortCap,()=>desk.Assign(p)));
        Find.WindowStack.Add(new FloatMenu(opts));
    }
    void Target(){
        Close();
        var param=new TargetingParameters{canTargetBuildings=true,canTargetPawns=false,canTargetItems=false,
            validator=t=>desk.Online&&t.Thing is Building b&&desk.Network.Accepts(b)};
        Find.Targeter.BeginTargeting(param,t=>{
            if(!desk.Online||t.Thing is not Building b)return;
            desk.Network.Set(desk,b,!desk.Network.Has(b));
            Find.WindowStack.Add(new HallWindow(desk,true));
        });
    }
    static void Line(Rect r,string s,Color? color=null){
        Color old=GUI.color;GUI.color=color??Color.white;
        Widgets.LabelEllipses(r,s);GUI.color=old;TooltipHandler.TipRegion(r,s);
    }
    public override void DoWindowContents(Rect r){
        if(!desk.Online||desk.Map!=Find.CurrentMap){Close();return;}
        float w=r.width;
        Widgets.DrawBoxSolid(new Rect(0,0,w-34,45),steel);
        Widgets.DrawBoxSolid(new Rect(0,0,4,45),cyan);
        Line(new Rect(16,10,w-200,28),"RS    /    "+desk.LabelCap+"    /    "+desk.Map.Parent.LabelCap,cyan);
        Line(new Rect(w-172,10,130,28),desk.PowerState,cyan);
        for(int i=0;i<2;i++){
            var key=i==0?"Overview":"Link";
            float x=i*180;
            if(Widgets.ButtonText(new Rect(x,55,172,35),T(key))){
                facilities=i==1;scroll=Vector2.zero;onlyIssues=false;Refresh();
            }
            if(facilities==(i==1))Widgets.DrawBoxSolid(new Rect(x,89,172,3),cyan);
        }
        Line(new Rect(368,60,w-515,27),desk.UsableCell?desk.Seat:T("Blocked"),desk.UsableCell?Color.white:amber);
        if(Widgets.ButtonText(new Rect(w-140,55,140,35),T("Assign")))SelectSeat();
        int faults=list.Count(e=>e.issue);
        string tally=facilities?T("Linked")+"  "+list.Count(e=>e.linked):T("Ready")+"  "+list.Count(e=>e.state==T("Ready"));
        Line(new Rect(2,111,w-355,30),tally+" / "+list.Count+"       "+T("Check")+"  "+faults, faults==0?cyan:amber);
        Widgets.CheckboxLabeled(new Rect(w-325,109,162,27),T("Filter"),ref onlyIssues);
        if(Widgets.ButtonText(new Rect(w-150,105,150,34),T(facilities?"Target":"Refresh"))){
            if(facilities){Target();return;} Refresh();
        }
        var view=new Rect(0,148,w,r.height-195);
        var rows=onlyIssues?list.Where(e=>e.issue).ToList():list;
        if(rows.Count==0)Line(view,T(onlyIssues?"NoIssues":facilities?"NoBuildings":"NoPawns"));
        float inner=w-19;
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,inner,rows.Count*52));
        try{
            for(int i=0;i<rows.Count;i++){
                float y=i*52;
                if(y+52<scroll.y||y>scroll.y+view.height)continue;
                var e=rows[i];var t=e.target;
                var row=new Rect(0,y,inner,49);
                if(i%2==0)Widgets.DrawBoxSolid(row,steel);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.DrawBoxSolid(new Rect(0,y,3,49),e.issue?amber:cyan);
                Widgets.ThingIcon(new Rect(10,y+5,39,39),t);
                Line(new Rect(58,y+12,139,27),t is Pawn pawn?pawn.LabelShortCap.ToString():t.LabelCap.ToString());
                if(e.symbol!=null && HallArt.Status.TryGetValue(e.symbol,out var icon)&&icon!=null)
                    GUI.DrawTexture(new Rect(200,y+14,20,20),icon);
                Line(new Rect(225,y+12,100,27),e.state,e.issue?amber:cyan);
                Line(new Rect(327,y+12,inner-543,27),e.detail);
                if(Widgets.ButtonText(new Rect(inner-210,y+8,80,32),A4.Text("Locate"))){
                    Close();CameraJumper.TryJumpAndSelect(t);return;
                }
                var button=new Rect(inner-122,y+8,120,32);
                if(t is Building b&&Widgets.ButtonText(button,T(e.linked?"Remove":"Add"))){
                    desk.Network.Set(desk,b,!e.linked);Refresh();return;
                }
                if(t is Pawn p&&Armory.Eligible(p)&&p.apparel!=null&&p.inventory!=null&&Widgets.ButtonText(button,A4.Text("Short"))){
                    Close();Find.WindowStack.Add(new LoadoutWindow(Armory.DB.Get(p,true),desk));return;
                }
            }
        }finally{Widgets.EndScrollView();}
        Line(new Rect(0,r.height-32,w,28),T(facilities?"HintLink":"HintReady"),Color.gray);
    }
}
