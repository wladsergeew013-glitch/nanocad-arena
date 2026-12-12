using CadDustLab;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

const double dt = .025;
var scene = Scene.Load(ArenaDefinition.Port);
var assembly = typeof(Scene).Assembly;
Require(assembly.GetManifestResourceNames().OrderBy(x=>x).SequenceEqual(new[] { "Intercept.plan.json", "Intercept.port.json" }),
    "Port geometry and plan are self-contained");
Require(!assembly.GetReferencedAssemblies().Any(a=>a.Name=="Contour26"), "No runtime reference to the first plugin");
Require(scene.LetteringMarkCount > 0 && scene.FaceCount > 100, "Port landmarks");
var spawns = scene.CounterSpawns.Concat(scene.TerroristSpawns).ToArray();
Require(spawns.Length == 16 && spawns.Distinct().Count() == 16, "Both teams have unique spawns");
foreach (var spawn in spawns)
{
    Require(scene.CanOccupy(spawn), "Spawn clearance");
    foreach(int site in new[]{0,1})
    {
        var terminal = new TerminalState(site,0,0,Occupancy.Empty);
        for(int slot=1;slot<=5;slot++)
        {
            var destination = terminal.Station(slot);
            var path = scene.Navigation.Path(spawn,destination);
            Require(path.Count > 10, "Path to terminal slot");
            var previous = spawn;
            foreach(var point in path.Append(destination))
            {
                Require(scene.CanOccupy(point) && scene.Trace(previous,point)>.999, $"Portal at {point} blocked from {previous}");
                previous = point;
            }
        }
    }
}
Console.WriteLine($"Port 17: {scene.FaceCount} faces, {scene.Navigation.Areas.Count} areas, 160 spawn / terminal routes");
var player = new Player(scene);
var game = new Combat(scene,true);
game.RestartRound(player);
var lobby = game.Snapshot();
Require(game.Bots.Count == 9 && game.Terminal.Key=="A" && game.Money==Combat.StartMoney, "Opening round");
var origin = player.Camera;
foreach(var item in Combat.Catalog.Where(w=>w.CustomRule is not null))
{
    var trial=new Combat(scene,true);
    trial.RestartRound(player);
    trial.Step(dt,player,new GameInput(Actions:new[]{(int)'B','0'+item.Category,'0'+item.MenuSlot}));
    Require(trial.Weapon==item && trial.Money==Combat.StartMoney-item.Price && !trial.MenuOpen,"Shop route for "+item.Id);
    Require(trial.BuyAmmo(item.Category!=1) && trial.Reserve>0,"Ammo for "+item.Id);
    foreach(var bot in trial.Bots)bot.NextShot=double.PositiveInfinity;
    for(int tick=0;tick<325;tick++)trial.Step(dt,player,default);
    Require(trial.Fire(player.Camera) && trial.Ammo==item.Magazine-1,"Fire "+item.Id);
    trial.Reload();
    for(int tick=0;tick<(item.Reload+.2)/dt;tick++)trial.Step(dt,player,default);
    Require(trial.Ammo==item.Magazine,"Reload "+item.Id);
    if(item.Id=="orion")
    {
        trial.ToggleScope();
        Require(trial.Fov==48,"First Orion zoom");
        trial.ToggleScope();
        Require(trial.Fov==20,"Second Orion zoom");
    }
    Require(trial.DropCurrent() && trial.Drops.Any(d=>d.Weapon==item.Id),"Drop "+item.Id);
}
Console.WriteLine("All four new items passed purchase, ammo, firing, reload and drop checks.");
game.Step(dt,player,new GameInput(Actions:new int[]{'B','9'}));
Require(game.Armor==100 && game.Reserve==70 && game.Weapon.Name=="STRUT R35" &&
    game.Money==Combat.StartMoney-Combat.KitPrice && !game.MenuOpen,"Quick kit");
