using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using Verse;
using Verse.AI;
namespace ReadyShift;
public sealed partial class ArmoryWindow {
    readonly List<Apparel> packs=new();
    static string T(string key)=>("ReadyShift_"+key).Translate().ToString();
    static string Kg(float x)=>x.ToString("0.##")+" kg";
    void RefreshPacks(){
        packs.Clear();
        var worn=Carriers.Worn(pawn);
        if(worn!=null)packs.Add(worn);
        if(pawn.Map!=null)packs.AddRange(pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel)
            .OfType<Apparel>().Where(a=>Carriers.IsPack(a.def) && a.Spawned && !a.Position.Fogged(a.Map))
            .OrderBy(a=>a.Position.DistanceToSquared(pawn.Position)));
    }
    void Recipes(float w,float h){
        Widgets.LabelEllipses(new Rect(0,42,w,28),T("Guide"));
        TooltipHandler.TipRegion(new Rect(0,42,w,28),T("Guide"));
        var area=new Rect(0,76,w,h-82);
        float width=w-18;
        Widgets.BeginScrollView(area,ref scroll,new Rect(0,0,width,5*97));
        try{
            for(int i=0;i<Carriers.Names.Length;i++){
                var def=DefDatabase<ThingDef>.GetNamed(Carriers.Names[i]);
                var bonus=Carriers.Bonus(def);
                var recipe=def.recipeMaker;
                var req=recipe.researchPrerequisites.NullOrEmpty()?T("None"):string.Join(" + ",recipe.researchPrerequisites.Select(x=>x.LabelCap.ToString()));
                var station=string.Join(" / ",recipe.recipeUsers.Select(x=>x.LabelCap.ToString()));
                var cost=string.Join("    ",def.costList.Select(c=>c.thingDef.LabelCap+" ×"+c.count));
                float y=i*97;
                var row=new Rect(0,y,width,94);
                if(i%2==0)Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.DefIcon(new Rect(3,y+12,66,66),def);
                Widgets.InfoCardButton(width-30,y+4,def);
                float total=bonus.CapacityFor(pawn.BodySize);
                string line=def.LabelCap+"    "+T("Mass")+" "+Kg(bonus.mass)+"    "+T("Net")+" +"+Kg(Math.Max(0,total-bonus.mass));
                Widgets.LabelEllipses(new Rect(76,y+1,width-115,24),line);
                Widgets.LabelEllipses(new Rect(76,y+24,width-80,24),T("Research")+"   "+req);
                Widgets.LabelEllipses(new Rect(76,y+46,width-80,24),station+"    "+T("Craft")+" "+recipe.skillRequirements[0].minLevel);
                Widgets.LabelEllipses(new Rect(76,y+68,width-80,24),cost);
                TooltipHandler.TipRegion(new Rect(0,y,width-34,94),line+"\n"+req+"\n"+station+"\n"+cost+"\n\n"+def.description);
                if(Widgets.ButtonInvisible(new Rect(0,y,width-34,94)))Find.WindowStack.Add(new Dialog_InfoCard(def));
            }
        }finally{Widgets.EndScrollView();}
    }
    void PackList(float w,float h){
        Widgets.LabelEllipses(new Rect(0,44,w,29),T("Reserved"));
        TooltipHandler.TipRegion(new Rect(0,44,w,29),T("Reserved"));
        var area=new Rect(0,80,w,h-88);var view=new Rect(0,0,w-20,Math.Max(area.height,packs.Count*59));
        Widgets.BeginScrollView(area,ref scroll,view);
        try {
            if(packs.Count==0)Widgets.Label(new Rect(8,10,w-34,60),T("NoPack"));
            for(int i=Math.Max(0,(int)scroll.y/59);i<packs.Count && 59*i<scroll.y+area.height;i++){
                var t=packs[i];float y=59*i;float a=view.width;
                var owner=db.Owner(t);
                var row=new Rect(0,y,a,55);
                if(i%2==0)Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.ThingIcon(new Rect(5,y+2,51,51),t);
                Widgets.LabelEllipses(new Rect(65,y+5,a-382,24),t.LabelCap);
                var source=t.Wearer==pawn?T("Worn"):L.Floor;
                Widgets.LabelEllipses(new Rect(65,y+28,a-382,24),source+"   "+(owner?.pawn.LabelShortCap.ToString()??T("Free")));
                Widgets.InfoCardButton(a-305,y+16,t);
                if(owner!=null && owner!=kit)continue;
                if(Widgets.ButtonText(new Rect(a-268,y+10,124,35),T("AssignPack")))
                    Menu(new[]{0,1,2}.Select(role=>new FloatMenuOption(T(role==0?"Both":role==1?"Day":"Battle"),()=>Carriers.Assign(kit,t,role))));
                if(t.Spawned && Widgets.ButtonText(new Rect(a-136,y+10,130,35),T("WearNow")))WearFromList(t);
                if(t.Wearer==pawn && Widgets.ButtonText(new Rect(a-136,y+10,130,35),T("RemovePack")))RemoveFromList(t);
            }
        }finally{Widgets.EndScrollView();}
    }
    void RemoveFromList(Apparel item){
        if(item.def.destroyOnDrop || pawn.apparel.IsLocked(item) || pawn.outfits?.forcedHandler.IsForced(item)==true){
            Armory.Reject(T("Protected"));return;
        }
        var c=Carriers.Bonus(item.def);
        if(c==null){Armory.Reject(T("LegacyRemove"));return;}
        float after=MassUtility.Capacity(pawn)-c.CapacityFor(pawn.BodySize);
        float load=MassUtility.GearAndInventoryMass(pawn)-item.GetStatValue(StatDefOf.Mass);
        if(load>after){Armory.Reject(T("TooHeavy")+" "+Kg(load-after));return;}
        if(pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.RemoveApparel,item)))Close();
    }
    void WearFromList(Apparel item){
        if(!Armory.CanOrder(pawn,item) || Carriers.Claimed(pawn,item))return;
        var current=Carriers.Worn(pawn);
        var old=Carriers.Bonus(current?.def);
        var next=Carriers.Bonus(item.def);
        if(old!=null && next!=null){
            float delta=old.CapacityFor(pawn.BodySize)-next.CapacityFor(pawn.BodySize);
            float excess=MassUtility.GearAndInventoryMass(pawn)-MassUtility.Capacity(pawn)+delta+next.mass-old.mass;
            if(excess>0 && delta+next.mass-old.mass>0){Armory.Reject(T("TooHeavy")+" "+Kg(excess));return;}
        }
        var provider=new FloatMenuOptionProvider_Wear();
        var ctx=new FloatMenuContext(new List<Pawn>{pawn},item.DrawPos,pawn.Map);
        if(!provider.Applies(ctx) || !provider.TargetThingValid(item,ctx) ||
           !provider.GetOptionsFor(item,ctx).Any(o=>o!=null && !o.Disabled)){
            Armory.Reject(T("CantWear"));return;
        }
        Orders.Wear(pawn,item);Close();
    }
}
