namespace CadDustLab;

// Use identical input, spawn, elapsed simulation time and camera in both hosts.
internal static class FrameTrial
{
    internal const int Warmup=30, Samples=300, Total=Warmup+Samples;
    internal const double Step=.025;
    internal static void Prepare(Scene scene,Combat game,Player player)
    {
        game.SetBotCount(15,player);
        for(int i=0;i<330;i++)game.Advance(player,default,Step);
        player.Place(scene,new V(623,421,64.03),2.02);
    }
}
