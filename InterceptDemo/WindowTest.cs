using System.Diagnostics;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    private bool timing,driveTiming,fallTiming,dropTiming;
    private int drivenSteps;
    private int painted;
    private readonly List<double> framesMs=new();
    protected override bool ShowWithoutActivation=>verifying;
    internal void TimeWindow(string folder,bool drive,bool falls,bool snow,bool drop)
    {
        Directory.CreateDirectory(folder);
        timing=true;driveTiming=drive;fallTiming=falls;dropTiming=drop;snow|=drop;
        ShowInTaskbar=false;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        Opacity=0;
        Location=SystemInformation.VirtualScreen.Location;
        ClientSize=new Size(1280,720);
        if(snow)
        {
            scene=Scene.Load(ArenaDefinition.Glacier);game=new Combat(scene,true);player=new Player(scene);
            game.RestartRound(player);
        }
        FrameTrial.Prepare(scene,game,player,drive);
        if(snow)player.Place(scene,scene.GroundNear(new V(78,366,64.03)),1.10);
        if(!drive&&!falls&&!snow)game.RecordMatches("EXE",Path.Combine(folder,"tapes"));
        Application.Idle+=OnIdle;
        using var watchdog=new System.Windows.Forms.Timer{Interval=30000};
        watchdog.Tick+=(_,_)=>Close();
        Shown+=(_,_)=>{watchdog.Start();SetPlaying(true);};
        Application.Run(this);
        if(framesMs.Count!=FrameTrial.Total||painted<FrameTrial.Total-1)throw new InvalidOperationException($"Window test: {framesMs.Count} frames / {painted} paints");
        if(drive&&drivenSteps<FrameTrial.Total)throw new InvalidOperationException($"Drive ended after {drivenSteps} frames");
        var sorted=framesMs.Skip(FrameTrial.Warmup).OrderBy(x=>x).ToArray();
        File.WriteAllText(Path.Combine(folder,drop?"drop-window.txt":snow?"snow-window.txt":drive?"drive-window.txt":falls?"fall-window.txt":"window.txt"),
            $"1280x720, 15 bots, {(falls?"falls":drive?"glint":drop?"drop camera":snow?"quarter":"foot")}, {drivenSteps} driving steps, transparent WinForms, {painted} paint events, {sorted.Length} samples: {1000/sorted.Average():F1} FPS, p95 {sorted[(int)(.95*sorted.Length)]:F2} ms, over 33.3ms {sorted.Count(x=>x>1000d/30)}");
    }
}
