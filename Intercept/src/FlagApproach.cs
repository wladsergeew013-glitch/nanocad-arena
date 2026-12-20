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
    private bool FoundationClear(int id)
    {
        V c=Sector.Location(id);
        if(!Dead&&!Driving&&Scene.OverTower(lastEye,c))return false;
        // A downed unit still owns its revive location until it redeploys.
        if(HelpWindow(null)>0&&Scene.OverTower(DeathScene.Body.Eye,c))return false;
        foreach(var b in Bots)if((b.Alive||HelpWindow(b)>0)&&Scene.OverTower(b.Eye,c))return false;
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
    private V FlagApproach(Bot bot,V desired)
    {
        bot.Covering=-1;
        if(!Progression||bot.Project!=null||bot.Id==builder||bot.Watch>=0||
            !bot.Enemy&&(bot.Priority.HasValue||rally!=null))return desired;
        foreach(var s in sectors)
        {
            if(!s.Contains(desired))continue;
            int sign=bot.IsCt?-1:1;
            var c=s.Center;double range=Across(c,bot.Eye);
            // Do not wait on distant lanes or hold a whole team outside a vacant site.
            bool hostile=s.Owner==-sign;
            bool fort=s.Hull>0;
            if(!fort&&(range>650||s.Owner==sign&&bot.Role==1))return desired;
            bool contact=Time-bot.LastSeen<2.8&&Across(c,bot.LastKnown)<430;
            int ahead=0,inside=0;
            foreach(var ally in Bots)
            {
                if(ally==bot||!ally.Alive||ally.IsCt!=bot.IsCt||ally.Project!=null)continue;
                double gap=Across(ally.Eye,c);
                if(gap>600||!s.Contains(ally.Goal)&&ally.Covering!=s.Id&&!s.Contains(ally.Eye))continue;
                if(gap<range-28||Math.Abs(gap-range)<=28&&ally.Id<bot.Id)ahead++;
                if(s.Contains(ally.Eye))inside++;
                if(Time-ally.LastSeen<2.2&&Across(c,ally.LastKnown)<360)contact=true;
            }
            if(s.Contains(bot.Eye)&&!fort)return bot.Eye;
            // The nearest pair can reinforce a contested flag. Leave the other
            // members on the perimeter until the defenders give ground.
            bool secondWave=Siege(bot)&&s.Id==Strongholds.Objective(sectors,bot.IsCt)&&
                (inside>0||s.Contested)&&ahead<3&&!fort;
            bool support=!secondWave&&(inside>=(s.Contested&&range<325&&ahead<=1?2:1)||ahead>0&&contact);
            if(fort&&hostile&&ahead>0||support&&(hostile||s.Contested||contact))
            {
                bot.Covering=s.Id;
                double flank=(bot.Lane%2==0?1:-1)*(176+(bot.Id%3)*26);
                var p=c+new V(-sign*(bot.Id%2==0?138:202),flank,0);
                if(scene.TryWalk(p,default,out var ground,64)&&scene.Trace(ground,c)>.999)return ground;
                return c+new V(-sign*231,0,0);
            }
            if(fort)return c+new V(-sign*104,0,0);
            if(contact&&range>183&&Time-bot.LastSeen<1.6&&!Scout(bot))
            {
                if(bot.ApproachSite!=s.Id||Time-bot.ApproachAt>12)
                {bot.ApproachSite=s.Id;bot.ApproachAt=Time;}
                if(Time-bot.ApproachAt<1.45)
                {
                    bot.Covering=s.Id;
                    return c+new V(-sign*193,(bot.Lane%2==0?1:-1)*95,0);
                }
            }
            return c+new V(-sign*45,(bot.Id%3-1)*78,0);
        }
        return desired;
    }
}
