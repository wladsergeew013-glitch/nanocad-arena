namespace CadDustLab;
public sealed partial class Scene
{
    internal int TowerMask;
    // The foundation is 57 units wide from the centre. Allow for the ribs
    // and the 16 unit player hull. The mast alone is not a solid column.
    internal static bool OverTower(V eye,V center,bool duck=false)
    {
        if(eye.Z>center.Z+(duck?89:123)||eye.Z<center.Z-78)return false;
        double x=eye.X-center.X,y=eye.Y-center.Y;
        return x*x+y*y<77*77;
    }
    internal bool InTower(V p,bool duck=false)
    {
        int bits=TowerMask;
        for(int i=0;bits!=0;i++,bits>>=1)
            if((bits&1)!=0&&OverTower(p,Sector.Location(i),duck))return true;
        return false;
    }
}

public sealed partial class Combat
{
    // A fatal injury ends the medic's window immediately, but the actor
    // stays in this slot until its next wave. Keep the site clear until
    // that same deadline. Vacant slots cannot block construction forever.
    private bool OccupiesSite(Bot b)=>b.Alive||!b.Pilot&&!b.Taken&&!b.LostInCabin&&
        b.DeadAt>=0&&Time<b.DeadAt+b.WaveDelay;
    private bool FoundationClear(int id)
    {
        V c=Sector.Location(id);
        if(PodNearby(c,CapsuleHull.Tower))return false;
        foreach(var post in postsInPlay)if(post.Fold<=0&&Across(post.Eye,c)<122)return false;
        if(!Dead&&!Driving&&Scene.OverTower(lastEye,c))return false;
        // A downed unit still owns its revive location until it redeploys.
        if(HelpWindow(null)>0&&Scene.OverTower(DeathScene.Body.Eye,c))return false;
        foreach(var b in Bots)if(OccupiesSite(b)&&Scene.OverTower(b.Eye,c))return false;
        for(int side=0;side<2;side++)
        foreach(var v in (side==0?home:rival).Vehicles)
            if(v.Unit>0&&v.AirUntil<=Time&&CrewPosition(v.Unit,v.Position).Z<c.Z+123&&Across(v.Position,c)<Clearance(v.Unit)+63)return false;
        return true;
    }
    private void TowerState(int id,bool solid)
    {
        var flag=sectors[id];
        if(solid){sectors[id]=flag with{Hull=320};scene.TowerMask|=1<<id;}
        else scene.TowerMask&=~(1<<id);
        foreach(var bot in Bots)
            if(Across(bot.Eye,flag.Center)<460||flag.Contains(bot.Goal))
            {bot.RepathAt=0;bot.DecideAt=0;bot.Path.Clear();bot.Waypoint=0;}
    }
    // Local steering around a tower still works when the static navigation
    // path predates its construction. Slide consistently on one side.
    private V SkirtTower(Bot bot,V motion)
    {
        foreach(var s in sectors)
        {
            if(s.Hull<=0)continue;
            var d=(s.Center-bot.Eye) with{Z=0};double gap=d.Length;
            if(gap>145||gap<1||d.Dot(motion)<=0)continue;
            var normal=d.Unit;V right=new(-normal.Y,normal.X,0);
            var toward=motion.Dot(right);
            if(Math.Abs(toward)*gap>=84)continue;
            double sign=Math.Abs(toward)>.2?Math.Sign(toward):(bot.Id%2==0?1:-1);
            return (right*sign+normal*Math.Clamp((gap-90)/58,-.35,.8)).Unit;
        }
        return motion;
    }
    private bool FreeToAssault(Bot bot)=>Progression&&!AutoSupport(bot)&&bot.Project==null&&bot.Id!=builder&&
        bot.Watch<0&&bot.Helping<0&&(bot.Enemy||!bot.Priority.HasValue&&RallyFor(bot)==null);

    // Share only short-lived sightings from nearby, living witnesses. A hidden
    // player or a cloaked scout never becomes a target via the contested bit.
    private bool DefenseContact(Bot bot,Sector site,out V threat)
    {
        threat=site.Center;
        if(site.Hull>0&&site.Owner==(bot.IsCt?1:-1))return true;
        double latest=Time-1.65;
        bool found=false;
        foreach(var ally in Bots)
        {
            if(!ally.Alive||ally.IsCt!=bot.IsCt||ally.LastSeen<=latest||
                Across(ally.LastKnown,site.Center)>375||Across(ally.Eye,site.Center)>600)continue;
            latest=ally.LastSeen;threat=ally.LastKnown;found=true;
        }
        if(found)return true;
        // A live emplacement can cover a flag without occupying its square.
        // Require an actual firing line, and ignore abandoned crew positions.
        if(!bot.IsCt)foreach(var gun in postsInPlay)
        {
            if(!gun.East||!gun.Active(Time)||Across(gun.Eye,site.Center)>375||
                (gun.Eye-bot.Eye).Length>=600||FireTrace(bot.Eye,gun.Eye)<.999)continue;
            threat=gun.Eye;return true;
        }
        if(bot.IsCt)foreach(var pod in posts)
        {
            if(pod.Hull<=0||Across(pod.Position,site.Center)>375||
                (pod.Position-bot.Eye).Length>=460||FireTrace(bot.Eye,pod.Position)<.999)continue;
            threat=pod.Position;return true;
        }
        return false;
    }

