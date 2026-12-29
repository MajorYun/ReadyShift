using UnityEngine;
using Verse;
namespace ReadyShift;

public sealed class Options : ModSettings {
    public static int near=2, far=5, cooldown=90;
    public static bool normalWear=true, assignments=true, showGround=true;
    public override void ExposeData(){
        Scribe_Values.Look(ref near,"near",2);
        Scribe_Values.Look(ref far,"far",5);
        Scribe_Values.Look(ref cooldown,"cooldown",90);
        near=System.Math.Clamp(near,2,5);
        far=System.Math.Clamp(far,near+1,12);
        cooldown=System.Math.Clamp(cooldown,15,180);
        Scribe_Values.Look(ref normalWear,"normalWear",true);
        Scribe_Values.Look(ref assignments,"assignments",true);
        Scribe_Values.Look(ref showGround,"showGround",true);
    }
}
public sealed class PrivateMod : Mod {
    public PrivateMod(ModContentPack pack) : base(pack){GetSettings<Options>();}
    public override string SettingsCategory()=>"ReadyShift · A3";
    public override void DoSettingsWindowContents(Rect rect){
        var l=new Listing_Standard();
        l.Begin(rect);
        l.CheckboxLabeled("ReadyShift_OptWear".Translate(),ref Options.normalWear);
        l.CheckboxLabeled("ReadyShift_OptAssign".Translate(),ref Options.assignments);
        l.CheckboxLabeled("ReadyShift_OptGround".Translate(),ref Options.showGround);
        l.Gap();
        l.Label("ReadyShift_Near".Translate()+Options.near.ToString());
        Options.near=(int)System.Math.Round(l.Slider(Options.near,2,5));
        l.Label("ReadyShift_Far".Translate()+Options.far.ToString());
        Options.far=(int)System.Math.Round(l.Slider(System.Math.Max(Options.near+1,Options.far),Options.near+1,12));
        l.Label("ReadyShift_Cooldown".Translate()+(Options.cooldown/60f).ToString("0.00"));
        Options.cooldown=(int)System.Math.Round(l.Slider(Options.cooldown,15,180));
        l.End();
    }
}
