using System.IO;
using Teigha.Runtime;
using Cad=HostMgd.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(CadDustLab.HostCompatibility))]
[assembly: CommandClass(typeof(CadDustLab.Commands))]

namespace CadDustLab;

public sealed class HostCompatibility : IExtensionApplication
{
    internal static string LogDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Contour26", "logs");

    public void Initialize() => Cad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
        "\nКонтур 26 загружен. На вкладке Модель введите C26 для запуска или C26MAP для выбора карты.\n");

    public void Terminate() => new Commands().Stop();

    internal static bool Check()
    {
        var version = Cad.Version;
        if (IntPtr.Size == 8 && version.Major == 26)
            return true;
        Cad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
            $"\nКонтур 26 требует nanoCAD 26 x64. Обнаружен {version}.\n");
        return false;
    }
}
