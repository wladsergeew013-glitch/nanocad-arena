namespace CadDustLab;

public readonly record struct MetalYard(V Point,int Owner,double Lift,bool Disputed)
{
    public bool Locked {get;init;}=default;
    public int Hull {get;init;}=0;
    public double Changed {get;init;}=-10;
    public double Cooldown {get;init;}=0;
    public bool Waiting {get;init;}=false;
    public bool Wrecked=>Hull==0&&Changed>=0;
    public V Extractor=>Point+new V(64,0,-64.03);
    internal bool Valid=>double.IsFinite(Point.Length)&&Point.Length<16000&&Owner is >=-1 and <=1&&
        Lift is >=-1 and <=1&&Hull is >=0 and <=Combat.ExtractorHull&&double.IsFinite(Changed)&&
        Cooldown is >=0 and <=Combat.ExtractorDelay&&(Owner==0||Hull>0)&&(Hull==0||Cooldown==0&&!Waiting);
    internal ShelterWall Housing=>new(Extractor-new V(Combat.ExtractorRadius,Combat.ExtractorRadius,0),
        Extractor+new V(Combat.ExtractorRadius,Combat.ExtractorRadius,Combat.ExtractorHeight),0);
}
public readonly record struct ScrapHull(int Key,bool East,int Model,V Origin,V Point,double Course,double Age,int Value)
{
    internal ScrapPath[]? Paths {get;init;}=default;
}
public sealed partial record CombatSnapshot
{
    public int YardNumber {get;init;}
    public MetalYard[] Yards {get;init;}=Array.Empty<MetalYard>();
    public ScrapHull[] Wrecks {get;init;}=Array.Empty<ScrapHull>();
}
public sealed partial class Combat
{
    internal const int InitialMetal=160, MaxWrecks=16;
    internal const double SalvageLife=60, CoolHull=5, YardSeconds=4, YardRadius=104;
    private readonly MetalYard[] yards=new MetalYard[3];
    // Jobs use -1..-3 for yards, the original facility slot for a wall,
    // and a monotonically increasing key for each loss (never a fleet slot).
    private readonly List<ScrapHull> salvage=new(MaxWrecks);
    private int wreckKey;
    private void ResetSalvage()
    {
        salvage.Clear();wreckKey=Sector.Facilities;
        // Ground-level cells with space for the pad, its east-side machine
        // and a worker on the opposite side of the circle.
        bool snow=scene.Arena.Snow;
        yards[0]=new(snow?new V(224,1344,64.03):new V(176,1104,64.03),0,0,false);
        yards[1]=new(snow?new V(736,-512,64.03):new V(752,-496,64.03),0,0,false);
        yards[2]=new(snow?new V(2208,1856,64.03):new V(2192,1872,64.03),0,0,false);
        scene.UpdateExtractors(yards);
    }
    internal static int MetalIncome(MetalYard[] sites,int side)
    {
        int rate=BaseMetal; // A team pushed back to spawn can still build basic cover.
        foreach(var m in sites)if(m.Hull>0&&!m.Disputed&&m.Owner==side)rate+=YardYield;
        return rate;
    }
    // Holding a pad is passive. The operator can still interact with a
    // dropped weapon or a supply box while the meter is visible.
    private int YardNumberAt(V eye)
    {
        if(Progression&&CanFight)
            for(int i=0;i<yards.Length;i++)if(InYard(eye,yards[i]))return i+1;
        return 0;
    }
    private bool InYard(V eye,MetalYard yard)=>Math.Abs(eye.Z-yard.Point.Z)<62&&
        Across(eye,yard.Point)<=YardRadius&&scene.Trace(eye,yard.Point,out _,out _,ignoreExtractors:true)>.999;
    private void SalvageTick(double dt,Player player)
    {
        for(int i=salvage.Count-1;i>=0;i--)
        {
            var h=salvage[i];
            if(h.Age+dt>=SalvageLife)salvage.RemoveAt(i);
            else salvage[i]=h with{Age=h.Age+dt};
        }
        for(int i=0;i<yards.Length;i++)
        {
            var m=yards[i];int teams=0;
            bool Inside(V p)=>InYard(p,m);
            if(!Dead&&!Driving&&!landingPlayer&&Inside(player.Eye))teams=Side>0?1:2;
            foreach(var b in Bots)if(b.Alive&&!b.Pilot&&!b.Taken&&Inside(b.Eye))teams|=b.IsCt?2:1;
            int side=teams==1?1:teams==2?-1:0;
            int owner=m.Owner;
            double lift=m.Lift,active=dt-m.Cooldown;
            bool waiting=false,assemble=false;
            if(side!=0&&active>0)
            {
                lift=Math.Clamp(lift+active*side/YardSeconds,-1,1);
                if(owner!=side&&side*lift>=0)owner=0;
                if(lift*side>=.9999)
                {
                    if(m.Hull==0&&ExtractorOccupied(m,player))
                    {
                        // The neutral pad stays open. Do not earn metal or
                        // finish a worker's order until the body can appear.
                        lift=side*.999;waiting=true;
                    }
                    else {lift=side;owner=side;assemble=m.Hull==0;}
                }
            }
            if(owner!=m.Owner&&owner!=0)
            {
                if(owner==Side)Cue(Sound.Zone);
                if(reviewHost!=null)JournalEvent(UiLanguage.Russian.Faction(owner<0)+" · Площадка М"+(i+1)+" · +9 М / 5 с");
            }
            yards[i]=m with{Owner=owner,Lift=lift,Locked=teams==3,Disputed=teams==3||owner!=0&&side!=0&&side!=owner,
                Cooldown=Math.Max(0,-active),Waiting=waiting,Hull=assemble?ExtractorHull:m.Hull,Changed=assemble?Time:m.Changed};
            if(assemble)RefreshExtractor(i);
        }
    }

