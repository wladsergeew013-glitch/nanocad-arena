using System.Globalization;
namespace CadDustLab;
public sealed partial class Combat
{
    // Do the same squad drill with no support, a crew, or a simulated
    // player holding both triggers. Match AI, reaction delays, damage,
    // cover and the pivot controllers are real. Stations are fixed to
    // isolate damage and attrition from travel time and reinforcement.
    private static int SupportFire()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.WriteLine("map\tside\tseed\tmode\tthreat\tshots\tfirst_hit\tfirst_shot\ttime_to_loss\tdamage\tattack_left\tdefence_left\tcleared\tlost_before_shot");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            foreach(bool specialist in new[]{false,true})
            foreach(int seed in new[]{16044,2453,2027,4871})
            for(int mode=0;mode<5;mode++)
            {
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),seed);
                var p=new Player(scene);
                g.RestartRound(p,true);g.Time=82;
                g.Bots.Clear();
                int sign=east?-1:1;
                V forward=new(sign,0,0);
                var center=Strongholds.Approach(east) with{Z=115};
                var tank=g.home;g.rival.Unit=0;
                tank.Unit=mode==0?0:2;tank.Hull=HullCapacity(2);
                tank.Position=center;
                tank.Course=tank.Azimuth=east?Math.PI:0;
                tank.AirUntil=0;tank.Driver=null;tank.Autonomous=mode is 1 or 3;
                tank.GearSet=new(new(1,1),new(1,1),new(1,1),default,default);
                g.Health=mode is 2 or 4?100:0;
                if(mode is 2 or 4){g.BeginDrive(p);g.entryEnds=0;g.PilotConfig.Manual=true;}
                void Seat(bool enemy,int row)
                {
                    bool weapon=enemy&&specialist&&Math.Abs(row)%2==1;
                    var post=center+forward*(enemy?530:178)+new V(0,row*(enemy?63:85),42);
                    var b=new Bot{Id=g.Bots.Count+1,Enemy=enemy,IsCt=enemy!=east,
                        Eye=post,Home=post,Goal=post,Heading=(enemy?-1:1)*sign*Math.PI/2,
                        WeaponId=weapon?"phase":"ak47",Health=100,Vest=55,NextShot=0,
                        DecideAt=1000,RepathAt=1000};
                    Restock(b);
                    g.Bots.Add(b);
                }
                if(mode<3)for(int i=-2;i<=2;i++)if(i!=0)Seat(false,i);
                for(int i=-3;i<=3;i++)Seat(true,i);
                int shots=0;
                double first=-1,last=-1,fire=-1,inflicted=0;
                int Living(bool enemy)=>g.Bots.Count(b=>b.Enemy==enemy&&b.Alive);
                double Left()=>g.Bots.Where(b=>b.Enemy).Sum(b=>Math.Max(0,b.Health));
                for(int i=1;i<=600&&Living(true)>0;i++)
                {
                    const double dt=.025;
                    g.Time=82+i*dt;
                    foreach(var b in g.Bots)if(b.Alive)b.Eye=b.Home;
                    if(tank.Unit>0)
                    {
                        double hp=Left(),previous=tank.Burst;
                        if(mode is 1 or 3)
                        {
                            g.TurnHead(tank,dt);
                            g.AutoEngage(tank,g.rival,sign,p);
                        }
                        else
                        {
                            var pick=g.Bots.Where(b=>b.Enemy&&b.Alive).OrderBy(b=>Math.Abs(b.Eye.Y-center.Y)).First();
                            var delta=pick.Eye-new V(0,0,18)-g.chase.Eye;
                            g.orbit=Math.Atan2(delta.X,delta.Y)-(Math.PI/2-tank.Course);
                            g.drivePitch=Math.Asin(delta.Z/delta.Length)-.12;
                            g.SyncCamera();g.TrackView(new GameInput(Fire:true){RightHeld=true},dt);
                        }
                        g.PodTick(tank,east,p,dt);
                        inflicted+=hp-Left();
                        if(tank.Burst>previous){if(fire<0)fire=i*dt;shots++;}
                    }
                    g.UpdateBots(p,dt,i%3==1);
                    if(first<0&&tank.Hull<HullCapacity(2))first=i*dt;
                    if(mode!=0&&tank.Unit==0&&last<0)last=i*dt;
                    if(g.Bots.All(b=>!b.Alive||b.Enemy)&&tank.Unit==0)break;
                }
                string style=mode switch{0=>"foot",1=>"crew",2=>"player",3=>"solo-crew",_=>"solo-player"};
                double elapsed=last>=0?last-first:-1;
                Console.WriteLine($"{(map.Snow?"snow":"port")}\t{(east?"east":"west")}\t{seed}\t{style}\t{(specialist?"phase":"rifle")}\t{shots}\t{first:F3}\t{fire:F3}\t{elapsed:F3}\t{inflicted:F1}\t{Living(false)}\t{Living(true)}\t{(Living(true)==0?1:0)}\t{(last>=0&&shots==0?1:0)}");
            }
        }
        return 0;
    }
}
