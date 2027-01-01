namespace CadDustLab;

// The optic and the shot share a single acquisition. There is no search for a
// new vehicle after firing, even when the factory reuses the same fleet slot.
public enum LaunchResult { Flying, Impact, Hit, Destroyed, OutOfRange }
public readonly record struct LaunchSight(double Raise,double Lock,int Unit,V Site,int Range,bool Watching,bool Guided,
    LaunchResult Result=LaunchResult.Flying);
public sealed partial class Combat
{
    private bool sightUp;
    private double liftTime,focusTime,watchEnd=-5;
    private VehicleGeneration focusLife;
    private int watchId,focusCruiser;
    private LaunchResult watchResult;
    private Base? focus;
    private const double RaiseTime=.38,FocusTime=.68;
    private bool CanLock=>Tech.Has(home.Mask,Tech.Guidance);
    private double TubeZoom=>liftTime*liftTime*(3-2*liftTime);
    private bool WatchingShot=>watchId>0&&Time<watchEnd;
    private void ClearSight()
    {
        liftTime=focusTime=0;
        sightUp=false;focus=null;focusCruiser=0;watchEnd=-5;watchId=0;watchResult=LaunchResult.Flying;
    }
    private static V SightAxis(double yaw,double pitch)=>
        new(Math.Sin(yaw)*Math.Cos(pitch),Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(pitch));
    private bool InSight(Base target,V origin,int side)
    {
        var c=FirstSolid(origin,UnitCenter(target),side);
        return c.Kind==MossTarget.Hull&&c.Vehicle==target;
    }
    private bool SeeCruiser(CruiserView ship,V origin,int side)
    {
        if(ship.Side==side||ship.Hull<=0)return false;
        var hit=FirstSolid(origin,ship.Pose(Time).Center,side);
        return hit.Kind==MossTarget.Cruiser&&hit.Id==ship.Id;
    }
    private void AimTube(CameraPose camera,double dt,bool toggle)
    {
        if(!CanFight||Dead||Driving){ClearSight();return;}
        if(toggle)
        {
            sightUp=!sightUp;
            if(sightUp)Cue(Sound.Optic);
        }
        double was=liftTime;
        liftTime=Math.Clamp(was+(sightUp?1:-1)*dt/RaiseTime,0,1);
        if(!CanLock||!sightUp||liftTime<.84){focus=null;focusCruiser=0;focusTime=0;return;}
        var direction=SightAxis(camera.Yaw,camera.Pitch);
        Base? best=null;
        bool held=false;
        double score=-1;
        foreach(var b in BaseFor(Side>0).Vehicles)
        {
            if(b.Unit==0||b.Hull<=0||b.AirUntil>Time)continue;
            var delta=UnitCenter(b)-camera.Eye;
            double range=delta.Length;
            bool pinned=b==focus&&focusLife.Matches(b);
            if(range<45||range>WeaponMesh.Icebreaker.Range)continue;
            double cosine=direction.Dot(delta.Unit);
            // Limit the scan to the visible area inside the HUD. A small
            // hysteresis prevents oscillation when two vehicles cross.
            if(cosine<Math.Cos(pinned?.133:.092)||!pinned&&cosine<=score||!InSight(b,camera.Eye,Side))continue;
            best=b;score=cosine;
            if(pinned){held=true;break;}
        }
        int ship=0;
        if(!held&&cruiser is {Hull:>0} c&&c.Side!=Side)
        {
            V delta=c.Pose(Time).Center-camera.Eye;
            bool pinned=c.Id==focusCruiser;
            double cosine=direction.Dot(delta.Unit);
            if(delta.Length<=WeaponMesh.Icebreaker.Range&&cosine>=Math.Cos(pinned?.178:.119)&&
                (pinned||cosine>score)&&SeeCruiser(c,camera.Eye,Side))
            {best=null;ship=c.Id;}
        }
        if(best!=focus||ship!=focusCruiser||best!=null&&!focusLife.Matches(best))
        {
            focusTime=0;focus=best;focusCruiser=ship;
            focusLife=new(best);
        }
        if(focus==null&&ship==0||focusTime>=FocusTime)return;
        focusTime=Math.Min(FocusTime,focusTime+Math.Min(dt,Math.Max(0,dt-(.84-was)*RaiseTime)));
        if(focusTime>=FocusTime)Cue(Sound.Acquired);
    }
    private LaunchSight ScopeView()
    {
        if(liftTime<=0)return default;
        bool watch=WatchingShot;
        var unit=focus;
        bool guided=watch&&roundsInFlight.Exists(r=>r.Id==watchId&&r.Guided);
        V d;int kind;
        if(watch&&!guided)return new(TubeZoom,0,0,default,0,true,false,watchResult);
        if(focusCruiser>0&&cruiser is {} ship&&ship.Id==focusCruiser&&SeeCruiser(ship,lastEye,Side))
        {d=ship.Pose(Time).Center-lastEye;kind=5;}
        else if(unit!=null&&unit.Unit!=0&&focusLife.Matches(unit)&&InSight(unit,lastEye,Side))
        {d=UnitCenter(unit)-lastEye;kind=unit.Unit;}
        else return new(TubeZoom,0,0,default,0,watch,guided,watchResult);
        V axis=SightAxis(lastYaw,lastPitch),right=new(Math.Cos(lastYaw),-Math.Sin(lastYaw),0);
        double z=axis.Dot(d);
        if(z<=1)return new(TubeZoom,0,0,default,0,watch,guided,watchResult);
        double scale=720/Math.Tan(Fov*Math.PI/360)/z;
        V site=new(d.Dot(right)*scale,d.Dot(right.Cross(axis))*scale,scale);
        return new(TubeZoom,focusTime/FocusTime,kind,site,(int)Math.Round(d.Length),watch,guided);
    }
    private void LowerTube()
    {
        spentLauncher=Time;
        ClearSight();
    }
    private void ShootTube(V origin,V axis)
    {
        Base? locked=CanLock&&sightUp&&focusTime>=FocusTime&&focus!=null&&focusLife.Matches(focus)&&
            InSight(focus,origin,Side)&&axis.Dot((UnitCenter(focus)-origin).Unit)>=Math.Cos(.133)?focus:null;
        int ship=CanLock&&sightUp&&focusTime>=FocusTime&&focusCruiser>0&&cruiser is {} c&&c.Id==focusCruiser&&
            SeeCruiser(c,origin,Side)&&axis.Dot((c.Pose(Time).Center-origin).Unit)>=Math.Cos(.178)?c.Id:0;
        int id=LaunchRound(null,origin,axis,locked,WeaponMesh.Icebreaker,WeaponMesh.Icebreaker.Damage,ship);
        LastShotDirection=axis;
        singleReady=tubeCarried=false;latchFire=true;
        Shots++;lastShot=Time;nextShot=Time+.65;
        // Only a raised scope stays up to let the shooter observe the hit.
        if(TubeZoom>=.83&&sightUp)
        {
            liftTime=1;
            watchId=id;watchEnd=Time+(locked?.Unit==3?WeaponMesh.PursuitRange:WeaponMesh.Icebreaker.Range)/WeaponMesh.InterceptorSpeed+.32;
            focus=locked;focusCruiser=ship;
        }
        else LowerTube();
    }
}
