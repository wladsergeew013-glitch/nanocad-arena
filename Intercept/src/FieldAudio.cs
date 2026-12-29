using System.IO;

namespace CadDustLab;

public sealed partial class GameAudio
{
    // The mono bank is embedded in every player. Convert and layer it once
    // when the audio worker starts, not on a combat tick or a rendering thread.
    private enum Sample { Cannon, Brass, Rubble, Fuel, Ions, Boot, Piston, Spin, Field }
    private static class Bank
    {
        internal static readonly short[][] Source=Load();
        private static short[][] Load()
        {
            using var stream=typeof(GameAudio).Assembly.GetManifestResourceStream("Intercept.field-audio.bin")
                ??throw new InvalidDataException("Missing Intercept field sounds");
            using var reader=new BinaryReader(stream);
            if(reader.ReadInt32()!=0x31534149)throw new InvalidDataException("Audio format");
            var list=new short[Enum.GetValues<Sample>().Length][];
            for(int i=0;i<list.Length;i++)
            {
                int count=reader.ReadInt32();
                if(count is <1 or >Rate*4)throw new InvalidDataException("Audio duration");
                list[i]=new short[count];
                byte[] bytes=reader.ReadBytes(count*2);
                if(bytes.Length!=count*2)throw new EndOfStreamException();
                Buffer.BlockCopy(bytes,0,list[i],0,count*2);
            }
            if(stream.Position!=stream.Length)throw new InvalidDataException("Unexpected audio data");
            return list;
        }
    }

    private readonly record struct Layer(Sample Source,double Gain,double Speed=1,double Start=0,double Delay=0);
    private static short[] Layers(double seconds,short[]? dry,double level,params Layer[] layers)
    {
        int count=(int)(seconds*Rate);
        var mix=new float[count];
        if(dry!=null)for(int i=0;i<Math.Min(count,dry.Length);i++)mix[i]=(float)(dry[i]*level);
        foreach(var layer in layers)
        {
            var pcm=Bank.Source[(int)layer.Source];
            int begin=(int)(Rate*layer.Delay);
            double p=layer.Start*Rate;
            for(int i=begin;i<count&&p<pcm.Length-1;i++,p+=layer.Speed)
            {
                int k=(int)p;
                double x=pcm[k]+(pcm[k+1]-pcm[k])*(p-k);
                mix[i]+=(float)(x*layer.Gain*Math.Min(1,(i-begin)/38d));
            }
        }
        var result=new short[count];
        double fade=1/(Rate*Math.Min(.055,seconds*.18));
        for(int i=0;i<count;i++)
        {
            double window=Math.Min(1,(count-1-i)*fade);
            result[i]=(short)(23000*window*Math.Tanh(mix[i]/23000d));
        }
        return result;
    }

