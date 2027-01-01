#if NANOCAD26
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
namespace CadDustLab;

// A modeless client inside Intercept.dll. No native CAD objects, system-wide
// input hooks or nested application message loop are needed for this view.
internal sealed class CadMatchForm:Form
{
    private readonly Func<MatchPlan,bool> returnToModel;
    private readonly Action<string> note;
    private readonly System.Windows.Forms.Timer pulse=new(){Interval=15};
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private readonly Canvas canvas=new();
    private readonly DisplayProjection display=new();
    private readonly CameraSmoother camera=new();
    private readonly GameAudio audio=new();
    private readonly KeyActions actions=new();
    private readonly HashSet<Keys> held=new();
    private Adviser adviser=new();
    private MatchPlan plan;
    private Scene scene=null!;
    private Combat game=null!;
    private Player player=null!;
    private Frame? picture;
    private ModelMenu? menu;
    private bool playing,locked,fire,tap,aim,right,middle,midTap,jump,updating,room,closed;
    private double last,counterAt,presentedAt;
    private int frames,fps;
    private Point saved;
    private Rectangle savedClip;
    internal CombatPreferences Preferences=>game.Preferences;
    internal bool Detail=>scene.DetailedLinework;
    internal string Status=>$"Перехват   {scene.Arena.Name(game.Language)}   {fps} FPS   {game.Time:F1} с";
    internal CadMatchForm(MatchPlan initial,bool setup,Func<MatchPlan,bool> swap,Action<string> log)
    {
        returnToModel=swap;note=log;
        StartPosition=FormStartPosition.CenterScreen;
        KeyPreview=true;
        DoubleBuffered=true;
        BackColor=Color.FromArgb(10,21,34);
        MinimumSize=new Size(676,419);
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        int w=Math.Min(1440,Math.Min(area.Width-70,(area.Height-122)*16/9));
        ClientSize=new Size(w,w*9/16);
        canvas.Resize(ClientSize);
        ArmyPaint.Load();
        BeginMatch(initial);
        if(setup)Edit();
        pulse.Tick+=Tick;
        Shown+=(_,_)=>{pulse.Start();Resume();};
    }
    private string? startupWarning;
    internal void SaveKit(){if(!closed)game.FlushInfantry();}
    private void ReleaseMatch()
    {
        if(game==null)return;
        game.MixChanged-=audio.UpdateLevels;
        game.Played-=audio.Play;
        game.Stepped-=audio.Enqueue;
        game.EndRecording();
        game.Disconnect();
    }
    private void BeginMatch(MatchPlan next)
    {
        var world=next.Create();
        ReleaseMatch();
        (scene,player,game)=world;
        plan=next;menu=null;startupWarning=null;
        audio.UpdateLevels(game.Levels);
        game.MixChanged+=audio.UpdateLevels;
        game.Played+=audio.Play;
        game.Stepped+=audio.Enqueue;
        game.ReadCameraChoice();
        game.UseGaragePresets();
        game.UseInfantryPresets();
        game.RecordMatches("nanoCAD 26 Window");
        MatchPreset.FollowControls(game,plan);
        camera.Reset();
        adviser=new();
        ClearInput();
        Draw(0);
    }
    internal void Edit()
    {
        var saved=MatchPreset.Read(game.Levels);
        var draft=MatchPlan.From(scene,game,plan.Fps) with{RadioMode=saved?.RadioMode??plan.RadioMode};
        menu=new ModelMenu(game.Time==0?saved??draft:draft,game.MaxBots,game.Time>0,saved){InWindow=true};
        audio.SilenceRadio();ClearInput();
        if(Visible)Resume();
    }
    internal void Details(){scene.DetailedLinework=!scene.DetailedLinework;Draw(0);}
    internal void Room()
    {
        var choice=menu?.Draft??MatchPlan.From(scene,game,plan.Fps);
        if(room||choice.Map.Demolition)return;
        Pause();room=true;
        try
        {
            using var picker=new RoomPicker(choice.Map.Snow,choice.TeamSettings.BotCount,game.RoomLink,game.Time>0);
            if(picker.ShowDialog(this)!=DialogResult.OK||closed)return;
            if(picker.ExitRequested){game.Disconnect();return;}
            var session=picker.Take();
            if(session==null)return;
            try
            {
                if(menu!=null||scene.Arena.Snow!=session.Snow)
                    BeginMatch(choice.WithMap(session.Snow?ArenaDefinition.Glacier:ArenaDefinition.Port));
                game.Attach(session);
                menu=null;
            }
            catch{session.Dispose();throw;}
        }
        finally{room=false;if(!closed)Resume();}
    }
    private void ClearInput()
    {
        held.Clear();actions.Clear();
        tap=fire=aim=right=middle=midTap=jump=false;
        last=counterAt=clock.Elapsed.TotalSeconds;
        frames=0;presentedAt=0;player.StopMotion();
    }
    private Point Center=>PointToScreen(new Point(ClientSize.Width/2,ClientSize.Height/2));
    private void CaptureCursor()
    {
        if(!playing||!ContainsFocus||WindowState==FormWindowState.Minimized)return;
        if(!locked)
        {
            saved=Cursor.Position;savedClip=Cursor.Clip;
            Cursor.Hide();locked=true;
        }
        Cursor.Clip=RectangleToScreen(ClientRectangle);
        Cursor.Position=Center;
    }
    private void Unlock()
    {
        if(!locked)return;
        locked=false;
        Cursor.Clip=savedClip==SystemInformation.VirtualScreen?Rectangle.Empty:savedClip;
        Cursor.Show();
        if(ContainsFocus)Cursor.Position=saved;
    }
    internal void Resume()
    {
        if(closed||room||!Visible)return;
        if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        Activate();Focus();
        if(!ContainsFocus)return;
        ClearInput();playing=true;CaptureCursor();
        menu?.Refresh();Draw(0);
    }
    private void Pause()
    {
        if(closed)return;
        playing=false;Unlock();ClearInput();
        game.CancelFieldKit();audio.SilenceRadio();Draw(0);
    }
    protected override bool IsInputKey(Keys key)=>KeyActions.IsAction(KeyActions.Normalize((int)(key&Keys.KeyCode)))||
        (key&Keys.KeyCode) is Keys.Tab or Keys.Space||base.IsInputKey(key);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(e.Alt){base.OnKeyDown(e);return;}
        e.SuppressKeyPress=true;
        if(!held.Add(e.KeyCode))return;
        switch(e.KeyCode)
        {
            case Keys.F6:if(playing)Pause();else Resume();held.Add(Keys.F6);return;
            case Keys.F4:Edit();held.Add(Keys.F4);return;
            case Keys.F8:Room();held.Add(Keys.F8);return;
            case Keys.F2:Details();return;
            case Keys.F3:plan=plan with{Fps=!plan.Fps};return;
            case Keys.F12:case Keys.PrintScreen:
                if(picture is {} frame)note(GameShot.TrySave(()=>GameShot.DrawModel(frame)));
                return;
            case Keys.Space:jump=playing;break;
            case Keys.Escape:
                if(menu==null&&!game.MenuOpen&&!game.EscapeHandledBySupport)
                {
                    if(playing)Pause();else Resume();
                    held.Add(Keys.Escape);return;
                }
                break;
        }
        if(playing)actions.Press((int)e.KeyCode,false);
    }
    protected override void OnKeyUp(KeyEventArgs e)=>held.Remove(e.KeyCode);
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if(!playing){if(e.Button==MouseButtons.Left)Resume();return;}
        if(e.Button==MouseButtons.Left)fire=tap=true;
        if(e.Button==MouseButtons.Right)right=aim=true;
        if(e.Button==MouseButtons.Middle)middle=midTap=true;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if(e.Button==MouseButtons.Left)fire=false;
        if(e.Button==MouseButtons.Right)right=false;
        if(e.Button==MouseButtons.Middle)middle=false;
    }
    protected override void OnMouseWheel(MouseEventArgs e){if(playing)actions.Wheel(e.Delta);}
    protected override void OnDeactivate(EventArgs e)
    {
        if(playing&&!closed)Pause();
        base.OnDeactivate(e);
    }
    protected override void OnResizeBegin(EventArgs e)
    {
        if(playing)Pause();
        base.OnResizeBegin(e);
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if(closed||canvas==null)return;
        if(WindowState==FormWindowState.Minimized){if(playing)Pause();return;}
        if(ClientSize.Width<=0||ClientSize.Height<=0)return;
        canvas.Resize(ClientSize);
        if(locked)CaptureCursor();
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(!closed&&picture is {} frame)canvas.Paint(e.Graphics,frame,scene.DetailedLinework,null);
    }
    private GameInput Input()
    {
        bool Key(Keys k)=>held.Contains(k);
        int Axis(Keys a,Keys b)=>(Key(a)?1:0)-(Key(b)?1:0);
        var middlePoint=Center;
        var pos=Cursor.Position;
        if(pos!=middlePoint)Cursor.Position=middlePoint;
        var value=new GameInput(Axis(Keys.W,Keys.S),Axis(Keys.D,Keys.A),Key(Keys.ShiftKey),
            pos.X-middlePoint.X,pos.Y-middlePoint.Y,fire||tap,aim,actions.Drain(),Key(Keys.Space)||jump,
            Key(Keys.ControlKey),Key(Keys.Tab)){UseHeld=Key(Keys.E),SpaceHeld=Key(Keys.Space),
            WeaponHeld=Key(Keys.D1)||Key(Keys.NumPad1),
            ToolHeld=Key(Keys.D5)||Key(Keys.NumPad5),RightHeld=right,Middle=middle||midTap,
            PointerScale=Math.Max(1600d/Math.Max(1,ClientSize.Width),900d/Math.Max(1,ClientSize.Height))};
        tap=aim=jump=midTap=false;
        return value;
    }
    private void Tick(object? sender,EventArgs args)
    {
        if(closed||!playing||room||updating)return;
        updating=true;
        try
        {
            if(!ContainsFocus||WindowState==FormWindowState.Minimized){Pause();return;}
            double now=clock.Elapsed.TotalSeconds;
            double dt=Math.Clamp(now-last,0,.08);last=now;
            var input=Input();
            if(menu!=null)
            {
                bool before=menu.InWindow;
                var choice=menu.Read(input);
                if(before!=menu.InWindow)startupWarning=null;
                if(choice==MenuChoice.Edit){if(menu.Dirty)Draw(0);return;}
                if(choice==MenuChoice.Network){Room();return;}
                if(choice==MenuChoice.Start)
                {
                    var requested=menu.Draft;
                    if(!menu.InWindow)
                    {
                        Pause();
                        SaveKit();
                        if(returnToModel(requested)){Close();return;}
                        startupWarning=game.Language.Pick("Откройте «Модель» в исходном чертеже и завершите команду",
                            "Open Model in the original drawing and finish the active command");
                        Resume();return;
                    }
                    BeginMatch(requested);
                    MatchPreset.Save(requested);
                    if(!CadDisplay.Set(true))note("Не удалось сохранить режим запуска.");
                }
                else{menu=null;startupWarning=null;ClearInput();}
                Draw(0);return;
            }
            if(game.Advance(player,input,dt))camera.Reset();
            Draw(dt);
            if(presentedAt>0)game.Presented(now-presentedAt);
            presentedAt=now;frames++;
            if(now-counterAt>.6){fps=(int)Math.Round(frames/(now-counterAt));counterAt=now;frames=0;}
        }
        catch(Exception ex)
        {
            playing=false;Unlock();
            note("Перехват / "+ex.Message);
            Close();
        }
        finally{updating=false;}
    }
    private void Draw(double dt)
    {
        if(closed)return;
        if(menu!=null)picture=menu.Draw(playing);
        else
        {
            var state=game.ViewState() with{Paused=!playing,Fps=plan.Fps?fps:0};
            if(!playing||!state.SoundOn||state.Levels.Radio==0)audio.SilenceRadio();
            if(playing)
            {
                var line=adviser.Read(state);
                if(line!=null&&state.SoundOn&&state.Levels.Radio>0&&state.Language==UiLanguage.Russian)
                    audio.Say(line,adviser.East);
                if(adviser.Current is {} text)state=state with{Transmission=text};
            }
            picture=display.Draw(scene,game.Time,camera.Follow(game.ViewPose(player),dt),state);
        }
        string title=game.Language.Pick("Перехват  /  nanoCAD 26","Intercept  /  nanoCAD 26")+
            (playing?game.Language.Pick("    F4  Меню     F6  Пауза","    F4  Menu     F6  Pause"):
                    game.Language.Pick("    F4  Меню     F6  Продолжить","    F4  Menu     F6  Resume"));
        if(menu!=null&&startupWarning!=null)title+="    /    "+startupWarning;
        if(Text!=title)Text=title;
        Invalidate();
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing&&!closed)
        {
            closed=true;playing=false;
            Unlock();
            pulse.Stop();pulse.Dispose();
            BestEffort.Run(ReleaseMatch);
            audio.Dispose();
            canvas.Dispose();
        }
        base.Dispose(disposing);
    }
}
#endif
