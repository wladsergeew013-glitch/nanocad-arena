using System.IO;
using Teigha.Runtime;
using Cad=HostMgd.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(CadDustLab.HostCompatibility))]
[assembly: CommandClass(typeof(CadDustLab.Commands))]

namespace CadDustLab;

public sealed class HostCompatibility : IExtensionApplication
{
    internal static string LogDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Intercept", "logs");

    public void Initialize()
    {
        BestEffort.Run(()=>BestEffort.WriteText(Path.Combine(LogDirectory,$"load-{Environment.ProcessId}.txt"),
            $"{DateTime.UtcNow:O} | {Cad.Version} | {typeof(HostCompatibility).Assembly.GetName().Version}"));
        Cad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
            "\nПерехват загружен. ICPLAY - завоевание, ICBOMB - закладка, ICBENCH - замер FPS.\n");
    }

    public void Terminate() => new Commands().Stop();

    internal static bool Check()
    {
        var version = Cad.Version;
        if (IntPtr.Size == 8 && version.Major == 26)
            return true;
        Cad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
            $"\nПерехват требует nanoCAD 26 x64. Обнаружен {version}.\n");
        return false;
    }
}
