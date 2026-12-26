namespace CadDustLab;

// The optic and the shot share a single acquisition. There is no search for a
// new vehicle after firing, even when the factory reuses the same fleet slot.
public enum LaunchResult { Flying, Impact, Hit, Destroyed, OutOfRange }
public readonly record struct LaunchSight(double Raise,double Lock,int Unit,V Site,int Range,bool Watching,bool Guided,
    LaunchResult Result=LaunchResult.Flying);
public sealed partial class Combat
{
    private bool sightUp;
    private double liftTime,focusTime,focusLife,watchEnd=-5;
    private int watchId;
    private LaunchResult watchResult;
    private Base? focus;
    private const double RaiseTime=.38,FocusTime=.68;
    private double TubeZoom=>liftTime*liftTime*(3-2*liftTime);
    private bool WatchingShot=>watchId>0&&Time<watchEnd;
    private void ClearSight()
    {
        liftTime=focusTime=0;
        sightUp=false;focus=null;watchEnd=-5;watchId=0;watchResult=LaunchResult.Flying;
    }
    private static V SightAxis(double yaw,double pitch)=>
        new(Math.Sin(yaw)*Math.Cos(pitch),Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(pitch));
    private bool InSight(Base target,V origin,int side)
    {
        var c=FirstSolid(origin,UnitCenter(target),side);
        return c.Kind==MossTarget.Hull&&c.Vehicle==target;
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
        if(!sightUp||liftTime<.84){focus=null;focusTime=0;return;}
        var direction=SightAxis(camera.Yaw,camera.Pitch);
        Base? best=null;
        double score=-1;
        foreach(var b in BaseFor(Side>0).Vehicles)
        {
            if(b.Unit==0||b.Hull<=0||b.AirUntil>Time)continue;
            var delta=UnitCenter(b)-camera.Eye;
            double range=delta.Length;
            bool pinned=b==focus&&b.LostAt==focusLife;
            if(range<45||range>WeaponMesh.Icebreaker.Range)continue;
            double cosine=direction.Dot(delta.Unit);
            // Limit the scan to the visible area inside the HUD. A small
            // hysteresis prevents oscillation when two vehicles cross.
            if(cosine<Math.Cos(pinned?.133:.092)||cosine<=score||!InSight(b,camera.Eye,Side))continue;
            best=b;score=cosine;
            if(pinned)break;
        }
        if(best!=focus||best==null||best.LostAt!=focusLife)
        {
            focusTime=0;focus=best;
            focusLife=best?.LostAt??0;
        }
        if(focus==null||focusTime>=FocusTime)return;
        focusTime=Math.Min(FocusTime,focusTime+Math.Min(dt,Math.Max(0,dt-(.84-was)*RaiseTime)));
        if(focusTime>=FocusTime)Cue(Sound.Acquired);
    }
    private LaunchSight ScopeView()
    {
        if(liftTime<=0)return default;
        bool watch=WatchingShot;
        var unit=focus;
        bool guided=watch&&roundsInFlight.Exists(r=>r.Id==watchId&&r.Tracking!=null);
        if(watch&&!guided||unit==null||unit.Unit==0||unit.LostAt!=focusLife||!InSight(unit,lastEye,Side))
            return new(TubeZoom,0,0,default,0,watch,guided,watchResult);
        V d=UnitCenter(unit)-lastEye;
        V axis=SightAxis(lastYaw,lastPitch),right=new(Math.Cos(lastYaw),-Math.Sin(lastYaw),0);
        double z=axis.Dot(d);
        if(z<=1)return new(TubeZoom,0,0,default,0,watch,guided,watchResult);
        double scale=720/Math.Tan(Fov*Math.PI/360)/z;
        V site=new(d.Dot(right)*scale,d.Dot(right.Cross(axis))*scale,scale);
        return new(TubeZoom,focusTime/FocusTime,unit.Unit,site,(int)Math.Round(d.Length),watch,guided);
    }
    private void LowerTube()
    {
        spentLauncher=Time;
        ClearSight();
    }
    private void ShootTube(V origin,V axis)
    {
        Base? locked=sightUp&&focusTime>=FocusTime&&focus!=null&&focusLife==focus.LostAt&&
            InSight(focus,origin,Side)&&axis.Dot((UnitCenter(focus)-origin).Unit)>=Math.Cos(.133)?focus:null;
        int id=LaunchRound(null,origin,axis,locked,WeaponMesh.Icebreaker,WeaponMesh.Icebreaker.Damage);
        LastShotDirection=axis;
        singleReady=false;latchFire=true;
        Shots++;lastShot=Time;nextShot=Time+.65;
        // Only a raised scope stays up to let the shooter observe the hit.
        if(TubeZoom>=.83&&sightUp)
        {
            liftTime=1;
            watchId=id;watchEnd=Time+2.42;
            if(locked==null)focus=null;
        }
        else LowerTube();
    }
}
