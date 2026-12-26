namespace CadDustLab;

public readonly record struct CampusView(int Lab,int Works,Purchase? Construction,double Progress);
public readonly record struct Strength(int Men,int MenMax,int Ground,int GroundMax,int Air,int AirMax)
{
    public bool East {get;init;}=default;
    internal bool Fits(int model)=>model is >=1 and <=4&&(model==3?
        Air+Combat.Seats(model,East)<=AirMax:Ground+Combat.Seats(model,East)<=GroundMax);
}
public sealed partial record CombatSnapshot
{
    public Strength Limits {get;init;}
    public Troop[] OrdersForHQ {get;init;}=Array.Empty<Troop>();
    public bool ReplaceLosses {get;init;}
    public int OpenPositions {get;init;}
}
public sealed partial class Combat
{
    internal const int OfficePage=10;
    internal static int CampusSlot(bool east,bool lab)=>Sector.CampusStart+(east?2:0)+(lab?0:1);
    internal static bool LabSlot(int slot)=>(slot-Sector.CampusStart)%2==0;
    internal static V CampusPad(int slot)
    {
        bool east=slot>=Sector.CampusStart+2;
        var p=LabSlot(slot)?new V(-4238,535,0):new V(-3548,910,0);
        return east?new V(1728-p.X,1344-p.Y,0):p;
    }
    internal static int CampusHull(bool lab,int tier)=>lab?400+tier*120:590+tier*160;
    // The Hive and the Bastion walk. The Monolith and the tank use tracks.
    internal static int Seats(int model,bool east)=>model switch{1 or 3=>2,2=>east?3:4,4=>east?4:3,_=>0};
    private int CountGround(Base group,bool air)
    {
        int count=0;
        foreach(var v in group.Vehicles)if((v.Unit==3)==air)count+=Seats(v.Unit,group.HQ==BaseFor(true).HQ);
        return count;
    }
    private Strength LimitsFor(Base group)
    {
        int ground=CountGround(group,false),air=CountGround(group,true);
        // Capacity belongs to the field force. Unlocks survive sabotage. The
        // factory controls new launches and can never despawn working units.
        int max=5+(Tech.Has(group.Mask,7)?1:0)+(Tech.Has(group.Mask,18)?1:0);
        return new(InfantryUse(group),InfantryCap(group),ground,max,air,2){East=group.HQ==BaseFor(true).HQ};
    }
    internal static string ProductionBlock(CampusView campus,Strength cap,int model,UiLanguage lang)
    {
        if(campus.Works==0)return lang.Pick("Нужен завод   /   M → J","Factory required   /   M → J");
        if(model==3&&campus.Works<2)return lang.Pick("Нужен завод II   /   M → J","Factory II required   /   M → J");
        return cap.Fits(model)?"":model==3?lang.Pick("Лимит авиации","Air limit reached"):lang.Pick("Лимит техники","Ground limit reached");
    }
    private string FactoryBlock(Base group,int model,UiLanguage lang)=>
        ProductionBlock(new(group.HQ.Lab,group.HQ.Works,null,0),LimitsFor(group),model,lang);

