namespace CadDustLab;

// Distance controls cadence. A blocked bot, a camera turn and a teleport
// must never sound like continuous movement.
public sealed partial class Combat
{
    internal event Action<GameAudio.Voice>? Stepped;

    private void StepSound(V from,V at,int id,bool east,double phase,double dt,bool soft,bool landing=false,bool veiled=false,CombatSnapshot? listener=null,int suitIndex=1,Bot? walker=null)
    {
        if(Stepped==null||!SoundOn||planning||dt<=0)return;
        if(listener==null?(Dead&&FieldCamera==null)||Driving||landingPlayer||!CanFight:listener.Dead||listener.Freeze>0)return;
        double dx=at.X-from.X,dy=at.Y-from.Y;
        double distance=Math.Sqrt(dx*dx+dy*dy);
        double speed=distance/dt;
        if(!landing&&(speed<19||speed>620))return;
        double stride=soft?42:56;
        double start=phase+(id*.381966%1)*stride;
        int beat=(int)Math.Floor((start+distance)/stride);
        if(!landing&&(int)Math.Floor(start/stride)==beat)return;
        bool self=id==0;
        var source=at-new V(0,0,self&&soft?23:56);
        V head=listener?.PlayerEye??HearingEye;
        double yaw=listener?.PlayerYaw??HearingYaw;
        var delta=source-head;
        bool metal=Demolition&&source.Z>15;
        bool mech=!Demolition&&east;
        var kind=landing?Sound.Land:mech?Sound.ServoA:scene.Arena.Snow?Sound.CrunchA:
            metal?Sound.GrateA:Sound.BootA;
        if(!Demolition&&walker!=null)suitIndex=(int)BotArmor(walker);
        bool heavy=!Demolition&&suitIndex==(int)Plating.Heavy;
        if(heavy)kind=landing?mech?Sound.ServoStep:Sound.LoadStep:
            mech?Sound.StrideA:scene.Arena.Snow?Sound.DriftA:Sound.TreadA;
        if((beat&1)!=0&&!landing)kind++;
        double gain=veiled?.14:landing?1.06:soft?.18:Math.Clamp(speed/207,.38,1.08);
        if(heavy&&!veiled&&!soft)gain=Math.Min(1.11,gain*1.27+.16);
        // Keep the cadence tied to travelled distance. Vary timbre without
        // consuming the simulation random stream or retuning other emitters.
        float pitch=(float)(1+.037*Math.Sin(beat*4.5+id*13.7)+
            (heavy?-.038:!Demolition&&suitIndex==0?.046:0));
        if(self)
        {
            Stepped(new(kind,(float)(gain*.36),0,1,Speed:pitch));
            return;
        }
        double away=delta.Length;
        double range=veiled?155:soft?310:Demolition?1180:heavy?1010:900;
        if(away>=range)return;
        var right=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        var facing=new V(-right.Y,right.X,0);
        double pan=Math.Clamp(delta.Dot(right)/Math.Max(58,away),-.97,.97);
        bool friend=east==((listener?.PlayerTeam??PlayerTeam)==Team.CT);
        gain*=(friend?.36:1.04)*Math.Pow(1-away/range,1.55);
        if(gain<.014)return;
        // A single short trace per audible contact. The bridge floor and
        // closed walls attenuate high frequencies as well as loudness.
        bool blocked=scene.Trace(head,at-new V(0,0,29))<.998;
        double filter=1;
        if(blocked)
        {
            bool overhead=at.Z-head.Z>88;
            gain*=overhead?.59:.32;
            filter=overhead?.23:.12;
        }
        if(delta.Dot(facing)<0)filter*=.63;
        if(gain>=.012)Stepped(new(kind,(float)gain,(float)pan,(float)filter,Speed:pitch));
    }
}

