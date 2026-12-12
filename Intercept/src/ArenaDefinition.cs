namespace CadDustLab;

internal readonly record struct ArenaSide(double BuyEdge, double SpawnYaw);
internal readonly record struct WallSign(V Origin, V Normal, V Right, string Text, int Color);

public sealed class ArenaDefinition
{
    public static ArenaDefinition Foundry { get; } = new(true);
    public static ArenaDefinition Glacier { get; } = new(glacier:true);
    public bool Snow {get;}
    public bool Demolition { get; }
    public static ArenaDefinition Port { get; } = new();
    public string Name(UiLanguage language) => Snow?language.Pick("Белый квартал","White Quarter"):Demolition?language.Pick("Литейная","Foundry"):language.Pick("Порт 17", "Port 17");
    internal string Title(UiLanguage language) => Snow?language.Pick("БЕЛЫЙ КВАРТАЛ","WHITE QUARTER"):Demolition?language.Pick("ЛИТЕЙНАЯ","FOUNDRY"):language.Pick("ПОРТ 17", "PORT 17");
    internal string SceneResource => Snow?"Intercept.glacier.json":Demolition?"Intercept.foundry.json":"Intercept.port.json";
    internal string PlanResource => Snow?"Intercept.glacier-plan.json":Demolition?"Intercept.foundry-plan.json":"Intercept.plan.json";
    internal ArenaSide West => new(Demolition?-1050:320, Math.PI*.5);
    internal ArenaSide East => new(Demolition?2820:1408, -Math.PI*.5);
    internal WallSign[] Signs { get; } =
    {
        new(new(837, 549, 129), new(0, -1, 0), new(1, 0, 0), "17", 0xFFE9B1),
        new(new(891, 795, 129), new(0, 1, 0), new(-1, 0, 0), "17", 0xFFE9B1),
        new(new(775, 705, 128), new(-1, 0, 0), new(0, -1, 0), "17", 0xFFE9B1),
        new(new(953, 639, 128), new(1, 0, 0), new(0, 1, 0), "17", 0xFFE9B1)
    };

    private ArenaDefinition(bool demolition=false,bool glacier=false)
    {
        Demolition=demolition;
        Snow=glacier;
        if(demolition||glacier) Signs=Array.Empty<WallSign>();
    }
}
