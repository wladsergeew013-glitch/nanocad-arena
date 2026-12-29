namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckFieldRepairs()
    {
        int count=0,walks=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var player=new Player(scene);
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),731);
                g.RestartRound(player,true);
                g.Time=g.freezeEnds+20;g.autoEconomy=false;
                g.Bots.Clear();g.ClearMarch();
                foreach(var chassis in g.home.Vehicles.Concat(g.rival.Vehicles))chassis.Unit=0;
                V pad=g.yards[2].Point;
                player.Place(scene,Strongholds.Rear(east),0);
                g.lastEye=player.Eye;
                void Check(bool good,string action)
                {
                    if(!good)throw new InvalidOperationException($"Field repair / snow={map.Snow} east={east} / {action}");
                    count++;
                }
                Base car=g.home;
                car.Unit=car.Design=2;car.Serial=61;car.Position=pad;car.Course=0;
                car.Hull=HullCapacity(2)-50;car.Burst=-100;
                Bot Worker(int id,V eye,bool opponent=false)
                {
                    var b=new Bot{Id=id,Home=eye,Eye=eye,Health=100,IsCt=opponent?!east:east,Enemy=opponent,
                        Role=3,NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6,WorkAfter=1e6};
                    g.Bots.Add(b);
                    return b;
                }
                var worker=Worker(1,pad-new V(242,0,0));
                void Advance(int ticks)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        double dt=i%2==0?.032:.048;
                        g.Time+=dt;g.UpdateBots(player,dt,i%2==0);
                    }
                }
                // Follow the normal combat tick to a player-driven chassis.
                // This covers actor motion, hull collision and the weld effect.
                g.cabin=player;
                int start=car.Hull;
                for(int i=0;i<85&&car.Hull==start;i++)
                {
                    var old=worker.Eye;
                    Advance(1);
                    Check((worker.Eye-old).Length<10&&scene.CanOccupy(worker.Eye)&&
                        new Bounds3(car.Unit,pad,0).Depth(worker.Eye)<=0,"engineer crossed a solid");
                }
                Check(car.Hull==start+5&&worker.Eye.X-worker.Home.X>80,"could not reach driver "+worker.Eye);
                var view=g.ActorViews().Single();
                Check(view.Working&&view.RepairPoint.HasValue&&view.ProjectPercent==car.Hull*100/HullCapacity(2)&&
                    car.View(east,g.Time).RepairEngineer==worker.Id,"missing tool or driver status");
                walks++;
                // Keep his ordinary patrol destination nearby while the
                // incoming-fire timer runs. No player order is active.
                worker.Goal=worker.Eye;worker.DecideAt=g.Time+5;
                g.HitUnit(car,6,false);
                int damaged=car.Hull;
                Advance(24);
                Check(car.Hull==damaged&&car.View(east,g.Time).RepairEngineer==0,"repair under hull fire");
                worker.HitUntil=g.Time+1;
                Advance(40);
                Check(car.Hull==damaged&&g.RepairOf(worker)==null,"injured engineer kept welding");
                Advance(46);
                Check(car.Hull>damaged,"failed to resume after quiet interval");
                var foe=Worker(2,pad-new V(155,132,0),true);
                damaged=car.Hull;
                Advance(28);
                Check(car.Hull==damaged&&g.RepairOf(worker)==null,"visible threat ignored");
                g.Bots.Remove(foe);g.cabin=null;

                // Fresh worker in tool range. A low obstacle leaves clear
                // eye-to-eye visibility but shields the actual repair point.
                g.Bots.Clear();
                worker=Worker(3,pad-new V(130,0,0));
                car.Service=null;car.Hull=300;
                bool Try(double dt=.05)
                {
                    g.Time+=dt;worker.NextRepair=0;
                    return g.FieldRepair(worker,player,dt,true);
                }
                var oldWalls=scene.Shelters;
                scene.Shelters=oldWalls.Append(new ShelterWall(pad-new V(114,52,64),pad+new V(-109,52,-19),0)).ToArray();
                Check(scene.Trace(worker.Eye,pad)==1&&!Try(),"welded through low cover");
                scene.Shelters=oldWalls.Append(new ShelterWall(pad-new V(114,52,64),pad+new V(-109,52,38),0)).ToArray();
                Check(!Try(),"welded through wall");
                scene.Shelters=oldWalls;
                worker.Tasks.Add(new(pad-new V(320,0,0),true));g.BeginTask(worker);
                Check(!Try()&&worker.Priority!=null,"abandoned defense order");
                ClearTasks(worker);
                g.SetRally(pad,true,g.Bots);
                Check(!Try(),"abandoned squad rally");
                g.SetRally(null,false,g.Bots);
                var project=new Work(Purchase.Cover,0,worker.Eye,true);
                worker.Project=project;
                Check(!Try()&&worker.Project==project,"interrupted construction");
                worker.Project=null;
                g.seat=worker;Check(!Try(),"took control of peer");g.seat=null;
                Check(Try(),"unobstructed contact failed");
                var assistant=Worker(4,pad+new V(130,0,0));
                Check(!g.FieldRepair(assistant,player,.05,true),"duplicate repair claim");
                g.Bots.Remove(assistant);
                int hp=car.Hull;
                for(int i=0;i<8;i++)Try();
                car.Serial++;Try();
                Check(car.Hull==hp,"replacement inherited progress");
                car.Position+=new V(32,0,0);
                Check(!Try()&&car.Hull==hp,"remote repair after drive-off");

                car.Position=pad;car.Hull=0;
                Check(!Try()&&car.Hull==0,"revived wreck");
                car.Unit=0;
                Check(!Try(),"vacant slot");
                car.Unit=3;car.Hull=190;car.Position=pad+new V(0,0,154);
                Check(!Try(),"serviced aircraft in flight");
                car.Position=pad;car.AirUntil=g.Time+2;
                Check(!Try(),"serviced incoming vehicle");
                car.AirUntil=0;
                for(int i=0;i<10;i++)Try();
                Check(car.Hull==195,"landed aircraft");
                car.Unit=2;car.Hull=HullCapacity(2);car.Service=null;
                var sibling=new Base(g.home.HQ){Unit=2,Serial=42,Hull=HullCapacity(2)-1,Position=pad-new V(260,0,0)};
                for(int i=0;i<10;i++)Try();
                Check(sibling.Hull==HullCapacity(2)&&car.Hull==HullCapacity(2),"wrong serial or over-repair");
                Check(!Try(),"worked on full vehicle");
                car.Hull=300;
                g.Bots.Clear();
                worker=Worker(5,pad-new V(130,0,0),true);
                Check(!Try()&&car.Hull==300,"repaired enemy");
                car.Unit=sibling.Unit=0;
                g.rival.Unit=2;g.rival.Hull=240;g.rival.Position=pad;g.rival.Course=0;
                for(int i=0;i<10;i++)Try();
                Check(g.rival.Hull==245,"AI cannot repair friendly chassis");

                // A stale path to station A can point straight through its
                // low cover. The portal itself is clear on the far side.
                g.Bots.Clear();g.rival.Unit=0;
                g.TeamCredits=2500;g.home.Power=180;g.home.HQ.Metal=500;
                g.sectors[0]=new(0,g.Side,g.Side,false);g.cursor=g.sectors[0].Center;
                g.BuildShelter(1);
                Check(g.HasWall(Sector.Count,g.Side),"cover at A");
                worker=Worker(19,new V(-2656,578.5,64.03));
                var destination=new V(-2628,749,64.03);
                g.StartJob(worker,new Work(Purchase.Station,0,destination,true,1));
                worker.Path.Add(new V(-2656,748,64.03));worker.Path.Add(destination);
                worker.RepathAt=g.Time+30;
                for(int tick=0;tick<280&&!g.HasWall(Sector.StationStart,g.Side);tick++)
                {
                    var old=worker.Eye;
                    Advance(1);
                    Check(scene.CanOccupy(worker.Eye)&&(worker.Eye-old).Length<10,"wall crossing during station order");
                }
                Check(g.HasWall(Sector.StationStart,g.Side),"station stalled at "+worker.Eye);
            }
        }
        Console.WriteLine($"PASS Field repairs / {walks} approaches, {count} checks");
        return 0;
    }
}
