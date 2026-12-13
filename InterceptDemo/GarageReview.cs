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
                g.home.Mask=511;g.home.Power=300;g.home.Generator=2;g.TeamCredits=5000;
            }
            void Picture(string name)=>save(name+"-"+id,scene.Render(g.Time,g.RenderCamera(p),g.Snapshot()));

            Start();Supply();Keys('T','P');
            int tankColumn=team==Team.T?2:1,fortColumn=3-tankColumn;
            void Open(int col)=>Click(-562+375*col,74);
            void Select(int slot)=>Click(-749+(slot+.5)*847/Rig.Slots[g.bench].Length,-185);
            void Option(int variant)=>Click(385,209-80*variant);
            void Buy()=>Click(474,-371);
            void Back()=>Click(-681,372);
            void CheckSlot(int slot,int type)
            {
                Select(Array.IndexOf(Rig.Slots[g.bench],slot));Option(type);
                var view=g.WorkshopState()!;
                Test(view.Choice==type&&view.Slot==slot,"socket "+slot+" preview "+type);
                int budget=g.TeamCredits;
                Buy();
                Test(g.TeamCredits==budget-view.Fee&&g.CurrentRig(g.bench).At(slot).Kind==type,"socket "+slot+" paid");
            }
            Open(tankColumn);
            Test(g.bench==2&&g.TeamCredits==5000&&g.home.Order==0&&g.home.Unit==1,"card only opens workshop");
            Option(2);Picture("tank-main");
            Test(g.TeamCredits==5000&&g.CurrentRig(2).Main.Kind==0,"preview free");
            Buy();Test(g.TeamCredits==4550&&g.CurrentRig(2).Main.Kind==2,"buy main");
            Buy();Test(g.TeamCredits==4300&&g.CurrentRig(2).Main.Grade==2,"main grade II");
            CheckSlot(1,1);CheckSlot(2,2);
            Select(2);Picture("tank-side");
            CheckSlot(4,2);Picture("tank-armor");
            int remaining=g.TeamCredits;var wanted=g.CurrentRig(2);
            Keys('G');Click(-390,-378);
            Test(g.home.Unit==2&&g.home.GearSet==wanted&&g.TeamCredits==remaining-Prices[8],"factory installs full rig");
            var deployed=g.home;
            int hp=deployed.Hull;
            g.HitUnit(deployed,100,false);
            Test(deployed.Hull==hp-82&&deployed.GearSet.Speed<1,"heavy reduces damage and speed");
            CheckSlot(4,1);
            Test(deployed.GearSet.Speed>1&&deployed.GearSet.Guard<0,"light increases speed and vulnerability");
            int before=g.TeamCredits;
            CheckSlot(4,2);
            Test(g.TeamCredits==before,"no duplicate debit");
            g.TeamCredits=0;Select(0);Buy();
            Test(deployed.GearSet.Main.Grade==2&&g.TeamCredits==0,"insufficient funds");
            Supply();Select(0);Buy();Buy();
            Test(g.TeamCredits==4500&&deployed.GearSet.Main.Grade==3&&g.WorkshopState()!.Locked,"rank cap");
            g.HitUnit(deployed,1000,false);Click(-370,-377);
            Test(g.home.Unit==2&&g.home.GearSet.Main.Grade==3&&g.home.GearSet.Right.Kind==2,"rig retained after loss");
            Back();Supply();Open(fortColumn);
            Test(g.bench==4,"heavy workshop");
            CheckSlot(1,1);CheckSlot(2,2);CheckSlot(3,3);CheckSlot(4,2);
            CheckSlot(0,1);Select(3);Picture("fort-top");
            Click(-729,77);Picture("fort-rotated");
            Select(1);Picture("fort-arm");
            Test(g.CurrentRig(4).Crown.Kind==3&&g.CurrentRig(2).Crown.Kind==0&&g.CurrentRig(2).Main.Kind==2,"independent loadouts");
            Back();Open(3);Select(1);Option(3);Picture("wing");
            Back();Open(0);Select(2);Option(1);Picture("fast");
            Back();Test(g.garageOpen&&g.bench==0,"back to garage");
            Start();Supply();Keys('T','P','G','8');
            var frame=g.home;
            var target=g.rival;
            bool east=team==Team.CT;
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
            Test(foe.Health<100&&frame.Servos[1].Burst>0,"right anti-infantry automatic");
            target.Unit=3;target.Hull=135;target.Position=point+new V(0,0,85);
            frame.GearSet=frame.GearSet with{Right=new(3,3)};
            frame.Servos[1].Reset(g.Time);Spin(45);
            Test(target.Hull<135&&frame.Servos[1].Pitch>0,"air-only pod tracks altitude");
            Start();Supply();Keys('T','N');
            var engineer=g.Bots.First(x=>!x.Enemy&&x.Role==3);
            var teamBase=g.home;
            teamBase.Tower=150;teamBase.TowerTier=1;
            var site=Strongholds.Approach(east);
            engineer.Eye=site;
            void Assign()
            {
                engineer.Project=new Work(Purchase.Tower,0,site);
                engineer.WorkLimit=g.Time+15;engineer.HitUntil=0;
                engineer.WorkTime=0;
            }
            Assign();
            g.BuildAsEngineer(engineer,1.6);
            Test(g.WorkProgress(engineer)==50&&g.Snapshot().Scores.Any(x=>x.ProjectPercent==50),"visible engineer and progress");
            g.Command('N');
            g.BuildAsEngineer(engineer,.025);
            Test(g.WorkProgress(engineer)<0&&g.TeamCredits==5000,"disable engineer cancels unpaid work");
            g.Command('N');Assign();g.BuildAsEngineer(engineer,1.6);
            teamBase.Funds.Cash=4500;
            g.BuildAsEngineer(engineer,1.6);
            Test(g.TeamCredits==5000&&teamBase.TowerTier==1,"reserve protected on completion");
            teamBase.Funds.Cash=0;Assign();
            g.BuildAsEngineer(engineer,3.2);
            Test(teamBase.TowerTier==2&&g.TeamCredits==4200&&teamBase.Funds.Entries[0].Worker==engineer.Id,
                "paid engineer identified in ledger");
            Start();
            Keys('T');
            Test(!g.autoEconomy&&!g.home.HQ.Engineers&&g.home.HQ.AutoCrew,"manual HQ keeps pilot service");
            Click(522,-362);
            Test(g.home.HQ.Engineers&&!g.autoEconomy,"engineers independent");
            Click(194,-369);
            Test(!g.home.HQ.AutoCrew&&g.home.HQ.Engineers,"crew independent");
            Wait(4);
            Test(g.home.Pickup==null&&g.home.Driver==null&&g.home.Position==g.home.Launch,"idle hold");
            Keys('P');
            Wait(5);
            Test(g.home.Driver!=null&&g.home.Driver.Role!=3&&g.home.HQ.AutoCrew,"driver enters during manual budget with hangar open");
            Picture("pilot");

            Start();
            // Pause planning by withholding funds. Exercise the pointer and keys.
            g.TeamCredits=0;
            Click(-260,-363);Keys('8');Click(-94,-362);Keys('9');
            var hq=g.home.HQ;
            Test(hq.Queue.SequenceEqual(new[]{new Ticket(2,Delivery.Player),new Ticket(3,Delivery.Reserve)}),"stored recipients in FIFO");
            Keys('Q','6');
            Test(hq.Queue.Count==2,"no duplicate player seat");
            Keys('Z','6','7');
            Test(hq.Queue.Count==3&&g.home.Unit==1,"third order and inspect active chassis");
            Picture("queue");
            Keys('9');
            Test(hq.Queue.Count==2&&hq.Queue[1].Unit==4,"cancel only middle");
            Keys('Y','3');
            Test(hq.Queue.Count==0&&g.TeamCredits==0,"treasury veto without charge");

            Start();
            g.TeamCredits=0;Keys('G','8','Q','9');
            Supply();g.Health=61;g.Armor=17;g.planAt=g.Time;
            Keys();
            var reserve=g.home;
            Test(reserve.Unit==2&&reserve.ReservedUntil>g.Time+29&&reserve.Pickup==null&&g.home.Order==3,"first ready, next pending");
            Keys('7');
            Test(g.home.Unit==1&&g.home.Order==3,"selection leaves queue intact");
            Wait(1.2);
            Test(g.Driving&&g.home.Unit==3&&g.home.Order==0&&g.Health==61&&g.Armor==17&&!g.MenuOpen,"living pilot, no free heal");
            Test(g.Snapshot().Drive.Cockpit&&g.home.Driver==null&&reserve.Pickup==null&&g.TeamCredits==5000-Prices[8]-Prices[9],"single payment and crew isolation");
            Picture("flight");

            Start();
            g.HurtPlayer(10000,p);Wait(1.6);Supply();Keys('V','Q','8');
            Test(g.Dead&&g.awaitingSeat!=null&&g.home.Unit==2&&!g.Driving,"dead player waits");
            Picture("await");
            Wait(g.playerWave-2);
            Test(g.Dead&&!g.Driving&&g.home.Driver==null&&g.home.Pickup==null,"no early wave or crew theft");
            Wait(.7);
            Test(!g.Dead&&g.Driving&&g.home.Unit==2&&g.Health==100&&g.awaitingSeat==null,"deploy into reserved vehicle");
            Picture("cabin");

            Start();
            g.HurtPlayer(10000,p);Wait(1.6);Supply();Keys('V','Q','8','8');
            Test(g.Dead&&g.awaitingSeat==null&&g.home.ReservedUntil==0&&g.home.Unit==2,"cancel boarding without deleting paid vehicle");
            Start();
            g.HurtPlayer(10000,p);Wait(1.6);Supply();Keys('V','Q','8');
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
            Test(!called.HQ.AutoCrew&&called.Unit==4&&called.Driver!=null&&called.Driver.Role!=3,"one explicit bot with dispatch off");
            Test(!called.CallCrew&&called.Pickup==null,"single call cleared after boarding");
        }
    }
}
