namespace CadDustLab;

public sealed partial class Combat
{
    // Inside a bunker two shoulders fit abreast, but the rear opening is
    // only one soldier wide. The trailing soldier steps back until the
    // leader has room to align. A tie is resolved by roster id.
    private bool YieldBunkerExit(Bot bot,ShelterWall roof,V center,double x)
    {
        if(x< -27)return false;
        foreach(var other in Bots)
        {
            if(other==bot||!other.Alive||!SameLevel(bot.Eye,false,other.Eye)||
                Math.Abs(other.Eye.Y-center.Y)>29)continue;
            double dx=x-(other.Eye.X-center.X)*roof.Side;
            if(dx<35&&(dx>.1||Math.Abs(dx)<=.1&&bot.Id>other.Id))return true;
        }
        return false;
    }

    // A portal is wider than its centreline. When a sentry has stopped
    // on that centreline, A* can keep returning the same two cells. Check
    // both shoulders and rejoin the existing order on the far side.
    private bool PassStationaryUnit(Bot bot)
    {
        if(bot.Waypoint>=bot.Path.Count||bot.TargetId!=0&&!bot.FallingBack||AtGoal(bot))return false;
        int join=bot.Waypoint;
        while(join+1<bot.Path.Count&&join-bot.Waypoint<5&&Across(bot.Path[join+1],bot.Eye)<175)join++;
        V target=bot.Path[join],start=bot.Eye;
        // An order may lie just beyond a portal occupied by another
        // soldier. Validate the final few steps all the way to the order.
        if(!bot.Enemy&&bot.Priority.HasValue&&bot.Watch<0&&Across(start,bot.Goal)<=104&&
           Math.Abs(start.Z-bot.Goal.Z)<=25&&scene.Trace(start,bot.Goal)>=.999&&
           Clear(start,bot.Goal,out var goal)&&(goal-bot.Goal).Length<3)
        {
            bot.Path.Clear();
            bot.Path.Add(goal);
            bot.Waypoint=0;
            bot.StuckTime=0;
            bot.RepathAt=Math.Max(bot.RepathAt,Time+1.4);
            return true;
        }
        // A newly built gate may now be open between two NAV cells. If
        // a guard blocks the old detour, probe the real doorway. Keep the
        // destination and let the next update react to any closing shutter.
        if(improved!=0&&Math.Abs(start.Z-bot.Goal.Z)<24)
        {
            foreach(var sector in sectors)
            {
                int slot=Sector.Count+sector.Id,side=bot.IsCt?-1:1;
                if((improved&(1<<slot))==0||sector.Owner!=side||!HasWall(slot,side))continue;
                var gate=Facility(sector.Id,1)+new V(0,105,64.03);
                var exit=bot.Goal-gate;
                double from=start.X-gate.X;
                if(Math.Abs(from)>75||Math.Abs(start.Y-gate.Y)>24||Math.Abs(start.Z-gate.Z)>24||
                   Math.Abs(exit.X)<32||from*exit.X>0||Math.Abs(exit.Y)>180)continue;
                var beyond=gate+new V(Math.Sign(exit.X)*55,0,0);
                if(!Clear(start,gate,out var middle)||!Clear(middle,beyond,out var through))continue;
                bot.Path.Clear();
                bot.Path.Add(through);
                if(Across(through,bot.Goal)<150&&Clear(through,bot.Goal,out var end)&&Math.Abs(end.Z-bot.Goal.Z)<20)
                    bot.Path.Add(end);
                bot.Waypoint=0;
                bot.StuckTime=0;
                bot.RepathAt=Time+1.25;
                return true;
            }
        }
        var course=((target-start) with{Z=0}).Unit;
        V obstacle=default;
        const int searchRadius=67;
        double gap=searchRadius;
        void Consider(V spot)
        {
            V d=(spot-start) with{Z=0};
            double distance=d.Length;
            if(distance<1||distance>=gap||d.Dot(course)<distance*.28)return;
            obstacle=spot;gap=distance;
        }
        if(NearCommander(start))Consider(lastEye);
        foreach(var other in Bots)
            if(other!=bot&&other.Alive&&Math.Abs(other.Eye.X-start.X)<gap&&Math.Abs(other.Eye.Y-start.Y)<gap&&
               SameLevel(start,false,other.Eye))Consider(other.Eye);
        if(gap==searchRadius)return false;

        bool Clear(V from,V toward,out V end)
        {
            var diff=(toward-from) with{Z=0};
            int n=Math.Max(1,(int)Math.Ceiling(diff.Length/4));
            var step=diff*(1d/n);
            end=from;
            for(int i=0;i<n;i++)
            {
                if(!scene.TryWalk(end,step,out var next,22)||FootBlocked(end,next)||BodyBlocked(bot,next)||
                    NearCommander(next)&&Closing(end,next,lastEye,40))return false;
                end=next;
            }
            return true;
        }

        var axis=((obstacle-start) with{Z=0}).Unit;
        var right=new V(axis.Y,-axis.X,0);
        if(course.Dot(right)<-.05)right*=-1;
        // A casualty only needs to reach the station's service radius.
        // Patients on the near side may occupy the entire last portal.
        // Approach a free point on the perimeter without displacing them.
        if(bot.RefugeKind==Refuge.Station&&bot.MedicalSite>=0&&Across(start,bot.Goal)<190)
        {
            var center=Facility(bot.MedicalSite,2)+SocketHeight;
            var radial=((start-center) with{Z=0}).Unit;
            var tangent=new V(radial.Y,-radial.X,0);
            for(int i=0;i<8;i++)
            {
                double sign=i%2==0?1:-1;
                var edge=center+(radial+tangent*(sign*(.54+.24*(i/2)))).Unit*142;
                var offset=tangent*(sign*(72+12*(i/2)));
                if(!Clear(start,start+radial*34,out var retreat)||
                   !Clear(retreat,retreat+offset,out var corner)||!Clear(corner,edge,out var end)||
                   !InStationRange(bot.MedicalSite,end))continue;
                bot.Path.Clear();bot.Path.Add(retreat);bot.Path.Add(corner);bot.Path.Add(end);
                bot.Waypoint=0;bot.StuckTime=0;
                bot.RepathAt=Math.Max(bot.RepathAt,Time+1.4);
                return true;
            }
        }
        double advance=Math.Min(Across(target,start),gap+49);
        for(int i=0;i<12;i++)
        {
            // In a queue even the sideways step can be occupied. Try
            // backing out first, then go around the entire group.
            double width=(i%2==0?1:-1)*(45+17*(i/2));
            double back=i<6?5:42;
            if(!Clear(start,start+right*width-axis*back,out var corner)||
               !Clear(corner,corner+axis*(advance+back-5),out var beyond)||
               !Clear(beyond,target,out var end)||Math.Abs(end.Z-target.Z)>25)continue;
            // Do not move bodies here. Both legs still run through WalkBot's
            // collision checks, so a new obstacle can interrupt the manoeuvre.
            bot.Path.RemoveRange(bot.Waypoint,join-bot.Waypoint);
            bot.Path.Insert(bot.Waypoint,beyond);
            bot.Path.Insert(bot.Waypoint,corner);
            bot.RepathAt=Math.Max(bot.RepathAt,Time+1.4);
            bot.StuckTime=0;
            return true;
        }
        return false;
    }
}
