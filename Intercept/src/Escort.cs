namespace CadDustLab;

public sealed partial class Combat
{
    // A parked vehicle, a detached scout or a late arrival on a capture
    // should not earn pilot XP. Track the two participants, not an order.
    private readonly record struct MarchPair(V Soldier,V Chassis,int Deaths);
    private readonly Dictionary<Bot,MarchPair> escort=new();
    private const double EscortRadius=12*36,EscortAdvance=8*36;
    private double nextEscort;
    private int escortAwards;
    private Base? convoyVehicle;
    private int convoySerial;

    private bool Alongside(Bot b)=>b.Alive&&!b.Enemy&&b!=seat&&
        Across(b.Eye,home.Position)<=EscortRadius&&!EnRoute(b);

    private void TrackEscort()
    {
        if(!Driving||Dead||CareerBook==null||home.Hull<=0||!CanFight)
        {
            if(convoyVehicle!=null){escort.Clear();convoyVehicle=null;}
            return;
        }
        if(convoyVehicle!=home||convoySerial!=home.Serial)
        {
            escort.Clear();convoyVehicle=home;convoySerial=home.Serial;nextEscort=Time;
        }
        if(Time<nextEscort)return;
        nextEscort=Time+.2;
        foreach(var b in Bots)
        {
            if(!Alongside(b)){escort.Remove(b);continue;}
            if(!escort.TryGetValue(b,out var start)||start.Deaths!=b.Deaths)
                escort[b]=new(b.Eye,home.Position,b.Deaths);
        }
    }

    private void CreditEscort(Sector sector)
    {
        int flag=1<<sector.Id;
        if(!Driving||Dead||convoyVehicle!=home||convoySerial!=home.Serial||home.Hull<=0||
            (escortAwards&flag)!=0||CareerBook==null||!CanFight)return;
        var point=sector.Center;
        foreach(var b in Bots)
        {
            if(!sector.Contains(b.Eye)||!Alongside(b)||!escort.TryGetValue(b,out var start)||start.Deaths!=b.Deaths||
               Across(start.Soldier,point)-Across(b.Eye,point)<EscortAdvance||
               Across(start.Chassis,point)-Across(home.Position,point)<EscortAdvance)continue;
            escortAwards|=flag;
            CreditService(CareerRole.Pilot,35);
            Show("Эскорт   "+sector.Name+"   +35 XP","Escort   "+sector.Name+"   +35 XP");
            break;
        }
    }
}
