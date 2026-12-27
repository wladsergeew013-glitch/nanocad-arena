using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void ArrivalReview(string folder,bool take)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var report=File.CreateText(Path.Combine(folder,"arrival-check.txt"));
        report.AutoFlush=true;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            string tag=map.Snow?"snow":"port";
            var scene=Scene.Load(map);
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false));
            var mix=new GameAudio.OfflineMix();
            g.ArrivalsCase(scene,mix,report,(name,frame)=>{
                canvas.Paint(painter,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+"-"+tag+".png"),ImageFormat.Png);
            },take);
            mix.Save(Path.Combine(folder,tag+".wav"));
            var collision=new Combat(scene,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false));
            collision.CheckTouchdown(report,(name,frame)=>{
                canvas.Paint(painter,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+"-"+tag+".png"),ImageFormat.Png);
            });
        }
    }
}

public sealed partial class GameAudio
{
    internal sealed class OfflineMix
    {
        private readonly short[][] clips=Enum.GetValues<Sound>().Select(Clip).ToArray();
        private readonly List<Channel> voices=new();
        private readonly List<short> data=new();
        public void Add(Voice v)=>Admit(voices,v,clips,MixLevels.Default);
        public void Frame()
        {
            var chunk=new short[Rate*2/25];
            RenderBlock(voices,chunk,true);
            data.AddRange(chunk);
        }
        public void Save(string path)=>Waveform(path,data);
    }
}

public sealed partial class Combat
{
    internal void ArrivalsCase(Scene map,GameAudio.OfflineMix audio,TextWriter report,Action<string,Frame> save,bool take)
    {
        var p=new Player(map);
        RestartRound(p,true);Time=90;
        void Require(bool ok,string part)
        {
            string detail=(map.Arena.Snow?"Ice":"Port")+" "+part;
            if(!ok)throw new InvalidOperationException(detail);
            report.WriteLine(detail);
        }
        var events=new List<Sound>();
        SoundOn=true;
        Stepped+=s=>{events.Add(s.Kind);audio.Add(s);};
        Played+=s=>{events.Add(s);audio.Add(new(s));};
        Bots.Clear();
        V Spot(double x,double y)=>map.GroundNear(new V(x,y,64.03));
        var site=Spot(858,721);
        for(int suit=0;suit<3;suit++)
        {
            var soldier=new ActorView(11,site,false,0,0,false){Suit=suit,Kit="ak47"};
            var points=WorldArt.Soldier(soldier,site+new V(22,-142,0),null)
                .SelectMany(part=>part.Points).Select(v=>v-site).ToArray();
            double width=2*points.Max(v=>Math.Abs(v.X)),tall=points.Max(v=>v.Z)+64;
            Require(width<CapsuleHull.Gap&&tall<CapsuleHull.Lintel-CapsuleHull.Floor,$"suit={suit} width={width:F2} tall={tall:F2} opening={CapsuleHull.Gap} x {CapsuleHull.Lintel-CapsuleHull.Floor}");
        }
        var crate=Spot(750,725);
        var gun=Spot(1001,769);
        p.Place(scene,Spot(692,434),0);lastEye=p.Eye;lastYaw=.51;
        var crew=new Bot{Id=1,DeadAt=Time-15,Health=0,WaveDelay=6,Home=Spot(827,530),IsCt=false,Enemy=false,WeaponId="ak47"};
        Bots.Add(crew);JoinSquad(crew,false);
        home.Mask|=1<<Army.Requires(Troop.Heavy);
        home.HQ.Training.Add(Troop.Heavy);
        var transit=new DropPod(1,site,Time+3,true);
        pods.Add(transit);
        Require(scene.OpenColumn(site)&&scene.OpenColumn(crate)&&scene.OpenColumn(gun),"approach lanes");
        var watch=new Combat(scene,true){SoundOn=true};
        var guestEvents=new List<Sound>();
        watch.Stepped+=v=>guestEvents.Add(v.Kind);
        var hostile=new Bot{Id=2,IsCt=true,Enemy=true,Health=500,Eye=Spot(684,827)};
        var runner=new Bot{Id=3,IsCt=true,Enemy=true,Health=178,Vest=150,Commission=Troop.Heavy,Heading=Math.PI/2};
        double previous=999;
        const double dt=.04;
        for(int frame=0;frame<158;frame++)
        {
            Time=90+frame*dt;
            if(frame==0)SendCrate(crate,true,0);
            if(frame==59)postsInPlay.Add(new(gun,true,Time+1.6,Time+51.6,-1,.27,5));
            if(frame==103)Bots.Add(hostile);
            if(map.Arena.Snow&&frame>=42&&frame<75)
            {
                if(frame==42)Bots.Add(runner);
                runner.Eye=site+new V(-Math.Min(117,(75-frame)*4.1),-26,0);
                runner.WalkPhase=frame*.056;runner.Speed=103;
            }
            if(frame<76)
            {
                double h=transit.Height(Time);
                if(h>previous+.0001||Math.Abs(transit.Inside(Time).Eye.Z-site.Z-h)>.001)
                    throw new InvalidOperationException("camera / hull disagreement");
                previous=h;
            }
            ApproachAudio(dt);StationTick();SupplyTick(dt);PodTick(p);SentryTick(p);
            if(frame==75)
            {
                Require(posts.Count==1&&crew.Alive&&postVisible(),"pod settles without swapping position");
                Require(BotArmor(crew)==Plating.Heavy,"heavy passenger inside");
                Require(runner.Alive!=map.Arena.Snow,"snow crossing caught at impact");
            }
            if(frame==76)Require((posts.Single().Position-site).Length<.01,"open pod at marker");
            if(!crew.Alive||frame<86)crew.Speed=0;
            else if(frame<102)
            {
                var old=crew.Eye;
                if(scene.TryWalk(old,new V(2.1,-.77,0),out var next,22)&&!FootBlocked(old,next))crew.Eye=next;
                crew.WalkPhase+=(old-crew.Eye).Length/100;crew.Speed=(old-crew.Eye).Length/dt;crew.Heading=2.49;
                StepSound(old,crew.Eye,crew.Id,false,crew.Travel,dt,false);
                crew.Travel+=(old-crew.Eye).Length;
            }
            else crew.Speed=0;
            trails.RemoveAll(t=>Time-t.Time>t.Duration);
            var snapshot=Snapshot() with{PlayerEye=lastEye,PlayerYaw=lastYaw,Viewer=7};
            watch.Time=Time;
            watch.HearRoom(snapshot);
            watch.HearRoom(snapshot);
            audio.Frame();
            if(take||frame is 22 or 44 or 65 or 70 or 75 or 79 or 82 or 90 or 107 or 123 or 145)
            {
                double pitch=.22-.25*Math.Clamp((frame-27)/44d,0,1);
                var lens=new CameraPose(lastEye,lastYaw,pitch);
                save($"arrival-{frame:D3}",scene.Render(Time,lens,snapshot));
            }
        }
        bool postVisible()=>posts.Count>0&&posts[0].Landed==Time;
        Require(postsInPlay.Count==0||postsInPlay[0].Charge<5,"sentry tracks after landing");
        foreach(var pair in new[]{(Sound.Descent,2),(Sound.Approach,1),(Sound.Retro,1),(Sound.Pallet,1),(Sound.Plant,1),(Sound.Footing,1)})
        {
            int local=events.Count(x=>x==pair.Item1),guest=guestEvents.Count(x=>x==pair.Item1);
            Require(local==pair.Item2&&guest==pair.Item2,$"{pair.Item1} host={local} guest={guest}");
        }
        foreach(var kind in new[]{Sound.Rotary,Sound.Sentry})
            Require(events.Contains(kind)&&guestEvents.Contains(kind),kind+" on both endpoints");
        Require(events.Contains(Sound.Slew)&&guestEvents.Contains(Sound.Slew),"motor cue on rotation");
        Require(!events.Contains(Sound.Warp),"physical drop has no warp effect");
        Require(events.Contains(Sound.Fold),"empty sentry folds");
    }

