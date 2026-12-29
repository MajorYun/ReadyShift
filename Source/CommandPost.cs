using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld;

namespace ReadyShift;
static class C1 {
    internal static string T(string s)=>("RSC1_"+s).Translate().ToString();
    internal const string Path="ReadyShift/C1/";
}

// Links belong to the map, not the lifetime or power state of any one terminal.
public sealed partial class HallNetwork : MapComponent {
    List<Building> links=new();
    public HallNetwork(Map map):base(map){}
    public override void ExposeData(){
        ExposeTraining();
        ExposeCommand();
        Scribe_Collections.Look(ref roster,"rsMuster",LookMode.Deep);
        roster??=new();
        Scribe_Values.Look(ref rally,"rsRally",IntVec3.Invalid);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)roster.RemoveAll(r=>r?.pawn==null);
        Scribe_Collections.Look(ref links,"rsFacilities",LookMode.Reference);
        links??=new();
        if(Scribe.mode==LoadSaveMode.PostLoadInit)links.RemoveAll(b=>b==null);
    }
    public bool Local(Building b)=>b!=null&&b.Spawned&&b.Map==map&&b.Faction==Faction.OfPlayer;
    public bool Accepts(Building b)=>Local(b)&&(b is ServiceBench||b is DrillStation||b is PersonalStore||b is Building_WorkTable||b is Building_Storage);
    public bool Has(Building b)=>Accepts(b)&&links.Contains(b);
    public IEnumerable<Building> Active=>links.Where(Accepts);
    public bool Set(CommandPost post,Building b,bool add){
        if(!Local(post)||!post.Online||!Accepts(b))return false;
        links.RemoveAll(v=>v==null||v.Destroyed||v==b);
        if(add)links.Add(b);
        return true;
    }
    public bool Connected(CommandPost post, Building b){
        if(!Local(post)||!Accepts(b)||!post.UsableCell)return false;
        return map.reachability.CanReach(post.InteractionCell,b,b.def.hasInteractionCell?
            PathEndMode.InteractionCell:PathEndMode.Touch,TraverseMode.PassDoors,Danger.Some);
    }
}

