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
        var site=Spot(858,751);
        var crate=Spot(750,725);
        var gun=Spot(1001,769);
        p.Place(scene,Spot(747,491),0);lastEye=p.Eye;lastYaw=.4;
        var crew=new Bot{Id=1,DeadAt=Time-15,Health=0,WaveDelay=6,Home=Spot(827,530),IsCt=false,Enemy=false,WeaponId="ak47"};
        Bots.Add(crew);JoinSquad(crew,false);
        var transit=new DropPod(1,site,Time+3,true);
        pods.Add(transit);
        Require(scene.OpenColumn(site)&&scene.OpenColumn(crate)&&scene.OpenColumn(gun),"approach lanes");
        var watch=new Combat(scene,true){SoundOn=true};
        var guestEvents=new List<Sound>();
        watch.Stepped+=v=>guestEvents.Add(v.Kind);
        var hostile=new Bot{Id=2,IsCt=true,Enemy=true,Health=500,Eye=Spot(684,827)};
        double previous=999;
        const double dt=.04;
        for(int frame=0;frame<158;frame++)
        {
            Time=90+frame*dt;
            if(frame==0)SendCrate(crate,true,0);
            if(frame==59)postsInPlay.Add(new(gun,true,Time+1.6,Time+51.6,-1,.27,5));
            if(frame==103)Bots.Add(hostile);
            if(frame<76)
            {
                double h=transit.Height(Time);
                if(h>previous+.0001||Math.Abs(transit.Inside(Time).Eye.Z-site.Z-h)>.001)
                    throw new InvalidOperationException("camera / hull disagreement");
                previous=h;
            }
            ApproachAudio(dt);StationTick();SupplyTick(dt);PodTick(p);SentryTick(p);
            if(frame==75)Require(posts.Count==1&&crew.Alive&&postVisible(),"pod settles without swapping position");
            if(frame==76)Require((posts.Single().Position-site).Length<.01,"open pod at marker");
            if(!crew.Alive||frame<76)crew.Speed=0;
            else if(frame<102)
            {
                var old=crew.Eye;
                if(scene.TryWalk(old,new V(1.7,-2.3,0),out var next,22)&&!FootBlocked(old,next))crew.Eye=next;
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
            if(take||frame is 22 or 44 or 65 or 79 or 90 or 107 or 123 or 145)
            {
                double pitch=.14-.238*Math.Clamp((frame-27)/44d,0,1);
                var lens=new CameraPose(lastEye,lastYaw,pitch);
                save($"arrival-{frame:D3}",scene.Render(Time,lens,snapshot));
            }
        }
        bool postVisible()=>posts.Count>0&&posts[0].Landed==Time;
        Require(postsInPlay.Count==0||postsInPlay[0].Charge<5,"sentry tracks after landing");
        foreach(var pair in new[]{(Sound.Descent,2),(Sound.Retro,1),(Sound.Pallet,1),(Sound.Plant,1),(Sound.Footing,1)})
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
}
