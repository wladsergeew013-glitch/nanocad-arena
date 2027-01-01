using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CadDustLab;

internal sealed partial class GameWindow : Form
{
    private Scene scene = Scene.Load(ArenaDefinition.Port);
    private Player player;
    private Combat game;
    private readonly CameraSmoother camera = new();
    private readonly Canvas canvas = new();
    private readonly Action<Graphics> decorate;
    private bool singleBuffer;
    private readonly GameAudio audio=new();
    private readonly KeyActions actions = new();
    private readonly HashSet<Keys> down = new();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly bool verifying;
    private Frame? frame;
    private ModelGallery? gallery;
    private Point? orbitFrom;
    private readonly System.Windows.Forms.Timer galleryTimer=new(){Interval=33};
    private void GalleryKey(int key)
    {
        if(gallery==null)
        {
            gallery=new(plan.TeamSettings.Language,scene,plan.TeamSettings.LeftHanded);galleryTimer.Start();
            if(key=='C')gallery.Customize(plan.TeamSettings.Side==Team.CT,true);
        }
        else if(!gallery.Press(key))
        {
            galleryTimer.Stop();gallery=null;orbitFrom=null;
        }
        Invalidate();
    }
    private readonly DisplayProjection projection=new();
    private double last, fpsStart;
    private double? escapeAt;
    private bool HoldPause(double now)=>escapeAt is double start&&down.Contains(Keys.Escape)&&now-start>=.65;
    private void PauseFromEscape()
    {
        SetPlaying(false);
        down.Add(Keys.Escape); // Ignore OS repeats until key-up, even across a pause.
    }
    private int frames;
    private string fps = "— FPS";
    private bool autoPaused, playing, fire, fireTap, aimTap, rightHeld, middleHeld, middleTap, jumpTap, showFps=true, full, fineTimer;
    private Rectangle windowBounds, oldClip;
    private FormWindowState windowState;
    private Point center, oldCursor;

