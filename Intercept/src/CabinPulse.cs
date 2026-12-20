namespace CadDustLab;
public sealed partial class Combat
{
    // Use the same world targets and team filters as the match. The chase camera
    // picks a point on screen, but the emitter cannot send a pulse through cover.
    private void BastionPulse()
    {
        if(home.Unit!=4||Side<0||Time<home.NextAttack||!CanFight)return;
        V a=UnitCenter(home)+new V(0,0,9),axis=Heading(home.Course);
        bool Within(V p,Base? victim=null)=>(p-a).Length<176&&(p-a).Dot(axis)>0&&FireTrace(a,p,home,victim)>.999;
        foreach(var b in Bots)if(b.Enemy&&b.Alive&&Within(b.Eye))Damage(b,112,true,b.Eye,item:"BASTION");
        foreach(var unit in rival.Vehicles)if(unit.Unit!=0&&unit.AirUntil<=Time&&Within(UnitCenter(unit),unit))HitUnit(unit,72,true);
        for(int i=0;i<5;i++)
        {
            V target=a+Heading(home.Course+(i-2)*.46)*128;
            VehicleTrail(home,a,a+(target-a)*FireTrace(a,target,home),0xFFAA51);
        }
        home.NextAttack=Time+1.65;Cue(Sound.Pulse);
    }
    private void CabinPulse(PilotContact target)
    {
        bool heavy=home.Module==2,echo=home.Module==1;
        var origin=Emit(home,Side<0);
        double value=home.GearSet.Impact(home.Unit);
        var flavor=heavy?DamageType.Siege:echo?DamageType.Rapid:DamageType.Standard;
        V point=target.Point;
        switch(target.Kind)
        {
            case ContactKind.Unit:
                var unit=target.Vehicle!;
                HitUnit(unit,value*Balance.Factor(flavor,Balance.Chassis(unit.Unit)),true);break;
            case ContactKind.Actor:
                var b=target.Actor!;
                Hits++;Damage(b,value*Balance.Factor(flavor,BotArmor(b)),true,point,item:"DRIVE",source:origin);
                if(echo)foreach(var other in Bots)
                    if(other!=b&&other.Enemy&&other.Alive&&(other.Eye-point).Length<87&&FireTrace(point,other.Eye,home)>.999)
                        Damage(other,.45*value*Balance.Factor(flavor,BotArmor(other)),true,other.Eye,item:"ECHO",source:point);
                break;
            case ContactKind.Base:StrikeBase(Side>0,value,true);break;
            case ContactKind.Flag:BreakTower(target.Index,value);Confirm(value,false);break;
            case ContactKind.Factory:HitFactory(value);Confirm(value,factory==null);break;
            case ContactKind.Post:HitPost(target.Index,value);Confirm(value,false);break;
            case ContactKind.Station:HitStation(target.Index,value,true);break;
            default:
                if((point-chase.Eye).Length<1639.99)
                {
                    if(shelterMask!=0)HitCover(point,value);
                    AddImpact(new(point,Time,false){Normal=target.Normal});
                }
                break;
        }
        VehicleTrail(home,origin,point,heavy?0xCDADFF:Side>0?0xFFB05D:0x5DFFDF);
        Cue(heavy?Sound.Pulse:Sound.Arc);
        home.NextAttack=Time+home.GearSet.Cycle(home.Unit);
    }
}
