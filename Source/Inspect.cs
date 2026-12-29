using System;
using System.Linq;
using UnityEngine;
using RimWorld;
using Verse;
namespace ReadyShift;

public sealed class ITab_ReadyShift : ITab {
    Vector2 scroll;
    public ITab_ReadyShift(){
        size=new Vector2(460,450);
        labelKey="ReadyShift_Tab";
        tutorTag="RSArmory";
    }
    public override bool IsVisible => Armory.Eligible(SelPawn) && SelPawn.apparel!=null;
    static string T(string key)=>("ReadyShift_"+key).Translate().ToString();
    static string Kg(float v)=>v.ToString("0.##")+" kg";
    static void Line(Rect r,string text){
        Widgets.LabelEllipses(r,text);
        TooltipHandler.TipRegion(r,text);
    }
    static bool Button(float x,float y,float w,string text)=>Widgets.ButtonText(new Rect(x,y,w,28),text);
    static void Open(Pawn p,int page)=>Find.WindowStack.Add(new ArmoryWindow(p,page));
    static void Row(Pawn p,float w,ref float y,int page,string title,Slot slot,Thing item){
        var row=new Rect(0,y,w,34);
        Widgets.DrawHighlightIfMouseover(row);
        if(item!=null){
            Widgets.ThingIcon(new Rect(0,y,32,32),item);
            Widgets.InfoCardButton(w-155,y+5,item);
        }else{
            var def=slot?.type==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(slot.type);
            if(def!=null)Widgets.DefIcon(new Rect(0,y,32,32),def);
            else Widgets.Label(new Rect(10,y+5,20,26),"—");
        }
        Line(new Rect(36,y+5,69,25),title);
        string text=item?.LabelCap.ToString()??(slot==null || slot.Empty?L.Unset:slot.label);
        if(item==null && slot!=null && !slot.Empty && page!=2)text+=" ("+T("Absent")+")";
        Line(new Rect(106,y+5,w-263,25),text);
        if(Button(w-130,y+3,70,T("Choose")))Open(p,page);
        if(slot!=null && !slot.Empty && Button(w-56,y+3,56,L.Clear)){
            var k=Armory.DB.Get(p,true);
            if(page<2)k.Set(page==0,new Slot());
            else if(slot==k.daily)k.daily=new Slot();
            else k.battle=new Slot();
        }
        y+=35;
    }
    static Thing Match(Pawn p,Slot s){
        if(s.Empty)return null;
        if(s.Matches(p.equipment.Primary))return p.equipment.Primary;
        return p.inventory?.innerContainer.FirstOrDefault(t=>s.Matches(t) && !Armory.DB.Blocked(p,t,false));
    }
    protected override void FillTab(){
        var p=SelPawn;
        if(!Armory.Eligible(p))return;
        var db=Armory.DB;
        var k=db.Get(p,true);
        var outer=new Rect(0,20,size.x,size.y-20).ContractedBy(10);
        outer.height=Math.Min(outer.height,Math.Max(150,UI.screenHeight-255));
        float w=outer.width-18,y=0;
        var previous=Text.Font;
        var ink=GUI.color;
        Text.Font=GameFont.Small;
        Widgets.BeginScrollView(outer,ref scroll,new Rect(0,0,w,452));
        try{
            float load=MassUtility.GearAndInventoryMass(p),cap=MassUtility.Capacity(p);
            if(load>cap)GUI.color=Color.red;
            Widgets.Label(new Rect(0,y,w,25),"MassCarried".Translate(load.ToString("0.##"),cap.ToString("0.##")));
            GUI.color=ink;y+=25;
            Widgets.FillableBar(new Rect(0,y,w,10),cap<=0?0:Math.Min(1,load/cap));
            TooltipHandler.TipRegion(new Rect(0,y-25,w,36),(load>cap?T("Over"):T("Left"))+" "+Kg(Math.Abs(cap-load)));
            y+=15;
            if(Button(0,y,w,A4.Text("Title")))Find.WindowStack.Add(new LoadoutWindow(k));
            y+=34;
            Widgets.ListSeparator(ref y,w,T("WeaponSection"));
            Row(p,w,ref y,0,L.Ranged,k.ranged,Match(p,k.ranged));
            Row(p,w,ref y,1,L.Melee,k.melee,Match(p,k.melee));
            var held=p.equipment.Primary;
            Line(new Rect(0,y+5,w-146,25),L.Current+(held?.LabelCap.ToString()??L.Empty)+(k.ActiveLock?L.Locked:k.locked!=null?L.Detached:""));
            if(k.locked!=null){
                if(Button(w-140,y,140,L.Unlock))k.locked=null;
            }else if(Armory.Weapon(held) && Button(w-140,y,140,L.Lock)){
                if(db.Blocked(p,held,false))Armory.Reject(L.Claimed);
                else k.locked=held.GetUniqueLoadID();
            }
            y+=34;
            Widgets.ListSeparator(ref y,w,T("PackSlot"));
            var worn=Carriers.Worn(p);
            if(worn!=null){
                Widgets.ThingIcon(new Rect(0,y,32,32),worn);
                Widgets.InfoCardButton(w-164,y+5,worn);
            }
            Line(new Rect(36,y+5,w-205,24),worn?.LabelCap.ToString()??T("NotWorn"));
            if(Button(w-136,y+2,136,T("Atlas")))Open(p,3);
            y+=34;
            Row(p,w,ref y,2,T("Day"),k.daily,k.daily.Matches(worn)?worn:null);
            Row(p,w,ref y,2,T("Battle"),k.battle,k.battle.Matches(worn)?worn:null);
            Widgets.ListSeparator(ref y,w,T("CombatSection"));
            if(Button(0,y,175,T("Mode"+k.mode)))Find.WindowStack.Add(new FloatMenu(Enum.GetValues<CombatMode>()
                .Select(m=>new FloatMenuOption(T("Mode"+m),()=>{k.mode=m;k.disabled=false;k.nextCheck=0;})).ToList()));
            if(!p.Drafted && Button(w-164,y,164,T("Draft")))OutfitOrders.Draft(k);
            y+=33;
            var info=k.disabled?T("Error"):k.ActiveLock?L.Locked:!Policy.Automatic(k.mode)?T(k.mode+"Help"):
                !p.Drafted?T("Standby"):!p.drafter.FireAtWill?T("HoldFire"):T("Active");
            if(Policy.Automatic(k.mode))info+="   "+Policy.Near(k.mode,Options.near)+" / "+Policy.Far(k.mode,Options.near,Options.far);
            Line(new Rect(0,y,w,25),info);
        }finally{Widgets.EndScrollView();Text.Font=previous;GUI.color=ink;}
    }
}

