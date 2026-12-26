using System.Diagnostics;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    private bool timing,driveTiming,fallTiming,dropTiming;
    private int drivenSteps,mapSteps,zoomSteps;
    private bool mapTiming;
    private WorksTrial? worksTiming;
    private FlyerTrial? flyerTiming;
    private ScaleMeter? scaleMeter;
    private long projectStart,copyStart;
    private bool referenceWindow,testImageCopy;
    private int nativeCopies;
    private readonly List<string> stages=new();
    private void MeasureFlyer(long start,long paint,long end)
    {
        if(framesMs.Count<=FrameTrial.Warmup||frame==null)return;
        double Ms(long a,long b)=>(b-a)*1000d/Stopwatch.Frequency;
        long upload=singleBuffer?copyStart:canvas.RasterEnd;
        double finish=Ms(canvas.CopyEnd,end)+Ms(canvas.RasterEnd,upload);
        stages.Add(FormattableString.Invariant($"{framesMs.Count}\t{frame.Polygons.Count}\t{Ms(start,projectStart):F3}\t{Ms(projectStart,paint):F3}\t{Ms(paint,canvas.RasterEnd):F3}\t{Ms(upload,canvas.CopyEnd):F3}\t{finish:F3}"));
    }
    private int painted;
    private readonly List<double> framesMs=new();
    protected override bool ShowWithoutActivation=>verifying;
    private sealed class TestHost:Form
    {
        protected override bool ShowWithoutActivation=>true;
    }

    internal void TimeWindow(string folder,bool drive,bool falls,bool snow,bool drop,bool hd,bool fine,bool map,bool works,ScaleCase? scale=null)
    {
        Directory.CreateDirectory(folder);
        timing=true;driveTiming=drive;fallTiming=falls;dropTiming=drop;mapTiming=map;snow|=drop||map||works;
        if(works)worksTiming=new();
        if(snow&&drive)flyerTiming=new();
        ShowInTaskbar=false;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        var mode=Environment.GetEnvironmentVariable("INTERCEPT_BENCH_BUFFER");
        referenceWindow=mode=="reference";
        testImageCopy=mode=="image";
        bool child=Environment.GetEnvironmentVariable("INTERCEPT_BENCH_SURFACE")=="child";
        string surface=child?"opaque child in transparent host":"transparent";
        if(!child)Opacity=0;
        ClientSize=hd?new Size(1920,1080):new Size(1280,720);
        Location=SystemInformation.VirtualScreen.Location;
        if(snow)
        {
            scene=Scene.Load(ArenaDefinition.Glacier);game=new Combat(scene,true);player=new Player(scene);
            game.RestartRound(player);
        }
        scene.DetailedLinework=fine;
        if(scale!=null)
        {
            if(!child||referenceWindow||testImageCopy)throw new InvalidOperationException("Use INTERCEPT_BENCH_SURFACE=child with the standard buffer");
            scaleMeter=new(scale);
            scale.Prepare(game,player,folder);
        }
        else
        {
            FrameTrial.Prepare(scene,game,player,drive,works);
            if(snow&&!works&&!drive)player.Place(scene,scene.GroundNear(new V(78,366,64.03)),1.10);
            if(!drive&&!falls&&(!snow||hd))game.RecordMatches("EXE",Path.Combine(folder,"tapes"));
        }
        Application.Idle+=OnIdle;
        using var watchdog=new System.Windows.Forms.Timer{Interval=scale==null?30000:scale.Live?scale.DurationMs+90000:120000};
        using var host=child?new TestHost{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
            StartPosition=FormStartPosition.Manual,Opacity=0,Bounds=Bounds}:null;
        if(host!=null)
        {
            TopLevel=false;
            Location=Point.Empty;
            host.Controls.Add(this);
            Visible=true;
            FormClosed+=(_,_)=>host.Close();
        }
        var target=host??(Form)this;
        watchdog.Tick+=(_,_)=>target.Close();
        target.Shown+=(_,_)=>{watchdog.Start();SetPlaying(true);};
        Application.Run(target);
        if(flyerTiming!=null)File.WriteAllLines(Path.Combine(folder,"flyer-stages.tsv"),
            stages.Prepend("frame\tpolygons\ttick_ms\tproject_ms\traster_ms\tcopy_ms\tfinish_ms"));
        if((scaleMeter?.Complete??framesMs.Count==FrameTrial.Total)==false||painted<framesMs.Count-1)
            throw new InvalidOperationException($"Window test: {framesMs.Count} frames / {painted} paints");
        if(!referenceWindow&&!testImageCopy&&nativeCopies<framesMs.Count-1)
            throw new InvalidOperationException($"Native presentations {nativeCopies} of {painted}");
        if(scaleMeter!=null)
        {
            scaleMeter.Export(folder);
            return;
        }
        if(map&&(mapSteps<FrameTrial.Total-2||zoomSteps<240))throw new InvalidOperationException($"Map inactive {mapSteps}/{zoomSteps}");
        if(flyerTiming!=null)
        {
            string groups=System.Text.Json.JsonSerializer.Serialize(flyerTiming);
            File.WriteAllText(Path.Combine(folder,"flyer.json"),groups);
            if(!flyerTiming.Complete)throw new InvalidOperationException(groups);
        }
        if(drive&&drivenSteps<FrameTrial.Total)throw new InvalidOperationException($"Drive ended after {drivenSteps} frames");
        string activity="";
        if(worksTiming is {} w)
        {
            activity=$"engineer {w.Moving} travel {w.Building} assembly {w.Finished} complete";
            if(w.Moving<1||w.Building<120||w.Finished<1)throw new InvalidOperationException(activity);
        }
        var sorted=framesMs.Skip(FrameTrial.Warmup).OrderBy(x=>x).ToArray();
        File.WriteAllText(Path.Combine(folder,flyerTiming!=null?"flyer-window.txt":works?"construction-window.txt":map?"map-window.txt":hd?snow?"snow-fullhd-window.txt":fine?"fine-window.txt":"fullhd-window.txt":drop?"drop-window.txt":snow?"snow-window.txt":drive?"drive-window.txt":falls?"fall-window.txt":"window.txt"),
            $"{ClientSize.Width}x{ClientSize.Height}, {(fine?"detail":"normal")}, 15 bots, {(works?activity:map?$"tactics {mapSteps} open {zoomSteps} zoom":falls?"falls":flyerTiming!=null?"flyer":drive?"glint":drop?"drop camera":snow?"quarter":"foot")}, {drivenSteps} driving steps, {surface} WinForms / {(referenceWindow?"reference":testImageCopy?"image":"DIB")}, {painted} paint events, {sorted.Length} samples: {1000/sorted.Average():F1} FPS, p95 {sorted[(int)(.95*sorted.Length)]:F2} ms, p99 {sorted[(int)(.99*sorted.Length)]:F2} ms, over 33.3ms {sorted.Count(x=>x>1000d/30)}");
    }
}
