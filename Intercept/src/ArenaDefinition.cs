namespace CadDustLab;

internal readonly record struct ArenaSide(double BuyEdge, double SpawnYaw);
internal readonly record struct WallSign(V Origin, V Normal, V Right, string Text, int Color);

public sealed class ArenaDefinition
{
    public static ArenaDefinition Foundry { get; } = new(true);
    public bool Demolition { get; }
    public static ArenaDefinition Port { get; } = new();
    public string Name(UiLanguage language) => Demolition?language.Pick("Литейная","Foundry"):language.Pick("Порт 17", "Port 17");
    internal string Title(UiLanguage language) => Demolition?language.Pick("ЛИТЕЙНАЯ","FOUNDRY"):language.Pick("ПОРТ 17", "PORT 17");
    internal string SceneResource => Demolition?"Intercept.foundry.json":"Intercept.port.json";
    internal string PlanResource => Demolition?"Intercept.foundry-plan.json":"Intercept.plan.json";
    internal ArenaSide West => new(320, Demolition?2.45:Math.PI*.5);
    internal ArenaSide East => new(1408, Demolition?-.69:-Math.PI*.5);
    internal WallSign[] Signs { get; } =
    {
        new(new(837, 549, 129), new(0, -1, 0), new(1, 0, 0), "17", 0xFFE9B1),
        new(new(891, 795, 129), new(0, 1, 0), new(-1, 0, 0), "17", 0xFFE9B1),
        new(new(775, 705, 128), new(-1, 0, 0), new(0, -1, 0), "17", 0xFFE9B1),
        new(new(953, 639, 128), new(1, 0, 0), new(0, 1, 0), "17", 0xFFE9B1)
    };

    private ArenaDefinition(bool demolition=false)
    {
        Demolition=demolition;
        if(demolition) Signs=Array.Empty<WallSign>();
    }
}
