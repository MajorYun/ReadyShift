using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
using HarmonyLib;
using UnityEngine;
namespace ReadyShift;

// Storage, filters, deterioration protection and hauling remain vanilla shelf mechanics.
public sealed class PublicRack:Building_Storage {
    readonly Dictionary<int,int> received=new();
    Material shell;
    Rot4 last;
    string Kind=>def.defName.Substring(3);
    public override void Notify_ReceivedThing(Thing t){
        base.Notify_ReceivedThing(t);
        if(Spawned)received[t.thingIDNumber]=Find.TickManager.TicksGame;
    }
    public override void Notify_LostThing(Thing t){
        received.Remove(t.thingIDNumber);
        base.Notify_LostThing(t);
    }
    public static bool Mounted(Thing t)=>t.def.category==ThingCategory.Item&&t.def.drawerType==DrawerType.MapMeshOnly&&
        t.Spawned&&t.GetSlotGroup()?.parent is PublicRack;
    protected override void DrawAt(Vector3 loc,bool flip=false){
        var group=GetSlotGroup();
        if(!Spawned||group==null){base.DrawAt(loc,flip);return;}
        bool side=Rotation.IsHorizontal;
        if(shell==null||last!=Rotation){
            last=Rotation;
            shell=MaterialPool.MatFrom(C2.Path+Kind+(side?"Side":Rotation==Rot4.North?"Front":"Back"),ShaderDatabase.Cutout);
        }
        float h=def.size.z,w=side?Mathf.Clamp(h*shell.mainTexture.width/shell.mainTexture.height,.24f,1):def.size.x;
        void Draw(Material m,float x,float z,float width,float height,float angle=0,bool mirror=false){
            var at=loc+new Vector3(x,0,z);
            Graphics.DrawMesh(mirror?MeshPool.plane10Flip:MeshPool.plane10,
                Matrix4x4.TRS(at,Quaternion.AngleAxis(angle,Vector3.up),new Vector3(width,1,height)),m,0);
        }
        Draw(shell,0,0,w,h,0,Rotation==Rot4.West);
        Comps_PostDraw();
        loc.y+=.022f;
        int count=group.HeldThingsCount;
        if(Rotation!=Rot4.North||Kind=="Crate"){
            if(count>0)Draw(HallArt.Amber,0,h*.28f,.14f,.04f);
            return;
        }
        var cells=group.CellsList;
        int slot=0;
        foreach(var t in group.HeldThings){
            if(!Mounted(t))continue;
            int i=def.building.maxItemsInCell==1?cells.IndexOf(t.Position):slot++;
            if(i<0)continue;
            float progress=received.TryGetValue(t.thingIDNumber,out int start)?Mathf.Clamp01((Find.TickManager.TicksGame-start)/24f):1;
            float lift=(1-progress)*(1-progress);
            bool gun=Kind=="Rack",blade=Kind=="Blades";
            int columns=gun?6:blade?3:2;
            float x=(i%columns-(columns-1)*.5f)*(gun?.414f:blade?.258f:w*.43f);
            float z=(Kind=="Station"?.39f-.78f*(i/columns):-.035f)-lift*.26f;
            float size=gun?1.15f:blade?.68f:.66f;
            var m=t.Graphic.MatSingleFor(t);
            if(m!=null)Draw(m,x,z,size,size,gun||blade?90+lift*12:0);
        }
    }
}
[HarmonyPatch(typeof(Thing),nameof(Thing.Print))]
static class RackPrint {
    static bool Prefix(Thing __instance)=>!PublicRack.Mounted(__instance);
}
