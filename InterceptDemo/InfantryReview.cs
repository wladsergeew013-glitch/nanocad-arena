using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void InfantryReview(string folder,bool take)
    {
        Directory.CreateDirectory(folder);
        if(!take)DominionReview(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var report=File.CreateText(Path.Combine(folder,"infantry-check.txt"));
        report.AutoFlush=true;
        var raster=new BandRaster();
        var reference=new int[1280*720];
        var pixels=new int[reference.Length];
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            string tag=map.Snow?"snow":"port";
            var field=Scene.Load(map);
            var team=new Combat(field,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false));
            void Save(string name,Frame frame)
            {
                canvas.Paint(painter,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+"-"+tag+".png"),ImageFormat.Png);
            }
            double Compare(Frame frame,bool reset)
            {
                if(reset){raster.Draw(frame,reference,1280,720,0,0,.8f,false);return 0;}
                raster.Draw(frame,pixels,1280,720,0,0,.8f,false);
                long total=0;
                for(int i=0;i<reference.Length;i++)
                {
                    int a=reference[i],b=pixels[i];
                    total+=Math.Abs((a&255)-(b&255))+Math.Abs((a>>8&255)-(b>>8&255))+Math.Abs((a>>16&255)-(b>>16&255));
                }
                var linear=new int[pixels.Length];
                raster.Draw(frame,linear,1280,720,0,0,.8f,false,true);
                if(!pixels.AsSpan().SequenceEqual(linear.AsSpan()))throw new InvalidOperationException("cloak differs in serial raster");
                return total;
            }
            if(take)team.InfantryTake(folder,tag,Save);else team.InfantryCase(report,Save,Compare);
        }
    }
}