    private V FirePosition(Bot bot,Sector site,V threat)
    {
        var c=site.Center;
        // Approach from our actual side of the site. Favour a clear lane and
        // spread the squad across different windows instead of one fixed corner.
        double angle=Math.Atan2(bot.Eye.Y-c.Y,bot.Eye.X-c.X);
        double wing=(bot.Lane%2==0?1:-1)*.52;
        V best=bot.Eye;
        double cost=double.MaxValue;
        for(int i=0;i<12;i++)
        {
            double turn=(i%2==0?1:-1)*((i+1)/2)*Math.PI/6;
            var point=c+Heading(angle+turn)*(bot.Role==1?322:282);
            double distance=Across(point,bot.Eye);
            double score=distance+Math.Abs(turn-wing)*114;
            if(score>=cost||Math.Max(Math.Abs(point.X-c.X),Math.Abs(point.Y-c.Y))<218||
               !scene.TryGroundAt(point,out var here))continue;
            if(scene.Trace(here,threat)<.999)score+=465;
            if(Across(here,threat)>470)score+=190;
            foreach(var a in Bots)
                if(a!=bot&&a.IsCt==bot.IsCt&&a.Alive&&a.Covering==site.Id&&Across(here,a.Goal)<102)score+=255;
            if(score<cost){best=here;cost=score;}
        }
        return best;
    }

    private V FlagApproach(Bot bot,V desired)
    {
        int prior=bot.Covering;
        bot.Covering=-1;
        if(!FreeToAssault(bot))return desired;
        foreach(var s in sectors)
        {
            if(!s.Contains(desired))continue;
            int sign=bot.IsCt?-1:1;
            var c=s.Center;double range=Across(c,bot.Eye);
            bool hostile=s.Owner==-sign;
            if(range>650)return desired;
            // A guard leaves the window on a friendly alarm. With no actual
            // sighting the job is to reinforce, not to screen our own flag.
            if(s.Owner==sign&&s.Hull==0&&(!s.Contested||bot.Role==1&&!DefenseContact(bot,s,out _)))return desired;
            if(s.Contains(bot.Eye)&&s.Hull==0)return bot.Eye;
            // Melee frames must close on a defender or strike the tower itself.
            // Riflemen first clear it. A continuing sighting never times out.
            if(Scout(bot))return s.Hull>0?c+new V(-sign*104,0,0):desired;
            bool clearing=DefenseContact(bot,s,out var threat);
            bool occupied=!Dead&&!Driving&&bot.IsCt==(Side<0)&&s.Contains(lastEye);
            foreach(var ally in Bots)
            {
                if(ally==bot||!ally.Alive||ally.IsCt!=bot.IsCt||ally.Project!=null||ally.Helping>=0||ally.FallingBack)continue;
                double gap=Across(ally.Eye,c);
                if(s.Contains(ally.Eye)){occupied=true;break;}
                if(gap>320||!s.Contains(ally.Goal)||ally.Covering>=0)continue;
                if(gap<range-1||Math.Abs(gap-range)<=1&&ally.Id<bot.Id){occupied=true;break;}
            }
            // One free infantryman operates the flag. Others cover different
            // approaches. Take over promptly if the operator is lost.
            if(clearing||occupied&&(hostile||s.Owner==0||s.Contested))
            {
                bot.Covering=s.Id;bot.ApproachSite=clearing?s.Id:-1;
                bot.CoverFocus=threat;
                if(prior==s.Id&&!s.Contains(bot.Goal)&&Time-bot.ApproachAt<3.2&&scene.CanOccupy(bot.Goal))
                    return bot.Goal;
                bot.ApproachAt=Time;
                return FirePosition(bot,s,threat);
            }
            if(s.Hull>0)return c+new V(-sign*104,0,0);
            return c+new V(-sign*45,(bot.Id%3-1)*78,0);
        }
        return desired;
    }

    // Strafe, path smoothing and an observation halfway through a planning
    // interval must not accidentally carry the rifleman over the boundary.
    private V ScreenStep(Bot bot,V offset)
    {
        if(!FreeToAssault(bot)||Scout(bot))return offset;
        var next=bot.Eye+offset;
        foreach(var s in sectors)
        {
            if(!s.Contains(next)||s.Contains(bot.Eye)||s.Owner==(bot.IsCt?-1:1))continue;
            if(bot.Covering!=s.Id&&!DefenseContact(bot,s,out _))break;
            if(bot.Covering<0)bot.DecideAt=Time;
            var d=bot.Eye-s.Center;
            if(Math.Abs(d.X)>=Math.Abs(d.Y))return offset with{X=0};
            return offset with{Y=0};
        }
        return offset;
    }
}
