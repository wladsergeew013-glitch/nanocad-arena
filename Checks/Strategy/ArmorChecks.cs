namespace CadDustLab;
public sealed partial class Combat
{
    // Calibrated stations on a clear firing lane. Same skill, ammo, distance
    // and seed when swapping the commander for a crew or changing chassis.
    private static int ArmorTests()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                string key=(map.Snow?"snow":"port")+(east?" east":" west");
                void Check(bool ok,string part)
                {if(!ok)throw new InvalidOperationException(key+" "+part);}
                var p=new Player(scene);
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
                g.RestartRound(p,true);g.Time=82;
                g.Bots.Clear();
                var car=g.home;
                g.rival.Unit=0;
                V from=Strongholds.Approach(east);
                var dir=new V(east?-1:1,0,0);
                var observer=new Bot{Id=1,IsCt=!east,Enemy=true,Health=100,WeaponId="ak47",Magazine=30};
                g.Bots.Add(observer);
                car.Unit=1;car.Hull=HullCapacity(1);car.AirUntil=0;car.Autonomous=false;
                car.Course=car.Azimuth=east?Math.PI:0;
                bool clear=false;
                for(int spot=0;spot<60&&!clear;spot++)
                {
                    car.Position=g.Ride(1,from+new V(0,(spot%2==0?1:-1)*60*(spot/2),0),car.Course);
                    if(!g.ClearHull(car.Position,car.Course)||g.ExitPoint(car.Position,car.Course,1)==null)continue;
                    var eye=car.Position+dir*654;
                    if(!scene.TryWalk(eye,default,out eye,100))continue;
                    if(g.FireTrace(eye,UnitCenter(car),target:car)<.999)continue;
                    observer.Eye=eye;
                    clear=true;
                }
                Check(clear,"clear route");
                V post=observer.Eye;
                void Sense()
                {
                    observer.Heading=east?Math.PI/2:-Math.PI/2;
                    observer.Goal=observer.Eye=post;
                    observer.DecideAt=observer.RepathAt=1000;
                    g.Time+=.025;
                    g.UpdateBots(p,.025,true);
                }
                var parked=car.Position;
                car.Unit=0;p.Place(scene,parked,0);Sense();
                Check(observer.TargetId==-1,"soldier on foot");
                car.Unit=1;g.BeginDrive(p);
                var voices=new List<GameAudio.Voice>();
                g.SoundOn=true;g.Stepped+=voices.Add;
                Sense();
                Check(observer.TargetId==-2&&car.Hull==HullCapacity(1),"transfer to occupied buggy before firing");
                for(int i=0;i<58;i++)Sense();
                Check(car.Hull<HullCapacity(1)&&observer.Magazine<30,"real counterfire from beyond former limit");
                car.Position=parked+dir*12;g.driveSpeed=98;car.Travel+=12;g.Engines();
                Check(voices.Any(x=>x.Kind==(east?Sound.Hover:Sound.Motor)&&!x.World),"engine in cabin");
                Sense();Check(observer.TargetId==-2,"moving buggy");
                observer.Heading=east?-Math.PI/2:Math.PI/2;
                car.Position=parked+dir*90;car.Burst=g.Time;
                g.UpdateBots(p,.025,true);
                Check(observer.TargetId==-2,"audible report prompts turn");
                car.Position=parked;g.driveSpeed=0;g.BoardOrExit(p);
                Check(!g.Driving,"exit");
                Sense();Check(observer.TargetId!=-2,"empty hull ignored");
                car.Driver=new Bot{Id=21,IsCt=east,Pilot=true};
                Sense();Check(observer.TargetId==-2,"AI crew same threat");
                g.Time+=.3;voices.Clear();g.lastEye=post;g.Engines();
                Check(voices.Any(x=>x.Kind==(east?Sound.Hover:Sound.Motor)&&x.World),"engine at listener");
                observer.WeaponId="knife";post=parked+dir*354;Sense();
                Check(observer.TargetId==-2&&observer.Breakaway.Length>.9,"knife retreats from vehicle");
                // Watch the same encounter through the actual infantry decision loop.
                car.Unit=2;car.Hull=HullCapacity(2);
                post=parked+dir*550;
                p.Place(scene,Strongholds.Approach(!east),0); // commander is out of the firing lane
                observer.WeaponId="ak47";observer.Magazine=30;
                for(int j=0;j<90;j++)Sense();
                Check(observer.Magazine==30&&car.Hull==HullCapacity(2),"rifle does not waste ammunition");
                Check(g.roundsInFlight.Count==1&&g.roundsInFlight[0].Model.Id=="icebreaker"&&
                    g.enemyCredits==2400-CallRules.Price(1),"rifleman calls one paid anti-armour shot");
                for(int j=0;j<34;j++){g.Time+=.025;g.TickRounds(p,.025);}
                Check(g.roundsInFlight.Count==0&&car.Hull==HullCapacity(2)-270,"paid missile reaches occupied tank");
                car.Hull=HullCapacity(2);
                foreach(bool grenadier in new[]{true,false})
                {
                    FitTroop(observer,grenadier?Troop.Guard:Troop.Heavy,1<<4);
                    observer.WeaponId=grenadier?"aug":"cyclone";
                    observer.NextShot=0;
                    for(int j=0;j<60&&g.roundsInFlight.Count==0;j++)Sense();
                    Check(g.roundsInFlight.Count==1&&g.roundsInFlight[0].Grenade==grenadier&&
                        (grenadier?observer.NextArc>g.Time:observer.Tubes==2),"real switch and launch "+observer.Drawn);
                    int before=car.Hull;
                    for(int j=0;j<34;j++){g.Time+=.025;g.TickRounds(p,.025);}
                    Check(car.Hull==before-(grenadier?140:180),"counter armour impact "+(before-car.Hull));
                    car.Unit=1;Sense();
                    Check(observer.Drawn==Counter.Primary&&observer.Magazine==30,"preserve primary magazine");
                    car.Unit=2;
                }
                car.Driver=null;
                for(int unit=1;unit<=4;unit++)
                {
                    double Hits(double damage,DamageType kind,int plate)
                    {
                        car.Unit=unit;car.Hull=HullCapacity(unit);
                        car.GearSet=new(default,default,default,default,new(plate,1));
                        int count=0;
                        while(car.Unit!=0&&count<1000)
                        {
                            g.HitUnit(car,damage*Balance.Factor(kind,Balance.Chassis(unit)),false);
                            count++;
                        }
                        return count;
                    }
                    var gun=Kits["ak47"];
                    double normal=Hits(gun.Damage,DamageType.Standard,0);
                    double steel=Hits(gun.Damage,DamageType.Standard,2);
                    double light=Hits(gun.Damage,DamageType.Standard,1);
                    double pierce=Hits(120,DamageType.Siege,0);
                    Check(unit==1?normal>=20&&normal>=pierce*4&&steel>normal&&normal>light:normal==1000&&steel==1000&&light==1000&&pierce<10,
                        $"protection {unit}: light {light} std {normal} reinforced {steel} AP {pierce}");
                    foreach(var model in Catalog)
                    {
                        bool allowed=model.Id is "phase" or "salvo" or "comet"||unit==1&&model.Shape is not ("knife" or "acid" or "flare");
                        car.Unit=unit;car.Hull=HullCapacity(unit);
                        int before=car.Hull;
                        g.StrikeSolid(MossTarget.Hull,0,car,east?1:-1,model,30,false);
                        Check((car.Hull<before)==allowed,$"unit {unit} vs {model.Id}");
                    }
                    Console.WriteLine(unit>1?$"{key} {unit}: 1000 rifle hits blocked, siege {pierce}":$"{key} {unit}: single rifle {normal} hits, five rifles {Math.Ceiling(normal/5)} volleys, layered {steel}, siege {pierce}");
                }
                // Empty sky gives a repeatable fuse measurement independent of terrain and camera.
                // Refit after firing: the chambered round must retain its grade, speed and reach.
                g.Bots.Clear();
                car.Unit=2;car.Hull=HullCapacity(2);
                var muzzle=(from h in new[]{360,320,285,240}
                            from y in Enumerable.Range(-20,41)
                            let start=new V(-1800,y*90,h)
                            where scene.Trace(start,start+new V(3700,0,0))==1
                            select start).First();
                foreach(var (kind,meters,radius,speed) in new[]{(0,90,6,60),(1,96,8,51),(2,102,4.5,70)})
                {
                    car.GearSet=default(Rig) with{Main=new Part(kind,1)};
                    g.bursts.Clear();
                    double firedAt=g.Time;
                    g.SendShell(car,muzzle,new V(1,0,0),true);
                    car.GearSet=default;
                    for(int j=0;j<90&&g.shells.Count>0;j++)
                    {g.Time+=.025;g.TickRounds(p,.025);}
                    Check(g.shells.Count==0&&g.bursts.Count==1,"one shell, one airburst");
                    var wave=g.bursts.Single();
                    Check(Math.Abs(wave.Center.X-muzzle.X-36*meters)<1e-5&&wave.Radius==36*radius&&
                        Math.Abs(wave.Start-firedAt-(double)meters/speed)<1e-5,$"range fuse and travel time {kind} / measured {wave.Center.X-muzzle.X}, {wave.Radius}, {wave.Start-firedAt}");
                }
                // Place an allied hull across one path from a blast. A second equally distant
                // infantryman on the open side must take damage, but the screened one must not.
                car.Position=parked;
                var mid=UnitCenter(car);
                var across=new V(0,1,0);
                var source=mid-across*89;
                var shielded=new Bot{Id=1,IsCt=!east,Enemy=true,Health=200,Eye=mid+across*89+new V(0,0,21)};
                var exposed=new Bot{Id=2,IsCt=!east,Enemy=true,Health=200,Eye=source+dir*178+new V(0,0,21)};
                g.Bots.Add(shielded);g.Bots.Add(exposed);
                car.GearSet=default(Rig) with{Main=new Part(1,1)};
                var r=new CannonRound(car,++g.flightSerial,g.Side,source,dir,true,g.Time);
                g.CannonImpact(r,new(1,MossTarget.Range,0,null,null,default),p,g.Time);
                Check(shielded.Health==200&&exposed.Health<200&&car.Hull==HullCapacity(2),
                    $"allied hull stops fragments / {shielded.Health} vs {exposed.Health}");
            }
        }
        Console.WriteLine("PASS occupied, moving, gunflash, exit, AI driver, engine, unarmed evade and armour on both fronts");
        return 0;
    }
}
