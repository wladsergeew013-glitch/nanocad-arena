using System.Reflection;

namespace CadDustLab;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool scale=args.Length>=2&&args[0]=="--scale-test";
        bool engineers=args.Length==2&&args[0] is "--engineer-test" or "--generator-test";
        bool tactics=args.Length==2&&args[0]=="--tactics-test";
        bool cabin=args.Length==2&&args[0]=="--cabin-test";
        bool supplies=args.Length==2&&args[0]=="--supply-test";
        bool garage=args.Length==2&&args[0]=="--garage-test";
        bool dispatch=args.Length==2&&args[0]=="--dispatch-test";
        bool foundry=args.Length==2&&args[0]=="--foundry-test";
        bool harbor=args.Length==2&&args[0]=="--port-test";
        bool field=args.Length==2&&args[0]=="--field-test";
        bool crews=args.Length==2&&args[0]=="--crews-test";
        bool infantry=args.Length==2&&args[0] is "--infantry-test" or "--infantry-take" or "--dominion-test" or "--armor-test" or "--casualty-test";
        bool prism=args.Length==2&&args[0]=="--prism-test";
        bool probe=args.Length==2&&(args[0] is "--render-test" or "--wall-test" or "--map-render-test" or "--front-map-test");
        bool aurora=args.Length==2&&args[0]=="--aurora-test";
        bool moss=args.Length==2&&args[0]=="--moss-test";
        bool endurance=args.Length==2&&args[0]=="--endurance-test";
        int seed=16044;
        bool seeded=args.Length==3&&args[0]=="--duel-test"&&int.TryParse(args[2],out seed);
        bool strategy=seeded||args.Length==2&&(args[0] is "--strategy-test" or "--strategy-flat-test" or "--duel-test");
        bool traffic=args.Length==2&&args[0]=="--traffic-test";
        bool room = args.Length==3 && args[0]=="--room-test";
        bool snowHd=args.Length==2&&args[0]=="--snow-fullhd-test";
        bool flyer=args.Length==2&&args[0]=="--flyer-test";
        bool timing = flyer||snowHd||args.Length==2&&(args[0] is "--construction-test" or "--map-test" or "--fullhd-test" or "--fine-test" or "--window-test" or "--drive-test" or "--fall-test" or "--snow-test" or "--drop-test");
        bool strikeTest=args.Length==2&&args[0]=="--strike-test";
        bool arrivals=args.Length==2&&args[0] is "--arrival-test" or "--arrival-take";
        bool sightsTest=args.Length==2&&(args[0] is "--sights-test" or "--compare-test");
        bool grenadeTest=args.Length==2&&args[0] is "--grenade-test" or "--grenade-take" or "--grenade-side";
        bool commandTest=args.Length==2&&(args[0] is "--command-test" or "--career-test" or "--profile-test" or "--magazine-test" or "--grip-test");
        bool careTest=args.Length==2&&args[0]=="--care-test";
        bool soundTest=args.Length==2&&args[0]=="--sound-test";
        bool structures=args.Length==2&&args[0] is "--structures-test" or "--structures-take";
        bool verify = grenadeTest || harbor || structures || infantry || arrivals || sightsTest || strikeTest || commandTest || careTest || soundTest || scale || engineers || tactics || cabin || supplies || garage || dispatch || foundry || field || crews || prism || probe || moss || aurora || endurance || traffic || strategy || timing || room || args.Length == 2 && args[0] == "--verify";
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            if(!verify&&!Access.Launch(args))return 0;
            if(soundTest){Combat.AudioReview(args[1]);return 0;}
            if(dispatch){Combat.DispatchTrial(args[1]);return 0;}
            if(crews){Combat.PlatoonCheck(args[1],(_,_)=>{});return 0;}
            if(prism){Combat.PrismFilm(args[1]);return 0;}
            if(probe&&args[0]=="--wall-test"){WallReview.Run(args[1]);return 0;}
            if(probe&&args[0]=="--front-map-test"){FrontMapReview.Run(args[1]);return 0;}
            if(probe&&args[0]=="--map-render-test"){MapFrameProbe.Run(args[1]);return 0;}
            if(probe){RenderProbe.Run(args[1]);return 0;}
            if(endurance){Endurance.Run(args[1]);return 0;}
            if(traffic){Combat.TrafficTest(args[1]);return 0;}
            if(strategy){Combat.StrategyTest(args[1],args[0]=="--duel-test",args[0]=="--strategy-flat-test",seed);return 0;}
            using var window = new GameWindow(verify);
            if(structures)window.WorksReview(args[1],args[0]=="--structures-take");
            else if(infantry&&args[0] is "--dominion-test" or "--armor-test" or "--casualty-test")window.DominionReview(args[1],args[0]=="--armor-test",args[0]=="--casualty-test");
            else if(infantry)window.InfantryReview(args[1],args[0]=="--infantry-take");
            else if(arrivals)window.ArrivalReview(args[1],args[0]=="--arrival-take");
            else if(sightsTest)window.SightsReview(args[1],args[0]=="--compare-test");
            else if(strikeTest)window.StrikeReview(args[1]);
            else if(grenadeTest)window.GrenadeReview(args[1],args[0]!="--grenade-test",args[0]=="--grenade-side");
            else if(commandTest&&args[0]=="--grip-test")window.GripReview(args[1]);
            else if(commandTest&&args[0]=="--magazine-test")window.MagazineReview(args[1]);
            else if(commandTest&&(args[0] is "--career-test" or "--profile-test"))window.CareerReview(args[1],args[0]=="--profile-test");
            else if(commandTest)window.CommandReview(args[1]);
            else if(careTest)window.CareReview(args[1]);
            else if(scale)
            {
                var test=ScaleCase.Parse(args);
                window.TimeWindow(args[1],false,false,test.Snow,false,test.HD,false,false,false,test);
            }
            else if(aurora)window.AuroraReview(args[1]);
            else if(moss)window.MossReview(args[1]);
            else if(engineers&&args[0]=="--generator-test")window.GeneratorReview(args[1]);
            else if(engineers)window.EngineerReview(args[1]);
            else if(tactics)window.TacticsReview(args[1]);
            else if(cabin)window.CockpitReview(args[1]);
            else if(supplies)window.SupplyReview(args[1]);
            else if(garage)window.GarageReview(args[1]);
            else if(foundry)window.FoundryReview(args[1]);
            else if(harbor)window.PortReview(args[1]);
            else if(field)window.FieldReview(args[1]);
            else if(timing)window.TimeWindow(args[1],flyer||args[0]=="--drive-test",args[0]=="--fall-test",flyer||snowHd||args[0]=="--snow-test",args[0]=="--drop-test",flyer||snowHd||args[0] is "--fullhd-test" or "--fine-test",args[0]=="--fine-test",args[0]=="--map-test",args[0]=="--construction-test");
            else if(room)window.RoomTest(args[1],args[2]);
            else if (verify) window.Verify(args[1]);
            else Application.Run(window);
            return 0;
        }
        catch (Exception error)
        {
            if (verify) File.WriteAllText(Path.Combine(args[1], room?args[2]+"-error.txt":"error.txt"), error.ToString());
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
        return "ПЕРЕХВАТ   /   ПОРТ 17 + БЕЛЫЙ КВАРТАЛ + ЛИТЕЙНАЯ     •     Windows x64\n\n" +
            "Выберите режим, сторону, ботов и адъютанта. Enter или F6 — начать матч. Esc — закрыть меню или сделать паузу.\n" +
            "F2 — детализация, F3 — счётчик FPS, F4 — подготовить новый матч на паузе, F11 — полный экран, Alt+F4 — выход.\n" +
            "B, затем 9 — быстрый комплект на старте. H — настройки.\n\n" +
            "Общие правила и руководство для версии nanoCAD\n\n" + Read("README.txt") +
            "\n\n" + Read("LICENSE-INTERCEPT.txt") + "\n\n" + Read("LICENSE.txt") + "\n\n" + Read("AUTHORS.md") + "\n\n" + Read("THIRD-PARTY.txt") +
            "\n\n.NET 10\n\n" + string.Join("\n\n", notices);
    }
}
