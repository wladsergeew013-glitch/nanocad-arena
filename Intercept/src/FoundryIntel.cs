namespace CadDustLab;
public sealed partial class Combat
{
    // The map never projects the current position of an enemy from its actor id.
    // Publish a new, compact snapshot only on a radar sweep. Frames may be rendered async.
    private const double Recall=1.8;
    private Sighting?[] track=Array.Empty<Sighting?>();
    private Sighting[] sightings=Array.Empty<Sighting>();
    private ChargeState reportState;
    private int alertSite=-1;
    private void ResetSight()
    {
        sweepAt=0;alertSite=-1;reportedCharge=null;alertUntil=0;
        reportState=ChargeState.Unknown;sightings=Array.Empty<Sighting>();
        track=Demolition?new Sighting?[Bots.Count+1]:Array.Empty<Sighting?>();
    }
    private double sweepAt,alertUntil,respondAt,lastPitch;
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
        if(!Dead&&(PlayerTeam==Team.CT)==ct)
        {
            // Use the same camera basis and 1600 x 900 frustum as Scene.Render.
            var d=subject-lastEye;
            double sy=Math.Sin(lastYaw),cy=Math.Cos(lastYaw),sp=Math.Sin(lastPitch),cp=Math.Cos(lastPitch);
            double forward=d.X*sy+d.Y*cy,depth=forward*cp+d.Z*sp;
            double focal=Scoped?720/Math.Tan(Fov*Math.PI/360):720;
            if(depth>0&&d.Length<=1950&&Math.Abs(d.X*cy-d.Y*sy)*focal<=depth*800&&
                Math.Abs(d.Z*cp-forward*sp)*focal<=depth*450&&scene.Trace(lastEye,subject)>.999)return true;
        }
        foreach(var observer in Bots)
            if(observer.IsCt==ct&&observer.Alive&&InSight(observer.Eye,observer.Heading,BotSkills[Difficulty].Sight))return true;
        return false;
    }
    private void ReportSight()
    {
        if(Time<sweepAt)return;
        sweepAt=Time+.12;
        bool defense=PlayerTeam==Team.CT,seen=false;
        int count=0;
        foreach(var b in Bots)
        {
            if(!b.Enemy)continue;
            if(b.Id>=track.Length)Array.Resize(ref track,b.Id+1);
            ref var entry=ref track[b.Id];
            if(b.Alive&&Observe(defense,b.Eye))
            {
                entry=new Sighting(b.Eye,Time,true);
                if(defense&&b.Id==carrier)seen=true;
            }
            else if(entry is {} old&&Time-old.At<Recall)
                entry=old with {Visible=false};
            else entry=null;
            if(entry.HasValue)count++;
        }
        var sample=count==0?Array.Empty<Sighting>():new Sighting[count];
        int n=0;
        foreach(var b in Bots)if(b.Enemy&&track[b.Id] is {} entry)sample[n++]=entry;
        sightings=sample;
        if(armed>=0)return;
        if(!defense||carrier<0)seen=Observe(true,lastCharge);
        int before=alertSite;
        if(seen)
        {
            reportedCharge=lastCharge;alertUntil=Time+3.75;
            reportState=looseCharge!=null?ChargeState.Dropped:ChargeState.Carried;
            alertSite=SectorOf(lastCharge);
        }
        else if(Time>=alertUntil){reportedCharge=null;alertSite=-1;reportState=ChargeState.Unknown;}
        else if(reportedCharge.HasValue)reportState=ChargeState.LastSeen;
        if(before!=alertSite)
        {
            respondAt=Time+.35;
            ordersDue=0;
        }
    }

    private V DefendSite(int site,int order)
    {
        var zone=BombSite.Area(site);
        // Stagger the posts around the furnace and the lower loading bay.
        var (x,y)=(site,(order/2-1)%5) switch
        {
            (0,0)=>(1404,-1389),(0,1)=>(1812,-1048),(0,2)=>(1172,-1000),(0,3)=>(2016,-1400),(0,_)=>(1540,-817),
            (1,0)=>(1436,2756),(1,1)=>(1916,2270),(1,2)=>(1140,2140),(1,3)=>(2010,2740),_=>(1448,2108)
        };
        var post=new V(x,y,zone.Center.Z);
        return scene.CanOccupy(post)?post:zone.Station(order);
    }
}