public sealed partial class Combat
{
    // A real-time field study of the loadouts. Uses the shipping game
    // renderer, timing, spatial voice queue and mix, no external footage.
    internal void InfantryTake(string folder,string tag,Action<string,Frame> save)
    {
        var p=new Player(scene);
        RestartRound(p,true);Time=90;SoundOn=true;
        var mix=new GameAudio.OfflineMix();
        Stepped+=mix.Add;Played+=kind=>mix.Add(new(kind));
        var site=new V(850,-256,64.03);
        p.Place(scene,site,0);lastEye=site;lastYaw=0;
        Bots.Clear();
        var view=Snapshot() with{Freeze=0,Hidden=true,Notice="",Menu=-1,Field=Orders.Empty};
        scene.DetailedLinework=true;
        var blade=Kits["knife"];
        var dummy=new Bot{Id=11,Eye=site+new V(0,59,0),IsCt=true,Enemy=true,Vest=100,WeaponId="ak47"};
        ActorView Suit(int tier,V eye,double yaw,double walk,double speed,string gun="ak47")=>
            new(1+tier,eye,false,walk,0,false){Heading=yaw,Speed=speed,Life=100,Kit=gun,Suit=tier};
        Frame Watch(CameraPose c,params ActorView[] units)
        {
            scene.HideInterface=true;lastEye=c.Eye;lastYaw=c.Yaw;
            return scene.Render(Time,c,view with
                {Time=Time,Actors=units,PlayerEye=c.Eye,PlayerYaw=c.Yaw,TeamColorOutlines=true});
        }
        void Tag(Frame frame,string serial,string text,bool lower=false)
        {
            int y=lower?-382:344;int x=lower?-363:-736;
            int w=72+text.Length*15;
            int col=scene.Arena.Snow?0x67FFDB:0xFF9054;
            void Bar(int dx,int dy,int width,int h,int color)=>frame.Polygons.Add(
                new(new V[]{new(dx,dy,0),new(dx+width,dy,0),new(dx+width,dy+h,0),new(dx,dy+h,0)},color));
            Bar(x,y,w,54,0x0C1B29);Bar(x,y,5,54,col);
            frame.Labels.Add(new(new(x+18,y+18,90),serial,19,col));
            frame.Labels.Add(new(new(x+70,y+17,90),text,22,0xE2F3F4));
        }
        int count=scene.Arena.Snow?188:220;
        var camera=new CameraPose(site+new V(0,-153,-20),0,-.076);
        var attacker=new CameraPose(site,0,-.34);
        bool inContact=false;
        for(int frame=0;frame<count;frame++)
        {
            Time=90+frame*.04;
            Frame image;
            Ambient();
            if(!scene.Arena.Snow)
            {
                if(frame<90)
                {
                    double distance=Math.Max(0,Math.Min(345,(frame-4)*4.6));
                    var at=site+new V(0,345-distance,0);
                    double pace=frame>=5&&frame<=79?115:0;
                    var formation=new List<ActorView>();
                    for(int i=0;i<3;i++)
                    {
                        V eye=at+new V((i-1)*73,0,0);
                        formation.Add(Suit(i,eye,Math.PI+(1-i)*.21,(distance+i*22)/100,pace));
                        if(pace>0)StepSound(eye+new V(0,4.6,0),eye,i+1,false,distance-4.6,.04,false,suitIndex:i);
                    }
                    image=Watch(camera,formation.ToArray());
                    Tag(image,"01","ДОМИНИОН    /    ТРИ КЛАССА БРОНИ");
                }
                else if(frame<125)
                {
                    double a=(frame-90)*.019-.57;
                    var eye=site+new V(-109*Math.Sin(a),-109*Math.Cos(a),-22);
                    image=Watch(new(eye,a,-.076),Suit(2,site,Math.PI-.57,.63,0,"cyclone"));
                    Tag(image,"02","ТЯЖЁЛЫЙ    /    CYCLONE");
                }
                else if(frame<180)
                {
                    if(frame==125){Equip(blade,false);CloseMenu();lastEye=site;}
                    if(frame==139)Fire(attacker);
                    if(frame==153)Bots.Add(dummy);
                    if(frame==163)Fire(attacker);
                    ResolveCut(attacker);
                    inContact|=dummy.Health<100;
                    scene.HideInterface=false;
                    var first=Snapshot() with{Freeze=0,Hidden=false,Notice="",Menu=-1,Field=Orders.Empty,
                        PlayerEye=site,PlayerYaw=0,PlayerTeam=Team.T};
                    image=scene.Render(Time,attacker,first);
                }
                else
                {
                    if(frame==180){Bots.Clear();lastShot=-100;}
                    if(frame==192)Fire(attacker);
                    ResolveCut(attacker);
                    var phase=WeaponMotion.At(blade,Time,Math.Max(0,1-(Time-lastShot)/.37));
                    image=Watch(new(site+new V(0,-87,-22),0,.025),
                        Suit(1,site,Math.PI-.61,.12,0,"knife") with{GunMotion=phase});
                    Tag(image,"03","НОЖ    /    ВИД СО СТОРОНЫ");
                }
            }
            else
            {
                if(frame<106)
                {
                    double x=Math.Min(65,Math.Max(-65,-65+(frame-32)*3.2));
                    var pos=site+new V(x,0,0);
                    bool moving=x>-65&&x<65;
                    double amount=Fade(frame<40?6-(frame-20)*.04:(91-frame)*.04);
                    var veil=new ActorView(11,pos,true,(x+65)/100,0,false){Heading=1.86,Life=100,
                        Speed=moving?80:0,Kit="knife",Suit=3,EdgeKit=0,Veil=amount};
                    var lens=new CameraPose(site+new V(0,-125,-22),0,-.08);
                    image=Watch(lens,veil);
                    if(frame is 20 or 75)CloseSound(frame==20?Sound.Cloak:Sound.Reveal,pos);
                    if(moving)StepSound(pos-new V(3.2,0,0),pos,11,true,x+65-3.2,.04,false,
                        veiled:amount>.5,suitIndex:3);
                    Tag(image,"04","КОЛЛЕКТИВ    /    ПРИЗМА");
                }
                else
                {
                    scene.HideInterface=false;
                    if(frame is 118 or 155)CloseSound(frame==118?Sound.Cloak:Sound.Reveal,site,true);
                    if(frame is 155 or 171)Cue(Sound.Shard);
                    double elapsed=(frame-(frame>=171?171:155))*.04;
                    double swing=elapsed<0?0:SweepPose(elapsed-Windup,0);
                    var first=view with{Time=Time,Weapon=blade,Hidden=false,Actors=Array.Empty<ActorView>(),
                        PlayerTeam=Team.CT,PlayerEye=site,PlayerYaw=0,Pilot=view.Pilot with{Suit=3},
                        EdgeMotion=swing,LeftEdge=frame<171,EdgeKit=0,
                        Veil=frame<155?Fade(6-(frame-118)*.04):0,
                        VeilSeconds=frame is >=118 and <155?6-(frame-118)*.04:0,
                        VeilWait=frame<118?0:24-(frame-118)*.04};
                    image=scene.Render(Time,new(site,0,0),first);
                }
            }
            mix.Frame();
            save($"infantry-{frame:D3}",image);
        }
        if(!scene.Arena.Snow&&(!inContact||Hits!=1))throw new InvalidOperationException("expected one miss and one shield hit");
        mix.Save(Path.Combine(folder,tag+".wav"));
    }

