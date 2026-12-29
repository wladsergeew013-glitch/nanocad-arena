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
        double value=home.GearSet.Impact(home.Unit);
        var flavor=heavy?DamageType.Siege:echo?DamageType.Rapid:DamageType.Standard;
        V point=target.Point;
        switch(target.Kind)
        {
            case ContactKind.Cruiser:
                if(home.Unit==3)AircraftHit(home,target.Index,value,true);
                else AddImpact(new(point,Time,false){Spark=true});
                break;
            case ContactKind.Unit:
                var unit=target.Vehicle!;
                HitUnit(unit,value*home.GearSet.MainFactor(home.Unit,Balance.Chassis(unit.Unit)),true);break;
            case ContactKind.Actor:
                var b=target.Actor!;
                Hits++;Damage(b,value,true,point,item:"DRIVE",source:origin,impact:flavor);
                if(echo&&home.Unit!=2)foreach(var other in Bots)
                    if(other!=b&&other.Enemy&&other.Alive&&(other.Eye-point).Length<87&&FireTrace(point,other.Eye,home)>.999)
                        Damage(other,.45*value,true,other.Eye,item:"ECHO",source:point,impact:flavor);
                break;
            case ContactKind.Base:StrikeBase(Side>0,value,true);break;
            case ContactKind.Flag:BreakTower(target.Index,value);Confirm(value,false);break;
            case ContactKind.Factory:HitFactory(value);Confirm(value,factory==null);break;
            case ContactKind.Post:HitPost(target.Index,value);Confirm(value,false);break;
            case ContactKind.Station:HitStation(target.Index,value,true);break;
            default:
                if((point-chase.Eye).Length<FlightRules.Primary(home.Unit)-.01)
                {
                    var end=point+(point-origin).Unit*.1;
                    var contact=FirstSolid(origin,end,Side,ignore:home);
                    if(contact.Kind==MossTarget.Extractor)
                    {
                        point=origin+(end-origin)*contact.Fraction;
                        var change=HitExtractor(contact.Id,Side,value);
                        if(change.Before>change.After)Confirm(change.Before-change.After,false);
                        if(change.After==0)break;
                    }
                    else if(heavy&&contact.Kind==MossTarget.Breach)
                    {
                        point=origin+(end-origin)*contact.Fraction;
                        if(BreakPanel(contact.Id,point,value).After==0)break;
                    }
                    else if(shelterMask!=0)HitCover(point,value);
                    AddImpact(new(point,Time,false){Normal=target.Normal});
                }
                break;
        }
        VehicleTrail(home,origin,point,heavy?0xCDADFF:Side>0?0xFFB05D:0x5DFFDF);
        home.NextAttack=Time+home.GearSet.Cycle(home.Unit);
    }
}
