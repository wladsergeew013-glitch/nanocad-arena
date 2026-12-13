namespace CadDustLab;

// Distance controls cadence. A blocked bot, a camera turn and a teleport
// must never sound like continuous movement.
public sealed partial class Combat
{
    internal event Action<GameAudio.Voice>? Stepped;

    private void StepSound(V from,V at,int id,bool east,double phase,double dt,bool soft,bool landing=false,bool veiled=false)
    {
        if(Stepped==null||!SoundOn||planning||Dead||Driving||landingPlayer||!CanFight||dt<=0)return;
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
        var delta=source-lastEye;
        bool metal=Demolition&&source.Z>15;
        bool mech=!Demolition&&east;
        var kind=landing?Sound.Land:mech?Sound.ServoA:scene.Arena.Snow?Sound.CrunchA:
            metal?Sound.GrateA:Sound.BootA;
        if((beat&1)!=0&&!landing)kind++;
        double gain=veiled?.14:landing?1.06:soft?.18:Math.Clamp(speed/207,.38,1.08);
        if(self)
        {
            Stepped(new(kind,(float)(gain*.36),0,1));
            return;
        }
        double away=delta.Length;
        double range=soft?310:Demolition?1180:900;
        if(away>=range)return;
        var right=new V(Math.Cos(lastYaw),-Math.Sin(lastYaw),0);
        var facing=new V(-right.Y,right.X,0);
        double pan=Math.Clamp(delta.Dot(right)/Math.Max(58,away),-.97,.97);
        bool friend=east==(PlayerTeam==Team.CT);
        gain*=(friend?.36:1.04)*Math.Pow(1-away/range,1.55);
        if(gain<.014)return;
        // A single short trace per audible contact. The bridge floor and
        // closed walls attenuate high frequencies as well as loudness.
        bool blocked=scene.Trace(lastEye,at-new V(0,0,29))<.998;
        double filter=1;
        if(blocked)
        {
            bool overhead=at.Z-lastEye.Z>88;
            gain*=overhead?.59:.32;
            filter=overhead?.23:.12;
        }
        if(delta.Dot(facing)<0)filter*=.63;
        if(gain>=.012)Stepped(new(kind,(float)gain,(float)pan,(float)filter));
    }
}

public sealed partial class GameAudio
{
    internal readonly record struct Voice(Sound Kind,float Gain=1,float Pan=0,float Filter=1);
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
        private readonly float left,right,filter;
        private readonly int lagL,lagR;
        internal readonly Sound Kind;
        internal float Gain;
        private float loL,loR;
        private int index;
        internal Channel(Voice voice,short[] pcm)
        {
            data=pcm;Kind=voice.Kind;
            float pan=Math.Clamp(voice.Pan,-1,1);
            left=voice.Gain*MathF.Sqrt(1-Math.Max(0,pan));
            right=voice.Gain*MathF.Sqrt(1+Math.Min(0,pan));
            lagL=(int)(Math.Max(0,pan)*12);lagR=(int)(Math.Max(0,-pan)*12);
            filter=voice.Filter;
        }
        internal bool Sample(ref float l,ref float r)
        {
            var a=index-lagL;var b=index-lagR;
            loL+=filter*((uint)a<data.Length?data[a]-loL:-loL);
            loR+=filter*((uint)b<data.Length?data[b]-loR:-loR);
            l+=loL*left*Gain;r+=loR*right*Gain;
            return ++index<data.Length+Math.Max(lagL,lagR);
        }
    }
    private static void RenderBlock(List<Channel> voices,short[] output,bool stereo,MixLevels? levels=null)
    {
        foreach(var c in voices)c.Gain=(levels??MixLevels.Default).Gain(c.Kind);
        for(int j=0;j<output.Length;)
        {
            float l=0,r=0;
            for(int i=voices.Count-1;i>=0;i--)
                if(!voices[i].Sample(ref l,ref r))voices.RemoveAt(i);
            output[j++]=(short)Math.Clamp(stereo?l:(l+r)*.5f,-30000,30000);
            if(stereo)output[j++]=(short)Math.Clamp(r,-30000,30000);
        }
    }
}