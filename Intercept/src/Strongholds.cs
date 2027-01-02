namespace CadDustLab;

public static class Strongholds
{
    public static int Gate(bool east)=>east?3:0;
    public static bool Open(Sector[] sectors,bool east)=>sectors.Length>Gate(east)&&sectors[Gate(east)].Owner==(east?1:-1);
    public static int Objective(Sector[] sectors,bool east)=>Gate(!east);
    // Keep new arrivals behind their base. The initial scout is parked on the open apron.
    public static V Rear(bool east)=>Position(east)+new V(east?168:-168,0,64.03);
    public const int Integrity=3200;
    // Long matches still require a captured gate and a real hit on the base.
    public static int Pressure(double elapsed)=>elapsed>=1200?6:elapsed>=720?3:1;
    // The HQ sits behind the motor pool. Keep the vehicle exits and infantry
    // assault lanes tied to the front of the compound, not the rear building.
    private static V Forecourt(bool east)=>new(east?4916:-3188,672,0);
    public static V Position(bool east)=>Forecourt(east)+new V(east?288:-288,0,0);
    public static V Core(bool east)=>east?new(4518,379,0):new(-2790,965,0);
    internal const double CoreClearance=144;
    internal static bool Reserved(V site,double radius)
    {
        double r=CoreClearance+radius;
        static double Distance2(V d)=>d.X*d.X+d.Y*d.Y;
        return Distance2(site-Core(false))<r*r||Distance2(site-Core(true))<r*r;
    }
    internal static bool Reserved(ShelterWall piece)
    {
        static bool Near(ShelterWall w,V p)
        {
            double x=p.X-Math.Clamp(p.X,w.Low.X,w.High.X),y=p.Y-Math.Clamp(p.Y,w.Low.Y,w.High.Y);
            return x*x+y*y<CoreClearance*CoreClearance;
        }
        return Near(piece,Core(false))||Near(piece,Core(true));
    }
    internal static bool InCompound(V point,bool east)=>
        (point-Position(east)).Length<460||(point-Forecourt(east)).Length<460;
    public static V Bay(bool east)=>Forecourt(east)+new V(east?-6:6,east?207:-207,64.03);
    internal static double Scale(int unit)=>Titan.Is(unit)?2.22:unit==1?1.68:unit is 2 or 4?1.96:1.9;
    internal static double HullOffset(int unit)=>unit==3?62:26*Scale(unit)-64;
    // A separate apron keeps landings clear of the main vehicle exit.
    public static V FlightPad(bool east)=>Bay(east)+new V(east?-254:254,east?-652:652,0);
    public static V Approach(bool east)=>Forecourt(east)+new V(east?-245:245,0,64.03);
    // A pod can use the initial cursor, even when the defence tower is up.
    public static V DropAim(bool east)=>Approach(east)+new V(east?-138:138,-172,0);
    public static V Beacon(bool east)=>Core(east)+new V(0,0,125);
    public static V Defense(bool east)=>Core(east)+new V(0,0,east?136:213);

    // Mirror the solid plinth in the Port BSP and the upper structure in WorldArt.
    internal static double Intersect(V a,V b,bool east)
    {
        var p=a-Core(east);var d=b-a;
        double Box(double half,double floor,double top)
        {
            double near=0,far=1;
            bool Clip(double start,double dir,double min,double max)
            {
                if(Math.Abs(dir)<1e-8)return start>=min&&start<=max;
                double u=(min-start)/dir,v=(max-start)/dir;
                near=Math.Max(near,Math.Min(u,v));far=Math.Min(far,Math.Max(u,v));
                return near<=far;
            }
            return Clip(p.X,d.X,-half,half)&&Clip(p.Y,d.Y,-half,half)&&Clip(p.Z,d.Z,floor,top)?near:1;
        }
        return Math.Min(Box(62,0,72),Box(52,72,187));
    }
}

