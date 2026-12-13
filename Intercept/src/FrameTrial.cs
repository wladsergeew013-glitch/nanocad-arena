namespace CadDustLab;

// Use identical input, spawn, elapsed simulation time and camera in both hosts.
internal static class FrameTrial
{
    internal const int Warmup=30, Samples=300, Total=Warmup+Samples;
    internal const double Step=.025;
    internal static void Prepare(Scene scene,Combat game,Player player,bool drive=false,bool works=false)
    {
        if(game.BotCount!=15)game.SetBotCount(15,player);
        else game.RestartRound(player,true);
        if(works){game.StartWorksTrial(player);return;}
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