    private static short[] Colour(Sound sound,short[] dry)
    {
        // Keep the tonal fingerprints of individual weapons and add a real
        // mechanical transient. These samples are intentionally mono: the
        // mixer applies bearing, distance and cover at play time.
        return sound switch
        {
            Sound.BootA or Sound.BootB => Layers(.32,dry,.54,new Layer(Sample.Boot,.49,sound==Sound.BootA?1.06:.93)),
            Sound.GrateA or Sound.GrateB => Layers(.37,dry,.9,new Layer(Sample.Piston,.46,sound==Sound.GrateA?1.28:1.13)),
            Sound.ServoA or Sound.ServoB => Layers(.31,dry,.8,new Layer(Sample.Piston,.57,sound==Sound.ServoA?.86:1.03)),
            Sound.CrunchA or Sound.CrunchB => Layers(.37,dry,.95,new Layer(Sample.Boot,.24,sound==Sound.CrunchA?.83:.91)),
            Sound.Land=>Layers(.43,dry,.59,new Layer(Sample.Boot,.53,.8),new Layer(Sample.Piston,.35,.74,Delay:.041)),
            Sound.Cannon=>Layers(1.72,dry,.48,new Layer(Sample.Cannon,.96,.89),new Layer(Sample.Brass,.64,.85),
                new Layer(Sample.Field,.42,.68,Delay:.048),new Layer(Sample.Piston,.43,.69,Delay:.15),
                new Layer(Sample.Brass,.4,.7,Delay:.56)),
            Sound.Detonate=>Layers(1.87,dry,.46,new Layer(Sample.Rubble,.91,.94),new Layer(Sample.Cannon,.63,.84,Delay:.036)),
            Sound.Pulse=>Layers(.84,dry,.64,new Layer(Sample.Rubble,.46,1.29)),
            Sound.Torch or Sound.Flare=>JetClip(sound,dry),
            Sound.Weld or Sound.Cyclone=>Layers(.194,dry,.83,new Layer(Sample.Brass,.37,sound==Sound.Weld?.88:1.16)),
            Sound.Span=>Layers(.78,dry,.82,new Layer(Sample.Brass,.49,1.31),
                new Layer(Sample.Cannon,.29,1.73,Delay:.01),new Layer(Sample.Piston,.32,1.16,Delay:.31)),
            Sound.SpanHeavy=>Layers(1.45,dry,.76,new Layer(Sample.Brass,.71,.79),
                new Layer(Sample.Cannon,.68,1.23,Delay:.014),new Layer(Sample.Cannon,.24,1.06,.08,.223),
                new Layer(Sample.Piston,.39,.79,Delay:.68)),
            Sound.Orion=>Layers(.97,dry,.79,new Layer(Sample.Brass,.64,.96),new Layer(Sample.Ions,.61,1.43,Delay:.072),
                new Layer(Sample.Field,.28,.96,Delay:.51)),
            Sound.Glint=>Layers(.64,dry,.87,new Layer(Sample.Field,.53,1.78),new Layer(Sample.Ions,.17,1.81,Delay:.046)),
            Sound.Zenith=>Layers(1.32,dry,.86,new Layer(Sample.Ions,.72,.72),new Layer(Sample.Cannon,.45,1.47,Delay:.026)),
            Sound.Pulsar=>Layers(.94,dry,.98,new Layer(Sample.Field,.28,1.46),
                new Layer(Sample.Ions,.53,1.31,Delay:.027),new Layer(Sample.Ions,.4,1.66,Delay:.13)),
            Sound.Ram or Sound.Gate=>Layers(.72,dry,.86,new Layer(Sample.Brass,.5,sound==Sound.Ram?.72:.86),new Layer(Sample.Piston,.28,1.48,Delay:sound==Sound.Ram?.33:.19)),
            Sound.Ignition=>Layers(1.03,dry,.68,new Layer(Sample.Brass,.51,.73),new Layer(Sample.Fuel,.68,1.46)),
            Sound.Phase or Sound.NullRay=>Layers(.81,dry,.71,new Layer(Sample.Ions,.64,sound==Sound.Phase?1.19:1.49)),
            Sound.Reload=>Layers(.52,dry,.51,new Layer(Sample.Piston,.27,1.39),new Layer(Sample.Piston,.33,.94,Delay:.27)),
            Sound.Distant=>Layers(.81,dry,.67,new Layer(Sample.Cannon,.48,1.16,.076)),
            Sound.Remote=>Layers(.24,dry,.64,new Layer(Sample.Brass,.34,.92)),
            _=>dry
        };
    }

