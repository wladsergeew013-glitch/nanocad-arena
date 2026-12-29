namespace CadDustLab;

public sealed partial class Combat
{
    internal enum Counter { Primary, Arc, Salvo }
    private static readonly WeaponSpec ArcCharge=new("arc-shell","ARC",5,0,1,118,ArcDelay,0,"rocket",0xFFB05A,1,720);
    private static string VisibleKit(Bot b)=>b.Drawn==Counter.Salvo?"salvo":b.WeaponId;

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
        return range<=gun.Range&&Balance.AgainstHull(gun,Balance.Chassis(hull.Unit))>0||
            Alternative(b,hull,range)!=Counter.Primary;
    }

    private void SelectCounter(Bot b,Base? hull,double range)
    {
        var next=hull!=null?Alternative(b,hull,range):Counter.Primary;
        if(b.Drawn==next)return;
        b.Drawn=next;b.Burst=0;
        b.NextShot=Math.Max(b.NextShot,Time+(next==Counter.Salvo?.59:next==Counter.Arc?.5:.34));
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
