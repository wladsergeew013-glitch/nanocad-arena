namespace CadDustLab;

public readonly record struct CampusView(int Lab,int Works,Purchase? Construction,double Progress)
{
    public int Worker {get;init;}=default;
}
public readonly record struct Strength(int Men,int MenMax,int Ground,int GroundMax,int Air,int AirMax)
{
    public bool East {get;init;}=default;
    internal bool Fits(int model)=>(model is >=1 and <=4||model==Titan.Model(East))&&(model==3?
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
    public static int CampusSlot(bool east,bool lab)=>Sector.CampusStart+(east?2:0)+(lab?0:1);
    internal static List<ShelterWall> CampusBody(bool east,bool lab,int n)
    {
        int slot=CampusSlot(east,lab),side=east?-1:1;
        var pos=CampusPad(slot);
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
        return parts;
    }

    internal static bool LabSlot(int slot)=>(slot-Sector.CampusStart)%2==0;
    public static V CampusPad(int slot)
    {
        bool east=slot>=Sector.CampusStart+2;
        var p=LabSlot(slot)?new V(-4238,535,0):new V(-3548,910,0);
        return east?new V(1728-p.X,1344-p.Y,0):p;
    }
    internal static int CampusHull(bool lab,int tier)=>lab?400+tier*120:590+tier*160;
    // Weapons can strike roof vents, door frames and laboratory vanes.
    // These are not navigation obstacles for a soldier standing below them.
    // Query once per campus (the top plate) and keep the original wall slot.
    internal static double CampusContact(ShelterWall plate,V a,V b,int tier,out V normal)
    {
        double best=plate.Fraction(a,b,out var axis);
        normal=axis;
        bool lab=LabSlot(plate.Slot);
        if(plate.Low.Z!=(lab?79:103))return best;
        var p=CampusPad(plate.Slot);
        double x=plate.Side<0?-1:1;
        if(Math.Max(a.X,b.X)<p.X-107||Math.Min(a.X,b.X)>p.X+107||
           Math.Max(a.Y,b.Y)<p.Y-86||Math.Min(a.Y,b.Y)>p.Y+86)return best;
        void Hit(double dx,double dy,double z,double w,double d,double height)
        {
            V c=p+new V(x*dx,dy,z);
            var part=new ShelterWall(c-new V(w,d,0),c+new V(w,d,height),0);
            double f=part.Fraction(a,b,out var n);
            if(f<best){best=f;axis=n;}
        }
        if(lab)
        {
            double top=plate.High.Z;
            Hit(0,0,top-10,49,49,15);Hit(0,0,top+5,32,32,12);
            for(int j=0;j<tier;j++)Hit(0,0,85+j*16,44,44,9);
            int count=plate.Side<0?3:4;
            for(int j=0;j<count;j++)
            {
                double angle=(j+.5)*Math.Tau/count;
                Hit(x*66*Math.Cos(angle),66*Math.Sin(angle),14,11,11,77);
            }
        }
        else
        {
            Hit(92,0,15,6,Math.Min(52,46+6*(tier-1)),76);
            for(int s=-1;s<=1;s+=2)
            {
                Hit(6,65*s,83,100,10,28);
                Hit(92,65*s,3,12,10,92);
                Hit(-54,30*s,125,16,16,33);
            }
            if(tier>=2)Hit(0,0,126,33,33,29);
        }
        normal=axis;
        return best;
    }
    internal static ShelterWall AssemblyHull(V p)=>new(p-new V(28,34,64),p+new V(28,34,16),0);

    // Capacity is paid in ground or flight slots. A superheavy needs the whole advanced bay.
    internal static int Seats(int model,bool east)=>model switch{Titan.Rampart or Titan.Colossus=>6,1 or 3=>2,2=>east?3:4,4=>east?4:3,_=>0};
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
        bool advanced=Tech.Has(group.Mask,8),logistics=Tech.Has(group.Mask,18);
        int max=(advanced?10:Tech.Has(group.Mask,7)?6:5)+(logistics?2:0);
        int airMax=(advanced?4:2)+(logistics?2:0);
        bool east=group.HQ==BaseFor(true).HQ;
        // A live reserve brings exactly its own seats. Losing it removes
        // both those seats and their use. Paid capacity is unchanged.
        foreach(var line in group.HQ.Factories)
        {
            if(line.Active is not {} v)continue;
            if(v.Unit==3)airMax+=Seats(v.Unit,east);
            else max+=Seats(v.Unit,east);
        }
        return new(InfantryUse(group),InfantryCap(group),ground,max,air,airMax){East=east};
    }
    internal static string ProductionBlock(CampusView campus,Strength cap,int model,UiLanguage lang)
    {
        if(campus.Works==0)return lang.Pick("Нужен завод   /   M → J","Factory required   /   M → J");
        if((model==3||Titan.Is(model))&&campus.Works<2)return lang.Pick("Нужен завод II   /   M → J","Factory II required   /   M → J");
        return cap.Fits(model)?"":model==3?lang.Pick("Лимит авиации","Air limit reached"):lang.Pick("Лимит техники","Ground limit reached");
    }
    private string FactoryBlock(Base group,int model,UiLanguage lang)=>
        Titan.Is(model)&&(model!=Titan.Model(Allied(group)?Side<0:Side>0)||group.Vehicles.Any(v=>v.Unit==model))?
            lang.Pick("Сверхтяжёлая машина уже в строю","Superheavy already deployed"):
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
        h.Expansion=kind;h.Built=h.DispatchAt=0;h.Builder=0;h.Touch=-1;
        h.Duration=(lab?12:16)+4*(n-1);
        DispatchCampus(team);
        if(!staff){string name=WorkSpecs.Title(kind,0,n,Language,false);string note=L("Заказано   ","Ordered   ")+name;Show(note,note);Cue(Sound.Order);}
        return true;
    }
    // The foundation owns both the paid order and progress. A new worker can
    // take over after a retreat, casualty or reassignment without another debit.
    private void DispatchCampus(Base team)
    {
        var h=team.HQ;
        if(h.Expansion is not {} kind||h.Builder!=0||Time<h.DispatchAt||Time-h.Touch<.12)return;
        h.DispatchAt=Time+1;
        bool east=h==BaseFor(true).HQ;
        int slot=CampusSlot(east,kind==Purchase.Lab);
        var pad=CampusPad(slot);
        if(Time<damagedUntil[slot])return;
        Bot? nearest=null;
        foreach(var b in Bots)
        {
            if(b.IsCt!=east||!b.Alive||b.Role!=3||b.Id==builder||b==seat||b.Priority!=null||
               b.Project is {Directed:true}||b.WorkTime>0||EnRoute(b)||b.FallingBack||Posted(b)||b.HitUntil>Time)continue;
            if(nearest==null||Across(b.Eye,pad)<Across(nearest.Eye,pad))nearest=b;
        }
        if(nearest==null||NewSite(nearest,kind,slot,true) is not {} site)return;
        StopWork(nearest,"отозван к штабу");
        h.Builder=nearest.Id;
        StartJob(nearest,site);
    }
    private bool HelpCampus(bool use,double dt)
    {
        var h=home.HQ;
        if(h.Expansion is not {} kind||h.Builder!=0)return false;
        int slot=CampusSlot(Side<0,kind==Purchase.Lab);
        V site=CampusPad(slot)+SocketHeight;
        double range=Across(lastEye,site);
        bool lab=kind==Purchase.Lab;
        if(range>(lab?205:237)||Math.Abs(lastEye.Z-site.Z)>62)return false;
        string L(string a,string b)=>Language.Pick(a,b);
        string name=WorkSpecs.Title(kind,slot,(lab?h.Lab:h.Works)+1,Language,Side<0);
        if(classId!=2){hint=name+L("   /   8   Выбрать инженера","   /   8   Equip engineering tool");return true;}
        if(range<(lab?110:150)){hint=L("Выйдите за фундамент","Step off the foundation");return true;}
        if(Time<damagedUntil[slot]||damageUntil>Time)
        {hint=L("Монтаж приостановлен под огнём","Assembly paused under fire");return true;}
        V edge=site+(lastEye-site).Unit*(lab?97:127);
        if(scene.Trace(lastEye,edge)<.999)return false;
        hint=name+L("   /   Удерживайте E   ","   /   Hold E   ")+(int)(100*h.Built/h.Duration)+"%";
        if(use)BuildCampus(home,null,dt);
        return true;
    }
    private void BuildCampus(Base team,Bot? worker,double dt)
    {
        var h=team.HQ;
        if(h.Expansion is not {} kind||h.Builder!=(worker?.Id??0)||worker is {Alive:false})return;
        h.Touch=worker==null?Time:-1;
        if(h.Built==0&&dt>0)ClearRuins(CampusSlot(h==BaseFor(true).HQ,kind==Purchase.Lab),default);
        WorkSound(CampusPad(CampusSlot(h==BaseFor(true).HQ,kind==Purchase.Lab))+SocketHeight,h.Built,h.Built+dt,h.Duration);
        h.Built=Math.Min(h.Duration,h.Built+dt);
        if(h.Built<h.Duration)return;
        bool lab=kind==Purchase.Lab,east=h==BaseFor(true).HQ;
        int n=(lab?h.Lab:h.Works)+1,slot=CampusSlot(east,lab);
        var pos=CampusPad(slot);
        if(Time<damagedUntil[slot])return;
        // A wide, layered chassis leaves the rest of the rear lane open.
        // Replacement geometry only becomes visible once the footprint is free.
        var parts=CampusBody(east,lab,n);
        foreach(var part in parts)if(!FreeBuildSpace(part))return;
        var old=lab?h.Lab:h.Works;
        int missing=old==0?0:CampusHull(lab,old)-endurance[slot];
        endurance[slot]=CampusHull(lab,n)-Math.Max(0,missing);
        if(lab)h.Lab=n;else h.Works=n;
        scene.Shelters=scene.Shelters.Where(w=>w.Slot!=slot).Concat(parts).ToArray();
        shelterMask|=1<<slot;h.Expansion=null;h.Builder=0;
        StartFacility(slot,pos+SocketHeight,east,kind);
        ObserveBuild(east,kind,slot);
        if(worker!=null)FinishWork(worker,worker.Project!);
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
        if(team.HQ.Expansion==(lab?Purchase.Lab:Purchase.Works))
        {
            if(Bots.FirstOrDefault(b=>b.Id==team.HQ.Builder) is {} engineer)StopWork(engineer,"площадка разрушена");
            team.HQ.Expansion=null;team.HQ.Builder=0;team.HQ.Built=0;
        }
        team.AlertUntil=Time+8;
        if(!Allied(team))return;
        if(!lab&&factoryVisit)CloseMenu();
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
