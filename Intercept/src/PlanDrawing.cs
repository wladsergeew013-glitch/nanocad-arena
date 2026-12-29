using System.Text.Json;

namespace CadDustLab;

internal static class Banner
{
    internal const int Human=0xFF8859,Machine=0x5FF3D4,Neutral=0xA1B3C4;
    internal static int Color(bool east)=>east?Machine:Human;
    internal static int Owner(int side)=>side==0?Neutral:Color(side<0);
}
public sealed partial class PlanDrawing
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
        Terrain=new TacticalTerrain(root,arena.Snow);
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
            if(!obstacle&&Terrain.Coast is {} coast)
                foreach(ref readonly var strip in coast.Ground.AsSpan())
                {
                    var contour=strip.Plot(Project);
                    shapes.Add(new(contour,strip.Chart));
                    radar.Add(new(contour.Select(ToRadar).ToArray(),strip.Chart));
                }
            if(!obstacle&&arena.Demolition)
            {
                // Workshop floors and transfer galleries sit under the actual BSP footprint.
                void Zone(double x0,double y0,double x1,double y1,int tint)
                {
                    var floor=new[]{Project(new(x0,y0,0)),Project(new(x1,y0,0)),Project(new(x1,y1,0)),Project(new(x0,y1,0))};
                    shapes.Add(new(floor,tint));
                    radar.Add(new(floor.Select(ToRadar).ToArray(),tint));
                }
                Zone(-544,-1920,3200,-672,0x56332B);
                Zone(-544,-672,3200,148,0x39242A);
                Zone(-812,1216,3200,3264,0x182F48);
                Zone(624,2020,2290,2976,0x1D415A);
                Zone(-452,148,-130,1216,0x214045);
                Zone(2448,148,2728,1216,0x214045);
                Zone(1152,-672,1920,-144,0x75452B);
                foreach(var x in new[]{-384,2592})
                {
                    Zone(x,-672,x+480,-96,0x79442C);
                    for(int i=1;i<6;i++)Zone(x+25,-672+i*96,x+455,-658+i*96,0xC28653);
                }
            }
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
                        int tint=arena.Snow?(i==0?0x23354D:i==1?0x345573:0x688CA8):i==0?0x493935:i==1?0x60483D:0x956A47;
                        shapes.Add(new(ring,tint));
                        strokes.Add(new(ring,true,arena.Snow?0x86AFC9:0xC6995E,12));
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
            for(int i=0;i<2;i++)
            {
                var point=Map(BombSite.Area(i).Center);
                int color=game.Bomb.Site==i?0xFF6950:i==0?0xFFBF62:0x75CDED;
                var badge=point+new V(-27,0,0);
                DraftGeometry.AddLine(output,badge,point,color,1.5);
                Square(output,badge,10,color);
                MapIcons.Signal(output,point,8,color,0);
                labels.Add(new(badge+new V(-5,-6,90),BombSite.Key(i),15,0x081423));
            }
        }
        else
        {
            Recon.Shade(output,game.Sight,Map,25,coast:Terrain.Coast);
            Terrain.Coast?.Outline(output,Map,1.4);
            if(game.Calls.Radar is {Online:true} wave)
            {
                int tint=wave.Scanning?0x65FBD2:0xA9CBDA;
                var west=Map(new V(TacticalView.West,TacticalView.South,0));
                var east=Map(new V(TacticalView.East,TacticalView.North,0));
                PortHud.Box(output,west.X,west.Y-28,east.X-west.X,28,0x0C1B29);
                string message=wave.Scanning?game.Language.Pick("РАЗВЕДКА   /   ОБЗОР","RECON   /   SCANNING"):
                    game.Language.Pick("РАЗВЕДКА   /   ","RECON   /   ")+Math.Ceiling(wave.Next)+game.Language.Pick(" с"," s");
                labels.Add(new(new(west.X+12,west.Y-22,90),message,15,tint));
                if(wave.Scanning)
                {
                    double f=(CallRules.ScanPeriod-wave.Next)/CallRules.ScanDuration;
                    PortHud.Box(output,west.X+(east.X-west.X)*f,west.Y,2,east.Y-west.Y,tint);
                }
            }
            foreach(var pass in game.Incoming)
            {
                var a=Map(pass.From);var b=Map(pass.To);
                int warning=pass.Side==(game.PlayerTeam==Team.T?1:-1)?0xFFCE73:0xFF735A;
                if(pass.Line)DraftGeometry.AddLine(output,a,b,warning,2);
                MapIcons.Signal(output,Map(pass.Impacts[pass.Done]),7,warning,game.Time);
            }
            foreach(var m in game.Yards)
            {
                var q=Map(m.Point);
                Square(output,q,7,0x0F1E2B);
                int color=m.Owner==0?0xFFD19D:Banner.Owner(m.Owner);
                labels.Add(new(q+new V(-4,-5,90),"M",12,color));
                if(m.Hull>0)DraftGeometry.AddLine(output,q+new V(-6,-7,0),q+new V(6,-7,0),color,2);
                else if(m.Wrecked)
                {
                    Square(output,q+new V(-5,-7,0),1.2,0xFF8259);
                    Square(output,q+new V(5,-7,0),1.2,0xFF8259);
                }
                if(m.Disputed)MapIcons.Signal(output,q,8,0xFF8259,game.Time);
            }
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
                Square(output,pos,5,c);
                pos=Map(Strongholds.Core(b.East));
                MapIcons.Crystal(output,pos,4,c);
                if(b.East==game.Economy.Home.East&&b.Alert)MapIcons.Signal(output,pos,9,0xFF7044,game.Time);
            }
        }
        foreach (var actor in game.Actors)
            if(actor.Fall==0&&(actor.IsCt==(game.PlayerTeam==Team.CT)||(!game.Bomb.Enabled&&actor.Veil<.6&&game.Seen(actor.Eye))))
            {
                var point=Map(actor.Eye);
                if(!game.Bomb.Enabled&&actor.IsCt==game.Economy.Home.East&&actor.Class is Specialty.Engineer or Specialty.Medic or Specialty.Mechanic)
                    MapIcons.Badge(output,point,5.6,actor.Class);
                else MapIcons.Infantry(output,point,3.5,Banner.Color(actor.IsCt));
            }
        if(game.Bomb.Enabled)foreach(var sight in game.Bomb.Sightings)
            MapIcons.Contact(output,Map(sight.Position),sight,game.Time,6);
        V position=Map(game.PlayerEye);
        if(!game.Bomb.Enabled)
        {
            foreach(var crate in game.Front.Crates??Array.Empty<CacheBox>())
                if(crate.East==game.Economy.Home.East)MapIcons.Stock(output,MapIcons.StockPosition(output,crate.Ground,crate.Health,game.Sectors,Map,true),crate,game.Time,5.3);
            void Icon(BaseView b,bool ours)
            {
                if(b.Unit==0||!ours&&!game.Seen(b.Position))return;
                var point=Map(b.Position)+MapIcons.Offset(b,game.Sectors)*.49;
                bool driving=ours&&game.Drive.Active&&b.VehicleId==game.Economy.Home.VehicleId;
                MapIcons.Vehicle(output,point,9.3,b.Unit,Banner.Color(b.East),b.Vacant,driving);
                if(driving)position=point;
            }
            foreach(var unit in game.OtherVehicles)Icon(unit,unit.East==game.Economy.Home.East);
            Icon(game.Economy.Rival,false);
            Icon(game.Economy.Home,true);
            if(game.Cruiser is {} ship)
            {
                bool ally=ship.Side==(game.PlayerTeam==Team.T?1:-1);
                int color=ally?0x66F4D6:0xFF8869;
                var bottom=Map(new V(TacticalView.West,TacticalView.South,0));
                double left=bottom.X,y=bottom.Y-(game.Calls.Radar.Online?28:0)-46;
                double width=Map(new V(TacticalView.East,TacticalView.South,0)).X-left;
                MapIcons.Cruiser(output,Map(ship.Pose(game.Time).Center),9,ship.Side<0,color);
                PortHud.Box(output,left,y,width,46,0x0C1B29);
                PortHud.Box(output,left+10,y+6,width-20,5,0x284458);
                if(ship.Hull>0)PortHud.Box(output,left+10,y+6,(width-20)*ship.Hull/CruiserView.Armor,5,color);
                string name=Combat.ChassisName(5,ship.Side<0,game.Language);
                labels.Add(new(new(left+11,y+20,90),name,15,color));
                labels.Add(new(new(left+114,y+20,90),ship.Hull>0?ship.Hull+" HP":game.Language.Pick("СБИТ","DOWN"),15,color));
                labels.Add(new(new(left+width-59,y+20,90),Math.Ceiling(ship.Remaining(game.Time))+game.Language.Pick(" с"," s"),15,0xEFF8FF));
            }
        }
        foreach(var actor in game.Actors)
            if(actor.Aid.Open&&actor.IsCt==(game.PlayerTeam==Team.CT))AidHud.OnMap(output,labels,actor,Map(actor.Eye),true);
        if(!game.Bomb.Enabled&&game.Field.Ping is {} pin)Waypoint.Draw(output,Map(pin),game,6);
        V forward=new(Math.Sin(game.PlayerYaw),Math.Cos(game.PlayerYaw),0);
        V right=new(forward.Y,-forward.X,0);
        if(game.Drive.Active)
        {
            output.Add(new(new[]{position+forward*21,position+forward*14+right*4,position+forward*14-right*4},0xFFFFFF));
            return;
        }
        output.Add(new(new[] { position+forward*11,position-forward*6+right*6,position-forward*6-right*6 },0xFFFFFF));
        if(game.Bomb.Marker is {} charge)MapIcons.Charge(output,Map(charge),game.Bomb.State,game.Time,1);
    }

    public void AddTo(List<ScreenPolygon> output, List<ScreenLabel> text, List<ScreenStroke> lines, UiLanguage language = UiLanguage.Russian)
    {
        output.AddRange(shapes);
        lines.AddRange(strokes);
        foreach (var label in labels)
        {
            var caption=language.Pick(label.Russian,label.English);
            text.Add(new ScreenLabel(label.Position-new V(caption.Length>2?caption.Length*4.2:0,0,0),caption,15,0xC2DAEB));
        }
    }
}
