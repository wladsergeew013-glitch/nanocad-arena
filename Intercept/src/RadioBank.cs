using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CadDustLab;

internal static class RadioBank
{
    private static readonly Lazy<Dictionary<string,string>[]> lines=new(LoadText);
    private static Stream Open()=>typeof(RadioBank).Assembly.GetManifestResourceStream("Radio.Russian")??
        throw new InvalidDataException("Missing radio bank");
    private static Dictionary<string,string>[] LoadText()
    {
        using var pack=new ZipArchive(Open());
        using var script=pack.GetEntry("lines.json")!.Open();
        var bank=JsonSerializer.Deserialize<Dictionary<string,string>[]>(script)!;
        foreach(var faction in bank)
        {
            // The Collective uses its existing "Reserves available" cue.
            string cue=faction.TryGetValue("research",out var generic)?generic:faction["tech18"];
            faction.TryAdd("tech"+Tech.InfluenceI,cue);
            faction.TryAdd("tech"+Tech.InfluenceII,cue);
            faction.TryAdd("tech"+Tech.FactoryReserve,cue);
            faction.TryAdd("tech"+Tech.Guidance,cue);
            faction.TryAdd("tech"+Tech.ContactFuse,cue);
        }
        return bank;
    }
    internal static IReadOnlyDictionary<string,string> Script(bool east)=>lines.Value[east?1:0];
    internal static string Cue(bool east,string id)=>Script(east).TryGetValue(id,out var text)?text:"";
    internal static byte[]? Sample(bool east,string text)
    {
        if(text.Length==0)return null;
        using var pack=new ZipArchive(Open());
        var name=(east?"1-":"0-")+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        if(pack.GetEntry(name) is not {} resource)return null;
        using var reader=new BinaryReader(resource.Open());
        return reader.ReadBytes(checked((int)resource.Length));
    }
}
