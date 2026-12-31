using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using CadDustLab;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

const double dt = .025;
if(args.Length>=2&&args[0]=="--scale-test")
{
    ManagedScale.Run(ScaleCase.Parse(args),args[1],CheckBatch);
    return;
}
var scene = Scene.Load(ArenaDefinition.Port);
if(args.Length==3&&args[0]=="--room-test")
{
    var pilot=new Player(scene);
    var session=new Combat(scene,true);
    session.RestartRound(pilot);
    RoomTrial.Run(scene,session,pilot,args[1],args[2]);
    return;
}
if(args.Length==2&&args[0]=="--command-test")
{
    DeskChecks.Run(args[1],(name,frame)=>CheckBatch(VectorBatch.Build(frame)));
    return;
}
if(args.Length==2&&args[0]=="--field")
{
    Directory.CreateDirectory(args[1]);
    FieldChecks.Run(scene);
    VehicleChecks.Run(scene);
    OutfitChecks.Run(args[1],(name,frame)=>CheckBatch(VectorBatch.Build(frame)));
    PreviewChecks.Run(args[1],(name,frame)=>CheckBatch(VectorBatch.Build(frame)));
    AutopilotChecks.Run(args[1],(name,frame)=>CheckBatch(VectorBatch.Build(frame)));
    return;
}
if(args.Length==2&&args[0]=="--ordnance")
{
    // Focused regression path for the managed plug-in. Keep the full replay,
    // rendering benchmarks and the long autonomous battle in the default suite.
    var folder=args[1];
    Directory.CreateDirectory(folder);
    void Capture(string name,Frame frame)
    {
        CheckBatch(VectorBatch.Build(frame));
        SaveFrame(frame,Path.Combine(folder,name+".png"));
    }
    GroupChecks.Run(folder,Capture);
    MossChecks.Run(folder,Capture);
    AuroraChecks.Run(folder,Capture);
    AutopilotChecks.Run(folder,Capture);
    File.WriteAllText(Path.Combine(folder,"replay.txt"),Replay.Digest());
    Console.WriteLine("PASS DLL groups, acid, flame, autopilot and replay");
    return;
}
if(args.Length==2&&args[0]=="--squad")
{
    SquadChecks.Run(args[1],(name,frame)=>{
        CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[1],name+".png"));
    });
    return;
}
if(args.Length==2&&args[0]=="--aid-matches"){AidChecks.Matches(args[1]);return;}
if(args.Length==2&&args[0]=="--aid")
{
    AidChecks.Run(args[1],(name,frame)=>{
        CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[1],name+".png"));
    });
    return;
}
if(args.Length==1&&args[0]=="--field"){FieldChecks.Run(scene);VehicleChecks.Run(scene);return;}
if(args.Length==1&&args[0]=="--drivers"){VehicleChecks.Run(scene);return;}
if(args.Length==2&&args[0]=="--art")
{
    Directory.CreateDirectory(args[1]);
    void Art(string name,Frame frame)
    {
        CheckBatch(VectorBatch.Build(frame));
        SaveFrame(frame,Path.Combine(args[1],name+".png"));
    }
    ArtChecks.Run(scene,Art);
    OperationChecks.Run(scene,Art);
    return;
}
var assembly = typeof(Scene).Assembly;
var sampled=(int[])assembly.GetType("CadDustLab.PhysicalInput")!.GetField("Keys",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.GetValue(null)!;
foreach(int key in new int[]{13,'J','K','Z','C','V','X','E','B','R','G','F','T','N','P','M','Y','Q'})Require(sampled.Contains(key)&&KeyActions.IsAction(key),"nanoCAD physical input "+key);
Require(sampled.Contains(4)&&!KeyActions.IsAction(4),"nanoCAD middle button independent of hotkeys");
{
    var t=assembly.GetType("CadDustLab.PhysicalInput")!;
    var capture=Activator.CreateInstance(t,true)!;
    object CallInput(string method,params object[] values)=>t.GetMethod(method,
        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(capture,values)!;
    var keys=new bool[256];
    CallInput("GainFocus",keys,0d);CallInput("Capture",true);
    var methods=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
    int Button(nuint code,bool swapped)=>(int)t.GetMethod("MouseKey",methods)!.Invoke(null,new object[]{code,swapped})!;
    bool Pressed(nuint code)=>(bool)t.GetMethod("MousePressed",methods)!.Invoke(null,new object[]{code})!;
    Require(Button(0x207,false)==4&&Button(0x208,true)==4&&Pressed(0x207)&&!Pressed(0x208)&&
        Button(0x201,true)==2&&Button(0x205,true)==1&&Button(0x20a,false)==0,"nanoCAD mouse message mapping");
    keys[Button(0x207,false)]=Pressed(0x207);CallInput("Sample",keys,2d);
    keys[Button(0x208,false)]=Pressed(0x208);CallInput("Sample",keys,4d);
    bool Middle(double now)
    {
        object state=CallInput("Read",now);
        return (bool)state.GetType().GetProperty("MiddleTap")!.GetValue(state)!;
    }
    Require(Middle(10)&&!Middle(11),"single middle tap between samples");
    keys[4]=true;CallInput("LoseFocus");CallInput("GainFocus",keys,12d);CallInput("Capture",true);
    CallInput("Sample",keys,13d);
    var middleSnapshot=CallInput("Read",14d);
    Require(!((bool[])middleSnapshot.GetType().GetProperty("Held")!.GetValue(middleSnapshot)!)[4],"held middle blocked on resume");
    // Both keys can arrive between two CAD frames. A held key must not
    // reopen the chart when the player confirms the new course.
    keys['M']=true;CallInput("Sample",keys,15d);
    keys['M']=false;keys['K']=true;CallInput("Sample",keys,16d);
    CallInput("Sample",keys,17d);
    var order=CallInput("Read",18d);
    var actions=(int[])order.GetType().GetProperty("Actions")!.GetValue(order)!;
    Require(actions.SequenceEqual(new int[]{'M','K'}),"nanoCAD cruiser course hotkey");
}
using (var pe = new PEReader(File.OpenRead(assembly.Location)))
{
    var md = pe.GetMetadataReader();
    var names = md.MemberReferences.Select(h=>md.GetString(md.GetMemberReference(h).Name)).ToHashSet();
    Require(names.Contains("GetSystemVariable") && !names.Contains("TryGetSystemVariable"), "26.0.7476 API compatibility");
}
Require(assembly.GetManifestResourceNames().ToHashSet().SetEquals(new[] {
    "Docs.AUTHORS.md", "Docs.LICENSE.txt", "Docs.LICENSE-INTERCEPT.txt", "Docs.THIRD-PARTY.txt", "Intercept.glacier-plan.json", "Intercept.glacier.json", "Intercept.foundry-plan.json", "Intercept.foundry.json", "Intercept.plan.json", "Intercept.port.json", "Intercept.review.html", "Intercept.prism.mesh", "Intercept.advisors.mesh", "Intercept.gallery.mesh", "Intercept.falls.json", "Intercept.field-audio.bin", "Radio.Russian" }),
    "Self-contained maps, field audio, radio and license notices");
using (var radio = new System.IO.Compression.ZipArchive(assembly.GetManifestResourceStream("Radio.Russian")!))
{
    Require(radio.GetEntry("lines.json") != null, "Commander cue list");
    using var script = radio.GetEntry("lines.json")!.Open();
    var lines = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>[]>(script)!;
    Require(lines.Length == 2 && lines[0].Count >= 56 && lines[1].Count >= 52, "Both commander scripts");
    for (int side = 0; side < lines.Length; side++)
        foreach (var cue in lines[side])
        {
            var key = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(cue.Value));
            Require(radio.GetEntry(side + "-" + Convert.ToHexString(key))?.Length > 44, "Commander clip " + side + " " + cue.Key);
        }
}
Require(!assembly.GetReferencedAssemblies().Any(a=>a.Name=="Contour26"), "No runtime reference to the first plugin");
Require(scene.LetteringMarkCount > 0 && scene.FaceCount > 100, "Port landmarks");
CheckDemolition();
CheckFolds();
// Operations build live towers. Keep the static portal audit independent of that match.
OperationChecks.Run(Scene.Load(ArenaDefinition.Port));
var ridge=new V(384,-192,64.03);
var crest=scene.GroundNear(ridge with{Z=199});
Require(crest.Z>168&&!scene.CanOccupy(ridge)&&scene.CanOccupy(crest),"Raised ridge has a matching collision hull");
Require(scene.Trace(new V(48,-192,64),new V(808,-192,64))<.8,"Crest blocks sight across the lowlands");
var walker=scene.GroundNear(new V(782,-192,64));
double peakHeight=0;
for(int i=0;i<230;i++)
{
    Require(scene.TryWalk(walker,new V(-3,0,0),out var next,20)&&Math.Abs(walker.Z-next.Z)<5,"Continuous walk across a slope");
    walker=next;peakHeight=Math.Max(peakHeight,walker.Z);
}
Require(peakHeight>170&&walker.Z<108,"Ascent and descent");
Console.WriteLine($"Terrain passed. Peak eye height {peakHeight:F1}");

static void CheckDemolition()
{
    var map=Scene.Load(ArenaDefinition.Foundry);
    Require(map.Arena.Demolition && map.CounterSpawns.Length==8 && map.TerroristSpawns.Length==8,"Foundry spawns");
    foreach(var start in map.CounterSpawns.Concat(map.TerroristSpawns))
    foreach(int i in new[]{0,1})
        Require(map.CanOccupy(start)&&map.Navigation.Path(start,BombSite.Area(i).Center).Count>2,$"Both sites reachable {start} site {i}");
    // Cover the corners, center, and interior of each plant zone at two heights.
    IEnumerable<V> Samples(int site)
    {
        var c=BombSite.Area(site).Center;
        for(int x=-3;x<=3;x++)for(int y=-3;y<=3;y++)for(int h=0;h<2;h++)
            yield return c+new V(x*TerminalState.Radius/3,y*TerminalState.Radius/3,-h*32);
    }
    var a=Samples(0).ToArray();var b=Samples(1).ToArray();
    Require(a.Concat(b).Where(v=>v.Z>205||v.Z>60&&v.Z<72).All(v=>map.CanOccupy(v)),"Plant zone obstructed");
    foreach(var start in a)foreach(var end in b)
        Require(map.Trace(start,end)<.999&&map.Trace(end,start)<.999,"Sightline joins objectives");
    foreach(int side in new[]{-1,1})
    {
        var corridor=new V(side<0?-280:2590,672,64.03);
        foreach(int site in new[]{0,1})
            Require(map.CanOccupy(corridor)&&map.Navigation.Path(corridor,BombSite.Area(site).Center).Count>2,"Rotations via side galleries");
    }
    var highSite=BombSite.Area(0).Center;
    var lowSite=BombSite.Area(1).Center;
    double LengthOf(V start,V target)
    {
        double len=0;
        var path=map.Navigation.Path(start,target);
        foreach(var v in path){len+=(v-start).Length;start=v;}
        return len;
    }
    double transfer=LengthOf(highSite,lowSite);
    Require(transfer>5100&&LengthOf(lowSite,highSite)>5100,"No direct A-B lane");
    foreach(var x in new[]{-144,2832})
    {
        var at=new V(x,0,64.03);
        for(int i=0;i<256;i++)Require(map.TryWalk(at,new V(0,-3,0),out at,20),"Player stair up");
        Require(Math.Abs(at.Z-232)<.2,"Upper platform");
        for(int i=0;i<256;i++)Require(map.TryWalk(at,new V(0,3,0),out at,20),"Player stair down");
        Require(Math.Abs(at.Z-64)<.2,"Lower platform");
    }
    var lower=new V(1536,-388,64.03);var upper=lower+new V(0,0,168);
    Require(map.CanOccupy(lower)&&map.CanOccupy(upper)&&map.Trace(lower,upper)<.9&&LengthOf(lower,upper)>1600,"Separate gallery levels");
    var rotationTime=transfer/221;
    Require(rotationTime+Combat.DefuseTime<Combat.BombTime,"Time to rotate and interact");
    // Exercise the plugin's radar in the autonomous CAD assembly. Only an observed
    // position may survive the carrier moving behind the dividing wall.
    {
        var viewer=new Player(map);
        var radar=new Combat(map,true);
        radar.RestartRound(viewer);radar.ChangeTeam(Team.CT,viewer);radar.SetBotCount(1,viewer);radar.CloseMenu();
        var runner=radar.Bots.Single();
        Require(radar.Money==Combat.OpeningBudget&&runner.Wallet==radar.Money,"Opening parity");
        var originA=BombSite.Area(0).Center;
        viewer.Place(map,originA-new V(85,0,0),Math.PI*.5);
        void Simulate(V position,int ticks)
        {
            for(int j=0;j<ticks;j++)
            {
                runner.Eye=position;runner.NextShot=double.PositiveInfinity;
                radar.Advance(viewer,default,.025);
            }
        }
        Simulate(originA+new V(65,0,0),335);
        var observed=radar.Snapshot().Bomb;
        Require(observed.State==ChargeState.Carried&&observed.Sightings.Length==1&&observed.Sightings[0].Visible&&observed.Progress==0,"Radar contact and private timer");
        Simulate(BombSite.Area(1).Center,9);
        var ghost=radar.Snapshot().Bomb;
        Require(ghost.State==ChargeState.LastSeen&&ghost.Marker==observed.Marker&&ghost.Sightings.Length==1&&
            !ghost.Sightings[0].Visible&&ghost.Sightings[0].Position==observed.Sightings[0].Position&&observed.Sightings[0].Visible,"Stale data has no new coordinates");
        Simulate(runner.Home,170);
        Require(radar.Snapshot().Bomb is {State:ChargeState.Unknown,Marker:null,Sightings.Length:0},"Contact expiry");
        Console.WriteLine("Foundry radar, private timer, opening credits, immutable contact and expiry passed.");
    }
    var guardPlayer=new Player(map);
    var guards=new Combat(map,true);
    guards.RestartRound(guardPlayer);guards.SetBotCount(7,guardPlayer);
    var visited=new HashSet<int>();
    for(int tick=0;tick<1260&&visited.Count<2;tick++)
    {
        foreach(var b0 in guards.Bots)b0.NextShot=double.PositiveInfinity;
        guards.Advance(guardPlayer,default,.025);
        foreach(var unit in guards.Bots.Where(foe=>foe.IsCt))
        {
            int targetSite=BombSite.At(unit.Eye);
            if(targetSite>=0)visited.Add(targetSite);
        }
    }
    Require(visited.Count==2,"Defenders split across levels");
    Console.WriteLine($"Foundry: 19208 blocked sightlines, 2 stairs, balcony and underpass. A to B via gallery {transfer:F0}. Defenders reached both levels.");
    foreach(int index in new[]{0,1})
    {
        var p=new Player(map);
        var m=new Combat(map,true);
        m.RestartRound(p);
        m.SetBotCount(1,p);
        var bot=m.Bots.Single();
        bot.NextShot=double.PositiveInfinity;
        V pad=BombSite.Area(index).Center;
        p.Place(map,pad);
        void StepAt(V spot,bool use)
        {
            bot.Eye=spot;
            m.Step(.025,p,new GameInput{UseHeld=use});
        }
        while(m.FreezeRemaining>0)StepAt(bot.Home,true);
        for(int i=0;i<36;i++)StepAt(bot.Home,true);
        StepAt(bot.Home,false);
        Require(m.Snapshot().Bomb.Progress==0,"Interrupted action resets");
        for(int i=0;i<103;i++)StepAt(bot.Home,true);
        Require(m.Snapshot().Bomb.Site==index&&m.Remaining>Combat.BombTime-1,"Player can choose either objective");
        CheckBatch(VectorBatch.Build(map.Render(m.Time,p.Camera,m.Snapshot())));
        m.HurtPlayer(1000,p);
        for(int i=0;i<(Combat.BombTime+.5)/.025&&m.RoundResult.Length==0;i++)StepAt(index==0?pad:bot.Home,false);
        Require(index==0?m.CtWins==1:m.TWins==1,"Defuse or expiry after attackers lost");
        for(int i=0;i<165;i++)m.Step(.025,p,default);
        Require(m.Snapshot().Bomb.Site==-1&&m.RoundNumber==2,"Fresh objective next round");
    }
    var defender=new Player(map);
    var sim=new Combat(map,true);
    sim.RestartRound(defender);
    sim.ChangeTeam(Team.CT,defender);
    sim.SetBotCount(1,defender);
    var attack=sim.Bots.Single();
    attack.NextShot=double.PositiveInfinity;
    for(int i=0;i<1900&&sim.Snapshot().Bomb.Site==-1;i++)sim.Advance(defender,default,.025);
    int target=sim.Snapshot().Bomb.Site;
    Require(target>=0,"AI can plant without teleporting");
    defender.Place(map,BombSite.Area(target).Center);
    for(int i=0;i<165;i++)sim.Step(.025,defender,new GameInput{UseHeld=true});
    Require(sim.CtWins==1,"Player can defuse");
    Console.WriteLine("Foundry routes, both sites, AI, interruption, timer and defuse passed.");
}

var spawns = scene.CounterSpawns.Concat(scene.TerroristSpawns).ToArray();
Require(spawns.Length == 16 && spawns.Distinct().Count() == 16, "Both teams have unique spawns");
foreach (var spawn in spawns)
{
    Require(scene.CanOccupy(spawn), "Spawn clearance");
    foreach(var destination in Enumerable.Range(0,Sector.Count).Select(Sector.Location).Concat(new[]{Strongholds.Approach(spawn.X<864)}))
    {
        var path = scene.Navigation.Path(spawn,destination);
        Require(path.Count > 1, $"Path from {spawn} to {destination}");
        var previous=spawn;
        foreach(var point in path.Append(destination))
        {
            Require(scene.CanOccupy(point) && scene.Trace(previous,point)>.999, $"Portal at {point} blocked from {previous}");
            previous = point;
        }
    }
}
Console.WriteLine($"Port 17: {scene.FaceCount} faces, {scene.Navigation.Areas.Count} areas, 128 spawn / sector and base routes");
var player = new Player(scene);
var game = new Combat(scene,true);
game.RestartRound(player);
var lobby = game.Snapshot();
Require(game.Bots.Count == 9 && game.Snapshot().Sectors.Length==Sector.Count && game.Money==0 && game.Armor==100 && game.Weapon.Id=="galil" && lobby.Automatic, "Starter loadout and AI economy");
var origin = player.Camera;
var training=Scene.Load(ArenaDefinition.Foundry);
foreach(var item in Combat.Catalog.Where(w=>w.CustomRule is not null))
{
    var trial=new Combat(training,false);
    trial.RestartRound(player);
    trial.Step(dt,player,new GameInput(Actions:new[]{(int)'B','0'+item.Category,'0'+item.MenuSlot}));
    if(item.Id=="salvo")
    {
        // Foundry has no heavy chassis. Both Conquest purchase routes and
        // live shots are covered in StrikeReview and ArsenalChecks.
        Require(!trial.Owns(item.Id)&&trial.Weapon!=item&&trial.Money==Combat.StartMoney&&trial.MenuOpen,
            "No heavy cassette launcher in demolition or training");
        continue;
    }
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
Console.WriteLine("All custom items passed purchase, ammo, firing, reload and drop checks.");
game.Step(dt,player,new GameInput(Actions:new int[]{'B','9'}));
Require(game.Armor==100 && game.Reserve==70 && game.Weapon.Name=="STRUT R35" &&
    game.Money==0 && !game.MenuOpen,"Quick kit");
game.Step(dt,player,new GameInput(Actions:new int[]{'B','9'}));
Require(game.Money==0,"Occupied primary slot prevents a second charge");
game.CloseMenu();
game.SetBotCount(3,player);
Require(game.Bots.Count(b=>b.Enemy)==2, "2v2 balance");
game.ChangeTeam(Team.CT,player);
Require(player.Eye.X>1400 && game.Buy(Combat.Catalog.First(w=>w.Id=="m4a1")), "Change team and purchase at base");
game.ChangeTeam(Team.T,player);
game = new Combat(scene,true);
game.RestartRound(player);
if(args.Length==2&&args[0]=="--review")game.RecordMatches("Симуляция",args[1]);
double movement = 0;
var visited = new HashSet<int>();
var samples = new List<(CameraPose Camera, CombatSnapshot State)>();
// Leave enough time for reinforcements, gate control and the final siege.
for(int tick=0;tick<30*60/dt && !game.MatchComplete;tick++)
{
    game.Step(dt,player,default);

    if(tick%23==0)
    {
        foreach(var bot in game.Bots)
        {
            movement=Math.Max(movement,(bot.Eye-bot.Home).Length);
            // The position in a vacant roster slot is historical. A tower
            // built after the wave may occupy it but must not bury an actor.
            if(!scene.CanOccupy(bot.Eye))
            {
                Require(bot.Health<=0&&bot.DeadAt>=0&&game.Time>=bot.DeadAt+bot.WaveDelay&&
                    scene.CanOccupyTerrain(bot.Eye)&&!game.Snapshot().Actors.Any(a=>a.Id==bot.Id),
                    $"Invalid bot position t={game.Time:F2} id={bot.Id} pilot={bot.Pilot} pos={bot.Eye} hp={bot.Health}");
            }
        }
        var leader=game.Bots.FirstOrDefault(b=>b.Alive);
        if(leader is not null && game.CanFight)
        {
            var camera=new CameraPose(leader.Eye,leader.Heading,.04);
            var state=game.Snapshot();
            foreach(var sector in state.Sectors)if(sector.Owner!=0)visited.Add(sector.Id);
            if(samples.Count>=580)continue;
            samples.Add((camera,state with { Dead=false,Field=state.Field with{Open=false},Actors=state.Actors.Where(a=>a.Id!=leader.Id).ToArray(),
                PlayerEye=leader.Eye,PlayerYaw=leader.Heading,PlayerTeam=leader.IsCt?Team.CT:Team.T }));
        }
    }
}
game.EndRecording();
var final=game.Snapshot();
Console.WriteLine($"AI match {game.Time:F1}s, movement {movement:F0}, {visited.Count} sectors, {game.Bots.Sum(b=>b.Kills)} eliminations, base HP {final.Economy.Home.Integrity} / {final.Economy.Rival.Integrity}.");
Require(game.MatchComplete && Math.Min(final.Economy.Home.Integrity,final.Economy.Rival.Integrity)==0 && movement>2200 && visited.Count>=2 && game.Bots.Sum(b=>b.Kills)>0,
    "AI reaches objectives and destroys the base");
Require(Strongholds.Open(final.Sectors,final.Economy.Home.Integrity==0?final.Economy.Home.East:final.Economy.Rival.East),
    "Destroyed base requires the opposing side to hold its gate");
game.RestartRound(player,true);
Require(game.RoundNumber==1 && game.TWins+game.CtWins==0 && game.Snapshot().Sectors.Length==Sector.Count,"New series");
var cameraPreview = new CameraPose(new V(630,427,64.03),2.06,.115);
var snapshot = lobby with
{
    Weapon = Combat.Catalog.First(w=>w.Id=="kite"), Freeze=0, Remaining=45,
    Ammo=23, Reserve=57, Notice="", Round=3, TWins=1, CtWins=1, Health=82, Armor=65, Money=1250,
    PlayerEye=cameraPreview.Eye, PlayerYaw=cameraPreview.Yaw,
    Sectors=lobby.Sectors.Select(s=>s with{Contested=true}).ToArray(),
    Actors=new[]
    {
        new ActorView(1,new V(827,424,64.03),false,.38,0,false){Heading=2.85,Speed=112},
        new ActorView(2,new V(974,331,64.03),true,.58,0,false){Heading=-1.24,Speed=94},
        new ActorView(3,new V(896,269,64.03),true,.21,0,false){Heading=-1.02,Speed=78}
    }
};
var play = scene.Render(0,cameraPreview,snapshot);
ArtChecks.DistantActors(scene,snapshot);
var start = scene.Render(0,origin,lobby with{Paused=true});
var nearSector=new CameraPose(Sector.Location(1)+new V(12,104,0),Math.PI,0);
var nearHud=scene.Render(0,nearSector,snapshot with{PlayerEye=nearSector.Eye});
Require(nearHud.Labels.Any(l=>l.Text=="СПОРНАЯ") && start.Labels.Any(l=>l.Text=="ПЕРЕХВАТ"),"Overlay labels");
CheckBatch(VectorBatch.Build(play));
CheckBatch(VectorBatch.Build(start));
foreach(var language in new[]{UiLanguage.Russian, UiLanguage.English})
foreach(var state in new[] { lobby, snapshot with { Menu=0 }, snapshot with { Menu=6 },
    snapshot with { Score=true }, snapshot with { Dead=true,SpectatorMode=2 }, snapshot with { Flash=true },
    snapshot with { Scoped=true,Fov=40,Weapon=Combat.Catalog.First(w=>w.Id=="scout") } })
    CheckBatch(VectorBatch.Build(scene.Render(0,cameraPreview,state with{Language=language})));
if(args.Length==1)
{
    Directory.CreateDirectory(args[0]);
    SaveFrame(play,Path.Combine(args[0],"Intercept-play.png"));
    var flagCam=new CameraPose(Sector.Location(1)+new V(136,159,8),-2.37,.03);
    var defended=snapshot with{
        Time=8.24,Terminal=new(0,7.6,3.8,Occupancy.Contested),
        PlayerEye=flagCam.Eye,PlayerYaw=flagCam.Yaw,
        Field=new(false,default,null,1640,false),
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
VehicleChecks.Run(scene);
if(args.Length==1)MossChecks.Run(args[0],(name,frame)=>{
    CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
});
if(args.Length==1)GrenadeChecks.Run(args[0],(name,frame)=>CheckBatch(VectorBatch.Build(frame)));
if(args.Length==1)DeskChecks.Run(args[0],(name,frame)=>{
    CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
});
if(args.Length==1)OutfitChecks.Run(args[0],(name,frame)=>{
        CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
    });
if(args.Length==1)PreviewChecks.Run(args[0],(name,frame)=>{
        CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
    });
if(args.Length==1)AutopilotChecks.Run(args[0],(name,frame)=>{
        CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
    });
if(args.Length==1)SquadChecks.Run(args[0],(name,frame)=>{
        CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
    });
if(args.Length==1)AidChecks.Run(args[0],(name,frame)=>{
    CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
});
if(args.Length==1)GroupChecks.Run(args[0],(name,frame)=>{
    CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
});
if(args.Length==1)AuroraChecks.Run(args[0],(name,frame)=>{
    CheckBatch(VectorBatch.Build(frame));SaveFrame(frame,Path.Combine(args[0],name+".png"));
});
var digest = Replay.Digest();
if (args.Length == 1) File.WriteAllText(Path.Combine(args[0], "replay.txt"), digest);
Console.WriteLine($"DLL replay: {digest}");
Console.WriteLine("INTERCEPT CHECKS PASSED");

// Three distinct clipped canal outlines previously broke both detail levels.
// Compare coverage against ray crossing, independent of the triangulator.
static void CheckFolds()
{
    V[][] cases={
        new V[]{new(-686.2727076497606,-165.52021021958848,0),new(-800,-166.4029547596151,0),new(-800,-166.39119746571902,0),new(-681.1509121944904,-165.34949268395988,0),new(-599.1681955947017,-157.98270014490654,0)},
        new V[]{new(-758.5979654782228,-166.6645763549546,0),new(-800.0000000000001,-167.21865314341534,0),new(-800,-167.1257279987736,0),new(-752.9440733277789,-166.45155079918743,0),new(-663.005875737617,-158.2310693489858,0)},
        new V[]{new(-744.5753983050874,88.15727244274888,0),new(-800.0000000000001,87.42578005179644,0),new(-800,87.50169544627644,0),new(-739.0994752635015,88.36251569636075,0),new(-653.3209342464243,96.31397106551618,0)}
    };
    static double Side(V a,V b,V p)=>(b.X-a.X)*(p.Y-a.Y)-(b.Y-a.Y)*(p.X-a.X);
    foreach(var path in cases)
    {
        var lead=new ScreenPolygon(new V[]{new(0,0,0),new(1,0,0),new(0,1,0)},1);
        var batch=VectorBatch.Build(new(new(){lead,new(path,2),lead},default,0,0));
        CheckBatch(batch);
        var chunk=batch.Chunks.Single();
        Require(chunk.Colors[0]==1&&chunk.Colors[^1]==1&&chunk.Colors.Count(x=>x==1)==2,"Preserve adjacent polygons");
        double x0=path.Min(p=>p.X),y0=path.Min(p=>p.Y),w=path.Max(p=>p.X)-x0,h=path.Max(p=>p.Y)-y0;
        var triangles=new List<(V a,V b,V c)>();
        for(int i=1;i<chunk.Colors.Length-1;i++)
        {
            V Vertex(int j)=>chunk.Vertices[chunk.Faces[i*4+j]];
            var a=Vertex(1);var b=Vertex(2);var c=Vertex(3);
            Require(chunk.Colors[i]==2&&a.Z==.001&&b.Z==.001&&c.Z==.001&&Side(a,b,c)>0,"Fold orientation and layer");
            triangles.Add((a,b,c));
        }
        int inside=0;
        for(int y=0;y<91;y++)
        for(int x=0;x<183;x++)
        {
            var p=new V(x0+w*(x+.47)/183,y0+h*(y+.23)/91,0);
            bool filled=false;
            var a=path[^1];
            foreach(var b in path)
            {
                if((a.Y>p.Y)!=(b.Y>p.Y)&&p.X<a.X+(p.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y))filled=!filled;
                a=b;
            }
            int count=0;
            foreach(var t in triangles)
                if(Side(t.a,t.b,p)>=0&&Side(t.b,t.c,p)>=0&&Side(t.c,t.a,p)>=0)count++;
            Require(count==(filled?1:0),"No gaps or double coverage in folded face");
            inside+=count;
        }
        Require(inside>0,"Clipped ice must remain visible");
    }
    Console.WriteLine("Three folded ice outlines passed coverage and paint order checks.");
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
        using var brush = new SolidBrush(Color.FromArgb(polygon.Opacity,Ink(polygon.Color)));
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
