using System.Runtime.InteropServices;

namespace CadDustLab;

// The native CAD and SDL hosts mix into the same output ring as the game.
// No COM, callbacks into CAD or audio device initialization on a render worker.
public sealed partial class GameAudio
{
    private sealed record Dispatch(string Line,bool East);
    private Dispatch? waiting;
    private short[] speech=Array.Empty<short>();
    private int spoken;
    internal void SilenceRadio()=>Interlocked.Exchange(ref waiting,new Dispatch("",false));
    internal void Say(Bulletin note,bool east)
    {
        if(note.Line.Length==0)return;
        Interlocked.Exchange(ref waiting,new Dispatch(note.Line,east));
        EnsureWorker();
    }
    private bool SpeechReady()
    {
        if(Interlocked.Exchange(ref waiting,null) is {} next)
        {
            spoken=0;
            speech=RadioBank.Sample(next.East,next.Line) is {} pcm?
                MemoryMarshal.Cast<byte,short>(pcm.AsSpan()).ToArray():Array.Empty<short>();
        }
        return spoken<speech.Length;
    }
    internal static void MixSpeech(short[] pcm,bool stereo,short[] words,ref int position,MixLevels levels)
    {
        float gain=levels.Gain(4)*.82f;
        for(int i=0;i<pcm.Length&&position<words.Length;i+=stereo?2:1)
        {
            float sample=words[position++]*gain;
            pcm[i]=(short)Math.Clamp(pcm[i]+sample,-32000,32000);
            if(stereo)pcm[i+1]=(short)Math.Clamp(pcm[i+1]+sample,-32000,32000);
        }
    }
}