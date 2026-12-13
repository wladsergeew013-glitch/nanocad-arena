namespace CadDustLab;
public sealed partial class Combat
{
    // Bit 0 is the local player. Only the opposing side can report each actor.
    private int contacts,alertSite=-1;
    private double sweepAt,alertUntil;
    private V? reportedCharge;
    private bool Observe(bool ct,V subject)
    {
        bool InSight(V eye,double yaw,double limit)
        {
            V d=subject-eye;double length=d.Length;
            if(length>limit||length<1)return false;
            if(d.X*Math.Sin(yaw)+d.Y*Math.Cos(yaw)<length*.45)return false;
            return scene.Trace(eye,subject)>.999;
        }
        if(!Dead&&(PlayerTeam==Team.CT)==ct&&InSight(lastEye,lastYaw,1950))return true;
        foreach(var observer in Bots)
            if(observer.IsCt==ct&&observer.Alive&&InSight(observer.Eye,observer.Heading,BotSkills[Difficulty].Sight))return true;
        return false;
    }
    private void ReportSight()
    {
        if(Time<sweepAt)return;
        sweepAt=Time+.12;contacts=0;
        bool defense=PlayerTeam==Team.CT;
        foreach(var b in Bots)
            if(b.Alive&&b.Enemy&&Observe(defense,b.Eye))contacts|=1<<b.Id;
        if(armed>=0)return;
        bool seen=carrier>0&&defense?(contacts&(1<<carrier))!=0:Observe(true,lastCharge);
        int before=alertSite;
        if(seen)
        {
            reportedCharge=lastCharge;alertUntil=Time+3.75;
            alertSite=lastCharge.Y<160?0:lastCharge.Y>1180?1:-1;
        }
        else if(Time>=alertUntil){reportedCharge=null;alertSite=-1;}
        if(before!=alertSite)foreach(var b in Bots)if(b.IsCt){b.RepathAt=0;b.Path.Clear();}
    }

    private V DefendSite(int site,int order)
    {
        var zone=BombSite.Area(site);
        if(order<2)return zone.Station(order+1);
        // Stagger the posts around the furnace and the lower loading bay.
        var (x,y)=(site,(order/2-1)%3) switch
        {
            (0,0)=>(1404,-1389),(0,1)=>(1812,-1048),(0,_)=>(1172,-1000),
            (1,0)=>(1436,2756),(1,1)=>(1916,2270),_=>(1140,2140)
        };
        var post=new V(x,y,zone.Center.Z);
        return scene.CanOccupy(post)?post:zone.Station(order);
    }
}
