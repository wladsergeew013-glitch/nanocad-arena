namespace CadDustLab;

public sealed partial class Combat
{
    // One authoritative segment feeds the hit, tracer and both clients' HUD.
    // The host can block the guest's shot too. Never relay the host's hit marker
    // or apply the host's equipped modules to the guest.
    private void DirectRound(ref ShotReport report,Bot? guest,Player? host,V origin,V direction,WeaponSpec gun,int pellet)
    {
        bool local=guest==null;
        int side=local?Side:guest!.IsCt?-1:1;
        double reach=Discharge.Reach(gun);
        var hit=FirstContact(origin,origin+direction*reach,side,guest,origin,host,1,1,true);
        var kind=hit.Fraction>=1?MossTarget.Range:hit.Kind;
        double distance=reach*hit.Fraction;
        var point=origin+direction*distance;
        GunLight(guest,origin,point,gun,pellet,true,hit.Fraction<1);
        double damage=gun.Damage*Discharge.Retained(gun,distance);
        bool guard=false,dead=false,blocked=false;
        int loss=0,remaining=-1;
        if(kind==MossTarget.Actor&&hit.Victim is {} victim)
        {
            double before=victim.Health;
            int shield=victim.Vest;
            bool head=point.Z>hit.Eye.Z-10;
            Damage(victim,damage*(head?2.5:1),local,point,guest,
                critical:head&&gun.Id is "orion" or "awp",source:origin,fired:gun);
            guard=victim.Vest<shield;
            loss=(int)Math.Ceiling(before-Math.Max(0,victim.Health));
            dead=!victim.Alive;
            if(local&&(loss>0||guard))Hits++;
            if(!local&&dead)guest!.Kills++;
        }
        else if(kind is MossTarget.Surface or MossTarget.Breach)
        {
            AddImpact(new(point,Time,false){Normal=hit.Normal,Spark=hit.Vehicle!=null});
            if(hit.Vehicle!=null)kind=MossTarget.Ally;
        }
        else if(kind is not (MossTarget.Ally or MossTarget.Range))
        {
            var change=StrikeSolid(kind,hit.Id,hit.Vehicle,side,gun,damage,local);
            loss=Math.Max(0,change.Before-Math.Max(0,change.After));
            dead=loss>0&&change.After<=0&&kind!=MossTarget.Extractor;
            guard=change.Guard>change.Remaining;
            blocked=kind==MossTarget.Cruiser||kind==MossTarget.Hull&&hit.Vehicle is {} unit&&
                    Balance.AgainstHull(gun,Balance.Chassis(unit.Unit))<=0&&loss==0;
            if(kind is MossTarget.Facility or MossTarget.Extractor or MossTarget.Factory or MossTarget.Post or MossTarget.Flag or MossTarget.Station)
                remaining=Math.Max(0,change.After);
            if(blocked||remaining>0||kind==MossTarget.Shield)
                AddImpact(new(point,Time,false){Normal=direction*-1,Spark=true});
            if(local&&loss>0&&kind is not (MossTarget.Hull or MossTarget.Station or MossTarget.Base))
                Confirm(loss,dead);
        }
        report.Add(distance,kind,guard,loss,dead,blocked,remaining);
    }

    private ShotReport peerReport;
    private double peerReportedAt=-100;
}
