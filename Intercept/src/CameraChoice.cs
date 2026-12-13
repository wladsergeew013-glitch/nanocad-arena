using System.IO;

namespace CadDustLab;

public sealed partial class Combat
{
    // Tests and benchmarks opt out. Automatic collision fallback never changes this setting.
    private string? choiceFile;
    internal void ReadCameraChoice(string? path=null)
    {
        choiceFile=path??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Intercept","camera.txt");
        preferCabin=true;
        try
        {
            if(new FileInfo(choiceFile) is {Exists:true,Length:<32})
                preferCabin=File.ReadAllText(choiceFile).Trim()!="chase";
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){}
    }
    private void SaveCameraChoice()
    {
        if(choiceFile==null)return;
        var temp=choiceFile+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(choiceFile))!);
            File.WriteAllText(temp,preferCabin?"cabin":"chase");
            File.Move(temp,choiceFile,true);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            try{File.Delete(temp);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.SecurityException){}
        }
    }
}
