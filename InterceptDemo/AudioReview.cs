namespace CadDustLab;

public sealed partial class Combat
{
    internal static void AudioReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var report=File.CreateText(Path.Combine(folder,"combat-mix.txt"));
        void Check(bool state,string text)
        {
            if(!state)throw new InvalidOperationException("Combat sound: "+text);
            report.WriteLine("OK "+text);
        }
        var scene=Scene.Load(ArenaDefinition.Foundry);
        var g=new Combat(scene,true){SoundOn=true};
        var p=new Player(scene);
        g.RestartRound(p,true);
        g.Time=g.freezeEnds+2;
        var origin=new V(1536,-378,64.03);
        g.lastEye=origin;g.lastYaw=0;
        var heard=new List<GameAudio.Voice>();
        g.Stepped+=heard.Add;
        V left=origin+new V(-155,69,0),right=origin+new V(155,69,0);
        var a=new Bot{Id=1,Eye=left};var b=new Bot{Id=2,Eye=right};
        g.NearbyShot(a,left+new V(0,200,0),Kits["ak47"]);
        g.NearbyShot(b,right+new V(0,200,0),Kits["m3"]);
        g.NearbyShot(a,left+new V(0,200,0),Kits["ak47"]);
        Check(g.Shots==0&&heard.Count==2&&heard[0].Pan<-.6&&heard[1].Pan>.6,
            "two bearings in one tick, no player shot, no duplicate");
        var stereo=heard.ToArray();
        g.WorldSound(Sound.Detonate,left,true);
        Check(heard.Count==3&&heard[^1].Kind==Sound.Detonate,"blast over gunfire");
        g.Time+=1;g.WorldSound(Sound.Coax,origin+new V(0,930,0));
        Check(heard[^1].Filter<.3&&heard[^1].Delay>heard[0].Delay,"cover and propagation delay");
        g.FlyBy(origin+new V(-25,-280,0),origin+new V(-25,280,0));
        Check(heard[^1].Kind==Sound.Ricochet&&heard[^1].Pan<0,"near miss");
        g.Time+=1;g.SoundOn=false;heard.Clear();
        g.WorldSound(Sound.Detonate,right,true);
        Check(heard.Count==0,"master mute");
        g.SoundOn=true;
        var frame=g.Snapshot() with{PlayerEye=origin,PlayerYaw=Math.PI,Viewer=7,
            Actors=Array.Empty<ActorView>(),Bursts=Array.Empty<BlastView>(),Freeze=0};
        g.HearRoom(frame);
        g.Time+=.1;
        var next=frame with{Time=g.Time,Trails=new[]{
            new Trail(left,origin,g.Time,0){Source=1,Gun="galil"},
            new Trail(left,origin,g.Time,0){Source=1,Gun="galil",Secondary=true},
            new Trail(right,origin,g.Time,0){Source=7,Gun="m3"}}};
        g.HearRoom(next);g.HearRoom(next);
        Check(heard.Count==1&&heard[0].Kind==Sound.Strut&&heard[0].Pan>.6,
            "guest hearing, reversed view, no local shot echo or repeated packet");
        heard.Clear();
        var radio=new List<Sound>();
        g.Played+=radio.Add;
        var path=new AirPass(77,1,left,left,false,g.Time+AirPass.Warning,new[]{left},0);
        g.Time+=.1;
        var warning=next with{Time=g.Time,Trails=Array.Empty<Trail>(),Incoming=new[]{path}};
        g.HearRoom(warning);g.HearRoom(warning);
        Check(radio.Count(x=>x==Sound.AirAlert)==1&&!heard.Any(v=>v.Kind==Sound.Flyby),
            "air warning precedes engine arrival");
        g.Time=path.Rush-.03;g.HearRoom(warning with{Time=g.Time});
        Check(!heard.Any(v=>v.Kind==Sound.Flyby),"no engine before the release run");
        g.Time+=.04;g.HearRoom(warning with{Time=g.Time});g.HearRoom(warning with{Time=g.Time});
        g.Time+=.04;g.HearRoom(warning with{Time=g.Time});
        Check(radio.Count(x=>x==Sound.AirAlert)==1&&heard.Count(v=>v.Kind==Sound.Flyby&&v.Pan>.5)==1,
            "guest receives air warning and directional flyby once");
        g.Time+=.37;heard.Clear();
        var near=origin+new V(49,0,0);
        g.PassingRocket(near-new V(0,43,0),near-new V(0,10,0),origin,0);
        Check(heard.Count==0,"no crossing while rocket approaches");
        g.PassingRocket(near-new V(0,10,0),near+new V(0,13,0),origin,0);
        Check(heard.Count==1&&heard[0].Pan>.8&&heard[0].Kind==Sound.Passing,"rocket crossing to the right");
        GameAudio.CombatDemo(folder,stereo,Check);
    }
}

