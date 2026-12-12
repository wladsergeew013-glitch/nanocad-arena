using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using CadDustLab;

const double dt = .025;
var assembly = typeof(Scene).Assembly;
Require(assembly.GetManifestResourceNames().ToHashSet().SetEquals(new[]
{
    "Docs.AUTHORS.md", "Docs.LICENSE.txt", "Docs.LICENSE-INTERCEPT.txt", "Docs.THIRD-PARTY.txt",
    "CadDustLab.amber-plan-vectors.json", "CadDustLab.amber-scene.json",
    "CadDustLab.plan-vectors.json", "CadDustLab.scene.json"
}), "The module must carry both original maps and plans");
Require(assembly.GetName().Version == new Version(0, 3, 1, 0), "Expected release version 0.3.1");
using (var pe = new PEReader(File.OpenRead(assembly.Location)))
{
    var metadata = pe.GetMetadataReader();
    var calls = metadata.MemberReferences.Select(h => metadata.GetString(metadata.GetMemberReference(h).Name)).ToHashSet();
    Require(calls.Contains("GetSystemVariable") && !calls.Contains("TryGetSystemVariable"),
        "nanoCAD 26.0.7476 shows a modal API Logger for TryGetSystemVariable");
}
var scene = Scene.Load(ArenaDefinition.RelayYard);
var court = Scene.Load(ArenaDefinition.AmberCourt);

CheckSpawnsAndNavigation(scene);
CheckSpawnsAndNavigation(court);
Require(scene.Trace(new(260, 538, 64), new(480, 538, 64)) is > .20 and < .26, "Solid wall occludes shots");
Require(scene.Trace(new(601, 565, 64), new(714, 565, 64)) > .999, "Main arch has an open passage");
Require(scene.Trace(new(601, 565, 195), new(714, 565, 195)) is > .20 and < .30, "Arch overhead is solid");
Require(court.Trace(new(472, 330, 64), new(570, 330, 64)) is > .45 and < .53, "Amber Court wall blocks shots");
Require(court.Trace(new(780, 218, 64), new(940, 218, 64)) > .999, "The long gallery arch is open");
Require(court.Trace(new(680, 901, 64), new(810, 901, 64)) > .999, "The side passage arch is open");
Require(court.Trace(new(780, 218, 193), new(940, 218, 193)) is > .33 and < .36, "Gallery arch lintel blocks shots");

var player = new Player(scene);
var match = new Combat(scene, rounds: true);
match.RestartRound(player);
Require(match.Bots.Count == 9 && match.Bots.Count(b => b.Enemy) == 5, "Default is five per side including the player");
match.SetBotCount(3, player);
Require(match.Bots.Count == 3 && match.Bots.Count(b => b.Enemy) == 2, "2v2 can be selected");
match.ChangeTeam(Team.CT, player);
Require(match.Bots.Count(b => b.Enemy) == 2 && player.Eye.X > 1416, "Team selection relocates player and balances bots");
Require(match.Money == Combat.StartMoney && !match.CanMove, "Round starts with buy time and economy");
var primary = Combat.Catalog.First(w => w.Id == "tmp");
Require(!match.Buy(Combat.Catalog.First(w => w.Id == "awp")), "Unaffordable purchase rejected");
Require(match.Buy(primary) && match.Weapon == primary, "Purchase equips affordable weapon");
Require(match.BuyAmmo(true), "Can purchase reserve ammo during warmup");

var movement = new Player(scene);
movement.Place(scene, new V(260, 538, 64), Math.PI / 2);
for (int i = 0; i < 80; i++)
    movement.Move(scene, 1, 0, false, dt);
Require(movement.Eye.X is > 280 and < 296.02 && movement.BlockedSteps > 0, "Player cannot walk through the wall");
movement.Place(scene, new V(601, 565, 64), Math.PI / 2);
for (int i = 0; i < 22; i++)
    movement.Move(scene, 1, 0, false, dt);
Require(movement.Eye.X > 681 && movement.Eye.X < 714, "Player can walk through the arch");
movement.Move(scene, 0, 0, false, dt, duck: true);
Require(movement.Crouched && movement.Eye.Z < 40, "Crouch lowers the camera");
movement.Move(scene, 0, 0, false, dt, jump: true);
Require(movement.JumpCount == 1 && movement.Eye.Z > 60, "Jump and standing collision work");

