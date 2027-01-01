namespace CadDustLab;

public sealed partial class Combat
{
    // Independent bearing and distance bands. A firefight on the far left
    // must not suppress a close report on the right or a detonation behind.
    private readonly double[] heardUntil=new double[4*8];
    private double nearMissAt,shieldSoundAt;
    private void ResetSoundstage()
    {
        Array.Clear(heardUntil,0,heardUntil.Length);
        impactAt=nearMissAt=shieldSoundAt=ambienceAt=motorAt=0;
        Array.Clear(engines,0,engines.Length);
    }
    private void WorldSound(Sound kind,V point,bool blast=false,float power=1,V? listener=null,double? facing=null,int emitter=0)
    {
        if(!SoundOn||planning||Stepped==null&&Played==null)return;
        var origin=listener??HearingEye;
        var delta=point-origin;
        double distance=delta.Length;
        bool electric=kind is Sound.Evaporate or Sound.Reactor;
        double reach=kind switch
        {
            Sound.ShellImpact=>4600,Sound.Approach=>580,Sound.WeldArc or Sound.Rivet=>652,
            Sound.OnlineEast or Sound.OnlineWest=>935,_=>blast?3850:electric?1760:3010
        };
        if(distance>reach)return;
        double yaw=facing??HearingYaw;
        var right=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        double across=delta.Dot(right),ahead=delta.Dot(new V(-right.Y,right.X,0));
        int bearing=((int)Math.Floor(Math.Atan2(across,ahead)*4/Math.PI+.5)+8)%8;
        int band=blast?3:electric?2:distance>790?1:0;
        int slot=band*8+bearing;
        if(kind is not (Sound.Flyby or Sound.Approach or Sound.Footing or Sound.Collapse)&&Time<heardUntil[slot])return;
        double gain=(blast?.96:.81)*Math.Pow(1-distance/reach,1.08)/(1+distance/(blast?1510:590));
        bool covered=distance>42&&distance<1580&&scene.Trace(origin,point)<.988;
        if(covered)gain*=blast?.65:.47;
        if(kind==Sound.ShellImpact&&distance<3800)gain=Math.Max(gain,.115*(covered?.5:1));
        gain*=power;
        if(gain<.014)return;
        if(kind!=Sound.Approach)heardUntil[slot]=Time+(blast?.084:distance<530?.038:distance<1060?.076:.19);
        if(Stepped==null){Cue(kind);return;}
        double filter=covered?.18:Math.Clamp(1-distance/1970,.16,.99);
        if(ahead<0)filter*=.63;
        double pan=across/Math.Max(47,distance);
        var pitch=(float)(1+.037*Math.Sin(21*Time+point.X*.025+point.Y*.03));
        int delay=(int)(22050*Math.Min(.19,distance/12348)); // 36 units per metre
        Stepped(new(kind,(float)gain,(float)Math.Clamp(pan,-.97,.97),(float)filter,true,delay,pitch,emitter));
    }
    // The guest already receives world-space shots and actor travel. Project
    // them at the guest's ear, never at the host camera. Each world snapshot
    // may arrive repeatedly or skip samples on a slow shared folder.
    private CombatSnapshot? heardRoom;
    private void HearRoom(CombatSnapshot now)
    {
        var old=heardRoom;
        if(old!=null&&now.Time==old.Time)return;
        heardRoom=now;
        if(old==null||now.Time<old.Time){ResetSoundstage();return;}
        if(!SoundOn||now.Freeze>0)return;
        Ambient();
        Engines(now);
        double dt=now.Time-old.Time;
        bool Fresh(double at)=>at>old.Time&&at<=now.Time&&now.Time-at<=.24;
        void Listen(Sound sound,V at,bool loud=false)=>WorldSound(sound,at,loud,1,now.PlayerEye,now.PlayerYaw);
        GuestDrops(now,old);
        foreach(var job in now.Projects)
        {
            if(job.Paused||job.Kind==Purchase.Reclaim||job.Progress<10||dt>.35)continue;
            foreach(var prior in old.Projects)
            {
                if(prior.Kind!=job.Kind||prior.Slot!=job.Slot||prior.East!=job.East||prior.Level!=job.Level)continue;
                WorkSound(job.Target,prior.Progress,job.Progress,100,now);
                break;
            }
        }
        foreach(var wave in now.Incoming)
        {
            bool near=wave.Distance(now.PlayerEye)<wave.Radius+340;
            if(near&&!old.Incoming.Any(x=>x.Id==wave.Id&&x.Distance(old.PlayerEye)<x.Radius+340))Cue(Sound.AirAlert);
            if(Fresh(wave.Rush))WorldSound(Sound.Flyby,wave.Jet(wave.Rush+.42).Center,true,1.42f,now.PlayerEye,now.PlayerYaw);
        }
        if(dt<=.24)foreach(var missile in now.Flights)
        {
            if(missile.Source==now.Viewer)continue;
            var prior=Array.Find(old.Flights,p=>p.Id==missile.Id);
            if(prior.Id==missile.Id)
            {
                if(missile.Rocket&&prior.Travel>65)
                    PassingRocket(prior.Center,missile.Center,now.PlayerEye,now.PlayerYaw);
            }
            else if(missile.Travel<260)
            {
                Sound cue=missile.Cannon>0?missile.Side>0?Sound.Cannon:Sound.Reactor:
                    missile.Grenade?missile.Side>0?Sound.Lob:Sound.IonLob:missile.Rocket?missile.Cassette?missile.Side>0?Sound.Salvo:Sound.Triad:
                    missile.Side>0?Sound.Ignition:Sound.Rift:missile.Side>0?Sound.Comet:Sound.Nova;
                Listen(cue,missile.Center-missile.Axis*missile.Travel,missile.Rocket||missile.Cannon>0);
            }
        }
        foreach(var shot in now.Trails)
        {
            if(!Fresh(shot.Time)||shot.Secondary||shot.Kind==TrailKind.Service)continue;
            if(shot.MountedGun)Listen(shot.Machine?Sound.Sentry:Sound.Rotary,shot.Start);
            else if(shot.Gun is {} id&&Kits.TryGetValue(id,out var kit))
            {
                if(shot.Source!=now.Viewer)Listen(Armory.Report(kit,shot.Machine),shot.Start);
            }
            else if(shot.Kind==TrailKind.Shell&&shot.Size>4)Listen(shot.Machine?Sound.Reactor:Sound.Cannon,shot.Start,true);
            else Listen(shot.Machine||shot.Kind is TrailKind.Plasma or TrailKind.Laser?Sound.Lattice:Sound.Coax,shot.Start);
        }
        foreach(var ruin in now.Debris)
        {
            if(ruin.Kind<2||!Fresh(ruin.Start))continue;
            Listen(ruin.Kind==2?Sound.Collapse:ruin.East?Sound.OnlineEast:Sound.OnlineWest,
                ruin.Base+SocketHeight,ruin.Kind==2);
        }
        foreach(var burst in now.Bursts)
            if(Fresh(burst.Start))Listen(burst.Radius>0?Sound.ShellImpact:burst.Rocket?Sound.Detonate:Sound.Pulse,burst.Center,true);
        foreach(var fire in now.Streams)
            if(fire.Source!=now.Viewer&&Fresh(fire.At)&&
                (int)(old.Time/.15)!=(int)(now.Time/.15))
                WorldSound(fire.Ionic?Sound.Flare:Sound.Torch,fire.Origin,false,1,now.PlayerEye,now.PlayerYaw,fire.Source);
        if(dt>.24||now.Dead||old.Dead||now.Viewer!=old.Viewer)return;
        StepSound(old.PlayerEye,now.PlayerEye,0,now.PlayerTeam==Team.CT,old.WalkPhase*100,dt,false,veiled:now.Veil>.5,listener:now,suitIndex:now.Pilot.Suit);
        foreach(var actor in now.Actors)
        {
            if(actor.Id==now.Viewer)continue;
            ActorView? prior=null;
            foreach(var other in old.Actors)if(actor.Id==other.Id){prior=other;break;}
            if(prior==null||prior.Fall>0)continue;
            if(actor.Fall>0)
            {
                if(actor.End==EndEffect.Mist)Listen(Sound.Evaporate,actor.Eye);
                continue;
            }
            if(actor.Kit=="knife")
            {
                if(actor.Veil>0&&prior.Veil<=0)CloseSound(Sound.Cloak,actor.Eye,listener:now);
                if(actor.Veil<=0&&prior.Veil>0)CloseSound(Sound.Reveal,actor.Eye,listener:now);
                if(actor.LeftEdge!=prior.LeftEdge||actor.EdgeMotion<0&&prior.EdgeMotion>=0)
                    CloseSound(!now.Bomb.Enabled&&actor.IsCt?actor.EdgeKit switch
                        {1=>Sound.Lance,2=>Sound.Cleaver,_=>Sound.Shard}:Sound.Blade,actor.Eye,listener:now);
            }
            StepSound(prior.Eye,actor.Eye,actor.Id==0?-1:actor.Id,actor.IsCt,prior.WalkPhase*100,dt,
                false,veiled:actor.Veil>.5,listener:now,suitIndex:actor.Suit);
        }
    }
    private readonly (double At,double Travel)[] engines=new (double,double)[10];
    private void Engines(CombatSnapshot? frame=null)
    {
        double clock=frame?.Time??Time;
        if(Demolition||planning||!SoundOn||Stepped==null||clock<motorAt)return;
        motorAt=clock+.135;
        var ear=frame?.PlayerEye??lastEye;
        double yaw=frame?.PlayerYaw??lastYaw;
        var right=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        void Motor(int unit,bool east,V point,double travel,bool personal)
        {
            if(Titan.Is(unit))unit=unit==Titan.Rampart?2:4;
            if(unit is <1 or >4)return;
            int id=unit+(east?5:0);
            var (previous,odometer)=engines[id];
            engines[id]=(clock,travel);
            V at=point+new V(0,0,Strongholds.HullOffset(unit));
            V delta=at-ear;
            double range=unit==3?1750:1170;
            double distance=personal?0:delta.Length;
            if(distance>=range)return;
            double speed=clock-previous is >0 and <.45?(travel-odometer)/(clock-previous):0;
            double load=Math.Clamp(speed/MaxVelocity(unit),0,1.3);
            double volume=(personal?.36:.68)*(.31+.62*load)*Math.Pow(1-distance/range,1.7);
            if(volume<.025)return;
            bool covered=!personal&&scene.Trace(ear,at)<.985;
            double pan=personal?0:delta.Dot(right)/Math.Max(73,distance);
            double pitch=(unit==1?.88:unit==3?.92:.76)+load*(unit==3?.18:.32);
            var kind=unit==3?Sound.Turbine:east&&unit!=4?Sound.Hover:Sound.Motor;
            Stepped(new(kind,(float)(volume*(covered?.45:1)),(float)Math.Clamp(pan,-.97,.97),
                covered?.12f:personal?.74f:.57f,!personal,0,(float)pitch,id));
            if(unit==4&&load>.05&&Math.Floor(travel/76)>Math.Floor(odometer/76))
                Stepped(new(Sound.Land,(float)(volume*(covered?.21:.73)),(float)pan,.42f,!personal,Speed:.78f));
        }
        void Visit(BaseView v)
        {
            if(!v.Vacant&&v.AirTime<=0)Motor(v.Unit,v.East,v.Position,v.Travel,false);
        }
        if(frame!=null)
        {
            Visit(frame.Economy.Home);
            Visit(frame.Economy.Rival);
            foreach(var v in frame.OtherVehicles)Visit(v);
            return;
        }
        void Fleet(Base team)
        {
            foreach(var v in team.Vehicles)
            {
                bool personal=Driving&&v==home;
                if(v.Unit>0&&v.AirUntil<=Time&&(personal||v.Driver!=null||v.Autonomous))
                    Motor(v.Unit,Machine(v),v.Position,v.Travel,personal);
            }
        }
        Fleet(home);Fleet(rival);
    }
    private void PassingRocket(V start,V end,V listener,double yaw)
    {
        if(Stepped==null||!SoundOn||planning||Time<nearMissAt)return;
        // The crossing must be in this segment. An approaching missile
        // does not play a new sound at every simulation substep.
        var line=end-start;
        double d=line.Dot(line);
        if(d<1e-8)return;
        double t=(listener-start).Dot(line)/d;
        if(t<0||t>=1)return;
        var delta=start+line*t-listener;
        if(delta.Length is <11 or >165||scene.Trace(listener,listener+delta)<.998)return;
        double pan=delta.Unit.Dot(new V(Math.Cos(yaw),-Math.Sin(yaw),0));
        nearMissAt=Time+.17;
        Stepped(new(Sound.Passing,(float)(.77*(1-delta.Length/194)),(float)pan,.91f,true));
    }
    private void FlyBy(V start,V end)
    {
        if(Stepped==null||!SoundOn||planning||Dead||Time<nearMissAt)return;
        var line=end-start;
        double length=line.Length;
        if(length<115)return;
        double t=(lastEye-start).Dot(line)/(length*length);
        if(t<=0||t>=1)return;
        var delta=start+line*t-lastEye;
        if(delta.Length is <11 or >74||scene.Trace(lastEye,lastEye+delta)<.998)return;
        double pan=delta.Unit.Dot(new V(Math.Cos(lastYaw),-Math.Sin(lastYaw),0));
        nearMissAt=Time+.21;
        Stepped(new(Sound.Ricochet,(float)(.52*(1-delta.Length/85)),(float)pan,.84f,true));
    }
    private void VehicleVoice(Sound kind,V source,bool personal,bool heavy=false)
    {
        if(!personal){WorldSound(kind,source,heavy);return;}
        if(!SoundOn||planning)return;
        if(Stepped==null){Cue(kind);return;}
        double offset=(source-home.Position).Dot(new V(Math.Cos(lastYaw),-Math.Sin(lastYaw),0));
        // Preserve the two firing positions even in the driver's view.
        Stepped(new(kind,kind==Sound.Coax?.79f:1f,(float)Math.Clamp(offset/82,-.7,.7),
            1,false,0,(float)(1+.032*Math.Sin(Time*25+offset*.31))));
    }
    private void ReportDamage(int shieldBefore,int taken)
    {
        if(shieldBefore>Armor&&Time>=shieldSoundAt)
        {
            Cue(Sound.ShieldImpact);shieldSoundAt=Time+.12;
        }
        if(taken>0)Cue(Sound.Hurt);
    }
}
