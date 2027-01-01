namespace CadDustLab;

// A finishing grip starts only on a confirmed lethal contact. It has no
// separate damage or reward timer. A non-lethal hit never takes control away.
public readonly record struct BreakPose(V Direction,V Hub,int Side)
{
    internal const double Split=.456, Release=.866;
    internal bool Caught=>Side!=0;
}

public sealed partial class Combat
{
    private static V GripHub(Base b,int slot,VehicleFrame frame,double age)
    {
        int side=slot==1?1:-1;
        V anchor=Hardpoint.Turn(Hardpoint.Center(4,false,slot),b.Course);
        var servo=b.Servos[slot-1];
        var pose=RamStroke.Latch(servo.Yaw,servo.Pitch,side,age);
        return frame.World(anchor+Hardpoint.Direction(b.Course+pose.Yaw,pose.Pitch)*(35.6+pose.Travel));
    }
    private void GripTick(Base b,int slot)
    {
        var s=b.Servos[slot-1];
        var caught=s.Gripped;
        if(caught==null)return;
        double age=Time-s.GripAt;
        if(caught.Alive||caught.Knock is not {} k||age<0||caught.DeadAt!=s.GripAt)
        {
            s.Gripped=null;
            return;
        }
        V point=GripHub(b,slot,FrameFor(b,false),Math.Min(age,BreakPose.Split));
        if(FireTrace(k.Hub,point,b,null)<.997)point=k.Hub;
        caught.Knock=k with{Hub=point};
        if(age<BreakPose.Split)return;
        s.Gripped=null;
        AddImpact(new(point,Time,true){Spark=true});
        AddImpact(new(point,Time,false){Pulse=true,Normal=k.Direction*(-1)});
        VehicleVoice(Sound.PowerFist,point,s.Personal,true);
    }
}

internal static partial class WorldArt
{
    private const int GripPiece=-18000;
    // Keep the actual chassis and its equipment during the knockdown.
    // Rotate the viewing position back into local space for face culling.
    private static IEnumerable<Patch> Knocked(Scene scene,ActorView actor,BreakPose hit,V eye,
        bool crowded,GeometryScratch? scratch)
    {
        double age=actor.FallAge;
        if(hit.Caught&&age>3.5)yield break;
        var origin=actor.Eye-Z*24;
        var forward=new V(hit.Direction.X,hit.Direction.Y,0).Unit;
        if(forward.Length<.5)forward=new V(0,1,0);
        V side=forward.Cross(Z);
        double part=hit.Caught?Math.Max(0,age-BreakPose.Split):age;
        double crush=hit.Caught?RamStroke.Ease(Math.Min(age,BreakPose.Split)/BreakPose.Split):0;
        double fall=RamStroke.Ease(part/(hit.Caught?.58:.476));
        V center=hit.Caught?origin+(hit.Hub-origin)*RamStroke.Ease(age/.114):origin;
        double tilt=hit.Caught?-.79*crush:0;
        tilt+=(1.535-tilt)*fall;
        double arc=part<.5?4*part*(.5-part):0;
        var foot=Ground(scene,actor.Eye-Z*64,out _);
        if(hit.Caught)foot=Ground(scene,new V(center.X,center.Y,foot.Z),out _);
        var drift=forward*(hit.Caught?25:17);
        var clear=scene.Trace(foot+Z*14,foot+Z*14+drift*2.9);
        if(clear<1)drift*=Math.Max(0,clear-.19);
        double rise=hit.Caught?13:12;
        center+=(foot+Z*rise-center)*fall+drift*fall+Z*(arc*(hit.Caught?25:16)+
            (part>.5&&part<.65?Math.Sin(Math.PI*(part-.5)/.15)*2.1:0));
        V front=forward*Math.Cos(tilt)-Z*Math.Sin(tilt);
        V top=Z*Math.Cos(tilt)+forward*Math.Sin(tilt);
        var localEye=origin+forward*(eye-center).Dot(front)+side*(eye-center).Dot(side)+Z*(eye-center).Dot(top);
        int id=-2000-actor.Id;
        if(age>.18)
            foreach(var shade in Pool(foot+drift*fall+Z*.16,side,forward,id,actor.Id&15,7+fall*11,true,false))
                yield return shade;
        bool near=!crowded&&age<1&&(center-eye).Length<358;
        var body=Soldier(actor with{Hit=false,Speed=0,Working=false,Throw=default,Carry=1},localEye,null,false,near,scratch);
        foreach(var face in body)
        {
            int limb=GripPiece-face.FaceId;
            V move=default;
            if(hit.Caught&&part>0&&limb is >=1 and <=4)
            {
                bool arm=limb<=2;
                int sign=(limb&1)==0?1:-1;
                double spread=1-Math.Pow(Math.Max(0,1-part/.61),2);
                move=side*(sign*spread*(arm?28:17))+forward*(spread*(arm?16:-19))
                    +Z*(arc*(arm?49:18)+fall*(arm?2:1));
            }
            var points=face.Points;
            for(int i=0;i<points.Length;i++)
            {
                V q=points[i]-origin;
                points[i]=center+move+front*q.Dot(forward)+side*q.Dot(side)+top*q.Z;
            }
            var patch=scratch?.Facet(points,face.Color,id)??new(points,face.Color,FaceId:id);
            patch.Finish=face.Finish;
            yield return patch;
        }
    }
}