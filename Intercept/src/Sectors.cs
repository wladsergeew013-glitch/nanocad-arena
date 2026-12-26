namespace CadDustLab;
public readonly record struct Sector(int Id,int Owner,double Lift,bool Contested)
{
    public int Capturing {get;init;}=default;
    public int Hull {get;init;}=default;
    public double Rebuild {get;init;}=default;
    public const double Radius=148;
    public const int RelayHold=45;
    public double SecuredUntil {get;init;}=default;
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
        // Freeze the control owner for the tick. Both gates follow the same rule.
        int relay=sectors[Sector.Control].Owner;
        for(int i=0;i<sectors.Length;i++)
        {
            var s=sectors[i];int teams=0,advantage=0;
            void Present(bool east){teams|=east?2:1;advantage+=east?-1:1;}
            // Only dismounted infantry operate the relay. A vehicle remains
            // dangerous nearby, but its chassis and driver never add votes.
            if(!Dead&&!Driving&&s.Contains(player.Eye))Present(Side<0);
            foreach(var b in Bots)
                if(b.Alive&&s.Contains(b.Eye))Present(b.IsCt);
            // During a prolonged siege the gate can change hands under a
            // numerical advantage. It remains disputed for deployment and income.
            bool siege=Remaining>=720&&i is 0 or 3 or Sector.Control;
            int side=teams==1?1:teams==2?-1:siege&&Math.Abs(advantage)>=2?Math.Sign(advantage):0;
            int control=s.Owner;double lift=s.Lift;
            if(side!=0&&side!=control&&s.Hull<=0)
            {
                bool attacking=i==Strongholds.Gate(side>0);
                if(attacking&&relay!=side||i==Sector.Control&&Time<s.SecuredUntil)
                {
                    // A locked approach can still be contested. Never advance an
                    // unauthorised capture. Keep a completed breach until recapture.
                    sectors[i]=s with{Capturing=0,Contested=true};
                    continue;
                }
                double speed=siege&&attacking?(Remaining>=1200?2.5:1.75):1;
                lift=Math.Clamp(lift+dt*side*speed/5,-1,1);
                if(lift*side>=0)control=0;
                if(lift*side>=.9999)
                {
                    control=side;lift=side;Cue(Sound.Zone);
                    // One window for infantry to reach the gate before E can change hands.
                    if(i==Sector.Control)s=s with{SecuredUntil=Time+Sector.RelayHold};
                    foreach(var b in Bots)if(b.Alive&&(b.IsCt?-1:1)==side&&s.Contains(b.Eye))PayBot(b,225);
                    if(side==Side&&!Dead&&!Driving&&s.Contains(player.Eye)){Award(400);Train(50);}
                }
            }
            else if(side!=0&&side==control)lift=Math.Clamp(lift+dt*side/5,-1,1);
            sectors[i]=s with{Owner=control,Lift=lift,Capturing=control!=side&&s.Hull==0?side:0,Contested=teams==3||control!=0&&((teams&(control>0?2:1))!=0||Threat(s.Center,control<0,300))};
        }
    }
    internal static int Held(Sector[] flags,int side)
    {
        int count=0;
        foreach(var s in flags)if(s.Owner==side&&!s.Contested)count++;
        return count;
    }
    internal static double ScienceRate(int mask,int count)=>(Tech.Has(mask,13)?1.5:1)+count*.15;
    private double Wave(int side)=>10-Held(sectors,side)*.5;
    internal static int Revenue(Sector[] flags,int side)
    {
        int amount=240;
        foreach(var s in flags)if(s.Owner==side)amount+=(Sector.IncomePoint(s.Id)?180:120)+(s.Hull>0?40:0);
        return amount;
    }
    private int Income(int side)=>Revenue(sectors,side);
}