    private void RememberWreck(Base b)
    {
        if(!Progression)return;
        if(salvage.Count==MaxWrecks)salvage.RemoveAt(0);
        // Trace the drop once, even for an aircraft high above the map.
        var down=new V(0,0,Scene.GroundProbe);
        var hit=scene.Trace(b.Wreck,b.Wreck-down);
        V landing=b.Wreck-down*hit+SocketHeight;
        bool east=b.HQ==BaseFor(true).HQ;
        int metal=hit>=1?0:b.LostUnit switch{1=>24,3=>34,2 or 4=>Seats(b.LostUnit,east)==4?50:42,_=>0};
        var loss=new ScrapHull(wreckKey++,east,b.LostUnit,b.Wreck,landing,b.LostCourse,0,metal);
        salvage.Add(loss with{Paths=Fracture.Trace(scene,loss,b.Azimuth)});
    }
    private ScrapHull WreckByKey(int n)
    {
        foreach(var h in salvage)if(h.Key==n)return h;
        return default;
    }

    internal static int FacilityId(int slot)=>slot>=Sector.StationStart?slot-Sector.StationStart:slot%Sector.Count;
    private V RecoverySpot(int n)=>n<0?yards[-n-1].Point:n>=Sector.Facilities?WreckByKey(n).Point:
        Facility(FacilityId(n),n>=Sector.StationStart?2:n/Sector.Count)+SocketHeight;
    private bool CanSalvage(int n,int side)
    {
        if(n<0)
        {
            var site=yards[-1-n];
            return site.Owner!=side&&(!site.Disputed||site.Owner==-side);
        }
        if(n>=Sector.Facilities)
        {
            var h=WreckByKey(n);
            return h.Value>0&&h.Age>=CoolHull&&h.Age<SalvageLife;
        }
        if(Sector.IsCampus(n))return false;
        var zone=sectors[FacilityId(n)];
        return !Sector.IsGrid(n)&&zone.Owner==side&&!zone.Contested&&HasWall(n,-side);
    }
    private int SalvageYield(int n)
    {
        if(n<0)return 0;
        if(n>=Sector.Facilities)return WreckByKey(n).Value;
        // Never create resources by trading a flag back and forth. Only the
        // remaining hull yields metal and upgrades cannot be harvested twice.
        bool upgraded=(improved&(1<<n))!=0;
        bool wall=n>=Sector.Count;
        var kind=n>=Sector.StationStart?Purchase.Station:wall?Purchase.Cover:Purchase.Bunker;
        int full=kind==Purchase.Station?StationHull:wall?upgraded?PortHull:215:upgraded?690:520;
        int cost=WorkSpecs.Metal(kind)+(upgraded?WorkSpecs.Metal(wall?Purchase.Embrasure:Purchase.Upgrade):0);
        return (int)(cost*.60*Math.Min(endurance[n],full)/full);
    }
    private bool Recycle(Bot b,int n)
    {
        int side=b.IsCt?-1:1;
        if(n<0||!CanSalvage(n,side))return false;
        int amount=SalvageYield(n);
        if(n<Sector.Facilities)RemoveFacility(n,true);
        else if(salvage.RemoveAll(h=>h.Key==n)!=1)return false;
        var team=BaseFor(b.IsCt);
        team.HQ.Metal+=amount;
        EnterPayment(team,Purchase.Reclaim,0,0,0,b.Project?.Directed!=true,n,b.Id,amount);
        return true;
    }

