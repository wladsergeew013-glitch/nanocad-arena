namespace CadDustLab;

// The first arc has the ship's current tangent. The straight leg shares a
// tangent with both circles, so the hull never snaps to face a new waypoint.
// Only these seven values travel to the second screen in a shared match.
public readonly record struct CruiserLeg(V Origin,double Heading,double Pitch,double Bank,double Start,double Bend,double Straight)
{
    internal const double Radius=CruiserView.OrbitRadius,Turn=Math.Tau/CruiserView.Orbit,Speed=Turn*Radius;
    private static V Normal(double yaw)=>new(-Math.Sin(yaw),Math.Cos(yaw),0);
    private static V Bow(double yaw)=>new(Math.Cos(yaw),Math.Sin(yaw),0);
    internal double ArrivalHeading=>Heading+Bend;
    private double Arc=>Math.Abs(Bend)*Radius;
    private double Span=>Arc+Straight;
    internal double Duration=>Math.Min(Span/Speed,.88+Span/515);
    internal double Arrival=>Start+Duration;
    private V Pivot=>Origin+Normal(Heading)*(Math.Sign(Bend)*Radius);
    private V OnArc(double angle)=>Pivot-Normal(angle)*(Math.Sign(Bend)*Radius);
    private V Join=>OnArc(ArrivalHeading);
    internal bool Valid(V mark,double launch)=>double.IsFinite(Origin.Length)&&Origin.Z is >=CruiserView.Altitude and <=CruiserView.Altitude+CruiserView.Rise&&
        Math.Abs(Heading)<=Math.PI&&Math.Abs(Bend)<=Math.Tau&&Math.Abs(Pitch)<=1&&Math.Abs(Bank)<=1&&
        Straight is >=0 and <16000&&Span>=1&&Start>=launch&&Arrival<launch+CruiserView.Exit&&
        AirPass.Span(Join+Bow(ArrivalHeading)*Straight+Normal(ArrivalHeading)*Radius,mark)<.01&&Clear();
    private bool Clear()
    {
        static bool Inside(V at)=>at.X>TacticalView.West+196&&at.X<TacticalView.East-196&&
            at.Y>TacticalView.South+196&&at.Y<TacticalView.North-196;
        if(!Inside(Origin)||!Inside(Join))return false;
        // Test the extrema on the actual arc, including turns near an edge.
        double low=Math.Min(Heading,ArrivalHeading),high=Math.Max(Heading,ArrivalHeading);
        for(double a=Math.Ceiling(low/(Math.PI/2))*Math.PI/2;a<high;a+=Math.PI/2)
            if(!Inside(OnArc(a)))return false;
        return true;
    }
    internal static CruiserLeg? Plan(AirFrame frame,V destination,double time)
    {
        double heading=Math.Atan2(frame.Forward.Y,frame.Forward.X);
        double pitch=Math.Asin(Math.Clamp(frame.Forward.Z,-1,1));
        double bank=Math.Atan2(frame.Across.Z,frame.Up.Z);
        CruiserLeg? best=null;
        for(int sign=1;sign>=-1;sign-=2)
        {
            V center=frame.Center+Normal(heading)*(sign*Radius);
            V delta=(destination-center) with{Z=0};
            double distance=delta.Length,lateral=(1-sign)*Radius;
            if(distance<Math.Max(lateral,1))continue;
            double entry=Math.Atan2(delta.Y,delta.X)-Math.Asin(lateral/distance);
            double bend=sign*((sign*(entry-heading)+2*Math.Tau)%Math.Tau);
            var leg=new CruiserLeg(frame.Center,heading,pitch,bank,time,bend,Math.Sqrt(distance*distance-lateral*lateral));
            if(leg.Clear()&&(best==null||leg.Span<best.Value.Span))best=leg;
        }
        return best;
    }
    internal (V Point,double Yaw,double Pitch,double Bank) Fly(double time)
    {
        double u=Math.Clamp((time-Start)/Duration,0,1);
        // Keep the patrol speed at both ends. Long crossings accelerate up
        // to cruising speed, short corrections continue at the orbit speed.
        double ease=u*u*(3-2*u),distance=Speed*Duration*u+(Span-Speed*Duration)*ease;
        double yaw=Heading+Math.Sign(Bend)*Math.Min(distance,Arc)/Radius;
        V at=distance<Arc?OnArc(yaw):Join+Bow(yaw)*(distance-Arc);
        double blend=Math.Min(1,(time-Start)/Math.Min(.84,Duration*.4));
        double roll=-Math.Sign(Bend)*.23*Math.Clamp((Arc-distance)/126,0,1);
        roll+=(-.153-roll)*Math.Clamp((u-.75)*4,0,1);
        return (at with{Z=Origin.Z+(CruiserView.Altitude-Origin.Z)*ease},yaw,Pitch*(1-blend),Bank+(roll-Bank)*blend);
    }
}

public sealed partial class Combat
{
    private bool BeginCruiserOrder()
    {
        if(cruiser is not {} ship||!ship.Commandable(Side,Time)||!Progression||!CanFight||MatchComplete)
        {
            Cue(Sound.Locked);
            Show("Нет доступного союзного крейсера","No allied cruiser available");
            return false;
        }
        // Keep the command map, selection and zoom underneath the chart.
        // The large chart initially fits the entire combat area.
        dragOrigin=null;dragTask=null;mapPanning=miniHeld=false;
        Scoped=false;callsOpen=true;callSlot=7;
        callPointer=StrikeSelection.FromChart(default(TacticalView).Plot(ship.Pose(Time).Center));
        strike=new(7,default,null,null,null,""){Redirect=ship.Id};
        AimStrike();Cue(Sound.Panel);
        return true;
    }
    private string PlanCruiserOrder(V mark,int id,out CruiserLeg? course,out bool blind)
    {
        course=null;blind=false;
        if(cruiser is not {} ship||ship.Id!=id||!ship.Commandable(Side,Time)||!Progression||!CanFight||MatchComplete)
            return Language.Pick("Крейсер недоступен","Cruiser no longer available");
        string issue=PatrolProblem(mark,Side,out blind,false);
        if(issue.Length!=0)return issue;
        if(AirPass.Span(mark,ship.Patrol)<36)return Language.Pick("Этот курс уже задан","Already assigned here");
        course=CruiserLeg.Plan(ship.Pose(Time),mark,Time);
        if(course is not {} path||!path.Valid(mark,ship.Started))
            return Language.Pick("Не успеет до отлёта","Too far before departure");
        return "";
    }
    private void RedirectCruiser()
    {
        if(!strike.Ready||strike.Course is not {} route||strike.From is not {} mark||
            cruiser is not {} ship||ship.Id!=strike.Redirect||!ship.Commandable(Side,Time))
        {Cue(Sound.Locked);return;}
        cruiser=ship with{Patrol=mark with{Z=64.03},Course=route};
        JournalEvent(FormattableString.Invariant($"Курс крейсера   {mark.X:0} {mark.Y:0}"));
        LeaveStrike(false);latchFire=true;
        Cue(Sound.Order);
        Show($"Крейсер меняет курс   /   {route.Duration:0.0} с",$"Cruiser rerouted   /   {route.Duration:0.0} s");
    }
}
