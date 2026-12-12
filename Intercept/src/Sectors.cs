namespace CadDustLab;
public readonly record struct Sector(int Id,int Owner,double Lift,bool Contested)
{
    public int Hull {get;init;}=default;
    public double Rebuild {get;init;}=default;
    public const double Radius=148;
    public V Center=>Location(Id);
    public string Name=>((char)('A'+Id)).ToString();
    public bool Contains(V p)=>Math.Abs(p.X-Center.X)<=Radius&&Math.Abs(p.Y-Center.Y)<=Radius;
    public static V Location(int id)=>id switch{
        0=>new(0,672,64.03),1=>new(864,336,64.03),2=>new(864,1008,64.03),_=>new(1728,672,64.03)};
}
public sealed partial record CombatSnapshot
{
    public Sector[] Sectors {get;init;}=Array.Empty<Sector>();
}
public sealed partial class Combat
{
    private readonly Sector[] sectors=new Sector[4];
    private void ResetSectors()
    {
        for(int i=0;i<4;i++)sectors[i]=new(i,0,0,false);
    }
    private void SectorTick(double dt,Player player)
    {
        for(int i=0;i<sectors.Length;i++)
        {
            var s=sectors[i];int teams=0;
            if(!Dead&&s.Contains(player.Eye))teams|=Side>0?1:2;
            foreach(var b in Bots)if(b.Alive&&s.Contains(b.Eye))teams|=b.IsCt?2:1;
            int side=teams==1?1:teams==2?-1:0;
            int control=s.Owner;double lift=s.Lift;
            if(side!=0&&side!=control&&s.Hull<=0)
            {
                lift=Math.Clamp(lift+dt*side/5,-1,1);
                if(lift*side>=0)control=0;
                if(lift*side>=.9999)
                {
                    control=side;lift=side;Cue(Sound.Zone);
                    if(side==Side&&s.Contains(player.Eye))Award(400);
                }
            }
            else if(side!=0&&side==control)lift=Math.Clamp(lift+dt*side/5,-1,1);
            sectors[i]=s with{Owner=control,Lift=lift,Contested=teams==3||control!=0&&((teams&(control>0?2:1))!=0||Threat(s.Center,control<0,300))};
        }
    }
    private int Income(int side)=>240+sectors.Count(s=>s.Owner==side)*120;
}
