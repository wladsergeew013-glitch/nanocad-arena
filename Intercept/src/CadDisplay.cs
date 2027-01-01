#if NANOCAD26
using System.IO;
namespace CadDustLab;

// The host decides where a new match is displayed. The map preset is
// portable between desktop and CAD, the display target is strictly local.
internal static class CadDisplay
{
    private static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Intercept","nanocad-display.txt");
    internal static bool Windowed(string? path=null)
    {
        try
        {
            var f=new FileInfo(path??PathName);
            return f.Exists&&f.Length<=16&&File.ReadAllText(f.FullName).Trim()=="window";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){return false;}
    }
    internal static bool Set(bool window,string? path=null)
    {
        string? staged=null;
        try
        {
            string target=Path.GetFullPath(path??PathName);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            staged=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            File.WriteAllText(staged,window?"window":"model");
            File.Move(staged,target,true);
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){return false;}
        finally
        {
            if(staged!=null)
                try{File.Delete(staged);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
#endif