CheckBotRounds(scene);
CheckBotRounds(court);
CheckCourtSettings(scene, court, primary);

// Cover player hit detection, purchases outside the spawn zone, and round scoring.
player = new Player(scene);
match = new Combat(scene, rounds: true);
match.RestartRound(player);
match.SetBotCount(3, player);
foreach (var bot in match.Bots) bot.NextShot = double.PositiveInfinity;
Advance(match, player, Combat.WarmupDuration + .05);
player.Place(scene, new V(993, 550, 64));
match.Step(dt, player, default);
Require(!match.Buy(primary), "Buy outside spawn area rejected");
var subject = match.Bots.First(b => b.Enemy);
subject.Eye = new V(993, 634, 64.02);
Require(match.Fire(player.Camera) && match.Hits > 0 && match.Ammo == match.Weapon.Magazine - 1, "Player shot hits a visible opponent and spends ammo");
match.Reload();
Advance(match, player, match.Weapon.Reload + .1);
Require(match.Ammo == match.Weapon.Magazine, "Reload refills the magazine from reserve");
for (int round = 1; round <= Combat.WinsToFinish; round++)
{
    Advance(match, player, match.FreezeRemaining + .05);
    foreach (var enemy in match.Bots.Where(b => b.Enemy)) { enemy.Health = 0; enemy.DeadAt = match.Time; }
    match.Step(dt, player, default);
    Require(match.TWins == round && match.RoundResult.Length > 0, "Eliminated team awards one win");
    Advance(match, player, Combat.ResultDuration + .1);
}
Require(match.MatchComplete && match.RoundNumber == Combat.WinsToFinish, "Match ends on its fifth win");
match.RestartRound(player, manual: true);
Require(!match.MatchComplete && match.RoundNumber == 1 && match.TWins == 0, "F5 can start a fresh match");

var camera = new CameraPose(new V(483, 581, 64.02), Math.PI / 2, .15);
var snapshot = match.Snapshot() with
{
    Weapon = Combat.Catalog.First(w => w.Id == "ak47"), Freeze = 0, Remaining = 71,
    Ammo = 23, Reserve = 46, Notice = "", Round = 3, TWins = 1, CtWins = 1,
    Actors = new[]
    {
        new ActorView(1, new V(592, 626, 64.02), false, .24, 0, false) { Heading = 1.6, Speed = 130 },
        new ActorView(2, new V(709, 540, 64.02), true, .22, 0, false) { Heading = -1.6, Speed = 123 },
        new ActorView(3, new V(678, 605, 64.02), true, .19, 0, false) { Heading = -1.6, Speed = 48 }
    }
};
scene.DetailedLinework = true;
var preview = scene.Render(0, camera, snapshot);
Require(preview.VisibleFaces > 8 && preview.Polygons.Count > 80, "3D view contains projected geometry");
CheckBatch(VectorBatch.Build(preview));
CheckBatch(VectorBatch.Build(scene.Render(0, camera, snapshot with
{
    Scoped = true, Fov = 40, Weapon = Combat.Catalog.First(w => w.Id == "scout")
})));
CheckBatch(VectorBatch.Build(scene.Render(0, camera, snapshot with { Flash = true, Reload = .5 })));
var plan = scene.Render(0, camera, snapshot with { Dead = true, SpectatorMode = 2 });
Require(plan.Labels.Any(label => label.Text.Contains("ГАЛЕРЕЯ")) && plan.Strokes.Count > 12, "Original plan and callouts render");
CheckBatch(VectorBatch.Build(plan));
if (args.Length != 0)
{
    var directory = Directory.CreateDirectory(args[0]);
    var title = court.Arena.Name(snapshot.Language).ToUpperInvariant();
    SavePlan(court.Arena, Path.Combine(directory.FullName, "AmberCourt-map.png"));
    var courtCamera = new CameraPose(new V(674, 223, 64.02), 1.63, .07);
    var courtSnapshot = snapshot with
    {
        Actors = new[]
        {
            new ActorView(1, new V(761, 261, 64.02), false, .24, 0, false) { Heading = 1.6, Speed = 130 },
            new ActorView(2, new V(929, 197, 64.02), true, .22, 0, false) { Heading = -1.6, Speed = 123 },
            new ActorView(3, new V(964, 246, 64.02), true, .19, 0, false) { Heading = -1.6, Speed = 48 }
        }
    };
    var courtFrame = court.Render(0, courtCamera, courtSnapshot);
    Require(courtFrame.VisibleFaces > 10 && courtFrame.Polygons.Count > 80, "Amber Court fast frame contains 3D geometry");
    CheckBatch(VectorBatch.Build(courtFrame));
    var courtPlan = court.Render(0, courtCamera, courtSnapshot with { Dead = true, SpectatorMode = 2 });
    Require(courtPlan.Labels.Any(label => label.Text == "ДЛИННАЯ ГАЛЕРЕЯ")
        && courtPlan.Labels.Any(label => label.Text.StartsWith(title)), "Amber Court uses its own plan and labels");
    CheckBatch(VectorBatch.Build(courtPlan));
    var scoreboard = court.Render(0, courtCamera, courtSnapshot with { Language = UiLanguage.English, Score = true });
    Require(scoreboard.Labels.Any(label => label.Text == "AMBER COURT / SCOREBOARD"), "Amber Court scoreboard has the selected arena's name");
    SaveFrame(courtFrame, Path.Combine(directory.FullName, "AmberCourt-preview.png"),
        $"КОНТУР 26 / {title}     F6 / Esc  ПАУЗА     B  ЗАКУПКА     Tab  СЧЁТ");
    Benchmark(court, courtSnapshot, detailed: false);
    Benchmark(court, courtSnapshot, detailed: true);
}

