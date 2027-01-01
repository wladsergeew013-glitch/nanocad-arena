using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void GarageReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        Combat.CheckGarage(folder,(name,shot)=>{
            canvas.Paint(g,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
    }
}
public sealed partial class Combat
{
    internal static void CheckGarage(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"garage-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var team in new[]{Team.T,Team.CT})
        {
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var prefs=new CombatPreferences(9,1,4,10,team,UiLanguage.Russian,false);
            var g=new Combat(scene,true,prefs);
            string id=(map.Snow?"winter":"port")+"-"+team;
            void Test(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException(id+" / "+part+" / "+g.Snapshot().Notice);
                report.WriteLine(id+" / "+part);
            }
            void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
            void Click(double x,double y)
            {
                V pt=g.Snapshot().Front.Pointer;
                g.Advance(p,new GameInput(Dx:x-pt.X,Dy:pt.Y-y,Fire:true){PointerScale=1},.025);
                Keys();
            }
            void Wait(double seconds){for(int i=0;i<seconds*40;i++)Keys();}
            void Start()
            {
                g=new Combat(scene,true,prefs);g.RestartRound(p);
                g.Time=g.freezeEnds+.5;g.planAt=g.aiAt=g.Time+40;
                Keys('M','V');
            }
            void Supply()
            {
                // Isolate vehicle payments from the independent infantry production clock.
                g.home.HQ.Works=2;g.home.Mask=511;g.home.HQ.ReplaceLosses=false;g.home.Power=300;g.home.Generator=2;g.TeamCredits=5000;
            }
            void Picture(string name)=>save(name+"-"+id,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));

            Start();Supply();Keys('T','P');
            bool east=team==Team.CT;
            int tankColumn=team==Team.T?2:1,fortColumn=3-tankColumn;
            void Open(int col)=>Click(Hangar.Column(col),74);
            void Select(int slot)=>Click(-749+(slot+.5)*847/Rig.Sockets(g.bench,east).Length,-185);
            void Option(int variant)=>Click(385,209-80*variant);
            void Buy()=>Click(474,-371);
            void Back()=>Click(-681,341);
            void CheckSlot(int slot,int type)
            {
                Select(Array.IndexOf(Rig.Sockets(g.bench,east),slot));Option(type);
                var view=g.WorkshopState()!;
                Test(view.Choice==type&&view.Slot==slot,"socket "+slot+" preview "+type);
                int budget=g.TeamCredits;
                Buy();
                Test(view.Fee==0&&g.TeamCredits==budget&&g.CurrentRig(g.bench).At(slot).Kind==type,"socket "+slot+" free");
            }
            Open(tankColumn);
            Test(g.bench==2&&g.TeamCredits==5000&&g.home.Order==0&&g.home.Unit==1,"card only opens workshop");
            Option(2);Picture("tank-main");
            Test(g.TeamCredits==5000&&g.CurrentRig(2).Main.Kind==0,"preview free");
            Buy();Test(g.TeamCredits==5000&&g.CurrentRig(2).Main.Kind==2,"fit main for free");
            Buy();Test(g.TeamCredits==5000&&g.CurrentRig(2).Main.Grade==3,"main follows research");
            CheckSlot(1,1);CheckSlot(2,2);
            Select(2);Picture("tank-side");
            CheckSlot(4,2);Picture("tank-armor");
            int remaining=g.TeamCredits;var wanted=g.CurrentRig(2);
            Keys('G');Click(-390,-378);
            Test(g.home.Unit==2&&g.home.GearSet==wanted&&g.TeamCredits==remaining-Prices[8],"factory installs full rig");
            var deployed=g.home;
            int hp=deployed.Hull;
            g.HitUnit(deployed,100,false);
            Test(deployed.Hull==hp-74&&deployed.GearSet.Speed<1,"tier III heavy reduces damage and speed");
            CheckSlot(4,1);
            Test(deployed.GearSet.Speed>1&&deployed.GearSet.Guard<0,"light increases speed and vulnerability");
            int before=g.TeamCredits;
            CheckSlot(4,2);
            Test(g.TeamCredits==before,"no duplicate debit");
            g.TeamCredits=0;Select(0);Buy();
            Test(deployed.GearSet.Main.Grade==3&&g.TeamCredits==0,"free even at zero funds");
            Supply();Select(0);Buy();Buy();
            Test(g.TeamCredits==5000&&deployed.GearSet.Main.Grade==3&&g.WorkshopState()!.Locked,"rank cap");
            g.HitUnit(deployed,1000,false);Click(-370,-377);
            Test(g.home.Unit==2&&g.home.GearSet.Main.Grade==3&&g.home.GearSet.Right.Kind==2,"rig retained after loss");
            Back();Supply();Open(fortColumn);
            Test(g.bench==4,"heavy workshop");
            before=g.TeamCredits;
            if(east)
            {
                CheckSlot(1,1);CheckSlot(2,2);
                Test(before==g.TeamCredits,"no module charge on another chassis");
                CheckSlot(3,3);CheckSlot(4,2);
                CheckSlot(0,1);Select(3);Picture("fort-top");
                Click(-729,77);Picture("fort-rotated");
                Select(1);Picture("fort-arm");
                Test(g.CurrentRig(4).Crown.Kind==3&&g.CurrentRig(2).Crown.Kind==0&&g.CurrentRig(2).Main.Kind==2,"independent loadouts");
            }
            else
            {
                Test(g.CurrentRig(4)==Rig.StandardArms.WithTech(4,false,g.home.Mask)&&g.fixture==1&&Rig.Sockets(4,false).SequenceEqual(new[]{1,2,4}),"two arms plus armour");
                Picture("fort-arm");CheckSlot(1,0);CheckSlot(2,1);
                Test(g.CurrentRig(4).Left.Grade==3&&g.CurrentRig(4).Right.Grade==3,"research improves fist and gun");
                CheckSlot(1,3);CheckSlot(2,2);CheckSlot(4,2);
                Test(g.CurrentRig(4).Crown==default&&g.CurrentRig(4).Main==default,"no hidden roof or centre");
                Click(-729,77);Picture("fort-rotated");CheckSlot(1,0);
                Test(g.CurrentRig(4).Left.Grade==3&&g.CurrentRig(4).Right.Kind==2,"tech levels survive arm swap");
            }
            Back();Open(3);Select(1);Option(3);Picture("wing");
            before=g.TeamCredits;Buy();Buy();
            Test(g.TeamCredits==before&&g.CurrentRig(3).Left.Grade==3&&g.CurrentRig(4).Crown.Grade==(east?3:1),
                "free installation, combat technology across all active mounts");
            CheckSlot(2,3);
            Test(g.TeamCredits==before&&g.CurrentRig(3).Right.Grade==3,"same technology on opposite wing");
            Select(2);Option(0);Buy();
            Test(g.CurrentRig(3).Right.Kind==0&&g.TeamCredits==before,"free removal");
            Back();Open(0);Select(2);Option(1);Picture("fast");
            Back();Test(g.garageOpen&&g.bench==0,"back to garage");
            Start();Supply();Keys('T','P','G','8');
            var frame=g.home;
            var target=g.rival;
            var pilot=g.Bots.First(x=>!x.Enemy&&x.Alive&&x.Role!=3);
            // Exercise the real emitters at a clear, level line on each map.
            var origin=Strongholds.Approach(east);
            frame.Position=origin;
            frame.Course=east?Math.PI:0;
            frame.GearSet=new(default,new(2,2),new(1,1),default,new(2,1));
            V point=origin+Heading(frame.Course)*184;
            target.Position=point;target.Unit=2;target.Hull=245;
            foreach(var bot in g.Bots.Where(x=>x.Enemy))bot.Health=0;
            void Spin(int count)
            {
                for(int index=0;index<count;index++){g.Time+=.025;g.PodTick(frame,east,p,.025);}
            }
            Spin(40);Test(target.Hull==245,"no autonomous empty hull");
            pilot.Pilot=true;frame.Driver=pilot;
            Spin(46);
            Test(target.Hull==196&&frame.Servos[0].Burst>0&&frame.Servos[1].Burst<0,
                $"left-only hit {target.Hull} {frame.Servos[0].Burst} {frame.Servos[1].Burst}");
            var foe=g.Bots.First(x=>x.Enemy);foe.Health=100;foe.Eye=point;
            target.Unit=0;Spin(34);
            Test(foe.Health<100&&frame.Servos[1].Burst>0,$"right anti-infantry automatic HP={foe.Health} yaw={frame.Servos[1].Yaw:F3} fired={frame.Servos[1].Burst:F2}");
            Test(frame.Servos[1].Yaw<=.400001&&frame.Servos[1].Yaw>=-2.040001,"right servo stays inside physical limits");
            target.Unit=3;target.Hull=135;target.Position=point+new V(0,0,85);
            frame.GearSet=frame.GearSet with{Right=new(3,3)};
            frame.Servos[1].Reset(g.Time);Spin(45);
            Test(target.Hull<135&&frame.Servos[1].Pitch>0,"air-only pod tracks altitude");
            Start();Supply();Keys('T','N');
            var engineer=g.Bots.First(x=>!x.Enemy&&x.Role==3);
            var teamBase=g.home;
            teamBase.Tower=150;teamBase.TowerTier=1;
            var site=Strongholds.Core(east)+new V(east?-125:125,0,64.03);
            engineer.Eye=site;
            void Assign()
            {
                engineer.Project=new Work(Purchase.Tower,0,site);
                engineer.WorkLimit=g.Time+15;engineer.HitUntil=0;
                engineer.WorkTime=0;
            }
            Assign();
            g.BuildAsEngineer(engineer,5);
            Test(g.WorkProgress(engineer)==50&&g.Snapshot().Scores.Any(x=>x.ProjectPercent==50),"visible engineer and progress");
            g.Command('N');
            g.BuildAsEngineer(engineer,.025);
            Test(g.WorkProgress(engineer)<0&&g.TeamCredits==5000,"disable engineer cancels unpaid work");
            g.Command('N');Assign();g.BuildAsEngineer(engineer,2);
            Test(g.WorkProgress(engineer)==70,"resumed foundation retains previous labour");
            teamBase.Funds.Cash=4500;
            g.BuildAsEngineer(engineer,3);
            Test(g.TeamCredits==5000&&teamBase.TowerTier==1,"reserve protected on completion");
            teamBase.Funds.Cash=0;Assign();
            g.BuildAsEngineer(engineer,10);
            Test(teamBase.TowerTier==2&&g.TeamCredits==4200&&teamBase.Funds.Entries[0].Worker==engineer.Id,
                "paid engineer identified in ledger");
            Start();
            Keys('T');
            Test(!g.autoEconomy&&!g.home.HQ.Engineers&&g.home.HQ.AutoCrew,"manual HQ keeps pilot service");
            Click(525,282);Click(522,-362);
            Test(g.home.HQ.Engineers&&!g.autoEconomy,"engineers independent");
            Click(194,-369);
            Test(!g.home.HQ.AutoCrew&&g.home.HQ.Engineers,"crew independent");
            Wait(4);
            Test(g.home.Pickup==null&&g.home.Driver==null&&g.home.Position==g.home.Launch,"idle hold");
            Keys('P');
            Wait(5);
            Test(g.home.HQ.AutoCrew&&(east?g.home.Autonomous&&g.home.Driver==null&&g.home.Travel>0:
                g.home.Driver!=null&&g.home.Driver.Role!=3),"crew service during manual budget with hangar open");
            Picture("pilot");

            // Exercise the same mouse actions used in both hosts. The quick
            // recipient stays independent of a personal workshop purchase.
            void Build()=>Click(-380,-376);
            void Cancel()=>Click(-82,-260);
            void Tap(V pos)=>Click(pos.X,pos.Y);
            Start();Supply();Keys('Z');Open(tankColumn);
            Test(g.WorkshopState()!.Offer.Action==WorkshopAction.Build&&g.RecipientChoice==Delivery.Player&&
                g.nextSeat==Delivery.Crew,"workshop starts personal with quick crew selected");
            Option(2);Buy();g.Health=57;g.Armor=23;
            Picture("buy-seat");
            int paid=g.TeamCredits;
            Build();
            Test(g.Driving&&g.home.Unit==2&&!g.MenuOpen&&g.home.GearSet.Main.Kind==2&&
                g.TeamCredits==paid-Prices[8]&&g.Health==57&&g.Armor==23,"one click boards fitted chassis without healing");

            Start();Supply();g.TeamCredits=0;Open(tankColumn);Build();
            Test(g.home.Order==2&&g.home.HQ.Queue[0].Seat==Delivery.Player&&g.TeamCredits==0,"mouse order waits for funds");
            Build();Keys('B');
            Test(g.home.HQ.Queue.Count==1&&g.WorkshopState()!.Offer.Action==WorkshopAction.Pending,"repeat confirm does not cancel");
            Picture("seat-queue");
            Cancel();
            Test(g.home.Order==0&&!g.SeatPending&&g.TeamCredits==0,"unpaid order cancellation is separate");
            Build();Keys('M','M');Wait(3.1);
            Test(!g.MapOpen&&g.SeatPending&&g.Snapshot().Notice.Contains("№1"),"queued seat tracked in field");
            Supply();g.planAt=g.Time;Keys();
            Test(g.Driving&&g.home.Unit==2&&g.TeamCredits==5000-Prices[8],"queued player delivery is paid once");

            Start();Keys('T','P');g.TeamCredits=30;g.home.Power=0;Open(tankColumn);
            var missing=g.WorkshopState()!.Offer;
            Test(missing.Action==WorkshopAction.Blocked&&missing.Detail.Contains("генератор")&&
                missing.Detail.Contains("ОИ")&&missing.Detail.Contains("ВЛ")&&missing.Detail.Contains(" Э"),"show missing resources and research");
            Picture("missing");
            Build();Test(g.TeamCredits==30&&g.home.Unit==1&&!g.SeatPending,"manual HQ never charges blocked offer");
            Supply();Click(-345,-267);Build();
            Test(!g.Driving&&g.home.CallCrew&&g.home.Unit==2&&!g.home.HQ.AutoCrew,"workshop crew option");
            Wait(5);Test((east?g.home.Autonomous&&g.home.Driver==null:g.home.Driver!=null)&&
                g.WorkshopState()!.Offer.Action==WorkshopAction.Blocked,"deployed vehicle protected");
            Build();Test(!g.Driving&&(east?g.home.Autonomous:g.home.Driver!=null),"inspection cannot take control");

            Start();Supply();Open(tankColumn);Click(-82,-267);Build();
            Test(!g.Driving&&g.home.ReservedUntil>g.Time+29&&g.home.Unit==2,"workshop timed reserve");
            int afterReserve=g.TeamCredits;Keys('M');
            Tap(g.mapView.Vehicle(g.home.View(east,g.Time),g.sectors));
            Test(g.garageOpen&&g.bench==2&&g.WorkshopState()!.Offer.Action==WorkshopAction.Claim&&
                g.TeamCredits==afterReserve,"map selects parked chassis without debit");
            Picture("free-seat");Build();
            Test(g.Driving&&g.home.Unit==2&&g.TeamCredits==afterReserve,"board factory reserve at no cost");

            Start();Supply();Keys('P');g.HurtPlayer(10000,p);Wait(1.6);Keys('M');
            for(int zoom=0;zoom<=TacticalView.MaxLevel;zoom++)
            {
                V center=Strongholds.Position(east);
                g.mapView=new TacticalView(zoom,0,0).CenterAt(center);
                Keys('5');
                Tap(g.mapView.Plot(center)+new V(12,12,0));
                Test(g.deployIndex==0&&!g.garageOpen&&g.FrontView().Target==g.BaseSpawn,"HQ click at zoom "+zoom);
            }
            foreach(bool expanded in new[]{true,false})
            for(int zoom=TacticalView.MaxLevel;zoom>=0;zoom--)
            {
                g.OpenCommand();
                g.mapExpanded=expanded;
                g.mapView=new TacticalView(zoom,0,0){Expanded=expanded}.CenterAt(Strongholds.Position(east));
                var view=g.mapView;
                V icon=view.Vehicle(g.home.View(east,g.Time),g.sectors);
                Test((icon-view.Plot(Strongholds.Position(east))).Length>=32&&!view.OverBaseTag(icon,east)&&
                     (icon-view.Plot(Strongholds.Bay(east))).Length>=30&&
                     g.grid.All(c=>(icon-view.Plot(c.Point)).Length>=30)&&
                     g.sectors.All(s=>(icon-view.Plot(s.Center)).Length>=35),"starter clear of map controls");
                Tap(icon);
                Test(g.Dead&&g.garageOpen&&g.bench==1&&g.WorkshopState()!.Offer.Action==WorkshopAction.Claim,
                    "deploy map selects starter at apron "+zoom+" / "+expanded);
            }
            Build();var booked=g.awaitingSeat!;
            Test(g.Dead&&booked==g.home&&booked.Unit==1&&!g.Driving,"starter waits for deployment");
            Keys('M');Picture("seat-deploy");
            Wait(g.playerWave);
            Test(g.Driving&&g.home==booked&&!g.Dead,"starter enters on wave");

            Start();Supply();g.HurtPlayer(10000,p);Wait(1.6);Keys('M');Keys('V');Open(tankColumn);Build();
            var pending=g.home;
            Test(g.awaitingSeat==pending&&g.Dead&&g.WorkshopState()!.Offer.Action==WorkshopAction.Pending,"click during respawn reserves seat");
            Picture("seat-wait");
            g.ToggleDriver(g.Bots.First(x=>!x.Enemy&&x.Alive&&x.Role!=3));
            Test(g.awaitingSeat==pending&&pending.Pickup==null,"no pilot reassignment while booked");
            g.playerWave=45;g.Time+=32;g.planAt=g.aiAt=g.incomeAt=g.Time+40;Keys();
            Test(g.Dead&&g.awaitingSeat==pending&&pending.Driver==null&&pending.Pickup==null,"personal booking outlives fleet hold");
            Cancel();Test(g.Dead&&g.awaitingSeat==null&&pending.Unit==2&&g.TeamCredits==5000-Prices[8],"cancel only releases paid seat");

            Start();Supply();g.HurtPlayer(10000,p);Wait(1.6);Keys('M');Keys('V');Open(tankColumn);Build();
            g.ReturnPlayer(p,g.BaseSpawn,help:true);Keys();
            Test(g.Driving&&g.home.Unit==2&&g.Health==50&&g.Armor==0,"revival keeps paid seat and actual health");

            Start();Supply();g.HurtPlayer(10000,p);Wait(1.6);Keys('M');Keys('V');Open(tankColumn);Build();
            g.HitUnit(g.home,10000,false);
            Test(!g.SeatPending&&g.Dead&&g.Snapshot().Notice.Contains("потеряна"),"loss explains cancellation");
            Start();
            // A pilot walking to a parked unit on an automatic assignment can
            // yield it. An explicit assignment still needs the release command.
            Supply();var starter=g.home;
            var helper=g.Bots.First(x=>!x.Enemy&&x.Alive&&x.Role!=3);
            Test(g.SendDriver(starter,helper,true)!=east,"only a crewed vehicle can call a walking pilot");
            g.ViewVehicle(1);g.ConfirmChassis();
            Test(g.awaitingSeat==starter&&starter.Pickup==null&&!g.EnRoute(helper),"personal claim recalls automatic crew");
            Keys();Test(g.Driving&&g.home==starter,"automatic crew yielded to player");

            Start();Supply();var dispatch=g.home;
            var selected=g.Bots.First(x=>!x.Enemy&&x.Alive&&x.Role!=3);
            g.ToggleDriver(selected);g.ViewVehicle(1);
            if(east)Test(dispatch.Pickup==null&&g.WorkshopState()!.Offer.Action==WorkshopAction.Claim,
                "Collective keeps infantry on foot");
            else g.ConfirmChassis();
            if(!east)Test(g.awaitingSeat==null&&dispatch.Pickup==selected&&g.WorkshopState()!.Offer.Action==WorkshopAction.Blocked,
                "specific pilot assignment protected");
            g.CancelPickup(dispatch);dispatch.Position=Strongholds.Approach(!east);
            Test(g.WorkshopState()!.Offer.Action==WorkshopAction.Blocked,"no remote claim in the field");

            if(!east)
            {
                Start();Supply();Keys('M');
                var dropSite=new V(-1144,973,64.03);
                g.Bots.First(x=>!x.Enemy).Eye=dropSite+new V(63,-97,0);
                var pos=g.mapView.Plot(dropSite);
                g.Advance(p,new GameInput(Dx:pos.X-g.pointer.X,Dy:g.pointer.Y-pos.Y){PointerScale=1},.025);
                Keys('V','X');Open(tankColumn);Build();
                Test(g.awaitingSeat is {AirUntil:>0}&&g.home.AirUntil>g.Time&&!g.Driving,"air delivery reserves before touchdown");
                Wait(2.4);Test(!g.Driving&&g.home.Driver==null&&g.home.Pickup==null,"no boarding while airborne");
                Wait(.75);Test(g.Driving&&g.home.Unit==2&&g.home.AirUntil==0,"board on touchdown");
            }

            Start();
            // Pause planning by withholding funds. Exercise the pointer and keys.
            g.TeamCredits=0;
            Keys('K');Click(-260,-363);Keys('8');Click(-94,-362);Keys('9');
            var hq=g.home.HQ;
            Test(hq.Queue.Select(t=>(t.Unit,t.Seat)).SequenceEqual(new[]{(2,Delivery.Player),(3,Delivery.Reserve)}),"stored recipients in FIFO");
            Keys('Q','6');
            Test(hq.Queue.Count==2,"no duplicate player seat");
            Keys('Z','6','7');
            Test(hq.Queue.Count==4&&g.home.Unit==1&&hq.Queue[3].Unit==1,"order another starter");
            Open(0);Keys('F');Back();
            Picture("queue");
            Open(3);Keys('F');Back();
            Test(hq.Queue.Count==2&&hq.Queue[1].Unit==4,"cancel only middle");
            Keys('Y','3');
            Test(hq.Queue.Count==0&&g.TeamCredits==0,"treasury veto without charge");

            Start();
            g.TeamCredits=0;Keys('G','8','Q','9');
            Supply();g.Health=61;g.Armor=17;g.planAt=g.Time;
            Keys();
            var reserve=g.home;
            Test(reserve.Unit==2&&reserve.ReservedUntil>g.Time+29&&reserve.Pickup==null&&g.home.Order==3,"first ready, next pending");
            Open(0);Back();
            Test(g.home.Unit==1&&g.home.Order==3,"selection leaves queue intact");
            Wait(1.2);
            // The medic on the snow map may land a dressing tick before
            // boarding. Account only for logged aid and never for a seat bonus.
            int care=g.treatedBy>0?g.restored:0;
            Test(g.Driving&&g.home.Unit==3&&g.home.Order==0&&g.Health==61+care&&care<=6&&care%3==0&&g.Armor==17&&!g.MenuOpen,"living pilot, no free heal");
            Wait(.66);
            Test(g.Health==61+care,"field medic cannot heal through the cockpit");
            Test(g.Snapshot().Drive.Cockpit&&g.home.Driver==null&&reserve.Pickup==null&&g.TeamCredits==5000-Prices[8]-Prices[9],"single payment and crew isolation");
            Picture("flight");

            Start();
            // The test above covers a recovered pilot. Here the pilot must wait the full wave.
            g.HurtPlayer(10000,p,ending:EndEffect.Helmet);Wait(1.6);Keys('M');Supply();Keys('V','Q','8');
            Test(g.Dead&&g.awaitingSeat!=null&&g.home.Unit==2&&!g.Driving,"dead player waits");
            Picture("await");
            Wait(g.playerWave-2);
            Test(g.Dead&&!g.Driving&&g.home.Driver==null&&g.home.Pickup==null,"no early wave or crew theft");
            Wait(.7);
            Test(!g.Dead&&g.Driving&&g.home.Unit==2&&g.Health==100&&g.awaitingSeat==null,"deploy into reserved vehicle");
            Picture("cabin");

            Start();
            g.HurtPlayer(10000,p);Wait(1.6);Keys('M');Supply();Keys('V','Q','8');Open(tankColumn);Keys('F');
            Test(g.Dead&&g.awaitingSeat==null&&g.home.ReservedUntil==0&&g.home.Unit==2,"cancel boarding without deleting paid vehicle");
            Start();
            g.HurtPlayer(10000,p);Wait(1.6);Keys('M');Supply();Keys('V','Q','8');
            g.HitUnit(g.home,10000,false);
            Test(g.awaitingSeat==null&&g.home.Unit==0&&g.Dead,"lost frame releases seat");
            Start();
            g.TeamCredits=0;Keys('Q','8','Z','9');
            var old=g.home;
            g.ChangeTeam(team==Team.T?Team.CT:Team.T,p);
            Test(g.PlayerTeam!=team&&old.Order==0&&g.awaitingSeat==null&&g.nextSeat==Delivery.Crew,"handover cancels queue");

            Start();Supply();Keys('T','P','Z','6');
            var called=g.home;
            Wait(5);
            Test(!called.HQ.AutoCrew&&called.Unit==4&&(east?called.Autonomous&&called.Driver==null:
                called.Driver!=null&&called.Driver.Role!=3),"explicit order with dispatch off");
            Test(called.CallCrew==east&&called.Pickup==null,"only explicit autonomous deployment persists");

            CheckInteractiveGarage(folder,scene,prefs,id,east,report,save);
            if(east==map.Snow)
            {
                Start();
                FrameTrial.Prepare(scene,g,p,workshop:true);
                var trial=new WorkshopTrial();
                for(int step=0;step<FrameTrial.Total;step++)
                {
                    g.Advance(p,g.WorkshopControls(step),FrameTrial.Step);
                    var snap=g.Snapshot();
                    trial.Presented(snap);
                    if(step is 10 or 92 or 135 or 162 or 250)
                        save("factory-"+step+"-"+id,scene.Render(g.Time,g.RenderCamera(p),snap));
                }
                Test(trial.Fleet>0&&trial.Workshop>0&&trial.Reserved>0&&trial.Cockpit>0,
                    $"CAD trial path fleet {trial.Fleet} workshop {trial.Workshop} booked {trial.Reserved} cockpit {trial.Cockpit}");
            }
        }
    }
}
