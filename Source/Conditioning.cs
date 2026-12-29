using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ReadyShift;
public enum Course { Aim, Fist, Lift, Rest }

public sealed class Conditioning:IExposable {
    public const int Hour=2500,Day=60000;
    public float hours;
    public int today,streak,lastDay=-1;
    public int dayStart=int.MinValue;
    public void ExposeData(){
        Scribe_Values.Look(ref hours,"fitnessHours");
        Scribe_Values.Look(ref today,"activeTicks");
        Scribe_Values.Look(ref streak,"immunitySteps");
        Scribe_Values.Look(ref lastDay,"lastAward",-1);
        Scribe_Values.Look(ref dayStart,"dayStart",int.MinValue);
    }
    public float Capacity(float baseline)=>baseline<=0||hours<=0?0:Math.Min(baseline*.12f,4f*hours/(hours+30f));
    public int Steps(int now)=>lastDay<0?0:Math.Max(0,streak-Math.Max(0,(now-lastDay)/Day-1));
    public static float Weighted(int ticks)=>Math.Min(ticks,2*Hour)+.25f*Math.Min(2*Hour,Math.Max(0,ticks-2*Hour));
    public int Done(int localStart)=>dayStart==localStart?today:0;
    public float Apply(Course course,int ticks,int now){
        if(ticks<=0||course==Course.Rest)return 0;
        int start=now/Day*Day;
        if(start!=dayStart){today=0;dayStart=start;}
        var old=today;
        today+=ticks;
        float credit=Weighted(today)-Weighted(old);
        hours+=credit/Hour*(course==Course.Lift?1f:course==Course.Fist ? .7f:.25f);
        if(old<Hour&&today>=Hour&&(lastDay<0||start>lastDay)){
            streak=Math.Min(5,Steps(start)+1);
            lastDay=start;
        }
        return credit;
    }
    public static float Multiplier(float change,bool sick,int steps)=>change>0&&sick?change*(1+Math.Min(5,Math.Max(0,steps))*.01f):change;
}
[HarmonyPatch(typeof(ImmunityRecord),"ImmunityChangePerTick")]
static class FitnessImmunity {
    static void Postfix(Pawn __0,bool __1,ref float __result){
        if(!__1||__result<=0||__0?.Faction!=Faction.OfPlayer)return;
        var record=Armory.DB?.Get(__0)?.training;
        if(record!=null)__result=Conditioning.Multiplier(__result,true,record.Steps(Find.TickManager.TicksGame));
    }
}
