namespace CadDustLab;
public sealed partial class Combat
{
    // Use the same world targets and team filters as the match. The chase camera
    // picks a point on screen, but the emitter cannot send a pulse through cover.
    private void CabinPulse(PilotContact target)
    {
        bool heavy=home.Module==2,echo=home.Module==1;
        var origin=Emit(home,Side<0);
        if(home.GearSet.Cannon(home.Unit,Side<0))
        {
            SendShell(home,origin,(target.Point-origin).Unit,true);
            return;
        }
        // A barrel can be off-axis from both pilot cameras. Trace from
        // the actual muzzle toward the reticle, including intervening bodies.
        var axis=(target.Point-origin).Unit;
        var reach=FlightRules.Primary(home.Unit);
        var hit=FirstContact(origin,origin+axis*reach,Side,null,origin,null,1,1,true,vehicle:home,fromVehicle:true);
        double length=reach*hit.Fraction;
        var point=origin+axis*length;
        double value=home.GearSet.Impact(home.Unit)*(home.Unit==1?Discharge.Mounted(length):1);
        var flavor=heavy?DamageType.Siege:echo?DamageType.Rapid:DamageType.Standard;
        var kind=hit.Fraction>=1?MossTarget.Range:hit.Kind;
        bool blocked=false,guard=false;
        int remaining=-1;
        switch(kind)
        {
            case MossTarget.Cruiser:
                if(home.Unit==3)AircraftHit(home,hit.Id,value,true);
                else blocked=true;
                break;
            case MossTarget.Hull:
                var unit=hit.Vehicle!;
                double factor=home.GearSet.MainFactor(home.Unit,Balance.Chassis(unit.Unit));
                blocked=factor<=0;
                HitUnit(unit,value*factor,true);break;
            case MossTarget.Actor:
                var b=hit.Victim!;
                int shield=b.Vest;
                Hits++;Damage(b,value,true,point,item:"DRIVE",source:origin,impact:flavor,shotModules:Module.None);
                guard=shield>b.Vest;
                if(echo&&home.Unit!=2)foreach(var other in Bots)
                    if(other!=b&&other.Enemy&&other.Alive&&(other.Eye-point).Length<87&&FireTrace(point,other.Eye,home)>.999)
                        Damage(other,.45*value,true,other.Eye,item:"ECHO",source:point,impact:flavor,shotModules:Module.None);
                break;
            case MossTarget.Range:case MossTarget.Ally:break;
            case MossTarget.Surface:
                if(hit.Vehicle!=null)kind=MossTarget.Ally;
                else AddImpact(new(point,Time,false){Normal=hit.Normal});
                break;
            default:
                remaining=MountedStructure(hit,Side,point,value,heavy,true);
                break;
        }
        if(blocked)AddImpact(new(point,Time,false){Spark=true});
        RangeReport(length,kind,guard,stopped:blocked,remaining:remaining);
        VehicleTrail(home,origin,point,heavy?0xCDADFF:Side>0?0xFFB05D:0x5DFFDF,hit.Fraction<1);
        home.NextAttack=Time+home.GearSet.Cycle(home.Unit);
    }

    private int MountedStructure(ProjectileContact hit,int side,V point,double value,bool heavy,bool personal)
    {
        if(hit.Kind==MossTarget.Breach&&!heavy)
        {
            if(personal)AddImpact(new(point,Time,false){Normal=hit.Normal});
            return -1;
        }
        var change=hit.Kind==MossTarget.Breach?BreakPanel(hit.Id,point,value):
            StrikeSolid(hit.Kind,hit.Id,hit.Vehicle,side,Kits[heavy?"comet":"m249"],value,personal);
        int loss=Math.Max(0,change.Before-Math.Max(0,change.After));
        if(personal&&loss>0&&hit.Kind is not (MossTarget.Station or MossTarget.Base))
            Confirm(loss,change.After==0&&hit.Kind is not (MossTarget.Extractor or MossTarget.Breach));
        if(personal&&change.After>0)AddImpact(new(point,Time,false){Normal=hit.Normal,Spark=true});
        return hit.Kind is MossTarget.Facility or MossTarget.Post or MossTarget.Factory or MossTarget.Flag
            or MossTarget.Station or MossTarget.Extractor?Math.Max(0,change.After):-1;
    }
}
