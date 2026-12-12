using System.IO;

namespace CadDustLab;

// Diagnostic I/O must never prevent native cleanup or restoration of CAD state.
internal static class BestEffort
{
    internal static Exception[] Run(params Action[] steps)
    {
        var failures=new List<Exception>();
        foreach(var step in steps)
            try{step();}catch(Exception ex){failures.Add(ex);}
        return failures.ToArray();
    }
    internal static bool WriteText(string path,string text)
        =>Run(()=>{Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,text);}).Length==0;
    internal static Task WriteLater(string path,string text)=>Task.Run(()=>WriteText(path,text));
}
