namespace CadDustLab;

// A troop is paid for once. A squad slot and its command history can outlive
// several different troops. The local commander is never part of this budget.
public enum Troop { Line,Guard,Medic,Engineer,Marksman,Heavy,Prism }
internal static class Army
{
    internal static int EquipmentCost(string weapon)=>weapon switch
    {
        "phase"=>280,"salvo"=>330,"orion"=>195,"cyclone"=>160,"comet"=>145,"moss" or "aurora"=>120,
        "awp"=>115,"m249"=>90,"kite"=>60,"scout"=>55,_=>0
    };
    // Include the secondary loadout in the same one-time infantry order.
    internal static int ReserveCost(Troop kind,int mask)=>kind==Troop.Heavy?EquipmentCost("salvo"):
        kind==Troop.Guard&&Tech.Has(mask,4)?65:0;
    internal static int Charges(Troop kind,int mask)=>kind switch
    {
        Troop.Line=>Tech.Has(mask,4)?2:1,Troop.Guard=>1,_=>0
    };
    internal static int ChargeFee(Troop kind,int mask)=>Charges(kind,mask)*25;
    internal static int Cost(Troop kind,int mask=0)=>EquipmentCost(Kit(kind,mask,0))+ReserveCost(kind,mask)+ChargeFee(kind,mask)+(kind switch
    {
        Troop.Guard=>100,Troop.Medic=>110,Troop.Engineer=>120,Troop.Marksman=>155,
        Troop.Heavy=>230,Troop.Prism=>170,_=>80
    });
    internal static int Weight(Troop kind)=>kind switch
    {
        Troop.Heavy=>3,Troop.Line or Troop.Guard=>1,_=>2
    };
    internal static int Requires(Troop kind)=>kind switch
    {
        Troop.Marksman=>4,Troop.Heavy=>1,_=>-1
    };
    internal static string Name(Troop kind,bool east,UiLanguage lang)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        return kind switch
        {
            Troop.Medic=>east?L("Механик","Mechanic"):L("Медик","Medic"),
            Troop.Engineer=>L("Инженер","Engineer"),
            Troop.Guard=>L("Защитник","Guard"),
            Troop.Marksman=>L("Снайпер","Sniper"),
            Troop.Heavy=>east?L("Перехватчик","Interceptor"):L("Гвардеец","Vanguard"),
            Troop.Prism=>L("Призма","Prism"),
            _=>east?L("Стрелок","Rifle unit"):L("Морпех","Marine")
        };
    }
    internal static string Kit(Troop kind,int mask,int rank)=>kind switch
    {
        Troop.Guard=>rank>1?"aug":"ump45",
        Troop.Medic=>"vesper",
        Troop.Engineer=>rank>0?"xm1014":"m3",
        Troop.Marksman=>Tech.Has(mask,5)?"orion":"scout",
        Troop.Heavy=>"cyclone",
        Troop.Prism=>"knife",
        _=>Tech.Has(mask,4)?"kite":rank>0?"aug":"galil"
    };
    internal static bool Open(Troop kind,bool east,int mask)=>
        (kind!=Troop.Prism||east)&&(Requires(kind)<0||Tech.Has(mask,Requires(kind)));
}
public sealed partial class Combat
{
    private static Troop Deployed(Bot b)=>b.Role switch
    {
        3=>Troop.Engineer,2=>Troop.Medic,1=>Troop.Guard,
        _=>b.IsCt&&b.ScoutFrame?Troop.Prism:b.Commission
    };
    private static void FitTroop(Bot member,Troop kind,int mask=0)
    {
        member.CrewKit=false;
        member.Role=kind switch{Troop.Engineer=>3,Troop.Medic=>2,Troop.Guard=>1,_=>0};
        member.ScoutFrame=kind==Troop.Prism;
        member.Commission=kind;
        SupplyExplosives(member,kind,mask);
        member.HasTube=false;
        member.Tubes=kind==Troop.Heavy?Kits["salvo"].Magazine:0;
        member.HasArc=kind==Troop.Guard&&Army.ReserveCost(kind,mask)>0;
        member.Drawn=Counter.Primary;member.NextArc=0;
        member.Rank=member.Wallet=0;
        member.RequisitionAt=0;
    }
    private bool InStrength(Bot b)=>b.Alive||b.Pilot||HelpWindow(b)>0;
    private int InfantryUse(Base team)
    {
        bool east=team.HQ==BaseFor(true).HQ;int score=0;
        foreach(var b in Bots)if(b.IsCt==east&&InStrength(b))score+=Army.Weight(Deployed(b));
        return score;
    }
    private int InfantryCap(Base team)
    {
        int slots=BattleSize.StartSlots(BotCount);
        int extra=Manpower(team);
        return slots+5+5*(slots/10)+Math.Max(2*Tech.Recruits(team.Mask),(extra*3+1)/2);
    }
    private int FallenCount(bool east)
    {
        int n=0;
        foreach(var b in Bots)if(b.IsCt==east&&b.DeadAt>=0&&!InStrength(b))n++;
        return n;
    }

