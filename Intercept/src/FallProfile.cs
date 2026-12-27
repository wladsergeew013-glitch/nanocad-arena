using System.IO;
using System.Text.Json;

namespace CadDustLab;

// Clip settings affect presentation alone. Gameplay, rescue and network clocks
// never depend on the clip duration. Only the developer host can save an edit.
internal sealed record FallProfile(int DurationMs,int Drift,int Roll,int Rebound)
{
    internal static readonly Dictionary<string,FallProfile> Library=ReadEmbedded();
    internal static string Key(bool east,EndEffect kind)=>(east?"Collective/":"Dominion/")+kind;
    internal static FallProfile For(bool east,EndEffect kind)=>Library[Key(east,kind)];
    private static Dictionary<string,FallProfile> ReadEmbedded()
    {
        using var stream=typeof(FallProfile).Assembly.GetManifestResourceStream("Intercept.falls.json")!;
        return Read(stream);
    }
    internal static Dictionary<string,FallProfile> Read(Stream stream)
    {
        var items=JsonSerializer.Deserialize<Dictionary<string,FallProfile>>(stream);
        if(items?.Count!=12)throw new InvalidDataException("Expected 12 fall profiles");
        foreach(var side in new[]{false,true})
        foreach(var kind in Enum.GetValues<EndEffect>())
        {
            // The pod leaves only ballistic fragments at touchdown.
            // There is no standing rig or animator clip for this event.
            if(kind==EndEffect.Crushed)continue;
            string key=Key(side,kind);
            if(!items.TryGetValue(key,out var p)||p is not {DurationMs:>=300 and <=1200,Drift:>=0 and <=200,Roll:>=0 and <=180,Rebound:>=0 and <=200})
                throw new InvalidDataException("Bad fall profile "+key);
        }
        return items;
    }
}