    private bool OrderCampus(Base team,Purchase kind,bool staff)
    {
        var h=team.HQ;
        bool lab=kind==Purchase.Lab;
        int n=(lab?h.Lab:h.Works)+1;
        string L(string a,string b)=>Language.Pick(a,b);
        bool Reject(string label){if(!staff)Show(label,label);return false;}
        if(!Progression||!CanFight)return Reject(L("Дождитесь начала боя","Wait for deployment"));
        if(h.Expansion!=null)return Reject(L("Строители заняты","Construction in progress"));
        if(n>(lab?3:2))return Reject(L("Достигнут максимум","Maximum level"));
        int k=CampusSlot(h==BaseFor(true).HQ,lab);
        if(damagedUntil[k]>Time)return Reject(L("Под огнём или идёт расчистка","Under fire or clearing debris"));
        var price=WorkSpecs.Price(kind,n);
        if(!Pay(team,kind,price.Cash,price.Energy,item:n,automatic:staff))
            return Reject(L("Проверьте ресурсы и резервы","Check resources and reserves"));
        h.Expansion=kind;h.BuildStart=Time;h.BuildEnd=Time+4+2*n;
        if(!staff){string name=WorkSpecs.Title(kind,0,n,Language,false);string note=L("Начато   ","Building   ")+name;Show(note,note);Cue(Sound.Order);}
        return true;
    }
    private void BuildCampus(Base team)
    {
        var h=team.HQ;
        if(h.Expansion is not {} kind||Time<h.BuildEnd)return;
        bool lab=kind==Purchase.Lab,east=h==BaseFor(true).HQ;
        int n=(lab?h.Lab:h.Works)+1,slot=CampusSlot(east,lab),side=east?-1:1;
        var pos=CampusPad(slot);
        if(Time<damagedUntil[slot])return;
        // A wide, layered chassis leaves the rest of the rear lane open.
        // Replacement geometry only becomes visible once the footprint is free.
        var parts=new List<ShelterWall>(4);
        void Plate(int z,int width,int depth,int height,int tint)
        {
            parts.Add(new(pos+new V(-width,-depth,z),pos+new V(width,depth,z+height),tint){Side=side,Slot=slot});
        }
        int tone=east?0x50EBD0:0xFF8A49;
        if(lab)
        {
            Plate(0,68,66,21,0x293F50);Plate(21,51,51,50,0x456479);
            Plate(71,55,55,8,tone);Plate(79,35,35,38+14*n,0x203649);
        }
        else
        {
            Plate(0,98,79,16,0x253848);Plate(16,87,72,76,east?0x2F5966:0x3D5976);
            Plate(92,93,76,11,tone);Plate(103,82,61,23,0x253848);
        }
        foreach(var part in parts)if(!FreeBuildSpace(part))return;
        var old=lab?h.Lab:h.Works;
        int missing=old==0?0:CampusHull(lab,old)-endurance[slot];
        endurance[slot]=CampusHull(lab,n)-Math.Max(0,missing);
        if(lab)h.Lab=n;else h.Works=n;
        scene.Shelters=scene.Shelters.Where(w=>w.Slot!=slot).Concat(parts).ToArray();
        shelterMask|=1<<slot;h.Expansion=null;
        if(Allied(team))
        {
            var name=WorkSpecs.Title(kind,0,n,Language,east);
            Show(name+"   /   Готово",name+"   /   Ready");Cue(Sound.Buy);
        }
    }
    private void DisableCampus(int slot)
    {
        var team=BaseFor(slot>=Sector.CampusStart+2);
        bool lab=LabSlot(slot);
        if(lab)team.HQ.Lab=0;else team.HQ.Works=0;
        if(team.HQ.Expansion==(lab?Purchase.Lab:Purchase.Works))team.HQ.Expansion=null;
        team.AlertUntil=Time+8;
        if(!Allied(team))return;
        if(lab)Show("Лаборатория разрушена   /   Наука остановлена","Laboratory lost   /   Research paused");
        else Show("Завод разрушен   /   Выпуск остановлен","Factory lost   /   Production stopped");
        Cue(Sound.Hurt);
    }
    private bool PlanCampus(Base b,int topic,int wanted)
    {
        var h=b.HQ;
        if(h.Expansion!=null)return false;
        if(h.Lab==0&&h.Funds.Permits(Purchase.Study)&&OrderCampus(b,Purchase.Lab,true))return true;
        if(h.Works==0&&h.Funds.Permits(Purchase.Vehicle)&&OrderCampus(b,Purchase.Works,true))return true;
        if(topic>=0&&Tech.LabTier(topic)>h.Lab&&h.Funds.Permits(Purchase.Study)&&OrderCampus(b,Purchase.Lab,true))return true;
        if(h.Works==1&&(wanted==3||b.Research>=3)&&h.Funds.Permits(Purchase.Vehicle))
            return OrderCampus(b,Purchase.Works,true);
        return false;
    }
}
