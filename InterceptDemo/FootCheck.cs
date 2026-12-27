namespace CadDustLab;

public sealed partial class Combat
{
    internal static void FootCheck(string folder)
    {
        static void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException("Footsteps "+label);
        }
        var scene=Scene.Load(ArenaDefinition.Foundry);
        var g=new Combat(scene,true){SoundOn=true};
        var p=new Player(scene);
        g.SetBotCount(1,p);
        g.RestartRound(p);
        g.Time=g.freezeEnds+1;
        var origin=new V(1536,-378,64.03);
        g.lastEye=origin;g.lastYaw=0;
        var steps=new List<GameAudio.Voice>();
        g.Stepped+=steps.Add;
        bool enemy=g.PlayerTeam!=Team.CT;
        GameAudio.Voice Step(double x,double y=69,double z=0,bool soft=false,bool ally=false,int beat=0)
        {
            var at=origin+new V(x,y,z);
            int n=steps.Count;
            g.StepSound(at-new V(5,0,0),at,1,ally?!enemy:enemy,soft?24:33+56*beat,.025,soft);
            Check(steps.Count==n+1,$"missing {x} {y} {z} {soft}");
            return steps[^1];
        }
        var l=Step(-155);var r=Step(155);var quiet=Step(155,soft:true);var friend=Step(155,ally:true);
        var top=Step(155,69,168);
        Check(l.Pan<-.6&&r.Pan>.6&&Math.Abs(l.Gain-r.Gain)<.001,"bearing");
        Check(quiet.Gain<.2*r.Gain&&friend.Gain<.45*r.Gain,"crouch and friends");
        Check(top.Kind==Sound.GrateB&&l.Kind==Sound.BootB&&top.Filter<.4&&top.Gain<r.Gain,"floor");
        var wall=Step(0,930);
        Check(wall.Filter<top.Filter&&wall.Gain<top.Gain,"wall");
        g.lastYaw=Math.PI;Check(Step(155).Pan<-.6,"listener turns");g.lastYaw=0;

        int start=steps.Count;
        g.StepSound(origin,origin,1,enemy,33,.025,false);
        g.StepSound(origin,origin+new V(400,0,0),1,enemy,33,.025,false);
        g.StepSound(origin+new V(1495,0,0),origin+new V(1500,0,0),1,enemy,33,.025,false);
        g.SoundOn=false;g.StepSound(origin,origin+new V(5,0,0),1,enemy,33,.025,false);
        Check(steps.Count==start,"stationary, teleport, out of range, muted");
        g.SoundOn=true;
        var demo=new List<GameAudio.Voice>();
        for(int i=0;i<9;i++)demo.Add(Step((i-4)*56,beat:i));
        for(int i=0;i<8;i++)demo.Add(Step((3.5-i)*56,69,168,beat:i));
        GameAudio.PreviewSteps(folder,demo);
        steps.Clear();
        var bot=g.Bots.Single(b=>b.IsCt==enemy);
        p.Place(scene,new V(2712,247,64.03),Math.PI);
        bot.Eye=new V(2820,82,64.03);bot.NextShot=double.PositiveInfinity;
        for(int i=0;i<96;i++)g.Advance(p,default,.025);
        Check(steps.Any(v=>Math.Abs(v.Pan)>.02),"live enemy without player activity");
        File.WriteAllText(Path.Combine(folder,"steps.txt"),
            FormattableString.Invariant($"Foundry. Live contacts {steps.Count}. Pan {l.Pan:F2} / {r.Pan:F2}. Gain enemy {r.Gain:F3}, crouch {quiet.Gain:F3}, ally {friend.Gain:F3}. Filter overhead {top.Filter:F2}, wall {wall.Filter:F2}. Stereo PCM left/right verified."));
    }
}

public sealed partial class GameAudio
{
    internal static void CheckMix(string folder)
    {
        static void Check(bool ok,string n){if(!ok)throw new InvalidOperationException("Volume "+n);}
        static double Peak(Sound kind,MixLevels mix)
        {
            var a=new short[2048];
            RenderBlock(new List<Channel>{new(new Voice(kind),Clip(kind))},a,true,mix);
            return a.Max(s=>Math.Abs((int)s));
        }
        var a=MixLevels.Default;
        var b=new MixLevels(50,60,40,20,10);
        foreach(var pair in new[]{(Sound.BootA,.30),(Sound.Sidearm,.20),(Sound.Furnace,.10)})
        {
            var raw=Peak(pair.Item1,a);
            Check(raw>0&&Math.Abs(Peak(pair.Item1,b)/raw-pair.Item2)<.01&&Peak(pair.Item1,b.Toggle())==0,pair.Item1.ToString());
        }
        string path=Path.Combine(folder,"volume.json");
        Check(b.Save(path)&&MixLevels.Read(path)==b&&b.Toggle().Toggle()==b,"roundtrip");
        var speech=RadioVoice.Synthesize(RadioBank.Cue(false,"plant0"),false,UiLanguage.Russian,b.Gain(4));
        var mute=RadioVoice.Synthesize(RadioBank.Cue(false,"plant0"),false,UiLanguage.Russian,0);
        Check(speech.Wave.Skip(44).Any(x=>x!=0)&&!mute.Wave.Skip(44).Any(x=>x!=0)&&speech.Levels.SequenceEqual(mute.Levels),"Radio PCM");
        File.WriteAllText(Path.Combine(folder,"mix.txt"),"Master 50%, footsteps 30%, effects 20%, ambience 10%, voice channel and save/load OK.");
    }
    internal static void PreviewSteps(string folder,List<Voice> demo)
    {
        var channels=new List<Channel>();
        var output=new List<short>();
        for(int index=0;index<demo.Count;index++)
        {
            var voice=demo[index];
            channels.Add(new(voice,Clip(voice.Kind)));
            var block=new short[2*Rate*28/100];
            RenderBlock(channels,block,true);
            long left=0,right=0;
            for(int i=0;i<block.Length;i+=2)
            {
                left+=(long)block[i]*block[i];right+=(long)block[i+1]*block[i+1];
            }
            if(left+right==0||voice.Pan<-.6&&left<2*right||voice.Pan>.6&&right<2*left)
                throw new InvalidOperationException("Footstep stereo PCM");
            output.AddRange(block);
            if(index==8||index==demo.Count-1)
            {
                var tail=new short[Rate];RenderBlock(channels,tail,true);output.AddRange(tail);
            }
        }
        var mono=new short[Rate/2];
        RenderBlock(new List<Channel>{new(demo[0],Clip(demo[0].Kind))},mono,false);
        if(!mono.Any(s=>s!=0))throw new InvalidOperationException("Footstep mono fallback");
        using var wav=new BinaryWriter(File.Create(Path.Combine(folder,"Footsteps.wav")));
        wav.Write("RIFF"u8);wav.Write(36+output.Count*2);wav.Write("WAVEfmt "u8);wav.Write(16);
        wav.Write((short)1);wav.Write((short)2);wav.Write(Rate);wav.Write(4*Rate);
        wav.Write((short)4);wav.Write((short)16);wav.Write("data"u8);wav.Write(output.Count*2);
        foreach(var sample in output)wav.Write(sample);
    }
}
