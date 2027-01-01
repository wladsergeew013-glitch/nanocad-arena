namespace CadDustLab;
public readonly record struct Sector(int Id,int Owner,double Lift,bool Contested)
{
    public int Capturing {get;init;}=default;
    public int Hull {get;init;}=default;
    public double Rebuild {get;init;}=default;
    public const double Radius=148;
    public int West {get;init;}=default;
    public int East {get;init;}=default;
    public bool Secure=>Owner!=0&&!Contested&&Capturing==0&&Owner*Lift>=.9999;
    public bool Attacked(int side)=>Contested||Capturing==-side;
    public string Numbers=>$"{West} : {East}";
    public V Center=>Location(Id);
    public string Name=>((char)('A'+Id)).ToString();
    public bool Contains(V p)=>Math.Abs(p.X-Center.X)<=Radius&&Math.Abs(p.Y-Center.Y)<=Radius;
    // Keep the original site numbers in recordings. Service posts occupy
    // seven new slots after the six generators, within the 32-bit mask.
    public const int Count=7,Control=4,GridStart=Count*2,StationStart=GridStart+6,CampusStart=StationStart+Count,Facilities=CampusStart+4;
    public static bool IsCampus(int slot)=>slot>=CampusStart&&slot<Facilities;
    public static bool IsGrid(int slot)=>slot>=GridStart&&slot<StationStart;
    public static int Slot(int id,int type)=>type==2?StationStart+id:type*Count+id;
    public const double MapScale=718.0/TacticalView.Width;
    public int IncomeValue(bool includeTower=true)=>(IncomePoint(Id)?225:150)+(includeTower&&Hull>0?40:0);
    public static bool IncomePoint(int id)=>id is 1 or 2 or 5 or 6;
    public static int SpawnSite(int key)=>key switch{1=>1,2=>2,3=>5,4=>6,_=>-1};
    public static int SpawnKey(int id)=>id switch{1=>1,2=>2,5=>3,6=>4,_=>-1};
    public static V Location(int id)=>id switch{
        0=>new(-2758,660,64.03),1=>new(1614,-1888,64.03),2=>new(410,3264,64.03),
        3=>new(4472,660,64.03),Control=>new(857,503,64.03),
        5=>new(-3668,-1515,64.03),6=>new(4944,3036,64.03),
        _=>throw new ArgumentOutOfRangeException(nameof(id))};
}
public sealed partial record CombatSnapshot
{
    public bool Snow {get;init;}
    public Sector[] Sectors {get;init;}=Array.Empty<Sector>();
}
public sealed partial class Combat
{
    private readonly Sector[] sectors=new Sector[Sector.Count];
    private void ResetSectors()
    {
        scene.TowerMask=0;
        for(int i=0;i<sectors.Length;i++)sectors[i]=new(i,0,0,false);
    }
    private void SectorTick(double dt,Player player)
    {
        TrackEscort();
        for(int i=0;i<sectors.Length;i++)
        {
            var s=sectors[i];
            int west=0,east=0;
            void Present(bool machine){if(machine)east++;else west++;}
            // Driver and chassis never vote. Bot.Alive excludes pilots and casualties.
            if(!Dead&&!Driving&&s.Contains(player.Eye))Present(Side<0);
            foreach(var b in Bots)if(b.Alive&&s.Contains(b.Eye))Present(b.IsCt);
            int side=Math.Sign(west-east),control=s.Owner;
            double lift=s.Lift;
            if(side!=0)
            {
                lift=Math.Clamp(lift+dt*side/5,-1,1);
                if(control==-side&&lift*side>=0)
                {
                    if(s.Hull>0){BreakTower(i,s.Hull);s=sectors[i];}
                    // Abandoned foundations cannot revive on a later recapture.
                    if(construction.Count!=0)
                        foreach(var kind in WorkSpecs.Items)
                            if(kind is Purchase.Bunker or Purchase.Cover or Purchase.Station or Purchase.Embrasure or Purchase.Flag or Purchase.Upgrade)
                                construction.Remove((control<0,kind,i));
                    control=0;
                }
                if(lift*side>=.9999)
                {
                    lift=side;
                    if(control!=side)
                    {
                        control=side;Cue(Sound.Zone);
                        foreach(var b in Bots)if(b.Alive&&(b.IsCt?-1:1)==side&&s.Contains(b.Eye))PayBot(b,225);
                        if(side==Side&&Driving)CreditEscort(s);
                        if(side==Side&&!Dead&&!Driving&&s.Contains(player.Eye)){Award(400);Train(50);CreditService(CareerRole.Assault,40);}
                    }
                }
            }
            if(i==mannedPort&&control!=Side)LeaveGunport();
            sectors[i]=s with{Owner=control,Lift=lift,West=west,East=east,
                Capturing=lift==side?0:side,Contested=west==east&&west!=0};
        }
        DistributeAssault();
    }
    internal static int Held(Sector[] flags,int side)
    {
        int count=0;
        foreach(var s in flags)if(s.Owner==side&&s.Secure)count++;
        return count;
    }
    internal static double ScienceRate(int mask,int count)=>(Tech.Has(mask,13)?1.5:1)+count*SciencePerSector;
    private double Wave(int side)=>10-Held(sectors,side)*WavePerSector;
    // HQ grants are independent of troop count and the four recruitment nodes.
    internal static int HeadquartersIncome(int bots,int mask)=>(bots<3?240:BaseInfluence)
        +(Tech.Has(mask,Tech.InfluenceI)?Tech.IncomeStep:0)
        +(Tech.Has(mask,Tech.InfluenceII)?Tech.IncomeStep:0);
    internal static int IncomeFor(Sector[] flags,int side,int bots,int mask)
    {
        int amount=HeadquartersIncome(bots,mask);
        foreach(var s in flags)if(s.Owner==side&&s.Secure)amount+=s.IncomeValue();
        return amount;
    }
    private int Income(int side)=>IncomeFor(sectors,side,BotCount,side==Side?home.Mask:rival.Mask);
}
