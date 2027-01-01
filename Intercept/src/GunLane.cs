namespace CadDustLab;
public sealed partial class Combat
{
    // Keep a gap beside the shield, and move allied infantry off the short
    // corridor swept by an occupied twin gun. This is steering, not an
    // invisible bullet shield or a new barrier for a human or enemy.
    private const double PadRadius=38,ShoulderGap=47,BarrelLane=86;
    private bool GunObstacle(Bot bot,Emplacement p,out V away,out V axis)
    {
        away=axis=default;
        if(p.Driver==bot.Id||p.Claimant==bot.Id||p.Fold>0||p.Hull<=0||p.Charge==0||
           p.Ready>Time+.48||p.East&&Time>=p.Ends||
           Math.Abs(bot.Eye.X-p.Eye.X)>205||Math.Abs(bot.Eye.Y-p.Eye.Y)>205||
           !SameLevel(bot.Eye,false,p.Eye))return false;
        axis=new V(Math.Sin(p.Heading),Math.Cos(p.Heading),0);
        away=(bot.Eye-p.Eye) with{Z=0};
        if(!p.East&&p.Driver>=0&&bot.IsCt==p.East)
            away-=axis*Math.Clamp(away.Dot(axis),0,BarrelLane);
        return away.Length<113&&scene.Trace(bot.Eye,p.Eye)>.999;
    }

    private V SkirtGun(Bot bot,V motion)
    {
        foreach(var p in postsInPlay)
        {
            if(!GunObstacle(bot,p,out var away,out _)||away.Dot(motion)>=0)continue;
            double gap=away.Length;
            V radial=away.Unit,tangent=new(-radial.Y,radial.X,0);
            double along=motion.Dot(tangent);
            if(Math.Abs(along)*gap>=ShoulderGap+8)continue;
            double bend=Math.Abs(along)>.05?Math.Sign(along):(bot.Id%2==0?1:-1);
            return (tangent*bend+radial*Math.Clamp((ShoulderGap+6-gap)/52,-.72,.55)).Unit;
        }
        return motion;
    }

    // A landing, dismount or turret rotation can put a stationary soldier
    // inside the clearance area. Do this before idle/target early returns.
    private bool ClearGun(Bot b,double dt)
    {
        foreach(var p in postsInPlay)
        {
            if(!GunObstacle(b,p,out var away,out var axis)||away.Length>=(p.East==b.IsCt?ShoulderGap:PadRadius))continue;
            V right=new(axis.Y,-axis.X,0);
            double side=(b.Goal-b.Eye).Dot(right);
            V outward=away.Length>.25?away.Unit:right*(Math.Abs(side)>1?Math.Sign(side):(b.Id%2==0?1:-1));
            V tangent=new(-outward.Y,outward.X,0);
            if(tangent.Dot(b.Goal-b.Eye)<0)tangent*=-1;
            var from=b.Eye;
            double distance=Math.Min(dt*175*BotPace(b),ShoulderGap+4-away.Length);
            for(int i=0;i<8;i++)
            {
                V direction=i switch
                {
                    0=>outward,1=>(outward+tangent).Unit,2=>(outward-tangent).Unit,
                    3=>tangent,4=>tangent*(-1),5=>outward*(-1),
                    6=>(tangent-outward).Unit,_=>(outward+tangent).Unit*(-1)
                };
                if(!scene.TryWalk(from,direction*distance,out var next,22)||
                    Across(from,next)<.02||scene.Trace(from,next)<.999||
                    FootBlocked(from,next)||BodyBlocked(b,next)||
                    NearCommander(next)&&Closing(from,next,lastEye,40))continue;
                double depth=(next-p.Eye).Dot(axis);
                var center=p.Eye;
                if(!p.East&&p.Driver>=0&&b.IsCt==p.East)
                    center+=axis*Math.Clamp(depth,0,BarrelLane);
                if(Across(center,next)<away.Length+.001)continue;
                double stride=Across(from,next);
                StepSound(from,next,b.Id,b.IsCt,b.Travel,dt,false,veiled:Fade(b.VeilEnd-Time)>.5,walker:b);
                b.Eye=next;b.Speed=stride/dt;b.WalkPhase+=stride/100;b.Travel+=stride;
                b.StuckTime=b.MarchTime=0;
                // Keep explicit tasks and the destination, forget the waypoint
                // directly under the shield instead of marching back into it.
                while(b.Waypoint+1<b.Path.Count&&Across(b.Path[b.Waypoint],p.Eye)<ShoulderGap)b.Waypoint++;
                return true;
            }
        }
        return false;
    }
}
