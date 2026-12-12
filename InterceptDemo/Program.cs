using System.Reflection;

namespace CadDustLab;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool verify = args.Length == 2 && args[0] == "--verify";
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            using var window = new GameWindow(verify);
            if (verify) window.Verify(args[1]);
            else Application.Run(window);
            return 0;
        }
        catch (Exception error)
        {
            if (verify) File.WriteAllText(Path.Combine(args[1], "error.txt"), error.ToString());
            else MessageBox.Show(error.Message, "Перехват", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    internal static string Guide()
    {
        string Resource(string name)
        {
            using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!);
            return reader.ReadToEnd();
        }
        string Read(string name) => Resource("Docs." + name);
        var notices = Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(s => s.StartsWith("Runtime.", StringComparison.Ordinal)).OrderBy(s => s).Select(Resource);
        return "ПЕРЕХВАТ   /   ПОРТ 17     •     Windows x64\n\n" +
            "Щелчок по кнопке или F6 — начать матч. Esc — закрыть меню или сделать паузу.\n" +
            "F2 — детализация, F3 — счётчик FPS, F11 — полный экран, Alt+F4 — выход.\n" +
            "B, затем 9 — быстрый комплект на старте. H — настройки.\n\n" +
            "Общие правила и руководство для версии nanoCAD\n\n" + Read("README.txt") +
            "\n\n" + Read("LICENSE.txt") + "\n\n" + Read("AUTHORS.md") + "\n\n" + Read("THIRD-PARTY.txt") +
            "\n\n.NET 10\n\n" + string.Join("\n\n", notices);
    }
}
