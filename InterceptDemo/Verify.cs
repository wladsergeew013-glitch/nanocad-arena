using System.Diagnostics;
using System.Drawing.Imaging;

namespace CadDustLab;

internal sealed partial class GameWindow
{
    // Exercise the shipped input handlers and frame painter without taking the
    // desktop cursor or sending keyboard events to other applications.
    internal void AuroraReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var graphics=Graphics.FromImage(bitmap);
        void PaintFrame(Frame shot)=>canvas.Paint(graphics,shot,false,null);
        AuroraChecks.Run(folder,(name,shot)=>{
            PaintFrame(shot);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        },PaintFrame);
    }
    internal void MossReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var graphics=Graphics.FromImage(bitmap);
        MossChecks.Run(folder,(name,shot)=>{
            canvas.Paint(graphics,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
    }
    internal void Verify(string folder)
    {
        Directory.CreateDirectory(folder);
        PresentationCheck.Verify(folder,frame!);
        Combat.FootCheck(folder);
        Combat.AudioReview(folder);
        Endurance.CheckJournal(folder);
        MossReview(folder);
        AuroraReview(folder);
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
        Check(guide.Contains("Based on nanoCAD Arena by @wladsergeew013-glitch") && guide.Contains("mihonder") && guide.Contains(".NET Foundation"), "Embedded guide and notices");
        Check(!typeof(GameWindow).Assembly.GetReferencedAssemblies().Any(a => a.Name is "hostmgd" or "hostdbmgd"), "CAD dependency");
        void Click(int x,int y)=>OnMouseDown(new(MouseButtons.Left,1,(int)(x*.8),(int)(y*.8),0));
        Save("start");
        Click(799,840);Check(gallery!=null&&briefing&&!playing,"Gallery opens from lobby");
        Save("menu-gallery");Tap(Keys.D2);Tap(Keys.Right);Tap(Keys.Escape);
        Check(gallery!=null,"Back one branch");Tap(Keys.G);
        Check(gallery==null&&briefing&&!playing,"Gallery closes to lobby");
        RoomPicker.CheckFlow(folder);
        Tap(Keys.F9);Check(updates.Open,"Update panel");
        updates.Preview=new(UpdatePhase.Available,new Updates.Release(Updates.Current+1,"","","","",""));
        Save("update-Available");
        updates.Preview=null;
        Tap(Keys.Escape);Check(!updates.Open&&briefing,"Close updates");
        Click(440,840);Check(updates.Open,"Update badge");
        Click(1230,220);Check(!updates.Open&&briefing,"Close updates with mouse");
        GameAudio.CheckMix(folder);
        testShotFolder=Path.Combine(folder,"shots");Tap(Keys.PrintScreen);
        string firstShot=pendingShot!.GetAwaiter().GetResult();
        Check(firstShot.StartsWith("Снимок")&&Directory.GetFiles(testShotFolder,"*.png").Length==1,"PrintScreen saves one PNG");
        Click(1075,412);Check(volumeEdit!=null,"Lobby sound panel");
        Click(903,270);OnMouseUp(new(MouseButtons.Left,1,0,0,0));
        Check(volumeEdit!.Master==50,"Volume slider");
        Tap(Keys.Down);Tap(Keys.Left);Check(volumeEdit.Steps==95,"Volume keyboard");
        Click(893,697);
        Check(audition==1&&audio.Levels==volumeEdit&&plan.Levels==MixLevels.Default,"temporary step audition");
        Tap(Keys.M);Check(!audio.Levels.Audible,"preview respects mute");
        Tap(Keys.M);Tap(Keys.Down);Tap(Keys.P);
        Check(audition==2&&audio.Levels.Audible,"preview effect from keyboard");
        Click(819,430);OnMouseUp(new(MouseButtons.Left,1,0,0,0));Save("volume");
        Tap(Keys.Escape);Check(plan.Levels==MixLevels.Default&&volumeEdit==null&&audio.Levels==volumeBefore,"Cancel audio edit");
        Click(1350,147);Check(draft.LeftHanded,"lobby left view");
        Click(1470,147);Check(!draft.LeftHanded,"lobby right view");
        Click(280,532);Click(724,726);Click(1500,209);Click(1500,277);Click(1500,344);Click(1500,420);
        Check(stagedBomb&&draft.Side==Team.CT&&draft.Difficulty==2&&!stagedSound&&draft.BotCount==10,"Foundry settings");
        Save("foundry");Tap(Keys.Enter);Step();
        Check(scene.Arena.Demolition&&game.Snapshot().Bomb.Enabled&&game.Difficulty==2&&game.PlayerTeam==Team.CT&&
              game.MouseSensitivity==11&&!game.SoundOn&&game.BotCount==10,"Apply settings");
        Check(singleBuffer&&!DoubleBuffered,"Gameplay uses one output buffer");
        Save("foundry-play");Tap(Keys.F12);Check(pendingShot!.GetAwaiter().GetResult().StartsWith("Снимок"),"F12 shot");
        Check(Directory.GetFiles(testShotFolder,"*.png").Length==2,"Screenshot no duplicates");
        foreach(var file in Directory.GetFiles(testShotFolder,"*.png")){using var image=new Bitmap(file);Check(image.Size==ClientSize,"Shot size");}
        testShotFolder=null;Tap(Keys.F6);var held=game;double paused=game.Time;
        Check(!singleBuffer&&DoubleBuffered,"Restore menu buffering on pause");
        Tap(Keys.F4);Check(briefing&&!stagedBomb,"Pause to lobby");Tap(Keys.Escape);
        Check(!briefing&&held==game&&paused==game.Time,"Cancel without losing a match");
        Tap(Keys.F4);Click(240,380);Click(210,730);Click(1245,209);Click(1245,277);Click(1245,344);Click(1500,420);
        Check(stagedIce&&draft.Side==Team.T&&draft.Difficulty==1&&stagedSound&&draft.BotCount==9,"Glacier settings");
        Save("glacier-menu");Click(1150,720);Step();Check(scene.Arena.Snow&&playing,"Start winter match");
        Save("glacier-start");VerifyQuarter(folder,Save);
        Tap(Keys.F6);Tap(Keys.F4);Click(210,225);Click(1150,725);
        Check(!scene.Arena.Demolition&&!scene.Arena.Snow&&playing&&!fireTap,"Start port");
        Step();Save("starter");Tap(Keys.D2);Step();Save("sidearm");
        Tap(Keys.B);Step();Save("shop");
        Tap(Keys.D5);Step();Save("heavy");
        Tap(Keys.D3);Step();Check(game.Weapon.Id!="cyclone"&&game.MenuOpen,"Locked by XP");Save("locked");
        Tap(Keys.F5);Step();Tap(Keys.B);Tap(Keys.D4);Step();Save("rifles");
        Tap(Keys.D4);Step();Check(game.Weapon.Id=="aug"&&game.Installed==0,"Stock ILOS");Save("ilos");
        Tap(Keys.B);Tap(Keys.E);Step();Save("modules");
        Tap(Keys.X);Step();Tap(Keys.B);Step();Tap(Keys.X);Step();
        Check(!game.Snapshot().ArcMode,"Infantry X reserved for module slot");
        OnMouseDown(new(MouseButtons.Middle,1,1,1,0));Step();
        OnMouseUp(new(MouseButtons.Middle,1,1,1,0));Step();
        Check(game.Snapshot().ArcMode,"Launcher mode");
        for(int i=0;i<22;i++)Step();
        Save("arc");
        Tap(Keys.F5);Step();Tap(Keys.B);Tap(Keys.E);Step();
        Tap(Keys.D1);Tap(Keys.Down);Tap(Keys.Enter);Step();Check(game.Installed.HasFlag(CadDustLab.Module.Focus),"Module");
        Tap(Keys.B);Step();Tap(Keys.F5);Step();
        Tap(Keys.B);Tap(Keys.D8);Step();Check(game.Snapshot().Pilot.Open,"Suits");Save("suits");Tap(Keys.B);Step();
        Tap(Keys.M);Step();Save("command");
        Tap(Keys.N);Tap(Keys.D3);Step();Check(game.Snapshot().Field.Build==3,"Construction");Save("build");Tap(Keys.M);Step();
        Tap(Keys.R);Tap(Keys.D1);Tap(Keys.G);Tap(Keys.B);Step();Check(game.Snapshot().Field.Direct,"Orders");Save("orders");
        Tap(Keys.X);Tap(Keys.R);Step();
        Tap(Keys.V);Step();
        Check(game.Snapshot().Field is {Open:true,Garage:false},"no remote factory");Save("command-no-garage");
        Tap(Keys.D5);Step();Save("tech");Tap(Keys.D1);Step();Check(game.Snapshot().Economy.Home is {Mask:0,Campus.Lab:0},"Research locked before laboratory");Tap(Keys.D0);Step();
        Tap(Keys.D4);Step();Check(game.Snapshot().Economy.Home.Generator==0,"No instant generator in warmup");
        Tap(Keys.D7);Step();Check(game.Snapshot().Economy.Home.Unit==1,"Vehicle");
        Tap(Keys.C);Step();
        Tap(Keys.B);Tap(Keys.NumPad6);Step();
        Check(game.Menu==4&&game.MenuOpen,"Snipers from arsenal");Save("snipers");
        Tap(Keys.D0);Tap(Keys.D4);Tap(Keys.D1);Step();
        Check(!game.MenuOpen&&game.Money==0&&game.Weapon.Id=="galil"&&game.Snapshot().Reserve==game.Weapon.Rule.Ammo.Limit,"Full starter load");
        Tap(Keys.H); Step();
        Check(game.MenuOpen, "Settings");
        Tap(Keys.Escape); Step();
        Check(!game.MenuOpen && playing, "Dismiss settings");
        Tap(Keys.F2); Check(scene.DetailedLinework, "Linework"); Tap(Keys.F2);
        Tap(Keys.F3); Check(!showFps, "FPS"); Tap(Keys.F3);
        OnKeyDown(new(Keys.Tab)); Step();
        Check(game.Snapshot().Score, "Scoreboard");Save("score");
        OnKeyUp(new(Keys.Tab));
        while (game.FreezeRemaining > 0) Step();
        Save("play");
        OnMouseDown(new(MouseButtons.Right,1,1,1,0));Step();
        Check(game.Scoped && game.Fov<90,"ADS");Save("aim");
        OnMouseDown(new(MouseButtons.Right,1,1,1,0));Step();
        Tap(Keys.V);Step();Check(game.WeaponHidden,"Hide");Tap(Keys.V);Step();
        OnMouseDown(new(MouseButtons.Left,1,1,1,0));Step();
        OnMouseUp(new(MouseButtons.Left,1,1,1,0));
        Check(game.Snapshot().Trails.Length>0,"Trace");
        game.HurtPlayer(28,player,player.Eye+new V(42,0,0));Step();Save("damage");
        Tap(Keys.D4);Step();Check(game.HasOrb&&!game.Pulse.HasValue,"Slot 4 never throws grenades");
        var carried=game.Weapon.Id;
        Tap(Keys.G);Step();Check(game.HasOrb&&game.Snapshot().BeltGrenades.Active&&game.Weapon.Id==carried,"G readies a grenade without consuming it");
        OnMouseDown(new(MouseButtons.Left,1,1,1,0));Step();
        OnMouseUp(new(MouseButtons.Left,1,1,1,0));
        for(int i=0;i<22;i++)Step();
        Check(!game.HasOrb&&game.Snapshot().Thrown.Any(c=>c.OwnerId==0)&&game.Weapon.Id==carried,"LMB throws once and keeps weapon");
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
        // On the expanded front a medic can already be over 550 units
        // down a different lane. Stage a local casualty without assigning
        // the rescue. Dispatch, movement and treatment run on normal ticks.
        var medic=game.Bots.First(b=>!b.Enemy&&b.Role==2&&b.Alive);
        var nearby=Enumerable.Range(0,12).Select(i=>player.Eye+
            new V(Math.Cos(i*Math.PI/6)*126,Math.Sin(i*Math.PI/6)*126,0))
            .First(p=>scene.CanOccupy(p)&&scene.Trace(player.Eye,p)>.999);
        medic.Eye=scene.GroundNear(nearby);
        medic.Path.Clear();medic.RepathAt=medic.DecideAt=0;medic.Waypoint=0;
        game.HurtPlayer(500,player);
        for(int i=0;i<65;i++)Step();
        Check(!game.MapOpen&&game.Dead,"Observer before map");
        Tap(Keys.M);Step();Check(game.MapOpen&&game.Dead,"Deployment screen");
        Save("deploy");
        var aidStatus=game.Snapshot().Support.Self;
        Check(aidStatus.Helper==medic.Id&&aidStatus.Stage is CareStage.Coming or CareStage.Treating,
            $"Medic on duty {aidStatus.Stage} / {aidStatus.Helper} / distance {(medic.Eye-player.Eye).Length:F1}");
        Tap(Keys.M);Step();Check(game.Dead&&!game.MapOpen,"M to casualty");
        Tap(Keys.M);Step();Check(game.Dead&&game.MapOpen,"M to deployment");
        for(int i=0;i<300&&game.Dead;i++)Step();
        Check(!game.Dead&&game.Health==50&&game.Armor==0&&!game.MapOpen,"Medic arrived in WinForms");
        game.HurtPlayer(500,player,ending:EndEffect.Helmet);
        for(int i=0;i<65;i++)Step();
        Check(!game.MapOpen&&game.Dead,"Final casualty stays on the field");
        Tap(Keys.M);Step();
        Check(game.MapOpen&&game.Dead&&game.Snapshot().Support.Self.Stage==CareStage.Deploy,"Final casualty cannot be revived");
        Save("deploy-final");
        for(int i=0;i<355;i++)Step();
        Check(game.Dead&&game.MapOpen,"No automatic respawn");
        Tap(Keys.Enter);Step();
        Check(!game.Dead&&!game.MapOpen,"Confirm deployment");
        for(int i=0;i<15;i++)Step();
        Save("arrival");
        OnDeactivate(EventArgs.Empty);
        var frozen = game.Time;
        Step();
        Check(!playing && game.Time == frozen && autoPaused && frame!.Labels.Any(l=>l.Text=="АВТОПАУЗА"), "Focus loss pauses time");
        Save("autopause");
        Click(300,425);Check(!playing&&pauseTab==1,"Pause settings");
        Click(1430,244);Check(game.MouseSensitivity==11,"Mouse sensitivity");Click(1190,244);
        Click(1270,166);Check(game.Snapshot().LeftHanded,"left hand in pause");
        Click(1088,244);Check(game.MouseSensitivity is 50 or 51,"direct sensitivity slider");
        Click(1395,166);Check(!game.Snapshot().LeftHanded,"right hand in pause");
        game.SetSensitivity(10);
        Save("pause-options");Click(989,372);Tap(Keys.Down);Tap(Keys.Left);Tap(Keys.Enter);
        Check(game.Levels.Steps==95&&!playing&&pauseTab==1&&game.Time==frozen,"Pause volume apply");
        Click(989,372);Tap(Keys.R);Tap(Keys.Enter);Check(game.Levels==MixLevels.Default,"Restore audio");
        Click(274,508);Save("controls");
        Click(268,681);Check(pauseTab==4,"Confirm quit");Click(808,662);Check(pauseTab==0,"Cancel quit");
        OnKeyDown(new(Keys.Escape));OnKeyDown(new(Keys.Escape));
        Check(playing&&!autoPaused&&!fireTap&&!HoldPause(clock.Elapsed.TotalSeconds+1),"Resume without firing or a second pause");
        OnKeyUp(new(Keys.Escape));
        OnKeyDown(new(Keys.Escape));OnKeyDown(new(Keys.Escape));
        Check(!playing,"Escape repeat cannot resume");
        OnKeyUp(new(Keys.Escape));Click(300,425);Check(pauseTab==1,"Open pause settings");
        OnKeyDown(new(Keys.Escape));Check(playing&&!HoldPause(clock.Elapsed.TotalSeconds+2),"Settings resume stays in match");
        OnKeyUp(new(Keys.Escape));
        Tap(Keys.F5); Step();
        Check(playing && !autoPaused && game.FreezeRemaining > 7 && game.Money == 0, "Resume and restart");
        // Exercise the real key queue from the normal spawn without moving the test player by hand.
        foreach(bool machine in new[]{false,true})
        {
            if(machine)
            {
                double oldTime=game.Time;
                Tap(Keys.H);Tap(Keys.D8);Tap(Keys.D2);Step();
                Check(game.PlayerTeam==Team.CT&&game.Time>=oldTime&&game.FreezeRemaining<=0,"Live faction switch");
                Tap(Keys.F5);Step();
            }
            Tap(Keys.F);Step();
            Check(game.Snapshot().Drive.Wait>20,"Hold at factory");
            Save(machine?"east-reserved":"west-reserved");
            while(game.FreezeRemaining>0)Step();
            OnKeyDown(new(Keys.S));OnKeyDown(new(Keys.D));
            for(int i=0;i<80&&(player.Eye-Strongholds.Bay(machine)).Length>86;i++)Step();
            OnKeyUp(new(Keys.S));OnKeyUp(new(Keys.D));
            Tap(Keys.F);Step();
            Check(game.Driving&&game.Snapshot().Drive.Cockpit,"Vehicle input and cabin");
            var seat=game.RenderCamera(player);
            Check(game.Snapshot().Drive.Entry>.99,"Boarding animation starts");
            Save(machine?"glint-entry":"buggy-entry");
            for(int j=0;j<20;j++)Step();
            Check(game.Snapshot().Drive.Entry==0&&(seat.Eye-game.RenderCamera(player).Eye).Length>1,"Boarding animation completes");
            Save(machine?"glint-cabin":"buggy-cabin");
            OnKeyDown(new(Keys.W));OnKeyDown(new(Keys.ShiftKey));
            for(int i=0;i<48;i++)Step();
            OnKeyUp(new(Keys.ShiftKey));OnKeyUp(new(Keys.W));
            Check(game.Driving&&game.Snapshot().Drive.Cockpit,"First person after leaving the bay");
            Tap(Keys.V);Step();
            Check(!game.Snapshot().Drive.Cockpit,"Rear camera after leaving the bay");
            Save(machine?"glint-drive":"buggy-drive");
            TickGame(.025,295,26);
            Save(machine?"glint-turn":"buggy-turn");
            Tap(Keys.V);Step();
            Check(game.Snapshot().Drive.Cockpit,"Manual camera");
            Tap(Keys.R);Step();
            Tap(Keys.F);Step();
            for(int i=0;i<20;i++)Step();
            // An obstacle may have already stopped the vehicle before the first F.
            if(game.Driving){Tap(Keys.F);Step();}
            Check(!game.Driving&&!game.Dead,$"Dismount {game.Snapshot().Drive} {player.Eye} {game.Snapshot().Notice}");
        }
        Tap(Keys.H);Tap(Keys.D8);Tap(Keys.D1);Step();
        Check(game.PlayerTeam==Team.T,"Return to human team");
        Tap(Keys.Escape); Check(!playing, "Pause");Save("pause");Click(215,330);Check(playing,"Continue by mouse");
        Combat.PlatoonCheck(folder,(name,shot)=>{frame=shot;Save(name);});
        Combat.SteelCheck((name,shot)=>{frame=shot;Save(name);});
        var ms=new List<double>();
        game.SetBotCount(15,player);
        Check(game.Bots.Count==15,"15 bots");
        var actors=game.Snapshot().Actors.Select((a,i)=>a with{
            Eye=new V(742+i/4*92,210+i%4*85,64.03),Heading=-1.42,
            Fall=i is 1 or 3 or 6?1:0,Fragment=i==1,Speed=95
        }).ToArray();
        var view=new CameraPose(new V(605,341,75),1.56,-.11);
        var trial=game.Snapshot() with{Freeze=0,Notice="",Actors=actors,PlayerEye=view.Eye,PlayerYaw=view.Yaw,
            Field=new(false,default,null,2650,false),
            Events=new[]{new Dispatch(0,0,3,false,"KITE 24"),new Dispatch(0,2,7,true,"DELTA")},
            Trails=new[]{new Trail(new V(742,334,46),new V(998,433,63),0,0xFFDE81)}};
        // The role key is shared, but the mesh and title are faction-specific.
        // Check the actual opening roster rather than counting research keys.
        foreach(bool machine in new[]{false,true})
        {
            var roster=actors.Where(a=>a.IsCt==machine).ToArray();
            foreach(var role in new[]{"galil","vesper","m3","ump45"})
                Check(roster.Any(a=>a.Kit==role),$"Missing opening role {role} on side {machine}");
        }
        Check(actors.Any(a=>a.IsCt&&a.Kit=="knife")&&
            actors.Select(a=>WeaponMesh.Get(a.Model,0,a.IsCt)).Distinct().Count()>=9&&
            actors.Select(a=>Armory.Name(a.Model,a.IsCt)).Distinct().Count()>=9,"Distinct squad models");
        var ridge=new CameraPose(new V(403,-207,185),1.29,-.16);
        frame=scene.Render(0,ridge,trial with{Actors=Array.Empty<ActorView>(),PlayerEye=ridge.Eye,PlayerYaw=ridge.Yaw,Field=Orders.Empty,Trails=Array.Empty<Trail>(),Events=Array.Empty<Dispatch>()});
        Save("ridge");
        var line=new CameraPose(new V(850,-389,55),0,-.12);
        var squad=actors.Take(4).Select((a,i)=>a with{IsCt=i>1,Eye=scene.GroundNear(new V(748+i*69,-219,64.03)),Heading=i<2?2.16:-2.2,Speed=0,Fall=0}).ToArray();
        frame=scene.Render(0,line,trial with{Actors=squad,PlayerEye=line.Eye,PlayerYaw=line.Yaw,Field=Orders.Empty,Trails=Array.Empty<Trail>(),Events=Array.Empty<Dispatch>(),Hidden=true});
        Save("squad");
        var support=trial with{Actors=Array.Empty<ActorView>(),PlayerEye=line.Eye,PlayerYaw=line.Yaw,
            Field=Orders.Empty,Trails=Array.Empty<Trail>(),Events=Array.Empty<Dispatch>(),Hidden=true,
            Pods=new[]{new DropPod(0,new V(766,-221,64.03),trial.Time+.98,false)},Support=new(new V(931,-221,64.03),260,new V(766,-221,64.03),.98,18,0,0,0)};
        frame=scene.Render(0,line with{Pitch=.04},support);
        Save("support");
        var damaged=support.Economy.Home with{Unit=2,Position=scene.GroundNear(new V(860,-175,64)),Hull=54,Scar=0x9FE246,Course=-1.24,Module=2};
        var showcase=support with{Support=default,Pods=Array.Empty<DropPod>(),Economy=support.Economy with{Home=damaged},Time=13.22};
        frame=scene.Render(0,line with{Pitch=.01},showcase);
        Save("overheat");
        foreach(bool east in new[]{true,false})
        {
            var eye=Strongholds.Approach(east);
            var cam=new CameraPose(eye,east?Math.PI/2:-Math.PI/2,.27);
            frame=scene.Render(0,cam,support with{Support=default,Pods=Array.Empty<DropPod>(),PlayerEye=eye,PlayerYaw=cam.Yaw});
            Save(east?"east-hq":"hq");
            eye=Strongholds.Core(east)+new V(east?-226:226,123,107);
            var coreView=Strongholds.Beacon(east)-eye;
            cam=new CameraPose(eye,Math.Atan2(coreView.X,coreView.Y),Math.Asin(coreView.Unit.Z));
            frame=scene.Render(0,cam,support with{Support=default,Pods=Array.Empty<DropPod>(),PlayerEye=eye,PlayerYaw=cam.Yaw});
            Save(east?"core":"west-core");
            var exit=Strongholds.Bay(east);
            eye=exit+new V(east?-197:197,46,0);
            cam=new CameraPose(eye,east?1.8:-1.8,-.08);
            frame=scene.Render(0,cam,support with{Support=default,Pods=Array.Empty<DropPod>(),PlayerEye=eye,PlayerYaw=cam.Yaw});
            Save(east?"assembly":"garage");
        }
        for(int i=-20;i<240;i++)
        {
            var watch=Stopwatch.StartNew();
            game.Advance(player,default,.025);
            for(int j=0;j<actors.Length;j++)actors[j]=actors[j] with{WalkPhase=i*.012+1};
            frame=projection.Draw(scene,0,view,trial with{Time=i*.025});
            OnPaint(paint);
            if(i>=0)ms.Add(watch.Elapsed.TotalMilliseconds);
            if(i==2)Save("stress");
        }
        ms.Sort();
        File.WriteAllText(Path.Combine(folder,"performance.txt"),$"1280x720, 15 actors, simulation + projection + paint to bitmap, 240 frames: median {ms[120]:F2} ms, p95 {ms[228]:F2} ms, max {ms[239]:F2} ms, over 33.3ms {ms.Count(x=>x>33.333)}");
        VehicleTrips.Run(Scene.Load(ArenaDefinition.Port),(name,shot)=>{frame=shot;Save(name);});

        var hash = Replay.Digest();
        File.WriteAllText(Path.Combine(folder, "replay.txt"), hash);
        File.WriteAllText(Path.Combine(folder, "result.txt"),
            $"PASS: {ClientSize.Width}x{ClientSize.Height}, offscreen 120 steps + paint: {sw.Elapsed.TotalMilliseconds:F1} ms. Replay: {hash}");
    }
}
