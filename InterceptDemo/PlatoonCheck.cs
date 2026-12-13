namespace CadDustLab;

public sealed partial class Combat
{
    internal static void PlatoonCheck(string folder,Action<string,Frame> save)
    {
        using var log=new StreamWriter(Path.Combine(folder,"crews.txt")){AutoFlush=true};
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
            fast.Power=270;fast.Generator=2;fast.Mask=(1<<9)-1;
            var crew=game.Bots.Where(b=>!b.Enemy).Take(3).ToArray();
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
            game.RequestVehicle(7);
            Check(game.home==fast&&game.TeamCredits==1900&&fast.Driver==crew[0]&&heavy.Driver==crew[1],"no charge on selection");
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
            game.RequestVehicle(9);Board(air,crew[2]);
            game.RequestVehicle(8);
            Check(game.home==heavy&&air.Driver==crew[2]&&fast.Driver==crew[0],"selection kept all pilots");
            var view=game.Snapshot() with{Freeze=0,Notice=""};
            Check(view.OtherVehicles.Count(x=>x.East==east&&x.PilotId>0)==2&&view.Economy.Home.PilotId>0,"HUD");
            save(east?"crews-east":"crews-west",Hangar.Draw(view));
            game.HitUnit(air,380,false);
            Check(air.Unit==0&&crew[2].LostInCabin&&heavy.Driver==crew[1]&&fast.Driver==crew[0]&&
                  game.Snapshot().OtherVehicles.Any(x=>x.Wreck.HasValue&&x.LostUnit==3),"crew isolation");
            game.TeamCredits=5000;game.RequestVehicle(9);
            Check(game.home==air&&air.Serial==2&&air.Driver==null&&air.Hull==HullCapacity(3)&&air.Vehicles.Count==3,"replacement");
            game.HitUnit(air,380,false);
            Check(air.Unit==0&&crew[2].Deaths==1&&fast.Driver==crew[0],"unoccupied wreck");
            game.RequestVehicle(7);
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

    private bool SendDuplicate(Bot bot,Base another)
    {
        ToggleDriver(bot);
        return another.Pickup==bot||another.Driver==bot;
    }
}
