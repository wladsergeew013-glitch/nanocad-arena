namespace CadDustLab;

public sealed partial class Combat
{
    internal enum Counter { Primary, Arc, Salvo }
    private static readonly WeaponSpec ArcCharge=new("arc-shell","ARC",5,0,1,118,ArcDelay,0,"rocket",0xFFB05A,1,720);
    private static string VisibleKit(Bot b)=>b.Drawn==Counter.Salvo?"salvo":b.WeaponId;

    // -1 is the enemy commander. Lower values identify a particular slot
    // in the opposing fleet. A rebuilt vehicle needs a fresh observation.
    private Base? TrackedVehicle(Bot b)
    {
        if(b.TargetId>=-1)return null;
        var target=VehicleById(BaseFor(!b.IsCt),-1-b.TargetId);
        return target!=null&&target.Serial==b.TargetSerial&&Engaged(target)?target:null;
    }

    private Counter Alternative(Bot b,Base hull,double range)
    {
        if(!Progression||Scout(b)||b==seat||range<115||hull.Unit==1||AntiVehicle(Kits[b.WeaponId]))
            return Counter.Primary;
        if(b.Tubes>0&&range<=Kits["salvo"].Range)return Counter.Salvo;
        if(b.HasArc&&Time>=b.NextArc&&range<=ArcCharge.Range&&Fits(Kits[b.WeaponId],6))return Counter.Arc;
        return Counter.Primary;
    }

    private bool CanEngage(Bot b,Base hull,double range)
    {
        if(Scout(b))return false;
        var gun=Kits[b.WeaponId];
        return range<=Discharge.Engage(gun)&&Balance.AgainstHull(gun,Balance.Chassis(hull.Unit))>0||
            Alternative(b,hull,range)!=Counter.Primary;
    }

    private void SelectCounter(Bot b,Base? hull,double range)
    {
        var next=hull!=null?Alternative(b,hull,range):Counter.Primary;
        if(b.Drawn==next)return;
        b.Drawn=next;b.Burst=0;
        b.NextShot=Math.Max(b.NextShot,Time+(next==Counter.Salvo?.59:next==Counter.Arc?.5:.34));
    }

    // The squad designates one available launcher at a time. Shared spacing
    // keeps a 64-person defence from expending every missile on the same frame.
    private bool CounterCruiser(Bot b,Player player)
    {
        int team=b.IsCt?-1:1;
        if(Time<interceptAt||cruiser is not {Hull:>0} ship||ship.Side==team||!ship.Patrolling(Time)||
            !b.Alive||b.WeaponId=="knife"||b.ReloadUntil>Time||Time<b.NextShot||Scout(b)||b.FallingBack)return false;
        bool carried=b.Tubes>0;
        if(!carried&&!b.HasTube&&!StaffCanOrder(BaseFor(b.IsCt),1))return false;
        V eye=b.Eye-new V(0,0,4);
        V delta=ship.Pose(Time).Center-eye;
        if(delta.Length>1450||!SeeCruiser(ship,eye,team))return false;
        bool guidance=!carried&&Tech.Has(BaseFor(b.IsCt).Mask,Tech.Guidance);
        // Unguided rounds lead by observed velocity. A turning
        // target may still get out of the way.
        const double sample=.18;
        if(!guidance)
        {
            V drift=(ship.Pose(Time).Center-ship.Pose(Time-sample).Center)*(1/sample);
            delta+=drift*(delta.Length/(carried?WeaponMesh.RocketSpeed:WeaponMesh.InterceptorSpeed));
        }
        V axis=delta.Unit;
        if(FirstContact(eye,eye+axis*110,team,b,eye,player,1,1).Fraction<1)return false;
        var weapon=carried?Kits["salvo"]:WeaponMesh.Icebreaker;
        if(carried)b.Tubes--;
        else if(!b.HasTube)return RequestTube(b);
        else b.HasTube=false;
        b.Heading=Math.Atan2(axis.X,axis.Y);
        b.FiredAt=Time;b.NextShot=Time+weapon.Interval;b.VeilEnd=0;
        LaunchRound(b,eye,axis,null,weapon,weapon.Damage,guidance?ship.Id:0);
        interceptAt=Time+5.25;
        JournalEvent($"#{b.Id}   /   "+Armory.Name(weapon,b.IsCt)+"   →   "+ChassisName(5,ship.Side<0,Language));
        return true;
    }

    private void FireCounter(Bot b,Base target)
    {
        // Use the last observed aim point. No tracking, instant damage or
        // supply from switching back to the primary after a miss.
        bool arc=b.Drawn==Counter.Arc;
        V origin=b.Eye-new V(0,0,arc?9:4);
        V delta=b.AimPoint-origin;
        if(target.Unit==0||b.Drawn==Counter.Primary||Alternative(b,target,delta.Length)!=b.Drawn||
            FireTrace(origin,b.AimPoint,target:target)<.999)return;
        if(arc)
        {
            double u=delta.Length/720;
            delta-=new V(0,0,80*u*(1-u)-23*u);
        }
        V axis=delta.Unit;
        var first=FirstContact(origin,origin+axis*105,b.IsCt?-1:1,b,origin,null,1,1);
        if(first.Fraction<1)return;
        var model=arc?ArcCharge:Kits["salvo"];
        if(arc)b.NextArc=Time+ArcDelay;
        else b.Tubes--;
        b.VeilEnd=0;b.FiredAt=Time;b.NextShot=Time+(arc?.65:model.Interval);
        LaunchRound(b,origin,axis,null,model,model.Damage);
    }
}