game.Step(dt,player,new GameInput(Actions:new int[]{'B','9'}));
Require(game.Money==Combat.StartMoney-Combat.KitPrice,"Occupied primary slot prevents a second charge");
game.CloseMenu();
game.SetBotCount(3,player);
Require(game.Bots.Count(b=>b.Enemy)==2, "2v2 balance");
game.ChangeTeam(Team.CT,player);
Require(player.Eye.X>1400 && game.Buy(Combat.Catalog.First(w=>w.Id=="m4a1")), "Change team and purchase at base");
game.ChangeTeam(Team.T,player);
game.SetBotCount(1,player);
var opposing = game.Bots.Single();
var center = game.Terminal.Center;
player.Place(scene,center);
opposing.NextShot = double.PositiveInfinity;
void ForceLocation(V point)
{
    opposing.Eye = point;
    game.Step(dt,player,default);
}
var away = new V(1180,403,64.03);
while(game.FreezeRemaining>dt) ForceLocation(away);
Require(game.Terminal.West < .001, "Warmup cannot score");
for(int i=0;i<175;i++) ForceLocation(away);
var before = game.Terminal.West;
for(int i=0;i<80;i++) ForceLocation(center+new V(65,0,0));
Require(Math.Abs(game.Terminal.West-before)<.001 && game.Terminal.Occupancy == Occupancy.Contested,
    "Contested control pauses the clock");
for(int i=0;i<745;i++) ForceLocation(away);
Require(game.Terminal.Complete && game.TWins==1 && opposing.Alive, "Control beats a surviving opponent");
for(int i=0;i<165;i++) game.Step(dt,player,default);
Require(game.RoundNumber==2 && game.Terminal.Key=="B" && game.Terminal.West==0, "Swap terminal and reset clocks");
opposing.NextShot = double.PositiveInfinity;
for(int i=0;i<1320&&game.RoundResult.Length==0;i++) ForceLocation(game.Terminal.Center);
Require(game.Terminal.Complete && game.CtWins==1 && !game.Dead, "Opponent control");
game = new Combat(scene,true);
game.RestartRound(player);
game.SetBotCount(1,player);
opposing = game.Bots.Single();
opposing.NextShot = double.PositiveInfinity;
for(int i=0;i<3200 && game.RoundResult.Length==0;i++) ForceLocation(away);
Require(game.RoundResult=="НИЧЬЯ" && game.Remaining==0, "Timeout draw with equal control and team size");
game = new Combat(scene,true);
game.RestartRound(player);
int ended = 0, controlled = 0;
double movement = 0;
var visited = new HashSet<int>();
var samples = new List<(CameraPose Camera, CombatSnapshot State)>();
for(int tick=0;tick<28000 && !game.MatchComplete;tick++)
{
    game.Step(dt,player,default);
    if(game.Terminal.Occupancy!=Occupancy.Empty)visited.Add(game.Terminal.Index);
    if(tick%23==0)
    {
        foreach(var bot in game.Bots)
        {
            movement=Math.Max(movement,(bot.Eye-bot.Home).Length);
            Require(scene.CanOccupy(bot.Eye), "Bot left the port");
        }
        var leader=game.Bots.FirstOrDefault(b=>b.Alive);
        if(leader is not null && game.CanFight)
        {
            var camera=new CameraPose(leader.Eye,leader.Heading,.04);
            var state=game.Snapshot();
            samples.Add((camera,state with { Actors=state.Actors.Where(a=>a.Id!=leader.Id).ToArray(),
                PlayerEye=leader.Eye,PlayerYaw=leader.Heading,PlayerTeam=leader.IsCt?Team.CT:Team.T }));
        }
    }
    if(game.RoundResult.Length>0 && ended!=game.RoundNumber)
    {
        ended=game.RoundNumber;
        if(game.Terminal.Complete)controlled++;
        Console.WriteLine($"Round {ended}, {game.Terminal.Key}: {game.Terminal.West:F1} / {game.Terminal.East:F1} s, " +
            $"score {game.TWins}:{game.CtWins}, {game.Remaining:F1} s remaining");
    }
}
Require(game.MatchComplete && movement>540 && visited.Count==2 && game.Bots.Sum(b=>b.Kills)>0,
    "AI reaches both zones and ends the series");