public sealed partial class GameAudio
{
    internal readonly record struct Voice(Sound Kind,float Gain=1,float Pan=0,float Filter=1,
        bool World=false,int Delay=0,float Speed=1,int Emitter=0);
    internal static bool Footfall(Sound kind)=>kind is >=Sound.BootA and <=Sound.Land or >=Sound.TreadA and <=Sound.ServoStep;
    // Each surface has alternating heel and toe transients. The steel
    // gallery rings after the contact. Snow gets a softer, longer crunch.
    private static short[] FootClip(Sound kind)
    {
        bool iron=kind is Sound.GrateA or Sound.GrateB;
        bool servo=kind is Sound.ServoA or Sound.ServoB;
        bool snow=kind is Sound.CrunchA or Sound.CrunchB;
        bool land=kind==Sound.Land;
        bool alternate=kind is Sound.GrateB or Sound.BootB or Sound.ServoB or Sound.CrunchB;
        var seed=new Random(802+(int)kind);
        var pcm=new short[(int)(Rate*(iron?.36:land?.31:.24))];
        double low=0,mid=0,grit=0,offset=alternate?.062:.047;
        double sole=0,rough=0,particle=0;
        var grain=new Random(867+(int)kind);
        for(int i=0;i<pcm.Length;i++)
        {
            double t=i/(double)Rate,raw=seed.NextDouble()*2-1;
            low+=(raw-low)*.042;mid+=(raw-mid)*.38;
            grit+=(seed.NextDouble()-grit)*.032;
            double heel=Math.Min(1,t*640)*Math.Exp(-t*(land?24:38));
            double toe=Math.Clamp((t-offset)*620,0,1)*Math.Exp(-Math.Max(0,t-offset)*33);
            double thud=Math.Sin(Math.Tau*(t*(alternate?103:119)-t*t*190));
            // A boot rolls onto its sole, then scrapes the surface during push-off.
            double press=Math.Min(1,t*185)*Math.Exp(-t*18);
            double rub=Math.Exp(-Math.Abs(t-(alternate?.116:.096))*31);
            double swish=Math.Min(1,t*90)*(press*.52+rub*.8);
            if(grain.NextDouble()<.008)particle=grain.NextDouble()*2-1;
            particle*=.982;
            sole+=(raw-sole)*.14;rough+=(raw-rough)*.74;
            double v=heel*(thud*.29+low*1.55)+(heel+toe*.92)*(mid-low)*.43;
            v+=press*(low*1.53+sole*.26)+swish*(rough-sole)*(.16+.48*Math.Abs(particle));
            v+=swish*particle*(iron?.08:.18);
            if(iron)
            {
                double clang=Math.Tau*t*(alternate?614:689);
                v+=Math.Min(1,t*760)*Math.Exp(-t*14)*(.105*Math.Sin(clang)+.086*Math.Sin(clang*1.592)+.059*Math.Sin(clang*2.634));
                v+=press*(.22*Math.Sin(clang*.253)+.14*Math.Sin(clang*.425))+toe*(raw-mid)*.37;
            }
            if(snow)v=v*.63+(mid+raw*.38)*Math.Exp(-Math.Abs(t-.072)*23)*grit;
            if(servo)v+=toe*(.21*Math.Sin(Math.Tau*t*(830-1130*t))+.23*raw);
            if(land)v+=toe*(low*1.9+mid*.28);
            pcm[i]=(short)Math.Clamp(v*(land?14900:12200),-28400,28400);
        }
        return pcm;
    }
    private sealed class Channel
    {
        private readonly short[] data;
        private float left,right,filter;
        private int lagL,lagR;
        private int step,targetStep;
        private readonly bool engine;
        private int ramp;
        private readonly int emitter;
        private readonly bool continuous,environment;
        private int sustain;
        private float envelope=1;
        internal readonly bool World;
        private float weight;
        internal float Priority=>weight*(continuous?Math.Max(.35f,envelope):Math.Clamp(1-index/(float)(data.Length*256),.03f,1));
        internal readonly Sound Kind;
        internal float Gain;
        private float loL,loR;
        private int index;
        internal Channel(Voice voice,short[] pcm)
        {
            data=pcm;Kind=voice.Kind;
            World=voice.World;
            emitter=voice.Emitter;
            engine=IsEngine(Kind);
            environment=IsAmbience(Kind);
            continuous=engine||environment||Kind is Sound.Torch or Sound.Flare;
            if(engine||environment)envelope=0;
            index=-256*Math.Clamp(voice.Delay,0,Rate/4);
            Tune(voice);
        }
        internal bool Renew(Voice voice)
        {
            if(Kind!=voice.Kind||World!=voice.World||emitter!=voice.Emitter)return false;
            Tune(voice);
            return true;
        }
        private void Tune(Voice voice)
        {
            float pan=Math.Clamp(voice.Pan,-1,1);
            // Keep headroom for quiet map details in the source clip.
            float gain=environment?voice.Gain*.5f:voice.Gain;
            left=gain*MathF.Sqrt(1-Math.Max(0,pan));
            right=gain*MathF.Sqrt(1+Math.Min(0,pan));
            lagL=(int)(Math.Max(0,pan)*12);lagR=(int)(Math.Max(0,-pan)*12);
            filter=Math.Clamp(voice.Filter,.025f,1);
            targetStep=(int)Math.Round(256*Math.Clamp(voice.Speed,.75f,1.25f));
            if(!engine||step==0)step=targetStep;
            sustain=environment?Rate*53/100:engine?Rate*28/100:World?Rate*26/100:Rate*19/100;
            weight=voice.Gain*(Kind is Sound.AirAlert or Sound.HelpReply or Sound.Approach?2.45f:Kind==Sound.Flyby?1.64f:
                Footfall(Kind)?1.8f:
                environment?.14f:World?1:2.1f);
        }
        internal bool Sample(ref float l,ref float r)
        {
            if(continuous&&index>=0)
            {
                if(index>=data.Length*256)index-=(data.Length-(engine||environment?0:JetLoop))*256;
                if(engine&&step!=targetStep&&--ramp<=0)
                {step+=Math.Sign(targetStep-step);ramp=24;}
                if(--sustain<0)
                {
                    envelope-=1f/(Rate*(environment?.24f:.12f));
                    if(envelope<=0)return false;
                }
                else if(envelope<1)envelope=Math.Min(1,envelope+.001f);
            }
            int k=index>>8;
            float fraction=(index&255)*(1/256f);
            float At(int i)
            {
                if((uint)i>=(uint)data.Length)return 0;
                int value=data[i];
                return fraction==0||i+1==data.Length?value:value+fraction*(data[i+1]-value);
            }
            loL+=filter*(At(k-lagL)-loL);
            // Decorrelate only the ambience. Keep a shared centre so
            // mono downmixing never erases a cue or an entire sound.
            float ear=At(k-lagR);
            if(environment&&k>=0)ear=ear*.39f+At((k+Rate*3/7)%data.Length)*.74f;
            loR+=filter*(ear-loR);
            float scale=Gain*envelope;
            l+=loL*left*scale;r+=loR*right*scale;
            index+=step;
            return continuous||k<data.Length+Math.Max(lagL,lagR);
        }
    }
    private const int Channels=24;
    private static void Admit(List<Channel> voices,Voice signal,short[][] clips,MixLevels levels)
    {
        if(signal.Gain<=0||(signal.World?levels.Gain(3):levels.Gain(signal.Kind))<=0)return;
        if(IsEngine(signal.Kind)||IsAmbience(signal.Kind)||signal.Kind is Sound.Torch or Sound.Flare)
            foreach(var active in voices)if(active.Renew(signal))return;
        var next=new Channel(signal,clips[(int)signal.Kind]);
        if(voices.Count<Channels){voices.Add(next);return;}
        int replace=0;
        for(int i=1;i<voices.Count;i++)
            if(voices[i].Priority<voices[replace].Priority)replace=i;
        if(next.Priority>voices[replace].Priority)voices[replace]=next;
    }
    private static short Limit(float value)
    {
        const float knee=19800,headroom=11200;
        float over=Math.Abs(value)-knee;
        return over<=0?(short)value:(short)MathF.CopySign(knee+headroom*over/(headroom+over),value);
    }
    private static void RenderBlock(List<Channel> voices,short[] output,bool stereo,MixLevels? levels=null)
    {
        var mix=levels??MixLevels.Default;
        foreach(var c in voices)c.Gain=c.World?mix.Gain(3):mix.Gain(c.Kind);
        for(int j=0;j<output.Length;)
        {
            float l=0,r=0;
            for(int i=voices.Count-1;i>=0;i--)
                if(!voices[i].Sample(ref l,ref r))voices.RemoveAt(i);
            output[j++]=Limit(stereo?l:(l+r)*.5f);
            if(stereo)output[j++]=Limit(r);
        }
    }
}