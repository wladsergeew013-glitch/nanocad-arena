namespace CadDustLab;

public sealed partial class Combat
{
    private static int FlightChecks()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var game=Range(scene,east,out var p);
                game.AerialGuns(p);
                foreach(int unit in new[]{1,2,4})
                {
                    game=Range(scene,east,out p);
                    game.GroundZenith(p,unit);
                }
                game=Range(scene,east,out p);
                game.FlightControl(p);
                game=Range(scene,east,out p);
                game.FlightInterception(p);
                game=Range(scene,east,out p);
                game.FlightService(p);
                game=Range(scene,east,out p);
                game.FlightLoss();
            }
        }
        return 0;
    }

    private void FlightControl(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Flight / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        rival.Unit=0;home.Unit=3;home.Hull=HullCapacity(3);home.AirUntil=0;
        home.HQ.AutoCrew=false;home.GearSet=default;
        home.Position=Strongholds.FlightPad(Side<0);
        home.Course=home.Azimuth=Side>0?0:Math.PI;
        player.Place(scene,home.Position+new V(0,142,0),0);lastEye=player.Eye;
        preferCabin=false;BeginDrive(player);
        double height=home.Position.Z;
        void Step(GameInput input=default,double elapsed=.04)
        {
            var start=home.Position;
            Advance(player,input,elapsed);
            if(!Driving)return;
            var frame=RenderCamera(player);
            Require((start-home.Position).Length<=elapsed*640+.01&&
                double.IsFinite(frame.Pitch)&&Math.Abs(frame.Pitch)<Math.PI/2&&scene.Contents(frame.Eye)!=-2&&
                home.Air.Valid&&home.Position.Z>=FlightRules.Deck-.05&&home.Position.Z<=FlightCeiling,
                $"airframe or camera {home.Position} {frame} {home.Air}");
        }
        void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
        for(int i=0;i<14;i++)Step(new GameInput{SpaceHeld=true});
        Require(home.Position.Z>height+60&&home.Air.Pitch>.11&&home.Air.Climb>120,"real lift and pitch");
        for(int i=0;i<9;i++)Step(new GameInput(Strafe:-1){SpaceHeld=true});
        Require(Math.Abs(home.Air.Bank)>.28&&Snapshot().Economy.Home.Air==home.Air,"bank in snapshot");
        var pose=FrameFor(home,Side<0);
        Require((pose.Vector(new V(0,0,1))-home.Air.Up(home.Course)).Length<.001,"gun mount follows wings");
        for(int i=0;i<9;i++)Step(new GameInput(Strafe:1){SpaceHeld=true});
        for(int i=0;i<225&&home.Position.Z<FlightCeiling;i++)Step(new GameInput{SpaceHeld=true},i%2==0?.02:.06);
        for(int i=0;i<18;i++)Step();
        Require(home.Position.Z==FlightCeiling&&Math.Abs(home.Air.Pitch)<.001&&Math.Abs(home.Air.Bank)<.001&&
            Snapshot().Drive.Altitude==1800,"level at 50 m");
        foreach(bool cabinMode in new[]{false,true})
        {
            preferCabin=cabinMode;
            foreach(int dy in new[]{1900,-3900,1900})
            {
                Step(new GameInput(Dy:dy));
                var camera=RenderCamera(player);
                Require(scene.CanOccupy(camera.Eye),"vertical camera has headroom");
                var shot=scene.Render(Time,camera,Snapshot());
                Require(shot.Polygons.Count>0&&shot.Labels.Any(l=>l.Text.Contains("50 m")),"full altitude HUD");
            }
        }
        Key(KeyActions.PreviousWeapon);Key(KeyActions.PreviousWeapon);
        Require(Snapshot().Drive.Zoom==4&&!Scoped,"4x pilot optic");
        Key('M');Key(KeyActions.PreviousWeapon);
        Require(MapOpen&&mapView.Level==1&&Magnification==4,"map wheel does not affect optic");
        Key('M');Key('R');Require(Magnification==1,"sight reset");
        Key('F');
        Require(Driving&&Snapshot().Drive.Landing&&home.Position.Z>FlightCeiling-20,"landing is not a teleport");
        for(int i=0;i<22;i++)Step();
        Require(home.Air.Pitch<-.19&&home.Position.Z<FlightCeiling-100,"descent and pitch");
        Key('F');Require(Driving&&landingPad==null,"abort descent");
        for(int i=0;i<11;i++)Step(new GameInput{SpaceHeld=true});
        Require(home.Air.Climb>0,"recover after abort");
        for(int i=0;i<12;i++)Step(new GameInput(Duck:true));
        Require(home.Air.Climb<0,"controlled descent");
        Key('F');
        for(int i=0;i<260&&Driving;i++)Step();
        Require(!Driving&&!Dead&&scene.CanOccupy(player.Eye)&&home.Air==default&&Math.Abs(home.Position.Z-height)<1,
            $"exit safely at pad {home.Position} {Snapshot().Notice}");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} flight, camera and landing checks");
    }

    private void FlightInterception(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"AI flight / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        var patrol=new V(888,1395,64.03);
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        rival.Unit=0;home.Unit=3;home.Hull=HullCapacity(3);home.Autonomous=true;
        home.AirUntil=home.NextAttack=home.ScanAt=0;home.GearSet=default;
        home.Position=Strongholds.FlightPad(Side<0);home.Course=Side>0?0:Math.PI;
        var launch=home.Position;
        Require(DepartureClear(launch,home.Course),"unobstructed takeoff column");
        var requester=new Bot{Id=8,Enemy=true,IsCt=Side>0,Eye=patrol,Health=100};
        Bots.Add(requester);
        Require(DispatchCruiser(patrol,requester),"hostile cruiser");
        Bots.Clear();
        bool hit=false;
        for(int i=0;i<240;i++)
        {
            Time+=.04;
            AssignVehicle(home,Side,null);
            FollowRoute(home,.04,player);
            if(home.Position.Z<FlightRules.Departure)
                Require(Across(launch,home.Position)<.01,"rise above rooftops before moving off");
            TurnHead(home,.04);
            if(!hit)AutoEngage(home,rival,Side,player);
            hit|=cruiser?.Hull<CruiserView.Armor;
            Require(VehicleSpace(3,home.Position,home.Course)&&home.Air.Valid,"safe route");
        }
        Require(Across(launch,home.Position)>900,"move towards the target after clearing roofs");
        Require(hit&&home.Assignment==InterceptOrder&&home.Position.Z>CruiserView.Altitude+130,
            $"intercept and get above the deck {home.Position} {home.Assignment} hit={hit}");
        rally=new V(1065,1915,64.03);
        AssignVehicle(home,Side,null);
        Require(home.Destination==rally&&home.Assignment==-1,"manual rally overrides intercept");
        var ship=cruiser!.Value;
        V hull=ship.Pose(Time).Center;
        home.Position=hull-new V(0,0,Strongholds.HullOffset(3)+120);
        Require(!ClearsShip(home.Position,home.Position+new V(0,0,60)),"no crossing through the ship");
        LiftAircraft(home,.04,1,null,0);
        Require(home.Air.Climb<0,"avoid rising into hull");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} interceptor and airspace checks");
    }

    private void FlightLoss()
    {
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Air loss / {scene.Arena.Name(Language)} side {Side} {message}");
        }
        var runway=Strongholds.FlightPad(Side<0);
        home.Unit=3;home.Hull=HullCapacity(3);home.AirUntil=0;
        home.Position=runway with{Z=FlightRules.Ceiling};
        var center=UnitCenter(home);
        Require(center.Z>1800,"test did not clear the old probe length");
        HitUnit(home,100000,false);
        var hull=salvage.Single();
        Require(home.Unit==0&&hull.Model==3&&hull.Value==34&&hull.Origin==center,"loss or salvage");
        Require(Math.Abs(hull.Point.Z-runway.Z)<1&&Across(hull.Point,runway)<.1,"landing point "+hull.Point.Z);
        var pieces=hull.Paths!;
        Require(pieces.Length>=5&&pieces[0].Time>2.2&&pieces[0].Time<CoolHull,"main arc");
        foreach(var part in pieces)
        {
            V halfway=part.Position(part.Time*.5);
            Require(halfway.Z>part.Rest.Z&&halfway.Z<center.Z&&part.Rest.Z<center.Z-1000&&
                part.Rest.Z>=0&&part.Rest.Z<240,"debris height");
            Require((part.Position(CoolHull)-part.Rest).Length<.001,"debris settled");
        }
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / flight loss at {center.Z:F0}, {pieces.Length} pieces landed, {hull.Value} metal");
    }

    private void FlightService(Player player)
    {
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Air service / {scene.Arena.Name(Language)} side {Side} {message}");
        }
        // No shortcuts to the destination. Follow the actual route from
        // patrol altitude, descend into the same service volume as the tank,
        // wait for real repair ticks and lift back into the patrol.
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        rival.Unit=0;home.Unit=3;home.Autonomous=true;
        home.AirUntil=home.NextAttack=home.ScanAt=0;home.GearSet=default;
        int maximum=HullCapacity(3);
        home.Hull=maximum/4;home.HQ.Works=1;home.Mask=0;
        var bay=Strongholds.Bay(Side<0);
        int gate=Strongholds.Gate(Side<0);
        sectors[gate]=new(gate,Side,Side,false);
        home.Position=bay with{Z=FlightRules.Ceiling};
        home.Course=Side>0?0:Math.PI;
        careAt=0;FacilitiesTick();
        Require(home.Hull==maximum/4,"repair must not reach a high pass");
        home.Position=new V(868,1472,FlightRules.Ceiling);
        int healed=0;
        bool rejoined=false;
        for(int i=0;i<1300;i++)
        {
            Time+=.04;
            AssignVehicle(home,Side,null);
            FollowRoute(home,.04,player);
            int old=home.Hull;
            FacilitiesTick();
            Require(VehicleSpace(3,home.Position,home.Course)&&home.Air.Valid,$"unsafe flight at {home.Position}");
            if(home.Hull>old)
            {
                Require((bay-home.Position).Length<370&&home.Hull-old==5,"real service tick");
                healed++;
            }
            if(home.Assignment==ServiceOrder)continue;
            Require(healed>0&&home.Hull*10>maximum*7,"left before repair");
            if(home.Assignment==Sector.Control&&home.Position.Z>FlightRules.Departure&&Across(home.Position,bay)>500){rejoined=true;break;}
        }
        Require(rejoined,$"no return to action / healed {healed} at {home.Position} goal {home.Destination}");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / flight from 50 m to service and back, {healed} ticks");
    }

    private void AerialGuns(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Weapons / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        home.Unit=rival.Unit=3;home.Hull=rival.Hull=HullCapacity(3);
        home.Course=0;home.AirUntil=rival.AirUntil=0;
        home.Position=new(TacticalView.West+290,TacticalView.South+295,FlightRules.Ceiling);
        rival.Position=new(TacticalView.East-320,TacticalView.North-340,980);
        double diagonal=(UnitCenter(home)-UnitCenter(rival)).Length;
        Require(diagonal/36>360&&FlightRules.WeaponRange>Math.Sqrt(TacticalView.Width*TacticalView.Width+
            TacticalView.Height*TacticalView.Height+Scene.SkyCeiling*Scene.SkyCeiling),"diagonal reach");
        cabin=player;entryEnds=0;
        void Face(V aim)
        {
            var origin=UnitCenter(home)+new V(0,0,45);
            var toward=(aim-origin).Unit;
            chase=new(origin,Math.Atan2(toward.X,toward.Y),Math.Asin(toward.Z));
        }
        void Fire()
        {
            for(int i=0;i<36;i++){Time+=.02;TrackView(new GameInput(Fire:true),.02);}
        }
        PilotConfig.Selected=0;
        foreach(int kind in new[]{0,1,2})
        {
            home.Module=kind;home.NextAttack=0;
            int before=rival.Hull=HullCapacity(3);
            Face(UnitCenter(rival));Fire();
            Require(rival.Hull<before&&sight.State==DriveTracking.Ready&&sight.Meters>360,
                $"pilot gun range / {kind} {sight}");
        }
        home.GearSet=new(default,new(3,1),default,default,default);
        Handle('2');
        Require(ActiveGroup==1&&Rig.Sockets(home.Unit,Side<0).Contains(ActiveGroup),"select actual wing hardpoint");
        rival.Hull=HullCapacity(3);
        Face(UnitCenter(rival));Fire();
        Require(rival.Hull<HullCapacity(3)&&home.Servos[0].State==DriveTracking.Ready,"anti-air pod across map");
        PilotConfig.Selected=0;home.GearSet=default;
        // Interception over the entire map including missile travel, not just
        // a lock indicator on the HUD. A stationary test target isolates range.
        void AntiAir(bool ground)
        {
            home.Unit=ground?1:3;home.Module=3;home.NextAttack=0;
            int before=rival.Hull=HullCapacity(3);
            bool launched=false;
            for(int i=0;i<690&&rival.Hull==before;i++)
            {
                Time+=.025;
                TurnHead(home,.025);SkyTick(home,rival,.025);
                launched|=home.Seeker!=null;
            }
            Require(launched&&rival.Hull<before,$"air lock and hit / ground {ground} / {home.Lock} {home.Elevation}");
        }
        AntiAir(false);
        home.Position=new(888,1395,64.03);
        rival.Position=home.Position with{Z=FlightRules.Ceiling};
        AntiAir(true);
        // Fire down at an actual target from the ceiling and ensure a newly
        // built solid roof occludes exactly the same line of fire.
        home.Unit=3;home.Module=0;home.NextAttack=0;home.GearSet=default;
        home.Position=rival.Position;
        rival.Unit=0;
        var enemy=new Bot{Id=8,Enemy=true,IsCt=Side>0,Eye=new(888,1395,64.03),Health=100};
        Bots.Add(enemy);
        // Use the physical pitch clamp and cabin origin, including the offset
        // from the mount. A synthetic chase pose can hide a blind spot.
        preferCabin=true;
        void DiveFire()
        {
            for(int i=0;i<60;i++)
            {
                Time+=.02;
                UpdateCabin(player,new GameInput(Dy:i==0?4000:0,Fire:true),.02);
            }
        }
        var previous=scene.Shelters;
        try
        {
            scene.Shelters=new[]{new ShelterWall(enemy.Eye-new V(111,111,-50),enemy.Eye+new V(111,111,81),0)};
            DiveFire();
            Require(cockpit&&Math.Abs(chase.Pitch+FlightRules.PitchLimit)<1e-6&&
                Across(chase.Eye,enemy.Eye)<.01,"maximum downward view over target");
            Require(enemy.Health==100,"cover stops plunging fire");
        }
        finally{scene.Shelters=previous;}
        DiveFire();
        Require(enemy.Health<100,$"fire straight down from high altitude / {sight}");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} flight weapon checks / target {diagonal/36:0} m");
    }

    private void GroundZenith(Player player,int unit)
    {
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Zenith / {scene.Arena.Name(Language)} side {Side} unit {unit} / {message}");
        }
        const double dt=.025;
        home.Unit=unit;home.Hull=HullCapacity(unit);home.Course=0;
        home.Position=new(888,1395,64.03);
        home.AirUntil=rival.AirUntil=0;
        bool arms=WalkingRig;
        int slot=arms?2:unit==4?3:unit==2&&Side<0?2:1;
        var zenith=new Part(3,1);
        var rig=arms?Rig.StandardArms:new Rig(new(unit==1?2:3,1),default,default,default,default);
        home.GearSet=rig.With(slot,zenith);
        Require(Rig.Sockets(unit,Side<0).Contains(slot),"compatible socket");
        preferCabin=true;BeginDrive(player);
        Time+=EntryDuration+.01;SyncCamera();
        PilotConfig.Manual=true;
        rival.Unit=3;rival.Hull=HullCapacity(3);
        rival.Position=home.Position+new V(2450,120,FlightRules.Ceiling-FlightRules.Deck);
        var servo=home.Servos[slot-1];
        void Follow(V point,bool main=false)
        {
            var delta=point-chase.Eye;
            double yaw=Math.Atan2(delta.X,delta.Y);
            double pitch=Math.Asin(delta.Z/delta.Length);
            double input=MouseScale*.0024;
            UpdateCabin(player,new GameInput(Dx:AngleTo(chase.Yaw,yaw)/input,Dy:(chase.Pitch-pitch)/input,
                Fire:main||arms||unit==1){Middle=!main&&!arms&&unit!=1},dt);
        }
        double slant=(UnitCenter(rival)-chase.Eye).Length;
        Require(slant>2800&&slant<FlightRules.AirDefence,"long range setup");
        if(unit==1)
        {
            for(int i=0;i<42;i++){Time+=dt;Follow(UnitCenter(rival),true);}
            Require(rival.Hull<HullCapacity(3)&&sight.State==DriveTracking.Ready&&
                (sight.Point-chase.Eye).Length>2800&&servo.Burst<=0,$"scout pulse reaches distant hull independently of Zenith / {sight} {rival.Hull}");
            rival.Hull=HullCapacity(3);
        }
        if(!arms)Handle('1'+slot);
        for(int i=0;i<54&&rival.Hull==HullCapacity(3);i++){Time+=dt;Follow(UnitCenter(rival));}
        Require(rival.Hull<HullCapacity(3)&&servo.State==DriveTracking.Ready,$"50 m target from cab / {sight}");

        rival.Hull=HullCapacity(3);
        rival.Position=home.Position+new V(3020,120,FlightRules.Ceiling-FlightRules.Deck);
        for(int i=0;i<54;i++){Time+=dt;Follow(UnitCenter(rival));}
        Require(servo.State==DriveTracking.Range&&rival.Hull==HullCapacity(3),$"outside 90 m ground limit / {sight}");
        Time+=dt;UpdateCabin(player,new GameInput(Dy:-4000),dt);
        Require(Math.Abs(chase.Pitch-FlightRules.PitchLimit)<1e-6,"maximum upward view");
        Time+=dt;UpdateCabin(player,new GameInput(Dy:3),dt);
        Require(chase.Pitch<FlightRules.PitchLimit-.001,"no dead zone at the vertical stop");
        rival.Position=home.Position+new V(410,85,FlightRules.Ceiling-FlightRules.Deck);
        for(int i=0;i<54&&rival.Hull==HullCapacity(3);i++){Time+=dt;Follow(UnitCenter(rival));}
        Require(rival.Hull<HullCapacity(3)&&servo.Pitch>1.2,$"steep-angle interception / {sight}");

        rival.Unit=0;
        // Leave the right-hand bore clear of the viaduct-side ruin on Glacier.
        var patrol=home.Position+new V(1880,450,0);
        var caller=new Bot{Id=7,Enemy=true,IsCt=Side>0,Eye=patrol,Health=100};
        Bots.Add(caller);
        Require(DispatchCruiser(patrol,caller),"enemy ship");
        Bots.Clear();
        Time+=CruiserView.Entry;
        var ship=cruiser!.Value;
        for(int i=0;i<60&&cruiser?.Hull==ship.Hull;i++){Time+=dt;Follow(ship.Pose(Time).Center);}
        Require(cruiser?.Hull<ship.Hull,$"manual shot against moving ship / {sight}");
        int manual=cruiser!.Value.Hull;
        cabin=null;home.Autonomous=true;
        void Auto(double course)
        {
            home.Course=course;
            servo.Reset(Time);
            for(int i=0;i<100;i++)
            {
                Time+=dt;
                PodTick(home,Side<0,player,dt);
            }
        }
        Auto(Math.PI);
        Require(slot==3?cruiser?.Hull<manual:cruiser?.Hull==manual,"only dorsal gun covers the rear");
        int before=cruiser!.Value.Hull;
        Auto(0);
        Require(cruiser?.Hull<before,"automatic fire on a moving orbit");
        cruiser=ship with{Side=Side};
        Auto(0);
        Require(cruiser?.Hull==ship.Hull&&servo.Burst<0,"never fire at friendly cruiser");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {ChassisName(unit,Side<0,Language)} Zenith / {slant/36:F1} m plane and moving cruiser");
    }
}