Console.WriteLine($"AI match completed. {controlled} captures, {game.Bots.Sum(b=>b.Kills)} eliminations.");
game.RestartRound(player,true);
Require(game.RoundNumber==1 && game.TWins+game.CtWins==0 && game.Terminal.Key=="A","New series");
var cameraPreview = new CameraPose(new V(630,427,64.03),2.06,.115);
var snapshot = lobby with
{
    Weapon = Combat.Catalog.First(w=>w.Id=="kite"), Freeze=0, Remaining=45,
    Ammo=23, Reserve=57, Notice="", Round=3, TWins=1, CtWins=1, Health=82, Armor=65, Money=1250,
    PlayerEye=cameraPreview.Eye, PlayerYaw=cameraPreview.Yaw,
    Terminal=new(0,5.3,2.1,Occupancy.Contested),
    Actors=new[]
    {
        new ActorView(1,new V(827,424,64.03),false,.38,0,false){Heading=2.85,Speed=112},
        new ActorView(2,new V(974,331,64.03),true,.58,0,false){Heading=-1.24,Speed=94},
        new ActorView(3,new V(896,269,64.03),true,.21,0,false){Heading=-1.02,Speed=78}
    }
};
var play = scene.Render(0,cameraPreview,snapshot);
var start = scene.Render(0,origin,lobby with{Paused=true});
Require(play.Labels.Any(l=>l.Text=="СПОРНАЯ ЗОНА") && start.Labels.Any(l=>l.Text=="ПЕРЕХВАТ"),"Overlay labels");
CheckBatch(VectorBatch.Build(play));
CheckBatch(VectorBatch.Build(start));
foreach(var language in new[]{UiLanguage.Russian, UiLanguage.English})
foreach(var state in new[] { lobby, snapshot with { Menu=0 }, snapshot with { Menu=6 },
    snapshot with { Score=true }, snapshot with { Dead=true,SpectatorMode=2 }, snapshot with { Flash=true },
    snapshot with { Scoped=true,Fov=40,Weapon=Combat.Catalog.First(w=>w.Id=="scout") } })
    CheckBatch(VectorBatch.Build(scene.Render(0,cameraPreview,state with{Language=language})));
if(args.Length>0)
{
    Directory.CreateDirectory(args[0]);
    SaveFrame(play,Path.Combine(args[0],"Intercept-play.png"));
    var flagCam=new CameraPose(new V(1000,495,72),-2.37,.03);
    var defended=snapshot with{
        Time=8.24,Terminal=new(0,7.6,3.8,Occupancy.Contested),
        PlayerEye=flagCam.Eye,PlayerYaw=flagCam.Yaw,
        Field=new(false,default,null,1640,-1,-1,205,1.08,0),
        Economy=new(new(false,2,2,1,65,0,default,0),new(true,1,1,0,10,0,default,0),1),
        Events=new[]{new Dispatch(7,0,1,false,"KITE 24"),new Dispatch(8,3,7,true,"DELTA")},
        Trails=new[]{new Trail(new V(865,337,53),new V(981,361,46),8.18,0x68FAE2)},
        Actors=new[]{
            new ActorView(2,new V(840,387,64.03),true,.42,0,false){Heading=.9,Speed=95},
            new ActorView(3,new V(936,329,64.03),true,.6,0,false){Heading=.23,Speed=125},
            new ActorView(5,new V(812,272,64.03),true,.77,0,false){Heading=1.2,Speed=125},
            new ActorView(4,new V(922,420,64.03),false,.6,1,false){Heading=2.8}
        }
    };
    var flagFrame=scene.Render(0,flagCam,defended);CheckBatch(VectorBatch.Build(flagFrame));
    SaveFrame(flagFrame,Path.Combine(args[0],"fort.png"));
    SaveFrame(start,Path.Combine(args[0],"Intercept-start.png"));
    foreach(var item in Combat.Catalog)
    {
        var state=snapshot with {Weapon=item,Ammo=item.Magazine,Reserve=Math.Min(57,item.Rule.Ammo.Limit)};
        var modelFrame=scene.Render(0,cameraPreview,state);
        CheckBatch(VectorBatch.Build(modelFrame));
        CheckBatch(VectorBatch.Build(scene.Render(0,cameraPreview,state with{Recoil=.75,Flash=true,MoveSpeed=175,WalkPhase=.22})));
        CheckBatch(VectorBatch.Build(scene.Render(0,cameraPreview,state with{Reload=.5})));
        if(item.CustomRule is not null)SaveFrame(modelFrame,Path.Combine(args[0],item.Id+".png"));
    }
    var detailView=snapshot with { Actors=new[]
    {
        new ActorView(1,new V(742,433,64.03),false,.08,0,false){Heading=-1.05},
        new ActorView(2,new V(766,353,64.03),true,.25,0,false){Heading=-.85,Speed=95},
        new ActorView(3,new V(758,294,64.03),false,.55,0,false){Heading=1.4,Speed=95}
    }};
    SaveFrame(scene.Render(0,cameraPreview,detailView),Path.Combine(args[0],"Intercept-squad.png"));
}
foreach(bool detailed in new[]{false,true})
{
    scene.DetailedLinework=detailed;
    var timings = new double[480];
    int chunks=0, polygons=0;
    for(int i=-100;i<timings.Length;i++)
    {
        var sample=samples[(i+100)%samples.Count];
        var stamp=Stopwatch.GetTimestamp();
        var frame=scene.Render(0,sample.Camera,sample.State);
        var batch=VectorBatch.Build(frame);
        if(i<0)continue;
        timings[i]=(Stopwatch.GetTimestamp()-stamp)*1000.0/Stopwatch.Frequency;
        CheckBatch(batch);
        chunks+=batch.Chunks.Length;
        polygons+=frame.Polygons.Count;
    }
    Array.Sort(timings);
    Console.WriteLine($"{(detailed?"Detail":"Fast")} 480 frames: p50 {timings[240]:F3} ms, p95 {timings[456]:F3} ms, " +
        $"{polygons/480.0:F1} polygons, {chunks/480.0:F1} batches");
}
FieldChecks.Run(scene);
var digest = Replay.Digest();
if (args.Length > 0) File.WriteAllText(Path.Combine(args[0], "replay.txt"), digest);
Console.WriteLine($"DLL replay: {digest}");
Console.WriteLine("INTERCEPT CHECKS PASSED");