Benchmark(scene, snapshot, detailed: false);
Benchmark(scene, snapshot, detailed: true);
Console.WriteLine($"CONTOUR 26 CHECKS PASSED. Relay Yard has {scene.FaceCount} faces and {scene.Navigation.Areas.Count} nav areas. " +
    $"Amber Court has {court.FaceCount} faces and {court.Navigation.Areas.Count} nav areas.");

static void Benchmark(Scene scene, CombatSnapshot snapshot, bool detailed)
{
    var navPoints = scene.Navigation.Areas.Values.Where((_, i) => i % 9 == 0).Select(a => a.Center).ToArray();
    scene.DetailedLinework = detailed;
    var times = new double[480];
    long polygons = 0, chunks = 0;
    for (int i = -48; i < times.Length; i++)
    {
        int index = i + 48;
        var view = new CameraPose(navPoints[index % navPoints.Length], index * .789, Math.Sin(index * 2.7) * .2);
        long start = Stopwatch.GetTimestamp();
        var frame = scene.Render(0, view, snapshot);
        var batch = VectorBatch.Build(frame);
        if (i < 0) continue;
        times[i] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        polygons += frame.Polygons.Count;
        chunks += batch.Chunks.Length;
    }
    Array.Sort(times);
    Console.WriteLine($"{scene.Arena.Name(UiLanguage.English)}, {(detailed ? "detailed" : "fast")}: 480 frames, p50 {times[240]:F3} ms, " +
        $"p95 {times[456]:F3} ms, {polygons / 480.0:F1} polygons and {chunks / 480.0:F1} CAD batches per frame.");
}

static void CheckSpawnsAndNavigation(Scene scene)
{
    Require(scene.FaceCount > 80 && scene.LetteringMarkCount > 0, "World surfaces and authored wall lettering loaded");
    var spawns = scene.TerroristSpawns.Concat(scene.CounterSpawns).ToArray();
    Require(scene.TerroristSpawns.Length == 5 && scene.CounterSpawns.Length == 5 && spawns.Distinct().Count() == 10,
        "Five distinct places for each team");
    foreach (var spawn in spawns)
    {
        Require(scene.CanOccupy(spawn) && scene.Contents(spawn) == -1, "Spawn must be empty and walkable");
        Require(Math.Abs(scene.GroundNear(spawn).Z - 64) < .1, "Spawn has a floor");
    }

    foreach (var spawn in scene.TerroristSpawns)
    foreach (var goal in scene.CounterSpawns)
    {
        var route = scene.Navigation.Path(spawn, goal);
        Require(route.Count > 10, "Nav data connects every pair of opposing spawns");
        V previous = spawn;
        foreach (var waypoint in route.Append(goal))
        {
            Require(scene.CanOccupy(waypoint), $"Bot waypoint is in a wall {waypoint}");
            Require(scene.Trace(previous, waypoint) > .999, $"Bot route crosses a solid at {previous} -> {waypoint}");
            previous = waypoint;
        }
    }
}

