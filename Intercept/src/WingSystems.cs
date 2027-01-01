namespace CadDustLab;

// Coordinates in the same model frame as Fleet. The slot guide projects these
// points directly, so it remains attached when the player rotates the preview.
internal static class Hardpoint
{
    internal static V Center(int unit,bool east,int slot,int main=0)
    {
        if(slot==0)return new Mount(unit,east,main,0,0,0).Local(16);
        if(slot==4)return unit switch{1=>new(24,0,0),3=>new(29,0,0),4 when !east=>new(15,0,10),_=>new(30,0,6)};
        if(slot==3)return east?new(-32,0,29):new(-17,0,43);
        int k=slot==1?1:-1;
        return unit switch{1=>new(4,east?28:24,east?12:9),
            2=>east?new(9,31*k,19):new(9,32*k,7),
            3=>new(5,24*k,-6),
            Titan.Rampart=>new(4,54*k,18),
            Titan.Colossus=>new(-6,41*k,Titan.Bridge-8),
            _=>east?new(11,33*k,14):new(-2,25*k,12)};
    }
    internal static double Bearing(int unit,double course,double head)=>unit==Titan.Colossus?head:course;
    internal static double Span(int kind)=>kind==1?23:kind==2?31:16;
    internal const double Spacing=2.7;
    internal static V PodTip(V socket,int unit,int kind,double yaw,double pitch,int bore)
    {
        V tip=socket+Direction(yaw,pitch)*Span(kind);
        return unit==Titan.Rampart?tip+new V(-Math.Sin(yaw),Math.Cos(yaw),0)*(Spacing*bore):tip;
    }
    internal static V Direction(double yaw,double pitch)=>new(Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(yaw)*Math.Cos(pitch),Math.Sin(pitch));
    internal static V Turn(V v,double yaw)
    {
        double c=Math.Cos(yaw),s=Math.Sin(yaw);
        return new(c*v.X-s*v.Y,s*v.X+c*v.Y,v.Z);
    }
}
public sealed partial class Combat
{
    private sealed class Servo
    {
        public double Yaw,Pitch,Next,Scan,Burst=-100,GoalYaw,GoalPitch;
        public readonly Gunner Tracker=new();
        public double TapUntil;
        public int Victim=-1,Bore=1;
        public bool Punch,Personal,SlamPending;
        public double SlamStart=-100,GripAt=-100;
        public Bot? Gripped;
        public ServoPose ArmPose(double time,Part part)=>new(Yaw,Pitch,Math.Clamp(1-(time-Burst)/(part.Kind==0?RamStroke.Quick:.1),0,1))
            {Seize=part.Kind==0?Math.Clamp(1-(time-GripAt)/BreakPose.Release,0,1):0,
             Slam=part.Kind==0?Math.Clamp(1-(time-SlamStart)/RamStroke.Duration,0,1):0};
        public DriveTracking State;
        public void Reset(double time)
        {
            Victim=-1;Bore=1;Gripped=null;GripAt=SlamStart=-100;SlamPending=Punch=Personal=false;Tracker.Clear();Yaw=Pitch=GoalYaw=GoalPitch=TapUntil=0;Scan=Next=time;Burst=-100;State=default;
        }
        public void Turn(double dt)
        {
            double step=dt*4.4;
            Yaw+=Math.Clamp(AngleTo(Yaw,GoalYaw),-step,step);
            Pitch+=Math.Clamp(GoalPitch-Pitch,-step,step);
        }
        public ServoPose Pose(double time)=>new(Yaw,Pitch,BarrelMotion.Pulse(time-Burst,false)){Bore=Bore};
    }
    internal static double PodReach(int kind,int unit)=>unit==Titan.Colossus?1512:unit==Titan.Rampart?1116:unit==3||kind==3?FlightRules.AntiAir(unit):
        unit==2?kind==1?1470:1580:kind==1?350:545;
    private static bool InArc(int slot,double angle,int unit=0)=>
        slot==3||Math.Abs(angle)<=2.04&&(slot==1?angle:-angle)>=InnerSector(unit);
    private static double InnerSector(int unit)=>unit==Titan.Rampart?-.13:unit==Titan.Colossus?-.73:-.4;
    private void PodTick(Base v,bool east,Player player,double dt)
    {
        if(Rig.Bastion(v.Unit,east))
        {
            if(v.AirUntil<=Time)ArmTick(v,player,dt);
            return;
        }
        if(!v.GearSet.Armed||v.Unit==0||v.AirUntil>0||!v.Autonomous&&v.Driver is not {Pilot:true,Health:>0}&&!(v==home&&Driving))return;
        var frame=FrameFor(v,east);
        V ToWorld(V p)=>frame.World(p);
        bool local=Allied(v);
        double bearing=Hardpoint.Bearing(v.Unit,v.Course,v.Azimuth);
        // Prefer a second visible target for the other head. The last lock
        // survives the other servo's slower scan cadence, not a dead target.
        for(int i=1;i<=3;i++)
        {
            Part part=v.GearSet.At(i);
            if(part.Kind==0)continue;
            var servo=v.Servos[i-1];
            if(v==home&&Driving&&(EntryLeft>0||PilotConfig.Manual||ActiveGroup==i||
                (pilotTriggers&(1<<i))!=0||servo.TapUntil>Time))continue;
            servo.State=default;
            servo.Turn(dt);
            if(Time<servo.Scan)continue;
            servo.Scan=Time+.17;
            V socket=Hardpoint.Turn(Hardpoint.Center(v.Unit,east,i),bearing),origin=ToWorld(socket);
            V target=default;
            Bot? infantry=null;Base? hull=null;bool commander=false;
            bool split=v.Unit==Titan.Colossus;
            double range=PodReach(part.Kind,v.Unit),best=double.MaxValue;
            var otherBeam=v.Servos[i==1?1:0];
            bool ship=false;
            void Pick(V p,Bot? bot,Base? vehicle,bool large=false)
            {
                V d=frame.Local(p-origin);
                double length=d.Length;if(length>=range||length<1)return;
                int victim=bot?.Id??0;
                double score=length+(split&&otherBeam.Victim==victim?range:0);
                if(score>=best)return;
                double angle=AngleTo(bearing,Math.Atan2(d.Y,d.X));
                if(!InArc(i,angle,v.Unit))return;
                if(FireTrace(origin,p,v,vehicle)<.999)return;
                infantry=bot;hull=vehicle;target=p;best=score;
                commander=bot==null&&vehicle==null&&!large;ship=large;
            }
            if(part.Kind==1)
            {
                foreach(var bot in Bots)
                    if(bot.Alive&&bot.IsCt!=east&&SpotBot(bot,origin))Pick(bot.Eye-new V(0,0,16),bot,null);
                if(!local&&!Dead&&!Driving&&SpotPlayer(origin))Pick(player.Eye-new V(0,0,16),null,null);
            }
            else foreach(var other in BaseFor(!east).Vehicles)
                if(other.Unit>0&&other.AirUntil<=0&&InFlight(other)==(part.Kind==3))Pick(HullAim(other),null,other);
            if(part.Kind==3&&cruiser is {Hull:>0} c&&c.Side!=(east?-1:1))Pick(c.Pose(Time).Center,null,null,true);
            if(hull==null&&infantry==null&&!commander&&!ship)
            {
                servo.Victim=-1;servo.Tracker.Clear();servo.GoalYaw=servo.GoalPitch=0;continue;
            }
            servo.Victim=infantry?.Id??0;
            bool ready=servo.Tracker.Observe(ship?cruiserContact:hull!=null?hull:commander?player:infantry!,target,Time,
                BotSkills[Difficulty],i+13*v.Serial,out var aim);
            var requested=AimAt(frame.Local(aim-origin));
            // Pick already rejected contacts outside the physical sector. A noisy
            // observation at its edge should stop at the limit, not freeze the servo.
            double yaw=AngleTo(bearing,requested.Yaw);
            if(i!=3)yaw=Math.Clamp(yaw,i==1?InnerSector(v.Unit):-2.04,i==1?2.04:-InnerSector(v.Unit));
            servo.Scan=Time+.055;
            servo.GoalYaw=yaw;servo.GoalPitch=requested.Pitch;
            if(!ready||Time<servo.Next)continue;
            V axis=frame.Vector(Hardpoint.Direction(bearing+servo.Yaw,servo.Pitch));
            V tip=ToWorld(Hardpoint.PodTip(socket,v.Unit,part.Kind,bearing+servo.Yaw,servo.Pitch,-servo.Bore));
            if(Math.Abs(AngleTo(servo.Yaw,yaw))>.035||Math.Abs(servo.Pitch-requested.Pitch)>.035||
                axis.Dot(aim-tip)<=0||!ClearBore(v,origin,tip,player))continue;
            var hit=GunRay(v,tip,axis,part.Kind==1&&!Titan.Is(v.Unit)?FlightRules.WeaponRange:PodReach(part.Kind,v.Unit),player);
            bool antiPerson=part.Kind==1;
            Base? struck=hit.Vehicle is {} unit&&(antiPerson||InFlight(unit)==(part.Kind==3))?unit:null;
            PodPulse(servo,part,tip,hit.Point,struck,antiPerson?hit.Soldier:null,antiPerson?hit.Commander:null,false,v,part.Kind==3?hit.Ship:0,hit.Contact);
        }
    }

