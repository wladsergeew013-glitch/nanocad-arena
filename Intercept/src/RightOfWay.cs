namespace CadDustLab;
public sealed partial class Combat
{
    // At a single-lane cut the first driver already inside has priority.
    // If both shoulders are usable, choose the same driver regardless of
    // update order. Commit to one lay-by until the tail has cleared.
    private bool PullAside(Base b,double dt,Player? driver)
    {
        if(b.Unit==3)return false;
        if(b.GivePass==null)
        {
            if(Time<b.LookForGap)return false;
            b.LookForGap=Time+.18;
            var direction=Heading(b.Course);
            if((b.Route[b.Waypoint]-b.Position).Dot(direction)<87)return false;
            var cross=new V(-direction.Y,direction.X,0);
            for(int index=0;index<2&&b.GivePass==null;index++)
            foreach(var other in (index==0?home:rival).Vehicles)
            {
                if(other==b||other.Unit is 0 or 3||other.AirUntil>Time||other.GivePass!=null||
                   other.Stalled||other.Waypoint>=other.Route.Count||other==home&&Driving)continue;
                var relative=other.Position-b.Position;
                double length=relative.Dot(direction),span=Clearance(b.Unit)+Clearance(other.Unit);
                if(length<span+55||length>980||Math.Abs(relative.Dot(cross))>span*.57||
                   direction.Dot(Heading(other.Course))>-.91||
                   (other.Route[other.Waypoint]-other.Position).Dot(direction)>-80)continue;

                bool Room(Base v,V p,V towards)
                {
                    double angle=Math.Atan2(towards.Y,towards.X);
                    return VehicleSpace(v.Unit,Ride(v.Unit,p,angle),angle);
                }
                var throat=b.Position+direction*(length*.5);
                if(!Room(b,throat,direction)||
                   Room(b,throat+cross*(span*.65),direction)&&Room(b,throat-cross*(span*.65),direction))continue;
                // Do not yield through a wall or around an unseen bend.
                if(scene.Trace(CrewPosition(b.Unit,b.Position),CrewPosition(other.Unit,other.Position))<.999)continue;
                bool first=Math.Abs(direction.X)>Math.Abs(direction.Y)?direction.X>0:direction.Y>0;
                V PullOut(Base v,V dir,int sign)=>v.Position+dir*94+new V(dir.Y,-dir.X,0)*((span+55)*sign);
                bool Clear(Base v,V dir,V target)
                {
                    var path=(target-v.Position) with{Z=0};
                    var axis=path.Unit;
                    for(int i=1;i<=10;i++)if(!Room(v,v.Position+path*(i*.1),axis))return false;
                    return Room(v,target,dir);
                }
                if(first&&(Clear(other,direction*-1,PullOut(other,direction*-1,1))||
                    Clear(other,direction*-1,PullOut(other,direction*-1,-1))))continue;
                for(int sign=1;sign>=-1;sign-=2)
                {
                    var bay=PullOut(b,direction,sign);
                    if(!Clear(b,direction,bay))continue;
                    b.GivePass=other;b.PassEntry=b.Position+direction*116;b.PassBay=bay;b.PassAlong=direction;
                    b.PassLimit=Time+Math.Min(16,3+length/70);
                    b.Log.Bypasses++;
                    break;
                }
                if(b.GivePass!=null)break;
            }
        }
        if(b.GivePass is not {} lead)return false;
        var rel=lead.Position-b.Position;
        double safe=Clearance(lead.Unit)+Clearance(b.Unit);
        if(lead.Unit==0||lead.Stalled||Time>b.PassLimit||rel.Dot(b.PassAlong)<-safe*.82||
           Math.Abs(rel.Dot(new V(-b.PassAlong.Y,b.PassAlong.X,0)))>safe+175)
        {
            b.GivePass=null;b.YieldSince=-1;
            // Merge back onto the proven approach, not the closest lane
            // beyond the shoulder (it might be on the far side of the cut).
            if((b.Route[b.Waypoint]-b.PassEntry).Dot(b.PassAlong)>20)
                b.Route.Insert(b.Waypoint,b.PassEntry);
            else RouteAround(b);
            return true;
        }
        var towards=(b.PassBay-b.Position) with{Z=0};
        var axis=towards.Length<4?b.PassAlong:towards.Unit;
        double turn=Math.IEEERemainder(Math.Atan2(axis.Y,axis.X)-b.Course,Math.Tau);
        double course=b.Course+Math.Clamp(turn,-dt*2.7,dt*2.7);
        var point=Ride(b.Unit,b.Position,course);
        if(!VehicleSpace(b.Unit,point,course)||MeetsInfantry(b,point,course,null,default,out _,out _))
        {b.GivePass=null;return false;}
        b.Course=course;b.Position=point;b.Encounter=true;
        if(towards.Length<4){if(b.YieldSince<0)b.YieldSince=Time;return true;}
        if(Math.Abs(turn)>.54)return true;
        double move=Math.Min(towards.Length,dt*(b.Unit==1?160:96)*b.GearSet.Speed);
        int pieces=Math.Max(1,(int)Math.Ceiling(move/5));
        for(int i=0;i<pieces;i++)
        {
            var next=Ride(b.Unit,b.Position+axis*(move/pieces),course);
            if(!VehicleSpace(b.Unit,next,course)||TrafficAhead(b,next,out _,out _,driver))
            {b.GivePass=null;return false;}
            b.Travel+=Across(next,b.Position);b.Position=next;
        }
        return true;
    }
}