public sealed partial class Combat
{
    private void StrikeBase(bool east,double damage,bool personal)
    {
        if(Demolition||!CanFight||!Rounds)return;
        var b=BaseFor(east);
        if(b.Integrity<=0||damage<=0)return;
        // The campus alarm also fires for factories. Only a hit on this
        // particular shield or exposed core should bring up its life bar.
        b.HQ.CoreHitUntil=Time+3;
        if(!Strongholds.Open(sectors,east))
        {
            if(personal)Show(east?"Щит ядра    /    Захватите D":"Щит ядра    /    Захватите A",
                             east?"Core shield    /    Capture D":"Core shield    /    Capture A");
            return;
        }
        int amount=Math.Max(1,(int)Math.Round(damage*Strongholds.Pressure(Remaining)));
        // The gate is down. The local tower can share a hit with the base
        // but cannot become a second full shield on each rebuild.
        var absorbed=Math.Min(b.Tower,amount/2);
        b.Tower-=absorbed;
        if(absorbed>0&&b.Tower==0)
        {
            b.TowerTier=0;b.Rebuild=Time+16;
            Rubble(Strongholds.Core(east),StructureSite.Key(Purchase.Tower,0,east),Purchase.Tower,east);
        }
        b.Integrity=Math.Max(0,b.Integrity-(amount-absorbed));
        b.AlertUntil=Time+5;
        if(personal)Confirm(amount,false);
        if(b.Integrity==0)Cue(Sound.Pulse);
    }
    private bool AttackBase(Bot bot)
    {
        bool east=!bot.IsCt;
        if(!Strongholds.Open(sectors,east))return false;
        var target=Strongholds.Beacon(east);
        var delta=target-bot.Eye;
        if(delta.Length>Math.Min(490+(Strongholds.Pressure(Remaining)-1)*75,Discharge.Engage(Kits[bot.WeaponId]))||FireTrace(bot.Eye,target)<.999)return false;
        bot.Heading=Math.Atan2(delta.X,delta.Y);
        if(Time>=bot.NextShot)
        {
            bot.NextShot=Time+.5;
            StructureShot(bot,target);
            StrikeBase(east,19+BaseFor(bot.IsCt).Gear*2,false);
        }
        return true;
    }
    private void BuildDefense(bool local,int worker=0)
    {
        var b=local?home:rival;
        int cost=b.Tower==0?Orders.Price:800;
        if(b.Power<10||Time<b.Rebuild||b.TowerTier>=1+Math.Min(2,Tech.Level(b.Mask,0))||(local?TeamCredits:enemyCredits)<cost)
        {
            if(local)Show("Проверьте фонд, защиту и таймер башни","Check funds, defense and tower timer");
            return;
        }
        if(!Pay(b,Purchase.Tower,cost,10,worker:worker))return;
        b.Tower+=b.TowerTier==0?Orders.MaxHealth:170;
        b.TowerTier++;b.NextZap=Time+.5;
        if(local){Cue(Sound.Order);Show("Башня прикрывает базу","Base tower online");}
    }
    private void DefenseTick(bool east,Player player)
    {
        var b=BaseFor(east);
        if(b.Tower<=0){b.HQ.DischargeAt=0;return;}
        if(Time<b.NextZap)return;
        var origin=Strongholds.Defense(east);
        b.NextZap=Time+.35;
        double nearest=540;
        Bot? target=null;
        foreach(var unit in Bots)
        {
            if(!unit.Alive||unit.IsCt==east||!SpotBot(unit,origin))continue;
            double distance=(unit.Eye-origin).Length;
            if(distance>=nearest||FireTrace(origin,unit.Eye)<.999)continue;
            target=unit;nearest=distance;
        }
        bool you=!Dead&&SpotPlayer(origin)&&east!=(Side<0)&&(player.Eye-origin).Length<nearest&&FireTrace(origin,player.Eye)>.999;
        if(!you&&target==null){b.HQ.DischargeAt=0;return;}
        var dest=you?player.Eye:target!.Eye;
        b.Turn=Math.Atan2(dest.X-origin.X,dest.Y-origin.Y);
        if(east)
        {
            if(b.HQ.DischargeAt==0){b.HQ.DischargeAt=Time+.58;b.NextZap=b.HQ.DischargeAt;return;}
            b.HQ.DischargeAt=0;b.NextZap=Time+.47;
            TraceLight(origin,dest,0xCFFFFF,true,"vapor");
            var cross=(dest-origin).Unit.Cross(new V(0,0,1));
            V last=origin;
            for(int j=1;j<=6;j++)
            {
                V point=origin+(dest-origin)*(j/6.0);
                if(j<6)point+=cross*(Math.Sin(j*8+Time*19)*17)+new V(0,0,Math.Cos(j*5+Time*13)*11);
                TraceLight(last,point,0x56E7FF);
                if(j==2||j==4)TraceLight(point,point+(dest-origin)*.08+cross*(j==2?24:-24),0x6EABFF);
                last=point;
            }
        }
        else TraceLight(origin,dest,0xFF8A61,true);
        int cost=(6+b.TowerTier*2)*(east?3:1);
        if(you){HurtPlayer(cost,player,origin);if(Dead)Record(-1,0,east,"NODE");}
        else Damage(target!,cost,false,dest,item:"NODE",source:origin);
    }
}
