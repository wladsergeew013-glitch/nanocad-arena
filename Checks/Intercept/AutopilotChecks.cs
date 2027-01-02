using System.Reflection;
using CadDustLab;

// Exercise the same keys, pointer and public snapshots in both game hosts.
// Start with an operational research campus, funding and deferred AI purchases.
internal static class AutopilotChecks
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    internal static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"autopilot-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(bool east in new[]{true,false})
        {
            string tag=(map.Snow?"snow":"port")+(east?"-east":"-west");
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var g=new Combat(scene,true);
            g.RestartRound(p,true);
            if(g.BotCount!=9)g.SetBotCount(9,p);
            if(east)g.ChangeTeam(Team.CT,p);
            var h=typeof(Combat).GetField("home",Flags)!.GetValue(g)!;
            h.GetType().GetProperty("Science",Flags)!.SetValue(h,100d);
            var hq=h.GetType().GetField("HQ",Flags)!.GetValue(h)!;
            hq.GetType().GetField("Lab",Flags)!.SetValue(hq,3);
            hq.GetType().GetField("Works",Flags)!.SetValue(hq,2);
            foreach(string name in new[]{"planAt","aiAt"})typeof(Combat).GetField(name,Flags)!.SetValue(g,5000d);
            BaseView Home()=>g.Snapshot().Economy.Home;
            // The checker is in a separate assembly when running against nanoCAD.
            var topic=typeof(Orders).GetProperty("Topic",Flags)!;
            bool AutopilotSelected()=>topic.GetValue(g.Snapshot().Field) is 21;
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException(tag+" / "+part+" / "+g.Time+" / "+Home().Position+" / "+Home().Progress+" / "+g.Snapshot().Notice);
                report.WriteLine("OK "+tag+" / "+part);
            }
            void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
            void Wait(int ticks){for(int i=0;i<ticks;i++)Keys();}
            void Click(double x,double y)
            {
                var pt=g.Snapshot().Front.Pointer;
                g.Advance(p,new GameInput(Dx:x-pt.X,Dy:pt.Y-y,Fire:true){PointerScale=1},.025);
                Keys();
            }
            void Picture(string part)=>save("auto-"+tag+"-"+part,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));
            void Terminal()
            {
                g.CloseMenu();
                p.Place(scene,Combat.CampusPad(Combat.CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
                Keys();Keys('E');
                Check(g.Snapshot().Field.Garage,"factory at gate");
            }
            Keys('M','T','5');Click(101,-50);
            Check(g.Snapshot().Field.Tree&&AutopilotSelected()&&Home().Science==100&&Home().Mask==0,"locked or built in is free");
            Picture("tree");
            if(east)
            {
                Keys('0','J','P');Wait(480);
                Check(!Home().Autonomous&&Home().Vacant&&Home().Travel==0,"dispatch off");
                Keys('P');Wait(80);
                Check(Home().Autonomous&&Home().Travel>45&&Home().PilotId==0&&Home().BoardingId==0,"unmanned departure");
                Terminal();Picture("garage");
            }
            else
            {
                Keys('7',13,'8',13);
                Check(Home().Science==64&&Home().Mask==192,"battery and tank");
                Picture("ready");
                Keys('0');Wait(500);
                var pilot=Home().PilotId;
                Check(pilot>0&&!Home().Autonomous,"initial crew");
                var man=g.Bots.Single(b=>b.Id==pilot);
                int losses=man.Deaths;
                Keys('5');
                int points=Home().Science;
                Click(101,-50);
                Check(AutopilotSelected()&&(Home().Mask&(1<<21))==0&&Home().Science==points,"preview native autonomy without spending");
                Click(500,-292);
                Check((Home().Mask&(1<<21))!=0&&points-Home().Science is 47 or 48,"one research payment");
                points=Home().Science;Click(500,-292);
                Check(Home().Science>=points,"no duplicate payment");
                Wait(30);
                Check(Home().Autonomous&&Home().PilotId==0&&man.Alive&&man.Deaths==losses,"pilot returned alive");
                Picture("tree-active");
                Terminal();
            }
            int idCount=g.Bots.Count;
            Keys('R');
            Check(Home().Recalled&&Home().Autonomous,"recall accepted");
            for(int i=0;i<600&&Home().Progress!=TravelState.Parked;i++)Keys();
            var park=Home();
            Check(park.Progress==TravelState.Parked&&(park.Position-Strongholds.Bay(east)).Length<85,"back at factory");
            Wait(45);
            Check(Home().Recalled&&(Home().Position-park.Position).Length<2,"waiting at factory");
            Click(-562,74);Picture("claim");
            Keys('B');Wait(50);
            Check(g.Driving&&Home().PilotId==-1&&!Home().Autonomous&&!Home().Recalled,"player has exclusive control");
            Keys('F');Wait(15);
            Check(!g.Driving&&Home().Autonomous&&Home().PilotId==0&&g.Bots.Count==idCount,"unmanned handback");
            Terminal();Keys('R');Wait(5);Keys('R');
            Check(Home().Autonomous&&!Home().Recalled,"recall cancelled");
            g.ChangeTeam(east?Team.T:Team.CT,p);Wait(4);
            Check(g.Snapshot().Economy.Rival.Autonomous&&!g.Driving,"ownership follows faction");
        }
    }
}
