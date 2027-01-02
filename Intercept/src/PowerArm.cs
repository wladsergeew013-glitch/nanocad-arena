namespace CadDustLab;

public readonly record struct ArmState(bool Active,string? Left,int Ammo,int Supply,double Load,double Kick,double Punch,bool Precision)
{
    public double Wait {get;init;}=0;
    public Module Parts {get;init;}=Module.None;
    public int Paint {get;init;}=0;
}
public sealed partial record CombatSnapshot
{
    public ArmState Arm {get;init;}
}

public sealed partial class Combat
{
    private enum PortHand { Pair,Fist,Precision }
    private PortHand exoHand;
    private double leftReady,leftShot=-100,leftLoad,leftDone,punchAt=-100;
    private V punchDirection;
    private bool punchPending,armSafety;
    private string? loadingLeft;
    private readonly Dictionary<string,double> armDelays=new();
    private const double ImpactAt=DriveFist.Contact,RecoverAt=DriveFist.Duration,StrikeReach=92;
    private bool GunFrame=>Progression&&suit==2&&Weapon.Category==5&&!Infiltrator;
    private bool ExoWeapon=>GunFrame&&(Side>0||PairedGun()!=null);
    private bool ExoReady=>ExoWeapon&&!WeaponHidden&&!Dead&&!Driving&&!InSupport&&!DroppingTube&&
        !WatchingShot&&!Throwing&&mannedPort<0&&!projecting&&fieldCare==null&&!placingKit&&!toolEquipped;
    private WeaponSpec? PairedGun()
    {
        if(!GunFrame||Capacity<2)return null;
        // Buying the second heavy weapon still requires the second rack.
        // No cloning of a weapon, ammo pool or modification state.
        var belt=BeltView();
        for(int slot=1;slot<=3;slot++)
        {
            var id=slot==1?belt.One:slot==2?belt.Two:belt.Spare;
            if(!string.IsNullOrEmpty(id)&&id!=Weapon.Id&&Owns(id)&&Kits.TryGetValue(id,out var other)&&
                other.Category==5)return other;
        }
        return null;
    }
    private WeaponSpec? LeftGun=>exoHand==PortHand.Pair?PairedGun():null;
    private ArmState ArmView()
    {
        if(!ExoReady)return default;
        var gun=LeftGun;
        double punch=Math.Clamp((Time-punchAt)/RecoverAt,0,1);
        return new ArmState(true,gun?.Id,gun==null?0:magazines[gun.Id],gun==null?0:ReserveFor(gun),
            leftDone>Time?Math.Clamp((Time-leftLoad)/(leftDone-leftLoad),.001,1):0,
            gun==null?0:Math.Clamp(1-(Time-leftShot)/Discharge.RecoilTime(gun),0,1),
            punch>=1?0:punch,exoHand==PortHand.Precision)
            {Wait=Math.Max(0,leftReady-Time),Parts=gun==null?0:Fitted(gun.Id),Paint=gun==null?0:finishes.GetValueOrDefault(gun.Id)};
    }
    private void ResetArms()
    {
        exoHand=PortHand.Pair;armSafety=false;
        leftReady=0;armDelays.Clear();
        HideLeft();
    }
    private void HideLeft()
    {
        punchPending=false;leftShot=punchAt=-100;loadingLeft=null;leftDone=0;
    }
    private void CycleArm()
    {
        if(!ExoReady||punchPending)return;
        exoHand=exoHand switch
        {
            PortHand.Pair when !Interceptor&&PairedGun()!=null=>PortHand.Fist,
            PortHand.Precision=>PortHand.Pair,
            _=>PortHand.Precision
        };
        HideLeft();Scoped=false;Cue(Sound.Shift);
        armSafety=true;leftReady=Math.Max(leftReady,Time+.21);
        if(exoHand==PortHand.Precision)Show("ПКМ   Прицел   /   Z   Вернуть левую руку","RMB   Aim   /   Z   Use left arm");
        else if(LeftGun is {} gun)Show("ПКМ   "+Armory.Name(gun,Side<0),"RMB   "+Armory.Name(gun,Side<0));
        else Show("ПКМ   Силовой кулак","RMB   Power fist");
    }
    private void ReloadLeft()
    {
        if(!ExoReady||leftDone>Time||LeftGun is not {} gun||magazines[gun.Id]>=CapacityFor(gun)||ReserveFor(gun)==0)return;
        loadingLeft=gun.Id;leftLoad=Time;
        leftDone=Time+gun.Reload*Mounts.Reload(Fitted(gun.Id))*Tech.ReloadScale(home.Mask)/RoleRate(CareerRole.Assault);
        if(Ammo>=MagazineCapacity||Reserve==0)Cue(Sound.Reload);
    }
    private void ServiceLeft(CameraPose camera,bool background,bool held)
    {
        if(!held)armSafety=false;
        if(!ExoReady||!CanFight){HideLeft();if(held)armSafety=true;return;}
        if(loadingLeft is {} id)
        {
            if(LeftGun?.Id!=id){loadingLeft=null;leftDone=0;}
            else if(Time>=leftDone)
            {
                var w=Kits[id];
                int n=Math.Clamp(CapacityFor(w)-magazines[id],0,ReserveFor(w));
                magazines[id]+=n;reserves[w.Rule.Ammo.Id]-=n;
                if(n>0)Cue(Sound.Ready);
                loadingLeft=null;leftDone=0;
            }
        }
        if(background){punchPending=false;punchAt=-100;if(held)armSafety=true;return;}
        if(!punchPending||Time-punchAt<ImpactAt)return;
        punchPending=false;
        if(Time-punchAt>ImpactAt+.12)return;
        V start=camera.Eye,delta=punchDirection*StrikeReach;
        var hit=FirstContact(start,start+delta,Side,null,start,null,1,1,true);
        if(hit.Fraction>=1||hit.Kind is MossTarget.Range or MossTarget.Ally)return;
        V point=start+delta*hit.Fraction;
        if(hit.Kind==MossTarget.Actor&&hit.Victim is {} victim)
        {
            Hits++;
            Damage(victim,185,true,point,item:"POWER FIST",source:start,impact:DamageType.Blade,shotModules:Module.None,
                knock:victim.IsCt?new BreakPose(punchDirection,point,0):null);
        }
        else if(hit.Kind==MossTarget.Hull&&hit.Vehicle is {} target)
            HitUnit(target,108,true);
        else if(hit.Kind is not (MossTarget.Surface or MossTarget.Breach or MossTarget.Cruiser))
        {
            var change=StrikeSolid(hit.Kind,hit.Id,hit.Vehicle,Side,Kits["knife"],138,true);
            if(change.Before>change.After)Confirm(change.Before-change.After,change.After==0);
        }
        AddImpact(new(point,Time,false){Pulse=true,Spark=true,Normal=punchDirection*(-1)});
        CloseSound(Sound.PowerFist,point,true);
    }
    private void ArmTrigger(CameraPose camera)
    {
        if(!ExoReady||!CanFight||armSafety||leftReady>Time+1e-8||leftDone>Time||exoHand==PortHand.Precision)return;
        if(LeftGun is not {} gun)
        {
            if(Interceptor)return;
            punchDirection=HeatDirection(camera);punchAt=Time;leftReady=Time+.84;punchPending=true;
            Cue(Sound.ServoStep);Shots++;return;
        }
        if(armDelays.GetValueOrDefault(gun.Id)>Time+1e-8)return;
        if(magazines[gun.Id]<=0){ReloadLeft();return;}
        leftReady=gun.Interval<.155&&Time-leftShot<gun.Interval*1.9?HeatNext(leftReady,gun.Interval):Time+gun.Interval;
        armDelays[gun.Id]=leftReady;
        if(gun.Id=="cyclone"&&Time-leftShot>.34)Cue(Sound.Spin);
        leftShot=Time;Shots++;magazines[gun.Id]--;
        var direction=HeatDirection(camera);
        LastShotDirection=direction;
        if(gun.Shape=="flare"){CastAurora(null,null,camera.Eye,direction,false,gun.Damage);return;}
        Cue(Armory.Report(gun,Side<0));
        if(gun.Id is "salvo" or "comet"){LaunchRound(null,camera.Eye,direction,null,gun,gun.Damage);return;}
        if(gun.Shape=="acid"){LaunchMoss(null,camera.Eye,direction,gun.Damage);return;}
        ShotReport report=default;
        var spread=handling.Spread(gun,shotSpeed,shotGrounded||Stabilized,shotCrouched,false)*Mounts.Scatter(Fitted(gun.Id));
        direction=handling.Direction(camera,spread);
        LastShotDirection=direction;
        DirectRound(ref report,null,null,camera.Eye,direction,gun,0);
        if(report.Any)RangeReport(report.Distance,report.Kind,report.Guard,stopped:report.Stopped,remaining:report.Remaining);
    }
}
