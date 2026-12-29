using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;
using static ReadyShift.Service;

namespace ReadyShift;

public sealed class ServiceWindow:Window {
    readonly CommandPost desk;
    readonly List<(Thing item,Thing from)> stock=new();
    List<(Thing item,Thing from)> shown;
    Thing selected,origin;
    Pawn artisan;
    Service order;
    bool oil;
    int filter;
    string query="";
    string[] tabs={"All","Report","Work","Ready","Due"};
    Vector2 scroll;
    public override Vector2 InitialSize=>new(990,680);
    public ServiceWindow(CommandPost d){
        desk=d;doCloseX=true;forcePause=true;closeOnClickedOutside=true;
        Refresh();
    }
    void Refresh(){
        stock.Clear();
        var seen=new HashSet<int>();
        void Add(Thing t,Thing from){if(Eligible(t)&&seen.Add(t.thingIDNumber))stock.Add((t,from));}
        foreach(var p in desk.Map.mapPawns.FreeColonistsSpawned.Where(C2.Eligible)){
            if(Active(p.CurJob)&&p.CurJob.targetQueueB?.FirstOrDefault().Thing is Thing src)Add(p.CurJob.targetB.Thing,src);
        }
        foreach(var p in desk.Map.mapPawns.FreeColonistsSpawned.Where(C2.Eligible))
            foreach(var t in ChangePlan.Carried(p))Add(t,p);
        foreach(var b in desk.Network.Active){
            if(b is PersonalStore box)foreach(var t in box.stock)Add(t,b);
            if(b is Building_Storage rack)foreach(var t in rack.GetSlotGroup().HeldThings)Add(t,b);
        }
        Filter();
    }
    void Filter(){
        shown=stock.Where(e=>{
            if(query.Length>0&&!e.item.Label.Contains(query,StringComparison.OrdinalIgnoreCase)&&!e.from.Label.Contains(query,StringComparison.OrdinalIgnoreCase))return false;
            var t=e.item;
            return filter switch{1=>Report(t.HitPoints,t.MaxHitPoints),2=>Worker(desk.Map,t)!=null,
                3=>e.from is ReturnRack&&(t.HitPoints>=Goal(t.MaxHitPoints)||Armory.DB.Until(t)>Find.TickManager.TicksGame),
                4=>Armory.DB.Until(t)>0&&Armory.DB.Until(t)<=Find.TickManager.TicksGame,_=>true};
        }).OrderBy(e=>e.item.HitPoints/(float)e.item.MaxHitPoints).ToList();
        scroll=Vector2.zero;
        Select(shown.FirstOrDefault());
    }
    void Select((Thing item,Thing from) e){
        selected=e.item;origin=e.from;
        artisan=origin as Pawn??desk.Map.mapPawns.FreeColonistsSpawned.Where(Ready).OrderByDescending(p=>p.skills?.GetSkill(SkillDefOf.Crafting)?.Level??0).FirstOrDefault();
        oil=selected!=null&&selected.HitPoints>=Goal(selected.MaxHitPoints);
        Plan();
    }
    void Plan()=>order=selected==null?null:new Service(desk,selected,origin,artisan,oil);
    static void Art(Rect r,string name)=>GUI.DrawTexture(r,ContentFinder<Texture2D>.Get(Service.Path+name));
    static void TextLine(Rect r,string s){Widgets.LabelEllipses(r,s);TooltipHandler.TipRegion(r,s);}
    void Workers(){
        var opts=desk.Map.mapPawns.FreeColonistsSpawned.Where(C2.Eligible).Select(p=>new FloatMenuOption(
            p.LabelShortCap+"   "+T("Skill")+" "+(p.skills?.GetSkill(SkillDefOf.Crafting)?.Level??0),()=>{artisan=p;Plan();})).ToList();
        if(opts.Count>0)Find.WindowStack.Add(new FloatMenu(opts));
    }
    void Spare(Pawn p){
        var opts=new List<FloatMenuOption>();
        foreach(var rack in desk.Network.Active.OfType<Building_Storage>()){
            foreach(var t in rack.GetSlotGroup().HeldThings){
                if(!Armory.Weapon(t)||t==selected||!Eligible(t)||Report(t.HitPoints,t.MaxHitPoints)||Worker(p.Map,t)!=null||
                   Armory.DB.Owner(t)!=null||t.def.IsMeleeWeapon!=selected.def.IsMeleeWeapon)continue;
                opts.Add(new FloatMenuOption(t.LabelCap+" · "+rack.LabelCap,()=>{
                    var reason=Loadouts.Allocate(desk,p,rack,t);
                    Messages.Message(reason??T("Reserved"),reason==null?MessageTypeDefOf.NeutralEvent:MessageTypeDefOf.RejectInput,false);
                    Plan();
                }));
            }
        }
        if(opts.Count>0)Find.WindowStack.Add(new FloatMenu(opts));
        else Messages.Message(T("NoSpare"),MessageTypeDefOf.RejectInput,false);
    }
    public override void DoWindowContents(Rect r){
        if(!desk.Online){Close();return;}
        float w=r.width,x=w*.52f;
        Art(new Rect(0,0,38,38),"Service");
        Text.Font=GameFont.Medium;Widgets.Label(new Rect(47,3,290,36),T("Service"));Text.Font=GameFont.Small;
        Widgets.Label(new Rect(0,44,w,45),T("Help"));
        for(int i=0;i<tabs.Length;i++){
            var rect=new Rect(i*116,94,112,35);
            if(Widgets.ButtonText(rect,T(tabs[i]))){filter=i;Filter();}
            if(i==filter)Widgets.DrawBoxSolid(new Rect(rect.x,129,112,3),new Color(.12f,.8f,.85f));
        }
        Widgets.Label(new Rect(590,102,78,26),T("Search"));
        string next=Widgets.TextField(new Rect(670,96,w-675,32),query);
        if(next!=query){query=next;Filter();}
        var view=new Rect(0,0,x-28,Math.Max(1,shown.Count*55));
        Widgets.BeginScrollView(new Rect(0,148,x-4,r.height-149),ref scroll,view);
        for(int i=Math.Max(0,(int)(scroll.y/55));i<shown.Count&&i*55<scroll.y+r.height;i++){
            var e=shown[i];var t=e.item;float y=i*55;
            Rect row=new(0,y,view.width,53);
            if(selected==t)Widgets.DrawHighlightSelected(row);else if(i%2==1)Widgets.DrawLightHighlight(row);
            Widgets.ThingIcon(new Rect(5,y+6,40,40),t);
            TextLine(new Rect(53,y+2,view.width-175,26),t.LabelCap);
            TextLine(new Rect(53,y+26,view.width-124,24),e.from.LabelCap+"   "+(Worker(desk.Map,t)!=null?T("Work"):""));
            Widgets.Label(new Rect(view.width-119,y+11,83,28),t.HitPoints+" / "+t.MaxHitPoints);
            int expiry=Armory.DB.Until(t);
            Art(new Rect(view.width-35,y+10,30,30),expiry>Find.TickManager.TicksGame?"Buff":expiry>0?"Expired":Report(t.HitPoints,t.MaxHitPoints)?"Mend":"Oil");
            if(Widgets.ButtonInvisible(row))Select(e);
        }
        Widgets.EndScrollView();
        if(selected==null){Widgets.Label(new Rect(x,160,w-x,65),T("Empty"));return;}
        Widgets.DrawMenuSection(new Rect(x,147,w-x,r.height-148));
        x+=14;float width=w-x-14;
        TextLine(new Rect(x,161,width,26),selected.LabelCap+"    "+selected.HitPoints+" / "+selected.MaxHitPoints);
        int left=Armory.DB.Until(selected)-Find.TickManager.TicksGame;
        TextLine(new Rect(x,190,width,25),left>0?T("Buff")+"  "+(left/2500f).ToString("0.0")+" h":T("NotBuff"));
        var who=Worker(desk.Map,selected);
        if(who!=null){
            Widgets.Label(new Rect(x,237,width,54),who.LabelShortCap+" · "+T(who.CurJobDef.defName=="RS_Mend"?"Mend":"Oil")+" · "+who.CurJob.targetA.Thing.LabelCap);
            if(Widgets.ButtonText(new Rect(x,312,width,38),T("Cancel"))){who.jobs.EndCurrentJob(JobCondition.InterruptForced);Refresh();}
            return;
        }
        for(int i=0;i<2;i++){
            string id=i==0?"Mend":"Oil";float l=x+width*i/2;
            Art(new Rect(l,227,33,33),id);
            if(oil==(i==1))Widgets.DrawBoxSolid(new Rect(l+37,261,width/2-43,3),new Color(.12f,.8f,.85f));
            if(Widgets.ButtonText(new Rect(l+37,226,width/2-43,35),T(id))){oil=i==1;Plan();}
        }
        if(Widgets.ButtonText(new Rect(x,274,width,34),T("Worker")+"    "+(artisan?.LabelShortCap.ToString()??T("Choose"))))Workers();
        TextLine(new Rect(x,319,width,28),T("Parts")+"  "+(order.part?.LabelCap.ToString()??"—")+" × "+order.count+"      "+T("Time")+"  "+(order.ticks/2500f).ToString("0.00")+" h");
        TextLine(new Rect(x,350,width,26),(order.factory?.LabelCap.ToString()??(order.requirement==null?"":T(order.requirement)))+"   "+(order.bench?.LabelCap.ToString()??""));
        Widgets.Label(new Rect(x,383,width,57),oil?T("OilTip"):T("MendTip"));
        if(origin is Pawn owner&&Armory.Weapon(selected)){
            if(Widgets.ButtonText(new Rect(x,445,width,34),T("Spare")))Spare(owner);
        }
        Widgets.Label(new Rect(x,489,width,78),order.error??T("Safe"));
        if(order.error==null&&Widgets.ButtonText(new Rect(x,r.height-66,width,46),T("Start"))){
            Plan();
            if(order.Issue()){Close();return;}
            Messages.Message(order.error??T("Busy"),MessageTypeDefOf.RejectInput,false);
        }
    }
}
