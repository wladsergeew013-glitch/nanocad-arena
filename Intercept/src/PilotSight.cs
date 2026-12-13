namespace CadDustLab;
public enum DriveTracking { Offline, Turning, Limit, Cover, Ready, Scan, Locked, Flight }
public readonly record struct PilotSight(DriveTracking State,V Point,double Pitch,double Low,double High,double Offset);

public sealed partial class Combat
{
    private PilotSight sight;
    private enum ContactKind { World, Unit, Actor, Base, Flag, Factory, Post, Station }
    private readonly record struct PilotContact(V Point,V Normal,ContactKind Kind,int Index,Bot? Actor,Base? Vehicle);

    // Query once per input sample. Only the committed pulse can change the world.
    private PilotContact Focus(V eye,V end)
    {
        double t=scene.Trace(eye,end,out var normal);
        ContactKind kind=ContactKind.World;
        int n=0;Bot? actor=null;Base? vehicle=null;
        void Pick(double at,ContactKind key,int id=0,Bot? person=null,Base? ride=null)
        {
            if(at<0||at>=1||at>t+.000001)return;
            t=at;kind=key;n=id;actor=person;vehicle=ride;
        }
        foreach(var unit in rival.Vehicles)
            if(unit.Unit!=0&&unit.AirUntil<=Time)Pick(VehicleHit(eye,end,unit),ContactKind.Unit,ride:unit);
        foreach(var b in Bots)
            if(b.Enemy&&b.Alive)Pick(HitBox(eye,end,b.Eye),ContactKind.Actor,person:b);
        Pick(Strongholds.Intersect(eye,end,Side>0),ContactKind.Base);
        foreach(var s in sectors)
            if(s.Hull>0&&s.Owner!=Side)Pick(HitBox(eye,end,s.Center+new V(0,0,29)),ContactKind.Flag,s.Id);
        if(Side>0&&factory is {} site)Pick(HitBox(eye,end,site),ContactKind.Factory);
        if(Side<0)for(int i=0;i<posts.Count;i++)
            if(posts[i].Hull>0)Pick(HitBox(eye,end,posts[i].Position),ContactKind.Post,i);
        int station=TraceStation(eye,end,ref t);
        if(station>=0){kind=ContactKind.Station;n=station;}
        return new(eye+(end-eye)*t,normal,kind,n,actor,vehicle);
    }
    private PilotSight Reading(DriveTracking state,V point)=>
        new(state,point,home.Elevation,LowerLimit(home.Unit),UpperLimit,AngleTo(home.Course,home.Azimuth));

    private void TrackView(GameInput input,double dt)
    {
        var direction=Hardpoint.Direction(Math.PI/2-chase.Yaw,chase.Pitch);
        var target=Focus(chase.Eye,chase.Eye+direction*1640);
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
        bool limit=requested.Pitch<LowerLimit(home.Unit)||requested.Pitch>UpperLimit;
        bool moving=Math.Abs(AngleTo(home.Azimuth,requested.Yaw))>.0001||
                    Math.Abs(requested.Pitch-home.Elevation)>.0001;
        if(limit||moving||EntryLeft>0)
        {
            V line=axis*Math.Clamp(depth,115,1640);
            sight=Reading(limit?DriveTracking.Limit:DriveTracking.Turning,pivot+line*scene.Trace(pivot,pivot+line));
            return;
        }

        // A chase view can see over an obstacle the vehicle has not cleared.
        double clear=scene.Trace(pivot,tip);
        if(clear<.999||delta.Dot(axis)<(tip-pivot).Dot(axis)+.01)
        {
            sight=Reading(DriveTracking.Cover,pivot+(tip-pivot)*clear);return;
        }
        double stop=scene.Trace(tip,target.Point);
        if(stop<.998)
        {
            sight=Reading(DriveTracking.Cover,tip+(target.Point-tip)*stop);return;
        }
        sight=Reading(DriveTracking.Ready,target.Point);
        if(input.Fire&&Time>=home.NextAttack)CabinPulse(target);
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
