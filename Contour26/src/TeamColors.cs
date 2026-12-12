namespace CadDustLab;

// Colours always describe the actor's relationship to the local player.
public static class TeamColors
{
    public const int Ally=0x2F7BD8;
    public const int Enemy=0xD8453A;
    public static int For(bool isCt,Team playerTeam)
        =>isCt==(playerTeam==Team.CT)?Ally:Enemy;
}