    // After a single ignition each emitter owns one continuous voice. Fold
    // different sections of the jet together before playback so the loop
    // has neither a recurring ignition transient nor a sudden level change.
    private const int JetLoop=Rate*41/100;
    private static bool IsEngine(Sound kind)=>kind is Sound.Motor or Sound.Turbine or Sound.Hover;
    private static short[] EngineClip(Sound kind)
    {
        // Integer harmonics wrap once per second. Vary RPM in the playback
        // channel without triggering another attack on each game tick.
        var pcm=new short[Rate];
        var random=new Random(710+(int)kind);
        double low=0,air=0;
        for(int i=0;i<Rate;i++)
        {
            double a=Math.Tau*i/Rate;
            double n=random.NextDouble()*2-1;
            low+=.032*(n-low);
            air+=.18*(n-air);
            double rpm=a*38+.13*Math.Sin(6*a)+.17*Math.Sin(11*a);
            double fade=Math.Min(1,Math.Min(i,Rate-1-i)/140d);
            double wave=kind switch
            {
                Sound.Motor=>(.41*Math.Sin(2*rpm)+.18*Math.Sin(3*rpm)+.12*Math.Sin(5*rpm)
                    +fade*(low*1.7+.24*air))*(.81+.17*Math.Cos(rpm)+.08*Math.Cos(12*a))+.07*Math.Cos(337*a),
                Sound.Turbine=>.21*Math.Sin(101*a)+.11*Math.Sin(257*a+.81*Math.Cos(3*a))
                    +.043*Math.Sin(834*a)+fade*(.81*air+low*1.06+.07*n),
                _=>.31*Math.Sin(92*a)+.18*Math.Sin(95*a+.51*Math.Sin(a))+.11*Math.Sin(190*a)
                    +.085*Math.Sin(381*a+Math.Sin(a))+.6*fade*low
            };
            pcm[i]=(short)(14800*wave);
        }
        return pcm;
    }
    private static short[] JetClip(Sound kind,short[] dry)
    {
        bool plasma=kind==Sound.Flare;
        var fuel=Bank.Source[(int)Sample.Fuel];
        const int length=Rate*133/100,blend=Rate*14/100;
        var pcm=new short[length];
        for(int i=0;i<length;i++)
        {
            double t=i/(double)Rate;
            int k=(int)((t*(plasma?1.19:.95)+.075)*Rate);
            double raw=fuel[k]*(.8+1.35*Math.Min(t,1.12));
            if(i<dry.Length)raw+=dry[i]*.54;
            if(plasma)raw+=Math.Sin(1092*t+2.7*Math.Sin(18*t))*960+
                Math.Sin(1879*t+4.8*Math.Cos(17*t))*480;
            raw*=Math.Min(1,t*710);
            if(i>=length-blend)
            {
                double a=(i-(length-blend))*(Math.PI*.5/blend);
                raw=raw*Math.Cos(a)+pcm[JetLoop+i-length]*Math.Sin(a);
            }
            pcm[i]=(short)(22500*Math.Tanh(raw/22500));
        }
        return pcm;
    }
    // A weight transfer, then an independent drive on each leg. Keep
    // the layer of snow underneath the boot rather than replacing it.
    private static short[] HeavyFoot(Sound sound)
    {
        bool machine=sound is Sound.StrideA or Sound.StrideB or Sound.ServoStep;
        bool landing=sound is Sound.LoadStep or Sound.ServoStep;
        bool snow=sound is Sound.DriftA or Sound.DriftB;
        bool right=sound is Sound.TreadB or Sound.DriftB or Sound.StrideB;
        var floor=landing?Sound.Land:snow?Sound.CrunchA:machine?Sound.ServoA:Sound.BootA;
        if(right)floor++;
        return Layers(landing?.53:.4,FootClip(floor),snow?1.16:.76,
            new Layer(Sample.Boot,machine?.34:snow?.42:.72,right?.73:.68),
            new Layer(Sample.Piston,machine?.81:snow?.31:.44,machine?right?.86:.72:right?.64:.68,Delay:right?.032:.019),
            new Layer(Sample.Piston,machine?.32:.24,right?1.12:1.28,.052,right?.116:.1),
            new Layer(machine?Sample.Spin:Sample.Brass,machine?.33:snow?.077:.135,machine?1.46:.93,
                machine?.1:.066,landing?.107:.055));
    }
    private static short[] FieldClip(Sound sound)=>sound switch
    {
        >=Sound.TreadA and <=Sound.ServoStep=>HeavyFoot(sound),
        Sound.Scrape=>Layers(.34,RingEdge(),.89,new Layer(Sample.Piston,.74,1.62),new Layer(Sample.Brass,.57,1.61,.09,.019),
            new Layer(Sample.Boot,.5,1.62,Delay:.014)),
        Sound.EdgeHit=>Layers(.28,null,0,new Layer(Sample.Boot,.61,1.04),new Layer(Sample.Field,.55,2.1,.02),
            new Layer(Sample.Ions,.28,2.3,.12,.044)),
        Sound.Cloak or Sound.Reveal=>VeilClip(sound==Sound.Reveal),
        Sound.Sentry=>Layers(.31,ArmamentClip(Sound.Flux),.42,new Layer(Sample.Field,.83,1.56),
            new Layer(Sample.Ions,.5,1.92,.025,.014),new Layer(Sample.Piston,.21,1.85,.012,.048)),
        Sound.Rotary=>Layers(.39,ArmamentClip(Sound.Cyclone),.45,new Layer(Sample.Cannon,.64,1.86),
            new Layer(Sample.Piston,.68,1.37,Delay:.021),new Layer(Sample.Brass,.3,1.27,Delay:.079)),
        Sound.Slew=>Layers(.24,null,0,new Layer(Sample.Spin,.49,1.67,.17),new Layer(Sample.Field,.36,1.72,.19,.018),
            new Layer(Sample.Piston,.19,1.82,.05,.16)),
        Sound.Seat=>Layers(.33,null,0,new Layer(Sample.Boot,.42,.8),new Layer(Sample.Piston,.41,1.47,Delay:.058),
            new Layer(Sample.Piston,.49,1.08,Delay:.169),new Layer(Sample.Brass,.28,1.53,.036,.154)),
        Sound.Fold=>Layers(.69,null,0,new Layer(Sample.Piston,.67,1.16),new Layer(Sample.Spin,.39,.69,.14,.088),
            new Layer(Sample.Boot,.84,.68,Delay:.455),new Layer(Sample.Brass,.24,1.38,Delay:.43)),
        Sound.Descent=>Layers(.89,null,0,new Layer(Sample.Fuel,.45,1.69,.13),new Layer(Sample.Spin,.46,1.14,.36,.23),
            new Layer(Sample.Fuel,.55,2.1,.22,.43),new Layer(Sample.Piston,.21,1.19,Delay:.68)),
        Sound.Retro=>Layers(1.13,AirRush(),.52,new Layer(Sample.Spin,.55,.72,.24),new Layer(Sample.Fuel,.52,.78,Delay:.07),
            new Layer(Sample.Fuel,.68,1.17,.23,.55),new Layer(Sample.Piston,.68,.94,Delay:.96)),
        Sound.Pallet=>Layers(.53,null,0,new Layer(Sample.Boot,.81,.72),new Layer(Sample.Rubble,.27,.87,.13,.011),
            new Layer(Sample.Brass,.55,1.29,Delay:.063),new Layer(Sample.Piston,.39,1.46,Delay:.172)),
        Sound.Plant=>Layers(.69,null,0,new Layer(Sample.Piston,.72,.7),new Layer(Sample.Boot,.67,.53),
            new Layer(Sample.Spin,.37,.84,.08,.063),new Layer(Sample.Piston,.49,1.42,.011,.259),
            new Layer(Sample.Piston,.43,1.31,.017,.336)),
        Sound.Collapse=>Layers(2.16,null,0,new Layer(Sample.Boot,.86,.54),new Layer(Sample.Cannon,.54,.48,Delay:.062),
            new Layer(Sample.Rubble,.76,.81,.013,.124),new Layer(Sample.Brass,.44,.49,.032,.346),
            new Layer(Sample.Rubble,.62,.56,Delay:.48),new Layer(Sample.Piston,.51,.59,.041,.72),
            new Layer(Sample.Brass,.32,.78,Delay:1.04),new Layer(Sample.Rubble,.24,1.04,.21,1.23)),
        Sound.OnlineWest=>Layers(.82,null,0,new Layer(Sample.Piston,.61,.8),
            new Layer(Sample.Boot,.48,.72,Delay:.1),new Layer(Sample.Spin,.68,1.28,.13,.117)),
        Sound.OnlineEast=>Layers(.84,null,0,new Layer(Sample.Field,.83,.85,.091),
            new Layer(Sample.Ions,.62,1.1,.033,.122),new Layer(Sample.Spin,.44,1.69,Delay:.18)),
        Sound.WeldArc=>Layers(.46,null,0,new Layer(Sample.Fuel,.6,1.51,.19),
            new Layer(Sample.Ions,.55,2.38,.13,.029),new Layer(Sample.Brass,.24,1.14,.11,.14)),
        Sound.ShellImpact=>Layers(2.07,ArmamentClip(Sound.Detonate),.71,
            new Layer(Sample.Cannon,.95,.68),new Layer(Sample.Field,.43,1.51),
            new Layer(Sample.Rubble,.98,.85,Delay:.052),new Layer(Sample.Cannon,.49,.5,.04,.12),
            new Layer(Sample.Rubble,.41,1.36,.18,.38),new Layer(Sample.Brass,.38,.76,.13,.53)),
        Sound.PowerFist=>Layers(.87,ArmamentClip(Sound.Anvil),.49,new Layer(Sample.Piston,.97,.72),
            new Layer(Sample.Cannon,.65,1.3,Delay:.02),new Layer(Sample.Brass,.4,.77,Delay:.2)),
        Sound.Rivet=>Layers(.36,null,0,new Layer(Sample.Piston,.68,1.27),
            new Layer(Sample.Piston,.54,1.61,.012,.103),new Layer(Sample.Boot,.45,1.25,Delay:.13)),
        Sound.Approach=>PodSignal(),
        Sound.Footing=>Layers(1.23,null,0,new Layer(Sample.Cannon,.72,.56,.012),new Layer(Sample.Boot,.86,.44),
            new Layer(Sample.Spin,.42,1.31,.16,.047),new Layer(Sample.Piston,.64,1.29,.033,.08),
            new Layer(Sample.Rubble,.66,1.09,.012,.035),new Layer(Sample.Piston,.57,.85,Delay:.16),
            new Layer(Sample.Fuel,.36,1.7,.32,.21),new Layer(Sample.Piston,.51,.73,Delay:.42)),
        Sound.Chips=>Layers(.23,null,0,new Layer(Sample.Rubble,.66,1.51,.15),new Layer(Sample.Boot,.4,1.64,.046,.048)),
        Sound.Kinetic=>Layers(.26,ArmamentClip(Sound.Anvil),.41,new Layer(Sample.Piston,.47,1.27),new Layer(Sample.Brass,.42,1.49,.08,.016)),
        Sound.Ground=>Layers(.33,null,0,new Layer(Sample.Field,.82,.86),new Layer(Sample.Ions,.49,1.73,.11,.026)),
        Sound.PulseHit=>Layers(.17,BasicClip(Sound.Hurt),.44,new Layer(Sample.Boot,.54,1.67)),
        Sound.AcidHit=>Layers(.39,BasicClip(Sound.Fizz),.7,new Layer(Sample.Fuel,.61,2.1,.12),new Layer(Sample.Ions,.32,1.5,.04,.063)),
        Sound.Ready=>Layers(.15,null,0,new Layer(Sample.Piston,.36,1.59),new Layer(Sample.Brass,.16,1.47,.077,.044)),
        Sound.Chamber=>Layers(.27,null,0,new Layer(Sample.Piston,.45,1.07),new Layer(Sample.Boot,.27,1.69,.035,.092)),
        Sound.FluxReady=>Layers(.42,null,0,new Layer(Sample.Field,.36,.83),new Layer(Sample.Ions,.28,1.41,.03,.095)),
        Sound.Breech=>Layers(.54,null,0,new Layer(Sample.Piston,.57,.79),new Layer(Sample.Spin,.16,1.7,.34,.058),
            new Layer(Sample.Boot,.29,1.37,Delay:.29)),
        Sound.Seal=>Layers(.19,null,0,new Layer(Sample.Field,.37,1.79),new Layer(Sample.Piston,.19,1.39,Delay:.052)),
        Sound.Lob=>Layers(.65,BasicClip(Sound.Arc),.39,new Layer(Sample.Cannon,.58,1.58,.075),new Layer(Sample.Fuel,.48,2.12),
            new Layer(Sample.Piston,.43,1.34,Delay:.177)),
        Sound.IonLob=>Layers(.78,BasicClip(Sound.Arc),.46,new Layer(Sample.Field,.66,.82),new Layer(Sample.Ions,.52,1.74,Delay:.039)),
        Sound.Snap=>Layers(.18,null,0,new Layer(Sample.Piston,.36,1.66),new Layer(Sample.Field,.23,1.69,Delay:.055)),
        Sound.Coax=>Layers(.275,BasicClip(Sound.Heavy),.43,new Layer(Sample.Brass,.65,.82),new Layer(Sample.Piston,.31,1.29,Delay:.043)),
        Sound.Evaporate=>Layers(1.1,null,0,new Layer(Sample.Ions,.96,.8),new Layer(Sample.Field,.42,.67,Delay:.096)),
        Sound.ShieldImpact=>Layers(.255,BasicClip(Sound.Hit),.31,new Layer(Sample.Field,.74,1.2)),
        Sound.Reactor=>Layers(.86,ArmamentClip(Sound.Helios),.81,new Layer(Sample.Ions,.62,1.22),new Layer(Sample.Cannon,.39,1.52)),
        Sound.Ricochet=>Layers(.24,BasicClip(Sound.Fizz),.34,new Layer(Sample.Field,.6,1.64)),
        Sound.Spin=>Layers(.53,null,0,new Layer(Sample.Spin,.26,1.18,.16),new Layer(Sample.Piston,.17,1.3)),
        // The cassette indexes after the report. The Collective's cells
        // close with a sequence of short ion discharges instead.
        Sound.Salvo=>Layers(1.09,ArmamentClip(sound),.77,new Layer(Sample.Cannon,.54,1.48),
            new Layer(Sample.Fuel,.63,1.72),new Layer(Sample.Piston,.67,1.12,Delay:.67),new Layer(Sample.Brass,.3,1.35,Delay:.78)),
        Sound.Triad=>Layers(.99,ArmamentClip(sound),.79,new Layer(Sample.Ions,.61,1.35),new Layer(Sample.Field,.42,1.63,Delay:.024),
            new Layer(Sample.Field,.39,1.43,Delay:.079),new Layer(Sample.Field,.37,1.19,Delay:.144)),
        Sound.AirAlert=>AirWarning(),
        Sound.Passing=>Layers(.32,null,0,new Layer(Sample.Fuel,.61,1.43,.18),new Layer(Sample.Spin,.44,1.36,.33),
            new Layer(Sample.Brass,.16,.68,Delay:.051)),
        Sound.Flyby=>Layers(1.13,AirRush(),.96,new Layer(Sample.Fuel,.43,1.08,Delay:.34),
            new Layer(Sample.Spin,.32,1.32,.19,.61)),
        Sound.HelpPing or Sound.HelpReply or Sound.HelpCare=>MedicSignal(sound),
        _=>throw new ArgumentOutOfRangeException(nameof(sound))
    };

