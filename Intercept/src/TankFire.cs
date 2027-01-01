namespace CadDustLab;

public sealed partial class Combat
{
    // Round state is fixed at firing. A refit, destroyed carrier or a change
    // of seat during flight must not change the projectile or its credit.
    private sealed class CannonRound
    {
        internal readonly Base Gun;
        internal readonly Rig Spec;
        internal readonly int Id,Side,Unit;
        internal readonly V Start,Axis;
        internal readonly bool Personal;
        internal readonly Part? Arm;
        internal double Velocity=>Unit==Titan.Colossus?1296:Unit==Titan.Rampart?2412:Spec.Velocity;
        internal double Reach=>Arm.HasValue?Rig.ArmRange(2):Spec.Reach;
        internal readonly double At;
        internal readonly VehicleGeneration Generation;
        internal V Point;
        internal double Distance;
        internal CannonRound(Base gun,int id,int side,V start,V axis,bool personal,double now,Part? arm=null)
        {
            Gun=gun;Arm=arm;Spec=arm.HasValue?gun.GearSet with{Main=arm.Value}:gun.GearSet;Unit=gun.Unit;Generation=new(gun);
            Id=id;Side=side;Start=Point=start;Axis=axis.Unit;Personal=personal;At=now;
        }
    }

    private readonly List<CannonRound> shells=new();

    private void SendShell(Base b,V muzzle,V axis,bool personal)
    {
        bool east=Machine(b);
        var shell=new CannonRound(b,++flightSerial,east?-1:1,muzzle,axis,personal,Time);
        shells.Add(shell);
        b.NextAttack=Time+b.GearSet.Cycle(b.Unit)*(personal?1:1.12);
        VehicleVoice(east?Sound.Reactor:Sound.Cannon,muzzle,personal,true);
    }

    private void TickCannon(Player player,double dt)
    {
        if(!CanFight){shells.Clear();return;}
        for(int i=shells.Count-1;i>=0;i--)
        {
            var s=shells[i];
            double t=Math.Max(Time-dt,s.At);
            if(t>=Time)continue;
            double length=Math.Min(s.Reach-s.Distance,(Time-t)*s.Velocity);
            bool fuse=s.Distance+length>=s.Reach-1e-6;
            V from=s.Point,to=from+s.Axis*length;
            double u=Math.Clamp(1-(Time-t)/dt,0,1),v=Math.Min(1,u+length/s.Velocity/dt);
            var hit=FirstContact(from,to,s.Side,null,s.Start,player,u,v,fuse,2.4,s.Generation.Matches(s.Gun)?s.Gun:null,fromVehicle:true);
            s.Point=from+(to-from)*hit.Fraction;
            s.Distance+=length*hit.Fraction;
            if(!s.Personal&&s.Distance>90)PassingRocket(from,s.Point,HearingEye,HearingYaw);
            if(hit.Fraction>=1&&!fuse)continue;
            shells.RemoveAt(i);
            CannonImpact(s,hit,player,t+length*hit.Fraction/s.Velocity);
        }
    }

