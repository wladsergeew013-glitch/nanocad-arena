using System.Diagnostics;
using static CadDustLab.Sdl;

namespace CadDustLab;

internal sealed class Program : IDisposable
{
    private readonly Display display;
    private readonly GameAudio audio=new();
    private readonly CameraSmoother camera=new();
    private readonly Input input=new();
    private readonly UpdatePanel updates=new(Updates.Feed);
    private readonly Adviser adviser=new();
    private readonly bool testing, sound;
    private Scene scene=Scene.Load(ArenaDefinition.Port);
    private readonly DisplayProjection projection=new();
    private Player player;
    private Combat game;
    private ModelMenu? menu;
    private MatchPlan? lastChoice;
    private bool running=true,playing,started,showFps=true,saveShot,autoPaused;
    private int fps,frames;

    static int Main(string[] args)
    {
        try
        {
            bool verify=args is ["--verify",_];
            if(!verify&&!Access.Launch(args))return 0;
            if(!verify&&args.Length!=0&&!Updates.OpenAtStartup){Console.Error.WriteLine("Intercept [--verify DIRECTORY]");return 2;}
            using var app=new Program(verify);
            if(verify)app.Verify(args[1]);
            else app.Run();
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }

    private Program(bool verify)
    {
        testing=verify;
        if(!verify&&Updates.OpenAtStartup)updates.Toggle();
        player=new Player(scene);
        game=new Combat(scene,true);
        if(!testing)
        {
            ArmyPaint.Load();game.SetLevels(MixLevels.Read());
            lastChoice=MatchPreset.Read(game.Levels);
        }
        menu=new ModelMenu(lastChoice??MatchPlan.From(scene,game,showFps),game.MaxBots,false,lastChoice);
        display=new Display(verify);
        sound=SDL_InitSubSystem(Audio)==0;
        if(!sound)Console.Error.WriteLine(Error);
    }

    private void Start(MatchPlan draft)
    {
        game.EndRecording();
        game.Disconnect();
        (scene,player,game)=draft.Create();
        showFps=draft.Fps;
        lastChoice=draft;
        if(!testing)
        {
            MatchPreset.Save(draft);
            MatchPreset.FollowControls(game,draft,saved=>lastChoice=saved);
            game.ReadCameraChoice();game.UseGaragePresets();game.UseInfantryPresets();
            game.RecordMatches("Linux x64");
            audio.UpdateLevels(game.Levels);
            game.MixChanged+=audio.UpdateLevels;
        }
        if(sound)
        {
            game.Played+=audio.Play;
            game.Stepped+=audio.Enqueue;
        }
        adviser.Clear();
        camera.Reset();
        menu=null;
        started=true;
        Play(true);
    }

    private void Play(bool active,bool automatic=false)
    {
        playing=active;
        autoPaused=automatic;
        input.Clear();
        player.StopMotion();
        if(!active){audio.SilenceRadio();game.CancelFieldKit();}
        if(!testing)Check(SDL_SetRelativeMouseMode(active?1:0));
    }

    private void Handle(Event e)
    {
        if(e.Type==Quit){running=false;return;}
        if(e.Type==Window&&e.WindowEvent==FocusLost)
        {
            if(playing)Play(false,true);
            input.Clear();
            return;
        }
        if(updates.Open)
        {
            if(e.Type==KeyDown&&e.Repeat==0)
            {
                int code=Input.Key(e.ScanCode);
                if(code==0x73&&(e.Modifiers&0x300)!=0)running=false;
                else if(code==0x7a)display.Fullscreen();
                else if(code is 0x7b or 0x2c)saveShot=true;
                else updates.Key(code);
            }
            if(e.Type==Motion)updates.Move(e.X/Display.Scale,e.Y/Display.Scale);
            if(e.Type==ButtonDown&&e.Button==1)updates.Click(e.X/Display.Scale,e.Y/Display.Scale);
            return;
        }
        if(!playing&&e.Type==ButtonDown&&e.Button==1&&
            updates.BadgeHit(e.X/Display.Scale,e.Y/Display.Scale,menu!=null))
        {
            input.Clear();updates.Toggle();return;
        }
        if(e.Type==KeyDown)
        {
            if(e.Repeat!=0)return;
            int key=Input.Key(e.ScanCode);
            if(key==0x73&&(e.Modifiers&0x300)!=0){running=false;return;}
            if(key==0x78){if(playing)Play(false);input.Clear();updates.Toggle();return;}
            if(key==0x7a){display.Fullscreen();return;}
            if(key is 0x7b or 0x2c){saveShot=true;return;}
            if(key==0x70)
            {
                if(playing)Play(false);
                display.Message("1–3   Карта     4–5   Сторона     Enter   Начать\nWASD   Движение     M   Карта     I   Инвентарь     H   Настройки\nF4   Новый матч     Esc / F6   Пауза или продолжение\nF9   Обновления     F11   Полный экран     F12   Снимок     Alt+F4   Выход");
                return;
            }
            if(menu!=null)
            {
                if(key==0x75){Start(menu.Draft);return;}
            }
            else
            {
                if(key==0x71){scene.DetailedLinework=!scene.DetailedLinework;return;}
                if(key==0x72){showFps=!showFps;return;}
                if(key==0x73)
                {
                    Play(false);
                    menu=new ModelMenu(MatchPlan.From(scene,game,showFps),game.MaxBots,true,
                        lastChoice?.WithAudio(game.Levels));
                    return;
                }
                if(key==0x75||(!playing&&key is 13 or 27)||
                    (key==27&&!game.MenuOpen&&!game.EscapeHandledBySupport)){Play(!playing);return;}
            }
        }
        if(menu!=null)
        {
            if(e.Type is Motion or ButtonDown)menu.Hover(e.X,e.Y);
            if(e.Type==Motion)return;
        }
        else if(!playing)
        {
            if(e.Type==ButtonDown&&e.Button==1&&e.X/Display.Scale is >=99 and <=678
                &&e.Y/Display.Scale is >=521 and <=596)Play(true);
            return;
        }
        input.Read(e);
    }

    private Frame Step(double dt)
    {
        var keys=input.Take();
        if(menu!=null)
        {
            switch(menu.Read(keys))
            {
                case MenuChoice.Cancel:
                    if(!started){running=false;return menu.Draw(true);}
                    menu=null;
                    input.Clear();
                    break;
                case MenuChoice.Start: Start(menu.Draft);break;
                default: return menu.CurrentFrame();
            }
            keys=default;
        }
        if(playing&&game.Advance(player,keys,dt))camera.Reset();
        var state=game.ViewState() with {Paused=!playing,AutoPaused=autoPaused};
        if(!testing&&playing)updates.Match(state.MatchComplete);
        var pose=game.ViewPose(player);
        var frame=projection.Draw(scene,game.Time,playing?camera.Follow(pose,dt):pose,state);
        if(!playing)return frame;
        var line=adviser.Read(state);
        if(sound&&state.SoundOn&&state.Levels.Radio>0&&state.Language==UiLanguage.Russian&&line!=null)
            audio.Say(line,adviser.East);
        if(adviser.Current is {} note&&state.Menu<0&&!state.Score&&!state.Field.Open&&!state.Front.Flight.HasValue)
        {
            PortHud.Box(frame.Polygons,-760,25,440,76,0x081522);
            frame.Labels.Add(new(new V(-745,73,90),note.Head,18,0x65F4D6));
            frame.Labels.Add(new(new V(-745,44,90),note.Text,20,0xFFFFFF));
        }
        if(showFps&&fps>0)
        {
            PortHud.Box(frame.Polygons,640,416,152,30,0x101C2B);
            frame.Labels.Add(new(new V(650,422,90),$"{fps} FPS",20,0x64EACD));
        }
        return frame;
    }

    private void Paint(Frame frame)
    {
        updates.Compact=menu?.Draft.Map.Demolition==true;
        display.Draw(frame,playing&&scene.DetailedLinework,updates,menu!=null,!playing||updates.Ended);
    }

    private void Run()
    {
        var clock=Stopwatch.StartNew();
        double last=0,start=0;
        while(running)
        {
            while(SDL_PollEvent(out var e)!=0)Handle(e);
            if(!running)break;
            double now=clock.Elapsed.TotalSeconds;
            if(now-start>=1){fps=(int)Math.Round(frames/(now-start));frames=0;start=now;}
            if(playing)game.Presented(now-last);
            var frame=Step(Math.Min(.08,now-last));
            last=now;
            Paint(frame);
            frames++;
            if(saveShot)
            {
                saveShot=false;
                string dir=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if(dir.Length==0)dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Pictures");
                try{display.Save(Path.Combine(dir,"Перехват",$"Intercept-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png"));}
                catch(IOException ex){Console.Error.WriteLine(ex.Message);}
            }
            int delay=(playing?8:33)-(int)((clock.Elapsed.TotalSeconds-now)*1000);
            if(delay>0)Thread.Sleep(delay);
        }
    }

    private static void VerifyPortraits(Frame frame,bool expected)
    {
        foreach(int left in new[]{65,504})
        {
            var colors=frame.Polygons.Where(p=>p.Points[0].X>=left-800&&p.Points[0].X<left+105-800
                &&p.Points[0].Y is >= -328 and <= -223).Select(p=>p.Color).Distinct().Count();
            if((colors>1000)!=expected)throw new InvalidOperationException("Faction portrait at "+left);
        }
    }

    private void Verify(string folder)
    {
        void Capture(string name)
        {
            Paint(Step(.025));
            display.Save(Path.Combine(folder,name+".png"));
        }
        void Press(int scan)
        {
            Handle(new Event{Type=KeyDown,ScanCode=scan});
            Handle(new Event{Type=KeyUp,ScanCode=scan});
        }
        Capture("menu");
        var first=menu!.CurrentFrame();
        if(!ReferenceEquals(first,menu.CurrentFrame()))throw new InvalidOperationException("Static lobby changed");
        VerifyPortraits(first,true);
        Press(32); // 3. Foundry has team insignia instead.
        VerifyPortraits(Step(.025),false);
        Press(30);
        VerifyPortraits(Step(.025),true);
        Press(66);
        if(!updates.Open)throw new InvalidOperationException("F9 did not open the panel");
        var sample=new Updates.Release(Updates.Current+1,"","","","","");
        foreach(var phase in new[]{UpdatePhase.Available,UpdatePhase.Downloading,UpdatePhase.Current,UpdatePhase.Offline})
        {
            updates.Preview=new(phase,sample,37,100);
            Capture("update-"+phase);
        }
        updates.Preview=null;
        Press(41);
        if(updates.Open||menu==null||!running)throw new InvalidOperationException("Escape left the lobby");
        Handle(new Event{Type=ButtonDown,Button=1,X=1090,Y=47});
        if(!updates.Open)throw new InvalidOperationException("Update badge click");
        Handle(new Event{Type=ButtonDown,Button=1,X=984,Y=176});
        if(updates.Open)throw new InvalidOperationException("Close updates");

        Handle(new Event{Type=ButtonDown,Button=1,X=150,Y=310});
        Handle(new Event{Type=ButtonUp,Button=1,X=150,Y=310});
        Step(.025);
        if(menu?.Draft.Map!=ArenaDefinition.Glacier)throw new InvalidOperationException("Menu click failed");
        int index=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        {
            if(started)Press(61); // F4
            Press(30+index);
            Press(40);
            Capture($"start-{index}");
            if(!playing||scene.Arena!=map)throw new InvalidOperationException("Map selection failed");
            FrameTrial.Prepare(scene,game,player);
            camera.Reset();
            Capture($"play-{index}");
            if(index==0)
            {
                Press(16); // M
                Capture("command");
                if(!game.MapOpen)throw new InvalidOperationException("Command map failed");

                // Use the host's relative SDL events and physical scan codes,
                // including a real mouse release and Esc without pausing.
                var pointer=game.ViewState().Front.Pointer;
                Handle(new Event { Type=Motion,
                    Dx=(int)Math.Round((-630-pointer.X)*Display.Scale),
                    Dy=(int)Math.Round((pointer.Y-340)*Display.Scale) });
                Handle(new Event{Type=ButtonDown,Button=1});Step(.025);
                Handle(new Event{Type=ButtonUp,Button=1});Capture("command-expanded");
                if(!game.ViewState().Field.View.Expanded)throw new InvalidOperationException("Expand map click");
                Press(12);Step(.025); // I
                Press(36);Capture("inventory"); // 7, preview a medical kit
                if(game.ViewState().Field.Inventory is not {Tool:1,Row:PackView.Utility})
                    throw new InvalidOperationException("Inventory preview");
                Press(10);Step(.025); // G
                Press(79);Capture("grenade-inventory"); // right arrow
                if(game.ViewState().Field.Inventory is not {Row:PackView.Grenades,Units:2})
                    throw new InvalidOperationException("Grenade quantity");

                Press(41);Step(.025); // Esc
                var restored=game.ViewState().Field;
                if(!playing||!restored.Open||restored.Inventory!=null||!restored.View.Expanded)
                    throw new InvalidOperationException("Escape lost the expanded map");
                Press(16);Step(.025);
                if(game.MapOpen)throw new InvalidOperationException("M return to match");
                Console.WriteLine("PASS SDL expanded map, inventory, medical kit, Escape and resume");
                var previous=game;
                Press(61); // F4: edit the draft without touching the running match.
                Press(32);
                Capture("edit-match");
                if(menu?.Draft.Map!=ArenaDefinition.Foundry)throw new InvalidOperationException("Draft edit failed");
                Press(21); // R
                Capture("restore-match");
                if(menu?.Draft!=lastChoice||menu?.Draft.Map!=map)throw new InvalidOperationException("Last match shortcut failed");
                Press(41); // Esc
                Step(.025);
                if(menu!=null||playing||game!=previous)throw new InvalidOperationException("Cancel replaced match");
                Press(63);
            }
            Press(63); // F6
            Capture($"pause-{index}");
            if(playing)throw new InvalidOperationException("Pause failed");
            index++;
        }
        Console.WriteLine("PASS 3 maps, input, pause, rendering");
        GrenadeChecks.Run(folder,(name,frame)=>{
            Paint(frame);
            display.Save(Path.Combine(folder,name+".png"));
        });
        Console.WriteLine("PASS 4 grenade paths, hand fuse, throw and recovery");
        VerifyProfiles(folder);
        string digest=Replay.Digest();
        File.WriteAllText(Path.Combine(folder,"replay.txt"),digest);
        Console.WriteLine("Linux "+digest);
    }

    private void VerifyProfiles(string folder)
    {
        var keyboard=new Input();
        foreach(int scan in new[]{5,37,38,19,21,27,40,28,12,41,6,9,13,23})
        {
            keyboard.Read(new Event{Type=KeyDown,ScanCode=scan});
            keyboard.Read(new Event{Type=KeyUp,ScanCode=scan});
        }
        if(keyboard.Take().Actions is not {} keys||!keys.SequenceEqual(new int[]{'B','8','9','P','R','X',13,'Y','I',27,'C','F','J','T'}))
            throw new InvalidOperationException("SDL profile and comparison keys");

        void Save(string name,Frame frame)
        {
            Paint(frame);
            display.Save(Path.Combine(folder,name+".png"));
        }
        using var report=File.CreateText(Path.Combine(folder,"profiles.txt"));
        var field=Scene.Load(ArenaDefinition.Port);
        foreach(var side in new[]{Team.T,Team.CT})
        {
            var root=Path.Combine(folder,"profile-check",Guid.NewGuid().ToString("N"));
            Combat.CheckTransfer(field,side,side==Team.T?UiLanguage.Russian:UiLanguage.English,root,report,Save);
            Combat.CheckComparison(folder,field,side,report,Save);
        }
        Console.WriteLine("PASS SDL loadout comparison, profile transfer and merge for both factions");
    }

    public void Dispose()
    {
        game.EndRecording();
        game.Disconnect();
        audio.Dispose();
        display.Dispose();
    }
}