static void CheckBotRounds(Scene scene)
{
    var player = new Player(scene);
    var match = new Combat(scene, rounds: true);
    match.RestartRound(player);
    int naturallyResolved = 0, lastRoundAwarded = 0;
    double traveled = 0;
    for (int i = 0; i < 16000 && naturallyResolved < 4; i++)
    {
        match.Step(dt, player, default);
        foreach (var bot in match.Bots)
        {
            traveled = Math.Max(traveled, (bot.Eye - bot.Home).Length);
            if (i % 41 == 0) Require(scene.CanOccupy(bot.Eye), $"Bot left walkable space at {bot.Eye}");
        }
        if (match.RoundResult.Length > 0 && lastRoundAwarded != match.RoundNumber)
        {
            naturallyResolved++;
            lastRoundAwarded = match.RoundNumber;
            Console.WriteLine($"{scene.Arena.Name(UiLanguage.English)} round {match.RoundNumber} at {match.Time:F1}s: {match.RoundResult}, " +
                $"remaining {match.Remaining:F1}s, bot kills {match.Bots.Sum(b => b.Kills)}");
        }
    }
    Require(naturallyResolved == 4 && traveled > 625 && match.Bots.Sum(b => b.Kills) >= 5,
        "Bots travel, fight and complete four rounds");
}

static void CheckCourtSettings(Scene relay, Scene court, WeaponSpec primary)
{
    var player = new Player(court);
    var fresh = new Combat(court, rounds: true);
    fresh.RestartRound(player);
    Require(fresh.Bots.Count == 9 && fresh.Bots.Count(b => b.Enemy) == 5 && player.Eye.X < 312, "Amber Court starts at five per side");
    Require(fresh.Buy(primary), "Shopping works at the west base of Amber Court");

    var previousPlayer = new Player(relay);
    var previous = new Combat(relay, rounds: true);
    previous.RestartRound(previousPlayer);
    previous.ChangeTeam(Team.CT, previousPlayer);
    previous.SetBotCount(3, previousPlayer);
    previous.SetDifficulty(3);
    previous.Step(dt, previousPlayer, new GameInput(Actions: new[] { 'H', '3', '4', '2' }.Select(c => (int)c).ToArray()));
    const BindingFlags internalInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    var settings = typeof(Combat).GetProperty("Preferences", internalInstance)!.GetValue(previous);
    var constructor = typeof(Combat).GetConstructors(internalInstance).Single();
    var match = (Combat)constructor.Invoke(new[] { court, (object)true, settings });
    match.RestartRound(player);
    Require(match.Bots.Count == 3 && match.Bots.Count(b => b.Enemy) == 2 && player.Eye.X is > 1210 and < 1416,
        "Changing map preserves side and 2v2 composition at the new east spawn");
    Require(match.InterfaceSize == 2 && match.Difficulty == 3 && !match.TeamColorOutlines, "Changing map preserves player preferences");
    Require(match.Buy(primary), "Shopping works at the new east base");
    player.Place(court, new V(851, 506, 64), 1.5);
    match.Step(dt, player, default);
    Require(!match.BuyAmmo(true), "Purchase outside both new bases rejected during warmup");
}

static void Advance(Combat round, Player player, double seconds)
{
    for (int i = 0; i < Math.Ceiling(seconds / dt); i++) round.Step(dt, player, default);
}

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

static void SavePlan(ArenaDefinition arena, string path)
{
    var plan = new PlanDrawing(arena);
    var shapes = new List<ScreenPolygon>();
    var captions = new List<ScreenLabel>();
    var strokes = new List<ScreenStroke>();
    plan.AddTo(shapes, captions, strokes);
    captions.Add(new ScreenLabel(new V(-720, 355, 90), "ЯНТАРНЫЙ ДВОР / ПЛАН АРЕНЫ", 28, 0xDCEEEF));
    SaveFrame(new Frame(shapes, default, 0, 0) { Labels = captions, Strokes = strokes }, path, "КОНТУР 26");
}

static void SaveFrame(Frame frame, string path, string hud)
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
    var bar = new Rectangle(0, 0, 1280, 38);
    using (var blue = new SolidBrush(Ink(0x0C161D))) graphics.FillRectangle(blue, bar);
    foreach (var label in frame.Labels.Append(new ScreenLabel(new V(-775, 417, 90), hud, 19, 0xDCEEEF)))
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

