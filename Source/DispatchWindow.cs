using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using UnityEngine;
using static ReadyShift.C2;
namespace ReadyShift;

public sealed class DispatchWindow:Window {
    readonly CommandPost desk;
    readonly Texture2D dress=ContentFinder<Texture2D>.Get(C2.Path+"Dress");
    readonly Texture2D rally=ContentFinder<Texture2D>.Get(C2.Path+"Rally");
    readonly Texture2D giveBack=ContentFinder<Texture2D>.Get(C2.Path+"ReturnKit");
    static bool IconButton(Rect r,Texture2D icon,string label){
        bool hit=Widgets.ButtonText(r,"");
        GUI.DrawTexture(new Rect(r.x+8,r.y+5,30,30),icon);
        Label(new Rect(r.x+45,r.y+8,r.width-48,27),label);
        return hit;
    }
    HallNetwork Net=>desk.Network;
    readonly HashSet<Pawn> chosen=new();
    readonly List<Row> rows=new();
    bool muster,filtered;
    int update;
    string search="";
    Vector2 scroll;
    sealed class Row {
        public Thing focus;
        public Pawn pawn;
        public string title,info,status;
        public bool warn;
        public string action;
        public Action click;
        public RallyEntry order;
    }
    public override Vector2 InitialSize=>new Vector2(982,664);
    public DispatchWindow(CommandPost desk,bool muster){
        this.desk=desk;this.muster=muster;
        doCloseX=true;closeOnClickedOutside=true;forcePause=false;
        Refresh();
    }
    IEnumerable<Pawn> Team=>desk.Map.mapPawns.FreeColonistsSpawned.Where(C2.Eligible);
    static void Label(Rect r,string s,Color? c=null){
        var old=GUI.color;GUI.color=c??old;
        Widgets.LabelEllipses(r,s);GUI.color=old;TooltipHandler.TipRegion(r,s);
    }
    void Refresh(){
        rows.Clear();update=Find.TickManager.TicksGame+90;
        if(!desk.Online)return;
        chosen.RemoveWhere(p=>!C2.Eligible(p)||p.Map!=desk.Map);
        if(muster){
            var ground=desk.Map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon)
                .Concat(desk.Map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel)).ToLookup(A4.Id);
            foreach(var p in Team){
                var k=Armory.DB.Get(p);
                var r=Net.roster.FirstOrDefault(e=>e.pawn==p);
                var plan=k==null?null:ChangePlan.Make(k,true,ground);
                string error=k==null?A4.Text("Unsaved"):plan.error;
                if(!OutfitOrders.Ready(p)||p.InBed()||OutfitOrders.Unsafe(p))error=A4.Text("Cannot");
                var text=error??($"{plan.mass:0.0} / {plan.capacity:0.0} kg    {plan.ticks/60f:0.0} s   "+T("Loans")+" "+k.outfits.loans.Count);
                rows.Add(new Row{focus=p,pawn=p,title=p.LabelShortCap,order=r,
                    status=r!=null?T(r.stage.ToString()):error==null?C1.T("Ready"):C1.T("Check"),
                    warn=r==null?error!=null:r.stage==RallyStage.Interrupted,info=r==null?text:r.cell+"   "+(r.stage==RallyStage.Interrupted?text:""),
                    action=r==null?A4.Text("Short"):T("Cancel"),click=()=>{
                        if(r!=null){Net.Cancel(r,false);Refresh();}
                        else if(C2.Eligible(p))Find.WindowStack.Add(new LoadoutWindow(Armory.DB.Get(p,true),desk));
                    }});
            }
            return;
        }
        var borrowed=new HashSet<string>();
        foreach(var p in Team){
            var k=Armory.DB.Get(p);
            if(k==null)continue;
            foreach(var loan in k.outfits.loans){
                var item=loan.Locate(k);
                borrowed.Add(loan.item.id);
                var rack=loan.Rack(desk.Map);
                var status=item==null?T("Lost"):loan.taken?k.outfits.Returning?T("Issued"):T("Transit"):T("Reserved");
                rows.Add(new Row{focus=item?.Spawned==true?item:p,title=loan.item.label,status=status,warn=rack==null||item==null,
                    info=p.LabelShortCap+"   /   "+(rack==null?T("NoRack"):rack.LabelCap.ToString())+"   "+(item==null?"":item.HitPoints+"/"+item.MaxHitPoints),
                    action=T("Release"),click=()=>{
                        if(OutfitOrders.Busy(p)||k.outfits.Returning){Armory.Reject(T("Occupied"));return;}
                        if(!loan.taken&&loan.Stock(p.Map)!=null){k.outfits.loans.Remove(loan);Refresh();}
                        else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(T("ReleaseTip"),()=>{
                            if(!OutfitOrders.Busy(p)&&!k.outfits.Returning)k.outfits.loans.Remove(loan);Refresh();},true));
                    }});
            }
        }
        foreach(var rack in Net.Active.OfType<Building_Storage>()){
            var group=rack.GetSlotGroup();
            if(group==null)continue;
            int cap=group.CellsList.Count*rack.def.building.maxItemsInCell;
            rows.Add(new Row{title=rack.LabelCap,focus=rack,status=group.HeldThingsCount+" / "+cap,info=rack.Position.ToString()});
            foreach(var t in group.HeldThings){
                if(borrowed.Contains(A4.Id(t)))continue;
                var owner=Armory.DB.Owner(t);
                bool available=owner==null&&Borrowable(t)&&!t.IsForbidden(Faction.OfPlayer);
                rows.Add(new Row{title=t.LabelCap,focus=t,status=owner?.pawn.LabelShortCap.ToString()??T(available?"Free":"Storage"),
                    info=rack.LabelCap+"  "+t.Position+"   "+t.HitPoints+"/"+t.MaxHitPoints,action=available?T("Allocate"):null,
                    click=()=>Assign(t,rack)});
            }
        }
        foreach(var box in Net.Active.OfType<PersonalStore>()){
            var owner=Armory.DB.Resident(box);
            rows.Add(new Row{title=box.LabelCap,focus=box,status=box.stock.Count+" / "+box.Limit,info=owner?.pawn.LabelShortCap.ToString()??A4.Text("Free")});
            foreach(var t in box.stock.Where(t=>!borrowed.Contains(A4.Id(t))))
                rows.Add(new Row{title=t.LabelCap,focus=box,status=T("Private"),info=box.LabelCap+"   "+owner?.pawn.LabelShortCap+"   "+t.HitPoints+"/"+t.MaxHitPoints});
        }
    }
    void Assign(Thing t,Building_Storage rack){
        var options=Team.Select(p=>new FloatMenuOption(p.LabelShortCap,()=>{
            var error=Loadouts.Allocate(desk,p,rack,t);
            if(error!=null)Armory.Reject(error);
            Refresh();
        })).ToList();
        if(options.Count==0)Armory.Reject(C1.T("NoPawns"));
        else Find.WindowStack.Add(new FloatMenu(options));
    }
    public override void PostOpen(){base.PostOpen();Refresh();}
    void Target(bool now){
        if(chosen.Count==0){Armory.Reject(T("Choose"));return;}
        var party=chosen.ToList();var net=Net;
        Close();
        var param=new TargetingParameters{canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,canTargetItems=false,
            validator=t=>desk.Online&&desk.Map==Find.CurrentMap&&t.Cell.InBounds(desk.Map)&&t.Cell.Standable(desk.Map)&&!t.Cell.Fogged(desk.Map)};
        Find.Targeter.BeginTargeting(param,t=>{
            if(!desk.Online||desk.Map!=Find.CurrentMap)return;
            var reason=net.Send(desk,party,t.Cell,now);
            if(reason!=null)Armory.Reject(reason);
            Find.WindowStack.Add(new DispatchWindow(desk,true));
        });
    }
    public override void DoWindowContents(Rect rect){
        if(!desk.Online||desk.Map!=Find.CurrentMap){Close();return;}
        if(Find.TickManager.TicksGame>=update||rows.Any(row=>row.focus==null||row.focus.Destroyed))Refresh();
        float w=rect.width;
        var blue=new Color(.36f,.94f,.98f);var amber=new Color(1,.71f,.33f);
        var steel=new Color(.105f,.15f,.18f);
        Widgets.DrawBoxSolid(new Rect(0,0,w-32,43),steel);
        Label(new Rect(14,9,w-220,28),"RS   /   "+desk.LabelCap+"    /    "+T(muster?"Muster":"Depot"),blue);
        Label(new Rect(w-195,9,160,28),T("Arrived")+"   "+Net.Arrived+" / "+Net.roster.Count,blue);
        for(int i=0;i<2;i++){
            float x=i*164;
            if(Widgets.ButtonText(new Rect(x,53,158,34),T(i==0?"Muster":"Depot"))){
                muster=i==0;scroll=Vector2.zero;search="";filtered=false;Refresh();
            }
            if(muster==(i==0))Widgets.DrawBoxSolid(new Rect(x,87,158,3),blue);
        }
        search=Widgets.TextField(new Rect(341,54,w-635,32),search);
        Widgets.CheckboxLabeled(new Rect(w-281,57,151,28),T(muster?"OnlyOrders":"OnlyLoans"),ref filtered);
        if(Widgets.ButtonText(new Rect(w-118,53,118,34),C1.T("Refresh")))Refresh();
        var displayed=rows.Where(r=>(!filtered||(muster?r.order!=null:r.action==T("Release")))&&
            (search.Length==0||(r.title+" "+r.status+" "+r.info).IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
        if(muster){
            if(Widgets.ButtonText(new Rect(0,101,120,33),T("All")))foreach(var r in displayed)chosen.Add(r.pawn);
            if(Widgets.ButtonText(new Rect(128,101,115,33),T("None")))chosen.Clear();
            if(IconButton(new Rect(w-180,97,180,40),ContentFinder<Texture2D>.Get(C6.Path+"Alpha"),C6.Title("Command"))){
                Close();Find.WindowStack.Add(new CommandWindow(desk));return;
            }
            Label(new Rect(260,106,w-450,26),T("Selected")+"  "+chosen.Count+"      "+T("MusterHint"),amber);
        }else Label(new Rect(0,105,w,27),T("DepotHint"),amber);
        var area=new Rect(0,146,w,rect.height-215);
        if(displayed.Count==0)Label(area,T(muster?"Empty":"NoStock"));
        float iw=w-18;
        Widgets.BeginScrollView(area,ref scroll,new Rect(0,0,iw,displayed.Count*46));
        try{
            for(int i=0;i<displayed.Count;i++){
                var r=displayed[i];float y=i*46;
                if(y+46<scroll.y||y>scroll.y+area.height)continue;
                if(i%2==0)Widgets.DrawBoxSolid(new Rect(0,y,iw,44),steel);
                if(muster){
                    bool check=chosen.Contains(r.pawn);
                    Widgets.Checkbox(5,y+10,ref check);
                    if(check)chosen.Add(r.pawn);else chosen.Remove(r.pawn);
                }
                if(r.focus!=null&&!r.focus.Destroyed)Widgets.ThingIcon(new Rect(34,y+4,36,36),r.focus);
                Label(new Rect(78,y+10,178,27),r.title);
                Label(new Rect(260,y+10,118,27),r.status,r.warn?amber:blue);
                Label(new Rect(380,y+10,iw-589,27),r.info);
                if(Widgets.ButtonText(new Rect(iw-204,y+6,78,32),A4.Text("Locate"))&&r.focus?.Spawned==true){
                    Close();CameraJumper.TryJumpAndSelect(r.focus);return;
                }
                if(r.action!=null&&Widgets.ButtonText(new Rect(iw-119,y+6,116,32),r.action)){r.click();return;}
            }
        }finally{Widgets.EndScrollView();}
        float b=(w-24)/4,foot=rect.height-46;
        if(!muster){
            if(Widgets.ButtonText(new Rect(0,foot,b,40),C1.T("Link"))){Close();Find.WindowStack.Add(new HallWindow(desk,true));}
            Label(new Rect(b+15,foot+7,w-b-16,30),T("StockHint"));return;
        }
        if(IconButton(new Rect(0,foot,b,40),dress,T("Equip")))Target(false);
        if(IconButton(new Rect(b+8,foot,b,40),rally,T("Now")))Target(true);
        if(Widgets.ButtonText(new Rect(2*b+16,foot,b,40),T("CancelGroup")))Stop(false);
        if(IconButton(new Rect(3*b+24,foot,b,40),giveBack,T("Recall")))Stop(true);
    }
    void Stop(bool restore){
        var orders=Net.roster.Where(r=>chosen.Contains(r.pawn)).ToList();
        if(orders.Count==0){Armory.Reject(T("Choose"));return;}
        foreach(var r in orders)Net.Cancel(r,restore);
        Refresh();
    }
}
