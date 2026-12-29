using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
namespace ReadyShift;

public sealed partial class ArmoryWindow : Window {
    readonly Pawn pawn;
    readonly Armory db;
    readonly Kit kit;
    readonly List<Thing> all=new();
    Vector2 scroll;
    readonly bool gun;
    readonly int tab;
    string query="";
    public override Vector2 InitialSize=>new Vector2(716,514);
    public ArmoryWindow(Pawn p,int page){
        tab=page;gun=page==0;
        pawn=p; db=Armory.DB; kit=db.Get(p,true);
        doCloseX=true; forcePause=true; closeOnClickedOutside=true;
        Refresh();
    }
    void Refresh(){
        if(tab==2){RefreshPacks();return;}
        if(tab==3)return;
        all.Clear();
        if(Armory.Weapon(pawn.equipment.Primary))all.Add(pawn.equipment.Primary);
        if(pawn.inventory!=null)all.AddRange(pawn.inventory.innerContainer.Where(Armory.Weapon));
        if(Options.showGround && pawn.Map!=null)all.AddRange(pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon)
            .Where(t=>Armory.Weapon(t) && t.Spawned && !t.Position.Fogged(t.Map))
            .OrderBy(t=>t.Position.DistanceToSquared(pawn.Position)));
    }
    string Where(Thing t)=>t==pawn.equipment.Primary?L.Primary:pawn.inventory?.Contains(t)==true?L.Carried:L.Floor;
    void Menu(IEnumerable<FloatMenuOption> options)=>Find.WindowStack.Add(new FloatMenu(options.ToList()));
    void Filters(Slot s,float w){
        var bw=(w-16)/3;
        if(s.Empty || s.Exact){
            Widgets.LabelEllipses(new Rect(3,88,w-6,28),L.Help);TooltipHandler.TipRegion(new Rect(3,88,w-6,28),L.Help);return;
        }
        if(Widgets.ButtonText(new Rect(0,86,bw,32),L.Quality+(s.quality<0?L.Any:((QualityCategory)s.quality).GetLabel()+L.Above))){
            Menu(Enumerable.Range(-1,8).Select(q=>new FloatMenuOption(q<0?L.Any:((QualityCategory)q).GetLabel(),()=>s.quality=q)));
        }
        if(Widgets.ButtonText(new Rect(bw+8,86,bw,32),L.Durability+(s.hp==0?L.Any:s.hp+L.PercentAbove)))
            Menu(Enumerable.Range(0,11).Select(i=>new FloatMenuOption(i==0?L.Any:(i*10)+"%",()=>s.hp=i*10)));
        var stuff=s.material==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(s.material);
        if(Widgets.ButtonText(new Rect((bw+8)*2,86,bw,32),L.Stuff+(stuff?.label??s.material??L.Any))){
            var options=new List<FloatMenuOption>{new FloatMenuOption(L.Any,()=>s.material=null)};
            var d=DefDatabase<ThingDef>.GetNamedSilentFail(s.type);
            if(d?.MadeFromStuff==true)
                foreach(var mat in GenStuff.AllowedStuffsFor(d).OrderBy(m=>m.label))
                    options.Add(new FloatMenuOption(mat.LabelCap,()=>s.material=mat.defName));
            Menu(options);
        }
    }
    public override void DoWindowContents(Rect r){
        if(!Armory.Eligible(pawn) || !pawn.Spawned){Close();return;}
        float w=r.width;
        Text.Font=GameFont.Small;
        Text.Font=GameFont.Medium;
        Widgets.LabelEllipses(new Rect(0,0,w-40,38),(tab==3?T("Atlas"):tab==2?T("PackSlot"):gun?L.Gun:L.Blade)+"  -  "+pawn.LabelShortCap);
        Text.Font=GameFont.Small;
        if(tab==3){Recipes(w,r.height);return;}
        if(tab==2){PackList(w,r.height);return;}
        Widgets.Label(new Rect(0,48,70,27),L.Search);
        var next=Widgets.TextField(new Rect(73,44,w-179,32),query);
        if(Widgets.ButtonText(new Rect(w-96,44,96,32),L.Refresh))Refresh();
        if(next!=query){query=next;scroll=Vector2.zero;}
        var s=gun?kit.ranged:kit.melee;
        Filters(s,w);
        var outer=new Rect(0,126,w,r.height-136);
        var list=all.Where(t=>!t.Destroyed && t.def.IsRangedWeapon==gun &&
            (query.Length==0 || t.Label.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0 || t.def.defName.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
        var view=new Rect(0,0,w-20,Math.Max(outer.height,list.Count*46));
        Widgets.BeginScrollView(outer,ref scroll,view);
        try {
        if(list.Count==0)Widgets.Label(new Rect(6,10,w-30,32),L.NoResult);
        for(int i=Math.Max(0,(int)scroll.y/46);i<list.Count && i*46<scroll.y+outer.height;i++){
            var t=list[i];float y=i*46, width=view.width;
            var row=new Rect(0,y,width,44);
            var owner=db.Owner(t);
            if(s.Matches(t) && (owner==null || owner==kit))Widgets.DrawHighlightSelected(row);
            else if(i%2==0)Widgets.DrawLightHighlight(row);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.ThingIcon(new Rect(4,y+2,40,40),t);
            Widgets.LabelEllipses(new Rect(50,y+10,width-385,26),t.LabelCap);
            Widgets.LabelEllipses(new Rect(width-330,y+10,121,26),owner!=null && owner!=kit?owner.pawn.LabelShortCap.ToString():Where(t)+"  "+(t.HitPoints*100/Math.Max(1,t.MaxHitPoints))+"%");
            if((owner==null || owner==kit) && t.stackCount==1 && Widgets.ButtonText(new Rect(width-205,y+5,100,33),L.Exact))db.Assign(pawn,t,true);
            if(Widgets.ButtonText(new Rect(width-101,y+5,98,33),L.ByType))db.Assign(pawn,t,false);
        }
        } finally { Widgets.EndScrollView(); }
    }
}
