using CadDustLab;

internal static class FieldChecks
{
    internal static void Run(Scene scene)
    {
        void Assert(bool passed,string title)
        {
            if(!passed)throw new InvalidOperationException(title);
        }
        var p=new Player(scene);
        var g=new Combat(scene,true);
        g.RestartRound(p);
        var tones=new List<Sound>();
        g.Played+=tones.Add;
        void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
        void Wait(int ticks){for(int i=0;i<ticks;i++)Keys();}
        // Isolate legacy controls and purchases from the base construction
        // timers. CampusChecks exercises the paid build and sabotage paths.
        void ReadyBuilding(string type,int tier)
        {
            const System.Reflection.BindingFlags lookup=System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
            var home=typeof(Combat).GetField("home",lookup)!.GetValue(g)!;
            var campus=home.GetType().GetField("HQ",lookup)!.GetValue(home)!;
            campus.GetType().GetField(type,lookup)!.SetValue(campus,tier);
        }
        foreach(var type in Enum.GetValues<Sound>())
        {
            var pcm=GameAudio.Clip(type);
            Assert(pcm.Length>1000&&pcm.Any(x=>x>800)&&pcm.Any(x=>x< -800),"PCM "+type);
        }
        Assert(!Strongholds.Open(g.Snapshot().Sectors,true)&&!Strongholds.Open(g.Snapshot().Sectors,false),"Initial shields");
        var flags=g.Snapshot().Sectors;
        flags[3]=flags[3] with{Owner=1};
        Assert(Strongholds.Open(flags,true)&&!Strongholds.Open(flags,false),"D opens core only");
        flags[0]=flags[0] with{Owner=-1};flags[3]=flags[3] with{Owner=0};
        Assert(!Strongholds.Open(flags,true)&&Strongholds.Open(flags,false),"A opens HQ and neutral D restores core");
        var scout=new Combat(scene,true);
        var probe=new Player(scene);
        scout.RestartRound(probe,true);
        void Action(int key)=>scout.Advance(probe,new GameInput(Actions:new[]{key}),.025);
        Action('M');
        var startView=scout.Snapshot().Field;
        Action(KeyActions.PreviousWeapon);Action(KeyActions.PreviousWeapon);
        var zoomed=scout.Snapshot().Field;
        Assert(startView.View.Level==0&&zoomed.View.Level==2&&(startView.Cursor-zoomed.Cursor).Length<.1,"CAD cursor zoom");
        Action('P');Action(8);Action('C');
        var signal=scout.Snapshot().Field;
        Assert(!signal.Open&&signal.View.Level==0&&signal.Signal==RadioCall.Mark&&signal.Ping==zoomed.Cursor&&
            !signal.Rally.HasValue&&signal.Budget==startView.Budget,"CAD signal without purchase or order");
        Action('M');Action('T');Action('N');Action('6');
        Assert(scout.Snapshot().Field.Build==6,"CAD engineer selects HQ tower");
        Action(13);
        Assert(!scout.Snapshot().Actors.Any(b=>b.ProjectPercent>=0),"No construction during warmup");
        for(int i=0;i<600&&!scout.CanFight;i++)scout.Advance(probe,default,.025);
        int beforeOrder=scout.TeamCredits;
        Action(13);Action('F');
        var order=scout.Snapshot();
        Assert(order.Field.View.Level>=2&&order.Actors.Any(b=>b.ProjectPercent>=0)&&
            order.Field.Budget==beforeOrder,"CAD engineer assigned and located before payment");
        Action('X');
        Assert(scout.TeamCredits==beforeOrder&&!scout.Snapshot().Actors.Any(b=>b.ProjectPercent>=0),"CAD revocation");
        Action(13);
        for(int i=0;i<520&&scout.Snapshot().Economy.Home.Tower==0;i++)scout.Advance(probe,default,.025);
        Assert(scout.Snapshot().Economy.Home.Tower>0,"CAD engineer completes HQ tower");
        scout.RestartRound(probe,true);
        Console.WriteLine("CAD construction passed: select, warmup, assign, locate, revoke, complete.");
        Keys('C','R','1','B');
        var unit=g.Snapshot().Field.Squad.First();
        Assert(unit.Manual&&unit.Hold,"Personal guard");
        Keys('0','E');
        var assigned=g.Snapshot().Field.Squad.First();
        Assert(assigned.Route.SequenceEqual(unit.Route)&&(assigned with{Route=unit.Route})==unit&&g.Snapshot().Field.Rally.HasValue,"Team attack preserves personal assignment");
        Keys('X','1','X','G','V','P');
        var crew=g.Snapshot().Field.Squad.First();
        Assert(!crew.Pilot&&crew.Template==1&&crew.Gear==unit.Gear&&g.Snapshot().Field.Ping.HasValue&&
            g.Snapshot().Drive.Boarding==unit.Id&&g.Snapshot().Actors.Any(a=>a.Id==unit.Id),"Pilot walks to pickup without receiving the next recruit’s kit");
        Keys('V');Assert(g.Snapshot().Drive.Boarding==0&&g.TeamCredits==2400,"Cancel pickup for free");
        int beforeProfile=g.TeamCredits;
        int originalModule=g.Snapshot().Economy.Home.Module;
        Keys('R','V');
        Assert(!g.Snapshot().Field.Garage&&g.Snapshot().Economy.Home.Module==originalModule&&g.TeamCredits==beforeProfile,
            "no remote equipment changes");
        g.CloseMenu();
        var spawn=p.Eye;
        for(int i=0;i<600&&!g.CanFight;i++)Keys();
        beforeProfile=g.TeamCredits;
        ReadyBuilding("Works",1);
        p.Place(scene,Combat.CampusPad(Combat.CampusSlot(false,false))+new V(185,0,64.03),-Math.PI/2);
        Keys();Keys('E');
        Assert(g.Snapshot().Field.Garage,"open counter at factory");
        Keys('7','1',38,13);
        Assert(g.Snapshot().Economy.Home.Module==3&&g.TeamCredits==beforeProfile,"Install anti-air profile for free");
        Keys('1',40,13,38,13,'C');
        p.Place(scene,spawn);ReadyBuilding("Works",0);
        Assert(g.Snapshot().Economy.Home.Module==3&&g.TeamCredits==beforeProfile,"Changing vehicle modules costs no influence");
        Keys('B','8','3');
        Assert(g.Snapshot().Pilot.Suit==1&&g.Armor==100,"Heavy suit gated by XP");
        // Earn the unlock in play before the first autonomous raid reaches spawn.
        ReadyBuilding("Lab",1);
        Keys('B','M','T','5','4',13,'C');
        foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
        for(int i=0;i<3100&&!g.Dead&&g.Snapshot().Pilot.XP<100;i+=20)Wait(20);
        Assert(!g.Dead&&g.Snapshot().Pilot.XP>=100,"Training before heavy suit");
        Keys('B','8','3');
        Assert(g.Snapshot().Pilot.Open&&g.Snapshot().Pilot.Suit==2&&g.Armor==160,$"Heavy suit / alive={!g.Dead} / {g.Snapshot().Pilot} / {g.Snapshot().Notice} / armor={g.Armor}");
        Keys('1','3');
        Assert(g.Armor==0,"No shield refill by repeated swaps");
        Assert(Balance.Factor(DamageType.Rapid,Plating.Light)>Balance.Factor(DamageType.Rapid,Plating.Heavy)&&
               Balance.Factor(DamageType.Plasma,Plating.Heavy)>Balance.Factor(DamageType.Rapid,Plating.Heavy)&&
               Balance.Factor(DamageType.Air,Plating.Tank)==0,"Fictional damage profiles");
        g.RestartRound(p,true);
        int originalCount=g.Bots.Count;
        Keys('C','5','4',13);
        Assert(g.Bots.Count==originalCount&&g.TeamCredits==2400&&g.Snapshot().Economy.Home.Science==12,
            "Without a lab, research cannot spend points or fill a new slot");
        ReadyBuilding("Lab",1);Keys('4',13);
        var recruit=g.Bots.Last();
        int charges=(int)recruit.GetType().GetField("Charges",System.Reflection.BindingFlags.Instance|
            System.Reflection.BindingFlags.NonPublic)!.GetValue(recruit)!;
        Assert(g.Bots.Count==originalCount+1&&recruit.Alive&&charges==1&&g.TeamCredits==2400-80-25,
            $"One new slot, one line soldier and one paid grenade / slots={g.Bots.Count-originalCount}, charges={charges}, budget={g.TeamCredits}");
        g.RestartRound(p,true);
        Assert(g.Bots.Count==originalCount,"Restart returns to configured population");
        Keys('B','E','2',40,13);
        Assert(g.ReloadTime<g.Weapon.Reload&&g.Installed.HasFlag(CadDustLab.Module.Tempo),"Module installed");
        int budget=g.Money;
        Keys(38,13,40,13);
        Assert(g.Installed.HasFlag(CadDustLab.Module.Tempo)&&g.Money==budget,"No duplicate module fee");
        Keys(38,13);
        Assert(g.Installed==0&&g.Purchased.HasFlag(CadDustLab.Module.Tempo),"Removing the fast feed retains the purchase");
        Keys(27,27);
        g.ToggleScope();Assert(g.Scoped&&g.Fov<90,"Default aim");
        Keys('V');Assert(g.WeaponHidden&&!g.Scoped&&!g.Fire(p.Camera),"Holster");
        Keys('V','B','4','1');Assert(!g.WeaponHidden&&g.Installed==0,"Per-model upgrades");
        int purse=g.Money;
        Keys('C','8');
        Assert(g.MapOpen&&g.TeamCredits==2400,"Vehicle locked");
        ReadyBuilding("Lab",1);
        Keys('4','6','5','1',13);
        Assert(g.Snapshot().Field.Tree&&g.Snapshot().Economy.Home.Science==0,"Study node");
        Keys('0');
        var home=g.Snapshot().Economy.Home;
        Assert(home.Generator==0&&home.Integrity==Strongholds.Integrity+400&&home.Gear==1&&g.Money==purse&&g.TeamCredits==1750,"Two economies");
        Keys('2');Assert(!g.MapOpen&&g.Snapshot().Field.Rally.HasValue,"Rally order");
        Keys('C','1');Assert(g.Snapshot().Field.Rally==null,"Return to flag");
        foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
        Wait(322);
        g.Advance(p,new GameInput(Forward:1,Walk:true),.05);Assert(g.Sprinting,"Sprint");
        g.HurtPlayer(20,p,p.Eye+new V(100,0,0));
        Assert(g.Snapshot().DamageFrom.HasValue&&g.Snapshot().Lost==7,"Damage and bearing");
        g.HurtPlayer(500,p);Wait(4);
        int alive=g.Bots.Count(b=>b.Alive);
        for(int i=0;i<30;i++)g.Advance(p,new GameInput(Jump:true){SpaceHeld=true},.025);
        Assert(g.Dead&&g.FreezeRemaining==0&&g.RoundNumber==1&&g.Money==purse&&
            g.Bots.All(b=>!b.Taken),"No automatic takeover on Space in conquest");
        Wait(40);
        Keys('M','R','0','B');
        Assert(g.Dead&&g.Snapshot().Field.Direct&&g.Snapshot().Field.Hold&&g.Snapshot().Field.Rally.HasValue,"Orders while waiting to deploy");
        Assert(tones.Contains(Sound.Buy)&&tones.Contains(Sound.Hurt)&&tones.Contains(Sound.Order),"Audio dispatch");

        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);Keys('M','T','M');
        var rival=g.Bots.Single();
        rival.NextShot=double.PositiveInfinity;
        void Park(V pos,int count){for(int i=0;i<count;i++){rival.Eye=pos;Keys();}}
        var far=rival.Home;
        var center=Sector.Location(1);
        p.Place(scene,center-new V(85,0,0),Math.PI/2);
        Park(far,540);
        Assert(g.Snapshot().Sectors[1].Owner==1&&g.Snapshot().Front.Hint.Contains("800"),"Flag raised and build hint");
        Keys('7');Assert(g.Snapshot().Front.ClassId==1,"Field tool switch");
        // Exercise the same physical-key samples as the CAD input bridge.
        // No Windows Forms tests or private game hooks are needed here.
        var kitTarget=g.Snapshot().Field.Cursor;
        int kitCash=g.TeamCredits;
        double kitYaw=p.Yaw,kitPitch=p.Pitch;
        void KitHold()
        {
            g.Advance(p,new GameInput(Actions:new[]{(int)'5'}){ToolHeld=true},.025);
            for(int i=0;i<9;i++)g.Advance(p,new GameInput{ToolHeld=true},.025);
        }
        KitHold();
        g.Advance(p,new GameInput(Dx:125){ToolHeld=true,PointerScale=1},.025);
        Assert(g.MenuOpen&&!g.MapOpen&&p.Yaw==kitYaw&&p.Pitch==kitPitch,"Tool selector captures look");
        Keys(27);
        Assert(!g.MenuOpen&&g.TeamCredits==kitCash&&g.Snapshot().Front.ClassId==1,"Tool selector cancellation");
        KitHold();
        g.Advance(p,new GameInput(Dx:-140){ToolHeld=true,PointerScale=1},.025);
        Keys();
        Assert(g.MapOpen&&g.Snapshot().Field.Build>0&&g.TeamCredits==kitCash,"Manual engineer preview from wheel");
        Keys(27);
        Assert(!g.MenuOpen&&g.Snapshot().Front.ClassId==2,"Back from engineer wheel");
        Assert(g.Snapshot().Field.Cursor==kitTarget,"Engineer wheel preserves the deployment target");
        Keys('6');
        int cash=g.Money,team=g.TeamCredits;
        void Build(int n)
        {
            for(int i=0;i<n;i++)
            {
                rival.Eye=far;
                g.Step(.025,p,new GameInput{UseHeld=true});
            }
        }
        Build(319);team=g.TeamCredits;Build(3);
        Assert(g.Snapshot().Sectors[1].Hull==320&&g.TeamCredits==team-800&&g.Money==cash&&g.Snapshot().Economy.Home.Power==15,"Hold to build with team resources");
        Park(far,800);
        Assert(g.RoundNumber==1&&!g.MatchComplete&&g.TeamCredits>team,"Flags provide income without ending the game");
        Park(center+new V(0,200,0),4);
        Assert(!g.Snapshot().Sectors[1].Contested,"Enemy outside the flag does not vote");
        rival.Health=10000;
        g.HurtPlayer(500,p);Park(center+new V(0,200,0),440);
        Assert(g.Dead&&!g.MapOpen,"Stay on body until M");
        Keys('M');
        Assert(g.Dead&&g.MapOpen&&(g.Snapshot().Front.Available&2)==0,$"No auto deployment or contested spawn {g.Dead} / {g.MapOpen} / {g.Snapshot().Front.Available} HP={rival.Health}");
        Keys('R','0','B');Assert(g.Dead&&g.Snapshot().Field.Direct&&!g.Snapshot().Field.Rally.HasValue,"No rally for an empty squad");
        Keys('X','R','1',13);
        Assert(g.Dead&&g.Snapshot().Front.Selected==0,"A closed point must not confirm the prior HQ selection");
        Keys('5','1',13);
        Assert(g.Dead&&g.Snapshot().Front.Selected==5&&g.Snapshot().Support.Capsule==null,
            "A closed point must not launch the previously selected capsule");
        Park(far,3);Keys('1',13);
        Assert(!g.Dead&&g.Snapshot().Arrivals.Any(w=>w.Local)&&(p.Eye-center).Length<Sector.Radius&&scene.CanOccupy(p.Eye)&&!scene.CanOccupy(center),"Teleport inside the sector and outside its solid tower");
        var nodeZero=g.Snapshot().Grid[0].Point;
        p.Place(scene,nodeZero+new V(106,0,0));Keys('C','4','C');Build(242);
        g.HurtPlayer(500,p);Park(far,410);Keys('M');
        var destination=g.Snapshot().Field.Cursor;
        int fare=g.Money;
        Keys('5',13);
        Assert(g.Snapshot().Support.Capsule!=null&&g.Dead,$"Human drop ordered {g.Snapshot().Notice} at {destination.X:F1},{destination.Y:F1}");
        Park(far,124);
        Assert(!g.Dead&&g.RoundNumber==1&&(p.Eye-destination).Length<100&&g.Money==fare&&g.Snapshot().Posts.Any(post=>post.Hull==0)&&g.Snapshot().Support.Capsule==null,"Drop reached target");
        g.HurtPlayer(500,p);Park(far,850);Keys('M');
        void Point(double dx)=>g.Advance(p,new GameInput(Dx:dx),.025);
        var visible=g.Snapshot().Field.Cursor;
        Point(363);
        Assert((g.Snapshot().Front.Available&32)==0,"No capsule outside friendly sight");
        int before=g.Money;
        Keys('5',13);
        Assert(g.Money==before&&g.Snapshot().Pods.Length==0,"Fog rejected before spending");
        Point(-363);
        Assert((g.Snapshot().Field.Cursor-visible).Length<1,"Cursor returns");
        int inf=g.TeamCredits;
        Keys('X',13);
        Assert(g.Money==before&&g.TeamCredits==inf-1050&&g.Snapshot().Pods.Single().Guarded,"Guarded pod uses separate accounts");
        Park(far,125);
        Assert(!g.Dead&&g.Snapshot().Posts.Any(post=>post.Hull>0),"Guarded pod persists");
        rival.NextShot=0;
        var guardTarget=g.Snapshot().Posts.Single().Position;
        Park(guardTarget+new V(155,0,0),370);
        Assert(g.Snapshot().Posts.All(post=>post.Hull==0),"Opposing bot removes support post");
        g.ChangeTeam(Team.CT,p);g.RestartRound(p,true);
        // Keep this a lone infantry vs tower exercise. Restart restores HQ
        // automation and the starting vehicle's autonomous deployment.
        Keys('M','T','J','P','C');
        Assert(!g.Snapshot().Automatic,"No automatic reinforcements during the solo assault");
        rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;far=rival.Home;
        far=Strongholds.Rear(false);Keys('8');Park(far,324);
        p.Place(scene,Sector.Location(Sector.Control));Park(far,210);
        Assert(g.Snapshot().Sectors[Sector.Control].Owner==-1,"Collective secures E before approaching A");
        center=Sector.Location(0);
        p.Place(scene,center-new V(80,0,0),Math.PI/2);Keys('5');
        Assert(g.Snapshot().Front.Site==null,"Cannot build a plant on a flag");
        Park(far,208);Build(322);
        Assert(g.Snapshot().Sectors[0].Hull>0,"Machine defense established");
        p.Place(scene,Strongholds.Approach(true));rival.NextShot=0;
        for(int i=0;i<2000&&g.Snapshot().Sectors[0].Owner!=1;i++)Keys();
        var captured=g.Snapshot().Sectors[0];
        Assert(captured.Hull==0&&captured.Owner==1,$"Human attacks tower then captures without assistance. Hull {captured.Hull}, owner {captured.Owner}, bot {rival.Eye}");
        Console.WriteLine($"Human reclaimed sector A at {g.Time:F1}s.");
        g.RestartRound(p,true);Keys('M','T','J','P','C');rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;
        far=rival.Home;Keys('8');Park(far,323);
        p.Place(scene,new V(-120,672,64.03),Math.PI/2);
        Keys('5');Park(far,202);
        Assert(g.Snapshot().Support.Factory==null&&g.Snapshot().Front.Assembly is >.5 and <.75,"Assembly requires a mechanic for eight seconds");
        Park(far,126);
        var plant=g.Snapshot().Support.Factory;
        Assert(plant!=null&&g.Snapshot().Support.Hull>0,"Plant completed");
        p.Place(scene,Strongholds.Approach(true));rival.NextShot=0;
        for(int i=0;i<1400&&g.Snapshot().Support.Factory!=null;i++)Keys();
        Assert(g.Snapshot().Support.Factory==null&&g.Snapshot().Front.Lockout>31,$"Human autonomously attacks plant {plant} from {rival.Eye}");
        Keys('5');Assert(g.Snapshot().Front.Site==null,"Rebuild lockout");
        Console.WriteLine($"Human dismantled plant at {g.Time:F1}s.");
        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);Keys('M','T','M');
        rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;far=rival.Home;Park(far,330);
        Keys('B','4','4');
        Assert(g.Weapon.Id=="aug"&&g.Installed==0,"Stock rifle without modules");
        Keys('B','E','X','B','X');
        Assert(!g.Snapshot().ArcMode,"X outside shop no longer activates the launcher");
        g.Advance(p,new GameInput{Middle=true},.025);Park(far,25);
        Assert(g.Snapshot().ArcMode&&g.Fire(p.Camera)&&g.Pulse!=null&&g.HasOrb,$"Independent launcher {g.Snapshot().ArcMode}/{g.Installed} {g.Weapon.Id} {g.Snapshot().Notice} {g.Menu}");
        g.Advance(p,new GameInput{Middle=true},.025);Park(far,24);
        Assert(!g.Snapshot().ArcMode&&g.Fire(p.Camera)&&g.Ammo==29,"Back to standard mode");
        Keys('7');g.HurtPlayer(55,p);Keys('5');Keys('E');
        Assert(g.Health==100&&g.Snapshot().Front.Crates.Single().Uses==3,"Medkit");
        g.RestartRound(p,true);rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;Park(far,324);
        int full=g.Reserve;
        Keys('6','5');Keys('E');
        Assert(g.Snapshot().Front.Crates.Single().Uses==4&&g.Reserve==full,"full spawn does not consume ammo crate");
        Assert(g.Fire(p.Camera),"spend ammunition");
        Park(far,25);Keys('R');Park(far,155);
        Assert(g.Reserve==full-1,"reload drains one reserve round");
        Keys('E');
        Assert(g.Snapshot().Front.Crates.Single().Uses==3&&g.Reserve==full,"one refill after firing");
        // A paid medkit can be ordered at zero eliminations. Opening and aiming are free.
        g.RestartRound(p,true);rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;Park(far,324);
        p.Place(scene,new V(852,116,64.03));p.Look(0,164);
        inf=g.TeamCredits;
        Keys('Q');Assert(g.Snapshot().Calls is {Open:true,Tickets:0,Run:0}&&g.TeamCredits==inf,"DLL paid support menu");
        g.Advance(p,new GameInput(Dx:-120,Dy:100,Fire:true){PointerScale=1},.025);
        var preview=g.Snapshot();
        Assert(preview.Projection!=null&&preview.ClearPad&&preview.Calls.Selection==3&&preview.Front.Crates.Length==0&&g.TeamCredits==inf,"DLL mouse preview");
        Keys();g.Advance(p,new GameInput(Fire:true),.025);
        var box=g.Snapshot().Front.Crates.Single();
        Assert(box.Airlift&&box.Health&&box.Source==0&&box.Ready>g.Time&&g.Snapshot().Calls.Tickets==0&&g.TeamCredits==inf-CallRules.Price(3),"DLL inbound medkit");
        p.Place(scene,box.Ground+new V(0,-69,64));
        Keys('E');Assert(g.Snapshot().Front.Crates.Single().Uses==4,"DLL sealed until landing");
        Park(far,68);g.HurtPlayer(65,p);Keys('E');
        Assert(g.Snapshot().Front.Crates.Single().Uses==3,"DLL landed medkit");
        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);Keys('M','T','M');
        rival=g.Bots.Single();rival.Health=5000;rival.NextShot=double.PositiveInfinity;
        var bay=Strongholds.Bay(false);var enemyBay=Strongholds.Bay(true);
        Assert((g.Snapshot().Economy.Home.Position-bay).Length<1&&(g.Snapshot().Economy.Rival.Position-enemyBay).Length<1,"Scouts start at both staging bays");
        Park(bay+new V(175,0,0),342);
        Assert((g.Snapshot().Economy.Home.Position-bay).Length<.1,"No pilot, no movement");
        p.Place(scene,bay+new V(15,0,0));Keys('F');Assert(g.Driving,"Pilot present");
        g.HurtPlayer(10000,p);Park(rival.Home,420);Keys('M','0',13);
        for(int i=0;i<650&&g.Snapshot().Economy.Home.Unit!=0;i++)
            Park(g.Snapshot().Economy.Home.Position+new V(52,0,0),1);
        Assert(g.Snapshot().Economy.Home.Unit==0,"Vacant vehicle slot");
        ReadyBuilding("Works",1);
        Park(rival.Home,1);
        p.Place(scene,g.Snapshot().Grid[0].Point+new V(106,0,0));Keys('C','4','C');Build(242);
        p.Place(scene,Combat.CampusPad(Combat.CampusSlot(false,false))+new V(185,0,64.03),-Math.PI/2);
        Keys('M');Point(379);inf=g.TeamCredits;
        Keys('7','X');Assert(g.TeamCredits==inf&&g.Snapshot().Economy.Home.Unit==0&&!g.Snapshot().Field.Airdrop,"map never orders an airlift");
        void AirOrder()
        {
            g.CloseMenu();Keys();Keys('E');
            Assert(g.Snapshot().Field.Garage,"on-site air order");
            Keys('X','7','G','B');
        }
        AirOrder();Assert(g.TeamCredits==inf&&g.Snapshot().Economy.Home.Unit==0,"Airlift cannot enter fog");
        g.CloseMenu();Keys('M');Point(-379);AirOrder();
        Assert(g.Snapshot().Economy.Home.AirTime>2.9&&g.TeamCredits==inf-850,$"Vehicle dispatched {g.Snapshot().Notice}");
        Park(rival.Home,122);
        Assert(g.Snapshot().Economy.Home.AirTime==0&&g.Snapshot().Economy.Home.Unit==1,"Air delivery completed");
        Console.WriteLine("Factory exits, fog, personal pod, support post and air delivery passed.");
        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);Keys('M','T','M');
        rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;
        p.Place(scene,center,0);Park(rival.Home,540);
        Keys('C');
        Point((center.X-g.Snapshot().Field.Cursor.X)*Sector.MapScale);
        far=rival.Home;
        // A neutral scrapyard pays neither side. HQ continues supplying metal while the engineer works.
        int BasicIncome()=>3*(int)Math.Max(0,Math.Floor((g.Time-Combat.WarmupDuration)/5));
        int scrap=g.Snapshot().Economy.Home.Metal-BasicIncome();
        int MetalSpent()=>scrap+BasicIncome()-g.Snapshot().Economy.Home.Metal;
        void LocalJob(char key,V site,int ticks)
        {
            var offset=center-g.Snapshot().Field.Cursor;
            g.Advance(p,new GameInput(Dx:offset.X*Sector.MapScale,Dy:-offset.Y*Sector.MapScale),.025);
            Keys('N',key,13,'C');
            Assert(!g.MapOpen&&g.Snapshot().Projects.Any(j=>j.Worker==0&&j.Progress==0),"physical marker "+key);
            p.Place(scene,site+new V(-109,0,64.03));
            Build(ticks);
        }
        LocalJob('1',Combat.Facility(0,0),402);
        Keys('C');LocalJob('2',Combat.Facility(0,1),162);
        p.Place(scene,g.Snapshot().Grid[0].Point+new V(106,0,0));Keys('C','4','C');Build(242);
        Assert(g.Snapshot().Grid.Count(m=>m.Owner==1&&m.Tier==1)==1&&g.Snapshot().Walls.Count(w=>w.Side==1)==20&&
            g.Snapshot().Walls.Count(w=>w.Side==1&&w.Slot==Sector.GridStart)==7&&
            MetalSpent()==72,
            $"Flag structures {g.Snapshot().Walls.Length}, metal spent {MetalSpent()}, gen {g.Snapshot().Economy.Home.Generator} {g.Snapshot().Notice}");
        int start=g.TeamCredits;
        Keys('C','G');
        Assert(g.TeamCredits==start&&MetalSpent()==72,"Cannot place generator on flag");
        LocalJob('4',Combat.Facility(0,0),282);
        Assert(g.Snapshot().Improved==1&&MetalSpent()==112,"Bunker upgrade");
        var cover=Combat.Facility(0,1);
        Assert(scene.Trace(cover+new V(-40,0,20),cover+new V(40,0,20))<.5,"Cover blocks traces");
        var currentPower=g.Snapshot().Economy.Home.Power;
        // Five seconds at 0.60 E/s yield exactly three units on the integer display.
        Park(rival.Home,200);Assert(g.Snapshot().Economy.Home.Power==currentPower+3,"Level one generator: 3 E per 5s");
        int beforeAttack=g.Snapshot().Walls.Count(w=>w.Side==1);
        rival.NextShot=0;rival.Health=100000;
        Park(cover+new V(105,0,64),1150);
        Assert(g.Snapshot().Walls.Count(w=>w.Side==1)<beforeAttack,"Enemies destroy facilities");
        g.RestartRound(p,true);
        Assert(g.Snapshot().Walls.Length==0&&scene.Trace(cover+new V(-40,0,20),cover+new V(40,0,20))>.999,"Reset clears cover");
        g.RestartRound(p,true);rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;
        // Reserve research for the two specific upgrades under test.
        ReadyBuilding("Lab",3);
        if(g.Snapshot().Automatic)Keys('M','T','M');
        var grid=g.Snapshot().Grid;
        foreach(var cell in grid)
            Assert(scene.CanOccupy(cell.Point)&&(cell.Point-scene.GroundNear(cell.Point)).Length<1,
                $"Power pad {cell.Point} vs {scene.GroundNear(cell.Point)}");
        Assert(grid.Length==6&&grid.All(cell=>scene.CanOccupy(cell.Point)&&
            (cell.Point-scene.GroundNear(cell.Point)).Length<1),"Six stable energy pads");
        var gateA=Sector.Location(0);var gateD=Sector.Location(3);
        Assert((gateA-Strongholds.Position(false)).Length<1000&&(gateD-Strongholds.Position(true)).Length<1000&&
               (Sector.Location(1)-Sector.Location(2)).Length>2300,"Dispersed sectors");
        Park(rival.Home,340);Keys('C','N','3');
        void Node(int i)
        {
            var v=grid[i].Point;
            p.Place(scene,v+new V(106,0,0),0);
            var offset=v-g.Snapshot().Field.Cursor;
            g.Advance(p,new GameInput(Dx:offset.X*Sector.MapScale,Dy:-offset.Y*Sector.MapScale),.025);
            Keys(13,'C');
            Assert(g.Snapshot().Projects.Any(j=>j.Worker==0&&j.Slot==i&&j.Kind==Purchase.Grid),"flagged job "+i);
            far=rival.Home;Build(236);int cashBefore=g.TeamCredits;Build(6);
            Assert(g.TeamCredits<=cashBefore-360&&g.TeamCredits>=cashBefore-600,"single grid payment "+i);
            Keys('C','N','3');
        }
        Node(0);Node(1);Node(2);
        Assert(g.Snapshot().Economy.Home.Generator==3,"Independent generators");
        Node(3);Node(4);Node(5);
        Assert(g.Snapshot().Economy.Home.Generator==6&&g.Snapshot().Grid.All(v=>v.Owner==1),"All six generators accepted");
        Keys('N','5','7',13,'0','C');
        p.Place(scene,Strongholds.Approach(false),0);Park(rival.Home,1010);
        Keys('C','5','8',13,'0','N','3');Node(0);
        Assert(g.Snapshot().Grid[0].Tier==2&&g.Snapshot().Economy.Home.Generator==6,$"Upgrade without adding a station. {g.Snapshot().Notice}");
        Keys('N','C');
        g.RestartRound(p,true);
        Console.WriteLine("Command priorities, gates, loadouts, six independent generators, upgrade and destructible cover passed.");
        foreach(var side in new[]{Team.T,Team.CT})
        {
            g=new Combat(scene,true);g.RestartRound(p);g.ChangeTeam(side,p);
            foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
            Wait(323);
            // Keep the manual test independent of automatic crew recruitment.
            var mate=g.Bots.First(b=>!b.Enemy&&b.Alive&&b.Role==1);
            mate.Eye=p.Eye+new V(0,40,0);mate.Health=0;mate.DeadAt=g.Time;
            void Help(int ticks){for(int i=0;i<ticks;i++)g.Advance(p,new GameInput(){UseHeld=true},.025);}
            Help(40);
            Assert(g.Snapshot().Support.Progress>.45&&!mate.Alive,"Partial aid");
            Keys();
            Assert(g.Snapshot().Support.Progress==0&&!mate.Alive,"Aid interrupted");
            Help(82);
            Assert(mate.Alive&&mate.Health==50,$"Player rescues ally {side} mate {mate.Eye} hp {mate.Health} player {p.Eye} progress {g.Snapshot().Support.Progress} {g.Snapshot().Notice} open {scene.CanOccupy(mate.Eye)}");
            // Test manual help without a medic independently taking over the revival.
            foreach(var helper in g.Bots)if(!helper.Enemy&&helper.Role==2)helper.Role=1;
            g.HurtPlayer(500,p);
            Wait(82);
            Assert(g.Dead&&!g.MapOpen,"A nearby ally does not override manual deployment");
            Keys('M');
            mate.Eye=p.Eye+new V(0,40,0);
            Help(32);
            Assert(g.Dead&&g.MapOpen&&g.Snapshot().Support.Progress>.38,$"Request aid on the deployment screen {side} {mate.Alive} at {mate.Eye} player {p.Eye} progress {g.Snapshot().Support.Progress}");
            Keys();
            Assert(g.Dead&&g.Snapshot().Support.Progress==0,"Releasing E cancels aid");
            mate.Eye=p.Eye+new V(0,40,0);
            Help(82);
            Assert(!g.Dead&&!g.MapOpen&&g.Health==50&&g.Armor==0,"Requested field revival for "+side);
        }
        Console.WriteLine("Support checks passed: capsule, factory, destruction, fallback, revive and repair.");
        Console.WriteLine("Field checks passed: sound, modules, economy, rally, sprint, handover, flag, tower, ammo, lanes.");
    }
}
