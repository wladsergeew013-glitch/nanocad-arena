namespace CadDustLab;

public sealed partial class Combat
{
    // Both triggers carry their own aim, fire clock and wind-up. The G
    // shortcut is simply another request to the first installed gauntlet.
    private void BastionPulse()
    {
        if(!WalkingRig||!CanFight)return;
        for(int i=1;i<=2;i++)
        {
            var s=home.Servos[i-1];
            if(home.GearSet.At(i).Kind!=0||s.Next>Time)continue;
            StartFist(s,home.GearSet.At(i),true);
            return;
        }
    }

    private static double ArmElevation(Part part)=>part.Kind==3?Math.PI/2:1.2;

    private void TrackArms(double dt)
    {
        if(cabin is not {} player)return;
        V direction=Hardpoint.Direction(Math.PI/2-chase.Yaw,chase.Pitch);
        double range=home.GearSet.Left.Kind==1||home.GearSet.Right.Kind==1?FlightRules.WeaponRange:ZenithFitted?FlightRules.AirDefence+CameraAllowance:2670;
        var target=Focus(chase.Eye,chase.Eye+direction*range);
        bool airborne=target.Kind==ContactKind.Cruiser||target.Kind==ContactKind.Unit&&target.Vehicle is {} unit&&InFlight(unit);
        int selected=(pilotTriggers&6)==2?1:2;
        for(int slot=1;slot<=2;slot++)
        {
            var servo=home.Servos[slot-1];
            bool pressed=(pilotTriggers&(1<<slot))!=0;
            if(pressed&&Time>=servo.Next)servo.TapUntil=Time+.33;
            bool fire=EntryLeft<=0&&(pressed||servo.TapUntil>Time);
            AimArm(home,slot,target.Point,player,dt,fire,true,airborne,target.Kind==ContactKind.World);
            if(slot==selected)
                sight=new(servo.State,target.Point,servo.Pitch,-.91,ArmElevation(home.GearSet.At(slot)),servo.Yaw);
        }
    }

    private void ArmTick(Base b,Player player,double dt)
    {
        bool driven=b==home&&Driving;
        for(int slot=1;slot<=2;slot++)
        {
            var part=b.GearSet.At(slot);
            var servo=b.Servos[slot-1];
            if(servo.Punch&&Time>=servo.Burst+.21)
            {
                servo.Punch=false;
                if(part.Kind==0)StrikeFist(b,slot,player);
            }
            if(driven||!b.Autonomous&&b.Driver is not {Pilot:true,Health:>0}||servo.Punch)continue;
            if(Time<servo.Scan){servo.Turn(dt);continue;}
            servo.Scan=Time+.11;
            var frame=FrameFor(b,false);
            var origin=frame.World(Hardpoint.Turn(Hardpoint.Center(4,false,slot),b.Course));
            double best=Rig.ArmRange(part.Kind);
            object? chosen=null;V mark=default;
            void Pick(object contact,V p,Base? vehicle=null)
            {
                var d=p-origin;
                if(d.Length>=best||d.Length<1)return;
                var angle=AimAt(frame.Local(d));
                if(Math.Abs(AngleTo(b.Course,angle.Yaw))>1.41||FireTrace(origin,p,b,vehicle)<.999)return;
                best=d.Length;chosen=contact;mark=p;
            }
            foreach(var unit in BaseFor(true).Vehicles)
            {
                if(unit.Unit==0||unit.AirUntil>Time||part.Kind==1&&unit.Unit!=1||
                    part.Kind==3&&!InFlight(unit)||part.Kind!=3&&InFlight(unit))continue;
                Pick(unit,UnitCenter(unit),unit);
            }
            if(part.Kind==3&&cruiser is {Hull:>0,Side:<0} ship)
                Pick(cruiserContact,ship.Pose(Time).Center);
            if(part.Kind!=3&&(chosen==null||part.Kind!=2))
            {
                foreach(var bot in Bots)
                    if(bot.IsCt&&bot.Alive&&SpotBot(bot,origin))Pick(bot,bot.Eye-new V(0,0,20));
                if(Side<0&&!Dead&&!Driving&&SpotPlayer(origin))Pick(player,player.Eye-new V(0,0,20));
                if(chosen==null&&part.Kind!=0)
                {
                    if(Strongholds.Open(sectors,true))Pick(b.HQ,Strongholds.Beacon(true));
                    foreach(var flag in sectors)
                        if(flag.Owner==-1&&flag.Hull>0)Pick(flag,flag.Center);
                }
            }
            if(chosen==null)
            {
                servo.Tracker.Clear();servo.GoalYaw=servo.GoalPitch=0;servo.Turn(dt);continue;
            }
            servo.Scan=Time+.05;
            bool ready=servo.Tracker.Observe(chosen,mark,Time,BotSkills[Difficulty],b.Serial*7+slot,out var aim);
            AimArm(b,slot,aim,player,dt,ready,false,chosen==cruiserContact||chosen is Base flyer&&InFlight(flyer),false);
        }
    }