    private static short[] RingEdge()
    {
        var data=new short[(int)(Rate*.34)];
        for(int i=0;i<data.Length;i++)
        {
            double t=i/(double)Rate;
            double hit=Math.Sin(Math.Tau*t*(246-850*t))*Math.Exp(-50*t);
            double flex=Math.Sin(8450*t)*Math.Exp(-18*t)+.57*Math.Sin(14283*t)*Math.Exp(-14*t)+
                .42*Math.Sin(24410*t)*Math.Exp(-26*t);
            data[i]=(short)(Math.Min(1,t*1680)*(10300*hit+4120*flex));
        }
        return data;
    }
    private static short[] VeilClip(bool release)
    {
        // A short descending comb with a scattered ion tail when the
        // field collapses. The opening sound rises over the fade-in.
        double length=release?.34:.56;
        var data=new short[(int)(Rate*length)];
        double phase=0,mod=0,low=0,high=0;
        var grain=new Random(release?132:321);
        for(int i=0;i<data.Length;i++)
        {
            double t=i/(double)data.Length;
            double x=release?1-t:t;
            double env=Math.Sin(Math.PI*Math.Sqrt(t))*(release?1-t*t:.9);
            double n=grain.NextDouble()*2-1;
            high+=(n-high)*(.5-.28*x);
            low+=(n-low)*(.26-.24*x);
            phase+=Math.Tau*(285+285*x*x)/Rate;
            mod+=Math.Tau*(1190+862*x)/Rate;
            double ripples=Math.Sin(phase)+.53*Math.Sin(phase*1.013)+.4*Math.Sin(mod+2.7*Math.Sin(phase*.14));
            data[i]=(short)(env*((high-low)*(6040+2180*Math.Cos(phase*.063))+
                ripples*1510+Math.Sin(phase*.48)*1430));
        }
        return Layers(length,data,.92,new Layer(Sample.Field,release?.28:.16,release?1.25:.85,.087),
            new Layer(Sample.Ions,.21,release?1.77:1.41,.2,release?.019:.11));
    }
    // A soft key travel, a delayed latch for accepted commands, and a
    // different low rubber stop on refusal. Kept well below gunfire.
    private static short[] ConsoleSwitch(Sound kind)
    {
        bool stopped=kind==Sound.Locked,accepted=kind==Sound.Order;
        var pcm=new short[(int)(Rate*(stopped?.186:accepted?.149:.082))];
        var random=new Random(1381);
        double prev=0,lo=0;
        for(int i=0;i<pcm.Length;i++)
        {
            double t=i/(double)Rate;
            double n=random.NextDouble()*2-1;
            lo+=.31*(n-lo);
            double edge=n-prev;prev=n;
            double Tick(double sec,double hz,double decay)
            {
                if(sec<=0)return 0;
                double phase=Math.Tau*hz*sec;
                double attack=Math.Min(1,sec*1450);
                return attack*Math.Exp(-decay*sec)*(.55*Math.Sin(phase)+.25*Math.Sin(phase*1.83)+
                    (.24*edge+lo)*Math.Exp(-95*sec));
            }
            double body=Tick(t,stopped?207:accepted?535:638,stopped?58:91);
            double tip=stopped?Tick(t-.061,134,49):accepted?Tick(t-.037,1160,52):Tick(t-.013,985,136)*.32;
            pcm[i]=(short)((body+.78*tip)*(accepted?5850:stopped?5490:3080));
        }
        return pcm;
    }

