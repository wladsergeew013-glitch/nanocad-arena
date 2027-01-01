namespace CadDustLab;

// Local model space. The world renderer, hangar preview and emitter all use this pose.
internal readonly struct Mount
{
    internal readonly V Pivot,Along,Side,Up;
    internal readonly double Width,Span;
    private readonly int sample;
    internal const double HivePort=29;
    internal readonly double Port;
    internal static bool Hovercraft(int unit,bool east)=>east&&unit is 1 or 4;
    internal static double Hover(int unit,bool east)=>!east?0:unit==1?1.9:unit==4?1.19:0;
    internal Mount(int unit,bool east,int module,double course,double yaw,double pitch)
    {
        V z=new(0,0,1),forward=new(Math.Cos(course),Math.Sin(course),0);
        Pivot=unit switch
        {
            1=>forward*(east?-14:-5)+z*(east?14.8:22),
            2=>east?forward*-4+z*28:forward*-6+z*16.1,
            3=>forward*6-z*12,
            _=>forward*(east?-18.4:0)+z*(east?21.8:33)
        };
        Width=unit switch{1=>.76,3=>.7,4=>east?.97:.72,_=>east?.9:1};
        var flat=new V(Math.Cos(yaw),Math.Sin(yaw),0);
        Side=z.Cross(flat);
        Along=flat*Math.Cos(pitch)+z*Math.Sin(pitch);
        Up=Along.Cross(Side);
        if(Titan.Is(unit))
        {
            Pivot=Titan.Pivot(unit,forward);
            Width=1;Span=Titan.Span(unit);Port=Titan.Port(unit);sample=-2;
            return;
        }
        Span=module switch{2=>74,3=>28,1=>40,_=>54};
        sample=GalleryMesh.Sample(unit,east,module);
        Port=!east?0:unit switch{2=>HivePort,1=>18,4=>20,_=>0};
        if(sample>=0)
            Pivot+=z*(.594*GalleryMesh.Size*Width+.06);
        else Pivot+=z*(unit==3?-8:11)*Width;
    }
    internal V Local(double a,double b=0,double h=0)=>Pivot+(Along*a+Side*b+Up*h)*Width;
    internal V Tip(int module,int hand)=>Local(Span,sample==-2?hand*Port:Port!=0?hand*Port:sample>=0?hand*GalleryMesh.Offset(sample)*GalleryMesh.Size:
        module switch{0=>hand*6,1=>0,3=>hand*13,_=>0});
}
// Same support plane, bob and scale as the vehicle mesh. Convert in both
// directions so slopes change the model and the sight together.
internal readonly struct VehicleFrame
{
    private readonly V origin,x,y,z;
    private readonly double scale;
    internal VehicleFrame(Scene scene,int unit,bool east,V position,double course,double time,FlightPose air=default,bool gliding=false)
    {
        scale=Strongholds.Scale(unit);
        V center=position+new V(0,0,Strongholds.HullOffset(unit));
        V up=unit==3?air.Up(course):gliding?new V(0,0,1):WorldArt.GroundFrame(scene,unit,course,ref center);
        z=up.Z>0&&up.Z<=.99995?up:new V(0,0,1);
        x=new V(z.Z,0,-z.X).Unit;y=z.Cross(x);
        double wave=unit==3?2.5:Mount.Hover(unit,east);
        origin=center+z*(scale*wave*Math.Sin(time*2.7));
    }
    internal V Vector(V p)=>x*p.X+y*p.Y+z*p.Z;
    internal V World(V p)=>origin+Vector(p)*scale;
    internal V Local(V d)=>new(x.Dot(d),y.Dot(d),z.Dot(d));
}

public sealed partial class Combat
{
    private static double AngleTo(double from,double to)=>Math.IEEERemainder(to-from,Math.Tau);
    private VehicleFrame FrameFor(Base b,bool east)=>new(scene,b.Unit,east,b.Position,b.Course,Time,b.Air,b.Glide!=null);
    private bool Machine(Base b)=>Allied(b)?Side<0:Side>0;
    private static Mount Model(Base b,bool east)=>new(b.Unit,east,b.Module,b.Course,b.Azimuth,b.Elevation);
    private static double LowerLimit(int unit)=>unit==3?-Math.PI/2:unit==Titan.Colossus?-1.17:unit==Titan.Rampart?-.193:-.56;
    private static double UpperLimit(int unit,int module)=>unit==3||module==3?Math.PI/2:1.13;
    private static void Slew(Base b,double yaw,double pitch,double dt)
    {
        double step=dt*(Titan.Is(b.Unit)?1.62:b.Unit is 2 or 4?2.45:3.85);
        b.Azimuth=Math.IEEERemainder(b.Azimuth+Math.Clamp(AngleTo(b.Azimuth,yaw),-step,step),Math.Tau);
        b.Elevation+=Math.Clamp(Math.Clamp(pitch,LowerLimit(b.Unit),UpperLimit(b.Unit,b.Module))-b.Elevation,-step,step);
    }
    private static (double Yaw,double Pitch) AimAt(V d)
        =>(Math.Atan2(d.Y,d.X),Math.Atan2(d.Z,Math.Sqrt(d.X*d.X+d.Y*d.Y)));
    private static (double Yaw,double Pitch) RelativeAim(Base b,bool east,VehicleFrame frame,V point)
        =>AimAt(frame.Local(point-frame.World(Model(b,east).Pivot)));
    private void TurnHead(Base b,double dt)
    {
        if(b.LookUntil<=Time){Slew(b,b.Course,0,dt);return;}
        bool east=Machine(b);
        var aim=RelativeAim(b,east,FrameFor(b,east),b.Look);
        Slew(b,aim.Yaw,aim.Pitch,dt);
    }
    private bool Aligned(Base b,V point)
    {
        b.Look=point;b.LookUntil=Time+1.6;
        bool east=Machine(b);
        var frame=FrameFor(b,east);
        var aim=RelativeAim(b,east,frame,point);
        if(Math.Abs(AngleTo(b.Azimuth,aim.Yaw))>.085||Math.Abs(b.Elevation-aim.Pitch)>.085)return false;
        var rig=Model(b,east);
        V origin=frame.World(rig.Pivot),tip=frame.World(rig.Tip(b.Module,-b.Hand));
        return scene.Trace(origin,tip)>=.999&&scene.Trace(tip,point)>=.999;
    }
    private V Emit(Base b,bool east)
    {
        b.Burst=Time;b.Hand=-b.Hand;
        return FrameFor(b,east).World(Model(b,east).Tip(b.Module,b.Hand));
    }
}
