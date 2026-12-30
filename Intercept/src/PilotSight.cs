namespace CadDustLab;
public enum DriveTracking { Offline, Turning, Limit, Cover, Ready, Scan, Locked, Flight, Range, WrongTarget }
public readonly record struct PilotSight(DriveTracking State,V Point,double Pitch,double Low,double High,double Offset)
{
    public double Meters {get;init;}=0;
    public double Limit {get;init;}=0;
}

public sealed partial class Combat
{
    private PilotSight sight;
    private enum ContactKind { World, Unit, Actor, Cruiser }
    private readonly record struct PilotContact(V Point,V Normal,ContactKind Kind,int Index,Bot? Actor,Base? Vehicle);

    // Query once per input sample. Only the committed pulse can change the world.
    private PilotContact Focus(V eye,V end)
    {
        var hit=FirstContact(eye,end,Side,null,eye,null,1,1,true,vehicle:home,fromVehicle:true);
        var kind=hit.Kind switch
        {
            MossTarget.Hull=>ContactKind.Unit,
            MossTarget.Actor=>ContactKind.Actor,
            MossTarget.Cruiser=>ContactKind.Cruiser,
            _=>ContactKind.World
        };
        return new(eye+(end-eye)*hit.Fraction,hit.Normal,kind,hit.Id,hit.Victim,hit.Vehicle);
    }
    private PilotSight Reading(DriveTracking state,V point)=>
        new(state,point,home.Elevation,LowerLimit(home.Unit),UpperLimit(home.Unit,home.Module),AngleTo(home.Course,home.Azimuth));

    private void TrackPrimary(PilotContact target,double dt,bool fire)
    {
        bool east=Side<0;
        var frame=FrameFor(home,east);
        var requested=RelativeAim(home,east,frame,target.Point);
        home.Look=target.Point;home.LookUntil=Time+.2;
        Slew(home,requested.Yaw,requested.Pitch,dt);
        var rig=Model(home,east);
        V pivot=frame.World(rig.Pivot);
        V axis=frame.Vector(rig.Along);
        V tip=frame.World(rig.Tip(home.Module,-home.Hand));
        V delta=target.Point-pivot;
        double depth=delta.Length;
        bool limit=requested.Pitch<LowerLimit(home.Unit)||requested.Pitch>UpperLimit(home.Unit,home.Module);
        bool moving=Math.Abs(AngleTo(home.Azimuth,requested.Yaw))>.0001||
                    Math.Abs(requested.Pitch-home.Elevation)>.0001;
        if(limit||moving||EntryLeft>0)
        {
            V line=axis*Math.Clamp(depth,115,home.GearSet.Cannon(home.Unit,east)?home.GearSet.Reach:FlightRules.Primary(home.Unit));
            sight=Reading(limit?DriveTracking.Limit:DriveTracking.Turning,pivot+line*FireTrace(pivot,pivot+line,home));
            return;
        }

        // A chase view can see over an obstacle the vehicle has not cleared.
        double clear=FireTrace(pivot,tip,home,target.Vehicle);
        if(clear<.999||delta.Dot(axis)<(tip-pivot).Dot(axis)+.01)
        {
            sight=Reading(DriveTracking.Cover,pivot+(tip-pivot)*clear);return;
        }
        bool cannon=home.GearSet.Cannon(home.Unit,east);
        double length=(target.Point-tip).Length;
        bool beyond=cannon&&length>home.GearSet.Reach;
        V endpoint=beyond?tip+(target.Point-tip).Unit*home.GearSet.Reach:target.Point;
        double stop=FireTrace(tip,endpoint,home,target.Kind==ContactKind.Unit?target.Vehicle:null);
        if(stop<.998)
        {
            sight=Reading(DriveTracking.Cover,tip+(endpoint-tip)*stop);return;
        }
        sight=Reading(beyond?DriveTracking.Range:DriveTracking.Ready,endpoint);
        if(cannon)sight=sight with{Meters=Math.Min(length,home.GearSet.Reach)/36,Limit=home.GearSet.Reach/36};
        else if(home.Unit is 1 or 3)sight=sight with{Meters=length/36,Limit=FlightRules.WeaponRange/36};
        if(fire&&Time>=home.NextAttack)CabinPulse(target);
    }

    private void TrackAuto()
    {
        if(home.Seeker is {} spark){sight=Reading(DriveTracking.Flight,spark);return;}
        if(home.LookUntil<=Time||Time<home.NextAttack)
        {
            sight=Reading(DriveTracking.Scan,default);return;
        }
        var frame=FrameFor(home,Side<0);
        var rig=Model(home,Side<0);
        V pivot=frame.World(rig.Pivot);
        if(home.Lock>0)sight=Reading(DriveTracking.Locked,home.Look);
        else sight=Reading(DriveTracking.Turning,pivot+frame.Vector(rig.Along)*(home.Look-pivot).Length);
    }
}
