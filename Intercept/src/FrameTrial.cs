namespace CadDustLab;

// Use identical input, spawn, elapsed simulation time and camera in both hosts.
internal static class FrameTrial
{
    internal const int Warmup=30, Samples=300, Total=Warmup+Samples;
    internal const double Step=.025;
    internal static void Prepare(Scene scene,Combat game,Player player,bool drive=false,bool works=false,bool workshop=false)
    {
        if(game.BotCount!=15)game.SetBotCount(15,player);
        else game.RestartRound(player,true);
        if(works){game.StartWorksTrial(player);return;}
        if(workshop){game.StartWorkshopTrial(player);return;}
        if(drive&&scene.Arena.Snow){game.StartFlyerTrial(player);return;}
        if(drive)
        {
            if(game.PlayerTeam!=Team.CT)game.ChangeTeam(Team.CT,player);
            game.Advance(player,new GameInput(Actions:new int[]{'F'}),Step);
        }
        for(int i=0;i<330;i++)game.Advance(player,default,Step);
        if(scene.Arena.Snow){player.Place(scene,new V(78,366,64.03),1.1);return;}
        if(scene.Arena.Demolition){player.Place(scene,new V(853,175,64.03),2.27);return;}
        if(!drive){player.Place(scene,new V(623,421,64.03),2.02);return;}
        var bay=Strongholds.Bay(true);
        for(int i=0;i<80&&(player.Eye-bay).Length>86;i++)
            game.Advance(player,new GameInput(Forward:-1,Strafe:1),Step);
        game.Advance(player,new GameInput(Actions:new int[]{'F'}),Step);
        if(!game.Driving)throw new InvalidOperationException("Failed to board the Glint for benchmark");
    }
    // Cycle navigation on the real command map, with the simulation still running.
    // The animation deliberately uses the same keys as each host's input queue.
    internal static GameInput MapControls(int frame,bool open)
    {
        static GameInput Key(int key)=>new(Actions:new[]{key});
        if(!open)return Key('M');
        int phase=frame%150;
        return phase switch
        {
            1=>Key(8), 3=>Key('F'), 8 or 25=>Key(KeyActions.PreviousWeapon),
            44=>Key('P'), 55 or 73 or 112=>Key(KeyActions.NextWeapon),
            89=>Key('R'),132=>Key('M'),
            _=>new GameInput(Strafe:phase<85?1:-1,Forward:phase<48||phase>114?1:-1)
        };
    }
    internal static readonly CameraPose PrismCamera=new(new V(850,-363,48),0,-.076);
    internal static CombatSnapshot Prisms(CombatSnapshot state,int step)
    {
        double seconds=step*Step;
        var actors=new ActorView[15];
        for(int i=0;i<actors.Length;i++)
            actors[i]=new(i+1,new V(850+(i%5-2)*47,-245+74*(i/5),64.03),true,seconds*.9+i*.1,0,false)
            {
                Heading=Math.PI+.28*Math.Sin(seconds+i),Kit="knife",Suit=3,Life=100,Speed=80,
                Veil=(i%3)==1?Math.Clamp(Math.Min((seconds-1)*1.8,(7-seconds)*1.8),0,1):0
            };
        return state with{PlayerEye=PrismCamera.Eye,PlayerYaw=0,Actors=actors,Hidden=true,Notice="",Menu=-1,Field=Orders.Empty,Dead=false};
    }
    // A repeatable stress shot. Only the rendered snapshot changes. The live
    // simulation still advances the requested 15 bots in both hosts.
    internal static readonly CameraPose FallCamera=new(new V(641,424,184.03),Math.PI*.5,-Math.Atan2(172,186));
    internal static CombatSnapshot Falls(CombatSnapshot state,int step)
    {
        double age=.001+(step%60)*Step;
        var actors=new ActorView[15];
        var center=new V(827,424,64.03);
        for(int i=0;i<actors.Length;i++)
            actors[i]=new(i+1,center+new V((i/5-1)*59,(i%5-2)*72,0),(i&1)!=0,0,Math.Min(1,age/.6),false)
                {FallAge=age,Variant=(i+1)%3,Heading=-1.24+(i+1)*.1,End=EndEffect.Burst,Fragment=true};
        var effects=age>.43?Array.Empty<Impact>():new Impact[48];
        for(int i=0;i<effects.Length;i++)
            effects[i]=new(center+new V(0,i*5-120,-26),state.Time-age,true){Spark=i%2==0};
        return state with{Actors=actors,Effects=effects,Hidden=true,PlayerEye=FallCamera.Eye,PlayerYaw=FallCamera.Yaw};
    }

    internal static GameInput Controls(int n)=>new(
        Forward:n<51||n is >=84 and <122?1:n is >=163 and <208?-1:0,
        Strafe:n is >=52 and <76?1:n is >=130 and <153?-1:0,
        Walk:n<48,Dx:n is >=90 and <228?7:n>=228?-6:0,
        Fire:n is >=60 and <144 or >=243 and <300,
        Actions:n is 240 or 275?new int[]{'V'}:null);
}

// Fixed setup, ordinary GameInput after boarding. The same 330 steps exercise
// both cameras, the three sockets and their cooldowns in both renderers.
internal sealed class FlyerTrial
{
    internal static readonly Rig Loadout=new(new(2,3),new(1,2),new(2,1),default,new(2,1));
    internal static GameInput Controls(int n)=>new(
        Forward:n is >=32 and <87?.45:0,
        Dx:n is >=82 and <108?3:n is >=131 and <157?-3:0,
        Fire:n is >=35 and <188 or >=200 and <224,
        Actions:n switch{28 or 296=>new int[]{'Z'},64 or 126 or 190=>new int[]{'X'},
            229 or 276=>new int[]{'V'},_=>null})
        {Middle=n is >=35 and <54,RightHeld=n is >=36 and <58};