    private Troop Replacement(Base team,Bot b)
    {
        if(b.Template!=0)
            return b.Template switch{1=>Troop.Marksman,2=>Troop.Heavy,_=>Troop.Line};
        int medic=0,engineer=0,guard=0,sniper=0,heavy=0,prism=0;
        int other=0;
        foreach(var peer in Bots)
        {
            if(peer.IsCt!=b.IsCt||peer==b||!InStrength(peer))continue;
            other++;
            if(Deployed(peer)!=Troop.Marksman&&Kits[peer.WeaponId].Shape=="sniper")sniper++;
            switch(Deployed(peer))
            {
                case Troop.Medic:medic++;break;
                case Troop.Engineer:engineer++;break;
                case Troop.Guard:guard++;break;
                case Troop.Marksman:sniper++;break;
                case Troop.Heavy:heavy++;break;
                case Troop.Prism:prism++;break;
            }
        }
        int teams=1+other/10;
        if((other>0||team.HQ.Expansion!=null)&&engineer<teams&&team.HQ.Engineers)return Troop.Engineer;
        if(other>=2&&medic<teams)return Troop.Medic;
        if(guard<teams&&team.AlertUntil>Time)return Troop.Guard;
        if(other>=2&&heavy<teams&&Army.Open(Troop.Heavy,b.IsCt,team.Mask))return Troop.Heavy;
        if(sniper<MarksmanSlots(other+1,false)&&Army.Open(Troop.Marksman,b.IsCt,team.Mask))return Troop.Marksman;
        if(other>=3&&b.IsCt&&prism<teams)return Troop.Prism;
        if(other>=3&&guard<teams)return Troop.Guard;
        return Troop.Line;
    }
    // Only autonomous purchases count here. A commander's explicit template
    // remains an order, even when it takes the team over its usual doctrine.
    internal static int MarksmanSlots(int count,bool planted)=>planted?Math.Max(1,count/9):count/12;
    private bool WantsPrecision(Bot actor)
    {
        if(!Demolition&&(actor.Template==1||Deployed(actor)==Troop.Marksman))return true;
        int others=0,precision=0;
        foreach(var b in Bots)
        {
            if(b==actor||b.IsCt!=actor.IsCt||b==seat)continue;
            others++;
            if(b.Alive&&Kits[b.WeaponId].Shape=="sniper")precision++;
        }
        // Even a small squad may salvage one precision rifle.
        return precision<Math.Max(1,MarksmanSlots(others+1,Demolition));
    }
    private bool PurchaseReplacement(Bot b)
    {
        if(b.Alive||b.Pilot||b.DeadAt<0||HelpWindow(b)>0||Time-b.DeadAt<b.WaveDelay)return false;
        if(b==seat)return true;
        var team=BaseFor(b.IsCt);
        bool ordered=team.HQ.Training.Count>0;
        if(!ordered&&!team.HQ.ReplaceLosses)return false;
        Troop kind=ordered?team.HQ.Training[0]:Replacement(team,b);
        int room=InfantryCap(team)-InfantryUse(team);
        bool Affordable(Troop t)=>room>=Army.Weight(t)&&Army.Open(t,b.IsCt,team.Mask)&&
            (Allied(team)?TeamCredits:enemyCredits)>=Army.Cost(t,team.Mask)&&
            (ordered||WithinLimits(team,Purchase.Infantry,Army.Cost(t,team.Mask)));
        // A manual order waits for its own cost. The AI can fall back to
        // a cheaper line soldier when it cannot afford another specialist.
        if(!Affordable(kind))
        {
            if(ordered||!Affordable(Troop.Line))return false;
            kind=Troop.Line;
        }
        if(!Pay(team,Purchase.Infantry,Army.Cost(kind,team.Mask),item:(int)kind,automatic:!ordered))return false;
        if(ordered)team.HQ.Training.RemoveAt(0);
        FitTroop(b,kind,team.Mask);
        return true;
    }
    private void RefillSlot(Bot b)
    {
        var team=BaseFor(b.IsCt);
        if(HelpWindow(b)>0)return;
        if(b.Tasks.Count!=0||b.Priority!=null||b.Path.Count!=0||rallyUnits.Contains(b.Id)||assaultGroup.Contains(b.Id))EndPersonalOrder(b);
        if(Time<b.RequisitionAt||b!=seat&&Time<team.HQ.ReplacementAt)return;
        b.RequisitionAt=Time+.66;
        if(!PurchaseReplacement(b))return;
        if(b!=seat)
        {
            int flags=Held(sectors,b.IsCt?-1:1);
            team.HQ.ReplacementAt=Time+(flags==0?2.5:Math.Max(.55,1.55-.25*flags));
        }
        b.Taken=false;
        ReturnToDuty(b);
    }
    private void Enlist(Troop kind)
    {
        var q=home.HQ.Training;
        string L(string a,string b)=>Language.Pick(a,b);
        if(!Army.Open(kind,Side<0,home.Mask))
        {
            if(Army.Requires(kind)>=0)
            {
                var text=L("Нужно исследование   /   ","Research required   /   ")+Tech.Topic(Army.Requires(kind),Side<0,Language);
                Show(text,text);
            }
            return;
        }
        if(q.Count>=3){Show("В очереди три бойца","Three troops already queued");return;}
        q.Add(kind);Cue(Sound.Order);
        string label=Army.Name(kind,Side<0,Language)+L("   /   Следующее пополнение","   /   Next replacement");
        Show(label,label);
    }
    private static void PauseRecruitment(Headquarters h)=>h.ReplaceLosses=!h.ReplaceLosses;
}
