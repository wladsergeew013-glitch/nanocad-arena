namespace CadDustLab;

public readonly record struct FlightPose(double Pitch,double Bank,double Climb)
{
    internal V Up(double yaw)=>AirFrame.At(default,yaw,Pitch,Bank).Up;
    internal bool Valid=>Math.Abs(Pitch)<=.52&&Math.Abs(Bank)<=.66&&Math.Abs(Climb)<=390;
}

public sealed partial class Combat
{
    private V? landingPad;
    private int flightZoom;
    private int Magnification=>Driving&&home.Unit==3?1<<flightZoom:1;
    private const double LiftRate=275,Acceleration=685;
    private const int InterceptOrder=ServiceOrder+1;
    private static double CruiseHeight(Base b)=>FlightRules.Deck+36*
        (b.Assignment==InterceptOrder||b.Module==3?39:b.Module==1?14:22);

    private bool ShipConflict(V anchor,out double level)
    {
        level=0;
        if(cruiser is not {Hull:>0} c)return false;
        // Look ahead through a fast crossing. A hovering aircraft also has
        // to make way for a ship coming from behind it.
        V center=anchor+new V(0,0,Strongholds.HullOffset(3));
        if(Across(center,c.Pose(Time).Center)>770)return false;
        for(int i=0;i<4;i++)
        {
            var frame=c.Pose(Time+i*.18);
            var offset=frame.Local(center);
            if(Math.Abs(offset.X)>325||Math.Abs(offset.Y)>236||Math.Abs(offset.Z)>176)continue;
            level=frame.Center.Z-Strongholds.HullOffset(3)+(offset.Z<0?-221:221);
            return true;
        }
        return false;
    }
    private bool ClearsShip(V source,V next)
    {
        if(cruiser is not {Hull:>0} c)return true;
        var frame=c.Pose(Time);
        V h=new(0,0,Strongholds.HullOffset(3));
        double Gap(V p)
        {
            V d=frame.Local(p+h);
            return Math.Max(Math.Max(Math.Abs(d.X)/251,Math.Abs(d.Y)/155),Math.Abs(d.Z)/106);
        }
        double gap=Gap(next);
        return gap>1||gap>=Gap(source);
    }

    private bool LiftAircraft(Base b,double dt,double manual,double? altitude,double yawRate)
    {
        if(dt<=0)return true;
        if(ShipConflict(b.Position,out double avoidance))altitude=avoidance;
        double gap=(altitude??b.Position.Z)-b.Position.Z;
        double top=LiftRate*(b==home&&Driving?1:.86);
        double velocity=altitude.HasValue?Math.Sign(gap)*Math.Min(top,Math.Sqrt(2*Acceleration*Math.Abs(gap))):top*manual;
        double climb=ApproachSpeed(b.Air.Climb,velocity,Acceleration*dt);
        double lift=climb*dt;
        if(altitude.HasValue&&Math.Sign(gap)==Math.Sign(lift)&&Math.Abs(lift)>Math.Abs(gap))lift=gap;
        double z=Math.Clamp(b.Position.Z+lift,FlightRules.Deck,FlightCeiling);
        int pieces=Math.Max(1,(int)Math.Ceiling(Math.Abs(z-b.Position.Z)/6));
        bool clear=true;
        var start=b.Position;
        for(int i=1;i<=pieces&&Math.Abs(z-start.Z)>.00001;i++)
        {
            var p=start with{Z=i==pieces?z:start.Z+(z-start.Z)*i/pieces};
            if(!VehicleSpace(3,p,b.Course)||!ClearsShip(b.Position,p)||MeetsInfantry(b,p,b.Course,null,default,out _,out _))
            {clear=false;break;}
            b.Position=p;
        }
        if(!clear||b.Position.Z>=FlightCeiling||b.Position.Z<=FlightRules.Deck||
            altitude.HasValue&&Math.Abs(b.Position.Z-altitude.Value)<.001)climb=0;
        double free=Math.Clamp((b.Position.Z-76)/105,0,1);
        double pitch=.41*(climb/LiftRate)*free;
        double bank=-.52*Math.Clamp(yawRate/2.1,-1,1)*free;
        b.Air=new(ApproachSpeed(b.Air.Pitch,pitch,dt*1.12),ApproachSpeed(b.Air.Bank,bank,dt*1.55),climb);
        return clear;
    }

    private void RequestLanding()
    {
        if(landingPad.HasValue){CancelLanding();return;}
        if(!scene.TryWalk(home.Position,default,out var deck,FlightCeiling+32)||
           !VehicleSpace(3,deck,home.Course)||!ParkingClear(3,deck,home)||
           (scene.Navigation.Nearest(deck).Closest(deck)-deck).Length>40||ExitPoint(deck,home.Course,3)==null)
        {
            Show("Под вами препятствие. Сместитесь к открытой площадке","Move over open ground to exit");
            return;
        }
        for(double z=deck.Z+24;z<home.Position.Z;z+=24)
            if(!VehicleSpace(3,deck with{Z=z},home.Course))
            {Show("Посадке мешает здание","Building blocks descent");return;}
        landingPad=deck;driveSpeed=0;flightZoom=0;Cue(Sound.Order);
        Show("Посадка   /   F или движение для отмены","Landing   /   F or move to abort");
    }
    private void CancelLanding()
    {
        landingPad=null;
        Show("Посадка отменена","Landing aborted");
    }
}