public sealed class CommandPost : Building {
    Pawn assigned;
    public HallNetwork Network=>Map.GetComponent<HallNetwork>();
    public static bool CanOperate(bool powered,bool broken,bool switched)=>powered&&!broken&&switched;
    public bool Online=>Spawned && Faction==Faction.OfPlayer && CanOperate(this.TryGetComp<CompPowerTrader>()?.PowerOn==true,
        this.TryGetComp<CompBreakdownable>()?.BrokenDown==true,this.TryGetComp<CompFlickable>()?.SwitchIsOn!=false);
    public bool UsableCell=>Spawned && InteractionCell.InBounds(Map)&&InteractionCell.Standable(Map);
    public Pawn Assigned=>assigned!=null&&!assigned.Dead&&assigned.Faction==Faction.OfPlayer?assigned:null;
    public bool AtConsole=>Assigned!=null&&assigned.Map==Map&&assigned.Position==InteractionCell&&!assigned.Downed;
    public override void ExposeData(){
        base.ExposeData();Scribe_References.Look(ref assigned,"rsOperator");
    }
    public void Assign(Pawn p){
        if(!Online)return;
        if(p!=null){
            if(p.Map!=Map||!Armory.Eligible(p)||!UsableCell||!p.CanReach(this,PathEndMode.InteractionCell,Danger.Some)){
                Armory.Reject(C1.T("Blocked"));return;
            }
            foreach(var desk in Map.listerBuildings.allBuildingsColonist.OfType<CommandPost>())
                if(desk.assigned==p)desk.assigned=null;
        }
        assigned=p;
    }
    public string PowerState=>C1.T(Online?"Online":this.TryGetComp<CompBreakdownable>()?.BrokenDown==true?"Broken":"Offline");
    public string Seat=>C1.T("Operator")+"   "+(Assigned==null?C1.T("Nobody"):assigned.LabelShortCap+" · "+C1.T(AtConsole?"Present":"Away"));
    public override string GetInspectString(){
        var s=base.GetInspectString();
        if(!Spawned)return s;
        return (s+"\n"+PowerState+"   /   "+C1.T("Links")+" "+Network.Active.Count()+"\n"+Seat+
            (UsableCell?"":"\n"+C1.T("Blocked"))).Trim();
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var g in base.GetGizmos())yield return g;
        if(!Spawned||Faction!=Faction.OfPlayer)yield break;
        foreach(string page in new[]{"Overview","Muster","Depot","Train","Service","Link"}){
            if(page=="Service"){
                var service=new Command_Action{defaultLabel=Service.T(page),defaultDesc=Service.T("Help"),
                    icon=ContentFinder<Texture2D>.Get(Service.Path+page),
                    action=()=>{if(Online)Find.WindowStack.Add(new ServiceWindow(this));}};
                if(!Online)service.Disable(PowerState);
                yield return service;
                continue;
            }
            if(page=="Train"){
                var train=new Command_Action{defaultLabel=C3.T(page),defaultDesc=C3.T("Tip"),
                    icon=ContentFinder<Texture2D>.Get(C3.Path+page),
                    action=()=>{if(Online)Find.WindowStack.Add(new TrainingWindow(this));}};
                if(!Online)train.Disable(PowerState);
                yield return train;
                continue;
            }
            if(page=="Muster"||page=="Depot"){
                var button=new Command_Action{defaultLabel=C2.T(page),defaultDesc=C2.T(page+"Tip"),
                    icon=ContentFinder<Texture2D>.Get(C2.Path+page),
                    action=()=>{if(Online)Find.WindowStack.Add(new DispatchWindow(this,page=="Muster"));}};
                if(!Online)button.Disable(PowerState);
                yield return button;
                continue;
            }
            var command=new Command_Action{defaultLabel=C1.T(page),defaultDesc=C1.T(page+"Tip"),
                icon=ContentFinder<Texture2D>.Get(C1.Path+page),
                action=()=>{if(Online)Find.WindowStack.Add(new HallWindow(this,page=="Link"));}};
            if(!Online)command.Disable(PowerState);
            yield return command;
        }
    }
    public override void DrawExtraSelectionOverlays(){
        base.DrawExtraSelectionOverlays();
        if(Online)foreach(var order in Network.roster){
            if(order.stage==RallyStage.March||order.stage==RallyStage.Changing)
                GenDraw.DrawCircleOutline(order.cell.ToVector3Shifted(),.43f,SimpleColor.Cyan);
        }
        if(Online)foreach(var b in Network.Active)
            GenDraw.DrawLineBetween(DrawPos,b.DrawPos,SimpleColor.Cyan,.045f);
    }
    protected override void DrawAt(Vector3 loc,bool flip=false){
        base.DrawAt(loc,flip);
        if(!Online)return;
        // Local axes follow the operator. Contours fit inside the central glass.
        float phase=Find.TickManager.TicksGame%180/180f;
        var q=Quaternion.AngleAxis(Rotation.AsAngle,Vector3.up);
        loc.y+=.045f;
        Vector3 At(float x,float z)=>loc+q*new Vector3(x,.014f,z);
        Graphics.DrawMesh(MeshPool.plane10,Matrix4x4.TRS(loc,q,new Vector3(4.22f,1,4.22f)),HallArt.Map,0);
        void Bar(float x,float z,float w,float h,Material m){
            Graphics.DrawMesh(MeshPool.plane10,Matrix4x4.TRS(At(x,z),q,new Vector3(w,1,h)),m,0);
        }
        Bar(0,phase*2.62f-1.31f,2.67f,.023f,HallArt.Light);
        for(int i=-1;i<=1;i++){
            float pulse=.5f+.5f*Mathf.Sin((phase*2+i)*Mathf.PI*2);
            Bar(i*.69f,-1.97f,.25f+.09f*pulse,.042f,HallArt.Light);
            Bar(i*.69f,-2.04f,.11f+.14f*(1-pulse),.022f,HallArt.Light);
        }
        for(int i=0;i<4;i++){
            float x=(i%2==0?-1:1)*1.72f,z=(i<2?-1:1)*1.72f;
            float d=.085f+.05f*Mathf.Sin(phase*Mathf.PI*2);
            Bar(x,z,d,d,HallArt.Light);
        }
        Bar(0,1.85f,.61f,.045f,AtConsole?HallArt.Light:HallArt.Amber);
        int alert=Network.HighestAlert;
        for(int i=0;i<alert;i++)Bar(-.36f+.18f*i,1.66f,.125f,.036f+.012f*i,alert>=4?HallArt.Amber:HallArt.Light);
        if(Network.roster.Count>0){
            int lights=8*Network.Arrived/Network.roster.Count;
            for(int i=0;i<8;i++)Bar(-.84f+i*.24f,1.56f,.17f,.045f,i<lights?HallArt.Light:HallArt.Amber);
        }
        int shown=0;
        foreach(var p in Map.mapPawns.FreeColonistsSpawned){
            if(!p.Drafted&&!p.Downed)continue;
            Bar((p.Position.x/(float)Map.Size.x-.5f)*2.48f,(p.Position.z/(float)Map.Size.z-.5f)*2.48f,
                .065f,.065f,p.Downed?HallArt.Amber:HallArt.Light);
            if(++shown==24)break;
        }
    }
}
[StaticConstructorOnStartup]
static class HallArt {
    public static readonly Dictionary<string,Texture2D> Status=new[]{"Ready","Busy","Reserved","Missing","Unreachable"}
        .ToDictionary(key=>key,key=>ContentFinder<Texture2D>.Get(C1.Path+key,false));
    public static readonly Material Map=MaterialPool.MatFrom(C1.Path+"Holo",ShaderDatabase.TransparentPostLight);
    public static readonly Material Light=MaterialPool.MatFrom(BaseContent.WhiteTex,ShaderDatabase.TransparentPostLight,new Color(.27f,.98f,1f,.94f));
    public static readonly Material Amber=MaterialPool.MatFrom(BaseContent.WhiteTex,ShaderDatabase.TransparentPostLight,new Color(1f,.63f,.21f,.95f));
}