    // A close beacon on the ground, separate from the descending jets.
    private static short[] PodSignal()
    {
        var pcm=new short[(int)(Rate*1.22)];
        foreach(double start in new[]{.0,.48,.84,1.08})
        {
            for(int i=0;i<Rate*.131;i++)
            {
                double t=i/(double)Rate;
                double level=Math.Min(1,t*150)*Math.Min(1,(.131-t)*25)*Math.Exp(-7*t);
                double phase=Math.Tau*t*(860-970*t);
                pcm[(int)(start*Rate)+i]=(short)(8800*level*(Math.Sin(phase)+.27*Math.Sin(1.51*phase)));
            }
        }
        return pcm;
    }

    // Two radio squelches, each with a rising alarm.
    private static short[] AirWarning()
    {
        var pcm=new short[(int)(Rate*.57)];
        var rng=new Random(701);
        for(int i=0;i<pcm.Length;i++)
        {
            double t=i/(double)Rate;
            if(t>=.294)t-=.294;
            double u=Math.Min(1,t/.207);
            double a=Math.Tau*t*(408+194*u);
            double env=Math.Min(1,t*150)*Math.Min(1,(1-u)*7);
            double hiss=.25*(rng.NextDouble()-.5)*Math.Exp(-19*t);
            pcm[i]=(short)(6150*env*(Math.Sin(a)+.31*Math.Sin(1.98*a)+hiss));
        }
        return pcm;
    }
    // Air pressure peaks at t = 0.89 s. The first impact takes over.
    private static short[] AirRush()
    {
        var pcm=new short[(int)(Rate*1.13)];
        var rng=new Random(615);
        double phase=0,wind=0,low=0;
        for(int i=0;i<pcm.Length;i++)
        {
            double t=i/(double)Rate,u=Math.Min(1,t/.89);
            phase+=Math.Tau*(1450-1190*u*u+8*Math.Cos(t*85))/Rate;
            wind+=.27*(2*rng.NextDouble()-1-wind);
            low+=.032*(wind-low);
            double env=Math.Pow(u,.84)*Math.Exp(-12*Math.Max(0,t-.89));
            double whistle=(Math.Sin(phase)+.35*Math.Sin(phase*1.065))*(1-u*.77);
            pcm[i]=(short)(17500*Math.Tanh(env*(wind*.77+low*3.25+whistle*.44)));
        }
        return pcm;
    }

    private static short[] MedicSignal(Sound kind)
    {
        bool care=kind==Sound.HelpCare,reply=kind==Sound.HelpReply;
        var pcm=new short[(int)(Rate*(care?.48:reply?.32:.21))];
        var random=new Random(145);
        double noise=0;
        for(int i=0;i<pcm.Length;i++)
        {
            double t=i/(double)Rate;
            bool second=reply&&t>.135;
            double phase=second?t-.135:t;
            double length=care?.48:reply&&!second?.11:reply?.17:.21;
            double u=Math.Min(1,phase/length);
            double env=Math.Sin(Math.PI*Math.Sqrt(u));
            double hz=care?455:second?1020:reply?805:1190;
            double a=Math.Tau*phase*(hz+(care?90:reply?12:-210)*u);
            noise+=.46*(random.NextDouble()*2-1-noise);
            pcm[i]=(short)((care?3650:7500)*env*(Math.Sin(a)+.21*Math.Sin(1.997*a)+noise*(care?.75:.11)));
        }
        return pcm;
    }
}
