namespace CadDustLab;

// The EXE and the external DLL check both use this sequence. The observer
// never teleports a soldier into an objective or takes control of the bots.
internal sealed record ScaleCase(string Arena,int Size,string Phase,bool HD,bool Journal)
{
    internal const int Warm=30,Count=300;
    internal const double Step=.025;
    internal bool Snow=>Arena=="snow";
    internal bool Tactics=>Phase=="map";
    internal bool Live=>Phase is "live" or "campaign";
    internal int DurationMs=>Phase=="campaign"?300000:120000;
    internal static ScaleCase Parse(string[] args)
    {
        if(args.Length<5||args.Length>7||args[2] is not ("port" or "snow")||
           !int.TryParse(args[3],out int n)||n is not (5 or 8 or 12 or 16 or 24 or 32 or 48 or 62 or 64)||
           args[4] is not ("base" or "front" or "siege" or "late" or "map" or "foot" or "live" or "campaign")||
           args.Length>=6&&args[5] is not ("1080" or "720")||
           args.Length>=7&&args[6] is not ("on" or "off"))
            throw new ArgumentException("--scale-test <folder> port|snow <participants per side> base|front|siege|late|map|foot|live|campaign [1080|720] [on|off]");
        return new(args[2],n,args[4],args.Length<6||args[5]=="1080",args.Length<7||args[6]=="on");
    }
    internal void Prepare(Combat game,Player player,string directory)
    {
        if(game.BotCount!=Size*2-1)game.SetBotCount(Size*2-1,player);
        else game.RestartRound(player,true);
        if(game.Bots.Count!=Size*2-1||game.Bots.Count(b=>b.Enemy)!=Size)
            throw new InvalidOperationException("Incorrect opening count");
        int begin=Phase switch{"base" or "foot" or "live" or "campaign"=>9,"siege"=>95,"late"=>125,_=>45};
        // Advance every step, then warm the full pipeline. Logging begins
        // before warm-up, outside measured intervals, in a separate directory.
        for(int i=0;i<begin*40-Warm;i++)game.Advance(player,default,Step);
        if(!game.CanFight||game.MatchComplete)throw new InvalidOperationException("No battle during sample");
        if(Journal)game.RecordMatches("Benchmark",Path.Combine(directory,"tapes"));
        if(Tactics&&!game.MapOpen)game.Advance(player,new GameInput(Actions:new[]{(int)'M'}),Step);
    }
    internal void Observe(int index,ref CameraPose pose,ref CombatSnapshot state)
    {
        if(Tactics||Phase=="foot")return;
        double pan=Live?.2*Math.Sin(state.Time*Math.PI/4):.2*Math.Sin((index-Warm)*Math.PI*2/Count);
        pose=Phase=="base"||Live&&state.Time<20?new(Strongholds.Rear(false)+new V(-460,35,126),1.595+pan,-.198):
            new(new(469,373,188),1.246+pan,-.268);
        state=state with{Field=Orders.Empty,Menu=-1,Dead=false,Score=false,PlayerEye=pose.Eye,PlayerYaw=pose.Yaw};
    }
}
