using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using static CadDustLab.Sdl;

namespace CadDustLab;

public sealed partial class GameAudio
{
    private volatile short[]? nextLine;
    private static readonly short[] StopLine=Array.Empty<short>();

    internal void SilenceRadio()=>nextLine=StopLine;
    internal void Say(Bulletin note,bool east)
    {
        using var pack=typeof(GameAudio).Assembly.GetManifestResourceStream("Radio.Russian")!;
        using var files=new ZipArchive(pack);
        var key=(east?"1-":"0-")+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(note.Line)));
        if(files.GetEntry(key) is not {} entry)return;
        using var stream=entry.Open();
        var pcm=new short[entry.Length/2];
        stream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(pcm.AsSpan()));
        nextLine=pcm;
        EnsureWorker();
    }

    private void Mix()
    {
        var spec=new AudioSpec{Rate=Rate,Channels=2,Format=0x8010,Samples=512};
        uint device=SDL_OpenAudioDevice(0,0,ref spec,0,0);
        if(device==0){Console.Error.WriteLine(Error);return;}
        try
        {
            var clips=Enum.GetValues<Sound>().Select(Clip).ToArray();
            var voices=new List<Channel>(16);
            var pcm=new short[1024];
            var speech=StopLine;
            int pos=0;
            SDL_PauseAudioDevice(device,0);
            while(!queue.IsCompleted)
            {
                if(SDL_GetQueuedAudioSize(device)>4096){Thread.Sleep(4);continue;}
                if(Interlocked.Exchange(ref nextLine,null) is {} line){speech=line;pos=0;}
                if(voices.Count==0&&pos>=speech.Length)
                {
                    if(!queue.TryTake(out var first,15))continue;
                    voices.Add(new(first,clips[(int)first.Kind]));
                }
                while(queue.TryTake(out var sound))
                {
                    if(voices.Count==16)voices.RemoveAt(0);
                    voices.Add(new(sound,clips[(int)sound.Kind]));
                }
                RenderBlock(voices,pcm,true,Levels);
                float gain=Levels.Gain(4)*.82f;
                for(int i=0;i<pcm.Length&&pos<speech.Length;i+=2)
                {
                    float sample=speech[pos++]*gain;
                    pcm[i]=(short)Math.Clamp(pcm[i]+sample,-32000,32000);
                    pcm[i+1]=(short)Math.Clamp(pcm[i+1]+sample,-32000,32000);
                }
                if(SDL_QueueAudio(device,pcm,(uint)pcm.Length*2)!=0)break;
            }
        }
        finally { SDL_CloseAudioDevice(device); }
    }
}
