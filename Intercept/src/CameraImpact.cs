namespace CadDustLab;

// Move the world around the optical axis. The forward vector, shot ray and
// reticle never diverge, and a recording has the same motion at any frame rate.
internal readonly record struct CameraImpact(double Roll,double Magnification)
{
    internal static CameraImpact Sample(CombatSnapshot g,V eye,V right)
    {
        if(g.ShakePercent<=0||g.Menu>=0||g.Dead||g.Score||g.Paused||g.Calls.Open||
           g.Tools.Open||g.Wheel.Open||g.MatchComplete)return default;
        double roll=0,zoom=0;
        void Hit(V center,double age,double reach,double force,int phase)
        {
            if(age<0||age>.61)return;
            V d=center-eye;
            double distance=d.Length;
            if(distance>=reach)return;
            // Small delay between a distant flash and the pressure wave.
            double t=age-distance/11600;
            if(t<=0||t>=.54)return;
            double u=distance/reach;
            double amplitude=(1-u)*(1-u)*force*Math.Exp(-6.3*t)*(1-t/.54);
            double sign=Math.Abs(d.Dot(right))<12?((phase&1)==0?1:-1):Math.Sign(d.Dot(right));
            roll+=sign*amplitude*(Math.Sin(t*39)+.24*Math.Sin(t*74));
            zoom+=amplitude*(Math.Sin(t*31)+.17*Math.Sin(t*81));
        }
        foreach(var b in g.Bursts)
        {
            double range=b.Air?680:b.Radius>0?Math.Clamp(2.4*b.Radius,365,705):b.Rocket?440:302;
            Hit(b.Center,g.Time-b.Start,range,b.Air?1.38:b.Radius>0?1.25:b.Rocket?1:.64,b.Id);
        }
        foreach(var e in g.Effects)if(e.Pulse)Hit(e.Position,g.Time-e.Time,205,1.66,0);
        foreach(var pulse in g.Slams)Hit(pulse.Origin,pulse.Age,785,2.4,1);
        if(g.Landing is {} wave)Hit(wave.Origin,wave.Age,387,1.51,0);
        foreach(var w in g.Wrecks)if(w.Age<.61)Hit(w.Point,w.Age,516,1.1,1);
        // Long-range sights and enclosed seats damp the motion. One salvo
        // cannot add the full displacement of every bomb to a single frame.
        double gain=Math.Clamp(g.ShakePercent,0,100)*.01*(g.Scoped?.48:g.Drive.Active?.76:1);
        return new(.037*gain*Math.Tanh(roll),.052*gain*Math.Tanh(zoom));
    }
    internal void Apply(ref V right,ref V up,ref double focal)
    {
        if(Roll==0&&Magnification==0)return;
        double c=Math.Cos(Roll),s=Math.Sin(Roll);
        (right,up)=(right*c+up*s,up*c-right*s);
        focal*=1+Magnification;
    }
}

public sealed partial record CombatSnapshot
{
    public int ShakePercent {get;init;}=Combat.StandardShake;
}
public sealed partial class Combat
{
    internal const int StandardShake=70;
    internal int ShakePercent {get;private set;}=StandardShake;
    private void CycleShake()
    {
        ShakePercent=ShakePercent switch{0=>35,35=>70,70=>100,_=>0};
        ControlsChanged?.Invoke();
    }
}