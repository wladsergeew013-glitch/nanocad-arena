namespace CadDustLab;

// The run, pylon positions, bomb arcs, audio cues and blast schedule all use
// the same clock, including when a guest misses a frame. X points forward.
public readonly partial record struct AirPass
{
    internal const double Fall=.96,Speed=564,PullAway=1.6;
    internal const double ClusterRing=218,ChargeRadius=211,VehicleRadius=237;
    internal V Heading=>Line&&Span(From,To)>1?((To-From) with{Z=0}).Unit:new V(Side,.19*Side,0).Unit;
    internal V Wing=>new(-Heading.Y,Heading.X,0);
    private double Run(int i)=>(Impacts[i]-Impacts[0]).Dot(Heading);
    internal double When(int i)=>At+Run(i)/Speed;
    internal double Last=>When(Impacts.Length-1);
    internal double Rush=>At-Fall-.27;
    internal double Released(int i)=>When(i)-Fall;

    internal AirFrame Jet(double now)
    {
        var f=Heading;var r=Wing;
        // Dive into a straight, level delivery corridor, then bank away.
        // Match horizontal velocity and pitch at both ends of that corridor.
        double approach=Math.Min(0,now-(At-Fall)),escape=Math.Max(0,now-(Last-.39));
        double turn=Side*(Line?1:-1),bend=turn*(44*approach*approach+96*escape*escape);
        double rate=turn*(88*approach+192*escape);
        double along=(Impacts[0]-From).Dot(f)+(now-At)*Speed+58;
        // Clear the highest port crane, including the loaded wingtip in a turn.
        double height=812+85*approach*approach+128*escape*escape;
        var center=(From+f*along+r*bend) with{Z=height};
        var velocity=f*Speed+r*rate;
        double bank=turn*Math.Clamp(-.28*approach+.69*escape,0,.91);
        return AirFrame.At(center,Math.Atan2(velocity.Y,velocity.X),
            Math.Atan2(170*approach+256*escape,velocity.Length),bank);
    }
    // Six release rails on each wing. Alternate the sides on a straight
    // run and load the two halves of the cluster on their own side.
    internal static V Rack(AirFrame plane,int i)=>plane.Point(i%4<2?9:-28,
        (i%2==0?1:-1)*(45+15*(i/4)),-16);
    internal V Bomb(int i,double now)
    {
        var t0=Released(i);
        var rack=Rack(Jet(t0),i);
        if(now<=t0)return rack;
        if(now>=When(i))return Impacts[i];
        double u=(now-t0)/Fall;
        V correction=Impacts[i]-rack-Heading*(Speed*Fall);
        // Initial forward speed comes from the jet. The fins spread the
        // charges out laterally while the vertical fall accelerates.
        double guide=u*u*(3-2*u);
        return rack+Heading*(Speed*Fall*u)+(correction with{Z=0})*guide+
            new V(0,0,correction.Z*(.085*u+.915*u*u));
    }
}

public sealed partial record CombatSnapshot
{
    public AirPass[] Departing {get;init;}=Array.Empty<AirPass>();
}

public sealed partial class Combat
{
    // Egress is scenery only. A finished run never locks out another call,
    // pulses a warning, damages a target or risks a second ticket charge.
    private readonly List<AirPass> departing=new(4);
    private void LeaveAirspace(AirPass pass)
    {
        if(Time>=pass.Last+AirPass.PullAway)return;
        if(departing.Count==4)departing.RemoveAt(0);
        departing.Add(pass);
    }
    private void ExpireFlyovers()
    {
        for(int i=departing.Count-1;i>=0;i--)
            if(Time>=departing[i].Last+AirPass.PullAway)departing.RemoveAt(i);
    }
}