public sealed partial class GameAudio
{
    // Use the exact same channels, gain buses, resampler, priority and output
    // limiter as both live backends. No playback device is opened by this test.
    internal static void CombatDemo(string folder,Voice[] stereo,Action<bool,string> check)
    {
        var clips=Enum.GetValues<Sound>().Select(Clip).ToArray();
        var voices=new List<Channel>();
        var levels=MixLevels.Default;
        foreach(var step in Enum.GetValues<Sound>().Where(Footfall))
        {
            Admit(voices,new(step),clips,levels.Set(1,0));
            check(voices.Count==0&&levels.Set(3,0).Gain(step)>0&&levels.Set(2,0).Gain(step)>0,
                step+" on footsteps bus only");
        }
        check(!clips[(int)Sound.TreadA].SequenceEqual(clips[(int)Sound.TreadB])&&
            !clips[(int)Sound.TreadA].SequenceEqual(clips[(int)Sound.DriftA])&&
            !clips[(int)Sound.DriftA].SequenceEqual(clips[(int)Sound.StrideA]),"independent surfaces and drives");
        check(Enumerable.Range(0,12).Select(i=>TriggerVoice(Sound.Cyclone,i).Speed).Distinct().Count()==12&&
            TriggerVoice(Sound.Torch,17).Speed==1&&TriggerVoice(Sound.Motor,33).Speed==1,"trigger variation without loop jitter");
        foreach(var v in stereo)Admit(voices,v,clips,levels.Set(3,0));
        check(voices.Count==0,"world slider");
        for(int i=0;i<90;i++)Admit(voices,new(Sound.Distant,.1f,World:true),clips,levels);
        Admit(voices,new(Sound.BootB,.4f),clips,levels);
        Admit(voices,new(Sound.Cannon),clips,levels);
        check(voices.Count==Channels&&voices.Any(v=>v.Kind==Sound.BootB)&&voices.Any(v=>v.Kind==Sound.Cannon),
            "near step and own cannon survive saturation");
        var stress=new short[Rate*2];
        RenderBlock(voices,stress,true);
        check(stress.All(s=>Math.Abs((int)s)<31001),"soft peak bound");
        voices.Clear();
        foreach(var kind in new[]{Sound.Torch,Sound.Flare})
        {
            var held=new short[Rate*3/20*2];
            for(int i=0;i<18;i++)
            {
                Admit(voices,new(kind),clips,levels);
                Admit(voices,new(kind,World:true,Emitter:2),clips,levels);
                Admit(voices,new(kind,World:true,Emitter:3),clips,levels);
                RenderBlock(voices,held,true);
                if(voices.Count!=3||held.Max()<1800)throw new InvalidOperationException("Jet loop interrupted");
            }
            RenderBlock(voices,stress,true);
            check(voices.Count==0&&stress[^1]==0,kind+" sustained, three separate sources and smooth release");
        }
        var rpm=new short[Rate*3/20*2];
        for(int i=0;i<16;i++)
        {
            Admit(voices,new(Sound.Motor,.4f,Speed:.77f+i*.03f),clips,levels);
            RenderBlock(voices,rpm,true);
            if(voices.Count!=1||rpm.Max()<500)throw new InvalidOperationException("Engine retriggered");
        }
        RenderBlock(voices,stress,true);
        check(voices.Count==0&&stress[^1]==0,"continuous motor under acceleration and clean stop");
        foreach(var room in new[]{Sound.Harbour,Sound.Furnace,Sound.Ice})
        {
            var bed=new short[Rate/4*2];
            int min=int.MaxValue,max=0;
            long separation=0;
            for(int i=0;i<48;i++)
            {
                Admit(voices,new(room),clips,levels);
                RenderBlock(voices,bed,true);
                int level=bed.Max(s=>Math.Abs((int)s));
                min=Math.Min(min,level);max=Math.Max(max,level);
                for(int k=0;k<bed.Length;k+=2)separation+=Math.Abs(bed[k]-bed[k+1]);
                if(voices.Count!=1)throw new InvalidOperationException("stacked ambient loop");
            }
            RenderBlock(voices,stress,true);
            check(min>=240&&max<3500&&separation>20000000&&voices.Count==0&&stress[^1]==0,
                room+" 12s stereo, single layer, continuous and release "+min+".."+max);
        }
        var data=new List<short>();
        void AdvanceTo(double at,params Voice[] add)
        {
            int length=(int)Math.Round(Rate*at)*2-data.Count;
            if(length>0)
            {
                var chunk=new short[length];
                RenderBlock(voices,chunk,true);
                data.AddRange(chunk);
            }
            foreach(var v in add)Admit(voices,v,clips,levels);
        }
        for(int i=0;i<4;i++)AdvanceTo(.12+.26*i,new Voice(i%2==0?Sound.BootA:Sound.BootB,.65f,-.89f+.21f*i));
        for(int i=0;i<3;i++)AdvanceTo(1.19+.23*i,new Voice(i%2==0?Sound.ServoA:Sound.ServoB,.69f,.83f-.22f*i));
        AdvanceTo(2.06,stereo);
        for(int i=0;i<3;i++)AdvanceTo(2.12+i*.135,new Voice(Sound.Motor,.35f,-.79f+.15f*i,Speed:.84f+i*.08f));
        AdvanceTo(2.49,new Voice(Sound.Spin,.65f));
        for(int i=0;i<12;i++)AdvanceTo(2.62+.059*i,TriggerVoice(Sound.Cyclone,i) with{Gain=.72f,Pan=-.2f});
        for(int i=0;i<2;i++)AdvanceTo(3.38+i*.14,new Voice(Sound.Motor,.52f,.45f+.21f*i,Speed:1.04f-i*.11f));
        for(int i=0;i<4;i++)AdvanceTo(3.69+i*.137,new Voice(Sound.Coax,.73f,-.51f),new Voice(Sound.Coax,.72f,.55f,Speed:1.04f));
        AdvanceTo(4.53,new Voice(Sound.Cannon));
        AdvanceTo(4.84,new Voice(Sound.Detonate,.79f,.46f,.83f));
        AdvanceTo(6.39,new Voice(Sound.Phase,.84f));
        AdvanceTo(6.55,new Voice(Sound.Evaporate,.86f,-.4f));
        for(int i=0;i<8;i++)AdvanceTo(7.76+.145*i,new Voice(Sound.Torch));
        AdvanceTo(9.26,new Voice(Sound.HelpPing));
        AdvanceTo(9.65,new Voice(Sound.HelpReply));
        AdvanceTo(10.03,new Voice(Sound.HelpCare,.82f,.42f));
        AdvanceTo(10.69,new Voice(Sound.Salvo,.84f,-.41f));
        AdvanceTo(11.42,new Voice(Sound.Passing,.67f,.83f));
        AdvanceTo(11.93,new Voice(Sound.Triad,.87f,.52f));
        AdvanceTo(13.13,new Voice(Sound.AirAlert));
        for(int i=0;i<5;i++)AdvanceTo(13.83+i*.31,new Voice(i%2==0?Sound.BootA:Sound.BootB,.55f,-.72f+i*.21f));
        AdvanceTo(15.84,new Voice(Sound.Flyby,.93f,-.68f));
        for(int i=0;i<5;i++)AdvanceTo(16.73+i*.222,new Voice(Sound.Detonate,.54f,-.8f+.41f*i,.78f,Speed:1+(i%3-1)*.059f));
        AdvanceTo(19.55,new Voice(Sound.Snap));
        AdvanceTo(19.79,new Voice(Sound.Span,.91f,-.37f));
        AdvanceTo(19.93,new Voice(Sound.Ground,.48f));
        AdvanceTo(20.64,new Voice(Sound.Glint,.85f,.48f));
        AdvanceTo(21.54,new Voice(Sound.SpanHeavy,.94f,-.5f));
        AdvanceTo(21.72,new Voice(Sound.Kinetic,.47f));
        AdvanceTo(22.83,new Voice(Sound.Zenith,.88f,.5f));
        AdvanceTo(24.07,new Voice(Sound.Orion,.88f,-.44f));
        AdvanceTo(25.08,new Voice(Sound.Pulsar,.84f,.47f));
        AdvanceTo(26.1,new Voice(Sound.Reload,.92f));
        AdvanceTo(27.29,new Voice(Sound.Chamber));
        AdvanceTo(27.86,new Voice(Sound.Ready));
        AdvanceTo(28.21,new Voice(Sound.Snap));
        AdvanceTo(28.75,new Voice(Sound.Lob));
        AdvanceTo(29.33,new Voice(Sound.Detonate,.54f,.34f,.78f));
        AdvanceTo(30.68,new Voice(Sound.Descent,.95f,-.5f));
        AdvanceTo(31.47,new Voice(Sound.Pallet,.97f,-.68f));
        AdvanceTo(31.53,new Voice(Sound.Approach,.6f,.46f));
        AdvanceTo(32.01,new Voice(Sound.Retro,.91f,.6f));
        AdvanceTo(33.09,new Voice(Sound.Footing,.97f,.4f));
        AdvanceTo(33.89,new Voice(Sound.Plant,.86f,-.45f));
        AdvanceTo(34.56,new Voice(Sound.Slew,.81f,-.56f));
        for(int i=0;i<3;i++)AdvanceTo(34.85+i*.25,new Voice(Sound.Sentry,.92f,-.59f));
        AdvanceTo(35.9,new Voice(Sound.Seat));
        for(int i=0;i<7;i++)AdvanceTo(36.35+i*.115,new Voice(Sound.Rotary,.84f,.22f,Speed:1+(i%3)*.016f));
        AdvanceTo(37.39,new Voice(Sound.Fold,.9f,.24f));
        for(int i=0;i<4;i++)AdvanceTo(38.4+i*.357,new Voice(i%2==0?Sound.TreadA:Sound.TreadB,.83f,-.89f+.22f*i));
        for(int i=0;i<4;i++)AdvanceTo(40.03+i*.344,new Voice(i%2==0?Sound.DriftA:Sound.DriftB,.75f,-.17f+.26f*i));
        for(int i=0;i<4;i++)AdvanceTo(41.55+i*.387,new Voice(i%2==0?Sound.StrideA:Sound.StrideB,.84f,.86f-.23f*i));
        AdvanceTo(43.2,new Voice(Sound.Cloak,.81f));
        AdvanceTo(43.92,new Voice(Sound.ServoB,.095f,.22f));
        AdvanceTo(44.24,new Voice(Sound.ServoA,.069f,.29f));
        AdvanceTo(44.61,new Voice(Sound.Reveal,.71f,.49f));
        AdvanceTo(44.78,new Voice(Sound.Shard,.82f,.42f));
        AdvanceTo(45,new Voice(Sound.EdgeHit,.82f,.34f));
        AdvanceTo(45.65,new Voice(Sound.Blade,.93f));
        AdvanceTo(46.24,new Voice(Sound.Blade,.93f));
        AdvanceTo(46.395,new Voice(Sound.Scrape,.77f));
        AdvanceTo(47.1);
        int peak=data.Max(s=>Math.Abs((int)s));
        check(peak>10000&&peak<31001&&data[^1]==0&&data[^2]==0,"stereo 47.1 s, peak "+peak);
        Waveform(Path.Combine(folder,"Combat.wav"),data);
        RadioCheck(folder,data,check);
    }
    private static void RadioCheck(string folder,List<short> combat,Action<bool,string> check)
    {
        foreach(bool east in new[]{false,true})
        {
            var script=RadioBank.Script(east);
            foreach(string k in new[]{"base","shield","plant0","plant1","air","line","care","turret","launcher"}
                .Concat(Enumerable.Range(0,7).SelectMany(i=>new[]{"taken"+i,"lost"+i,"under"+i}))
                .Concat(Enumerable.Range(0,Tech.Count).Select(i=>"tech"+i)))
                check(script.ContainsKey(k),"event "+east+" "+k);
            foreach(var pair in script)
            {
                var clip=RadioVoice.Synthesize(pair.Value,east,UiLanguage.Russian);
                check(clip.Levels.Max()>.7&&clip.Wave.Length>12844&&clip.Wave.Length<132344,"speech "+east+" "+pair.Key);
            }
        }
        var result=new List<short>();
        foreach(var (east,key,from) in new (bool,string,double)[]{
            (false,"taken0",0),(false,"under3",2.5),(false,"care",10.9),
            (true,"base",12.48),(true,"lost1",16.3),(true,"tech7",32.1),(true,"launcher",34.43)})
        {
            var source=RadioBank.Sample(east,RadioBank.Cue(east,key))!;
            var voice=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,short>(source.AsSpan()).ToArray();
            int pos=0;
            var silence=new short[voice.Length];
            MixSpeech(silence,false,voice,ref pos,new MixLevels(Radio:0));
            check(pos==voice.Length&&silence.All(n=>n==0),"muted "+key);
            int begin=(int)(from*Rate),frames=Rate*5/2;
            var bed=combat.Skip(begin*2).Take(frames*2).Select(v=>(short)(v*.42)).ToArray();
            for(int i=0;i<frames;i++)
            {
                double gain=Math.Min(1,Math.Min(i,frames-i)/2400d);
                bed[2*i]=(short)(bed[2*i]*gain);bed[2*i+1]=(short)(bed[2*i+1]*gain);
            }
            pos=0;
            MixSpeech(bed,true,voice,ref pos,MixLevels.Default);
            check(pos==voice.Length&&bed.Count(n=>Math.Abs((int)n)>=32000)<45,"dispatch "+key);
            result.AddRange(bed);
        }
        Waveform(Path.Combine(folder,"Radio.wav"),result);
    }
    internal static void Waveform(string path,List<short> data)
    {
        using var wav=new BinaryWriter(File.Create(path));
        wav.Write("RIFF"u8);wav.Write(36+data.Count*2);wav.Write("WAVEfmt "u8);wav.Write(16);
        wav.Write((short)1);wav.Write((short)2);wav.Write(Rate);wav.Write(4*Rate);
        wav.Write((short)4);wav.Write((short)16);wav.Write("data"u8);wav.Write(data.Count*2);
        foreach(var sample in data)wav.Write(sample);
    }
}
