namespace CadDustLab;

// Use identical input, spawn, elapsed simulation time and camera in both hosts.
internal static class FrameTrial
{
    internal const int Warmup=30, Samples=300, Total=Warmup+Samples;
    internal const double Step=.025;
    internal static void Prepare(Scene scene,Combat game,Player player,bool drive=false)
    {
        if(game.BotCount!=15)game.SetBotCount(15,player);
        else game.RestartRound(player,true);
        if(drive)
        {
            if(game.PlayerTeam!=Team.CT)game.ChangeTeam(Team.CT,player);
            game.Advance(player,new GameInput(Actions:new int[]{'F'}),Step);
        }
        for(int i=0;i<330;i++)game.Advance(player,default,Step);
        if(!drive){player.Place(scene,new V(623,421,64.03),2.02);return;}
        var bay=Strongholds.Bay(true);
        for(int i=0;i<80&&(player.Eye-bay).Length>86;i++)
            game.Advance(player,new GameInput(Forward:-1,Strafe:1),Step);
        game.Advance(player,new GameInput(Actions:new int[]{'F'}),Step);
        if(!game.Driving)throw new InvalidOperationException("Failed to board the Glint for benchmark");
    }
    internal static GameInput Controls(int n)=>new(
        Forward:n<51||n is >=84 and <122?1:n is >=163 and <208?-1:0,
        Strafe:n is >=52 and <76?1:n is >=130 and <153?-1:0,
        Walk:n<48,Dx:n is >=90 and <228?7:n>=228?-6:0,
        Fire:n is >=60 and <144 or >=243 and <300,
        Actions:n is 240 or 275?new int[]{'V'}:null);
}
