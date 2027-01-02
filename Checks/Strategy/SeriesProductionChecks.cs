namespace CadDustLab;
public sealed partial class Combat
{
    private void VisitFactoryForCheck(Player player)
    {
        bool east=Side<0;
        CloseMenu();
        player.Place(scene,CampusPad(CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
        lastEye=player.Eye;lastYaw=player.Yaw;
        if(!ServiceHint(true,false,.025)||!factoryVisit||!garageOpen)
            throw new InvalidOperationException("on-site order terminal");
    }
    // Use the live workshop, HQ queue and production code on both maps.
    private static int CheckSeriesProduction()
    {
        int cases=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var g=Range(scene,east,out var p);
                void Fresh(bool automatic)
                {
                    g.RestartRound(p,true);g.Time=g.freezeEnds+5;
                    g.Bots.Clear();
                    g.home.HQ.Works=2;g.home.HQ.Lab=3;g.home.Generator=2;
                    g.home.Mask=511;g.home.HQ.AutoCrew=false;g.home.Power=420;
                    g.TeamCredits=5000;g.autoEconomy=automatic;
                g.VisitFactoryForCheck(p);
                }
                void Check(bool test,string name)
                {
                    if(!test)throw new InvalidOperationException($"Series {map.Name(UiLanguage.English)} east={east} {name} / {g.Snapshot().Notice}");
                    cases++;
                }
                void Key(int code)=>g.Command(code);
                void Tap(double x,double y){g.pointer=new V(x,y,0);g.MapClick();}
                void Style(int kind)
                {
                    int before=g.TeamCredits;
                    g.ViewSocket(0);g.choice=kind;Key(13);
                    Check(g.TeamCredits==before&&g.CurrentRig(g.bench).Main.Kind==kind,"free profile "+kind);
                }
                Base[] All(int type)=>g.home.Vehicles.Where(v=>v.Unit==type).ToArray();
                Fresh(false);
                var starter=g.home;
                var startRig=starter.GearSet;
                Key('7');Key('N');Key('G');Key('B');
                Key('N');Key('G');Key('B');
                var scouts=All(1);
                Check(scouts.Length==3&&g.TeamCredits==5000-2*Prices[7],"three identical light vehicles");
                Check(scouts.All(v=>VehicleById(starter,v.VehicleId)==v)&&scouts.Select(v=>v.Position).Distinct().Count()==3,"separate slots and pads");
                g.ViewVehicle(1,scouts[1]);Style(1);
                Check(starter.GearSet==startRig&&scouts[2].Module!=1&&scouts[1].Module==1,"independent equipment");
                Tap(-337,282);
                Check(g.EditedVehicle(1)==scouts[2]&&g.home==scouts[2],"cycle by ID");
                Tap(-650,282);
                Check(g.EditedVehicle(1)==null&&g.DeliveryView()!.EditedId==0,"new design, not an existing crew");
                Style(2);
                Check(scouts[1].Module==1&&scouts[2].Module!=2,"new design does not refit field copies");
                Key('M');g.OpenCommand();
                var select=scouts[1].View(east,g.Time);
                g.mapView=new TacticalView(TacticalView.MaxLevel,0,0).CenterAt(select.Position);
                V icon=g.mapView.Vehicle(select,g.sectors);
                Tap(icon.X,icon.Y);
                Check(!g.garageOpen&&g.bench==0&&!g.SeatPending,"map never claims a sibling");
                g.VisitFactoryForCheck(p);Key('7');Key('I');
                Check(g.EditedVehicle(1)==scouts[1]&&g.home==scouts[1]&&g.DeliveryView()!.EditedId==scouts[1].VehicleId,"counter selects exact sibling");
                int spent=g.TeamCredits;Key('B');
                Check(g.awaitingSeat==scouts[1]&&g.TeamCredits==spent,"reserve correct deployed copy");
                g.BoardDelivery(p);
                Check(g.Driving&&g.home==scouts[1],"board exact copy");
                g.OpenCommand();Key('V');Key('7');
                Check(g.Driving&&g.home==scouts[1]&&!g.garageOpen&&All(1).Length==3&&g.TeamCredits==spent,"map cannot order while driving");
                Fresh(true);g.TeamCredits=0;
                g.ViewVehicle(2);Key('G');Style(1);Key('B');
                Style(2);Key('B');Style(3);Key('B');
                var queue=g.home.HQ.Queue;
                Check(queue.Count==3&&queue.Select(q=>q.Loadout!.Value.Main.Kind).SequenceEqual(new[]{1,2,3}),"three orders retain issued presets");
                Tap(-110,282);
                Check(queue.Count==2&&queue[0].Loadout!.Value.Main.Kind==1&&queue[1].Loadout!.Value.Main.Kind==2,"F removes only the newest order");
                g.TeamCredits=5000;g.PlanEconomy(true);g.PlanEconomy(true);
                var heavy=All(2);
                Check(heavy.Length==2&&queue.Count==0&&heavy[0].Module==1&&heavy[1].Module==2,"produce both in order");
                Check(g.TeamCredits==5000-2*Prices[8]&&heavy.All(v=>v.ReservedUntil>g.Time),"no extra charges");
                g.ViewVehicle(2,heavy[0]);
                g.ViewSocket(1);g.choice=2;Key(13);
                g.GroupKey('2');g.GroupKey('Z');
                Check(!heavy[0].Manual&&heavy[0].Selected==1&&heavy[1].Manual&&heavy[1].Selected==0,"separate cockpit controls");
                g.ViewVehicle(2,heavy[1]);
                Check(g.ActiveGroup==0&&g.PilotConfig.Manual,"sibling cockpit retains fire mode");
                int oldId=heavy[0].VehicleId,oldSerial=heavy[0].Serial;
                g.ViewVehicle(2,heavy[0]);g.HitUnit(heavy[0],10000,false);
                Check(heavy[0].Unit==0&&heavy[1].Hull==HullCapacity(2)&&g.EditedVehicle(2)==null,"loss isolated");
                g.TeamCredits=5000;Key('G');Key('B');
                Check(All(2).Length==2&&VehicleById(g.home,oldId)?.Serial>oldSerial&&heavy[1].Module==2,"reuse only vacant slot");
                Check(heavy[0].Manual&&heavy[0].Selected==0,"replacement resets fire mode");
                Fresh(false);
                Key('9');Key('G');Key('B');Key('N');Key('G');Key('B');
                var planes=All(3);
                Check(planes.Length==2&&planes[0].Position!=planes[1].Position,"two aircraft");
                int funds=g.TeamCredits;Key('N');Key('G');Key('B');
                Check(All(3).Length==2&&g.TeamCredits==funds,"capacity blocks without charge");
                g.home.Mask|=1<<18;g.TeamCredits=5000;Key('B');
                Check(All(3).Length==3,"logistics slot");
                Fresh(true);g.TeamCredits=0;Key('8');Key('Q');Key('B');Key('B');
                Check(g.home.HQ.Queue.Count==1&&g.SeatPending,"single personal seat");
                Key('Z');Key('B');Key('B');
                Check(g.home.HQ.Queue.Count==3&&g.home.HQ.Queue.Count(t=>t.Seat==Delivery.Player)==1,"additional crew orders");
                g.ViewVehicle(2);Key('F');
                Check(g.home.HQ.Queue.Count==2&&!g.SeatPending,"release personal request without wiping other crews");
                Console.WriteLine($"PASS Fleet {map.Name(UiLanguage.English)} east={east}: independent delivery, click, loadout, queue, funds, loss and air capacity");
            }
        }
        Console.WriteLine($"PASS {cases} fleet checks");
        return 0;
    }
}
