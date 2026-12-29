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
            }
        }
        Console.WriteLine("PASS cruiser calls, patrol, cover, interception & lifecycle");
        return 0;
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
                V roof=frame.Point(x,y,48);
                Require(roof.Z<Scene.SkyCeiling-80&&roof.X<TacticalView.East&&roof.X>TacticalView.West&&
                    roof.Y<TacticalView.North&&roof.Y>TacticalView.South&&frame.Point(x,y,-49).Z>1010,"clearance");
            }
            Require(c.Intersect(frame.Point(0,0,-169),frame.Center,t,t)<1,"solid belly");
            Require(c.Intersect(frame.Point(220,0,-190),frame.Point(220,0,180),t,t)==1,"no invisible bounding box");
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
        Require(foe.Health==100&&ally.Health==100&&!Dead&&cruiser?.Mark==null&&bursts.Count==1,"evade fixed impact");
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
        var guard=new Bot{Id=33,IsCt=Side<0,Eye=center+new V(119,0,0),Tubes=1};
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
        Require(CounterCruiser(guard,player)&&roundsInFlight.Single().Ship==cruiser?.Id&&
            TeamCredits==2400-CallRules.Price(1),"one paid heavy tube after exhausting carried weapons");
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {Side} / {count} rocket, plane and AA checks");
    }
}
