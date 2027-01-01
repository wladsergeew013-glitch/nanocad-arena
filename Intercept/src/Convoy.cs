namespace CadDustLab;
public sealed partial class Combat
{
    private static double Across(V a,V b)
    {
        double x=a.X-b.X,y=a.Y-b.Y;
        return Math.Sqrt(x*x+y*y);
    }

    private V Ride(int type,V center,double course)
    {
        if(type==3)return center;
        V axis=Heading(course),side=new(-axis.Y,axis.X,0);
        axis*=Titan.Is(type)?Titan.Length(type):type is 2 or 4?78:48;side*=Titan.Is(type)?Titan.Width(type):type is 2 or 4?49:38;
        // The hull is rigid. Lift the chassis only by the part of the ground
        // rise that cannot be absorbed by the available suspension travel.
        double z=scene.RoadLevel(center);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            if(i!=0||j!=0)z=Math.Max(z,scene.RoadLevel(center+axis*i+side*j)-17.7);
        return center with{Z=z};
    }

    // The animation pivot sits below the cabin, especially in flight.
    // Use the same height for collision samples and the actual pilot.
    private const double FlightCeiling=FlightRules.Ceiling;
    private static V CrewPosition(int type,V center)=>center+new V(0,0,type==3?90:18);

    private bool VehicleSpace(int type,V center,double course)
    {
        var axis=Heading(course);V side=new(-axis.Y,axis.X,0);
        V origin=CrewPosition(type,center);
        if(type==3&&!scene.CanOccupy(center+new V(0,0,Strongholds.HullOffset(type)+43)))return false;
        if(Titan.Is(type))
        {
            // Sweep three horizontal sections over the footprint and continue
            // up the mast. A low bridge must block the Colossus before its head clips.
            V l=axis*(Titan.Length(type)-11),w=side*(Titan.Width(type)-11);
            double high=Titan.Height(type);
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)
            {
                var low=origin+(l*i+w*j)*.5;
                if(!scene.CanOccupy(low))return false;
                var top=low+new V(0,0,Math.Max(0,Math.Min(135,high)-45));
                if(scene.Trace(low,top)<.999||!scene.CanOccupy(top))return false;
            }
            if(type==Titan.Colossus)
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                {
                    var low=origin+new V(78*i,78*j,0);
                    if(scene.Trace(low,low+new V(0,0,high-36))<.999)return false;
                }
            return true;
        }
        axis*=type==3?61:type is 2 or 4?78:48;
        side*=type==3?70:type is 2 or 4?49:38;
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            if(!scene.CanOccupy(origin+axis*i+side*j))return false;
        return true;
    }

    private static double Clearance(int type)=>type==Titan.Rampart?177:type==Titan.Colossus?144:type==1?74:101;
    private static bool Closing(V source,V next,V actor,double radius)
    {
        double x=next.X-actor.X,y=next.Y-actor.Y,d=x*x+y*y;
        if(d>=radius*radius)return false;
        x=source.X-actor.X;y=source.Y-actor.Y;
        return d+.001<x*x+y*y;
    }

    private bool TrafficAhead(Base b,V next,out V point,out double radius,Player? driver=null,V velocity=default,double? yaw=null)
    {
        point=default;radius=0;
        // Test a pair exactly once per candidate displacement. No arrays on the hot path.
        for(int i=0;i<2;i++)
        foreach(var v in (i==0?home:rival).Vehicles)
        {
            if(v==b||v.Unit==0||v.AirUntil>Time||Math.Abs(UnitCenter(b).Z-UnitCenter(v).Z)>=92)continue;
            point=v.Position;radius=Clearance(b.Unit)+Clearance(v.Unit);
            if(Closing(b.Position,next,point,radius)){b.Encounter=true;return true;}
        }
        return MeetsInfantry(b,next,yaw??b.Course,driver,velocity,out point,out radius);
    }
    private bool MeetsInfantry(Base b,V next,double yaw,Player? driver,V velocity,out V point,out double radius)
    {
        point=default;radius=Clearance(b.Unit);
        if(b.Unit==3&&next.Z>100)return false;
        var before=new Bounds3(b.Unit,b.Position,b.Course);
        var box=new Bounds3(b.Unit,next,yaw);
        bool Blocked(V eye,Bot? bot,bool duck)
        {
            double extent=Titan.Is(b.Unit)?213:136;
            if(Math.Abs(eye.X-next.X)>extent||Math.Abs(eye.Y-next.Y)>extent)return false;
            double overlap=box.Depth(eye,duck);
            if(overlap<=0)
                return (b!=home||!Driving)&&b.Unit!=3&&Math.Abs(eye.Z-next.Z)<75&&Closing(b.Position,next,eye,Clearance(b.Unit));
            if(overlap<=before.Depth(eye,duck)+.00001)return false;
            Ram(b,bot,driver,eye,velocity,before);
            return true;
        }
        if(!Dead&&!Driving&&Blocked(lastEye,null,lastCrouched)){point=lastEye;return true;}
        foreach(var bot in Bots)
        {
            if(!bot.Alive)continue;
            if(Blocked(bot.Eye,bot,bot==seat&&peerBody?.Crouched==true)){point=bot.Eye;return true;}
            // A medic cannot step aside during a rescue. Yield before entering
            // the last stretch of a friendly rescue route, not on contact.
            if(bot.Helping<0||driver!=null||b==home&&Driving||b.Unit==3||bot.Enemy==Allied(b))continue;
            double gap=Clearance(b.Unit)+42;
            for(int i=Math.Max(bot.Waypoint,bot.Path.Count-8);i<bot.Path.Count;i++)
            {
                var cell=bot.Path[i];
                if(Math.Abs(cell.Z-next.Z)>=75||!Closing(b.Position,next,cell,gap))continue;
                point=cell;radius=gap;return true;
            }
        }
        return false;
    }

    private bool GiveWay(Bot bot,double dt)
    {
        foreach(var v in home.Vehicles)if(GiveWay(bot,v,dt))return true;
        foreach(var v in rival.Vehicles)if(GiveWay(bot,v,dt))return true;
        return false;
    }
    private bool GiveWay(Bot bot,Base b,double dt)
    {
        if(b.Unit is not (1 or 2 or 4 or Titan.Rampart or Titan.Colossus)||b.AirUntil>Time||Math.Abs(b.Position.Z-bot.Eye.Z)>85)return false;
        bool driver=b==home&&Driving;
        if(!driver&&(b.Driver==null&&!b.Autonomous||!b.Stalled&&b.Waypoint>=b.Route.Count))return false;
        var delta=bot.Eye-b.Position;
        double safe=Clearance(b.Unit);
        if(delta.X*delta.X+delta.Y*delta.Y>(safe+120)*(safe+120))return false;
        // Do not freeze infantry during the route retry. Clear the
        // vehicle’s nose, even if the crowd blocked every road portal.
        var path=driver?Heading(b.Course)*driveSpeed:b.Stalled?Heading(b.Course):b.Route[b.Waypoint]-b.Position;
        var dir=(path with{Z=0}).Unit;
        if(driver?Math.Abs(driveSpeed)<2:path.Length<.2)return false;
        double distance=delta.Dot(dir);
        if(distance< -safe*.6||distance>safe+110)return false;
        var across=new V(-dir.Y,dir.X,0);
        double lateral=delta.Dot(across);
        across*=lateral>0||lateral==0&&bot.Id%2==0?1:-1;
        double shoulder=safe+17;
        if(Math.Abs(lateral)>safe+15)
        {
            // The outside rank may be pinning a second soldier against
            // the bumper. Leave exactly one more body width for the row.
            if(Math.Abs(lateral)>safe+15+BodyWidth)return false;
            bool crowded=false;
            foreach(var peer in Bots)
            {
                if(peer==bot||!peer.Alive||Across(bot.Eye,peer.Eye)>BodyWidth+16)continue;
                double offset=(peer.Eye-b.Position).Dot(across);
                if(offset>0&&offset<safe+10&&offset+12<Math.Abs(lateral)){crowded=true;break;}
            }
            if(!crowded)return false;
            shoulder+=BodyWidth;
        }
        V before=bot.Eye;
        double length=Math.Min(dt*210*BotPace(bot),shoulder-Math.Abs(lateral));
        // Stay in the walkable volume and keep the player's space clear.
        for(int i=0;i<8;i++)
        {
            var step=((i%4) switch {0=>across,1=>(dir+across).Unit,2=>(across-dir).Unit,_=>dir})*
                (i<4?length:length*.3);
            if(!scene.TryWalk(before,step,out var next,32)||scene.Trace(before,next)<.999||
                FootBlocked(before,next)||!Dead&&!Driving&&Closing(before,next,lastEye,40))continue;
            bool busy=false;
            foreach(var peer in Bots)if(BlockedByBot(bot,before,next,false,peer)){busy=true;break;}
            if(busy)continue;
            double stride=Across(before,next);
            StepSound(before,next,bot.Id,bot.IsCt,bot.Travel,dt,false,veiled:Fade(bot.VeilEnd-Time)>.5,walker:bot);
            bot.Eye=next;bot.Speed=stride/dt;bot.WalkPhase+=stride/100;bot.Travel+=stride;
            return true;
        }
        return false;
    }
    private void RouteAround(Base b,V? obstacle=null,double radius=0)
    {
        b.Route=scene.Roads!.Path(b.Position,b.Destination,b.Unit,scene.CollisionWalls,obstacle,radius,scene.TowerMask,b.Assignment>=0);
        b.TowerLayout=scene.TowerMask;
        b.Waypoint=0;b.Walls=scene.CollisionWalls;b.RerouteAt=Time+.85;
        b.Stalled=b.Route.Count==0;
        b.Retry=b.Stalled?Time+1.6:0;
        b.YieldSince=-1;
        if(!b.Stalled&&obstacle.HasValue){b.Adjusted=Time+4;b.Log.Bypasses++;}
    }

    private void FollowRoute(Base b,double dt,Player? driver=null)
    {
        b.Encounter=false;
        if(b.TowerLayout!=scene.TowerMask||b.Walls!=scene.CollisionWalls||b.Retry>0&&Time>=b.Retry)
        {
            if(b.Walls!=null&&b.Walls!=scene.CollisionWalls)b.Adjusted=Time+4;
            RouteAround(b);
        }
        if(b.Waypoint>=b.Route.Count)return;
        bool air=b.Unit==3;
        while(b.Waypoint<b.Route.Count-1&&Across(b.Position,b.Route[b.Waypoint])<.1)b.Waypoint++;
        if(PullAside(b,dt,driver))return;
        var d=b.Route[b.Waypoint]-b.Position;
        var flat=d with{Z=0};double gap=flat.Length;
        bool last=b.Waypoint==b.Route.Count-1;
        if(air)
        {
            // Finish the approach above obstructions before descending over the pad.
            bool land=b.Returning&&last&&gap<18;
            bool service=!b.Returning&&b.Assignment==ServiceOrder&&last&&gap<18;
            double cruise=CruiseHeight(b);
            if(last&&gap<1)cruise+=Math.Sin(Time*.64)*14;
            double level=land?FlightRules.Deck:service?FlightRules.Service:Math.Clamp(Math.Max(cruise,b.Route[b.Waypoint].Z+48),FlightRules.Deck,FlightCeiling);
            if(!land&&!service&&gap>1)
            {
                V ahead=b.Position+flat.Unit*Math.Min(175,gap);
                if(!VehicleSpace(3,ahead with{Z=level},b.Course)||b.YieldSince>=0)level=FlightCeiling;
            }
            double yawRate=gap<1?0:AngleTo(b.Course,Math.Atan2(d.Y,d.X))/Math.Max(.06,dt);
            // The first waypoint may be inside the footprint of a roof.
            // Gain clearance above the launch pad before translating. If a
            // manually parked craft is under cover it may still move out.
            bool rising=LiftAircraft(b,dt,0,level,yawRate);
            if(!land&&!service&&rising&&b.Position.Z<FlightRules.Departure)return;
        }
        if(gap<.1){b.YieldSince=-1;return;}
        double heading=Math.Atan2(d.Y,d.X);
        // In a narrow lane align the long axis before creeping into the gap.
        // On the way out hold that orientation until there is room to turn.
        bool crab=false;
        if(!air&&gap>.1&&(Math.Abs(flat.X)<.001||Math.Abs(flat.Y)<.001))
        {
            var end=b.Route[b.Waypoint];
            bool Fits(V p,double angle)=>VehicleSpace(b.Unit,Ride(b.Unit,p,angle),angle);
            if(!Fits(end,heading)||!Fits(b.Position,heading))
            {
                double lateral=heading+Math.PI*.5;
                if(Fits(end,lateral)&&Fits(b.Position,lateral))
                {
                    if(!last)
                    {
                        var ahead=b.Route[b.Waypoint+1]-end;
                        if(Heading(lateral).Dot(ahead)<0)lateral+=Math.PI;
                    }
                    if(Math.Abs(Math.IEEERemainder(lateral-b.Course,Math.Tau))>Math.PI*.65)lateral+=Math.PI;
                    heading=lateral;crab=true;
                }
            }
        }
        double turn=Math.IEEERemainder(heading-b.Course,Math.Tau);
        double rate=dt*(Titan.Is(b.Unit)?1.27:b.Unit is 2 or 4?2.45:3.85);
        double course=b.Course+Math.Clamp(turn,-rate,rate);
        var turned=Ride(b.Unit,b.Position,course);
        if(!VehicleSpace(b.Unit,turned,course)||MeetsInfantry(b,turned,course,null,default,out _,out _))
        {
            // A corner can leave the chassis clear but without room for the
            // next few degrees of rotation. Ease toward the lane at the current
            // angle, checking the same footprint and traffic as normal travel.
            if(!air&&b.YieldSince>=0&&Time-b.YieldSince>=.24)
            {
                double stepOut=Math.Min(Math.Min(5,dt*56),gap);
                for(int attempt=0;attempt<3;attempt++)
                {
                    var dir=attempt switch{0=>flat.Unit,1=>Heading(b.Course)*-1,_=>Heading(b.Course)};
                    var nudge=Ride(b.Unit,b.Position+dir*stepOut,b.Course);
                    if(!VehicleSpace(b.Unit,nudge,b.Course)||TrafficAhead(b,nudge,out _,out _))continue;
                    if(attempt>0&&!VehicleSpace(b.Unit,Ride(b.Unit,nudge,course),course))continue;
                    b.Travel+=Across(b.Position,nudge);b.Position=nudge;return;
                }
            }
            WaitForLane(b,b.Position+flat.Unit*118,60);
            return;
        }
        b.Course=course;b.Position=turned;
        if(Math.Abs(turn)>(crab?.01:.85))return;
        double speed=air?318:crab?54:Titan.Is(b.Unit)?MaxVelocity(b.Unit)*.68:b.Unit is 2 or 4?98.56:207.2;
        double length=Math.Min(gap,dt*speed*b.GearSet.Speed*Math.Cos(turn));
        int pieces=Math.Max(1,(int)Math.Ceiling(length/6));
        var lane=flat.Unit;
        if(!air&&!crab&&gap>100)
        {
            // A trailing vehicle can take a clear parallel lane before it reaches
            // the leader's collision envelope. Do not deviate at the final stop.
            var lateral=new V(-lane.Y,lane.X,0);
            for(int sideIndex=0;sideIndex<2;sideIndex++)
            foreach(var other in (sideIndex==0?home:rival).Vehicles)
            {
                if(other==b||other.Unit is 0 or 3||other.AirUntil>Time||other.GivePass==b)continue;
                var rel=other.Position-b.Position;
                double ahead=rel.Dot(lane),side=rel.Dot(lateral),safe=Clearance(b.Unit)+Clearance(other.Unit);
                if(ahead<0||ahead>safe+150||Math.Abs(side)>safe+16||Math.Abs(rel.Z)>84)continue;
                int sign=Math.Abs(side)>20?(side>0?-1:1):-1;
                for(int attempt=0;attempt<2;attempt++,sign=-sign)
                {
                    var pass=(lane*.62+lateral*sign).Unit;
                    var probe=Ride(b.Unit,b.Position+pass*76,course);
                    if(!VehicleSpace(b.Unit,probe,course)||Across(probe,other.Position)<safe)continue;
                    lane=pass;break;
                }
                break;
            }
        }
        V step=lane*(length/pieces);
        for(int i=0;i<pieces;i++)
        {
            var next=Ride(b.Unit,b.Position+step,course);
            if(!VehicleSpace(b.Unit,next,course)||air&&!ClearsShip(b.Position,next))
            {
                WaitForLane(b,next+flat.Unit*115,68);
                return;
            }
            if(TrafficAhead(b,next,out var point,out double safe,driver,flat.Unit*(length/Math.Max(.001,dt)*Math.Min(1,b.RunUp/.42))))
            {
                WaitForLane(b,point,safe+10);return;
            }
            b.YieldSince=-1;
            b.Travel+=Across(next,b.Position);b.Position=next;
        }
    }

    private void WaitForLane(Base b,V obstruction,double radius)
    {
        if(b.YieldSince<0)b.YieldSince=Time;
        if(Time-b.YieldSince>.48&&Time>=b.RerouteAt)RouteAround(b,obstruction,radius);
    }
}
