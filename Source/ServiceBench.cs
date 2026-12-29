using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ReadyShift;

public sealed class ServiceBench:Building {
    static readonly Dictionary<string,Material> layers=new();
    public static Vector2 Frame(int index)=>new((index%4)*.25f,(3-index/4)*.25f);
    internal static void Layer(string name,Vector3 loc,Vector2 size,float angle=0,int frame=-1){
        string key=name+frame;
        if(!layers.TryGetValue(key,out var mat)){
            mat=MaterialPool.MatFrom(Service.Path+name,ShaderDatabase.TransparentPostLight);
            if(frame>=0){
                mat=new Material(mat);
                mat.mainTextureScale=new Vector2(.25f,.25f);
                mat.mainTextureOffset=Frame(frame);
            }
            layers.Add(key,mat);
        }
        Graphics.DrawMesh(MeshPool.plane10,Matrix4x4.TRS(loc,Quaternion.AngleAxis(angle,Vector3.up),new Vector3(size.x,1,size.y)),mat,0);
    }
    protected override void DrawAt(Vector3 loc,bool flip=false){
        if(!Spawned||Rotation!=Rot4.North){base.DrawAt(loc,flip);return;}
        var p=InteractionCell.InBounds(Map)?InteractionCell.GetFirstPawn(Map):null;
        if(!Service.Active(p?.CurJob)||p.CurJob.targetA.Thing!=this){base.DrawAt(loc,flip);return;}
        var kind=def.defName.Substring(3);
        var size=def.graphicData.drawSize;
        int now=Find.TickManager.TicksGame;
        float phase=.5f+.5f*Mathf.Sin(now*.09f);
        void Draw(string part,float x=0,float y=0,int frame=-1){
            loc.y+=.003f;
            Layer(kind+part,loc+new Vector3(x/256,0,-y/256),size,0,frame);
        }
        Draw("Base");Draw("Lamp");
        if(kind=="GunBench"){Draw("Vise",9*phase);Draw("Brush",40*Mathf.Sin(now*.12f),42*phase);}
        if(kind=="MeleeBench"){
            var offset=new Vector3((111-256)/256f,0,(128-145)/256f);
            float angle=now%60*6;
            Layer(kind+"Hub",loc+offset-Quaternion.AngleAxis(angle,Vector3.up)*offset+Vector3.up*.002f,size,angle);
        }
        Draw("FX",frame:now*4/15%16);
        if(kind=="Repair"){Draw("Left",21*phase);Draw("Right",-21*phase);}
        Comps_PostDraw();
    }
}

public sealed class ReturnRack:Building_Storage {
    protected override void DrawAt(Vector3 loc,bool flip=false){
        base.DrawAt(loc,flip);
        if(!Spawned||Rotation!=Rot4.North)return;
        foreach(var t in GetSlotGroup().HeldThings){
            bool left=t.Position.x==this.OccupiedRect().minX;
            bool ready=t.HitPoints>=Service.Goal(t.MaxHitPoints)||Armory.DB.Until(t)>Find.TickManager.TicksGame;
            ServiceBench.Layer((ready?"Ready":"Waiting")+(left?"L":"R"),loc+Vector3.up*.025f,new Vector2(2,1));
        }
    }
}
