namespace CadDustLab;

public sealed partial class Combat
{
    internal static void PlatoonCheck(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var log=new StreamWriter(Path.Combine(folder,"crews.txt")){AutoFlush=true};
        CheckAirHandover(log);
        foreach(bool east in new[]{false,true})
        {
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException($"Crew test east={east} {part}");
            }
            var scene=Scene.Load(ArenaDefinition.Port);
            var p=new Player(scene);
            var game=new Combat(scene,true){PlayerTeam=east?Team.CT:Team.T};
            game.BalanceBots();game.RestartRound(p);
            game.Time=game.freezeEnds+1;
            game.TeamCredits=5000;game.autoEconomy=false;game.ChooseSeat(Delivery.Reserve);
            var fast=game.home;
            fast.Power=270;fast.Generator=2;fast.Mask=(1<<9)-1;fast.HQ.Works=2;
            var crew=game.Bots.Where(b=>!b.Enemy).Take(3).ToArray();
            if(east)
            {
                game.ChooseSeat(Delivery.Crew);
                game.RequestVehicle(8);var walker=game.home;
                game.ChooseSeat(Delivery.Reserve);game.RequestVehicle(9);var flyer=game.home;
                Check(walker.Unit==2&&flyer.Unit==3&&game.TeamCredits==1900&&fast.Power==160,"automatic fleet paid once");
                for(int i=0;i<120;i++)game.Advance(p,default,.025);
                Check(fast.Autonomous&&walker.Autonomous&&!flyer.Autonomous&&flyer.Travel==0&&
                    fast.Travel>40&&walker.Travel>40&&crew.All(x=>!x.Pilot),"two independent controllers and one hold");
                game.HoldVehicle();
                for(int i=0;i<50;i++)game.Advance(p,default,.025);
                Check(flyer.Autonomous&&flyer.Position.Z>100&&game.home.Vehicles.All(v=>v.Driver==null&&v.Pickup==null),"three controllers without infantry");
                p.Place(scene,CampusPad(CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
                game.Advance(p,default,.025);
                game.Advance(p,new GameInput(Actions:new[]{(int)'E'}),.025);
                Check(game.factoryVisit,"crew terminal");
                save("crews-east",Hangar.Draw(game.Snapshot()));
                game.CloseMenu();
                int deaths=game.Bots.Sum(x=>x.Deaths);
                game.HitUnit(flyer,380,false);
                Check(flyer.Unit==0&&!flyer.Autonomous&&walker.Autonomous&&fast.Autonomous&&
                    game.Bots.Sum(x=>x.Deaths)==deaths,"unmanned wreck has no casualty");
                game.TeamCredits=5000;game.RequestVehicle(9);
                Check(game.home==flyer&&flyer.Serial==2&&flyer.Hull==HullCapacity(3)&&flyer.Vehicles.Count==3,"replacement");
                game.ViewVehicle(1,fast);p.Place(scene,fast.Position,0);
                game.BoardOrExit(p);
                Check(game.Driving&&!fast.Autonomous&&walker.Autonomous,"player takeover leaves other controller intact");
                game.BoardOrExit(p);game.Advance(p,default,.025);
                Check(!game.Driving&&fast.Autonomous&&walker.Autonomous,"resume after exit");
                game.ChangeTeam(Team.T,p);
                Check(game.rival.HQ==fast.HQ&&walker.Autonomous&&!game.Bots.Any(b=>b.IsCt&&b.Pilot),"side change");
                log.WriteLine("Collective / three autonomous chassis, no infantry seats, wrecks, orders, handover OK");
                continue;
            }
            void Board(Base v,Bot pilot)
            {
                pilot.Eye=v.Position;
                game.ToggleDriver(pilot);
                Check(v.Pickup==pilot,"selected pilot");
                game.CrewTick(v,.025);
                Check(pilot.Pilot&&v.Driver==pilot&&v.Pickup==null,"physical handover");
            }
            Board(fast,crew[0]);
            var first=fast.Position;
            game.RequestVehicle(8);
            var heavy=game.home;
            Check(heavy.Unit==2&&fast.Driver==crew[0]&&heavy!=fast,"concurrent production");
            Check(!game.SendDuplicate(crew[0],heavy),"single seat");
            Board(heavy,crew[1]);
            game.RequestVehicle(9);
            var air=game.home;
            Check(air.Unit==3&&fast.Vehicles.Count==3,"air pad");
            var pad=air.Position;
            Check(game.TeamCredits==1900&&air.Power==160&&fast.Power==160,"shared debit");
            game.ViewVehicle(1,fast);
            Check(game.home==fast&&fast.Vehicles.Count==3&&game.TeamCredits==1900&&fast.Driver==crew[0]&&heavy.Driver==crew[1],"no charge on selection");
            var a=Sector.Location(east?2:1);var b=Sector.Location(east?0:3);
            game.DriveOrder(crew[0],a);game.DriveOrder(crew[1],b);
            crew[0].Priority=a;crew[1].Priority=b;
            Check(fast.Destination==a&&heavy.Destination==b,"independent orders");
            game.HitUnit(air,31,false);
            Check(air.Hull==HullCapacity(3)-31&&fast.Hull==HullCapacity(1),"idle damage");
            double power=fast.Power;
            double generation=game.Generation(game.Side);
            game.FleetTick(fast,game.Side,.025,.025,p);
            Check(Math.Abs(fast.Power-power-.025*generation)<.0001,"power paid once");
            for(int i=0;i<320;i++)
            {
                game.Advance(p,default,.025);
                if(i%40==0)
                    foreach(var v in new[]{fast,heavy,air})
                        log.WriteLine($"{i} {v.Unit} at {v.Position.X:F0},{v.Position.Y:F0} {v.Travel:F0} {game.TravelStatus(v)} route {v.Waypoint}/{v.Route.Count}");
            }
            Check(air.Position==pad&&air.Travel==0&&air.Driver==null,"no driver, no movement");
            Check(fast.Travel>40&&heavy.Travel>40&&first!=fast.Position,$"drive {fast.Travel:F0} and {heavy.Travel:F0}");
            game.ViewVehicle(3,air);Board(air,crew[2]);
            game.ViewVehicle(2,heavy);
            Check(game.home==heavy&&air.Driver==crew[2]&&fast.Driver==crew[0],"selection kept all pilots");
            var view=game.Snapshot() with{Freeze=0,Notice=""};
            Check(view.OtherVehicles.Count(x=>x.East==east&&x.PilotId>0)==2&&view.Economy.Home.PilotId>0,"HUD");
            save(east?"crews-east":"crews-west",Hangar.Draw(view));
            game.HitUnit(air,380,false);
            Check(air.Unit==0&&crew[2].LostInCabin&&heavy.Driver==crew[1]&&fast.Driver==crew[0]&&
                  game.Snapshot().Wrecks.Any(x=>x.East==east&&x.Model==3),"crew isolation");
            game.TeamCredits=5000;game.RequestVehicle(9);
            Check(game.home==air&&air.Serial==2&&air.Driver==null&&air.Hull==HullCapacity(3)&&air.Vehicles.Count==3,"replacement");
            game.HitUnit(air,380,false);
            Check(air.Unit==0&&crew[2].Deaths==1&&fast.Driver==crew[0],"unoccupied wreck");
            game.ViewVehicle(1,fast);
            p.Place(scene,fast.Position,0);
            game.BoardOrExit(p);
            Check(game.Driving&&fast.Driver==null&&!crew[0].Pilot&&heavy.Driver==crew[1],"player takeover");
            game.BoardOrExit(p);
            Check(!game.Driving&&heavy.Driver==crew[1],"player returned to infantry");
            game.ChangeTeam(east?Team.T:Team.CT,p);
            Check(game.rival.HQ==fast.HQ&&heavy.Driver==crew[1]&&crew[1].Enemy&&game.RideOf(crew[1])==heavy,"side change");
            log.WriteLine($"east={east} travel={fast.Travel:F0}/{heavy.Travel:F0}, 3 pilots, loadouts, reserves, boarding, wrecks and side change OK");
        }
    }

    private static void CheckAirHandover(TextWriter log)
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var game=new Combat(scene,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.Russian,false));
            game.RestartRound(p,true);
            game.Time=game.freezeEnds+1;
            game.planAt=game.aiAt=5000;
            game.autoEconomy=false;
            game.TeamCredits=5000;
            var ground=game.home;
            ground.Power=270;ground.Generator=2;ground.Mask=511;ground.Science=100;
            ground.HQ.Lab=3;ground.HQ.Works=2;
            ground.ReservedUntil=game.Time+30;
            game.ChooseSeat(Delivery.Reserve);game.RequestVehicle(9);
            var air=game.home;
            var pilot=game.Bots.First(x=>!x.Enemy);
            pilot.Eye=air.Position;
            game.ToggleDriver(pilot);game.CrewTick(air,.025);
            void Step(int n){for(int i=0;i<n;i++)game.Advance(p,default,.025);}
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException($"Flight handover {map.Snow} {part} {air.Position} {game.TravelStatus(air)}");
                log.WriteLine($"Flight handover, snow={map.Snow} / {part}");
            }
            Step(85);
            Check(air.Unit==3&&air.Driver==pilot&&air.Position.Z>100,"piloted flight");
            game.Study(ground,Tech.Autopilot,true);Step(1);
            Check(air.Returning&&!air.Autonomous&&air.Driver==pilot&&pilot.Pilot,"pilot stays aboard on return");
            for(int i=0;i<640&&air.Driver!=null;i++)Step(1);
            Check(air.Autonomous&&air.Driver==null&&pilot.Alive&&pilot.Deaths==0&&
                Across(pilot.Eye,air.Launch)<160&&pilot.Eye.Z<75,"safe transfer on pad");
            Step(90);
            Check(air.Position.Z>100&&air.Autonomous&&!ground.Autonomous,"relaunch respects ground hold");
            p.Place(scene,CampusPad(CampusSlot(false,false))+new V(185,0,64.03),-Math.PI/2);
            Step(1);game.Advance(p,new GameInput(Actions:new[]{(int)'E'}),.025);
            Check(game.factoryVisit,"air terminal");
            game.Command('P');Step(1);
            Check(air.Returning&&!air.HQ.AutoCrew,"return instead of stopping in midair");
            for(int i=0;i<640&&(!AtStop(air)||air.Position.Z>65);i++)Step(1);
            Check(AtStop(air)&&air.Position.Z<=65&&Across(air.Position,air.Launch)<85,"aircraft parked at factory");
            game.Command('I');game.WorkshopKey('B');Step(4);
            Check(game.Driving&&game.home==air&&!air.Autonomous,"personal boarding after recall");
        }
    }

    private bool SendDuplicate(Bot bot,Base another)
    {
        ToggleDriver(bot);
        return another.Pickup==bot||another.Driver==bot;
    }
}
