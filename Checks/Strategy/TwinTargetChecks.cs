namespace CadDustLab;
public sealed partial class Combat
{
    // One fleet, one model, two independent hulls. Exercise the decisions
    // and impacts that used to recover the first chassis of a given model.
    private static int CheckTwinTargets()
    {
        int cases=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                void Check(bool ok,string part)
                {
                    if(!ok)throw new InvalidOperationException($"{map.Name(UiLanguage.English)} / east={east} / {part}");
                    cases++;
                }
                var g=Range(scene,east,out var p);
                g.Time=82;
                g.rival.Unit=0;
                var first=g.home;
                var second=new Base(first.HQ){Serial=1};
                Check(first.VehicleId==1&&second.VehicleId==2,"per-team slots");
                var observer=new Bot{Id=1,IsCt=!east,Enemy=true,Health=100,WeaponId="ak47",Magazine=30,NextCallAt=1000};
                g.Bots.Add(observer);
                p.Place(scene,Strongholds.Approach(!east),0);
                first.Unit=second.Unit=1;first.Hull=second.Hull=HullCapacity(1);
                first.Autonomous=second.Autonomous=true;
                first.Course=second.Course=east?Math.PI:0;
                var dir=new V(east?-1:1,0,0);
                bool clear=false;
                for(int spot=0;spot<60&&!clear;spot++)
                {
                    V row=Strongholds.Approach(east)+new V(0,(spot%2==0?1:-1)*60*(spot/2),0);
                    second.Position=g.Ride(1,row,second.Course);
                    first.Position=second.Position-dir*245;
                    V eye=second.Position+dir*550;
                    if(!scene.TryWalk(eye,default,out eye,100)||g.FireTrace(eye,UnitCenter(second),target:second)<.999)continue;
                    observer.Eye=eye;
                    clear=true;
                }
                Check(clear,"clear infantry lane");
                var post=observer.Eye;
                void Sense(bool think)
                {
                    observer.Heading=east?Math.PI/2:-Math.PI/2;
                    observer.Goal=observer.Eye=post;
                    observer.DecideAt=observer.RepathAt=1000;
                    g.Time+=.025;
                    g.UpdateBots(p,.025,think);
                }
                Sense(true);
                Check(observer.TargetId==-1-second.VehicleId&&g.TrackedVehicle(observer)==second,"acquire second vehicle");
                g.home=second;Sense(false);g.home=first;Sense(false);
                Check(g.TrackedVehicle(observer)==second,"remember across primary vehicle changes");
                second.Serial++;
                Sense(false);
                Check(observer.TargetId==0&&g.TrackedVehicle(observer)==null,"forget replacement");
                first.Unit=second.Unit=2;first.Hull=second.Hull=HullCapacity(2);
                Sense(true);
                observer.NextCallAt=observer.NextShot=0;
                g.rival.Mask|=1<<Tech.Guidance;
                int funds=g.enemyCredits;
                Check(g.BotCall(observer,p)&&g.crates.Count==1&&g.roundsInFlight.Count==0&&
                    g.enemyCredits==funds-CallRules.Price(1),"pay once for a pod, no immediate projectile");
                var pod=g.crates[0];
                Check(pod.Launcher&&pod.Source==observer.Id&&pod.East==observer.IsCt&&
                    g.AwaitTube(observer)&&!observer.HasTube,"wait for own launcher");
                g.Time=pod.Ready;
                Check(!g.AwaitTube(observer)&&observer.HasTube,"pick up after landing");
                Check(g.BotCall(observer,p)&&g.roundsInFlight.Count==1&&g.roundsInFlight[0].Tracking==second&&
                    !observer.HasTube&&g.enemyCredits==funds-CallRules.Price(1),"fire at second hull, no repeat cost");
                for(int i=0;i<34;i++){g.Time+=.025;g.TickRounds(p,.025);}
                Check(first.Hull==HullCapacity(2)&&second.Hull==HullCapacity(2)-270,"paid missile impact");

                // Individual map order and the matching route in the snapshot.
                var captain=first.Driver=new Bot{Id=2,IsCt=east,Pilot=true,Health=100};
                var mate=second.Driver=new Bot{Id=3,IsCt=east,Pilot=true,Health=100};
                g.Bots.Add(captain);g.Bots.Add(mate);
                V idle=first.Destination;
                g.MapOpen=true;g.direct=true;g.Pick(mate);
                g.cursor=Strongholds.Approach(!east);g.GiveOrder('E');
                Check(g.RideOf(mate)==second&&second.Destination==mate.Priority&&first.Destination==idle&&
                    captain.Priority==null,"individual map order");
                second.Route.Add(second.Destination);
                var view=g.Snapshot().OtherVehicles.Single(v=>v.East==east&&v.VehicleId==second.VehicleId);
                Check(view.PilotId==mate.Id&&view.CourseLine is {Length:1} route&&route[0]==second.Destination,"individual pilot and route");

                var h=Range(scene,east,out var pilot);
                h.home.Unit=0;
                var decoy=h.rival;
                var plane=new Base(decoy.HQ){Serial=1};
                decoy.Unit=plane.Unit=3;decoy.Hull=plane.Hull=HullCapacity(3);
                plane.Position=new(888,1610,1000);decoy.Position=plane.Position+new V(330,0,0);
                var forward=new V(0,1,0);
                V origin=h.lastEye=UnitCenter(plane)-forward*930;
                h.lastYaw=h.lastPitch=0;
                var sight=new CameraPose(origin,0,0);
                var hit=h.Focus(origin,UnitCenter(plane));
                Check(hit.Kind==ContactKind.Unit&&hit.Vehicle==plane&&hit.Index==plane.VehicleId,"pilot reticle");
                var solid=h.FirstSolid(origin,UnitCenter(plane),h.Side);
                Check(solid.Vehicle==plane&&solid.Id==plane.VehicleId,"physical contact");
                h.home.Mask|=1<<Tech.Guidance;
                void Acquire()
                {
                    h.ClearSight();
                    for(int i=0;i<54;i++)h.AimTube(sight,.025,i==0);
                    Check(h.focus==plane&&h.ScopeView().Lock==1,"full scope lock on second aircraft");
                }
                Acquire();
                // Both are visible in the scope. A slightly better angle for
                // the first slot must not steal an established lock.
                V oldPlane=plane.Position,oldDecoy=decoy.Position;
                plane.Position=oldPlane+new V(244,1290,0);
                decoy.Position=oldPlane+new V(-46,785,0);
                h.AimTube(sight,.025,false);
                Check(h.focus==plane&&h.ScopeView().Lock==1,"visible crossing keeps acquired target");
                plane.Position=oldPlane;decoy.Position=oldPlane-forward*380;
                h.AimTube(sight,.025,false);
                Check(h.focus==decoy&&h.focusTime<.03,"physical obstruction starts a fresh lock");
                decoy.Position=oldDecoy;Acquire();
                h.ShootTube(origin,forward);
                Check(h.roundsInFlight.Single().Tracking==plane,"guide on second aircraft");
                for(int i=0;i<45;i++){h.Time+=.025;h.TickRounds(pilot,.025);}
                Check(h.rocketHit.Kind==MossTarget.Hull&&h.rocketHit.Target==plane.VehicleId&&
                    plane.Unit==0&&plane.Hull==0&&decoy.Hull==HullCapacity(3),"guided impact and report");
                plane.Unit=3;plane.Hull=HullCapacity(3);plane.Serial++;plane.AirUntil=0;plane.Position=new(888,1610,1000);
                Acquire();
                plane.Serial++;
                h.AimTube(sight,.025,false);
                Check(h.focusTime<.03,"factory replacement cannot inherit partial lock");
                Acquire();h.ShootTube(origin,forward);
                plane.Serial++;h.Time+=.025;h.TickRounds(pilot,.025);
                Check(!h.roundsInFlight.Single().Guided,"replacement cannot inherit missile");

                // The first craft is parked, then passes closer to the launcher.
                // Neither the ongoing lock nor a flying missile should switch.
                var gun=h.home;
                gun.Unit=3;gun.Hull=HullCapacity(3);
                gun.Position=plane.Position-forward*720;
                gun.NextAttack=gun.Azimuth=gun.Elevation=0;
                gun.Assignment=-1;gun.Module=0;
                h.cabin=pilot;h.entryEnds=0;h.PilotConfig.Selected=0;
                V camera=UnitCenter(gun)+new V(0,0,45);
                h.chase=new(camera,0,Math.Asin((UnitCenter(plane)-camera).Unit.Z));
                for(int i=0;i<60&&plane.Hull==HullCapacity(3);i++)
                {h.Time+=.025;h.TrackView(new GameInput(Fire:true),.025);}
                Check(plane.Hull<HullCapacity(3)&&decoy.Hull==HullCapacity(3),"pilot fires on second aircraft");
                h.cabin=null;gun.NextAttack=0;
                decoy.Position=decoy.Position with{Z=64};
                h.lastEye=plane.Position-forward*380;
                h.ConfigureProduction(gun,east);
                Check(gun.Module==3,"factory notices second aircraft");
                void AntiAir()
                {
                    h.Time+=.025;
                    h.TurnHead(gun,.025);h.SkyTick(gun,decoy,.025);
                }
                for(int i=0;i<200&&gun.Lock<.4;i++)AntiAir();
                Check(gun.Lock>=.4&&gun.LockedPlane==plane,"anti-air lock on flying target");
                decoy.Position=gun.Position+new V(310,320,0);
                AntiAir();
                Check(gun.Lock>=.4&&gun.LockedPlane==plane,"closer target does not steal lock");
                for(int i=0;i<60&&gun.Seeker==null;i++)AntiAir();
                Check(gun.Seeker!=null&&gun.LockedPlane==plane,"anti-air launch");
                var missile=h.Snapshot().Economy.Home;
                Check(missile.Seeker is {} at&&missile.SeekerAxis.Dot((UnitCenter(plane)-at).Unit)>.999,
                    "visible missile faces locked aircraft");
                plane.Serial++;AntiAir();
                Check(gun.Seeker==null&&gun.LockedPlane==null,"discard obsolete anti-air launch");
                decoy.Position=decoy.Position with{Z=64};
                int before=plane.Hull=HullCapacity(3);
                for(int i=0;i<300&&plane.Hull==before;i++)AntiAir();
                Check(plane.Hull<before&&decoy.Hull==before,"anti-air reacquisition and impact");

                // Fill every persistent slot, including spent walker and tank
                // slots. Include the dedicated superheavy in each fleet.
                foreach(var team in new[]{h.home,h.rival})
                {
                    while(team.Vehicles.Count<19)_=new Base(team.HQ);
                    foreach(var v in team.Vehicles)
                    {
                        v.Unit=v.VehicleId==19?Titan.Model(team==h.home?east:!east):
                            v.VehicleId<=2?1:v.VehicleId is >=14 and <=16?3:0;
                        v.Hull=v.Unit==0?0:HullCapacity(v.Unit);
                    }
                }
                var fleet=h.Snapshot();
                Check(fleet.OtherVehicles.Length==36&&FolderMatch.ValidFleet(fleet),"P2 maximal fleet snapshot");
                var invalid=fleet.OtherVehicles.ToArray();
                invalid[0]=fleet.Economy.Home;
                Check(!FolderMatch.ValidFleet(fleet with{OtherVehicles=invalid}),"P2 duplicate slot rejected");
                invalid[0]=fleet.OtherVehicles[0] with{Unit=Titan.Model(!fleet.OtherVehicles[0].East)};
                Check(!FolderMatch.ValidFleet(fleet with{OtherVehicles=invalid}),"P2 foreign superheavy rejected");
                invalid[0]=fleet.OtherVehicles[0] with{Unit=Titan.Model(fleet.OtherVehicles[0].East)};
                Check(!FolderMatch.ValidFleet(fleet with{OtherVehicles=invalid}),"P2 duplicate superheavy rejected");
                invalid[0]=fleet.Economy.Home with{VehicleId=20};
                Check(!FolderMatch.ValidFleet(fleet with{OtherVehicles=invalid}),"P2 invalid slot rejected");
            }
        }
        Console.WriteLine($"PASS {cases} duplicate vehicle targeting, pilot orders and fire checks");
        return 0;
    }
}
