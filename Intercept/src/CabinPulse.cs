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
                if((point-chase.Eye).Length<1639.99)
                {
                    if(shelterMask!=0)HitCover(point,value);
                    AddImpact(new(point,Time,false){Normal=target.Normal});
                }
                break;
        }
        if(target.Kind!=ContactKind.World||(point-chase.Eye).Length<1639.99)
            TankBurst(home,origin,point,true,target.Actor,null);
        VehicleTrail(home,origin,point,heavy?0xCDADFF:Side>0?0xFFB05D:0x5DFFDF);
        home.NextAttack=Time+home.GearSet.Cycle(home.Unit);
    }

    // The impact already handled a direct victim. Apply the radial wave
    // once to other exposed enemies, using the same falloff for both crews.
    private void TankBurst(Base b,V muzzle,V contact,bool personal,Bot? direct,Player? enemyPlayer)
    {
        double radius=b.GearSet.Radius(b.Unit);
        if(radius<=0)return;
        var blast=contact+(muzzle-contact).Unit*2;
        bool local=Allied(b);
        ShellBurst(blast,local?Side:-Side);
        double power=b.GearSet.Splash(b.Unit);
        var flavor=Rig.Effect(b.Module);
        double Force(V eye)
        {
            V center=eye-new V(0,0,20);
            double distance=(center-blast).Length;
            if(distance>=radius||FireTrace(blast,center,b)<.999)return 0;
            return power*(1-distance/radius);
        }
        foreach(var soldier in Bots)
        {
            if(soldier==direct||!soldier.Alive||soldier.Enemy!=local)continue;
            double force=Force(soldier.Eye);
            if(force>0)Damage(soldier,force,personal,soldier.Eye,item:"DRIVE",source:blast,impact:flavor);
        }
        if(!local&&enemyPlayer!=null&&!Driving&&!Dead)
        {
            double force=Force(enemyPlayer.Eye);
            if(force>0)HurtPlayer(force,enemyPlayer,blast,flavor);
        }
    }
}
