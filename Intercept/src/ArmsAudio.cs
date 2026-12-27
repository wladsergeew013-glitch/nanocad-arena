namespace CadDustLab;

public sealed partial class GameAudio
{
    // One deterministic, non-musical recording per role. Build on the mixer
    // worker alongside the footstep bank, never allocate samples per trigger.
    private enum Tone { Barrel, Hush, Buck, Gear, Rifle, Precision, Rotor, Flux, Beam, Crack,
        Spray, Jet, Swipe, MotorStart, Launch, Explosion, Click }
    private readonly record struct VoicePrint(Tone Mode,double Length,double Start,double End,
        double Sharpness,double Body,double Delay,int Volume);
    private static VoicePrint Timbre(Sound cue)=>cue switch
    {
        Sound.Lark=>new(Tone.Barrel,.215,274,92,.68,.44,.038,12000),
        Sound.Mica=>new(Tone.Hush,.185,350,137,.32,.61,.062,9400),
        Sound.Anvil=>new(Tone.Barrel,.402,188,51,.93,.89,.086,14800),
        Sound.Arc16=>new(Tone.Crack,.19,1664,510,.7,.52,.034,10100),
        Sound.Ram=>new(Tone.Buck,.723,147,44,.86,.96,.315,15600),
        Sound.Gate=>new(Tone.Buck,.397,205,64,.79,.78,.092,12600),
        Sound.Swift=>new(Tone.Gear,.143,362,97,.69,.38,.034,10000),
        Sound.Swift25=>new(Tone.Gear,.181,245,65,.56,.67,.049,11200),
        Sound.Wren=>new(Tone.Hush,.146,469,178,.28,.36,.031,7600),
        Sound.Vesper=>new(Tone.Gear,.128,417,152,.61,.31,.024,8550),
        Sound.Strut=>new(Tone.Rifle,.222,326,77,.73,.65,.055,11700),
        Sound.Ember=>new(Tone.Rifle,.273,224,61,.96,.84,.061,12600),
        Sound.Delta=>new(Tone.Hush,.196,316,72,.43,.48,.042,10200),
        Sound.Ilos=>new(Tone.Rifle,.21,393,111,.54,.49,.032,11500),
        Sound.Kite=>new(Tone.Rifle,.278,223,56,.79,.84,.069,13200),
        Sound.Span=>new(Tone.Precision,.727,304,76,.84,.64,.232,14000),
        Sound.SpanHeavy=>new(Tone.Precision,1.04,149,43,.98,.93,.371,15800),
        Sound.Orion=>new(Tone.Precision,.81,251,48,.67,.78,.269,14200),
        Sound.Weld=>new(Tone.Rifle,.262,189,49,.89,.85,.047,11300),
        Sound.Cyclone=>new(Tone.Rotor,.19,176,58,.69,.69,.023,8450),
        Sound.Comet=>new(Tone.Flux,.699,616,61,.58,.9,.122,14600),
        Sound.Moss=>new(Tone.Spray,.38,581,134,.8,.55,.084,13400),
        Sound.Phase=>new(Tone.Beam,.61,1990,260,.27,.87,.116,11300),
        Sound.Blade=>new(Tone.Swipe,.23,85,365,.57,.23,.041,10300),

        Sound.Flux=>new(Tone.Beam,.157,1474,367,.33,.41,.031,9800),
        Sound.VeilRay=>new(Tone.Beam,.139,1070,590,.15,.28,.041,7100),
        Sound.Ion=>new(Tone.Flux,.358,904,105,.72,.82,.063,12800),
        Sound.Nimbus=>new(Tone.Crack,.168,1980,620,.7,.43,.051,9300),
        Sound.Iris=>new(Tone.Crack,.454,1220,119,.91,.93,.022,14300),
        Sound.Fan=>new(Tone.Crack,.268,1845,273,.82,.73,.061,11300),
        Sound.Spark=>new(Tone.Beam,.118,1966,741,.27,.38,.026,7800),
        Sound.Chord=>new(Tone.Flux,.173,918,258,.58,.61,.042,9300),
        Sound.Lumen=>new(Tone.Beam,.124,1351,611,.13,.31,.016,7100),
        Sound.Wisp=>new(Tone.Crack,.11,2303,910,.56,.32,.029,7600),
        Sound.Trace=>new(Tone.Beam,.205,1644,294,.27,.57,.061,9500),
        Sound.Split=>new(Tone.Crack,.218,1099,133,.78,.74,.032,10700),
        Sound.Vector=>new(Tone.Beam,.196,1891,206,.46,.39,.02,9100),
        Sound.Lens=>new(Tone.Beam,.245,958,356,.21,.53,.053,9800),
        Sound.Helios=>new(Tone.Flux,.27,857,111,.42,.71,.097,11500),
        Sound.Glint=>new(Tone.Beam,.53,2671,241,.33,.66,.109,12400),
        Sound.Zenith=>new(Tone.Beam,.91,2357,76,.67,.95,.212,14000),
        Sound.Pulsar=>new(Tone.Crack,.64,1951,146,.66,.86,.125,13300),
        Sound.Lattice=>new(Tone.Crack,.173,1424,361,.72,.49,.024,8900),
        Sound.Corona=>new(Tone.Beam,.109,1113,288,.41,.65,.019,7800),
        Sound.Nova=>new(Tone.Flux,.793,1264,92,.73,.99,.156,13900),
        Sound.Flare=>new(Tone.Jet,.29,303,79,.66,.47,.029,9800),
        Sound.Lysis=>new(Tone.Spray,.435,1146,152,.73,.62,.045,12600),
        Sound.NullRay=>new(Tone.Beam,.742,2786,98,.32,.91,.178,13300),
        Sound.Shard=>new(Tone.Swipe,.244,1164,191,.44,.73,.037,12100),
        Sound.Lance=>new(Tone.Swipe,.337,2114,337,.62,.69,.024,12500),
        Sound.Cleaver=>new(Tone.Swipe,.486,814,73,.93,.94,.096,13600),

        Sound.Optic=>new(Tone.Click,.21,1226,774,.6,.35,.13,9700),
        Sound.Acquired=>new(Tone.Click,.141,1490,2094,.11,.73,.069,9950),
        Sound.ServoLoad=>new(Tone.Click,.38,491,1008,.27,.65,.244,10800),
        Sound.Whine=>new(Tone.MotorStart,.37,106,524,.16,.58,.067,8600),
        Sound.Salvo=>new(Tone.Launch,.71,290,56,.93,.97,.073,15300),
        Sound.Triad=>new(Tone.Launch,.83,1071,132,.72,.95,.083,13400),
        Sound.Ignition=>new(Tone.Launch,.873,443,70,.85,.87,.158,14100),
        Sound.Rift=>new(Tone.Launch,.848,1330,123,.73,.91,.117,13500),
        Sound.Detonate=>new(Tone.Explosion,1.254,178,38,.96,.93,.146,15000),
        _=>throw new ArgumentOutOfRangeException(nameof(cue))
    };
    private static short[] ArmamentClip(Sound kind)
    {
        var p=Timbre(kind);
        var random=new Random(9232+17*(int)kind);
        var data=new short[(int)Math.Round(p.Length*Rate)];
        double slow=0,mid=0,air=0,bass=0;
        static double Pulse(double at,double decay)=>at<0?0:Math.Min(1,at*3300)*Math.Exp(-decay*at);
        double resonant=0;
        for(int i=0;i<data.Length;i++)
        {
            double t=i/(double)Rate,u=t/p.Length;
            double n=random.NextDouble()*2-1;
            slow+=.048*(n-slow);mid+=.26*(n-mid);air+=.73*(n-air);bass+=.019*(slow-bass);
            double thud=(slow-bass)*6,crack=(air-mid)*1.62,body=(mid-slow)*2.1;
            double phase=Math.Tau*(p.End*t+(p.Start-p.End)*p.Length/6*(1-Math.Exp(-6*u)));
            double tone=Math.Sin(phase),edge=Pulse(t,170)*crack;
            double a=Pulse(t,5.6/p.Length),b=Pulse(t,11/p.Length),c=Pulse(t-p.Delay,83);
            double hard=p.Sharpness,power=p.Body;
            double v;
            switch(p.Mode)
            {
                case Tone.Barrel:
                case Tone.Hush:
                case Tone.Buck:
                case Tone.Rifle:
                case Tone.Precision:
                case Tone.Gear:
                case Tone.Rotor:
                    double kick=(tone*.72+thud*.47+body*.32)*a*power;
                    double bolt=(body*.52+crack*.27+Math.Sin(2880*t)*.21)*c;
                    double bang=(edge+body*b*.68+crack*a*.24)*hard;
                    v=kick+bolt+bang;
                    if(p.Mode==Tone.Hush)v=.77*kick+.86*bolt+bang*.56-.39*b*Math.Cos(phase*1.14);
                    if(p.Mode==Tone.Gear)v+=Math.Sin(phase*3.01)*b*.24+body*Pulse(t-.014,85)*.31;
                    if(p.Mode==Tone.Rotor)v+=Math.Sin(2400*t+Math.Sin(747*t))*a*.21+thud*Pulse(t-.01,30)*.42;
                    if(p.Mode==Tone.Buck)
                    {
                        v+=.48*(body+thud)*Pulse(t-.011,25)+.38*crack*Pulse(t-.024,41);
                        if(kind==Sound.Ram)v+=(.56*body+.32*crack)*Pulse(t-.489,51)+
                            (mid+.17*Math.Sin(3570*t))*Math.Exp(-Math.Pow((t-.434)*20,2));
                    }
                    if(p.Mode==Tone.Precision)
                        v+=.32*thud*Pulse(t-.055,8)+(.38*body+.35*edge)*Pulse(t-.132,23)
                            +(.46*crack+.29*Math.Sin(5460*t))*Pulse(t-p.Delay-.159,49);
                    break;
                case Tone.Flux:
                case Tone.Beam:
                case Tone.Crack:
                    double arc=Pulse(t-p.Delay,11/p.Length);
                    double warp=Math.Sin(phase+Math.Sin(phase*1.981)*(.22+.6*power));
                    v=(.55*warp+.23*Math.Sin(phase*.487)+hard*body*.39)*a+edge*hard*.64
                        +(.42*thud+.35*Math.Sin(phase*.179))*b*power;
                    if(p.Mode==Tone.Flux)v+=.73*power*a*Math.Sin(phase*.24)+.36*(mid+tone)*arc;
                    if(p.Mode==Tone.Crack)v+=(crack*.68+Math.Sin(phase*1.25)*.37)*arc+.35*body*b;
                    if(p.Mode==Tone.Beam)v+=.21*Math.Sin(phase*1.069)*a+Math.Sin(phase*.731)*.25*arc;
                if(kind==Sound.Glint)
                {
                    // A very narrow, bright discharge with a short glass tail.
                    v=v*.34+(.52*crack+.34*Math.Sin(t*18200)+.27*Math.Sin(t*22743))*Pulse(t,37)
                        +.46*Math.Sin(t*11233+1.3*Math.Sin(t*945))*Pulse(t-.024,15);
                }
                else if(kind==Sound.Zenith)
                {
                    // The slow bank discharges once and rings in the bass.
                    v=v*.3+(.74*thud+body*.3)*Pulse(t,9)
                        +.67*Math.Sin(t*333+18*(1-Math.Exp(-44*t)))*Pulse(t,6)
                        +.21*Math.Sin(t*2473+2.6*Math.Sin(t*521))*Pulse(t-.045,8);
                }
                else if(kind==Sound.Pulsar)
                {
                    // Three brief pulses. These are one shot and one voice.
                    v*=.26;
                    for(int j=0;j<3;j++)
                    {
                        double at=t-j*.079;
                        if(at>=0)v+=(.62*Math.Sin(at*(6100+1370*j)+16*(1-Math.Exp(-140*at)))+.39*body+.32*thud)
                            *Pulse(at,47-j*6)*(1-j*.12);
                    }
                }
                    break;
                case Tone.Swipe:
                    double pass=Math.Pow(Math.Sin(Math.PI*u),1.52);
                    v=(.48*body+.36*thud+crack*hard*.48)*pass+.31*crack*c;
                    if(kind==Sound.Blade)
                    {
                        // Pulse of air across the edge, with the point of
                        // maximum speed just ahead of physical contact.
                        double rush=Math.Exp(-Math.Pow((u-.444)/.235,2));
                        v=(thud*.37+body*.295+crack*.052)*rush+
                            (.44*slow+.038*crack)*pass+.065*body*c;
                    }
                    else v+=power*pass*(.65*tone+.27*Math.Sin(phase*.51))+
                           .32*Math.Sin(phase*1.98)*Pulse(t-p.Length*.46,19);
                    break;
                case Tone.Spray:
                    double foam=.49+.46*Math.Cos(Math.Tau*(26+26*u)*t);
                    v=(body*.52+crack*.27+Math.Sin(phase+2*mid)*.54)*Pulse(t,7)*(foam+.2)
                        +(mid+thud*.59)*c+tone*a*.42;
                    break;
                case Tone.Jet:
                    v=(slow*1.24+body*.3+tone*.24+thud*.18)*Math.Sin(Math.PI*u);
                    break;
                case Tone.MotorStart:
                    v=Math.Sin(Math.PI*u)*(.57*Math.Sin(Math.Tau*t*(p.Start+(p.End-p.Start)*u*.5))+
                        .4*mid+.25*Math.Sin(phase*3.1))+(crack*.46+.41*thud)*c;
                    break;
                case Tone.Click:
                    v=.46*(Math.Sin(phase)+hard*crack)*Pulse(t,39)+
                        (.48*Math.Sin(phase*1.37)+hard*mid)*Pulse(t-p.Delay,45);
                    if(kind==Sound.ServoLoad)v+=.23*Math.Sin(Math.PI*u)*tone+.15*mid;
                    break;
                case Tone.Launch:
                    v=power*(.81*thud+.52*body+.41*tone)*a+hard*edge+
                        (.42*crack+.18*thud+.41*mid)*Math.Pow(Math.Sin(Math.PI*u),.91)*.68;
                    if(kind is Sound.Rift or Sound.Triad)v+=Math.Sin(phase*.81)*.69*Pulse(t-.037,6);
                    break;
                default:
                    v=.96*edge+.71*(tone+thud+body)*b+(.68*thud+.42*body)*Pulse(t-.045,5.6)
                        +(.25*crack+.52*thud)*Pulse(t-p.Delay,14)+.46*bass*Pulse(t-.23,3);
                    for(int j=0;j<5;j++)
                        v+=(.34*crack+.31*Math.Sin(t*(4800+j*781)))*Pulse(t-.119-j*(.107+.012*j),36);
                    break;
            }
            // One short reflection and a soft limiter keep sustained volleys in range.
            int echo=i-(int)(Rate*(.017+.011*hard));
            if(echo>=0)resonant+=.42*(data[echo]/(double)p.Volume-resonant);
            double gate=Math.Min(1,t*1770)*Math.Min(1,(p.Length-t)*70);
            data[i]=(short)(p.Volume*gate*Math.Tanh((v+resonant*.21)*1.23));
        }
        return data;
    }
}
