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
                    Check(normal>=20&&normal>=pierce*4&&steel>normal&&normal>light,
                        $"protection {unit}: light {light} std {normal} reinforced {steel} AP {pierce}");
                    Console.WriteLine($"{key} {unit}: single rifle {normal} hits, five rifles {Math.Ceiling(normal/5)} volleys, layered {steel}, siege {pierce}");
                }
            }
        }
        Console.WriteLine("PASS occupied, moving, gunflash, exit, AI driver, engine, unarmed evade and armour on both fronts");
        return 0;
    }
}
