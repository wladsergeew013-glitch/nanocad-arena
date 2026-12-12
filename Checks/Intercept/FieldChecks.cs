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
        foreach(var type in Enum.GetValues<Sound>())
        {
            var pcm=GameAudio.Clip(type);
            Assert(pcm.Length>1000&&pcm.Any(x=>x>800)&&pcm.Any(x=>x< -800),"PCM "+type);
        }
        Keys('B','E','2');
        Assert(g.ReloadTime<g.Weapon.Reload&&g.Installed.HasFlag(CadDustLab.Module.Tempo),"Module installed");
        int budget=g.Money;
        Keys('2');
        Assert(g.Money==budget,"No duplicate module fee");
        Keys(27,27);
        g.ToggleScope();Assert(g.Scoped&&g.Fov<90,"Default aim");
        Keys('V');Assert(g.WeaponHidden&&!g.Scoped&&!g.Fire(p.Camera),"Holster");
        Keys('V','B','9');Assert(!g.WeaponHidden&&g.Installed==0,"Per-model upgrades");
        int purse=g.Money;
        Keys('C','8');
        Assert(g.MapOpen&&g.TeamCredits==2400,"Vehicle locked");
        Keys('4','6','5','1');
        Assert(g.Snapshot().Field.Tree&&g.Snapshot().Economy.Home.Science==0,"Study node");
        Keys('0');
        var home=g.Snapshot().Economy.Home;
        Assert(home.Generator==1&&home.Integrity==Strongholds.Integrity+400&&home.Gear==1&&g.Money==purse&&g.TeamCredits==1150,"Two economies");
        Keys('2');Assert(!g.MapOpen&&g.Snapshot().Field.Rally.HasValue,"Rally order");
        Keys('C','1');Assert(g.Snapshot().Field.Rally==null,"Return to flag");
        foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
        Wait(322);
        g.Advance(p,new GameInput(Forward:1,Walk:true),.05);Assert(g.Sprinting,"Sprint");
        g.HurtPlayer(20,p,p.Eye+new V(100,0,0));
        Assert(g.Snapshot().DamageFrom.HasValue&&g.Snapshot().Lost==10,"Damage and bearing");
        g.HurtPlayer(500,p);Wait(4);
        int alive=g.Bots.Count(b=>b.Alive);
        for(int i=0;i<30;i++)g.Advance(p,new GameInput(Jump:true){SpaceHeld=true},.025);
        Assert(!g.Dead&&g.FreezeRemaining==0&&g.RoundNumber==1&&g.Money==purse&&
            g.Bots.Count(b=>b.Alive)==alive-1&&g.Snapshot().Actors.All(a=>a.Id!=g.Bots.First(b=>b.Taken).Id),"Takeover preserves the round");
        Assert(tones.Contains(Sound.Buy)&&tones.Contains(Sound.Hurt)&&tones.Contains(Sound.Order),"Audio dispatch");

        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);
        var rival=g.Bots.Single();
        rival.NextShot=double.PositiveInfinity;
        void Park(V pos,int count){for(int i=0;i<count;i++){rival.Eye=pos;Keys();}}
        var far=rival.Home;
        var center=Sector.Location(0);
        p.Place(scene,center-new V(85,0,0),Math.PI/2);
        Park(far,540);
        Assert(g.Snapshot().Sectors[0].Owner==1&&g.Snapshot().Front.Hint.Contains("800"),"Flag raised and build hint");
        int cash=g.Money,team=g.TeamCredits;
        void Build(int n)
        {
            for(int i=0;i<n;i++)
            {
                rival.Eye=far;
                g.Step(.025,p,new GameInput{UseHeld=true});
            }
        }
        Build(122);
        Assert(g.Snapshot().Sectors[0].Hull==320&&g.TeamCredits==team-800&&g.Money==cash&&g.Snapshot().Economy.Home.Power==15,"Hold to build with team resources");
        Park(far,800);
        Assert(g.RoundNumber==1&&!g.MatchComplete&&g.TeamCredits>team,"Flags provide income without ending the game");
        Park(center+new V(0,200,0),4);
        Assert(g.Snapshot().Sectors[0].Contested,"Enemy just outside flag blocks the spawn");
        rival.Health=10000;
        g.HurtPlayer(500,p);Park(center+new V(0,200,0),440);
        Assert(g.Dead&&g.MapOpen&&(g.Snapshot().Front.Available&2)==0,$"No auto deployment or contested spawn {g.Dead} / {g.MapOpen} / {g.Snapshot().Front.Available} HP={rival.Health}");
        Keys('1',13);Assert(g.Dead,"Cannot confirm a contested point");
        Park(far,3);Keys('1',13);
        Assert(!g.Dead&&g.Snapshot().Arrivals.Any(w=>w.Local)&&(p.Eye-center).Length<100,"Safe sector deployment and teleport");
        Keys('C','4','C');
        g.HurtPlayer(500,p);Park(far,410);
        var destination=g.Snapshot().Field.Cursor;
        int fare=g.Money;
        Keys('5',13);
        Assert(g.Snapshot().Support.Capsule!=null&&g.Dead,$"Human drop ordered {g.Snapshot().Notice}");
        Park(far,124);
        Assert(!g.Dead&&g.RoundNumber==1&&(p.Eye-destination).Length<100&&g.Money<=fare-300&&g.Snapshot().Posts.Any(post=>post.Hull==0)&&g.Snapshot().Support.Capsule==null,"Drop reached target");
        g.HurtPlayer(500,p);Park(far,850);
        void Point(double dx)=>g.Advance(p,new GameInput(Dx:dx),.025);
        var visible=g.Snapshot().Field.Cursor;
        Point(220);
        Assert((g.Snapshot().Front.Available&32)==0,"No capsule outside friendly sight");
        int before=g.Money;
        Keys('5',13);
        Assert(g.Money==before&&g.Snapshot().Pods.Length==0,"Fog rejected before spending");
        Point(-220);
        Assert((g.Snapshot().Field.Cursor-visible).Length<1,"Cursor returns");
        int inf=g.TeamCredits;
        Keys('X',13);
        Assert(g.Money==before-450&&g.TeamCredits==inf-600&&g.Snapshot().Pods.Single().Guarded,"Guarded pod uses separate accounts");
        Park(far,125);
        Assert(!g.Dead&&g.Snapshot().Posts.Any(post=>post.Hull>0),"Guarded pod persists");
        rival.NextShot=0;
        var guardTarget=g.Snapshot().Posts.Single().Position;
        Park(guardTarget+new V(155,0,0),370);
        Assert(g.Snapshot().Posts.All(post=>post.Hull==0),"Opposing bot removes support post");
        g.ChangeTeam(Team.CT,p);
        rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;far=rival.Home;
        Keys('8');Park(far,324);
        p.Place(scene,center-new V(80,0,0),Math.PI/2);Keys('5');
        Assert(g.Snapshot().Front.Site==null,"Cannot build a plant on a flag");
        Park(far,208);Build(64);
        Assert(g.Snapshot().Sectors[0].Hull>0,"Machine defense established");
        p.Place(scene,Strongholds.Approach(true));rival.NextShot=0;
        for(int i=0;i<1300&&g.Snapshot().Sectors[0].Owner!=1;i++)Keys();
        var captured=g.Snapshot().Sectors[0];
        Assert(captured.Hull==0&&captured.Owner==1,$"Human attacks tower then captures without assistance. Hull {captured.Hull}, owner {captured.Owner}, bot {rival.Eye}");
        Console.WriteLine($"Human reclaimed sector A at {g.Time:F1}s.");
        g.RestartRound(p,true);rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;
        far=rival.Home;Keys('8');Park(far,323);
        p.Place(scene,new V(-565,672,64.03),Math.PI/2);
        Keys('5');Park(far,120);
        Assert(g.Snapshot().Support.Factory==null&&g.Snapshot().Front.Assembly>.5,"Assembly requires a mechanic on site");
        Park(far,88);
        var plant=g.Snapshot().Support.Factory;
        Assert(plant!=null&&g.Snapshot().Support.Hull>0,"Plant completed");
        p.Place(scene,Strongholds.Approach(true));rival.NextShot=0;
        for(int i=0;i<1400&&g.Snapshot().Support.Factory!=null;i++)Keys();
        Assert(g.Snapshot().Support.Factory==null&&g.Snapshot().Front.Lockout>31,$"Human autonomously attacks plant {plant} from {rival.Eye}");
        Keys('5');Assert(g.Snapshot().Front.Site==null,"Rebuild lockout");
        Console.WriteLine($"Human dismantled plant at {g.Time:F1}s.");
        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);
        rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;far=rival.Home;Park(far,330);
        Keys('B','4','4');
        Assert(g.Weapon.Id=="aug"&&g.Installed==0,"Stock rifle without modules");
        Keys('B','E','X','B','X');Park(far,25);
        Assert(g.Snapshot().ArcMode&&g.Fire(p.Camera)&&g.Pulse!=null&&g.HasOrb,"Independent launcher");
        Keys('X');Park(far,24);
        Assert(!g.Snapshot().ArcMode&&g.Fire(p.Camera)&&g.Ammo==29,"Back to standard mode");
        Keys('7');g.HurtPlayer(55,p);Keys('5');Keys('E');
        Assert(g.Health==95&&g.Snapshot().Front.Crates.Single().Uses==3,"Medkit");
        g.RestartRound(p,true);rival=g.Bots.Single();rival.NextShot=double.PositiveInfinity;Park(far,324);
        Keys('6','5');Keys('E');
        Assert(g.Snapshot().Front.Crates.Single().Uses==3,"Ammo crate");
        g=new Combat(scene,true);g.RestartRound(p);g.SetBotCount(1,p);
        rival=g.Bots.Single();rival.Health=5000;rival.NextShot=double.PositiveInfinity;
        var bay=Strongholds.Bay(false);var enemyBay=Strongholds.Bay(true);
        Assert((g.Snapshot().Economy.Home.Position-bay).Length<1&&(g.Snapshot().Economy.Rival.Position-enemyBay).Length<1,"Vehicles start at both factories");
        Park(bay+new V(175,0,0),342);
        Assert((g.Snapshot().Economy.Home.Position-bay).Length>40,"Vehicle exits bay");
        for(int i=0;i<650&&g.Snapshot().Economy.Home.Unit!=0;i++)
            Park(g.Snapshot().Economy.Home.Position+new V(52,0,0),1);
        Assert(g.Snapshot().Economy.Home.Unit==0,"Vacant vehicle slot");
        Park(rival.Home,1);
        Keys('C','4','X');Point(230);inf=g.TeamCredits;
        Keys('7');Assert(g.TeamCredits==inf&&g.Snapshot().Economy.Home.Unit==0,"Airlift cannot enter fog");
        Point(-230);Keys('7');
        Assert(g.Snapshot().Economy.Home.AirTime>2.9&&g.TeamCredits==inf-850,$"Vehicle dispatched {g.Snapshot().Notice}");
        Park(rival.Home,122);
        Assert(g.Snapshot().Economy.Home.AirTime==0&&g.Snapshot().Economy.Home.Unit==1,"Air delivery completed");
        Console.WriteLine("Factory exits, fog, personal pod, support post and air delivery passed.");
        foreach(var side in new[]{Team.T,Team.CT})
        {
            g=new Combat(scene,true);g.RestartRound(p);g.ChangeTeam(side,p);
            foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
            Wait(323);
            var mate=g.Bots.First(b=>!b.Enemy);
            mate.Eye=p.Eye+new V(0,40,0);mate.Health=0;mate.DeadAt=g.Time;
            void Help(int ticks){for(int i=0;i<ticks;i++)g.Advance(p,new GameInput(){UseHeld=true},.025);}
            Help(40);
            Assert(g.Snapshot().Support.Progress>.45&&!mate.Alive,"Partial aid");
            Keys();
            Assert(g.Snapshot().Support.Progress==0&&!mate.Alive,"Aid interrupted");
            Help(82);
            Assert(mate.Alive&&mate.Health==50,"Player rescues ally");
            g.HurtPlayer(500,p);
            Wait(82);
            Assert(g.Dead&&g.MapOpen,"A nearby ally does not override manual deployment");
        }
        Console.WriteLine("Support checks passed: capsule, factory, destruction, fallback, revive and repair.");
        Console.WriteLine("Field checks passed: sound, modules, economy, rally, sprint, handover, flag, tower, ammo, lanes.");
    }
}