    private void AimArm(Base b,int slot,V target,Player player,double dt,bool fire,bool personal,bool airborne,bool world)
    {
        var arm=b.Servos[slot-1];
        if(arm.Punch)return;
        Part part=b.GearSet.At(slot);
        var frame=FrameFor(b,false);
        V socket=Hardpoint.Turn(Hardpoint.Center(4,false,slot),b.Course);
        var pivot=frame.World(socket);
        var delta=frame.Local(target-pivot);
        var angle=AimAt(delta);
        double yaw=AngleTo(b.Course,angle.Yaw);
        arm.GoalYaw=Math.Clamp(yaw,-1.43,1.43);
        double upper=ArmElevation(part);
        arm.GoalPitch=Math.Clamp(angle.Pitch,-.91,upper);
        arm.Turn(dt);
        if(Math.Abs(yaw)>1.43||angle.Pitch<-.91||angle.Pitch>upper)
        {arm.State=DriveTracking.Limit;arm.TapUntil=0;return;}
        if(Math.Abs(arm.Yaw-yaw)>.009||Math.Abs(arm.Pitch-angle.Pitch)>.009)
        {arm.State=DriveTracking.Turning;return;}
        if(part.Kind==0)
        {
            arm.State=DriveTracking.Ready;
            if(fire&&Time>=arm.Next)StartFist(arm,part,personal);
            return;
        }
        if(part.Kind==3&&!airborne)
        {arm.State=DriveTracking.WrongTarget;return;}
        double reach=part.Kind==1?FlightRules.WeaponRange:Rig.ArmRange(part.Kind);
        if(!world&&delta.Length>reach){arm.State=DriveTracking.Range;return;}
        var bore=Hardpoint.Direction(b.Course+arm.Yaw,arm.Pitch);
        var tip=frame.World(socket+bore*Rig.ArmSpan(part.Kind));
        if((tip-pivot).Length>=delta.Length||!ClearBore(b,pivot,tip,player))
        {arm.State=DriveTracking.Cover;arm.TapUntil=0;return;}
        arm.State=DriveTracking.Ready;
        if(!fire||arm.Next>Time)return;
        arm.Burst=Time;arm.TapUntil=0;arm.Next=Time+Rig.ArmCycle(part);
        V axis=frame.Vector(bore);
        if(part.Kind==2)
        {
            shells.Add(new CannonRound(b,++flightSerial,1,tip,axis,personal,Time,part));
            VehicleVoice(Sound.Cannon,tip,personal,true);
            return;
        }
        var end=pivot+axis*reach;
        var hit=FirstContact(tip,end,1,null,tip,player,1,1,vehicle:b);
        V point=tip+(end-tip)*hit.Fraction;
        double amount=Rig.ArmDamage(part);
        if(part.Kind==1)
        {
            amount*=Discharge.Mounted((point-tip).Length);
            RapidTrace(tip,point,false,hit.Fraction<1);
        }
        else TraceLight(tip,point,0x74E8FF,false,"vapor");
        VehicleVoice(part.Kind==1?Sound.Coax:Sound.Arc,tip,personal);
        if(hit.Fraction>=1)return;
        int left=-1;
        bool blocked=hit.Kind==MossTarget.Hull&&hit.Vehicle is {} hull&&Balance.Factor(Rig.Effect(part.Kind),Balance.Chassis(hull.Unit))<=0;
        if(part.Kind==3&&hit.Kind==MossTarget.Cruiser)
            AircraftHit(b,hit.Id,amount,personal);
        else if(hit.Kind==MossTarget.Hull&&hit.Vehicle is {} unit)
            HitUnit(unit,amount*Balance.Factor(Rig.Effect(part.Kind),Balance.Chassis(unit.Unit)),personal);
        else if(part.Kind==1&&hit.Kind==MossTarget.Actor)
        {
            if(hit.Victim!=null)
            {
                if(personal)Hits++;
                Damage(hit.Victim,amount,personal,point,item:"BASTION",source:tip,impact:DamageType.Rapid,shotModules:Module.None);
            }
            else HurtPlayer(amount,player,tip,DamageType.Rapid);
        }
        else if(hit.Kind is MossTarget.Surface or MossTarget.Breach)AddImpact(new(point,Time,false){Normal=hit.Normal});
        else if(part.Kind==1&&hit.Kind!=MossTarget.Ally)
            left=MountedStructure(hit,1,point,amount*.34,false,personal);
        if(personal)RangeReport((point-tip).Length,hit.Kind,stopped:blocked,remaining:left);
    }

