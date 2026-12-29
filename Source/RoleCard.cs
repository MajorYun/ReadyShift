using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using RimWorld;

namespace ReadyShift;

// Portable, deliberately free of pawn, map and item identities.
public sealed class RoleCard:IExposable {
    public Duty duty;
    public CombatMode mode;
    public bool keep;
    public int primary=-1;
    public string pack="";
    public List<string> gear=new(),layers=new();
    public static RoleCard Capture(Kit k){
        var u=k.outfits.combat;
        if(!u.saved||u.MissingRoleLoan(k.outfits.loans))return null;
        var card=new RoleCard{duty=k.duty,mode=k.mode,keep=u.keep,pack=k.battle.type??"",layers=u.preserved.ToList()};
        foreach(var s in u.items.Concat(k.outfits.loans.Where(l=>u.roleLoans.Contains(l.item.id)).Select(l=>l.item))){
            if(u.roleLoans.Contains(s.id)&&Carriers.IsPack(DefDatabase<ThingDef>.GetNamedSilentFail(s.type))){card.pack=s.type;continue;}
            if(s.id!=null&&s.id==u.primary)card.primary=card.gear.Count;
            card.gear.Add(s.type);
        }
        return card.Valid()?card:null;
    }
    static bool Name(string s)=>!string.IsNullOrEmpty(s)&&s.Length<=180&&s.All(c=>char.IsLetterOrDigit(c)||c is '_' or '.' or '-');
    public bool Valid()=>Enum.IsDefined(typeof(Duty),duty)&&Enum.IsDefined(typeof(CombatMode),mode)&&gear!=null&&layers!=null&&
        gear.Count<=48&&layers.Count<=24&&primary>=-1&&primary<gear.Count&&
        (gear.Count>0||!string.IsNullOrEmpty(pack))&&(string.IsNullOrEmpty(pack)||Name(pack))&&gear.All(Name)&&layers.All(Name);
    public string Encode()=>string.Join("|","RS6",duty.ToString(),mode.ToString(),keep?"1":"0",primary.ToString(),pack,
        string.Join(",",gear),string.Join(",",layers));
    public static RoleCard Decode(string text){
        if(string.IsNullOrWhiteSpace(text)||text.Length>16000)return null;
        var v=text.Trim().Split('|');
        if(v.Length!=8||v[0]!="RS6"||!Enum.TryParse(v[1],out Duty duty)||duty.ToString()!=v[1]||
           !Enum.TryParse(v[2],out CombatMode mode)||mode.ToString()!=v[2]||v[3] is not ("0" or "1")||!int.TryParse(v[4],out int i))return null;
        List<string> Parts(string field)=>field==""?new():field.Split(',').ToList();
        var card=new RoleCard{duty=duty,mode=mode,keep=v[3]=="1",primary=i,pack=v[5],gear=Parts(v[6]),layers=Parts(v[7])};
        return card.Valid()?card:null;
    }
    public void ExposeData(){
        var text=Scribe.mode==LoadSaveMode.Saving?Encode():null;
        Scribe_Values.Look(ref text,"rsCard");
        if(Scribe.mode==LoadSaveMode.LoadingVars&&Decode(text) is RoleCard card){
            duty=card.duty;mode=card.mode;keep=card.keep;primary=card.primary;pack=card.pack;gear=card.gear;layers=card.layers;
        }
    }
    public string Summary(){
        string Label(string s)=>DefDatabase<ThingDef>.GetNamedSilentFail(s)?.label??("["+s+"]");
        return C6.Title(duty.ToString())+" · "+C6.Title(mode.ToString())+" · "+
            string.Join(" / ",gear.Select((s,i)=>(i==primary?"★ ":"")+Label(s)).Concat(string.IsNullOrEmpty(pack)?Array.Empty<string>():new[]{Label(pack)}))+
            (keep?" · "+C6.Title("Keep"):"")+(layers.Count==0?"":" · "+string.Join(", ",layers.Select(s=>DefDatabase<ApparelLayerDef>.GetNamedSilentFail(s)?.label??("["+s+"]"))));
    }
}

