namespace CadDustLab;
public sealed partial class Combat
{
    internal void ReviewSiege(Player p,Action<string,Frame> save,TextWriter report)
    {
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException("Slam / "+part+" / "+Time);
            report.WriteLine("Slam / "+part);
        }
        RestartRound(p,true);Time=freezeEnds+10;Bots.Clear();rival.Unit=0;
        var b=home;
        b.Unit=4;b.Hull=HullCapacity(4);b.GearSet=Rig.StandardArms;
        b.Course=b.Azimuth=b.NextAttack=0;b.Burst=-100;b.AirUntil=0;
        b.Position=Ride(4,new V(852,328,64.03),0);
        Check(ClearHull(b.Position,0),"clear assembly pad");
        BeginDrive(p);entryEnds=0;preferCabin=false;SyncCamera();
        foreach(var servo in b.Servos)servo.Reset(Time);
        var arm=b.Servos[0];
        var fv=FrameFor(b,false);
        V foot=fv.World(Hardpoint.Center(4,false,1)+Hardpoint.Direction(0,RamStroke.Incline)*RamStroke.Contact);
        V z=new(0,0,1);
        V direction=new(1,0,0);
        scene.HideInterface=true;
        Frame Watch(double angle,double distance,double height)
        {
            V target=b.Position+new V(24,12,-4);
            var offset=new V(Math.Cos(angle)*distance,Math.Sin(angle)*distance,height);
            var eye=target+offset;
            var camera=new CameraPose(eye,Math.Atan2(-offset.X,-offset.Y),-Math.Asin(height/offset.Length));
            return scene.Render(Time,camera,Snapshot() with{Drive=default,Hidden=true,PlayerEye=eye,Notice="",Actors=Array.Empty<ActorView>()});
        }
        for(int frame=0;frame<83;frame++)
        {
            if(frame==6)StartFist(arm,b.GearSet.Left,true);
            if(frame==38)BastionPulse();
            if(frame==40)Check(arm.SlamPending,"wind-up");
            if(frame==52)Check(tremors.Count==0,"no force before contact");
            ArmTick(b,p,.04);
            if(frame==53)Check(!arm.SlamPending&&tremors.Count==1,"one impact");
            if(frame==54)
            {
                b.GearSet=b.GearSet with{Right=new(0,1)};
                Check(!BeginSlam(b,true),"two claws share the recharge");
                b.GearSet=Rig.StandardArms;
            }
            if(frame is 11 or 47 or 54 or 57)
                save("breach-"+frame,Watch(.96,frame>=53?298:204,frame>=53?116:29));
            Time+=.04;
        }
        scene.HideInterface=false;
        Check(Tremors().Length==0&&b.View(false,Time).SlamCooldown>7,"effect expires independently of recharge");
        save("breach-controls",scene.Render(Time,chase,Snapshot()));
        Check(SiegeWave.Radius>LandingWave.Radius,"extends past the jet landing");
        var hostile=new Bot{Id=8,IsCt=true,Enemy=true,Health=900,Eye=foot+z*64+direction*68};
        var friendly=new Bot{Id=7,IsCt=false,Enemy=false,Health=900,Eye=hostile.Eye+new V(0,16,0)};
        var rear=new Bot{Id=6,IsCt=true,Enemy=true,Health=900,Eye=foot+z*64+direction*170};
        var far=new Bot{Id=5,IsCt=true,Enemy=true,Health=900,Eye=foot+z*64+direction*(SiegeWave.Radius+30)};
        Bots.AddRange(new[]{hostile,friendly,rear,far});
        var old=scene.Shelters;
        int slot=Sector.Count+2;
        var center=foot+direction*119;
        var panel=new ShelterWall(center-new V(9,53,9),center+new V(5,53,95),0){Slot=slot,Side=-1};
        scene.Shelters=old.Append(panel).ToArray();endurance[slot]=215;
        CrushArea(b,foot+z*5,true,1,p);
        Check(hostile.Health<810&&hostile.DisruptedUntil>Time,"damage and stagger");
        Check(rear.Health==900&&endurance[slot]==0,"cover breaks before the next wave only");
        Check(friendly.Health==900&&far.Health==900,"team and range");
        scene.Shelters=old;
        Time+=RamStroke.Reset;
        Check(BeginSlam(b,true),"recharge complete");
        b.GearSet=b.GearSet with{Left=new(2,1)};
        Time+=RamStroke.Hit+.01;QuakeTick(b,1,p);
        Check(!arm.SlamPending&&Tremors().Length==0,"no phantom impact if removed");
        Bots.Clear();b.GearSet=Rig.StandardArms;arm.Reset(Time);
        scene.HideInterface=true;arm.Pitch=-.29;
        V centerGrip=GripHub(b,1,FrameFor(b,false),0);
        V site=centerGrip with{Z=scene.RoadLevel(centerGrip)};
        var dummy=new Bot{Id=12,Enemy=true,IsCt=true,Health=1,Heading=-Math.PI*.5,Eye=site};
        Bots.Add(dummy);int before=Kills;
        for(int frame=0;frame<65;frame++)
        {
            if(frame==8)StartFist(arm,b.GearSet.Left,true);
            ArmTick(b,p,.032);
            if(frame==14)Check(dummy.Alive,"claw does not reach early");
            if(frame==16)Check(!dummy.Alive&&dummy.Knock is {Caught:true}&&arm.Gripped==dummy&&
                dummy.End==EndEffect.Burst&&HelpWindow(dummy)<=0,"lethal contact latches an exposed chassis");
            if(frame==24)Check(dummy.Knock?.Hub.Z>site.Z+12,"lift follows the arm joint");
            if(frame is 11 or 26 or 38)
            {
                var target=b.Position+new V(42,8,17);
                var offset=new V(123,218,49);
                var eye=target+offset;
                var camera=new CameraPose(eye,Math.Atan2(-offset.X,-offset.Y),-Math.Asin(offset.Z/offset.Length));
                save("grip-"+frame.ToString("000"),scene.Render(Time,camera,Snapshot() with
                    {Drive=default,Hidden=true,PlayerEye=eye,PlayerYaw=camera.Yaw,Notice=""}));
            }
            Time+=.032;
        }
        Check(arm.Gripped==null&&arm.ArmPose(Time,b.GearSet.Left).Seize==0&&Kills==before+1,
            "release and one reward");
        dummy.Health=900;dummy.Knock=null;dummy.DeadAt=-1;arm.Reset(Time);arm.Pitch=-.29;
        StartFist(arm,b.GearSet.Left,true);Time+=.22;ArmTick(b,p,.02);
        Check(dummy.Health is >0 and <900&&arm.Gripped==null&&dummy.Knock==null,"no grapple on a surviving opponent");
        Bots.Clear();scene.HideInterface=false;
        b.Unit=0;
    }
}
