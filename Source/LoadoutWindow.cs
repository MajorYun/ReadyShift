using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
using static ReadyShift.A4;
namespace ReadyShift;

public sealed class LoadoutWindow:Window {
    readonly Kit k;
    Pawn P=>k.pawn;
    Loadouts O=>k.outfits;
    readonly Vector2[] scroll=new Vector2[2];
    readonly ChangePlan[] plans=new ChangePlan[2];
    Dictionary<string,Thing> things;
    public override Vector2 InitialSize=>new Vector2(900,650);
    readonly CommandPost fromPost;
    public LoadoutWindow(Kit kit,CommandPost source=null){
        fromPost=source;
        k=kit;O.Migrate(P);forcePause=true;doCloseX=true;closeOnClickedOutside=true;
        Refresh();
    }
    void Refresh(){
        if(!P.Spawned)return;
        things=ChangePlan.Choices(k).GroupBy(Id).ToDictionary(g=>g.Key,g=>g.First());
        plans[0]=ChangePlan.Make(k,false);plans[1]=ChangePlan.Make(k,true);
    }
    static void Label(Rect r,string s){
        Widgets.LabelEllipses(r,s);
        TooltipHandler.TipRegion(r,s);
    }
    static bool Btn(float x,float y,float w,string title)=>Widgets.ButtonText(new Rect(x,y,w,30),Text(title));
    void Menu(List<FloatMenuOption> choices)=>Find.WindowStack.Add(new FloatMenu(choices));
    void Bind(bool field){
        var list=new List<FloatMenuOption>();
        void Set(string id){
            if(field)O.locker=id;else O.home=id;
            O.legacy=false;
            Refresh();
        }
        if((field?O.locker:O.home)!=null)list.Add(new FloatMenuOption(Text("Unbind"),()=>Set(null)));
        foreach(var t in Loadouts.Stores(P).Where(t=>field!=(t.def.defName=="RS_Wardrobe"))){
            var owner=Armory.DB.Resident(t);
            var s=t.LabelCap+" "+t.Position+"  "+(owner?.pawn.LabelShortCap.ToString()??Text("Free"))+"  "+t.stock.Count+"/"+t.Limit;
            list.Add(new FloatMenuOption(s,owner!=null && owner!=k?null:()=>Set(Id(t))));
        }
        if(list.Count==0){Armory.Reject(Text(field?"NeedLocker":"NeedHome"));return;}
        Menu(list);
    }
    void Cabinet(float x,float w,bool field){
        var box=O.FindBox(P,field?O.locker:O.home);
        string hint=Text(field?"Field":"Home")+"   "+(box==null?Text("Free"):box.Position+"   "+box.stock.Count+"/"+box.Limit);
        Label(new Rect(x,39,w-169,28),hint);
        GUI.enabled=!OutfitOrders.Busy(P)&&O.before==null;
        if(Btn(x+w-164,34,84,"Connect"))Bind(field);
        GUI.enabled=box!=null;
        if(Btn(x+w-76,34,76,"Locate")&&box!=null){Close();CameraJumper.TryJumpAndSelect(box);}
        GUI.enabled=true;
    }
    string NameOf(Uniform u)=>string.IsNullOrWhiteSpace(u.name)?Text("DefaultSet"):u.name;
    void Profiles(){
        var opts=new List<FloatMenuOption>();
        foreach(var u in O.others)opts.Add(new FloatMenuOption(NameOf(u),()=>{O.Select(k,u);scroll[0]=Vector2.zero;Refresh();}));
        void Name(bool create){
            Find.WindowStack.Add(new ProfileName(create?"":NameOf(O.day),name=>{
                if(O.others.Any(u=>NameOf(u).Equals(name,StringComparison.OrdinalIgnoreCase))||
                   create&&NameOf(O.day).Equals(name,StringComparison.OrdinalIgnoreCase))return false;
                if(create)O.Create(k,name);else O.day.name=name;
                Refresh();return true;
            }));
        }
        opts.Add(new FloatMenuOption("+   "+Text("New"),()=>Name(true)));
        opts.Add(new FloatMenuOption(Text("Rename"),()=>Name(false)));
        if(O.others.Count!=0)opts.Add(new FloatMenuOption(Text("Delete"),()=>Find.WindowStack.Add(
            Dialog_MessageBox.CreateConfirmation(Text("DeleteTip")+"  "+NameOf(O.day),()=>{
                var old=O.day;O.Select(k,O.others[0]);O.others.Remove(old);Refresh();
            },true))));
        Menu(opts);
    }
    void Capture(Uniform u,bool battle){
        var worn=P.apparel.WornApparel.Cast<Thing>().ToList();
        if(battle){
            if(P.equipment.Primary!=null)worn.Add(P.equipment.Primary);
            worn.AddRange(P.inventory.innerContainer.Where(t=>Armory.Weapon(t)&&(k.ranged.Matches(t)||k.melee.Matches(t))));
        }
        worn.RemoveAll(t=>O.Borrowed(Id(t)));
        if(worn.Any(t=>t.stackCount!=1||Armory.DB.Owner(t) is Kit owner&&owner!=k)){Armory.Reject(L.Taken);return;}
        u.roleLoans.Clear();
        u.items=worn.Where(t=>!Carriers.IsPack(t.def)).Select(t=>Slot.For(t,true)).ToList();
        var pack=Carriers.Worn(P);
        var slot=pack==null?new Slot():Slot.For(pack,true);
        if(battle)k.battle=slot;else k.daily=slot;
        u.primary=battle&&!O.Borrowed(Id(P.equipment.Primary))?Id(P.equipment.Primary):null;u.saved=true;Refresh();
    }
    void Layers(Uniform u){
        var list=new List<FloatMenuOption>();
        foreach(var layer in DefDatabase<ApparelLayerDef>.AllDefsListForReading.OrderBy(l=>l.drawOrder)){
            string key=layer.defName;
            bool on=u.preserved.Contains(key);
            list.Add(new FloatMenuOption((on?"[+] ":"[ ] ")+(layer.label.NullOrEmpty()?key:layer.LabelCap.ToString()),()=>{
                if(on)u.preserved.Remove(key);else u.preserved.Add(key);
                Refresh();
            }));
        }
        Menu(list);
    }
    void Pick(Uniform u,bool battle){
        var list=new List<FloatMenuOption>();
        foreach(var t in things.Values.OrderBy(t=>t.LabelCap.ToString())){
            if(O.Borrowed(Id(t))||t.stackCount!=1||u.Contains(Id(t))||Armory.DB.Owner(t) is Kit owner && owner!=k)continue;
            if(t.ParentHolder is PersonalStore held && O.Bound(P,battle)!=held)continue;
            var where=t.Spawned?t.Position.ToString():t.ParentHolder is PersonalStore?Text("Store"):Text("Self");
            list.Add(new FloatMenuOption(t.LabelCap+"  "+where+"  "+t.HitPoints+"/"+t.MaxHitPoints,()=>{
                if(Carriers.IsPack(t.def)){
                    if(battle)k.battle=Slot.For(t,true);else k.daily=Slot.For(t,true);
                }else{
                    u.items.Add(Slot.For(t,true));
                    if(Armory.Weapon(t))u.primary??=Id(t);
                }
                u.saved=true;Refresh();
            }));
        }
        if(list.Count==0){Armory.Reject(Text("None"));return;}
        Menu(list);
    }
    void Column(float x,float w,int index,float bottom){
        bool battle=index==1;
        bool restore=!battle&&O.before!=null;
        var u=battle?O.combat:restore?O.before:O.day;
        var pack=battle?k.battle:restore?new Slot():k.daily;
        var r=new Rect(x,82,w,bottom-82);
        Widgets.DrawBoxSolid(r,new Color(.08f,.115f,.14f,.9f));
        Widgets.DrawBoxSolid(new Rect(x,82,w,3),battle?new Color(.96f,.59f,.2f):new Color(.23f,.77f,.82f));
        x+=10;w-=20;
        bool enabled=GUI.enabled;
        GUI.enabled=enabled&&!OutfitOrders.Busy(P);
        if(!battle&&!restore){
            Label(new Rect(x,92,w-120,27),Text("Day")+"   /   "+NameOf(u));
            if(Btn(x+w-114,88,114,"Profiles"))Profiles();
        }else Label(new Rect(x,92,w,27),restore?Text("Original"):Text("Battle")+(O.battleOn?"    • "+Text("Active"):""));
        if(restore){
            if(Btn(x,121,w,"Forget"))Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(Text("ForgetTip"),()=>{
                OutfitOrders.Cancel(k);O.ForgetReturn();O.managed=false;Refresh();
            },true));
            GUI.enabled=false;
        }else{
        if(Btn(x,121,w*.44f,"Capture"))Capture(u,battle);
        if(Btn(x+w*.45f,121,w*.25f,"Add"))Pick(u,battle);
        if(Btn(x+w*.71f,121,w*.29f,"Reset")){
            u.items.Clear();u.preserved.Clear();u.roleLoans.Clear();u.keep=false;u.primary=null;u.saved=false;
            if(battle)k.battle=new Slot();else k.daily=new Slot();Refresh();
        }
        bool before=u.keep;
        Widgets.CheckboxLabeled(new Rect(x,158,w-116,25),Text("Keep"),ref u.keep);
        if(Widgets.ButtonText(new Rect(x+w-110,156,110,29),Text("Layer")+" "+u.preserved.Count))Layers(u);
        if(before!=u.keep)Refresh();
        }
        if(restore)Label(new Rect(x,158,w,27),Text("OriginInfo"));
        var slots=u.items.ToList();
        if(battle)slots.AddRange(O.loans.Select(l=>l.item));
        if(!pack.Empty)slots.Insert(0,pack);
        var view=new Rect(x,191,w,bottom-267);
        Widgets.BeginScrollView(view,ref scroll[index],new Rect(0,0,w-18,Math.Max(32,slots.Count*39)));
        try{
            if(slots.Count==0)Label(new Rect(0,2,w-20,28),Text(u.saved?"Blank":"Unsaved"));
            float y=0;
            foreach(var s in slots){
                things.TryGetValue(s.id??"",out var t);
                Widgets.DrawHighlightIfMouseover(new Rect(0,y,w-18,37));
                if(t!=null)Widgets.ThingIcon(new Rect(0,y,34,34),t);
                bool loan=O.loans.Any(l=>l.item==s);
                string desc=t==null?Text("Missing")+s.label:t.LabelCap+"   "+t.HitPoints+"/"+t.MaxHitPoints;
                Label(new Rect(38,y+5,w-183,28),loan?C2.T("Loan")+" · "+desc:desc);
                if(!loan&&Armory.Weapon(t)&&Btn(w-139,y+2,78,u.primary==s.id?"Primary":"SetMain")){u.primary=s.id;Refresh();}
                if(!loan&&Widgets.ButtonText(new Rect(w-56,y+2,35,30),"×")){
                    if(s==pack){if(battle)k.battle=new Slot();else k.daily=new Slot();}
                    else u.items.Remove(s);
                    if(u.primary==s.id)u.primary=null;
                    Refresh();
                }
                y+=39;
            }
        }finally{Widgets.EndScrollView();GUI.enabled=enabled;}
        var z=plans[index];
        Label(new Rect(x,bottom-66,w,25),z.capacity>0?$"{z.mass:0.0} / {z.capacity:0.0} kg    ·    {z.ticks/60f:0.0} s   "+Text("AtDesk"):"—");
        var color=GUI.color;
        GUI.color=z.error==null?new Color(.55f,.9f,.8f):new Color(1,.7f,.4f);
        Label(new Rect(x,bottom-37,w,25),z.error??(Text("Ready")+"   +"+z.incoming.Count+"   −"+z.outgoing.Count));
        GUI.color=color;
    }
    void Issue(OutfitOrder order){
        var error=OutfitOrders.Start(k,order);
        if(error==null)Close();else{Armory.Reject(error);Refresh();}
    }
    public override void DoWindowContents(Rect r){
        if(!Armory.Eligible(P)||!P.Spawned||P.apparel==null||P.inventory==null){Close();return;}
        float w=r.width,h=r.height;
        if(fromPost?.Online==true&&fromPost.Map==P.Map&&Widgets.ButtonText(new Rect(w-190,0,150,28),"‹  "+C1.T("Overview"))){
            Close();Find.WindowStack.Add(new HallWindow(fromPost,false));return;
        }
        Label(new Rect(0,0,w-(fromPost==null?40:202),28),"RS    /    "+Text("Title")+"    ·    "+P.LabelShortCap);
        Cabinet(0,(w-12)/2,false);
        Cabinet((w+12)/2,(w-12)/2,true);
        Column(0,(w-12)/2,0,h-100);
        Column((w+12)/2,(w-12)/2,1,h-100);
        bool auto=O.auto;
        Widgets.CheckboxLabeled(new Rect(0,h-88,w*.43f,26),Text("Auto"),ref O.auto);
        if(auto!=O.auto){O.safeSince=-1;O.returnPending=O.auto&&O.battleOn;}
        Label(new Rect(w*.44f,h-87,w*.33f,26),Text(OutfitOrders.Busy(P)?"Busy":O.returnPending?"Pending":O.managed?"Manual":"Vanilla"));
        if(Btn(w*.78f,h-92,w*.22f,"Release")){
            OutfitOrders.Cancel(k);O.managed=false;Close();
        }
        float b=(w-32)/5;
        if(Btn(0,h-42,b,O.Returning?"Restore":"WearDay"))Issue(OutfitOrder.Daily);
        if(Btn(b+8,h-42,b,"Mobilize"))Issue(OutfitOrder.Mobilize);
        if(Btn(2*b+16,h-42,b,"Standby"))Issue(OutfitOrder.Standby);
        if(Btn(3*b+24,h-42,b,"Cancel")){OutfitOrders.Cancel(k);Close();}
        if(Btn(4*b+32,h-42,b,"Emergency")){OutfitOrders.Draft(k);Close();}
    }
}

sealed class ProfileName:Window {
    string value;
    readonly Func<string,bool> save;
    public ProfileName(string initial,Func<string,bool> accept){
        value=initial;save=accept;forcePause=true;doCloseX=true;closeOnClickedOutside=true;
    }
    public override Vector2 InitialSize=>new Vector2(400,160);
    public override void DoWindowContents(Rect r){
        Widgets.Label(new Rect(0,0,r.width-25,28),A4.Text("Name"));
        value=Widgets.TextField(new Rect(0,33,r.width,31),value,24);
        if(Widgets.ButtonText(new Rect(0,82,r.width,33),A4.Text("Save"))){
            string s=value.Trim();
            if(s.Length>0&&!s.Contains("<")&&!s.Contains(">")&&save(s))Close();
            else Armory.Reject(A4.Text("NameError"));
        }
    }
}