    internal void InfantryCase(TextWriter report,Action<string,Frame> save,Func<Frame,bool,double> compare)
    {
        var p=new Player(scene);
        RestartRound(p,true);Time=90;
        void Require(bool ok,string part)
        {
            string detail=(scene.Arena.Snow?"Ice":"Port")+" "+part;
            report.WriteLine(detail);
            if(!ok)throw new InvalidOperationException(detail);
        }
        Bots.Clear();
        var site=new V(850,-256,64.03);
        p.Place(scene,site,0);lastEye=site;lastYaw=0;
        var view=Snapshot() with{Freeze=0,Hidden=true,Notice="",Menu=-1,Field=Orders.Empty};
        scene.HideInterface=true;scene.DetailedLinework=true;
        Frame Watch(CameraPose c,params ActorView[] units)=>scene.Render(Time,c,view with
        {Time=Time,Actors=units,PlayerEye=c.Eye,PlayerYaw=c.Yaw,TeamColorOutlines=true});
        ActorView Marine(int suit,double x,double yaw=0,string gun="ak47")=>new(1+suit,site+new V(x,0,0),false,.12,0,false)
            {Heading=Math.PI+yaw,Life=100,Kit=gun,Suit=suit};
        var camera=new CameraPose(site+new V(0,-141,-19),0,-.08);
        foreach(var (name,angle) in new[]{("front",.0),("quarter",.72),("back",Math.PI),("profile",1.56)})
            save("armor-"+name,Watch(camera,Marine(0,-70,angle),Marine(1,0,angle),Marine(2,70,angle)));
        save("gunner",Watch(new(site+new V(0,-76,-24),0,-.06),Marine(2,0,-.8,"cyclone")));
        var scout=new ActorView(11,site,true,.1,0,false){Heading=Math.PI-.53,Life=100,Speed=85,Kit="knife",Suit=3,EdgeKit=2};
        foreach(double distance in new[]{104,255,480,780})
        {
            var c=new CameraPose(site+new V(0,-distance,-21),0,-Math.Atan(9/distance));
            compare(Watch(c),true);
            double visible=compare(Watch(c,scout),false);
            var image=Watch(c,scout with{Veil=1});
            double cloaked=compare(image,false);
            save("veil-"+distance,image);
            double ratio=cloaked/Math.Max(1,visible);
            Require(visible>29000&&ratio<(distance<120?.30:distance<300?.15:.045)
                &&(distance>120||ratio>.038),"transmission "+distance+" "+ratio.ToString("P2"));
            report.WriteLine($"contrast {distance} {visible:F0} -> {cloaked:F0} ({cloaked/Math.Max(1,visible):P1})");
        }
        for(int pitch=-1;pitch<=1;pitch+=2)
        {
            double z=pitch<0?144:-56;
            var c=new CameraPose(site+new V(0,-195,z),0,Math.Atan((-28-z)/195));
            compare(Watch(c),true);
            double visible=compare(Watch(c,scout),false);
            var active=Watch(c,scout with{Veil=1});
            double hidden=compare(active,false);
            Require(visible>150000&&hidden/visible<.24&&hidden>0,"oblique camera "+pitch+" "+visible+" / "+hidden);
            save("stealth"+pitch,active);
        }
        for(int i=0;i<=4;i++)save("transition-"+i,Watch(camera,scout with{Veil=i*.25}));
        scene.HideInterface=false;
        var blade=Kits["knife"];
        Require(WorldArt.CheckKnife(),"grip orientation, matching hand and actor swing");
        var tips=new List<V>();
        var knife=view with{Weapon=blade,Hidden=false,Actors=Array.Empty<ActorView>(),PlayerTeam=Team.T,PlayerEye=site,PlayerYaw=0};
        foreach(int tick in new[]{0,3,7,10,14,18,24})
        {
            double recoil=1-tick/24d;
            var phase=WeaponMotion.At(blade,Time,recoil);
            var mesh=WorldArt.FirstPerson(blade,0,false,false,0,false,phase,out var tip);
            tips.Add(tip);
            Require(mesh.Length>25&&double.IsFinite(tip.X)&&double.IsFinite(tip.Y),$"knife phase {tick} tip {tip}");
            var pose=knife with{Recoil=recoil,ShotAge=tick*.37/24,Time=Time+tick*.37/24};
            save("knife-"+tick,scene.Render(pose.Time,new CameraPose(site,0,0),pose));
            scene.HideInterface=true;
            save("observer-"+tick,Watch(new(site+new V(0,-74,-22),0,.06),Marine(1,0,-.61,"knife") with{GunMotion=phase}));
            scene.HideInterface=false;
        }
        var veil=knife with{PlayerTeam=Team.CT,Pilot=knife.Pilot with{Suit=3},Veil=1,VeilSeconds=4.4,VeilWait=22};
        var hiddenHands=scene.Render(Time,new(site,0,0),veil);
        Require(hiddenHands.Polygons.Count(x=>x.Mirage!=0)>30,"cloaked emitter and hand");
        save("veil-hands",hiddenHands);
        Require((tips[0]-tips[^1]).Length<1e-4&&tips[1].X>tips[0].X&&tips[3].Length<38&&tips[4].X<-160,
            "wind-up, contact at reticle, follow through and return");
        var block=new Bot{Id=11,Eye=site+new V(0,55,0),IsCt=true,Enemy=true};
        Bots.Add(block);
        var cues=new List<GameAudio.Voice>();
        var signals=new List<Sound>();
        Stepped+=cues.Add;Played+=signals.Add;SoundOn=true;
        var close=new CameraPose(site,0,-.38);
        void Prepare()
        {
            CloseMenu();Equip(blade,false);Time+=.82;
            block.Health=100;block.Vest=0;block.Eye=site+new V(0,55,0);
            cues.Clear();signals.Clear();
            Require(Fire(close)&&!Fire(close)&&signals.Count(x=>x==Sound.Blade)==1,"one swing, one trigger");
            Time+=KnifeWindup-.001;
            ResolveCut(close);
            Require(block.Health==100&&cues.Count==0&&bladeAt.HasValue,"wind-up cannot hurt");
            Time+=.002;
        }
        Prepare();ResolveCut(close);
        double wounded=block.Health;
        ResolveCut(close);
        Require(wounded<100&&wounded>0&&block.Health==wounded&&Hits==1&&cues.Count(x=>x.Kind==Sound.Scrape)==1,
            "one knife contact at the frame of full reach "+wounded);
        Prepare();block.Vest=100;ResolveCut(close);
        Require(block.Vest<100&&cues.Any(x=>x.Kind==Sound.EdgeHit),"shield clang");
        Prepare();block.Eye+=new V(0,94,0);ResolveCut(close);
        Require(block.Health==100&&cues.Count==0,"opponent stepped away");
        Prepare();block.Eye=site+new V(55,0,0);ResolveCut(new(site,Math.PI*.5,-.23));
        Require(block.Health==100&&cues.Count==0,"no flick redirect");
        Prepare();Equip(Kits["glock"],false);ResolveCut(close);
        Require(block.Health==100&&!bladeAt.HasValue&&cues.Count==0,"weapon change cancels");
        Prepare();Health=0;ResolveCut(close);
        Require(block.Health==100&&!bladeAt.HasValue&&cues.Count==0,"casualty cancels");
        Health=100;Bots.Clear();
        var local=knife with{Time=Time,PlayerEye=site,PlayerYaw=0,Viewer=7};
        var pair=new[]{Marine(2,-71) with{Id=12,WalkPhase=.55}};
        var next=local with{Time=Time+.05,Actors=new[]{pair[0] with{WalkPhase=.65,Eye=pair[0].Eye+new V(0,10,0)}}};
        // Set phase at the contact boundary for the remote ID.
        double footPhase=(.985-12*.381966%1)*.56;
        local=local with{Actors=new[]{pair[0] with{WalkPhase=footPhase}}};
        next=next with{Actors=new[]{next.Actors[0] with{WalkPhase=footPhase+.1}}};
        heardRoom=null;cues.Clear();HearRoom(local);HearRoom(next);HearRoom(next);
        var heavyA=scene.Arena.Snow?Sound.DriftA:Sound.TreadA;
        Require(cues.Count(x=>(x.Kind==heavyA||x.Kind==heavyA+1)&&x.Pan<-.45f)==1,
            "guest hears one heavy boot on the left");
        var robot=scout with{Eye=site+new V(106,0,0),Veil=.38};
        cues.Clear();CloseSound(Sound.Cloak,site+new V(160,0,0));CloseSound(Sound.Shard,site+new V(486,0,0));
        Require(cues.Count==0,"concealment and blades do not travel like a gun");
        CloseSound(Sound.Cloak,robot.Eye);CloseSound(Sound.Shard,robot.Eye);
        Require(cues.Count==2&&cues.All(x=>x.Pan>.7f),"localised nearby suit");
        cues.Clear();
        StepSound(site+new V(158,-10,0),site+new V(158,0,0),11,true,(.97-11*.381966%1)*56,.05,false,veiled:true);
        Require(cues.Count==0,"inaudible stealth outside detection radius");
        for(int i=0;i<4;i++)
            StepSound(site,site+new V(0,10,0),0,i==3,(i+.98)*56,.05,false,suitIndex:2);
        Require(cues.Count==4&&cues.Any(v=>v.Kind==heavyA)&&cues.Any(v=>v.Kind==heavyA+1)
            &&cues.Any(v=>v.Kind==Sound.StrideA)&&cues.Select(v=>v.Speed).Distinct().Count()==4,
            "surface, alternating heavy boots and actuators");
        cues.Clear();StepSound(site,site+new V(0,10,0),0,true,55,.05,false,veiled:true,suitIndex:3);
        Require(cues.Count==1&&cues[0].Gain<.07,"own stealth steps");
        cues.Clear();
        var sight=site+new V(40,0,0);
        StepSound(sight,sight,1,true,0,.05,false,landing:true,suitIndex:2);
        Require(cues.Count==1&&cues[0].Kind==Sound.ServoStep,"heavy landing");
    }
}
internal static partial class WorldArt
{
    internal static bool CheckKnife()
    {
        for(int i=0;i<=24;i++)
        {
            var motion=WeaponMotion.At(Combat.Kits["knife"],0,1-i/24d);
            var hand=DirectGrip(motion,default,new(1,0,0),new(0,1,0),true);
            var actor=DirectGrip(motion,default,new(1,0,0),new(0,1,0),false);
            if(hand.Frame.K.Cross(hand.Frame.I).Dot(hand.Frame.D)<.999||
                hand.Forward.Dot(actor.Forward)<.999||hand.Reach!=actor.Reach||
                hand.Pass!=actor.Pass||i==10&&hand.Reach<.99)return false;
        }
        return true;
    }
}
