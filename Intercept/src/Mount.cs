namespace CadDustLab;

// Local model space. The world renderer, hangar preview and emitter all use this pose.
internal readonly struct Mount
{
    internal readonly V Pivot,Along,Side,Up;
    internal readonly double Width,Span;
    internal Mount(int unit,bool east,int module,double course,double yaw,double pitch)
    {
        V z=new(0,0,1),forward=new(Math.Cos(course),Math.Sin(course),0);
        Pivot=unit switch
        {
            1=>forward*(east?-11:-5)+z*(east?20:22),
            2=>east?forward*-4+z*28:forward*-6+z*11,
            3=>forward*6-z*12,
            _=>forward*(east?-5:0)+z*(east?30:33)
        };
        Width=unit switch{1=>.76,3=>.7,4=>east?.97:.72,_=>east?.9:1};
        var flat=new V(Math.Cos(yaw),Math.Sin(yaw),0);
        Side=z.Cross(flat);
        Along=flat*Math.Cos(pitch)+z*Math.Sin(pitch);
        Up=Along.Cross(Side);
        Span=module switch{2=>74,3=>28,1=>40,_=>54};
        Pivot+=z*(unit==3?-8:11)*Width;
    }
    internal V Local(double a,double b=0,double h=0)=>Pivot+(Along*a+Side*b+Up*h)*Width;
    internal V Tip(int module,int hand)=>Local(Span,module switch{0=>hand*6,1=>0,3=>hand*13,_=>0});
}
public sealed partial class Combat
{
    private static double AngleTo(double from,double to)=>Math.IEEERemainder(to-from,2*Math.PI);
    private void TurnHead(Base b,double dt)
    {
        double yaw=b.Course,pitch=0;
        if(b.LookUntil>Time)
        {
            var d=b.Look-UnitCenter(b);
            yaw=Math.Atan2(d.Y,d.X);
            pitch=Math.Clamp(Math.Atan2(d.Z,Math.Sqrt(d.X*d.X+d.Y*d.Y)),-.36,1.05);
        }
        double step=dt*(b.Unit is 2 or 4?2.45:3.85);
        b.Azimuth+=Math.Clamp(AngleTo(b.Azimuth,yaw),-step,step);
        b.Elevation+=Math.Clamp(pitch-b.Elevation,-step,step);
    }
    private bool Aligned(Base b,V point)
    {
        b.Look=point;b.LookUntil=Time+1.6;
        var d=point-UnitCenter(b);
        return Math.Abs(AngleTo(b.Azimuth,Math.Atan2(d.Y,d.X)))<.14;
    }
    private V Emit(Base b,bool east)
    {
        b.Burst=Time;b.Hand=-b.Hand;
        V center=UnitCenter(b),z=new(0,0,1),up=default;
        if(b.Unit!=3)up=WorldArt.GroundFrame(scene,b.View(east,Time),ref center);
        double wave=b.Unit==3?2.5:b.Unit==1&&east?1.9:0;
        V p=new Mount(b.Unit,east,b.Module,b.Course,b.Azimuth,b.Elevation).Tip(b.Module,b.Hand)+z*(wave*Math.Sin(Time*2.7));
        if(up.Z>0&&up.Z<=.99995)
        {
            V x=new V(up.Z,0,-up.X).Unit;
            p=x*p.X+up.Cross(x)*p.Y+up*p.Z;
        }
        var end=center+p*Strongholds.Scale(b.Unit);
        double clear=scene.Trace(center,end);
        return clear>=.999?end:center+(end-center)*Math.Max(0,clear-.02);
    }
}