    private void StartFist(Servo servo,Part part,bool personal)
    {
        servo.Personal=personal;servo.Punch=true;servo.TapUntil=0;servo.Burst=Time;
        servo.Next=Time+Rig.ArmCycle(part);
        if(personal)Cue(Sound.ServoLoad);
    }

    private void StrikeFist(Base b,int slot,Player player)
    {
        var arm=b.Servos[slot-1];
        var frame=FrameFor(b,false);
        V start=frame.World(Hardpoint.Turn(Hardpoint.Center(4,false,slot),b.Course));
        var axis=frame.Vector(Hardpoint.Direction(b.Course+arm.Yaw,arm.Pitch));
        var reach=Rig.ArmRange(0);
        bool Within(V p,Base? victim=null)
        {
            V d=p-start;
            return d.Length<=reach&&axis.Dot(d.Unit)>.69&&FireTrace(start,p,b,victim)>.999;
        }
        bool personal=arm.Personal;
        double amount=Rig.ArmDamage(b.GearSet.At(slot));
        foreach(var bot in Bots)
        {
            var chest=bot.Eye-new V(0,0,21);
            if(!bot.Alive||bot.Pilot||!bot.IsCt||!Within(chest))continue;
            if(personal)Hits++;
            Damage(bot,amount,personal,chest,item:"BASTION",source:start,impact:DamageType.Standard,shotModules:Module.None);
        }
        if(Side<0&&!Driving&&!Dead&&Within(player.Eye-new V(0,0,21)))HurtPlayer(amount,player,start);
        foreach(var unit in BaseFor(true).Vehicles)
            if(unit.Unit!=0&&unit.AirUntil<=Time&&!InFlight(unit)&&Within(UnitCenter(unit),unit))HitUnit(unit,Rig.FistHull(amount),personal);
        var hit=FirstSolid(start,start+axis*reach,1,ignore:b);
        double length=reach*hit.Fraction;
        var point=start+axis*(hit.Kind is MossTarget.Breach or MossTarget.Extractor?length:Math.Min(110,length));
        VehicleVoice(Sound.PowerFist,point,personal,true);
        if(hit.Kind==MossTarget.Breach&&BreakPanel(hit.Id,point,amount).After==0)return;
        if(hit.Kind==MossTarget.Extractor&&HitExtractor(hit.Id,1,amount).After==0)return;
        AddImpact(new(point,Time,false){Normal=axis*-1,Spark=true});
    }
}
