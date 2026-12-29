using System.IO;
using System.Text.Json;

namespace CadDustLab;

// Immutable across UI, render and audio threads. No system or device volume changes.
internal sealed record MixLevels(int Master=100,int Steps=100,int Effects=100,int World=100,int Radio=100,bool Enabled=true)
{
    internal static readonly MixLevels Default=new();
    internal bool Audible=>Enabled&&Master>0;
    internal int Value(int row)=>row switch{0=>Master,1=>Steps,2=>Effects,3=>World,4=>Radio,_=>0};
    internal MixLevels Set(int row,int level)
    {
        int n=Math.Clamp(level,0,100);
        return row switch{
            0=>this with{Master=n,Enabled=n>0||Enabled},1=>this with{Steps=n},
            2=>this with{Effects=n},3=>this with{World=n},4=>this with{Radio=n},_=>this};
    }
    internal MixLevels Toggle()=>Audible?this with{Enabled=false}:this with{Enabled=true,Master=Master==0?100:Master};
    internal float Gain(int row)=>Audible?Master*Value(row)*.0001f:0;
    internal float Gain(Sound kind)=>Gain(kind is Sound.HelpPing or Sound.HelpReply or Sound.AirAlert?4:GameAudio.Footfall(kind)?1:GameAudio.IsAmbience(kind)?3:2);
    private static string FileName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Intercept","volume.json");
    internal static MixLevels Read(string? path=null)
    {
        try
        {
            var file=new FileInfo(path??FileName);
            if(file.Exists&&file.Length<=2048&&JsonSerializer.Deserialize<MixLevels>(File.ReadAllText(file.FullName)) is {} v
                &&Enumerable.Range(0,5).All(i=>v.Value(i) is >=0 and <=100))return v;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or System.Security.SecurityException){}
        return Default;
    }
    internal bool Save(string? path=null)=>LocalSettings.WriteJson(path??FileName,this);
}

internal static class LocalSettings
{
    internal static bool WriteJson<T>(string target,T settings)
    {
        string? temp=null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
            temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            File.WriteAllText(temp,JsonSerializer.Serialize(settings));
            File.Move(temp,target,true);
            return true;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            if(temp!=null)try{File.Delete(temp);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.SecurityException){}
            return false;
        }
    }
}

public sealed partial class GameAudio
{
    internal volatile MixLevels Levels=MixLevels.Default;
    internal void UpdateLevels(MixLevels mix)
    {
        Levels=mix;
        mix.Save();
    }
}

public sealed partial record CombatSnapshot
{
    internal MixLevels Levels {get;init;}=MixLevels.Default;
    internal int VolumeRow {get;init;}
}

public sealed partial class Combat
{
    internal const int VolumeMenu=13;
    internal MixLevels Levels {get;private set;}=MixLevels.Default;
    internal event Action<MixLevels>? MixChanged;
    private int volumeRow;
    internal void SetLevels(MixLevels mix)
    {
        if(mix==Levels)return;
        Levels=mix;
        MixChanged?.Invoke(mix);
    }
    private void VolumeKey(int key)
    {
        if(key is 27 or '0'){Menu=SettingsMenu;return;}
        if(key=='H'){CloseMenu();return;}
        if(key>='1'&&key<='0'+VolumeCount){volumeRow=key-'1';return;}
        if(key is 38 or 40){volumeRow=(volumeRow+(key==38?-1:1)+VolumeCount)%VolumeCount;return;}
        if(key=='8')SetLevels(Levels.Toggle());
        else if(key=='9')SetLevels(MixLevels.Default);
        else if(key is '6' or '7' or 37 or 39 or KeyActions.NextWeapon or KeyActions.PreviousWeapon)
        {
            int dir=key is '6' or 37 or KeyActions.NextWeapon?-1:1;
            SetLevels(Levels.Set(volumeRow,Levels.Value(volumeRow)+5*dir));
        }
    }
#if STANDALONE || LINUX
    internal const int VolumeCount=5;
#else
    internal const int VolumeCount=4;
#endif
}