public sealed class Allocation {
    public Kit member;
    public string error,detail;
    public Uniform uniform;
    public Slot pack=new();
    public CombatMode mode;
    public List<Loan> loans;
    public List<string> ids=new();
    public static bool Claim(HashSet<string> taken,IEnumerable<string> ids){
        var local=new HashSet<string>();
        foreach(var id in ids)if(string.IsNullOrEmpty(id)||taken.Contains(id)||!local.Add(id))return false;
        taken.UnionWith(local);return true;
    }
    internal void Commit(){
        var o=member.outfits;
        o.combat=uniform;o.loans=loans;member.battle=pack;member.mode=mode;member.disabled=false;
    }
    public static List<Allocation> Preview(CommandPost desk,Squad team){
        var map=desk.Map;
        var used=new HashSet<string>();
        var racks=desk.Network.Active.OfType<Building_Storage>().Where(r=>r is not ReturnRack)
            .SelectMany(r=>r.GetSlotGroup().HeldThings.Where(C2.Borrowable).Select(t=>(t,r))).OrderBy(v=>v.t.thingIDNumber).ToList();
        var result=new List<Allocation>();
        foreach(var k in Armory.DB.Members(team).OrderBy(k=>k.pawn.thingIDNumber)){
            var line=new Allocation{member=k};
            result.Add(line);
            line.error=C6.Blocked(k,map,desk.Network.roster.FirstOrDefault(r=>r.pawn==k.pawn),3);
            if(line.error!=null)continue;
            var card=Armory.DB.Card(k.duty);
            if(card==null){line.error=C6.Title("NoCard");continue;}
            line.error=line.Resolve(card,racks,used);
            if(line.error==null&&!Claim(used,line.ids))line.error=L.Taken;
        }
        return result;
    }
    string Resolve(RoleCard card,List<(Thing t,Building_Storage r)> racks,HashSet<string> used){
        var k=member;var p=k.pawn;var o=k.outfits;
        var locker=o.Bound(p);
        if(locker==null)return A4.Text("NeedLocker");
        if(o.loans.Any(l=>l.byRole&&(l.taken||l.Stock(p.Map)==null)))return C2.T("Occupied");
        foreach(var name in card.layers)if(DefDatabase<ApparelLayerDef>.GetNamedSilentFail(name)==null)return A4.Text("Missing")+name;
        uniform=new Uniform{saved=true,keep=card.keep,preserved=card.layers.ToList()};
        mode=card.mode;
        loans=o.loans.Where(l=>!l.byRole).ToList();
        var owned=ChangePlan.Carried(p).Concat(locker.stock).Where(C2.Borrowable).OrderByDescending(t=>o.combat.Contains(A4.Id(t))).ToList();
        var labels=new List<string>();
        bool Candidate(Thing t,string type){
            if(t.def.defName!=type||used.Contains(A4.Id(t))||ids.Contains(A4.Id(t))||
               Service.Worker(p.Map,t)!=null||Armory.DB.Owner(t) is Kit owner&&owner!=k)return false;
            if(t.Spawned&&(t.IsForbidden(p)||t.Position.Fogged(p.Map)||!p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some)))return false;
            if(t is Apparel a)return a.PawnCanWear(p,false)&&ApparelUtility.HasPartsToWear(p,a.def)&&EquipmentUtility.CanEquip(t,p);
            return EquipmentUtility.CanEquip(t,p)&&EquipmentUtility.QuestLodgerCanEquip(t,p)&&
                (p.equipment.Primary==t||EquipmentUtility.GetPersonaWeaponConfirmationText(t,p).NullOrEmpty()&&!EquipmentUtility.AlreadyBondedToWeapon(t,p));
        }
        var types=card.gear.ToList();
        if(!string.IsNullOrEmpty(card.pack))types.Add(card.pack);
        for(int i=0;i<types.Count;i++){
            string name=types[i];
            var def=DefDatabase<ThingDef>.GetNamedSilentFail(name);
            bool isPack=i==card.gear.Count;
            if(def==null)return A4.Text("Missing")+name;
            if(Carriers.IsPack(def)!=isPack||i==card.primary&&!def.IsWeapon)return L.Conflict+def.label;
            var t=owned.FirstOrDefault(t=>Candidate(t,name));
            Building_Storage rack=null;
            if(t==null)(t,rack)=racks.FirstOrDefault(v=>!v.r.IsForbidden(p)&&Candidate(v.t,name));
            if(t==null)return A4.Text("Missing")+def.label;
            var slot=Slot.For(t,true);
            ids.Add(slot.id);
            labels.Add(slot.label+(rack==null?"":" · "+rack.LabelCap));
            if(i==card.primary)uniform.primary=slot.id;
            if(rack!=null){
                uniform.roleLoans.Add(slot.id);
                if(!loans.Any(l=>l.item.id==slot.id))loans.Add(new Loan{item=slot,origin=A4.Id(rack),cell=t.Position,byRole=true});
            }else if(isPack)pack=slot;
            else uniform.items.Add(slot);
        }
        // Validate with exactly the same ownership, forced apparel and mass rules as the actual change.
        var old=o.combat;var bag=k.battle;var prior=o.loans;
        try{
            o.combat=uniform;k.battle=pack;o.loans=loans;
            var plan=ChangePlan.Make(k,true);
            if(plan.error!=null)return plan.error;
            detail=string.Join(" / ",labels)+"    "+plan.mass.ToString("0.0")+" / "+plan.capacity.ToString("0.0")+" kg";
        }finally{o.combat=old;k.battle=bag;o.loans=prior;}
        return null;
    }
}
