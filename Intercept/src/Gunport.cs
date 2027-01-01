namespace CadDustLab;

public readonly record struct GunportView(int Sector,double Bearing,double Elevation,double Recovery);

public sealed partial class Combat
{
    // The operator stays on foot behind the controls. Camera and barrel share
    // the same line through the slit, even at the limits of the traverse.
    private int mannedPort=-1;
    private double portBearing,portElevation;
    private const double PortTraverse=.92,PortElevation=.29;
    private readonly double[] checkPort=new double[Sector.Count];
    private bool AtGun=>chair.HasValue||mannedPort>=0;
    private static V PortBreech(int id,int side)=>PortPivot(id)+new V(side*4,0,0);
    private CameraPose PortCamera=>new(PortBreech(mannedPort,Side),Side*Math.PI/2+portBearing,portElevation);
    private static int PortDamage(bool east)=>east?6:12;
    private double PortCycle=>Side<0?.11:.18;
    private GunportView? PortView()=>mannedPort<0?null:new(mannedPort,portBearing/PortTraverse,portElevation/PortElevation,
        Math.Clamp((postAction[Sector.Count+mannedPort]-Time)/PortCycle,0,1));

    private bool PortPowered(int id)
    {
        int slot=Sector.Count+id;
        return (improved&(1<<slot))!=0&&sectors[id].Owner==Side&&HasWall(slot,Side);
    }
    private bool AtControls(int id,V eye)
    {
        var pivot=PortPivot(id);
        V d=eye-pivot;
        return d.X*Side is <=-20 and >=-96&&Math.Abs(d.Y)<=44&&Math.Abs(d.Z)<=30&&
            scene.Trace(eye,pivot-new V(21*Side,0,0))>=.999;
    }
    private bool AccessGunport(Player player,bool tap)
    {
        if(improved==0||Infiltrator||landingPlayer||!player.Grounded)return false;
        for(int i=0;i<Sector.Count;i++)
        {
            if(!PortPowered(i)||!AtControls(i,player.Eye))continue;
            hold=0;
            hint=Language.Pick("E   ОГНЕВАЯ ЯЧЕЙКА","E   MAN GUNPORT")+"   /   "+endurance[i+Sector.Count]+" HP";
            if(tap)
            {
                mannedPort=i;portBearing=portElevation=0;
                AimGunport(default);
                hint="";Scoped=WeaponHidden=false;reloadEnds=0;
                latchFire=mouseHeld;
                Cue(Sound.Seat);
            }
            return true;
        }
        return false;
    }
    private void LeaveGunport()
    {
        mannedPort=-1;
        latchFire=true;
        nextShot=Math.Max(nextShot,Time+.18);
        Cue(Sound.Order);
    }
    private void AimGunport(GameInput input)
    {
        portBearing=Math.Clamp(portBearing+input.Dx*MouseScale*.0024,-PortTraverse,PortTraverse);
        portElevation=Math.Clamp(portElevation-input.Dy*MouseScale*.0024,-PortElevation,PortElevation);
        var camera=PortCamera;
        SetSentryTip(Sector.Count+mannedPort,camera.Eye+SightAxis(camera.Yaw,camera.Pitch)*37);
    }
    private bool FireGunport()
    {
        int slot=Sector.Count+mannedPort;
        if(!PortPowered(mannedPort)||Time+1e-9<postAction[slot])return false;
        var camera=PortCamera;
        V a=camera.Eye,dir=SightAxis(camera.Yaw,camera.Pitch);
        double reach=Side<0?720:860;
        var hit=FirstContact(a,a+dir*reach,Side,null,a,null,1,1,true);
        double distance=reach*hit.Fraction;
        var point=a+dir*distance;
        // Never start the tracer beyond a nearby obstruction or infantryman.
        var muzzle=a+dir*Math.Min(37,distance*.9);
        EmplacedTrace(muzzle,point,Side<0,true,mannedPort+1,hit.Fraction<1);
        postAction[slot]=Time+PortCycle;
        Shots++;lastShot=Time;LastShotDirection=dir;
        int damage=PortDamage(Side<0);
        if(hit.Kind==MossTarget.Actor&&hit.Victim is {} target)
        {
            Hits++;
            Damage(target,damage,true,point,item:"PORT",source:muzzle,shotModules:Module.None);
        }
        else if(hit.Kind==MossTarget.Extractor)
        {
            var loss=HitExtractor(hit.Id,Side,damage*.5);
            if(loss.Before>loss.After)Confirm(loss.Before-loss.After,false);
        }
        else if(hit.Kind==MossTarget.Station)HitStation(hit.Id,damage,true);
        else if(hit.Kind==MossTarget.Hull&&hit.Vehicle is {} unit)
        {
            double cost=damage*Balance.Factor(DamageType.Standard,Balance.Chassis(unit.Unit));
            if(cost>0){Hits++;HitUnit(unit,cost,true);}
            else AddImpact(new(point,Time,false){Spark=true,Normal=dir*-1});
        }
        else if(hit.Fraction<1&&hit.Kind!=MossTarget.Ally)
            AddImpact(new(point,Time,false){Spark=true,Normal=hit.Normal});
        return true;
    }
}
