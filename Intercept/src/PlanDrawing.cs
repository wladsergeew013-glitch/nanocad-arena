using System.Text.Json;

namespace CadDustLab;

public sealed class PlanDrawing
{
    private readonly List<ScreenPolygon> shapes = new();
    private readonly List<ScreenPolygon> radar = new();
    private readonly List<ScreenStroke> strokes = new();
    private readonly List<(V Position, string English, string Russian)> labels = new();
    private readonly double centerX, centerY, scale;

    public PlanDrawing() : this(ArenaDefinition.Port) { }

    public PlanDrawing(ArenaDefinition arena)
    {
        using var stream = typeof(PlanDrawing).Assembly.GetManifestResourceStream(arena.PlanResource)
            ?? throw new InvalidOperationException($"В DLL отсутствует план карты «{arena.Name(UiLanguage.Russian)}».");
        using var json = JsonDocument.Parse(stream);
        var root = json.RootElement;
        var min = V.Read(root.GetProperty("bounds")[0]);
        var max = V.Read(root.GetProperty("bounds")[1]);
        centerX = (min.X + max.X) / 2;
        centerY = (min.Y + max.Y) / 2;
        scale = Math.Min(1160 / (max.X - min.X), 510 / (max.Y - min.Y));
        foreach (var wall in root.GetProperty("walls").EnumerateArray())
        {
            var points = wall.GetProperty("points").EnumerateArray()
                .Select(p => Project(new V(p[0].GetDouble(), p[1].GetDouble(), 0))).ToArray();
            bool obstacle = wall.GetProperty("depth").GetInt32() == 0;
            shapes.Add(new ScreenPolygon(points, obstacle ? 0x344D56 : 0x172A32));
            radar.Add(new ScreenPolygon(points.Select(ToRadar).ToArray(), obstacle ? 0x455A71 : 0x101C2B));
            strokes.Add(new ScreenStroke(points, true, obstacle ? 0x7297A1 : 0x65C8CC, 18));
        }
        foreach (var label in root.GetProperty("labels").EnumerateArray())
        {
            var point = Project(new V(label[2].GetDouble(), label[3].GetDouble(), 0));
            labels.Add((point with { Z = 90 }, label[0].GetString()!, label[1].GetString()!));
        }
    }

    public V Project(V point) => new((point.X - centerX) * scale, (point.Y - centerY) * scale + 65, 0);

    private static V ToRadar(V point) => new(-644 + point.X * .365, 317 + (point.Y-65)*.365, 0);

    private static void Square(List<ScreenPolygon> output,V center,double half,int color)
    {
        var x = new V(half,0,0);
        var y = new V(0,half,0);
        output.Add(new(new[] { center-x-y, center+x-y, center+x+y, center-x+y },color));
    }

    public void Highlight(List<ScreenPolygon> output,TerminalState terminal) =>
        Square(output,Project(terminal.Center),TerminalState.Radius*scale,0x846D35);

    public void Radar(List<ScreenPolygon> output,CombatSnapshot game)
    {
        output.AddRange(radar);
        V Map(V point) => ToRadar(Project(point));
        Square(output,Map(game.Terminal.Center),TerminalState.Radius*scale*.365,0xD4B65C);
        foreach (var actor in game.Actors)
            if (actor.Fall==0 && actor.IsCt==(game.PlayerTeam==Team.CT))
                Square(output,Map(actor.Eye),3.2,0x66D5FF);
        V position=Map(game.PlayerEye);
        V forward=new(Math.Sin(game.PlayerYaw),Math.Cos(game.PlayerYaw),0);
        V right=new(forward.Y,-forward.X,0);
        output.Add(new(new[] { position+forward*11,position-forward*6+right*6,position-forward*6-right*6 },0xFFFFFF));
    }

    public void AddTo(List<ScreenPolygon> output, List<ScreenLabel> text, List<ScreenStroke> lines, UiLanguage language = UiLanguage.Russian)
    {
        output.AddRange(shapes);
        lines.AddRange(strokes);
        foreach (var label in labels)
            text.Add(new ScreenLabel(label.Position, language.Pick(label.Russian, label.English), 15, 0x9ABABC));
    }
}
