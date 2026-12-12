using System.Text.Json;

namespace CadDustLab;

internal static class Banner
{
    internal const int Human=0xFF8859,Machine=0x5FF3D4,Neutral=0xA1B3C4;
    internal static int Color(bool east)=>east?Machine:Human;
    internal static int Owner(int side)=>side==0?Neutral:Color(side<0);
}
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
            if(!obstacle&&arena.Snow)
            {
                var channel=new[]{Project(new V(721,-920,0)),Project(new V(1007,-920,0)),
                    Project(new V(1007,2280,0)),Project(new V(721,2280,0))};
                shapes.Add(new(channel,0x296480));radar.Add(new(channel.Select(ToRadar).ToArray(),0x23506E));
            }
            if(!obstacle&&arena.Snow)
                foreach(var room in Winter.ReadRooms(root))
                {
                    V P(double x,double y)=>Project(new(x,y,0));
                    var floor=new[]{P(room.X,room.Y),P(room.Right,room.Y),P(room.Right,room.Top),P(room.X,room.Top)};
                    shapes.Add(new(floor,0x236260));
                    radar.Add(new(floor.Select(ToRadar).ToArray(),0x368988));
                    double y=(room.Y+room.Top)*.5;
                    foreach(int side in new[]{-1,1})
                    {
                        double x=side<0?room.X:room.Right;
                        strokes.Add(new(new[]{P(x+side*22,y+35),P(x-side*15,y),P(x+side*22,y-35)},false,0x8EFFDA,25));
                    }
                }
            if(!obstacle&&root.TryGetProperty("hills",out var hills))
                foreach(var hill in hills.EnumerateArray())
                {
                    for(int i=0;i<3;i++)
                    {
                        double radius=.83-i*.24;
                        var ring=new V[16];
                        for(int j=0;j<ring.Length;j++)
                        {
                            double angle=j*Math.Tau/ring.Length;
                            ring[j]=Project(new V(Math.Clamp(hill[0].GetDouble()+radius*hill[2].GetDouble()*Math.Cos(angle),min.X,max.X),
                                Math.Clamp(hill[1].GetDouble()+radius*hill[3].GetDouble()*Math.Sin(angle),min.Y,max.Y),0));
                        }
                        int tint=arena.Snow?(i==0?0x23354D:i==1?0x345573:0x688CA8):i==0?0x223D3D:i==1?0x31534B:0x537361;
                        shapes.Add(new(ring,tint));
                        strokes.Add(new(ring,true,arena.Snow?0x86AFC9:0x709780,12));
                        if(i!=1)radar.Add(new(ring.Select(ToRadar).ToArray(),tint));
                    }
                }
        }
        foreach (var label in root.GetProperty("labels").EnumerateArray())
        {
            var point = Project(new V(label[2].GetDouble(), label[3].GetDouble(), 0));
            labels.Add((point with { Z = 90 }, label[0].GetString()!, label[1].GetString()!));
        }
    }

    internal double Scale=>scale;
    internal static int SectorColor(Sector s,bool east)=>s.Contested?0xFFCD56:Banner.Owner(s.Owner);
    public V Project(V point) => new((point.X - centerX) * scale, (point.Y - centerY) * scale + 65, 0);

    private static V ToRadar(V point) => new(-608 + point.X * .365, 317 + (point.Y-65)*.365, 0);

    private static void Square(List<ScreenPolygon> output,V center,double half,int color)
    {
        var x = new V(half,0,0);
        var y = new V(0,half,0);
        output.Add(new(new[] { center-x-y, center+x-y, center+x+y, center-x+y },color));
    }

    public void Highlight(List<ScreenPolygon> output,TerminalState terminal) =>
        Square(output,Project(terminal.Center),TerminalState.Radius*scale,0x846D35);

    public void Radar(List<ScreenPolygon> output,CombatSnapshot game,List<ScreenLabel> labels)
    {
        output.AddRange(radar);
        V Map(V point) => ToRadar(Project(point));
        if(game.Bomb.Enabled)
        {
            for(int i=0;i<2;i++)Square(output,Map(BombSite.Area(i).Center),TerminalState.Radius*scale*.365,
                game.Bomb.Site==i?0xFF6950:i==0?0xECAA49:0x5CACC8);
        }
        else
        {
            Recon.Shade(output,game.Sight,Map,25);
            if(game.Field.Ping is {} ping)Square(output,Map(ping),9,0xFF774C);
            foreach(var cell in game.Grid)
                Square(output,Map(cell.Point),5,cell.Owner==(game.PlayerTeam==Team.CT?-1:1)||cell.Owner!=0&&game.Seen(cell.Point)?Banner.Owner(cell.Owner):0xFFDA76);
            foreach(var sector in game.Sectors)
            {
                var p=Map(sector.Center);
                MapIcons.Capture(output,p,sector,game,10);
                Square(output,p,10,SectorColor(sector,game.PlayerTeam==Team.CT));
                labels.Add(new(p+new V(-5,-6,90),sector.Name,15,0x081423));
                if(sector.Hull>0&&game.Seen(sector.Center))Square(output,p+new V(0,9,0),3,0xFFE080);
            }
            foreach(var b in new[]{game.Economy.Home,game.Economy.Rival})
            {
                int c=Banner.Color(b.East);
                var pos=Map(Strongholds.Position(b.East));
                Square(output,pos,7,c);
                if(b.East==game.Economy.Home.East&&b.Alert)MapIcons.Signal(output,pos,9,0xFF7044,game.Time);
            }
        }
        foreach (var actor in game.Actors)
            if(actor.Fall==0&&(actor.IsCt==(game.PlayerTeam==Team.CT)||!game.Bomb.Enabled&&game.Seen(actor.Eye)))
            {
                var point=Map(actor.Eye);
                MapIcons.Infantry(output,point,3.5,Banner.Color(actor.IsCt));
            }
        V position=Map(game.PlayerEye);
        if(!game.Bomb.Enabled)
        {
            void Icon(BaseView b,bool ours)
            {
                if(b.Unit==0||!ours&&!game.Seen(b.Position))return;
                var point=Map(b.Position)+MapIcons.Offset(b,game.Sectors)*.49;
                bool driving=ours&&game.Drive.Active;
                MapIcons.Vehicle(output,point,9.3,b.Unit,Banner.Color(b.East),b.PilotId==0,driving);
                if(driving)position=point;
            }
            Icon(game.Economy.Rival,false);
            Icon(game.Economy.Home,true);
        }
        V forward=new(Math.Sin(game.PlayerYaw),Math.Cos(game.PlayerYaw),0);
        V right=new(forward.Y,-forward.X,0);
        if(game.Drive.Active)
        {
            output.Add(new(new[]{position+forward*21,position+forward*14+right*4,position+forward*14-right*4},0xFFFFFF));
            return;
        }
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