    private void CannonImpact(CannonRound s,ProjectileContact hit,Player player,double at)
    {
        bool touched=hit.Fraction<1;
        V center=s.Point-(touched?s.Axis*1.35:default);
        bool ground=touched&&hit.Kind==MossTarget.Surface&&hit.Vehicle==null&&hit.Normal.Z>.36;
        double radius=s.Spec.Radius(s.Unit);
        if(bursts.Count>=32)bursts.RemoveAt(0);
        bursts.Add(new(s.Id,center,at,s.Side,true){Radius=radius,Direction=s.Axis,Ground=ground});
        WorldSound(Sound.ShellImpact,center,true);
        if(touched)AddImpact(new(s.Point,Time,false){Normal=hit.Normal,Spark=hit.Vehicle!=null});
        // Test the wave against intact cover before resolving the structural hit.
        // Enemy and allied vehicles both stop fragments. The direct target is
        // handled separately and can never receive a second radial hit.
        double direct=s.Arm is {} barrel?Rig.ArmDamage(barrel):s.Spec.Impact(s.Unit);
        var kind=touched?hit.Kind:MossTarget.Range;
        var cover=ExposedCover(center,s.Side,radius,s.Spec.Splash(s.Unit),kind,hit.Id);
        double Pressure(V point,Base? hull=null)
        {
            var distance=(point-center).Length;
            if(distance>=radius)return 0;
            var wall=FirstSolid(center,point,s.Side);
            if(wall.Fraction<.999&&(hull==null||wall.Vehicle!=hull))return 0;
            return s.Spec.Splash(s.Unit)*(1-distance*distance/(radius*radius));
        }
        bool recorded=false;
        void Infantry(Bot? victim,V eye,bool primary)
        {
            var chest=eye-new V(0,0,21);
            double raw=primary?Math.Max(direct,s.Spec.Splash(s.Unit)):Pressure(chest);
            if(raw<=0)return;
            if(victim!=null)
            {
                if(s.Personal&&!recorded){Hits++;recorded=true;}
                Damage(victim,raw,s.Personal,primary?s.Point:chest,item:"SHELL",source:center,
                    shotModules:Module.None,impact:DamageType.Standard);
            }
            else
            {
                HurtPlayer(raw,player,center,DamageType.Standard,EndEffect.Burst);
                if(Dead)
                {
                    if(s.Generation.Matches(s.Gun))FocusVehicle(s.Gun,Language.Pick("Снаряд","Shell"));
                    Record(-1,0,s.Side<0,"SHELL");
                }
            }
        }
        foreach(var b in Bots)
        {
            if(!b.Alive||b.IsCt!=(s.Side>0)||b.Pilot)continue;
            if(kind==MossTarget.Station&&postsInPlay[hit.Id].Driver==b.Id)continue;
            Infantry(b,b.Eye,kind==MossTarget.Actor&&hit.Victim==b);
        }
        if(s.Side!=Side&&!Dead&&!Driving&&!landingPlayer&&
            !(kind==MossTarget.Station&&postsInPlay[hit.Id].Driver==0))
            Infantry(null,player.Eye,kind==MossTarget.Actor&&hit.Victim==null);
        foreach(var unit in BaseFor(s.Side>0).Vehicles)
        {
            if(unit.Unit==0||unit.AirUntil>Time||unit==hit.Vehicle)continue;
            double splash=Pressure(UnitCenter(unit),unit);
            if(splash>0)HitUnit(unit,splash*.28,s.Personal);
        }
        if(kind==MossTarget.Hull&&hit.Vehicle is {} target)
        {
            if(s.Personal&&!recorded)Hits++;
            // The Hive is the Collective's dedicated anti-armour walker.
            double bonus=s.Side<0&&s.Unit==2&&s.Spec.Main.Kind is 0 or 2?1.19:s.Unit==Titan.Rampart?1.18:1;
            HitUnit(target,bonus*s.Spec.ShellHull(direct),s.Personal);
        }
        else if(kind is not (MossTarget.Actor or MossTarget.Ally or MossTarget.Surface or MossTarget.Range))
        {
            double cost=!s.Personal&&kind is (MossTarget.Base or MossTarget.Flag)?
                (kind==MossTarget.Base?18+10*s.Unit:15+9*s.Unit)*s.Spec.Main.Boost:direct;
            var change=kind==MossTarget.Breach?BreakPanel(hit.Id,s.Point,direct):
                StrikeSolid(kind,hit.Id,hit.Vehicle,s.Side,Kits["salvo"],cost,s.Personal);
            if(s.Personal&&change.Before>change.After&&kind is not (MossTarget.Station or MossTarget.Base))
                Confirm(change.Before-change.After,change.After==0&&kind is not (MossTarget.Breach or MossTarget.Extractor));
        }
        BlastCover(cover);
    }
}
