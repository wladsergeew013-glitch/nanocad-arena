using System.Drawing.Imaging;
using System.Text.Json;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void FoundryReview(string folder)
    {
        using var bitmap=new Bitmap(1280,720);
        using var g=Graphics.FromImage(bitmap);
        Combat.CheckFoundry(folder,(name,shot)=>{
            canvas.Paint(g,shot,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
    }
}
public sealed partial class Combat
{
    internal static void CheckFoundry(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        var scene=Scene.Load(ArenaDefinition.Foundry);
        List<string> passed=new();
        void Test(bool ok,string task)
        {
            if(!ok)throw new InvalidOperationException("Foundry / "+task);
            passed.Add(task);
        }
        (Combat,Player) NewMatch(Team team,int count,int seed=16044)
        {
            var p=new Player(scene);
            var g=new Combat(scene,true,null,seed);
            g.RestartRound(p);g.ChangeTeam(team,p);g.SetBotCount(count,p);g.CloseMenu();
            return (g,p);
        }

        // Two sides and a single observer. Hide a moving target between radar sweeps.
        foreach(var team in new[]{Team.T,Team.CT})
        {
            var (g,p)=NewMatch(team,1);
            var target=g.Bots.Single();
            var center=BombSite.Area(0).Center;
            g.Time=12;p.Place(scene,center-new V(85,0,0),Math.PI*.5);g.lastEye=p.Eye;g.lastYaw=p.Yaw;
            target.Eye=center+new V(65,0,0);g.carrier=target.IsCt?0:target.Id;g.TrackCharge(p);
            g.lastPitch=1.28;g.ReportSight();
            Test(g.BombView().Sightings.Length==0,"outside camera pitch "+team);
            g.Time+=.15;g.lastPitch=0;g.ReportSight();
            var first=g.BombView();
            Test(first.Sightings.Length==1&&first.Sightings[0].Visible&&first.State==ChargeState.Carried,"initial "+team);
            var known=target.Eye;
            target.Eye=BombSite.Area(1).Center;g.TrackCharge(p);
            Test(g.BombView().Sightings.Single().Position==known,"between sweeps "+team);
            g.Time+=.15;g.ReportSight();
            var lost=g.BombView();
            Test(!lost.Sightings.Single().Visible&&lost.Sightings.Single().Position==known&&first.Sightings.Single().Visible,"stationary trace and immutable snapshot "+team);
            if(team==Team.CT)
            {
                Test(lost.State==ChargeState.LastSeen&&lost.Marker==known&&lost.ReportedSite==0,"last report");
                g.progress=.5;Test(g.BombView().Progress==0,"private progress");g.progress=0;
                g.Handle('M');save("last-seen",scene.Render(g.Time,p.Camera,g.Snapshot()));g.Handle('M');
                save("foundry-radar",scene.Render(g.Time,p.Camera,g.Snapshot() with {Notice=""}));
            }
            g.Time+=1.9;g.ReportSight();
            Test(g.BombView().Sightings.Length==0,"expire contact "+team);
            g.Time+=2;g.ReportSight();
            if(team==Team.CT)Test(g.BombView().Marker==null&&g.alertSite<0,"expire alert");
            g.Health=0;target.Eye=known;g.Time+=.25;g.ReportSight();
            Test(g.BombView().Sightings.Length==0,"no report from spectator "+team);
            g.RestartRound(p);
            Test(g.BombView().Sightings.Length==0&&g.reportState==ChargeState.Unknown,"round reset "+team);
        }
        {
            var (g,p)=NewMatch(Team.T,9);
            g.Time=12;
            V spot=BombSite.Area(1).Center+new V(64,-45,0);
            p.Place(scene,spot);spot=p.Eye;g.lastEye=p.Eye;
            g.carrier=0;g.TrackCharge(p);
            g.Health=0;g.TrackCharge(p);
            Test(g.BombView().State==ChargeState.Dropped&&g.BombView().Marker==spot,"dropped marker");
            g.RefreshOrders();
            var recover=g.Bots.Single(b=>b.Duty==Assignment.Recover);
            recover.Eye=spot;g.TrackCharge(p);g.RefreshOrders();
            Test(g.BombView().Carrier==recover.Id&&recover.Duty==Assignment.Carry,"recovered");
            for(int i=0;i<101;i++){g.Time+=.025;g.UpdateBomb(p,.025,false,4,5);}
            var planted=g.BombView();
            Test(planted.Site==1&&planted.State==ChargeState.Planted&&planted.Marker is {} actual&&(actual-spot).Length<.1,"precise marker");
            Test(g.Bots.Where(b=>b.IsCt).All(b=>b.Duty==Assignment.Retake&&b.AssignedSite==1),"all retake");
            g.ChangeTeam(Team.CT,p);
            Test(g.BombView().Marker==planted.Marker&&g.BombView().Sightings.Length==0,"armed switch");
            g.Health=100;p.Place(scene,spot-new V(116,0,0),Math.PI/2);g.lastEye=p.Eye;
            g.Handle('M');save("planted",scene.Render(g.Time,p.Camera,g.Snapshot() with{Notice=""}));
        }
        {
            var (g,p)=NewMatch(Team.CT,11);
            g.Time=10;
            Bot[] guards=g.Bots.Where(b=>b.IsCt).ToArray();
            Test(guards.Any(b=>b.Duty==Assignment.Reserve)&&guards.Select(b=>b.AssignedSite).Distinct().Count()==3,"split and reserve");
            var owner=g.Bots.Single(b=>b.Id==g.carrier);
            foreach(int site in new[]{0,1})
            {
                var point=BombSite.Area(site).Center;
                g.lastEye=point-new V(70,0,0);g.lastYaw=Math.PI*.5;
                owner.Eye=g.lastCharge=point;
                g.Time+=.15;g.ReportSight();g.RefreshOrders();
                Test(guards.All(b=>b.Duty!=Assignment.Rotate),"wait for report "+site);
                g.Time+=.4;g.RefreshOrders();
                Test(guards.Any(b=>b.Duty==Assignment.Rotate&&b.AssignedSite==site)&&guards.Any(b=>b.AssignedSite==1-site),"react after report "+site);
                owner.Eye=g.lastCharge=owner.Home;
                g.Time+=4;g.ReportSight();g.RefreshOrders();
                Test(g.alertSite<0&&guards.Any(b=>b.Duty==Assignment.Reserve)&&guards.All(b=>b.Duty!=Assignment.Rotate),"withdraw stale report "+site);
            }
            g.Time+=.5;
            g.Equip(Kits["knife"],false);
            Test(g.MaxSpeed==BladeSpeed&&Math.Abs(g.nextShot-g.Time-SwitchDelay)<.00001,"shared switch delay");
            g.Advance(p,new GameInput(Forward:1,Walk:true),.025);Test(!g.Sprinting,"no sprint");
        }
        {
            var (g,p)=NewMatch(Team.T,9);
            g.RecordMatches("foundry-test",Path.Combine(folder,"test-journal"));
            g.RestartRound(p,true);
            Test(g.Bots.All(b=>b.Wallet==g.Money&&b.ReserveAmmo==Stock(Kits[b.WeaponId]))&&g.Money==OpeningBudget,"opening stock");
            var ally=g.Bots.Last(b=>!b.Enemy);
            var foe=g.Bots.First(b=>b.Enemy);
            g.PayBot(ally,EliminationPay);g.Award(EliminationPay,"устранение");
            g.FinishRound(p,1);Test(ally.Wallet==g.Money&&foe.Wallet==OpeningBudget+1450,"round and elimination parity");
            int before=g.Money;g.RestartRound(p);
            var spec=Kits[ally.WeaponId];
            Test(spec.Category>1&&g.Buy(spec)&&g.Reserve==ally.ReserveAmmo&&g.Money==before-spec.Price&&ally.Wallet==g.Money-(ally.Vest>0?VestPrice:0),$"same model price and ammo {spec.Id} {before} {g.Money} {ally.Wallet} {ally.Vest} {g.Reserve} {ally.ReserveAmmo}");
            foe.Vest=100;g.Armor=100;g.Time=g.freezeEnds+1;
            g.Damage(foe,20,true,foe.Eye);
            g.HurtPlayer(20,p,foe.Eye,Balance.Impact(g.Weapon));
            Test(g.Health==foe.Health&&g.Armor==foe.Vest&&g.Health==90,"same vest");
            int wallet=foe.Wallet;foe.WeaponId="usp";
            g.AddDrop("galil",foe.Eye,0,12,17,0);
            g.Scavenge(foe);
            Test(foe.WeaponId=="galil"&&foe.Magazine==12&&foe.ReserveAmmo==17&&foe.Wallet==wallet,"defender pickup");
            g.SampleReview(true);
            var pending=g.journal;g.EndRecording();
            Test(pending!=null&&pending.WaitForWrite(10000),"journal closed");
            var file=Directory.GetFiles(Path.Combine(folder,"test-journal"),"*.html").MaxBy(File.GetLastWriteTimeUtc)
                ??throw new InvalidOperationException("No test journal was written");
            Test(File.ReadLines(file).Last().Contains("lost=0</script></body></html>"),"journal footer and queue");
            var saved=File.ReadLines(file).First(l=>l.StartsWith("<script>frames.push("));
            using var frame=JsonDocument.Parse(saved["<script>frames.push(".Length..^")</script>".Length]);
            var row=frame.RootElement;
            Test(row.GetProperty("orders").GetArrayLength()==9&&row.GetProperty("events").GetArrayLength()>=30,"orders and ledger in test journal");
        }
        // Real pathfinding in the unmodified level. The local defender stays at spawn.
        var runs=new List<object>();int plants=0,crossed=0;
        foreach(int seed in new[]{16044,38211,74830})
        foreach(int count in new[]{1,7,11,15})
        {
            var (g,p)=NewMatch(Team.CT,count,seed);
            g.SwitchSides=false;g.RoundLimit=7;
            for(int index=0;index<4;index++)
            {
                if(index>0)g.RestartRound(p);
                bool dry=index<2;
                int plan=g.destination;
                double stamp=g.freezeEnds,first=-1,report=-1,react=-1,enter=-1,plant=-1;
                int site=-1,reportZone=-1,responding=-1;
                string outcome="none";
                double from=-1;
                bool capture=seed==16044&&count==11&&index==0;
                bool blade=false,passage=false;
                for(int tick=0;tick<5200&&g.RoundResult.Length==0;tick++)
                {
                    if(dry)foreach(var b in g.Bots)b.NextShot=double.PositiveInfinity;
                    g.Advance(p,default,.025);
                    if(!g.CanFight)continue;
                    double age=Math.Round(g.Time-stamp,3);
                    if(first<0&&g.sightings.Any(s=>s.Visible))first=age;
                    if(report<0&&g.alertSite>=0){report=age;reportZone=g.alertSite;}
                    if(report>=0&&react<0&&g.Bots.FirstOrDefault(b=>b.IsCt&&b.Alive&&b.Duty==Assignment.Rotate&&b.AssignedSite==reportZone) is {} who)
                    {
                        react=age;responding=who.Id;
                        from=Math.Round((who.Eye-BombSite.Area(reportZone).Center).Length);
                    }
                    if(capture&&react>=0&&age-react>.85)
                    {
                        save("foundry-roles",scene.Render(g.Time,p.Camera,g.Snapshot() with {Score=true}));
                        g.Handle('M');save("foundry-routes",scene.Render(g.Time,p.Camera,g.Snapshot()));g.Handle('M');
                        capture=false;
                    }
                    if(react>=0&&enter<0&&outcome=="none")
                    {
                        var unit=g.Bots.First(b=>b.Id==responding);
                        if(!unit.Alive)outcome="lost";
                        else if(unit.AssignedSite!=reportZone)outcome="reassigned";
                        else if((unit.Eye-BombSite.Area(reportZone).Center).Length<430)
                        {enter=age;outcome="arrived";}
                    }
                    if(g.armed>=0&&plant<0){plant=age;site=g.armed;plants++;}
                    blade|=g.Bots.Any(b=>b.RunningBlade);
                    passage|=g.Bots.Any(b=>!b.IsCt&&b.Eye.X>2390&&b.Eye.Y>480&&b.Eye.Y<879);
                }
                if(outcome=="none"&&react>=0)outcome="round-ended";
                if(passage)crossed++;
                if(dry&&plant<0&&g.carrier>0)
                {
                    var owner=g.Bots.First(b=>b.Id==g.carrier);
                    File.AppendAllText(Path.Combine(folder,"stalls.txt"),$"{count} {index} {owner.Eye.X},{owner.Eye.Y} {owner.Goal.X},{owner.Goal.Y} {owner.Waypoint}/{owner.Path.Count} {owner.TargetId} {g.progress}\n");
                }
                runs.Add(new{seed,count,index,plan,dry,first,report,react,responding,from,enter,outcome,plant,site,blade,passage,end=g.RoundResult});
            }
        }
        Test(plants>=24&&crossed>0,"plant and traversal");
        // Even rosters. The observer never occupies the floor or reveals a target.
        var scrims=new List<object>();
        foreach(int perSide in new[]{4,6})
        foreach(int seed in new[]{16044,38211,74830,81591})
        {
            var (g,p)=NewMatch(Team.CT,perSide*2,seed);
            g.SwitchSides=false;g.RoundLimit=7;
            for(int i=0;i<32&&g.Bots.Count(b=>b.IsCt)!=perSide;i++)g.BalanceBots();
            Test(g.Bots.Count(b=>b.IsCt)==perSide,"even teams "+perSide+" seed "+seed);
            for(int round=1;round<=4;round++)
            {
                g.RestartRound(p,round==1);g.Health=0;g.Observer.Begin(p.Camera,g.Bots);
                int prior=g.CtWins,priorT=g.TWins;double plant=-1,first=-1;
                for(int tick=0;tick<5200&&g.RoundResult.Length==0;tick++)
                {
                    g.Advance(p,default,.025);
                    if(g.armed>=0&&plant<0)plant=Math.Round(g.Time-g.freezeEnds,2);
                    if(g.sightings.Length>0&&first<0)first=Math.Round(g.Time-g.freezeEnds,2);
                }
                if(g.CtWins+g.TWins!=prior+priorT+1||!g.Dead)throw new InvalidOperationException("Unresolved bot match");
                scrims.Add(new{perSide,seed,round,first,plant,site=g.armed,defense=g.CtWins>prior,duration=Math.Round(g.Time-g.freezeEnds,2),
                    survivorsT=g.Bots.Count(b=>!b.IsCt&&b.Alive),survivorsCT=g.Bots.Count(b=>b.IsCt&&b.Alive)});
            }
        }
        File.WriteAllText(Path.Combine(folder,"foundry.json"),JsonSerializer.Serialize(new{passed,plants,crossed,runs,scrims},new JsonSerializerOptions{WriteIndented=true}));
    }
}
