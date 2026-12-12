namespace CadDustLab;

internal readonly record struct ArenaSide(double BuyEdge, double SpawnYaw, V[] BotGoals);
internal readonly record struct WallSign(V Origin, V Normal, V Right, string Text, int Color);

public sealed class ArenaDefinition
{
    public static ArenaDefinition RelayYard { get; } = new(
        "Relay", new("Релейный узел", "Relay Yard"), "",
        new(312, 1.55, new V[] { new(322, 130, 64), new(540, 570, 64), new(293, 996, 64) }),
        new(1416, -1.35, new V[] { new(1480, 136, 64), new(1014, 644, 64), new(1420, 987, 64) }),
        new WallSign[]
        {
            new(new(312, 614, 108), new(-1, 0, 0), new(0, -1, 0), "01", 0xF3BE83),
            new(new(1416, 572, 108), new(1, 0, 0), new(0, 1, 0), "02", 0x8EE2E4),
            new(new(842, 682, 109), new(0, 1, 0), new(-1, 0, 0), "26", 0x88DADE)
        });

    public static ArenaDefinition AmberCourt { get; } = new(
        "Court", new("Янтарный двор", "Amber Court"), "amber-",
        new(312, 1.76, new V[] { new(320, 160, 64), new(492, 535, 64), new(450, 951, 64) }),
        new(1210, -1.83, new V[] { new(1041, 164, 64), new(960, 722, 64), new(1176, 968, 64) }),
        new WallSign[]
        {
            new(new(552, 278, 123), new(0, -1, 0), new(1, 0, 0), "18", 0xE3BE8A),
            new(new(1144, 653, 122), new(-1, 0, 0), new(0, -1, 0), "27", 0xE3BE8A)
        });

    private readonly UiMessage name, title, pausedHud, playingHud;
    internal string Keyword { get; }
    internal string SceneResource { get; }
    internal string PlanResource { get; }
    internal ArenaSide West { get; }
    internal ArenaSide East { get; }
    internal WallSign[] Signs { get; }

    private ArenaDefinition(string keyword, UiMessage name, string resourcePrefix, ArenaSide west, ArenaSide east, WallSign[] signs)
    {
        Keyword = keyword;
        this.name = name;
        title = new(name.Russian.ToUpperInvariant(), name.English.ToUpperInvariant());
        SceneResource = $"CadDustLab.{resourcePrefix}scene.json";
        PlanResource = $"CadDustLab.{resourcePrefix}plan-vectors.json";
        West = west;
        East = east;
        Signs = signs;
        pausedHud = new(UiLanguage.Russian.CreateHud(title.Russian, false), UiLanguage.English.CreateHud(title.English, false));
        playingHud = new(UiLanguage.Russian.CreateHud(title.Russian, true), UiLanguage.English.CreateHud(title.English, true));
    }

    public string Name(UiLanguage language) => name.In(language);
    internal string Title(UiLanguage language) => title.In(language);
    internal string Hud(UiLanguage language, bool captured) => (captured ? playingHud : pausedHud).In(language);
}
