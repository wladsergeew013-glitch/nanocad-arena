using System.Reflection;
using System.Text.Json;
using CadDustLab;

internal static class GroupChecks
{
    private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    private static void Put(object obj,string name,object value)
    {
        if(obj.GetType().GetField(name,Flags) is {} f)f.SetValue(obj,value);
        else obj.GetType().GetProperty(name,Flags)!.SetValue(obj,value);
    }
    private static object Read(object obj,string name)=>obj.GetType().GetField(name,Flags) is {} f
        ?f.GetValue(obj)!:obj.GetType().GetProperty(name,Flags)!.GetValue(obj)!;
    private static void Invoke(Combat game,string name,params object[] args)=>typeof(Combat).GetMethod(name,Flags,null,args.Select(a=>a.GetType()).ToArray(),null)!.Invoke(game,args);
    // Same inputs and state checks against both the desktop executable and the
    // compiled nanoCAD assembly. Reflection sets up the scene, without new game cheats.
    public static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"groups-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                string id=(map.Snow?"snow":"port")+(east?"-east":"-west");
                var p=new Player(scene);
                var g=new Combat(scene,true);
                g.RestartRound(p,true);
                if(east)g.ChangeTeam(Team.CT,p);
                Put(g,"Time",12d);Put(g,"planAt",1000d);Put(g,"aiAt",1000d);
                g.Bots.Clear();
                object b=Read(g,"home"),enemy=Read(g,"rival");
                Put(enemy,"Unit",0);
                var origin=Strongholds.Approach(east) with{Z=115};
                var along=new V(east?-1:1,0,0);
                var rig=new Rig(new(2,3),new(1,2),new(2,1),default,new(2,1));
                Put(b,"Unit",3);Put(b,"Hull",135);Put(b,"GearSet",rig);
                Put(b,"Course",east?Math.PI:0d);Put(b,"Azimuth",east?Math.PI:0d);
                Put(b,"Position",origin);Put(b,"NextAttack",0d);
                Invoke(g,"BeginDrive",p);
                void Check(bool ok,string part)
                {
                    if(!ok)throw new InvalidOperationException(id+" / "+part+" / "+g.Snapshot().Drive);
                    report.WriteLine("OK "+id+" / "+part);
                }
                void Aim(double angle=0,double pitch=0)
                {
                    Put(g,"orbit",angle);Put(g,"drivePitch",pitch-.12);
                    Invoke(g,"SyncCamera");
                }
                void Track(GameInput input=default,int n=1)
                {
                    for(int i=0;i<n;i++)
                    {
                        Put(g,"Time",g.Time+.025);
                        Invoke(g,"TrackView",input,.025);
                    }
                }
                void Pulse(int n)
                {
                    for(int i=0;i<n;i++)
                    {
                        Put(g,"Time",g.Time+.025);
                        Invoke(g,"PodTick",b,east,p,.025);
                    }
                }
                void Save(string key)
                {
                    var snap=g.Snapshot();
                    var f=scene.Render(g.Time,g.RenderCamera(p),snap);
                    Check(f.Labels.Any(x=>x.Text.Contains("ГРУППА"))&&
                        f.Labels.Any(x=>x.Text.Contains("Пулемёт"))&&f.Labels.Any(x=>x.Text.Contains("Импульс"))&&
                        f.Labels.Any(x=>x.Text.Contains("ИМПУЛЬС")||x.Text.Contains("ПУЛЕМЁТ")),
                        "cockpit and chase labels "+key);
                    save("groups-"+id+"-"+key,f);
                }
                var fire=new GameInput(Fire:true);
                var both=new GameInput(Aim:true){Middle=true};
                Invoke(g,"BlockPilotButtons",both);
                Track(both);
                Check(g.Snapshot().Trails.Length==0,"entry blocks both wings");
                Put(g,"entryEnds",0d);Aim();Track(both,8);
                Check(g.Snapshot().Trails.Length==0,"held on entry until released");
                Track();
                g.Advance(p,new GameInput(Actions:new int[]{'X','Z'}),.025);
                Check(g.Snapshot().Drive.Groups is {Selected:1,Manual:true},"X Z via frame input");
                Aim();
                var eye=g.RenderCamera(p).Eye;
                var bot=new Combat.Bot{Id=8,Enemy=true,IsCt=!east,Health=100,Eye=eye+along*176+new V(0,0,12),NextShot=999};
                g.Bots.Add(bot);
                Track(default,12);
                Check(g.Snapshot().Drive.Sight.State==DriveTracking.Ready,"left follows view");
                Pulse(24);
                Check(bot.Health==100,"manual disables automatic support");
                Track(fire with{Middle=true});
                var shot=g.Snapshot();
                Check(bot.Health<100&&shot.Trails.Length==1&&shot.Drive.Groups.Left.Wait>.39&&
                    shot.Drive.Ready==0&&shot.Economy.Home.Pods.Left.Pulse>0,"LMB + MMB single upgraded contact");
                double loss=100-bot.Health;
                Track(fire,4);
                Check(bot.Health==100-loss&&g.Snapshot().Trails.Length==1,"independent cooldown");
                g.Handle('X');Track(default,10);
                Check(g.Snapshot().Drive.Groups.Selected==2&&g.Snapshot().Drive.Sight.State==DriveTracking.WrongTarget,
                    "incompatible target indication");
                Track(fire);Check(bot.Health==100-loss,"incompatible target intact");
                g.Handle('X');Check(g.Snapshot().Drive.Groups.Selected==0,"skip empty upper slot");
                g.Handle('4');Check(g.Snapshot().Drive.Groups.Selected==0,"empty direct selection");
                g.Handle('2');Track(default,6);
                bot.Eye=eye+along*426;Track(default,6);
                Check(g.Snapshot().Drive.Sight.State==DriveTracking.Ready,"flyer pod reaches beyond scout range");
                // A manual ground shot now continues past the old 350-unit cut-off.
                Put(b,"Unit",1);g.Handle('2');Aim();
                bot.Eye=g.RenderCamera(p).Eye+along*426;Track(fire,6);
                Check(g.Snapshot().Drive.Sight.State==DriveTracking.Ready&&bot.Health==100-loss*2,"scout side gun reaches beyond old cutoff");
                bot.Health=100-loss;
                Put(b,"Unit",3);Aim();
                bot.Eye=eye+along*176+new V(0,0,12);
                Aim(1.2);Track(fire,4);
                Check(g.Snapshot().Drive.Sight.State==DriveTracking.Limit&&bot.Health==100-loss,"side arc");
                Aim();g.Handle('1');Track(default,10);
                Track(new GameInput{Middle=true});Track(default,12);
                Check(bot.Health==100-loss*2&&g.Snapshot().Drive.Groups.Selected==0,"MMB quick click without switch");
                g.Bots.Clear();
                Put(enemy,"Unit",2);Put(enemy,"Hull",245);
                Put(enemy,"Position",eye+along*275);
                Track(new GameInput(Aim:true));Track(default,12);
                var after=g.Snapshot();
                Check((int)Read(enemy,"Hull")<245&&after.Drive.Groups.Right.Wait>1&&after.Drive.Groups.Selected==0,
                    "RMB short tap survives rotation");
                int hp=(int)Read(enemy,"Hull");
                Track(new GameInput{RightHeld=true},59);
                Check((int)Read(enemy,"Hull")<hp,"RMB held repeats");
                Put(enemy,"Unit",0);
                Aim();Track(default,20);
                int trails=g.Snapshot().Trails.Length;
                Track(fire);
                Check(g.Snapshot().Trails.Length==trails+1&&g.Snapshot().Drive.Ready>0,"primary stays usable");
                g.Handle('3');Track(default,8);
                Check(g.Snapshot().Drive.Groups.Selected==2&&g.Snapshot().Economy.Home.Fitted==rig,
                    "group selection keeps all geometry and ranks");
                Put(g,"noticeUntil",0d);
                // The isolated servo checks above advance only the test clock.
                // Expire old flashes through normal simulation before rendering.
                g.Advance(p,default,.025);
                Aim(-.08,-.24);Track(default,22);
                Save("seat");
                g.Handle('V');Aim(-.22,-.19);Track(default,20);
                Check(!g.Snapshot().Drive.Cockpit&&g.Snapshot().Economy.Home.Fitted==rig,
                    "view switch preserves rig");
                Save("chase");
                var options=new JsonSerializerOptions{IgnoreReadOnlyProperties=true,MaxDepth=20};
                var state=g.Snapshot();
                var payload=JsonSerializer.SerializeToUtf8Bytes(state,options);
                var restored=JsonSerializer.Deserialize<CombatSnapshot>(payload,options)!;
                Check(state.Drive.Groups==restored.Drive.Groups&&restored.Economy.Home.Fitted==rig&&payload.Length<262144,
                    "room frame retains group and layout");
                g.Handle('V');Aim();Track(default,60);
                Invoke(g,"BeginDrive",p);
                Put(g,"entryEnds",0d);Aim();
                Check(g.Snapshot().Drive.Groups is {Selected:2,Manual:true},"per-chassis reboarding");
                g.Handle('1');
                int count=g.Snapshot().Trails.Length;
                g.Advance(p,new GameInput(Actions:new int[]{'M'}),.025);
                g.Advance(p,both with{Actions=new int[]{'M'}},.025);
                for(int i=0;i<9;i++)g.Advance(p,new GameInput{RightHeld=true,Middle=true},.025);
                Check(!g.MenuOpen&&g.Snapshot().Trails.Length<=count&&g.Snapshot().Drive.Groups.Triggers==0,
                    "menu click releases before control");
                Aim();Track(default,12);
                g.Handle('Z');g.Handle('1');
                bot.Health=100;bot.Eye=g.RenderCamera(p).Eye+along*176+new V(0,0,12);g.Bots.Add(bot);
                Pulse(46);
                Check(bot.Health<100,"automatic support restored");
                g.Handle('2');bot.Health=100;Pulse(44);
                Check(bot.Health==100,"active group excluded from automatic support");
                g.Bots.Clear();g.Handle('Z');
                Put(b,"GearSet",rig with{Left=default,Main=new(3,2)});
                g.Handle('1');g.Handle('X');
                Check(g.Snapshot().Drive.Groups.Selected==2,"X skips empty left socket");
                Aim();Track(default,20);
                Invoke(g,"UnitTick",b,east?-1:1,.025,p);
                Check(g.Snapshot().Drive.Sight.State==DriveTracking.Ready,"air scan does not override selected group");
                // Controller settings now belong to individual vehicles. Changing
                // the model number of the aircraft would keep its old controls.
                Invoke(g,"ResetDrive");
                object aircraft=b;
                Put(aircraft,"Position",origin+new V(0,600,350));
                b=typeof(Combat).GetMethod("RollOut",Flags)!.Invoke(g,
                    new object?[]{aircraft,4,east,origin,false,null,true,false,0})!;
                Check(!ReferenceEquals(aircraft,b)&&ReferenceEquals(b,Read(g,"home")),"separate walker");
                Put(b,"GearSet",east?rig with{Crown=new(3,1)}:new Rig(default,new(0,1),new(1,1),default,default));
                Invoke(g,"BeginDrive",p);
                Put(g,"Time",g.Time+1.5);
                if(east)
                {
                    Check(g.Snapshot().Drive.Groups is {Selected:0,Manual:false},"independent chassis defaults");
                    g.Handle('4');Aim();Track(default,12);
                    Check(g.Snapshot().Drive.Groups.Selected==3&&g.Snapshot().Drive.Sight.State==DriveTracking.WrongTarget,
                        "dorsal group requires aircraft");
                    Put(b,"NextAttack",0d);g.Handle('G');
                    Check(g.Snapshot().Drive.Ready==0,"Monolith has no fist");
                    g.Handle('X');Check(g.Snapshot().Drive.Groups.Selected==0,"wrap fourth group");
                }
                else
                {
                    g.Handle('4');Aim();Track(default,80);
                    Check(g.Snapshot().Drive.Groups is {Selected:2,Manual:true},"Bastion cannot select roof");
                    g.Handle('G');Check(g.Snapshot().Drive.Groups.Left.Wait>0,"G triggers actual left fist");
                }
                Invoke(g,"ResetDrive");
                Put(b,"Position",origin+new V(0,-600,0));
                b=aircraft;
                Put(g,"home",b);Put(b,"Position",origin);Put(b,"GearSet",rig);
                Invoke(g,"BeginDrive",p);
                Check(g.Snapshot().Drive.Groups is {Selected:2,Manual:true},"flyer preference restored");
                Invoke(g,"ResetDrive");
                var pilot=new Combat.Bot{Id=9,Enemy=false,IsCt=east,Health=100,Eye=origin,Pilot=true,NextShot=999};
                g.Bots.Add(pilot);Put(b,"Driver",pilot);Put(b,"Blueprints",15);
                for(int i=0;i<5;i++)
                {
                    Put(g,"Time",g.Time+2.01);Put(enemy,"Unit",i%2==0?3:0);
                    Put(enemy,"Position",origin+along*430);
                    Invoke(g,"UnitTick",b,east?-1:1,.025,p);
                    Check((Rig)Read(b,"GearSet")==rig,"AI retains factory loadout "+i);
                }
                g.RestartRound(p,true);
                Check(!g.Driving&&g.Snapshot().Drive.Groups==default,"fresh match clears controller state");
                // An elevated firing lane on the approach isolates real bore geometry.
                g.SetDifficulty(1);g.Bots.Clear();
                Put(g,"Time",80d);
                b=Read(g,"home");enemy=Read(g,"rival");
                Put(enemy,"Unit",0);
                double forward=east?Math.PI:0;
                Put(b,"Unit",3);Put(b,"Hull",135);Put(b,"Autonomous",true);
                Put(b,"GearSet",new Rig(new(1,1),default,default,default,default));
                Put(b,"Course",forward);Put(b,"Azimuth",forward);Put(b,"Position",origin);
                Put(b,"NextAttack",0d);
                var still=origin+along*280+new V(0,0,50);
                var runner=new Combat.Bot{Id=88,IsCt=!east,Enemy=true,Eye=still,Health=100,NextShot=999};
                g.Bots.Add(runner);
                void Sight(double time)
                {
                    Put(g,"Time",time);
                    Invoke(g,"TurnHead",b,.06);
                    Invoke(g,"AutoEngage",b,enemy,east?-1:1,p);
                }
                for(int n=0;n<7;n++)Sight(80+n*.06);
                Check((double)Read(b,"Burst")<0&&runner.Health==100,"gunner reaction delay");
                runner.Eye=still+new V(0,92,0);
                Sight(80.43);
                Check((double)Read(b,"Burst")==g.Time&&runner.Health==100,"sidestep after observation misses");
                var miss=g.Snapshot().Trails.Last();
                Check((miss.End-miss.Start).Length>360&&Combat.HitBox(miss.Start,miss.End,runner.Eye)>1,"miss continues downrange");
                var shield=new Combat.Bot{Id=89,IsCt=east,Enemy=false,Eye=origin+(runner.Eye-origin)*.6+new V(0,0,15)};
                g.Bots.Add(shield);
                for(int n=0;n<10;n++)Sight(80.5+n*.06);
                Check((double)Read(b,"Burst")>80.8&&runner.Health==100&&shield.Health==100,"friendly body stops shot");
                g.Bots.Remove(shield);
                for(int n=0;n<10;n++)Sight(81.1+n*.06);
                Check(runner.Health<100&&(int)Read(b,"Hull")==135,"stationary hit without phantom retaliation");
                var strike=g.Snapshot().Trails.Last();
                Check(Combat.HitBox(strike.Start,strike.End+(strike.End-strike.Start).Unit,runner.Eye)<=1,"impact touches actual body");
                // Run the real infantry loop with the vehicle as the only target.
                p.Place(scene,Strongholds.Approach(!east),0);
                runner.Eye=still;runner.Health=100;runner.Heading=east?Math.PI/2:-Math.PI/2;
                runner.NextShot=0;runner.Magazine=30;
                Put(runner,"DecideAt",1000d);Put(runner,"Goal",still);Put(runner,"RepathAt",1000d);
                Put(g,"Time",82d);Invoke(g,"UpdateBots",p,.025,true);
                int planeTarget=-1-(int)Read(b,"VehicleId");
                Check(runner.TargetId==planeTarget&&(int)Read(runner,"TargetSerial")== (int)Read(b,"Serial")&&(int)Read(b,"Hull")==135,"infantry sees autonomous flyer before shooting");
                for(int n=1;n<=42;n++)
                {
                    runner.Eye=still;
                    Put(g,"Time",82+n*.025);Invoke(g,"UpdateBots",p,.025,true);
                }
                Check(runner.Magazine==30&&(int)Read(b,"Hull")==135,"rifle evades protected flyer without wasting ammunition");
                Put(b,"Autonomous",false);runner.Eye=still;
                Invoke(g,"UpdateBots",p,.025,true);
                Check(runner.TargetId!=planeTarget,"vacant hull no longer draws fire");
            }
        }
    }
}