static void CheckBatch(VectorBatch batch)
{
    Require(batch.Chunks.Length > 0, "Frame must have at least one valid graphics batch");
    foreach (var chunk in batch.Chunks)
    {
        Require(chunk.Faces.Length == chunk.Colors.Length * 4, "Each triangle in the batch has a color");
        for (int i = 0; i < chunk.Faces.Length; i += 4)
        {
            Require(chunk.Faces[i] == 3, "Faces submitted as triangles");
            for (int j = 1; j < 4; j++) Require((uint)chunk.Faces[i + j] < chunk.Vertices.Length, "Triangle index is inside vertex list");
        }
    }
}

static void SaveFrame(Frame frame, string path)
{
    const float scale = .8f;
    using var bitmap = new Bitmap(1280, 720, PixelFormat.Format24bppRgb);
    using var graphics = Graphics.FromImage(bitmap);
    graphics.SmoothingMode = SmoothingMode.AntiAlias;
    graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    graphics.Clear(Color.FromArgb(12, 22, 29));
    PointF Point(V p) => new((float)(p.X + 800) * scale, (float)(450 - p.Y) * scale);
    Color Ink(int rgb) => Color.FromArgb(unchecked((int)0xFF000000) | rgb);
    foreach (var polygon in frame.Polygons)
    {
        using var brush = new SolidBrush(Ink(polygon.Color));
        graphics.FillPolygon(brush, polygon.Points.Select(Point).ToArray());
    }
    foreach (var stroke in frame.Strokes)
    {
        using var pen = new Pen(Ink(stroke.Color), Math.Max(.7f, stroke.Weight / 27f));
        if (stroke.Closed) graphics.DrawPolygon(pen, stroke.Points.Select(Point).ToArray());
        else graphics.DrawLines(pen, stroke.Points.Select(Point).ToArray());
    }
    foreach (var label in frame.Labels)
    {
        using var brush = new SolidBrush(Ink(label.Color));
        using var font = new Font("Consolas", (float)label.Height * scale, FontStyle.Regular, GraphicsUnit.Pixel);
        var pos = Point(label.Position);
        graphics.DrawString(label.Text, font, brush, pos.X, pos.Y - font.Size, StringFormat.GenericTypographic);
    }
    bitmap.Save(path, ImageFormat.Png);
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
