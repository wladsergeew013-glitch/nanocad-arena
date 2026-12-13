using System.Diagnostics;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    private bool timing,driveTiming,fallTiming,dropTiming;
    private int drivenSteps,mapSteps,zoomSteps;
    private bool mapTiming;
    private WorksTrial? worksTiming;
    private int painted;
    private readonly List<double> framesMs=new();
    protected override bool ShowWithoutActivation=>verifying;
    internal void TimeWindow(string folder,bool drive,bool falls,bool snow,bool drop,bool hd,bool fine,bool map,bool works)
    {
        Directory.CreateDirectory(folder);
        timing=true;driveTiming=drive;fallTiming=falls;dropTiming=drop;mapTiming=map;snow|=drop||map||works;
        if(works)worksTiming=new();
        ShowInTaskbar=false;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        Opacity=0;
        Location=SystemInformation.VirtualScreen.Location;
        ClientSize=hd?new Size(1920,1080):new Size(1280,720);
        if(snow)
        {
            scene=Scene.Load(ArenaDefinition.Glacier);game=new Combat(scene,true);player=new Player(scene);
            game.RestartRound(player);
        }
        scene.DetailedLinework=fine;
        FrameTrial.Prepare(scene,game,player,drive,works);
        if(snow&&!works)player.Place(scene,scene.GroundNear(new V(78,366,64.03)),1.10);
        if(!drive&&!falls&&!snow)game.RecordMatches("EXE",Path.Combine(folder,"tapes"));
        Application.Idle+=OnIdle;
        using var watchdog=new System.Windows.Forms.Timer{Interval=30000};
        watchdog.Tick+=(_,_)=>Close();
        Shown+=(_,_)=>{watchdog.Start();SetPlaying(true);};
        Application.Run(this);
        if(framesMs.Count!=FrameTrial.Total||painted<FrameTrial.Total-1)throw new InvalidOperationException($"Window test: {framesMs.Count} frames / {painted} paints");
        if(drive&&drivenSteps<FrameTrial.Total)throw new InvalidOperationException($"Drive ended after {drivenSteps} frames");
        if(map&&(mapSteps<FrameTrial.Total-2||zoomSteps<240))throw new InvalidOperationException($"Map inactive {mapSteps}/{zoomSteps}");
        string activity="";
        if(worksTiming is {} w)
        {
            activity=$"engineer {w.Moving} travel {w.Building} assembly {w.Finished} complete";
            if(w.Moving<1||w.Building<120||w.Finished<1)throw new InvalidOperationException(activity);
        }
        var sorted=framesMs.Skip(FrameTrial.Warmup).OrderBy(x=>x).ToArray();
        File.WriteAllText(Path.Combine(folder,works?"construction-window.txt":map?"map-window.txt":hd?fine?"fine-window.txt":"fullhd-window.txt":drop?"drop-window.txt":snow?"snow-window.txt":drive?"drive-window.txt":falls?"fall-window.txt":"window.txt"),
            $"{ClientSize.Width}x{ClientSize.Height}, {(fine?"detail":"normal")}, 15 bots, {(works?activity:map?$"tactics {mapSteps} open {zoomSteps} zoom":falls?"falls":drive?"glint":drop?"drop camera":snow?"quarter":"foot")}, {drivenSteps} driving steps, transparent WinForms, {painted} paint events, {sorted.Length} samples: {1000/sorted.Average():F1} FPS, p95 {sorted[(int)(.95*sorted.Length)]:F2} ms, p99 {sorted[(int)(.99*sorted.Length)]:F2} ms, over 33.3ms {sorted.Count(x=>x>1000d/30)}");
    }
}
