using System.Diagnostics;
namespace CadDustLab;

// Real simulation. Skip drawing between windows, never skip a simulation tick.
// The stationary spectator observes the same view even when the idle player is dead.
// The measured throughput excludes window presentation, input, and audio.
internal static class Endurance
{
    private const int Hz=20, Count=150, Warm=10;
    private static double Ms(long ticks)=>ticks*1000d/Stopwatch.Frequency;
    private static long Now()=>Stopwatch.GetTimestamp();
    private static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    private static readonly CameraPose Camera=new(new(-940,532,244),1.48,-.17);

    internal static void CheckJournal(string folder)
    {
        const string prefix="<script>frames.push(";
        string dir=Path.Combine(folder,"intervals",Guid.NewGuid().ToString("N"));
        var scene=Scene.Load(ArenaDefinition.Port);
        var game=new Combat(scene,true);
        var player=new Player(scene);
        game.RestartRound(player);
        game.RecordMatches("EXE",dir);
        game.Presented(double.NaN);game.Presented(0);game.Presented(.016);game.Presented(.04);
        game.Advance(player,default,.05);
        game.Advance(player,new GameInput(Actions:new int[]{'M'}),.05);
        for(int i=0;i<129;i++)game.Presented(.01);
        game.EndRecording();
        var rows=File.ReadLines(Directory.GetFiles(dir,"*.html").Single())
            .Where(s=>s.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
        if(rows.Length!=2)throw new InvalidOperationException("Expected initial and final performance samples");
        using var a=System.Text.Json.JsonDocument.Parse(rows[0][prefix.Length..^")</script>".Length]);
        using var b=System.Text.Json.JsonDocument.Parse(rows[1][prefix.Length..^")</script>".Length]);
        var first=a.RootElement;var last=b.RootElement;
        var perf=first.GetProperty("perf");var end=last.GetProperty("perf");
        if(first.GetProperty("late").GetInt32()!=1||first.GetProperty("frames").GetInt32()!=2||
            perf.GetProperty("view").GetString()!="foot"||perf.GetProperty("ms").GetDouble()!=56||
            !perf.GetProperty("ticks").EnumerateArray().Select(v=>v.GetInt32()).SequenceEqual(new[]{160,400})||
            last.GetProperty("frames").GetInt32()!=129||last.GetProperty("late").GetInt32()!=0||
            end.GetProperty("ms").GetDouble()!=1290||end.GetProperty("view").GetString()!="map"||
            end.GetProperty("ticks").ValueKind!=System.Text.Json.JsonValueKind.Null)
            throw new InvalidOperationException("Presentation intervals, overflow or mode changed");
    }

    internal static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"endurance.tsv")){AutoFlush=true};
        using var frames=new StreamWriter(Path.Combine(folder,"frames-long.tsv"));
        report.WriteLine("map\tjournal\tphase\tstart_s\tframes\tfps\tp95_ms\tlate_pct\ttick_ms\tproject_ms\tpaint_ms\talloc_kib\tgc0\tgc2\tlive_mib\tworking_mib\tbots\tunits\ttrails\twrecks\tremnants\teffects\tdrops\tpolygons\tsha256");
        frames.WriteLine("map\tjournal\tphase\tframe\ttotal_ms\ttick_ms\tproject_ms\tpaint_ms\tbytes\tpolygons");
        using var process=Process.GetCurrentProcess();
        using var target=new RenderProbe.Target(1920,1080);
        var display=new DisplayProjection();
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        {
            string label=map.Snow?"snow":"port";
            var scene=Scene.Load(map);
            var expected=new Dictionary<string,string>();
            foreach(bool writing in new[]{false,true})
            {
                var sim=new Combat(scene,true,new CombatPreferences(15,1,4,10,Team.T,UiLanguage.Russian,false));
                var player=new Player(scene);
                string journal=Path.Combine(folder,label+"-"+Guid.NewGuid().ToString("N"));
                if(writing)sim.RecordMatches("Benchmark",journal);
                sim.RestartRound(player);
                int tick=0;
                void Step()
                {
                    if(sim.MatchComplete)throw new InvalidOperationException($"{label} ended at {tick/Hz}s before the last sample");
                    sim.Advance(player,default,1d/Hz);
                    ++tick;
                }
                void Window(string phase,int seconds)
                {
                    while(tick<seconds*Hz-Warm)Step();
                    var samples=new (long tick,long project,long paint,long bytes,int faces)[Count];
                    double start=0;
                    int gc0=0,gc2=0;
                    CombatSnapshot? last=null;
                    for(int i=-Warm;i<Count;i++)
                    {
                        if(i==0){gc0=GC.CollectionCount(0);gc2=GC.CollectionCount(2);start=(double)tick/Hz;}
                        long memory=Bytes(),a=Now();
                        Step();
                        var snap=sim.ViewState() with {Field=Orders.Empty,Menu=-1,Dead=false,PlayerEye=Camera.Eye,PlayerYaw=Camera.Yaw};
                        long b=Now();
                        var view=display.Draw(scene,sim.Time,Camera,snap);
                        long c=Now();
                        target.Paint(view,false);
                        long d=Now();
                        if(writing)sim.Presented(Ms(d-a)/1000);
                        if(i<0)continue;
                        samples[i]=(b-a,c-b,d-c,Bytes()-memory,view.Polygons.Count);
                        last=snap;
                    }
                    gc0=GC.CollectionCount(0)-gc0;gc2=GC.CollectionCount(2)-gc2;
                    process.Refresh();
                    double working=process.WorkingSet64/1048576d;
                    // Retained managed memory after collection, outside all timed frames.
                    double live=GC.GetTotalMemory(true)/1048576d;
                    string key=label+"\t"+(writing?"on":"off")+"\t"+phase;
                    var elapsed=samples.Select(v=>Ms(v.tick+v.project+v.paint)).OrderBy(v=>v).ToArray();
                    var p95=elapsed[(int)Math.Ceiling(.95*Count)-1];
                    var late=100d*elapsed.Count(n=>n>1000d/30)/Count;
                    var s=last!;
                    var pool=s.OtherVehicles.Append(s.Economy.Home).Append(s.Economy.Rival).ToArray();
                    var hash=target.Hash();
                    // This is the fully owned render path used by the CAD worker.
                    target.Paint(scene.Render(sim.Time,Camera,s),false);
                    if(target.Hash()!=hash)throw new InvalidOperationException("Reused frame mismatch at "+key);
                    if(!writing)
                    {
                        target.Save(Path.Combine(folder,label+"-"+phase+".png"));
                        expected.Add(phase,hash);
                    }
                    else if(expected[phase]!=hash)throw new InvalidOperationException("Replay changed the rendered frame at "+key);
                    report.WriteLine(FormattableString.Invariant($"{key}\t{start:F1}\t{Count}\t{1000/elapsed.Average():F2}\t{p95:F3}\t{late:F2}\t{samples.Average(v=>Ms(v.tick)):F3}\t{samples.Average(v=>Ms(v.project)):F3}\t{samples.Average(v=>Ms(v.paint)):F3}\t{samples.Average(v=>v.bytes)/1024:F1}\t{gc0}\t{gc2}\t{live:F1}\t{working:F1}\t{sim.Bots.Count}\t{pool.Count(v=>v.Unit>0)}\t{s.Trails.Length}\t{s.Wrecks.Length}\t{s.Debris.Length}\t{s.Effects.Length}\t{s.Drops.Length}\t{samples.Average(v=>v.faces):F0}\t{hash}"));
                    for(int i=0;i<Count;i++)
                    {
                        var v=samples[i];
                        frames.WriteLine(FormattableString.Invariant($"{key}\t{i}\t{Ms(v.tick+v.project+v.paint):F4}\t{Ms(v.tick):F4}\t{Ms(v.project):F4}\t{Ms(v.paint):F4}\t{v.bytes}\t{v.faces}"));
                    }
                    frames.Flush();
                }
                try
                {
                    // This seed finishes the Port match at 918 s. Sample before victory.
                    int last=map.Snow?1200:900;
                    Window("early",15);Window("middle",last/2);Window("late",last);
                    sim.RestartRound(player,true);
                    var clean=sim.ViewState();
                    if(clean.Trails.Length+clean.Debris.Length+clean.Effects.Length+clean.Drops.Length!=0||
                        clean.Wrecks.Length!=0||clean.OtherVehicles.Length!=0||new[]{clean.Economy.Home,clean.Economy.Rival}.Any(v=>
                            v.Unit!=1||v.Position!=Strongholds.Bay(v.East)||v.Wreck.HasValue))
                        throw new InvalidOperationException("Old objects survived restart");
                    tick=0;
                    Window("restart",15);
                }
                finally{sim.EndRecording();}
                if(!writing)continue;
                var files=Directory.GetFiles(journal,"*.html");
                if(files.Length!=2||files.Any(path=>!File.ReadLines(path).Last().Contains("lost=0</script>")))
                    throw new InvalidOperationException("Missing, incomplete or dropped replay samples");
            }
        }
    }
}
