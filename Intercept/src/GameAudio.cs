using System.Runtime.InteropServices;
namespace CadDustLab;

// Short synthesized mono clips. No mixer work or disk reads on the render thread.
public sealed partial class GameAudio : IDisposable
{
    const int Rate=22050;
    public static short[] Clip(Sound sound)
    {
        if(sound is Sound.Order or Sound.Panel or Sound.Locked)return ConsoleSwitch(sound);
        if(IsEngine(sound))return EngineClip(sound);
        if(sound>Sound.Shard)return FieldClip(sound);
        var dry=sound>Sound.Land?ArmamentClip(sound):sound>=Sound.BootA?FootClip(sound):BasicClip(sound);
        return Colour(sound,dry);
    }
    private static short[] BasicClip(Sound sound)
    {
        var random=new Random(51+(int)sound);
        var (hz,duration,noise,slide)=sound switch
        {
            Sound.Distant=>(136,.48,.56,-64),Sound.Cannon=>(87,.67,.67,-51),
            Sound.Beam=>(1550,.45,.12,-990),Sound.Torch=>(115,.28,.94,-28),Sound.Fizz=>(640,.45,.75,-490),
            Sound.Ice=>(103,2.18,.92,9),Sound.Furnace=>(64,2.18,.66,-5),
            Sound.Shot=>(170,.22,.71,-120), Sound.Sidearm=>(290,.16,.69,-190),
            Sound.Heavy=>(111,.39,.61,-66), Sound.Remote=>(215,.18,.65,-134),
            Sound.Hit=>(1380,.091,.18,-820),Sound.Down=>(650,.26,.08,870),
            Sound.Hurt=>(158,.32,.38,-108),Sound.Reload=>(860,.33,.61,200),
            Sound.Buy=>(690,.17,.04,460), Sound.Zone=>(440,.44,.03,230),
            Sound.Win=>(520,.7,.01,550),Sound.End=>(300,.66,.01,-145),
            Sound.Warp=>(150,.76,.10,1170),Sound.Shift=>(875,.44,.17,-638),Sound.Arc=>(940,.34,.16,-892),
            Sound.Throw=>(600,.24,.46,-344),Sound.Pulse=>(108,.58,.68,-77),
            Sound.Drop=>(622,.68,.39,-498),
            Sound.Brake=>(218,.24,.31,-150),
            _=>(825,.16,.03,140)
        };
        var samples=new short[(int)(duration*Rate)];
        double filtered=0;
        for(int i=0;i<samples.Length;i++)
        {
            double t=i/(double)Rate,u=t/duration;
            double phase=Math.Tau*t*(hz+slide*u*.5);
            double raw=random.NextDouble()*2-1;
            filtered=filtered*.79+raw*.21;
            double env=Math.Min(1,t*1200)*Math.Exp(-5*u)*(1-u);
            if(sound==Sound.Reload&&u>.58)env=.72*Math.Exp(-18*(u-.58))*(1-u)*2;
            double tone=Math.Sin(phase)*.72+.25*Math.Sin(phase*2.03);
            if(sound==Sound.Drop)
            {
                env=Math.Sin(Math.PI*u)*(.58+.26*Math.Cos(4*Math.PI*u));
                tone=.32*Math.Sin(phase)+.63*Math.Sin(phase*.17);
            }
            if(sound==Sound.Warp)
            {
                env=Math.Sin(Math.PI*u)*(.4+.56*Math.Exp(-90*(u-.64)*(u-.64)));
                tone=.53*Math.Sin(phase)+.28*Math.Sin(phase*1.5)+.19*Math.Sin(phase*.5);
            }
            double value=tone*(1-noise)+noise*(raw*.55+filtered*1.6);
            if(sound==Sound.Torch)
            {
                // A short, overlapping roar with soft edges instead of per-sample clicks.
                env=Math.Min(1,t*33)*Math.Min(1,(duration-t)*7.4);
                value=filtered*.77+raw*.09+tone*.21+Math.Sin(phase*.45)*.15;
            }
            if(sound is Sound.Ice or Sound.Furnace)
            {
                env=Math.Pow(Math.Sin(Math.PI*u),1.2);
                value=filtered*.28+Math.Sin(phase)*.047+Math.Cos(phase*.47)*.073;
                if(sound==Sound.Furnace)value+=filtered*.31+.055*Math.Sin(phase*1.52);
            }
            if(sound is Sound.Distant or Sound.Cannon)
            {
                value=filtered*1.65+tone*.55;env=Math.Min(1,t*260)*Math.Exp(-4*u);
            }
            int gain=sound switch{Sound.Distant=>3300,Sound.Remote=>6500,Sound.Cannon=>8800,
                Sound.Ice=>6800,Sound.Furnace=>4800,Sound.Torch=>6800,_=>12200};
            samples[i]=(short)Math.Clamp(value*env*gain,-32000,32000);
        }
        return samples;
    }
#if !LINUX
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {public ushort Tag,Channels;public uint Rate,Bytes;public ushort Align,Bits,Extra;}
    [StructLayout(LayoutKind.Sequential)]
    struct Header {public IntPtr Data;public uint Length,Recorded;public UIntPtr User;public uint Flags,Loops;public IntPtr Next;public UIntPtr Reserved;}
    [DllImport("winmm.dll")]static extern int waveOutOpen(out IntPtr h,uint id,ref Format format,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm.dll")]static extern int waveOutPrepareHeader(IntPtr h,IntPtr p,int size);
    [DllImport("winmm.dll")]static extern int waveOutWrite(IntPtr h,IntPtr p,int size);
    [DllImport("winmm.dll")]static extern int waveOutUnprepareHeader(IntPtr h,IntPtr p,int size);
    [DllImport("winmm.dll")]static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")]static extern int waveOutClose(IntPtr h);
#endif
    private readonly System.Collections.Concurrent.BlockingCollection<Voice> queue=new(64);
    private Thread? worker;
    private int delivery;
    // Small shot-to-shot changes are local to playback. Do not advance combat
    // RNG or repitch looped emitters, which have their own speed and lifetime.
    internal static Voice TriggerVoice(Sound sound,int serial)
    {
        if(sound is not (>=Sound.Lark and <=Sound.Comet or >=Sound.Flux and <=Sound.Nova))return new(sound);
        int n=(serial*53+(int)sound*23)&127;
        return new(sound,.962f+.00054f*((n*37)&127),Speed:.969f+n*.00049f);
    }
    public void Play(Sound sound)=>Enqueue(TriggerVoice(sound,System.Threading.Interlocked.Increment(ref delivery)));
    internal void Enqueue(Voice sound)
    {
        EnsureWorker();
        if(!queue.IsAddingCompleted)queue.TryAdd(sound);
    }
    private void EnsureWorker()
    {
        if(worker==null){worker=new Thread(Mix){IsBackground=true,Name="Port 17 audio"};worker.Start();}
    }
#if !LINUX
    private void Mix()
    {
        var format=new Format{Tag=1,Channels=2,Rate=Rate,Bytes=Rate*4,Align=4,Bits=16};
        bool stereo=waveOutOpen(out var h,uint.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0)==0;
        if(!stereo)
        {
            format=new Format{Tag=1,Channels=1,Rate=Rate,Bytes=Rate*2,Align=2,Bits=16};
            if(waveOutOpen(out h,uint.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0)!=0)return;
        }
        int length=330*format.Channels;
        int size=Marshal.SizeOf<Header>();
        var ring=new List<IntPtr>();
        try
        {
            var clips=Enum.GetValues<Sound>().Select(Clip).ToArray();
            var voices=new List<Channel>(Channels);
            var pcm=new short[length];
            for(int i=0;i<3;i++)
            {
                IntPtr p=Marshal.AllocHGlobal(size+length*2);
                Marshal.StructureToPtr(new Header{Data=p+size,Length=(uint)length*2},p,false);
                if(waveOutPrepareHeader(h,p,size)!=0){Marshal.FreeHGlobal(p);return;}
                ring.Add(p);
            }
            int next=0;
            while(!queue.IsCompleted)
            {
                if(voices.Count==0){if(!queue.TryTake(out var first,100))continue;Admit(voices,first,clips,Levels);}
                var p=ring[next];next=(next+1)%ring.Count;
                while((Marshal.PtrToStructure<Header>(p).Flags&16)!=0)Thread.Sleep(2);
                while(queue.TryTake(out var sound))
                {
                    Admit(voices,sound,clips,Levels);
                }
                RenderBlock(voices,pcm,stereo,Levels);
                Marshal.Copy(pcm,0,p+size,length);
                if(waveOutWrite(h,p,size)!=0)return;
            }
        }
        finally
        {
            waveOutReset(h);
            foreach(var p in ring)if(waveOutUnprepareHeader(h,p,size)==0)Marshal.FreeHGlobal(p);
            waveOutClose(h);
        }
    }
#endif
    public void Dispose()
    {
        queue.CompleteAdding();
#if LINUX
        worker?.Join(); // SDL_Quit must run after SDL_CloseAudioDevice.
#else
        worker?.Join(250);
#endif
    }
}
