namespace CadDustLab;

public sealed partial class Combat
{
    // One oriented hull for projectile segments and infantry. Z is world height,
    // the vehicle pivot is in eye coordinates and the feet are below that pivot.
    private readonly struct Bounds3
    {
        private readonly V center,front,right;
        private readonly double length,width,z0,z1;
        public Bounds3(int type,V location,double yaw)
        {
            center=location;front=Heading(yaw);right=new(-front.Y,front.X,0);
            length=Titan.Is(type)?Titan.Length(type):type==1?69:type==3?91:87;
            width=Titan.Is(type)?Titan.Width(type):type==1?43:type==3?76:62;
            z0=location.Z+(type!=3||location.Z<=76?-64:Strongholds.HullOffset(type)-24);
            z1=location.Z+Strongholds.HullOffset(type)+(Titan.Is(type)?Titan.Height(type):9+(type==1?38:type==3?33:56));
        }
        public double Trace(V start,V end)=>Trace(start,end,out _);
        public double Trace(V start,V end,out V normal)
        {
            var a=start-center;var path=end-start;
            V contact=default;
            double lo=0,hi=1;
            bool Clip(double value,double move,double radius,V axis)
            {
                if(Math.Abs(move)<1e-8)return Math.Abs(value)<=radius;
                double x=(-radius-value)/move,y=(radius-value)/move;
                if(Math.Min(x,y)>lo){lo=Math.Min(x,y);contact=move<0?axis:axis*(-1);}
                hi=Math.Min(hi,Math.Max(x,y));return hi>=lo;
            }
            bool intersects=Clip(a.Dot(front),path.Dot(front),length,front)&&Clip(a.Dot(right),path.Dot(right),width,right)&&
                Clip(start.Z-(z0+z1)*.5,path.Z,(z1-z0)*.5,new V(0,0,1));
            normal=contact;
            return intersects?lo:1;
        }
        // Separate the two floor footprints on all four rectangle axes.
        public bool Overlaps(ShelterWall wall)
        {
            if(wall.Low.Z>=z1||wall.High.Z<=z0)return false;
            V d=(wall.Low+wall.High)*.5-center,e=(wall.High-wall.Low)*.5;
            return Math.Abs(d.X)<e.X+length*Math.Abs(front.X)+width*Math.Abs(right.X)&&
                Math.Abs(d.Y)<e.Y+length*Math.Abs(front.Y)+width*Math.Abs(right.Y)&&
                Math.Abs(d.Dot(front))<length+e.X*Math.Abs(front.X)+e.Y*Math.Abs(front.Y)&&
                Math.Abs(d.Dot(right))<width+e.X*Math.Abs(right.X)+e.Y*Math.Abs(right.Y);
        }
        // Positive only when a standing/crouched actor intersects the hull.
        public double Depth(V eye,bool duck=false)
        {
            if(eye.Z+7<=z0||eye.Z-(duck?30:64)>=z1)return 0;
            V d=eye-center;
            double x=Math.Abs(d.Dot(front))-length,y=Math.Abs(d.Dot(right))-width;
            double xy=x>0&&y>0?Math.Sqrt(x*x+y*y):Math.Max(x,y);
            return 15-xy;
        }
        public double ClosingSpeed(V eye,V velocity)
        {
            V d=eye-center;
            double x=d.Dot(front),y=d.Dot(right);
            V normal=front*(x-Math.Clamp(x,-length,length))+right*(y-Math.Clamp(y,-width,width));
            return normal.Length<.001?0:Math.Max(0,velocity.Dot(normal.Unit));
        }
    }
    private static double VehicleHit(V from,V end,Base chassis)=>VehicleHit(from,end,chassis,out _);
    private static double VehicleHit(V from,V end,Base chassis,out V normal)
    {
        if(Titan.Is(chassis.Unit))return HeavyContact(from,end,chassis,out normal);
        if(chassis.Unit==3&&chassis.Air!=default)
        {
            // Trace in the same tilted frame used for the visible wings and gun.
            V up=chassis.Air.Up(chassis.Course);
            if(up.Z<=.99995)
            {
                V x=new V(up.Z,0,-up.X).Unit,y=up.Cross(x),center=UnitCenter(chassis);
                V Level(V p)
                {
                    var d=p-center;
                    return center+new V(d.Dot(x),d.Dot(y),d.Dot(up));
                }
                double t=new Bounds3(chassis.Unit,chassis.Position,chassis.Course).Trace(Level(from),Level(end),out var n);
                normal=x*n.X+y*n.Y+up*n.Z;
                return t;
            }
        }
        return new Bounds3(chassis.Unit,chassis.Position,chassis.Course).Trace(from,end,out normal);
    }
    private Base? FirstHull(V from,V to,ref double limit,Base? shooter=null,Base? target=null)
    {
        if(Demolition)return null;
        Base? first=null;
        for(int i=0;i<2;i++)foreach(var v in (i==0?home:rival).Vehicles)
        {
            if(v.Unit==0||v.AirUntil>Time||v==shooter||v==target)continue;
            var c=v.Position;
            double radius=Titan.Is(v.Unit)?212:120;
            if(c.X<Math.Min(from.X,to.X)-radius||c.X>Math.Max(from.X,to.X)+radius||
               c.Y<Math.Min(from.Y,to.Y)-radius||c.Y>Math.Max(from.Y,to.Y)+radius)continue;
            double f=VehicleHit(from,to,v);
            if(f<limit){limit=f;first=v;}
        }
        return first;
    }
    private double FireTrace(V from,V to,Base? shooter=null,Base? target=null)
    {
        double f=scene.Trace(from,to);
        FirstHull(from,to,ref f,shooter,target);
        return f;
    }
    internal bool FootBlocked(V from,V to,bool duck=false,bool atStation=false)
    {
        if(Demolition)return false;
        if(!atStation&&(postsInPlay.Count!=0||posts.Count!=0)&&StationBody(from,to,duck))return true;
        for(int i=0;i<2;i++)foreach(var v in (i==0?home:rival).Vehicles)
        {
            double extent=Titan.Is(v.Unit)?213:136;
            if(v.Unit==0||v.AirUntil>Time||Math.Abs(v.Position.X-to.X)>extent||Math.Abs(v.Position.Y-to.Y)>extent)continue;
            var box=new Bounds3(v.Unit,v.Position,v.Course);
            double depth=box.Depth(to,duck);
            if(depth<=0)continue;
            double prior=box.Depth(from,duck);
            // Allow an actor displaced into a chassis to take the shortest way out.
            if(depth<prior-.0001||depth<=prior&&Across(to,v.Position)>Across(from,v.Position)+.0001)continue;
            return true;
        }
        return false;
    }
    private static int CollisionPower(int unit,double normalSpeed,double gearing)
    {
        if(unit is not(1 or 2 or 4 or Titan.Rampart or Titan.Colossus))return 0;
        double fraction=normalSpeed/Math.Max(1,MaxVelocity(unit)*gearing);
        if(fraction<=.42)return 0;
        return (int)Math.Round((unit==1?94:113)*Math.Clamp((fraction*fraction-.1764)/.8236,0,1.35));
    }
    private void Ram(Base v,Bot? victim,Player? driver,V eye,V velocity,Bounds3 box)
    {
        if(driver==null||v.Unit==3||Time<v.BumperUntil)return;
        bool personal=v==home&&Driving;
        if(victim!=null?victim.IsCt==(Allied(v)?Side<0:Side>0):Allied(v))return;
        int raw=CollisionPower(v.Unit,box.ClosingSpeed(eye,velocity),v.GearSet.Speed);
        if(raw<=0)return;
        v.BumperUntil=Time+.85;
        var source=UnitCenter(v);
        string label=Language.Pick("Наезд","Collision");
        if(victim==null)
        {
            HurtPlayer(raw,driver,source,DamageType.Collision);
            if(Dead){FocusVehicle(v,Language.Pick("Таран","Ramming"));if(v.Driver is {} bot){bot.Kills++;Earn(bot);}Record(v.Driver?.Id??-1,0,Side>0,label);}
        }
        else
        {
            Damage(victim,raw,personal,eye-new V(0,0,26),v.Driver,label,source:source,shotModules:default(Module),impact:DamageType.Collision);
            if(!victim.Alive&&v.Driver!=null)v.Driver.Kills++;
        }
        Cue(Sound.Heavy);
        JournalEvent(label+" · "+ChassisName(v.Unit,Allied(v)?Side<0:Side>0,Language)+" → #"+(victim?.Id??0));
    }
}