    public int Slots {get;private set;}
    public int Cockpit {get;private set;}
    public int Chase {get;private set;}
    public int Changed {get;private set;}
    public int Manual {get;private set;}
    public int Pulses {get;private set;}
    internal void Presented(CombatSnapshot? state)
    {
        if(state==null||!state.Drive.Active||state.Economy.Home.Unit!=3||
            state.Economy.Home.Fitted!=Loadout){Changed++;return;}
        if(state.Drive.Cockpit)Cockpit++;else Chase++;
        Slots|=1<<state.Drive.Groups.Selected;
        if(state.Drive.Groups.Manual)Manual++;
        var craft=state.Economy.Home;
        if(craft.Flash>0)Pulses|=1;
        if(craft.Pods.Left.Pulse>0)Pulses|=2;
        if(craft.Pods.Right.Pulse>0)Pulses|=4;
    }
    public bool Complete=>Slots==7&&Pulses==7&&Changed==0&&Cockpit>0&&Chase>0&&Manual>0&&Manual<Cockpit+Chase;
}
public sealed partial class Combat
{
    internal void StartFlyerTrial(Player player)
    {
        if(PlayerTeam!=Team.T)ChangeTeam(Team.T,player);
        RestartRound(player,true);
        Time=freezeEnds+1;
        home=new Base(home.HQ){Design=3,Unit=3,Hull=HullCapacity(3),GearSet=FlyerTrial.Loadout,
            Position=Strongholds.Approach(false) with{Z=192},Serial=1};
        var config=home.HQ.Equipment[3];
        config.Configured=true;config.Spec=home.GearSet;
        BeginDrive(player);drivePitch=-.38;
    }
}

// The factory trial drives the on-site terminal and workshop through GameInput.
// It never captures the desktop pointer. Record what the host actually presented.
internal sealed class WorkshopTrial
{
    internal int Fleet,Workshop,Reserved,Cockpit;
    internal void Presented(CombatSnapshot? state)
    {
        if(state==null)return;
        if(state.Field.Garage&&state.Workshop==null)Fleet++;
        if(state.Workshop is {Unit:2})Workshop++;
        if(!state.Dead&&state.Workshop is {Unit:2,Offer.Action:WorkshopAction.Pending}&&state.ProductionGoal==2)Reserved++;
        if(!state.Dead&&state.Drive is {Active:true,Cockpit:true}&&state.Economy.Home is {Unit:2,PilotId:-1,Module:2})Cockpit++;
    }
}
public sealed partial class Combat
{
    internal void StartWorkshopTrial(Player player)
    {
        Team side=scene.Arena.Snow?Team.CT:Team.T;
        if(PlayerTeam!=side)ChangeTeam(side,player);
        RestartRound(player,true);
        Time=freezeEnds+1;autoEconomy=true;home.HQ.FieldWork=false;
        home.HQ.Works=1;home.Generator=1;home.Mask|=(1<<6)|(1<<7);home.Power=100;
        // Hold the real order in the queue until the next simulated payout.
        TeamCredits=0;planAt=incomeAt=aiAt=Time+30;home.HQ.ReplaceLosses=false;
        bool east=Side<0;
        player.Place(scene,CampusPad(CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
        lastEye=player.Eye;
    }
    internal GameInput WorkshopControls(int step)
    {
        if(step==153){TeamCredits=5000;planAt=Time;}
        GameInput Click(double x,double y)=>new(Dx:x-pointer.X,Dy:pointer.Y-y,Fire:true){PointerScale=1};
        return step switch
        {
            2=>new(Actions:new int[]{'E'}),
            38=>Click(Hangar.Column(Side>0?2:1),74),
            66=>Click(365,24),
            89=>Click(420,-380),
            110=>Click(-410,-380),
            _=>default
        };
    }
}

// An order from a stationary player at spawn. Use normal movement, site
// validation, assembly and payment in both hosts. Only the camera is external.
public sealed partial class Combat
{
    internal void StartWorksTrial(Player player)
    {
        Team side=scene.Arena.Snow?Team.CT:Team.T;
        if(PlayerTeam!=side)ChangeTeam(side,player);
        RestartRound(player,true);
        Time=freezeEnds+1;autoEconomy=false;home.HQ.FieldWork=false;
        OpenCommand();Command('N');Command('R');Command('3');
        cursor=grid[Side<0?5:0].Point;Command(13);Command('C');
        if(!Bots.Any(b=>!b.Enemy&&b.Project is {Directed:true,Kind:Purchase.Grid}))
            throw new InvalidOperationException("Benchmark could not issue generator order");
    }
}
internal sealed class WorksTrial
{
    internal int Moving,Building,Finished;
    internal CameraPose Observe(CombatSnapshot g)
    {
        bool east=g.Economy.Home.East;
        var cell=g.Grid[east?5:0];
        V center=cell.Point;
        if(cell.Tier>0)Finished++;
        foreach(var job in g.Projects)
        {
            if(job.East!=east||!job.Directed||job.Kind!=Purchase.Grid)continue;
            if(job.Progress>0)Building++;else Moving++;
            center=job.Feet+(job.Target-job.Feet)*.40;
        }
        var look=center-new V(0,0,20);
        var eye=center+new V(east?-202:202,east?-104:104,48);
        var d=look-eye;
        return new CameraPose(eye,Math.Atan2(d.X,d.Y),Math.Asin(d.Unit.Z));
    }
}
