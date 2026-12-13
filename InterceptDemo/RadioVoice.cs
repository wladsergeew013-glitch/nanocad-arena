using System.Diagnostics;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace CadDustLab;

// Entirely offline. The synthesizer never touches the UI thread, and the same
// PCM that reaches the speaker drives the portrait's lips and optical display.
internal sealed class RadioVoice : IDisposable
{
    internal sealed record Clip(byte[] Wave,float[] Levels)
    {
        public float Level(double t)
        {
            if(t<0||t*50>=Levels.Length-1)return 0;
            int k=(int)(t*50);return float.Lerp(Levels[k],Levels[k+1],(float)(t*50-k));
        }
    }
    private sealed record Speech(string Line,bool East,UiLanguage Language,long Issued,float Gain);
    private sealed record Playing(Clip Audio,long Start);
    private volatile Playing? playing;
    private volatile Speech? request;
    private volatile bool closed;
    private readonly AutoResetEvent changed=new(false);
    private Thread? thread;
    public void Say(string text,bool east,UiLanguage language,float gain=1)
    {
        request=new(text,east,language,Stopwatch.GetTimestamp(),gain);
        if(thread==null)
        {
            thread=new Thread(Stream){Name="Intercept radio",IsBackground=true};
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
        }
        changed.Set();
    }
    public void Silence(){request=null;playing=null;changed.Set();}
    public float Level
    {
        get {var p=playing;return p==null?0:p.Audio.Level(Stopwatch.GetElapsedTime(p.Start).TotalSeconds-.025);}
    }
    internal static byte[]? CachedLine(string text,bool east,UiLanguage language)
    {
        if(language!=UiLanguage.Russian)return null;
        using var pack=typeof(RadioVoice).Assembly.GetManifestResourceStream("Radio.Russian");
        if(pack==null)return null;
        using var files=new System.IO.Compression.ZipArchive(pack);
        var name=(east?"1-":"0-")+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        if(files.GetEntry(name) is not {} resource)return null;
        using var source=resource.Open();
        var data=new byte[checked((int)resource.Length)];source.ReadExactly(data);return data;
    }
    public static Clip Synthesize(string text,bool east,UiLanguage language,float gain=1)
    {
        static dynamic Create(string key)=>Activator.CreateInstance(Type.GetTypeFromProgID("SAPI."+key,true)!)!;
        static void Free(object? value){if(value!=null&&Marshal.IsComObject(value))Marshal.FinalReleaseComObject(value);}
        dynamic? voice=null,memory=null,format=null,tokens=null,token=null;
        byte[]? pcm=CachedLine(text,east,language);
        if(pcm==null)try
        {
            voice=Create("SpVoice");
            tokens=voice.GetVoices(language==UiLanguage.Russian?"Language=419":"Language=409",
                east?"Gender=Male":"Gender=Female");
            if(tokens.Count==0)throw new NotSupportedException("Voice language not installed");
            token=tokens.Item(0);voice.Voice=token;
            memory=Create("SpMemoryStream");format=Create("SpAudioFormat");
            format.Type=22; // SPSF_22kHz16BitMono
            memory.Format=format;
            voice.AllowAudioOutputFormatChangesOnNextSet=false;
            voice.AudioOutputStream=memory;voice.Rate=east?2:1;
            voice.Speak(text,16); // plain text; no markup from the game
            pcm=(byte[])memory.GetData();
        }
        finally{Free(voice);Free(memory);Free(format);Free(token);Free(tokens);}
        const int rate=22050,n=rate/50;
        Span<short> samples=MemoryMarshal.Cast<byte,short>(pcm.AsSpan());
        float[] levels=new float[samples.Length/n+2];
        double peak=0;
        for(int i=0;i<samples.Length;i++)
        {
            double sample=samples[i];
            levels[i/n]+=(float)(sample*sample/n);
            peak=Math.Max(peak,levels[i/n]);
            if(east)sample=sample*(.69+.28*Math.Cos(i*Math.Tau*57/rate))+(i>442?samples[i-442]*.19:0);
            samples[i]=(short)Math.Clamp(sample*.82,-31000,31000);
        }
        if(peak<100)throw new InvalidDataException("Empty speech");
        for(int i=0;i<levels.Length-1;i++)
        {
            float mouth=(float)Math.Min(1,Math.Sqrt((.65*levels[i]+.35*levels[i+1])/peak)*1.75);
            levels[i]=Math.Max(mouth,i==0?0:levels[i-1]*.70f);
        }
        if(gain!=1)for(int i=0;i<samples.Length;i++)samples[i]=(short)(samples[i]*Math.Clamp(gain,0,1));
        using var buffer=new MemoryStream();
        using var w=new BinaryWriter(buffer,Encoding.ASCII,true);
        w.Write("RIFF"u8);w.Write(pcm.Length+36);w.Write("WAVEfmt "u8);w.Write(16);w.Write((short)1);
        w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
        w.Write("data"u8);w.Write(pcm.Length);w.Write(pcm);w.Flush();
        return new(buffer.ToArray(),levels);
    }
    private void Stream()
    {
        using var speaker=new SoundPlayer();
        while(!closed)
        {
            changed.WaitOne();
            try
            {
                speaker.Stop();playing=null;
                if(request is not {} item||closed)continue;
                var clip=Synthesize(item.Line,item.East,item.Language,item.Gain);
                if(item!=request||closed||Stopwatch.GetElapsedTime(item.Issued).TotalSeconds>1.3)continue;
                speaker.Stream=new MemoryStream(clip.Wave,false);speaker.Load();speaker.Play();
                playing=new(clip,Stopwatch.GetTimestamp());
            }
            catch(Exception e){Trace.WriteLine(e.Message);} // The text channel stays available.
        }
        speaker.Stop();
    }
    public void Dispose()
    {
        closed=true;Silence();
        if(thread==null||thread.Join(250))changed.Dispose();
    }
}
