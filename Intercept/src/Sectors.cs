namespace CadDustLab;
public readonly record struct Sector(int Id,int Owner,double Lift,bool Contested)
{
    public int Capturing {get;init;}=default;
    public int Hull {get;init;}=default;
    public double Rebuild {get;init;}=default;
    public const double Radius=148;
    public V Center=>Location(Id);
    public string Name=>((char)('A'+Id)).ToString();
    public bool Contains(V p)=>Math.Abs(p.X-Center.X)<=Radius&&Math.Abs(p.Y-Center.Y)<=Radius;
    public static V Location(int id)=>id switch{
        0=>new(-504,672,64.03),1=>new(904,-544,64.03),2=>new(824,1888,64.03),_=>new(2232,672,64.03)};
}
public sealed partial record CombatSnapshot
{
    public bool Snow {get;init;}
    public Sector[] Sectors {get;init;}=Array.Empty<Sector>();
}
public sealed partial class Combat
{
    private readonly Sector[] sectors=new Sector[4];
    private void ResetSectors()
    {
        scene.TowerMask=0;
        for(int i=0;i<4;i++)sectors[i]=new(i,0,0,false);
    }
    private void SectorTick(double dt,Player player)
    {
        for(int i=0;i<sectors.Length;i++)
        {
            var s=sectors[i];int teams=0,advantage=0;
            void Present(bool east){teams|=east?2:1;advantage+=east?-1:1;}
            if(!Dead&&(!Driving||home.Unit!=3)&&s.Contains(player.Eye))Present(Side<0);
            foreach(var b in Bots)
            {
                if(b.Alive&&s.Contains(b.Eye))Present(b.IsCt);
                // The same ground chassis can capture with a player or a bot.
                // An aircraft, a parked empty hull and a pilot walking to it cannot.
                if(b.Pilot&&b.Health>0&&RideOf(b) is {Unit:1 or 2 or 4} vehicle&&
                    vehicle.Driver==b&&vehicle.AirUntil<=Time&&s.Contains(vehicle.Position))Present(b.IsCt);
            }
            // During a prolonged siege the gate can change hands under a
            // numerical advantage. It remains disputed for deployment and income.
            bool siege=Remaining>=720&&i is 0 or 3;
            int side=teams==1?1:teams==2?-1:siege&&Math.Abs(advantage)>=2?Math.Sign(advantage):0;
            int control=s.Owner;double lift=s.Lift;
            if(side!=0&&side!=control&&s.Hull<=0)
            {
                bool attacking=i==Strongholds.Gate(side>0);
                double speed=siege&&attacking?(Remaining>=1200?2.5:1.75):1;
                lift=Math.Clamp(lift+dt*side*speed/5,-1,1);
                if(lift*side>=0)control=0;
                if(lift*side>=.9999)
                {
                    control=side;lift=side;Cue(Sound.Zone);
                    foreach(var b in Bots)if(b.Alive&&(b.IsCt?-1:1)==side&&s.Contains(b.Eye))PayBot(b,225);
                    if(side==Side&&!Dead&&s.Contains(player.Eye)){Award(400);Train(50);}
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
        foreach(var s in flags)if(s.Owner==side)amount+=120+(s.Hull>0?40:0);
        return amount;
    }
    private int Income(int side)=>Revenue(sectors,side);
}
