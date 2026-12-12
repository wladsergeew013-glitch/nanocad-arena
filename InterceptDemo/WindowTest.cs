using System.Diagnostics;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    private bool timing;
    private int painted;
    private readonly List<double> framesMs=new();
    protected override bool ShowWithoutActivation=>verifying;
    internal void TimeWindow(string folder)
    {
        Directory.CreateDirectory(folder);
        timing=true;
        ShowInTaskbar=false;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        Opacity=0;
        Location=SystemInformation.VirtualScreen.Location;
        ClientSize=new Size(1280,720);
        game.SetBotCount(15,player);
        for(int i=0;i<330;i++)game.Advance(player,default,.025);
        player.Place(scene,new V(623,421,64.03),2.02);
        Application.Idle+=OnIdle;
        using var watchdog=new System.Windows.Forms.Timer{Interval=12000};
        watchdog.Tick+=(_,_)=>Close();
        Shown+=(_,_)=>{watchdog.Start();SetPlaying(true);};
        Application.Run(this);
        if(framesMs.Count<180||painted<175)throw new InvalidOperationException($"Window test: {framesMs.Count} frames / {painted} paints");
        var sorted=framesMs.Skip(30).OrderBy(x=>x).ToArray();
        File.WriteAllText(Path.Combine(folder,"window.txt"),
            $"1280x720, 15 bots, transparent WinForms, {painted} paint events, {sorted.Length} samples: {1000/sorted.Average():F1} FPS, p95 {sorted[(int)(.95*sorted.Length)]:F2} ms, over 33.3ms {sorted.Count(x=>x>1000d/30)}");
    }
}
