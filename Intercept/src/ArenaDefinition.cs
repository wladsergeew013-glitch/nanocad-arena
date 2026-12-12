namespace CadDustLab;

internal readonly record struct ArenaSide(double BuyEdge, double SpawnYaw);
internal readonly record struct WallSign(V Origin, V Normal, V Right, string Text, int Color);

public sealed class ArenaDefinition
{
    public static ArenaDefinition Port { get; } = new();
    public string Name(UiLanguage language) => language.Pick("Порт 17", "Port 17");
    internal string Title(UiLanguage language) => language.Pick("ПОРТ 17", "PORT 17");
    internal string SceneResource => "Intercept.port.json";
    internal string PlanResource => "Intercept.plan.json";
    internal ArenaSide West => new(320, 2.45);
    internal ArenaSide East => new(1408, -0.69);
    internal WallSign[] Signs { get; } =
    {
        new(new(837, 549, 129), new(0, -1, 0), new(1, 0, 0), "17", 0xFFE9B1),
        new(new(891, 795, 129), new(0, 1, 0), new(-1, 0, 0), "17", 0xFFE9B1),
        new(new(775, 705, 128), new(-1, 0, 0), new(0, -1, 0), "17", 0xFFE9B1),
        new(new(953, 639, 128), new(1, 0, 0), new(0, 1, 0), "17", 0xFFE9B1)
    };

    private ArenaDefinition() { }
}
