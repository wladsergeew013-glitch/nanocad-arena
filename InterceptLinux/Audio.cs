using static CadDustLab.Sdl;

namespace CadDustLab;

public sealed partial class GameAudio
{
    private void Mix()
    {
        var spec=new AudioSpec{Rate=Rate,Channels=2,Format=0x8010,Samples=512};
        uint device=SDL_OpenAudioDevice(0,0,ref spec,0,0);
        if(device==0){Console.Error.WriteLine(Error);return;}
        try
        {
            var clips=Enum.GetValues<Sound>().Select(Clip).ToArray();
            var voices=new List<Channel>(Channels);
            var pcm=new short[1024];
            SDL_PauseAudioDevice(device,0);
            while(!queue.IsCompleted)
            {
                if(SDL_GetQueuedAudioSize(device)>4096){Thread.Sleep(4);continue;}
                if(!SpeechReady()&&voices.Count==0)
                {
                    if(!queue.TryTake(out var first,15))continue;
                    Admit(voices,first,clips,Levels);
                }
                while(queue.TryTake(out var sound))
                {
                    Admit(voices,sound,clips,Levels);
                }
                RenderBlock(voices,pcm,true,Levels);
                MixSpeech(pcm,true,speech,ref spoken,Levels);
                if(SDL_QueueAudio(device,pcm,(uint)pcm.Length*2)!=0)break;
            }
        }
        finally { SDL_CloseAudioDevice(device); }
    }
}