    // One timing and damage path for AI, automatic support and the pilot.
    private void PodPulse(Servo servo,Part part,V tip,V target,Base? hull,Bot? infantry,Player? commander,bool personal,Base shooter,int ship,ProjectileContact contact)
    {
        bool east=Machine(shooter);
        if(shooter.Unit==Titan.Rampart)servo.Bore=-servo.Bore;
        servo.TapUntil=0;servo.Burst=Time;servo.Next=Time+Rig.Interval(part,shooter.Unit);servo.Scan=Time+.07;
        var type=Rig.Effect(part.Kind);double amount=Rig.Pulse(part);
        int color=part.Kind==1?0xFFBD5C:part.Kind==2?0xD6A4FF:0x74E8FF;
        double distance=(target-tip).Length;
        if(shooter.Unit==Titan.Colossus)
        {
            type=DamageType.Plasma;amount=23;

            KeepTrail(new(tip,target,Time,0x39FFCA){Kind=TrailKind.Laser,Size=4.2,Life=.145,Machine=true,Human=personal});
        }
        else if(shooter.Unit==3)
        {
            if(part.Kind==1)amount*=Discharge.Mounted(distance);
            AirTrace(tip,target,east,contact.Fraction<1,personal,
                part.Kind switch{1=>TrailKind.Scatter,2=>TrailKind.Plasma,_=>TrailKind.Laser});
        }
        else if(part.Kind==1)
        {
            if(shooter.Unit==Titan.Rampart)amount=15.5;
            amount*=Discharge.Mounted(distance);
            RapidTrace(tip,target,east,contact.Fraction<1,personal);
        }
        else TraceLight(tip,target,color,false,part.Kind==2?"pulse":"vapor");
        int remaining=-1,shield=infantry?.Vest??0;
        bool blocked=hull!=null&&Balance.Factor(type,Balance.Chassis(hull.Unit))==0;
        if(ship>0)AircraftHit(shooter,ship,amount,personal);
        else if(hull!=null)HitUnit(hull,amount*Balance.Factor(type,Balance.Chassis(hull.Unit)),personal);
        else if(infantry!=null)
        {
            if(personal)Hits++;
            Damage(infantry,amount,personal,target,item:shooter.Unit==Titan.Colossus?"HEAT":"POD",source:tip,impact:type);
        }
        else if(commander!=null&&!Dead)
        {
            HurtPlayer(amount,commander,tip,type);
            if(Dead)
            {
                FocusVehicle(shooter,shooter.Unit==Titan.Colossus?Language.Pick("Лазер","Laser"):Language.Pick("Турель","Turret"));
                Record(-1,0,east,shooter.Unit==Titan.Colossus?"HEAT":"POD");
            }
        }
        else if(contact.Fraction<1&&part.Kind!=3)
        {
            if(contact.Kind is MossTarget.Facility or MossTarget.Post or MossTarget.Factory or MossTarget.Station or MossTarget.Extractor or MossTarget.Breach or MossTarget.Base or MossTarget.Flag or MossTarget.Shield)
                remaining=MountedStructure(contact,east?-1:1,target,amount,part.Kind==2,personal);
            else if(personal&&contact.Kind==MossTarget.Surface)AddImpact(new(target,Time,false){Normal=contact.Normal});
        }
        if(personal)RangeReport(distance,contact.Fraction>=1?MossTarget.Range:contact.Kind,shield>(infantry?.Vest??0),
            stopped:blocked||contact.Kind==MossTarget.Cruiser&&ship==0,remaining:remaining);
        VehicleVoice(part.Kind==1?east?Sound.Lattice:Sound.Coax:part.Kind==2?Sound.Reactor:Sound.Arc,tip,personal);
        if(!personal&&part.Kind==1&&shooter.Unit!=Titan.Colossus)FlyBy(tip,target);
    }
}