    public GameWindow(bool verify)
    {
        verifying = verify;
        decorate=Decorate;
        shotNotice.Tick+=(_,_)=>{shotNotice.Stop();shotMessage=null;Invalidate();};
        player = new Player(scene);
        game = new Combat(scene, rounds: true);
        if(!verify){ArmyPaint.Load();game.SetLevels(MixLevels.Read());audio.Levels=game.Levels;game.MixChanged+=audio.UpdateLevels;game.Played+=audio.Play;game.Stepped+=audio.Enqueue;game.ReadCameraChoice();game.UseGaragePresets();game.UseInfantryPresets();game.RecordMatches("EXE");}
        game.RestartRound(player);
        Text = "Перехват   /   Порт 17     •     Demo " + Application.ProductVersion.Split('+')[0];
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 400);
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int unit = verify ? 80 : Math.Min(90, Math.Min((area.Width - 48) / 16, (area.Height - 96) / 9));
        ClientSize = new Size(16 * unit, 9 * unit);
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint,true);
        ResizeRedraw = true;
        canvas.Resize(ClientSize);
        Render();
        plan=MatchPlan.From(scene,game,showFps);
        if (!verify)
        {
            lastChoice=MatchPreset.Read(game.Levels);
            if(lastChoice is {} saved)
            {
                plan=saved;stagedRadio=saved.RadioMode;
                focus=stagedBomb?1:stagedIce?16:0;
            }
            if(Updates.OpenAtStartup)updates.Toggle();
            galleryTimer.Tick+=(_,_)=>{if(gallery?.Due==true&&ContainsFocus)Invalidate();};
            updateTimer.Tick+=(_,_)=>RefreshUpdates();
            updateTimer.Start();
            Application.Idle+=OnIdle;
        }
    }

    private void Render()
    {
        frame = scene.Render(game.Time, game.ViewPose(player), game.ViewState() with { Paused = !playing,AutoPaused=autoPaused });
        Invalidate();
    }

    private void SelectBuffer()
    {
        bool direct=playing&&canvas.CanCompose&&(!timing||!referenceWindow);
        if(singleBuffer==direct)return;
        singleBuffer=direct;
        SetStyle(ControlStyles.OptimizedDoubleBuffer,!direct);
        SetStyle(ControlStyles.Opaque,direct);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if(singleBuffer&&frame!=null&&volumeEdit==null&&canvas.CanCompose)
        {
            if(timing)painted++;
            canvas.Compose(frame,scene.DetailedLinework,showFps?fps:null,decorate);
            if(flyerTiming!=null||scaleMeter!=null)copyStart=Stopwatch.GetTimestamp();
            bool native=canvas.Present(e.Graphics,!testImageCopy&&(!verifying||timing));
            if(timing&&native)nativeCopies++;
            return;
        }
        DrawScene(e);PaintUpdate(e.Graphics);PaintShotMessage(e.Graphics);
    }
    private void Decorate(Graphics g)
    {
        RadioOverlay(g);
        PaintUpdate(g);
        PaintShotMessage(g);
    }
    private void DrawScene(PaintEventArgs e)
    {
        if(timing)painted++;
        if(volumeEdit!=null){if(briefing)DrawBriefing(e.Graphics);else DrawPause(e.Graphics);DrawVolume(e.Graphics);return;}
        if(gallery!=null){canvas.Paint(e.Graphics,gallery.Draw(),false,null);return;}
        if(briefing&&!playing){DrawBriefing(e.Graphics);return;}
        if(!playing&&!timing){DrawPause(e.Graphics);return;}
        if (frame != null) canvas.Paint(e.Graphics, frame, scene.DetailedLinework, showFps && playing ? fps : null);
        RadioOverlay(e.Graphics);
    }
    private void RadioOverlay(Graphics g)
    {
        if(playing&&showRadio&&adviser.Current is {} note)
            DrawTransmission(g,note,adviser.East,radioTime,radio.Level,mapRadio);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        canvas?.Resize(ClientSize);
        if(canvas!=null)SelectBuffer();
        if (!playing) return;
        if (WindowState == FormWindowState.Minimized) SetPlaying(false,automatic:true);
        else Recenter();
    }

    private void ToggleFull()
    {
        if (!full)
        {
            var screen = Screen.FromControl(this);
            windowState = WindowState;
            windowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = screen.Bounds;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = windowBounds;
            WindowState = windowState;
        }
        full = !full;
        if (playing) Recenter();
    }

    private void Recenter()
    {
        if (verifying) return;
        Cursor.Clip = RectangleToScreen(ClientRectangle);
        center = PointToScreen(new Point(ClientSize.Width / 2, ClientSize.Height / 2));
        Cursor.Position = center;
    }

    private void SetPlaying(bool active,bool automatic=false)
    {
        if (playing == active) return;
        escapeAt=null;playing = active;pauseTab=0;pauseHover=-1;
        SelectBuffer();
        autoPaused = !active&&automatic;
        if(active)briefing=false;
        else { radio.Silence(); game.CancelFieldKit(); }
        actions.Clear();
        down.Clear();
        fire = fireTap = aimTap = rightHeld = middleHeld = middleTap = jumpTap = false;
        player.StopMotion();
        camera.Reset();
        if (active)
        {
            if (!verifying)
            {
                oldCursor = Cursor.Position;
                oldClip = Cursor.Clip;
                Cursor.Hide();
                Recenter();
            }
            if(!verifying||timing)fineTimer = timeBeginPeriod(1) == 0;
            fpsStart = last = clock.Elapsed.TotalSeconds;
            frames = 0;
            fps = "— FPS";
        }
        else if(timing){if(fineTimer) timeEndPeriod(1);fineTimer=false;}
        else if (!verifying)
        {
            if (fineTimer) timeEndPeriod(1);
            fineTimer = false;
            Cursor.Clip = oldClip == SystemInformation.VirtualScreen ? Rectangle.Empty : oldClip;
            Cursor.Show();
            if (ContainsFocus) Cursor.Position = oldCursor;
        }
        if (!Disposing && !IsDisposed) Render();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if(!playing){down.Clear();Invalidate();}
    }
    protected override void OnDeactivate(EventArgs e)
    {
        SetPlaying(false,automatic:true);
        down.Clear();
        base.OnDeactivate(e);
    }

    protected override void OnResizeBegin(EventArgs e)
    {
        SetPlaying(false);
        base.OnResizeBegin(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Tab or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter || base.IsInputKey(keyData);

    private void HelpWindow()
    {
        SetPlaying(false);
        using (var help = new Form { Text = Text, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(780, 560), ShowInTaskbar = false })
        {
            help.Controls.Add(new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, DetectUrls = false,
                BackColor = Color.FromArgb(16, 28, 43), ForeColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.None, Text = Program.Guide() });
            help.ShowDialog(this);
        }
        down.Clear();
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Alt) { base.OnKeyDown(e); return; }
        e.SuppressKeyPress = true;
        if(updates.Open)
        {
            if(!down.Add(e.KeyCode))return;
            if(e.KeyCode==Keys.F11)ToggleFull();
            else if(e.KeyCode is Keys.F12 or Keys.PrintScreen)TakeShot();
            else updates.Key((int)e.KeyCode);
            Invalidate();return;
        }
        if((gallery!=null||briefing&&e.KeyCode is (Keys.G or Keys.C))&&e.KeyCode is not(Keys.F11 or Keys.PrintScreen or Keys.F12))
        {
            if(down.Add(e.KeyCode)||e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
                GalleryKey((int)e.KeyCode);
            return;
        }
        if(e.KeyCode==Keys.F9)
        {
            if(down.Contains(Keys.F9))return;
            SetPlaying(false);down.Add(Keys.F9);updates.Toggle();Invalidate();return;
        }
        if(e.KeyCode is Keys.PrintScreen or Keys.F12){if(down.Add(e.KeyCode))TakeShot();return;}
        if(volumeEdit!=null){if(down.Add(e.KeyCode)||e.KeyCode is Keys.Left or Keys.Right)MixKey(e.KeyCode);return;}
        if (!down.Add(e.KeyCode)) return;
        if(briefing&&e.KeyCode is not (Keys.F1 or Keys.F11))
        {LobbyKey(e.KeyCode,e.Shift);if(playing)down.Add(e.KeyCode);return;}
        if(!playing&&!briefing&&e.KeyCode is Keys.Escape or Keys.Enter){SetPlaying(true);down.Add(e.KeyCode);return;}
        switch (e.KeyCode)
        {
            case Keys.F1: HelpWindow();return;
            case Keys.F4:
                if(!playing)PickMatch(!scene.Arena.Demolition);
                return;
            case Keys.F8:
                if(scene.Arena.Demolition)return;
                if(!verifying)OpenRoom(false);
                return;
            case Keys.F2: scene.DetailedLinework = !scene.DetailedLinework; Render(); return;
            case Keys.F3: showFps = !showFps; Invalidate(); return;
            case Keys.F11: ToggleFull(); return;
            case Keys.F6: SetPlaying(!playing); down.Add(Keys.F6); return;
            case Keys.Escape:
                if (!game.MenuOpen&&!game.EscapeHandledBySupport) { PauseFromEscape(); return; }
                escapeAt = clock.Elapsed.TotalSeconds;
                break;
            case Keys.Space: jumpTap = playing; break;
        }
        if (playing) actions.Press((int)e.KeyCode, false);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if(e.KeyCode==Keys.Escape)escapeAt=null;
        bool seen=down.Remove(e.KeyCode);
        if(!seen&&!e.Alt&&e.KeyCode==Keys.PrintScreen&&ContainsFocus)TakeShot();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if(playing)return;
        if(updates.Open)
        {
            var p=canvas.Local(e.Location);updates.Move(p.X,p.Y);Invalidate();return;
        }
        if(gallery!=null)
        {
            var hover=canvas.Local(e.Location);gallery.Hover=new V(hover.X,hover.Y,0);
            if(!orbitFrom.HasValue)Invalidate();
            if(e.Button==MouseButtons.Left&&orbitFrom==null&&gallery.Hit(hover.X,hover.Y) is var seek&&seek>=0x3000)
            {GalleryKey(seek);return;}
            if(orbitFrom is {} start&&e.Button==MouseButtons.Left)
            {gallery.Drag(e.X-start.X,e.Y-start.Y);orbitFrom=e.Location;Invalidate();}
            return;
        }
        if(volumeEdit!=null){MoveVolume(e.Location);return;}
        if(!briefing)
        {
            int hit=PauseHit(e.Location,out _);
            if(hit!=pauseHover){pauseHover=hit;Invalidate();}
            return;
        }
        int button=LobbyButton(e.Location,out _);
        if(hot!=button){hot=button;Invalidate();}
    }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if(updates.Open)return;
        if(gallery!=null){GalleryKey(e.Delta>0?KeyActions.PreviousWeapon:KeyActions.NextWeapon);return;}
        if(volumeEdit!=null){WheelVolume(e.Location,Math.Sign(e.Delta));return;}
        if(playing)actions.Wheel(e.Delta);
        else if(!briefing&&PauseHit(e.Location,out _)==5)PauseCommand(5,Math.Sign(e.Delta));
        else if(briefing&&LobbyButton(e.Location,out _) is >=4 and <=10 and int id)Adjust(id,Math.Sign(e.Delta));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (!playing)
        {
            if(e.Button!=MouseButtons.Left)return;
            var p=canvas.Local(e.Location);
            if(updates.Open){updates.Click(p.X,p.Y);Invalidate();return;}
            if(gallery!=null)
            {
                int k=gallery.Hit(p.X,p.Y);
                if(k!=0)GalleryKey(k);else orbitFrom=e.Location;
                return;
            }
            if(briefing&&volumeEdit==null&&p.X>=470&&p.X<676&&p.Y>=44&&p.Y<100){GalleryKey('C');return;}
            if(briefing&&volumeEdit==null&&p.X>=736&&p.X<=943&&p.Y>=814&&p.Y<878){GalleryKey('G');return;}
            if(volumeEdit==null&&updates.BadgeHit(p.X,p.Y,briefing)){updates.Toggle();Invalidate();return;}
            if(volumeEdit!=null){ClickVolume(e.Location);return;}
            if(briefing&&LobbyButton(e.Location,out _)==7&&canvas.Local(e.Location).X<1450){OpenVolume();return;}
            if(briefing)Adjust(LobbyButton(e.Location,out int dir),dir);
            else PauseCommand(PauseHit(e.Location,out int direction),direction);
            return;
        }
        if (e.Button == MouseButtons.Left) fire = fireTap = true;
        if (e.Button == MouseButtons.Right) rightHeld = aimTap = true;
        if (e.Button == MouseButtons.Middle) middleHeld = middleTap = true;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left){fire=false;volumeDrag=-1;orbitFrom=null;}
        if (e.Button == MouseButtons.Right) rightHeld=false;
        if (e.Button == MouseButtons.Middle) middleHeld=false;
    }

    private void TickGame(double dt, int dx, int dy)
    {
        if (!playing) return;
        bool Held(Keys key) => down.Contains(key);
        int Axis(Keys a, Keys b) => (Held(a) ? 1 : 0) - (Held(b) ? 1 : 0);
        var input = new GameInput(Axis(Keys.W, Keys.S), Axis(Keys.D, Keys.A), Held(Keys.ShiftKey),
            dx, dy, fire || fireTap, aimTap, actions.Drain(), Held(Keys.Space) || jumpTap,
            Held(Keys.ControlKey), Held(Keys.Tab)) { UseHeld = Held(Keys.E), SpaceHeld = Held(Keys.Space),
            WeaponHeld = Held(Keys.D1) || Held(Keys.NumPad1),
            ToolHeld = Held(Keys.D5) || Held(Keys.NumPad5),
            RightHeld = rightHeld, Middle = middleHeld || middleTap,
            PointerScale = Math.Max(1600d/Math.Max(1,ClientSize.Width),900d/Math.Max(1,ClientSize.Height)) };
        fireTap = jumpTap = aimTap = middleTap = false;
        if(driveTiming)input=flyerTiming!=null?FlyerTrial.Controls(framesMs.Count-1):FrameTrial.Controls(framesMs.Count-1);
        if(mapTiming)input=FrameTrial.MapControls(framesMs.Count-1,game.MapOpen);
        if (game.Advance(player, input, dt)) camera.Reset();
        if(timing&&game.Driving)drivenSteps++;
        if(mapTiming&&game.MapOpen){mapSteps++;if(game.MapScaleLevel>0)zoomSteps++;}
        var pose = camera.Follow(game.ViewPose(player), dt);
        var state=game.ViewState();
        flyerTiming?.Presented(state);
        if(!verifying)updates.Match(state.MatchComplete);
        Listen(state);
        if(dropTiming)
        {
            // Cycle just the view, independently of supply and respawn timers.
            // Full start-to-finish flight logic runs in TransferCheck.
            double age=(framesMs.Count%120)*FrameTrial.Step;
            var pod=new DropPod(0,new V(-1144,973,64.03),game.Time+DropPod.Duration-age,true);
            pose=pod.Inside(game.Time);
            state=state with{Dead=true,Menu=-1,Score=false,Field=default,
                Front=state.Front with{Flight=pod},Pods=new[]{pod}};
        }
        if(worksTiming!=null)pose=worksTiming.Observe(state);
        if(fallTiming){pose=FrameTrial.FallCamera;state=FrameTrial.Falls(state,framesMs.Count);}
        if(scaleMeter!=null)
        {
            scaleMeter.Trial.Observe(framesMs.Count-1,ref pose,ref state);
            scaleMeter.World(game,state);
        }
        if(flyerTiming!=null||scaleMeter!=null)projectStart=Stopwatch.GetTimestamp();
        frame = projection.Draw(scene,game.Time,pose,state);
    }

    // Only draw when the window queue is empty. Yield between frames and stop
    // waking entirely when paused. MSG includes a private DWORD after its POINT.
    [StructLayout(LayoutKind.Sequential)]
    private struct Msg { public nint Window; public uint Id; public nuint WParam; public nint LParam; public uint Time; public Point Point; public uint Extra; }
    [DllImport("user32.dll", EntryPoint = "PeekMessageW")]
    private static extern bool PeekMessage(out Msg message, nint hwnd, uint first, uint last, uint remove);
    [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint period);

    private void OnIdle(object? sender, EventArgs e)
    {
        while (playing && !PeekMessage(out _, 0, 0, 0, 0))
        {
            double now = clock.Elapsed.TotalSeconds;
            if (now - last < 1d / 120) { Thread.Sleep(1); continue; }
            if (HoldPause(now)) { PauseFromEscape(); return; }
            var p = timing?center:Cursor.Position;
            if (!timing && p != center) Cursor.Position = center;
            if(timing)framesMs.Add((now-last)*1000);
            game.Presented(now-last);
            scaleMeter?.Begin();
            long start=flyerTiming==null&&scaleMeter==null?0:Stopwatch.GetTimestamp();
            TickGame(timing&&scaleMeter?.Trial.Live!=true?FrameTrial.Step:Math.Min(.08, now - last), p.X - center.X, p.Y - center.Y);
            last = now;
            long paint=flyerTiming==null&&scaleMeter==null?0:Stopwatch.GetTimestamp();
            Refresh();
            scaleMeter?.End(framesMs.Count,frame!.Polygons.Count,start,projectStart,paint,canvas.RasterEnd,copyStart,Stopwatch.GetTimestamp());
            if(flyerTiming!=null)MeasureFlyer(start,paint,Stopwatch.GetTimestamp());
            if(timing&&(scaleMeter?.Complete??framesMs.Count>=FrameTrial.Total))
            {
                scaleMeter?.Finish(frame!);
                Close();return;
            }
            frames++;
            if (now - fpsStart >= .5)
            {
                fps = $"{frames / (now - fpsStart):F0} FPS";
                frames = 0;
                fpsStart = now;
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            Application.Idle -= OnIdle;
            SetPlaying(false);
            game.EndRecording();game.Disconnect();
            galleryTimer.Dispose();updateTimer.Dispose();
            shotNotice.Dispose();radio.Dispose();portraits.Dispose();maps.Dispose();harbor.Dispose();audio.Dispose();
            canvas.Dispose();
        }
        base.Dispose(disposing);
    }
}