    // Center clicks on a captured flag default to its nearest offline structure.
    // Zooming in allows selecting a specific wall, station or hull.
    private bool MarkedSalvage(out int slot)
    {
        double best=double.MaxValue;
        int pick=0;
        void Consider(int n,V p,double distance)
        {
            double d=Across(cursor,p);
            // A wreck lying on M1–M3 is a selectable job of its own.
            if(d<=distance&&(d<best||pick<0&&n>=Sector.Facilities&&d<=best+8)){best=d;pick=n;}
        }
        for(int i=0;i<yards.Length;i++)Consider(-1-i,yards[i].Point,150);
        foreach(var hull in salvage)
            if(hull.Value>0&&Intel(hull.Point,Side<0))Consider(hull.Key,hull.Point,150);
        foreach(var s in sectors)
        {
            if(s.Owner!=Side)continue;
            for(int j=0;j<3;j++)
            {
                int k=Sector.Slot(s.Id,j);
                if(HasWall(k,-Side))Consider(k,RecoverySpot(k),Across(cursor,s.Center)<105?335:116);
            }
        }
        slot=pick;return best<double.MaxValue;
    }

    private Work? SalvageJob(Bot b,int n,bool directed)
    {
        if(!CanSalvage(n,b.IsCt?-1:1))return null;
        V target=RecoverySpot(n);
        // A worker stops up to 65 units before the destination. Aim across
        // the pad so he never stops in the future extractor's footprint.
        if(n<0)return scene.TryGroundAt(target-new V(51,0,0),out var center)?new(Purchase.Reclaim,n,center,directed):null;
        bool bunker=n<Sector.Count;
        double radius=bunker?124:91;
        double start=Math.Atan2(b.Eye.Y-target.Y,b.Eye.X-target.X);
        for(int i=0;i<12;i++)
        {
            double angle=start+((i+1)/2)*(i%2==1?-1:1)*Math.PI/6;
            var dir=new V(Math.Cos(angle),Math.Sin(angle),0);
            if(!scene.TryGroundAt(target+dir*radius,out V floor)||Math.Abs(floor.Z-target.Z)>48)continue;
            if(!ToolReach(floor,n))continue;
            return new(Purchase.Reclaim,n,floor,directed);
        }
        return null;
    }
    private bool ToolReach(V p,int n)
    {
        var target=RecoverySpot(n);
        if((p-target).Length>(n>=0&&n<Sector.Count?152:116))return false;
        if(n<0)return InYard(p,yards[-1-n]);
        if(n>=Sector.Facilities)return scene.Trace(p,target)>.999;
        // The first solid on the tool ray must be the actual structure, not
        // a nearby building. Aim at the nearest part, including a low wall.
        foreach(var w in scene.Shelters)
        {
            if(w.Slot!=n)continue;
            V spot=(w.Low+w.High)*.5;
            if((p-spot).Length>128)continue;
            double fraction=w.Fraction(p,spot,out _);
            if(fraction<=scene.Trace(p,spot)+.001)return true;
        }
        return false;
    }
}
