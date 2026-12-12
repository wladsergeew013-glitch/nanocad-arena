using System.Diagnostics;
using System.Drawing.Imaging;

namespace CadDustLab;

internal sealed partial class GameWindow
{
    // Exercise the shipped input handlers and frame painter without taking the
    // desktop cursor or sending keyboard events to other applications.
    internal void Verify(string folder)
    {
        Directory.CreateDirectory(folder);
        static void Check(bool ok, string step)
        {
            if (!ok) throw new InvalidOperationException(step);
        }
        void Tap(Keys key) { OnKeyDown(new(key)); OnKeyUp(new(key)); }
        void Step() => TickGame(.025, 0, 0);
        using var bitmap = new Bitmap(ClientSize.Width, ClientSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        using var paint = new PaintEventArgs(graphics, ClientRectangle);
        void Save(string name)
        {
            OnPaint(paint);
            bitmap.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
        }
        string guide = Program.Guide();
        Check(guide.Contains("mihonder") && guide.Contains(".NET Foundation"), "Embedded guide and notices");
        Check(!typeof(GameWindow).Assembly.GetReferencedAssemblies().Any(a => a.Name is "hostmgd" or "hostdbmgd"), "CAD dependency");
        Save("start");
        OnMouseDown(new(MouseButtons.Left, 1, 268, 444, 0));
        Check(playing && !fireTap, "Start button");
        Tap(Keys.B); Tap(Keys.NumPad9); Step();
        Check(game.Armor == 100 && !game.MenuOpen && game.Money == 700, "Quick kit");
        Tap(Keys.H); Step();
        Check(game.MenuOpen, "Settings");
        Tap(Keys.Escape); Step();
        Check(!game.MenuOpen && playing, "Dismiss settings");
        Tap(Keys.F2); Check(scene.DetailedLinework, "Linework"); Tap(Keys.F2);
        Tap(Keys.F3); Check(showFps, "FPS"); Tap(Keys.F3);
        OnKeyDown(new(Keys.Tab)); Step();
        Check(game.Snapshot().Score, "Scoreboard");
        OnKeyUp(new(Keys.Tab));
        while (game.FreezeRemaining > 0) Step();
        Save("play");
        double yaw = player.Yaw;
        TickGame(.025, 15, 3);
        Check(player.Yaw != yaw, "Look");
        OnKeyDown(new(Keys.W));
        var pos = player.Eye;
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < 120; i++)
        {
            if (i == 16) OnKeyUp(new(Keys.W));
            if (i == 8) Tap(Keys.Space);
            Step();
            OnPaint(paint);
        }
        sw.Stop();
        Check((player.Eye - pos).Length > 1 && player.JumpCount > 0, "Move and jump");
        Save("run");
        OnDeactivate(EventArgs.Empty);
        var frozen = game.Time;
        Step();
        Check(!playing && game.Time == frozen, "Focus loss pauses time");
        Tap(Keys.F6); Tap(Keys.F5); Step();
        Check(playing && game.FreezeRemaining > 7 && game.Money == Combat.StartMoney, "Resume and restart");
        Tap(Keys.Escape); Check(!playing, "Pause");
        var hash = Replay.Digest();
        File.WriteAllText(Path.Combine(folder, "replay.txt"), hash);
        File.WriteAllText(Path.Combine(folder, "result.txt"),
            $"PASS: {ClientSize.Width}x{ClientSize.Height}, offscreen 120 steps + paint: {sw.Elapsed.TotalMilliseconds:F1} ms. Replay: {hash}");
    }
}
