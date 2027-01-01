namespace CadDustLab;

public sealed partial class Combat
{
    private static int CheckCruisers()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var game=Range(scene,east,out var p);
                game.TestCruiser(p);
                game=Range(scene,east,out p);
                game.TestInterception(p);
                game=Range(scene,east,out p);
                game.TestCourseInterception();
                game=Range(scene,east,out p);
                game.TestCruiserOrders(p);
                game=Range(scene,east,out p);
                game.TestCruiserRange(p);
                foreach(var hz in new[]{30,60,144})
                {
                    game=Range(scene,east,out p);
                    game.TestCruiserVolley(p,hz);
                }
            }
        }
        Console.WriteLine("PASS cruiser calls, patrol, cover, interception & lifecycle");
        return 0;
    }
    private void TestCruiserVolley(Player pilot,int hz)
    {
        var aim=new V(888,1395,64.03);
        pilot.Place(scene,aim-new V(175,0,0),0);
        lastEye=pilot.Eye;rival.Unit=home.Unit=0;
        var enemy=new Bot{Id=8,Enemy=true,IsCt=Side>0,Eye=aim,Health=1000};
        var friend=new Bot{Id=6,Enemy=false,IsCt=Side<0,Eye=aim+new V(63,0,0),Health=100};
        Bots.Add(enemy);Bots.Add(friend);
        if(!DispatchCruiser(aim,null))throw new InvalidOperationException("volley order");
        Time+=CruiserView.Entry+.01;previousFrame=Time;CruiserTick(pilot);
        var pair=FlightView();
        if(pair.Length!=2||pair.Any(s=>!s.Rocket)||(pair[0].Center-pair[1].Center).Length<155)
            throw new InvalidOperationException("distinct hardpoints");
        var c=cruiser!.Value;
        int n=0,last=0;
        double fire=-1,damage=0;
        V prior=pair[0].Center;
        for(int i=1;i<=hz*4;i++)
        {
            previousFrame=Time;
            Time+=1d/hz;
            enemy.Eye=aim+new V(0,37*Math.Sin(i*2d/hz),0);
            CruiserTick(pilot);
            if(i<hz*.8)
            {
                var inAir=FlightView();
                if(inAir.Length!=2||inAir[0].Travel<=0||(prior-inAir[0].Center).Length<1)
                    throw new InvalidOperationException("two actual flying rounds");
                prior=inAir[0].Center;
            }
            if(cruiser is {} next&&next.GunAt>fire)
            {
                if(last==next.Barrel||fire>0&&next.GunAt-fire<CruiserView.GunInterval-1e-6||
                    (trails[^1].End-enemy.Eye).Length>50||!trails[^1].MountedGun)
                    throw new InvalidOperationException("burst did not track moving actor");
                fire=next.GunAt;last=next.Barrel;n++;
            }
            if(i==(int)(hz*.87))damage=1000-enemy.Health;
        }
        if(n!=12||damage<=0||1000-enemy.Health<=damage*2||friend.Health!=100||run!=0||bursts.Count!=4)
            throw new InvalidOperationException($"volley {hz}Hz, n={n}, MG={damage}, HP={enemy.Health}, ally={friend.Health}, bursts={bursts.Count}");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} {hz} Hz / {n} gun rounds and {bursts.Count} rockets / {1000-enemy.Health} damage");
    }
    private void TestCruiser(Player pilot)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Cruiser / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        var patrol=new V(888,1395,64.03);
        pilot.Place(scene,patrol,0);
        lastEye=pilot.Eye;
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        rival.Unit=home.Unit=0;
        void Input(params int[] keys)=>Advance(pilot,new GameInput(Actions:keys),.016);
        void Point(V p)
        {
            V d=StrikeSelection.FromChart(strike.View.Plot(p))-callPointer;
            Advance(pilot,new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1},.016);
            Input();
        }
        for(int i=1;i<=6;i++)Earn(null);
        Input('Q','7');
        Require(callsOpen&&strike.Slot==0&&tickets==CallRules.StrikePass,"six eliminations are not enough");
        Earn(null);Input('7');
        Require(strike.Slot==7&&!strike.Ready,"pick patrol area");
        int passes=CallRules.StrikePass|CallRules.CruiserPass;
        int cash=TeamCredits;
        Point(patrol);
        Require(strike.Ready&&strike.To==null&&cruiser==null,"one point and explicit confirmation");
        var preview=scene.Render(Time,RenderCamera(pilot),Snapshot());
        Require(preview.Labels.Any(l=>l.Text.Contains("Call cruiser")),"cruiser prompt");
        Input(27);
        Require(!callsOpen&&cruiser==null&&tickets==passes&&TeamCredits==cash,"cancel is free");
        Require(StrikeProblem(7,new(TacticalView.East-88,900,0),null,Side)!=""&&
            StrikeProblem(7,Strongholds.Core(false),null,Side)!="","map bounds and HQ");
        Input('Q','7');Point(patrol);
        var foe=new Bot{Id=9,Enemy=true,IsCt=Side>0,Eye=patrol,Health=100};
        Bots.Add(foe);
        Require(DispatchCruiser(patrol,foe),"other side first");
        CommitStrike();
        Require(cruiser?.Caller==9&&tickets==passes&&!strike.Ready,"lost race retains both rewards");
        var opponent=cruiser!.Value;
        Require(opponent.Valid()&&!(opponent with{Hull=-1}).Valid()&&!(opponent with{Side=0}).Valid()&&
            !(opponent with{Mark=new(double.NaN,100,75)}).Valid(),"network validation");
        Bots.Clear();
        Time=opponent.Started+CruiserView.Lifetime;
        CruiserTick(pilot);
        Require(cruiser==null,"departure clears slot");
        CommitStrike();
        Require(cruiser is {Caller:0}&&tickets==CallRules.StrikePass&&!callsOpen&&TeamCredits==cash,"retry uses only streak seven");
        var c=cruiser!.Value;
        Require(c.Id!=opponent.Id&&c.Side==Side&&c.Valid()&&Snapshot().Cruiser==c,"fresh identity and shared snapshot");
        var pose=c.Pose(Time);
        for(int j=0;j<=880;j++)
        {
            var t=Time+j*.05;
            var frame=c.Pose(t);
            Require((frame.Center-pose.Center).Length<7&&Math.Abs(frame.Forward.Dot(frame.Up))<1e-8&&
                Math.Abs(frame.Across.Length-1)<1e-8,"smooth flight");
            foreach(int x in new[]{-166,173})foreach(int y in new[]{-80,80})
            {
                V roof=frame.Point(x*CruiserView.Scale,y*CruiserView.Scale,48*CruiserView.Scale);
                Require(roof.Z<Scene.SkyCeiling-80&&roof.X<TacticalView.East&&roof.X>TacticalView.West&&
                    roof.Y<TacticalView.North&&roof.Y>TacticalView.South&&frame.Point(x*CruiserView.Scale,y*CruiserView.Scale,-49*CruiserView.Scale).Z>970,"clearance");
            }
            Require(c.Intersect(frame.Point(0,0,-169),frame.Center,t,t)<1,"solid belly");
            Require(c.Intersect(frame.Point(220*CruiserView.Scale,0,-190),frame.Point(220*CruiserView.Scale,0,180),t,t)==1,"no invisible bounding box");
            Require(c.Intersect(frame.Point(-185,0,-190),frame.Point(-185,0,180),t,t)<1,"scaled aft hull hittable");
            pose=frame;
        }
        var ally=new Bot{Id=4,IsCt=Side<0,Eye=patrol,Health=100};
        foe.Eye=patrol;foe.NextShot=1e6;
        Bots.Add(foe);Bots.Add(ally);
        CruiserTick(pilot);
        Require(cruiser?.Mark==null,"approach holds fire");
        Time+=CruiserView.Entry+.01;CruiserTick(pilot);
        Require(cruiser?.Mark is {} mark&&AirPass.Span(mark,patrol)<2&&foe.Health==100,"warning before attack");
        var point=cruiser!.Value.Mark!.Value;
        foe.Eye+=new V(232,0,0);
        Time=cruiser.Value.Fires+.01;CruiserTick(pilot);
        Require(foe.Health==100&&ally.Health==100&&!Dead&&cruiser?.Mark==null&&bursts.Count==2,"evade both rockets");
        foe.Eye=patrol;
        var previous=scene.Shelters;
        try
        {
            scene.Shelters=new[]{new ShelterWall(patrol+new V(-146,-146,47),patrol+new V(146,146,69),0)};
            Time+=1.55;CruiserTick(pilot);
            Require(cruiser?.Mark==null,"no acquisition through a roof");
            scene.Shelters=previous;
            Time+=.4;CruiserTick(pilot);
            Require(cruiser?.Mark!=null,"target reappears");
            scene.Shelters=new[]{new ShelterWall(patrol+new V(-146,-146,47),patrol+new V(146,146,69),0)};
            Time=cruiser!.Value.Fires+.01;CruiserTick(pilot);
            Require(foe.Health==100&&bursts[^1].Center.Z>125,"new cover intercepts pending shot");
        }
        finally{scene.Shelters=previous;}
        Time+=1.55;CruiserTick(pilot);
        Require(cruiser?.Mark!=null,"next attack");
        Time=cruiser!.Value.Fires+.001;CruiserTick(pilot);
        Require(foe.Health is >0 and <100&&ally.Health==100&&run==7,"hostile damage only");
        double remaining=foe.Health;
        foe.Eye=patrol+new V(1500,0,0);
        Time+=2;CruiserTick(pilot);
        Require(cruiser?.Mark==null&&foe.Health==remaining,"exclude distant enemy");
        foe.Eye=patrol;
        Time+=1;CruiserTick(pilot);
        Require(cruiser?.Mark!=null,"return to area");
        Time=cruiser!.Value.Fires+.001;CruiserTick(pilot);
        // The Collective's heavy suit can withstand two hits.
        if(foe.Alive)
        {
            Require(foe.Health<remaining&&foe.Health>0,"armour reduced second impact");
            Time+=1.55;CruiserTick(pilot);
            Time=cruiser!.Value.Fires+.001;CruiserTick(pilot);
        }
        Require(!foe.Alive&&Kills==1&&run==7&&tickets==CallRules.StrikePass,$"kill credited without farming streaks / after first {remaining}, now {foe.Health} kills={Kills} run={run} tickets={tickets}, point={point} hit={bursts[^1].Center}");
        rival.Unit=1;rival.Position=patrol;rival.Hull=210;
        Time+=1.6;CruiserTick(pilot);
        Require(cruiser?.Mark!=null,"acquire ground vehicles");
        Time=cruiser!.Value.Fires+.01;CruiserTick(pilot);
        Require(rival.Hull is >0 and <210&&ally.Health==100,"damage vehicle while sparing friendly infantry");
        rival.Unit=3;rival.Position+=new V(0,0,165);
        Time+=1.6;CruiserTick(pilot);
        Require(cruiser?.Mark==null,"ignore aircraft");
        EndRun();
        Require(cruiser?.Id==c.Id&&tickets==0,"launched cruiser survives caller");
        RestartRound(pilot,true);
        Require(cruiser==null&&Snapshot().Cruiser==null,"new match reset");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} order, flight and combat checks");
    }

    private void TestCruiserRange(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Long-range support / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        var patrol=new V(888,1395,64.03);
        player.Place(scene,patrol,0);lastEye=player.Eye;
        rival.Unit=home.Unit=0;
        Require(DispatchCruiser(patrol,null),"launch");
        Time+=CruiserView.Entry+.18;
        var ship=cruiser!.Value;
        V Tip(double seconds)=>ship.Pose(Time+seconds).Point(30*CruiserView.Scale,0,-49*CruiserView.Scale);
        V? FarOpenGround()
        {
            for(int r=6550;r>=3600;r-=330)
            for(int i=0;i<80;i++)
            {
                V at=patrol+Heading(i*Math.Tau/80)*r;
                if(at.X<TacticalView.West+60||at.X>TacticalView.East-60||
                   at.Y<TacticalView.South+60||at.Y>TacticalView.North-60||
                   !scene.TryGroundAt(at,out var eye)||!Exposed(eye)||Intel(eye,Side<0,false))continue;
                V chest=eye-new V(0,0,24);
                if(FirstSolid(Tip(.34),chest,Side).Fraction>=1&&FirstSolid(Tip(1.31),chest,Side).Fraction>=1)return eye;
            }
            return null;
        }
        var remote=FarOpenGround();
        Require(remote!=null,"find remote exposed area");
        var enemy=new Bot{Id=8,Enemy=true,IsCt=Side>0,Eye=remote!.Value,Health=100};
        Bots.Add(enemy);
        CruiserTick(player);
        Require(cruiser?.Mark==null,"no blind shot outside primary zone");
        var observer=new Bot{Id=3,IsCt=Side<0,Eye=enemy.Eye+new V(0,154,0),Health=100};
        Bots.Add(observer);Time+=.34;CruiserTick(player);
        Require(cruiser?.Mark is {} mark&&AirPass.Span(mark,enemy.Eye)<.01&&cruiser.Value.Valid(),"spotter relays far target");
        Time+=.97;CruiserTick(player);
        Require(enemy.Health is >0 and <100&&observer.Health==100,"damage at distance");
        var priority=new Bot{Id=12,IsCt=Side>0,Enemy=true,Eye=patrol,Health=100};
        Bots.Add(priority);Time+=1.55;CruiserTick(player);
        Require(cruiser?.Mark is {} pin&&AirPass.Span(pin,priority.Eye)<.01,"local target retains priority");
        // The beam remains aimed at the announced point even if the ship is
        // assigned a different patrol or the observer leaves before firing.
        var next=new V(-2590,2510,64.03);
        cruiser=cruiser!.Value with{Patrol=next,Course=CruiserLeg.Plan(ship.Pose(Time),next,Time)};
        Require(cruiser.Value.Valid(),"old mark survives new destination");
        Time+=.965;CruiserTick(player);
        Require(priority.Health<100,"committed shot still lands");

        // The last shot can fall between two simulation samples. Resolve
        // it once even if the second sample is on the departure tangent.
        cruiser=ship;priority.Health=100;
        Time=ship.Started+CruiserView.Exit-CruiserView.Lead-.01;
        CruiserTick(player);
        Require(cruiser?.Mark is {} late&&AirPass.Span(late,priority.Eye)<.01,"last patrol warning");
        // The hull can be hit just before the centre is reached. Sample
        // while the missiles are still clear of the capsule.
        Time=cruiser!.Value.Fires-.06;CruiserTick(player);
        Require(priority.Health==100&&cruiser?.Mark!=null&&deckRounds.Count==2,"clear before contact");
        Time+=.08;CruiserTick(player);
        Require(cruiser is {Mark:null,Fires:0}&&priority.Health<100,"departure resolves scheduled shot");
        double after=priority.Health;
        Time+=2;CruiserTick(player);
        Require(priority.Health==after&&cruiser?.Mark==null,"no further fire on departure");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} covering fire checks up to {AirPass.Span(patrol,enemy.Eye)/36:0} m");
    }

    private void TestCruiserOrders(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Course / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        V homeArea=new(888,1395,64.03),north=new(-2490,2643,64.03),south=new(4090,-1444,64.03);
        player.Place(scene,homeArea,0);lastEye=player.Eye;
        autoEconomy=false;planAt=aiAt=incomeAt=1e6;
        rival.Unit=home.Unit=0;
        void Input(params int[] keys)=>Advance(player,new GameInput(Actions:keys),.016);
        void Point(V p)
        {
            V d=p-(callsOpen?callPointer:pointer);
            Advance(player,new GameInput(Dx:d.X,Dy:-d.Y,Fire:true){PointerScale=1},.016);
            Input();
        }
        void Mark(V spot)=>Point(StrikeSelection.FromChart(strike.View.Plot(spot)));
        void Continuous(CruiserView from,CruiserView to)
        {
            var leg=to.Course!.Value;
            var old=from.Pose(leg.Start);
            var begin=to.Pose(leg.Start);
            Require((old.Center-begin.Center).Length<.001&&(old.Forward-begin.Forward).Length<.001&&
                (old.Up-begin.Up).Length<.001,"new orders keep position and attitude");
            var prev=begin;
            for(int j=1;j<=801;j++)
            {
                double dt=(leg.Duration+.02)/801;
                var pose=to.Pose(leg.Start+dt*j);
                Require((pose.Center-prev.Center).Length<dt*900&&(pose.Forward-prev.Forward).Length<dt*3.2&&
                    Math.Abs(pose.Up.Dot(pose.Forward))<.00001,"flight continuity including joins");
                prev=pose;
            }
            Require(Math.Abs(AirPass.Span(prev.Center,to.Patrol)-CruiserView.OrbitRadius)<.01,"new orbit");
        }

        // Use the physical input filter as well as Combat's action path.
        var keys=new KeyActions();keys.Press('M',false,2);keys.Press('K',false,2);
        Require(keys.Drain(2).SequenceEqual(new int[]{'M','K'}),"both hosts accept K");
        Require(DispatchCruiser(homeArea,null),"launch");
        HitCruiser(cruiser!.Value.Id,-Side,174);
        var original=cruiser.Value;
        int cash=TeamCredits;
        Input('M');
        Require(MapOpen&&scene.Render(Time,RenderCamera(player),Snapshot()).Labels.Any(t=>t.Text.Contains("Set cruiser course")),"M shows course control");
        Point(mapView.Plot(original.Pose(Time).Center));
        Require(MapOpen&&callsOpen&&strike.Redirect==original.Id,"click moving symbol during entry");
        Mark(north);
        Require(strike.Ready&&strike.Course.HasValue&&cruiser==original,"preview only");
        Input(27);
        Require(!callsOpen&&MapOpen&&cruiser==original,"Esc restores map");
        Point(new(-143,251,0));
        Require(strike.Redirect==original.Id,"click course button");
        Advance(player,new GameInput(Aim:true),.016);Input();
        Require(!callsOpen&&MapOpen&&cruiser==original,"RMB returns to map");
        Input('K');Mark(Strongholds.Core(false));
        Require(!strike.Ready&&strike.Problem.Length>0,"invalid HQ");
        Mark(north);
        Require(strike.Ready&&strike.Course!=null&&tickets==0,"no additional streak needed");
        Input(13);
        var first=cruiser!.Value;
        Require(MapOpen&&!callsOpen&&first.Id==original.Id&&first.Started==original.Started&&
            first.Hull==original.Hull&&first.Valid()&&first.Course!=null&&AirPass.Span(first.Patrol,north)<.01,"first order keeps id, launch and health");
        Continuous(original,first);
        Require(TeamCredits==cash&&tickets==0&&Snapshot().Cruiser==first,"free and replicated");
        var wire=System.Text.Json.JsonSerializer.Serialize(first);
        Require(System.Text.Json.JsonSerializer.Deserialize<CruiserView>(wire)==first&&
            !(first with{Course=first.Course!.Value with{Straight=double.NaN}}).Valid(),"validated snapshot");
        Input('M');Time+=1.38;
        stock.Grant(CallRules.CruiserPass);
        Input('Q','7');Mark(south);
        Require(callsOpen&&strike.Redirect==original.Id&&strike.Ready&&!MapOpen,"Q7 can re-route a moving vessel");
        var submit=new V(447,-186,0);
        var move=submit-callPointer;
        Advance(player,new GameInput(Dx:move.X,Dy:-move.Y){PointerScale=1},.016);
        Advance(player,new GameInput(Score:true,Actions:new[]{13}),.016);
        Require(score&&callsOpen&&strike.Ready&&cruiser==first,"Tab blocks Enter over Q7");
        Advance(player,new GameInput(Score:true,Fire:true),.016);
        Advance(player,new GameInput(Fire:true),.016);
        Require(!score&&callsOpen&&strike.Ready&&cruiser==first,"Tab blocks a held click over Q7");
        Input();
        Point(submit);
        var second=cruiser!.Value;
        Require(!callsOpen&&second.Valid()&&AirPass.Span(second.Patrol,south)<.01&&tickets==CallRules.CruiserPass,"button keeps saved reward");
        Continuous(first,second);
        Time=second.Course!.Value.Arrival+1.1;
        Input('M','K');Mark(north);
        Require(strike.Ready,"fresh order while patrolling");
        HitCruiser(second.Id,-Side,999);
        Input(13);
        Require(cruiser is {Hull:0}&&callsOpen&&!strike.Ready&&tickets==CallRules.CruiserPass,"down during confirmation");
        Time+=CruiserView.Fall+.1;CruiserTick(player);
        var buddy=new Bot{Id=8,Enemy=false,IsCt=Side<0,Eye=player.Eye};
        Require(DispatchCruiser(homeArea,buddy),"allied AI dispatch");
        int allyId=cruiser!.Value.Id;
        Input(13);
        Require(!strike.Ready&&cruiser.Value.Course==null&&allyId!=strike.Redirect,"old order cannot affect a new vessel");
        Input(27,'K');Mark(south);Input(13);
        Require(cruiser is {Caller:8,Course:not null}&&cruiser.Value.Id==allyId,"command friendly bot's vessel");
        Time=cruiser!.Value.Started+CruiserView.Exit-1.6;
        Input('K');Mark(north);
        Require(callsOpen&&!strike.Ready&&strike.Problem.Contains("departure"),"reject unreachable late order");
        Input(27);
        cruiser=cruiser.Value with{Side=-Side};
        Input('K');
        Require(MapOpen&&!callsOpen,"never command enemy ship");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} map order and course checks");
    }

    private void TestCourseInterception()
    {
        const double dt=.025;
        home.Unit=3;home.Hull=HullCapacity(3);home.Autonomous=true;
        home.Module=3;home.NextAttack=home.AirUntil=0;
        home.Position=new(TacticalView.West+290,TacticalView.South+295,FlightRules.Ceiling);
        rival.Unit=0;
        var ship=new CruiserView(++strikeSerial,-Side,7,new V(5200,3100,64.03),Time,CruiserView.Armor);
        cruiser=ship;
        Time+=CruiserView.Entry;
        void Step()
        {
            previousFrame=Time;Time+=dt;
            TurnHead(home,dt);SkyTick(home,rival,dt);
        }
        for(int i=0;i<200&&home.Seeker==null;i++)Step();
        var pose=ship.Pose(Time);
        double distance=(pose.Center-UnitCenter(home)).Length;
        if(home.Seeker==null||home.LockedShip!=ship.Id||distance<250*36)
            throw new InvalidOperationException($"Distant cruiser lock / {scene.Arena.Name(Language)} side {Side}");
        // Change course after launch. A shot at the launch-time position or
        // at a straight extrapolation of the initial tangent must miss.
        var next=new V(3700,-1900,64.03);
        if(CruiserLeg.Plan(pose,next,Time) is not {} leg||Math.Abs(leg.Bend)<.4||!leg.Valid(next,ship.Started))
            throw new InvalidOperationException("Invalid cruiser turn in interception test");
        cruiser=ship with{Patrol=next,Course=leg};
        while(Time<leg.Arrival&&home.Seeker!=null)Step();
        if(cruiser?.Hull>=ship.Hull||home.Seeker!=null||Time>=leg.Arrival||
            (cruiser!.Value.Pose(Time).Center-pose.Center).Length<1000)
            throw new InvalidOperationException($"Missed course change / {scene.Arena.Name(Language)} side {Side}");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / guided interception after course change at {distance/36:F0} m");
    }

    private void TestInterception(Player player)
    {
        int count=0;
        void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Intercept / {scene.Arena.Name(Language)} side {Side} #{count} {message}");
            count++;
        }
        home.Unit=rival.Unit=0;
        var center=new V(888,1395,64.03);
        player.Place(scene,center,0);lastEye=player.Eye;
        var caller=new Bot{Id=12,Enemy=true,IsCt=Side>0,Eye=center+new V(123,0,0),Health=100};
        Bots.Add(caller);
        for(int n=0;n<7;n++)Earn(caller);
        Require(BotStrike(caller,player)&&cruiser?.Caller==caller.Id&&caller.Rewards==CallRules.StrikePass,"bot requests on sight");
        Bots.Clear();
        Health=1000;
        var c=cruiser!.Value;
        Time+=CruiserView.Entry;
        Require(SeeCruiser(c,player.Eye,Side)&&!SeeCruiser(c,player.Eye,-Side),"acquisition by enemy only");
        var aim=c.Pose(Time).Center;
        var sideHit=FirstSolid(player.Eye,aim,-Side);
        Require(sideHit.Kind==MossTarget.Ally&&HitCruiser(c.Id,c.Side,800)==default,"friendly armour");
        var change=StrikeSolid(MossTarget.Cruiser,c.Id,null,Side,Kits["ak47"],770,true);
        Require(change==default&&cruiser?.Hull==CruiserView.Armor,"immune to rifle fire");
        void Step(double dt)
        {
            previousFrame=Time;Time+=dt;
            TickRounds(player,dt);
            CruiserTick(player);
        }
        home.Mask|=1<<Tech.Guidance;
        for(int hit=1;hit<=3;hit++)
        {
            ClearSight();singleReady=true;
            V target=default,axis=default;
            for(int i=0;i<55;i++)
            {
                Step(.025);
                target=cruiser!.Value.Pose(Time).Center;
                axis=(target-player.Eye).Unit;
                lastYaw=Math.Atan2(axis.X,axis.Y);lastPitch=Math.Asin(axis.Z);
                AimTube(new(player.Eye,lastYaw,lastPitch),.025,i==0);
            }
            Require(ScopeView() is {Unit:5,Lock:>=1}&&focusCruiser==c.Id,"heavy lock");
            ShootTube(player.Eye,axis);
            Require(roundsInFlight.Single().Ship==c.Id&&ScopeView().Guided,"shot keeps ship ID");
            for(int j=0;j<90&&roundsInFlight.Count!=0;j++)Step(.025);
            Require(rocketHit is {Kind:MossTarget.Cruiser,Health:270}&&rocketHit.Destroyed==(hit==3)&&
                cruiser?.Hull==CruiserView.Armor-hit*270,$"moving interception #{hit}, {rocketHit}");
            if(hit==3)Require(watchResult==LaunchResult.Destroyed,"reported destroyed");
        }
        Require(cruiser is {Hull:0,Mark:null}&&!DispatchCruiser(center,null),"breakup holds slot and stops fire");
        Step(CruiserView.Fall+.1);
        Require(cruiser==null&&!DispatchCruiser(center,caller),"blind bot cannot order a replacement");
        Bots.Add(caller);
        Require(DispatchCruiser(center,caller),"reopen slot after actual loss");
        Bots.Clear();
        var fresh=cruiser!.Value;
        var origin=new V(1190,1170,394);
        var dir=(fresh.Pose(Time).Center-origin).Unit;
        LaunchRound(null,origin,dir,null,WeaponMesh.Icebreaker,100,c.Id);
        Step(.025);
        Require(!roundsInFlight.Single().Guided,"expired missile never reacquires a new hull");
        ClearOrdnance();
        Time+=CruiserView.Entry+.2;
        var air=home;
        air.Unit=3;air.Hull=280;air.Autonomous=true;
        air.Position=new V(1260,1700,780);
        air.Module=0;air.NextAttack=air.ScanAt=0;
        for(int i=0;i<200&&cruiser?.Hull==CruiserView.Armor;i++)
        {
            Time+=.025;TurnHead(air,.025);
            AutoEngage(air,rival,Side,player);
        }
        Require(cruiser!.Value.Hull<CruiserView.Armor,"autonomous fighter interception");
        var ship=cruiser.Value;
        var contact=Focus(UnitCenter(air)+new V(0,0,119),ship.Pose(Time).Center);
        Require(contact.Kind==ContactKind.Cruiser&&contact.Index==ship.Id,"pilot aims at same hull");
        CabinPulse(contact);
        Require(cruiser!.Value.Hull<ship.Hull,"aircraft gun hits");
        air.Unit=1;air.Module=3;air.Position=center+new V(-610,0,0);
        int start=cruiser.Value.Hull;
        bool locked=false,launched=false;
        for(int i=0;i<340&&cruiser?.Hull==start;i++)
        {
            Time+=.025;TurnHead(air,.025);SkyTick(air,rival,.025);
            locked|=air.Lock>0;
            launched|=air.Seeker!=null;
        }
        Require(locked&&launched&&cruiser!.Value.Hull<start,$"AA lock {locked} fired {launched}");
        air.Unit=0;air.Seeker=null;
        // Keep the stationary test gunner alive through counter-fire so
        // both the issued cassette and a resupply are tested on one life.
        var guard=new Bot{Id=33,IsCt=Side<0,Eye=center+new V(119,0,0),Tubes=1,Health=500};
        Bots.Add(guard);
        interceptAt=0;TeamCredits=2400;
        int previous=cruiser!.Value.Hull;
        Require(CounterCruiser(guard,player)&&guard.Tubes==0&&TeamCredits==2400&&
            roundsInFlight.Single() is {Ship:0,Guided:false},"use issued unguided cassette first");
        for(int i=0;i<80&&roundsInFlight.Count!=0;i++)Step(.025);
        Require(cruiser?.Hull==previous-180,"cassette intercept uses physical hit and correct damage");
        guard.NextShot=0;
        Require(!CounterCruiser(guard,player),"avoid simultaneous squad launch");
        Time=interceptAt+.05;
        home.Funds.Automatic=false;
        Require(!CounterCruiser(guard,player)&&TeamCredits==2400,"no staff charge while disabled");
        home.Funds.Automatic=true;
        Require(CounterCruiser(guard,player)&&roundsInFlight.Count==0&&crates.Any(c=>c.Launcher&&c.Source==guard.Id)&&
            TeamCredits==2400-CallRules.Price(1)&&AwaitTube(guard),$"one paid heavy tube delivered by pod HP={guard.Health} influence={TeamCredits} crates={crates.Count}");
        Time+=FallTime+.1;
        Require(!AwaitTube(guard)&&guard.HasTube&&CounterCruiser(guard,player)&&!guard.HasTube&&
            roundsInFlight.Single().Ship==cruiser?.Id&&TeamCredits==2400-CallRules.Price(1),"one paid launch after pickup");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} rocket, plane and AA checks");
    }
}