    internal void CheckTouchdown(TextWriter report,Action<string,Frame> save)
    {
        var p=new Player(scene);
        var site=scene.GroundNear(new V(858,721,64.03));
        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException("Touchdown: "+label);
            report.WriteLine((scene.Arena.Snow?"Ice":"Port")+" "+label);
        }
        void Reset()
        {
            RestartRound(p,true);Time=90;Bots.Clear();posts.Clear();pods.Clear();
            p.Place(scene,site);lastEye=p.Eye;lastYaw=0;lastCrouched=false;
            suit=2;Health=220;Armor=550;
        }
        Bot Target(int id,V eye,bool east=true)
        {
            var b=new Bot{Id=id,Home=site,Eye=eye,Health=186,Vest=440,IsCt=east,Enemy=east,Commission=Troop.Heavy};
            Bots.Add(b);
            return b;
        }
        Reset();
        Check(OpenForPod(site)&&PodExit(site).HasValue,"pad checked along the full rim");
        if(scene.Arena.Snow)
            Check(!OpenForPod(scene.GroundNear(new V(858,751,64.03))),"edge of a bridge blocks a wide shell");
        Check(CapsuleHull.Under(site,site+new V(44,0,0),false)&&
            !CapsuleHull.Under(site,site+new V(44.01,0,0),false)&&
            !CapsuleHull.Under(site,site+new V(38,38,0),false)&&
            CapsuleHull.Under(site,site-new V(0,0,34),true),"chamfers, crouching and exact edge");
        pods.Add(new(25,site,Time+1,false));
        var warning=scene.Render(Time,p.Camera,Snapshot());
        Check(warning.Labels.Any(x=>x.Text.Contains("ОТОЙДИТЕ")),"visible warning under the shell");
        save("capsule-warning",warning);
        p.Place(scene,site+new V(-140,-28,0));lastEye=p.Eye;
        Check(!scene.Render(Time,p.Camera,Snapshot()).Labels.Any(x=>x.Text.Contains("ОТОЙДИТЕ")),"warning clears on escape");
        var runner=Target(21,site+new V(5,0,0));
        for(int i=0;i<20;i++){Time+=.04;EvadePod(runner,p,.04);}
        Check(!CapsuleHull.Under(site,runner.Eye,false),"free bot reacts to an inbound pod");
        Reset();
        var victim=Target(2,site+new V(28,-21,0));
        HostDrop();
        var friend=Target(3,site+new V(-31,11,0),false);
        var dodge=Target(4,site+new V(30,26,0));
        var pilot=Target(5,site);
        pilot.Pilot=true;
        var upper=Target(6,site+new V(0,0,96));
        var lower=Target(7,site-new V(0,0,88));
        var waiting=Target(8,site);waiting.Health=0;waiting.DeadAt=Time-13;waiting.Deaths=2;
        int cash=TeamCredits,score=Kills;
        Time+=2.99;PodTick(p);
        Check(victim.Alive&&friend.Alive&&dodge.Alive&&posts.Count==0,"no damage in flight");
        dodge.Eye=site+new V(43,38,0);
        Time+=.04;PodTick(p);
        Check(!Dead&&posts.Count==1&&landingPlayer==false&&Across(p.Eye,site)<1,"commander is inside a real shell");
        Check(!victim.Alive&&!friend.Alive&&victim.Loss==LossKind.Blast&&friend.Loss==LossKind.Blast&&
            HelpWindow(victim)==0&&HelpWindow(friend)==0&&victim.Deaths==1&&friend.Deaths==1,
            "enemy and friendly heavy suit, fatal even through shields");
        Check(pilot.Health==186&&dodge.Health==186&&upper.Health==186&&lower.Health==186&&waiting.Deaths==2,
            "pilot, corner escape, other floor and corpse unhurt");
        var caught=Snapshot().Actors.Single(x=>x.Id==victim.Id);
        var chips=WorldArt.Fallen(scene,caught with{FallAge=.16},site+new V(-230,-20,0),false,false)
            .SelectMany(part=>part.Points).ToArray();
        Check(caught.End==EndEffect.Crushed&&chips.Length>8&&chips.Max(x=>x.Z)<site.Z-38,"debris stays below the doorway");
        Check(TeamCredits==cash&&Kills==score&&events.Count(x=>x.Item=="DROP")==2,"only two environmental deaths, no bonus");
        var door=posts[0].Exit;
        Time+=.18;PodTick(p);
        Check(Across(p.Eye,site)>2&&Across(p.Eye,site)<44&&
            (RenderCamera(p).Eye-p.Eye).Length<3,"camera, hitbox and ramp agree");
        save("capsule-inside",scene.Render(Time,RenderCamera(p),Snapshot()));
        Time+=.32;PodTick(p);
        Check((p.Eye-door).Length<.1&&scene.CanOccupy(p.Eye)&&!FootBlocked(p.Eye,p.Eye)&&
            FootBlocked(p.Eye,site),"commander outside the opened door, shell stays solid");
        dodge.Eye=site;
        PodTick(p);
        Check(dodge.Alive&&victim.Deaths==1&&friend.Deaths==1,"no second contact");
        Check(CapsuleHull.Hit(site+new V(90,35,44),site+new V(-90,35,44),site)<.5&&
            CapsuleHull.Hit(site+new V(90,46,44),site+new V(-90,46,44),site)==1,"full-size target under the cursor");
        Reset();
        int old=Deaths;
        var crew=Target(1,site,false);crew.Health=0;crew.DeadAt=Time-22;crew.WaveDelay=5;
        pods.Add(new(crew.Id,site,Time,false));PodTick(p);
        Check(Dead&&Deaths==old+1&&playerLoss==LossKind.Blast&&HelpWindow(null)==0&&crew.Alive,
            "the commander can be struck by a friendly AI pod");
        Reset();
        var observer=Target(9,site);
        pods.Add(new(71,site,Time,false));PodTick(p);
        Check(!Dead&&observer.Alive&&posts.Count==0,"an invalid passenger creates no impact");
        Reset();
        HostDrop();
        var blocked=Target(10,site);
        postsInPlay.Add(new(site,false,Time,Time+10,-1,0,20));
        Time+=3.1;PodTick(p);
        Check(blocked.Alive&&posts.Count==0&&!landingPlayer&&Dead,"aborted landing deals no contact damage");

        void HostDrop()
        {
            Health=0;landingPlayer=true;awaitDeployment=true;deadAt=Time-9;
            pods.Add(new(0,site,Time+DropPod.Duration,false));
        }
    }
}
