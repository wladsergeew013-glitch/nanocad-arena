namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckStationaryTraffic()
    {
        int count=0,runs=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var player=new Player(scene);
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),732);
                g.RestartRound(player,true);
                g.Time=g.freezeEnds+20;g.autoEconomy=false;
                g.Bots.Clear();g.ClearMarch();
                foreach(var chassis in g.home.Vehicles.Concat(g.rival.Vehicles))chassis.Unit=0;
                player.Place(scene,Strongholds.Rear(east),0);
                g.lastEye=player.Eye;
                void Check(bool good,string action)
                {
                    if(!good)throw new InvalidOperationException($"Infantry traffic / snow={map.Snow} east={east} / {action}");
                    count++;
                }
                Bot Guard(int id,V eye,V goal)
                {
                    var b=new Bot{Id=id,Home=eye,Eye=eye,Health=100,IsCt=east,Role=1,Goal=goal};
                    g.Bots.Add(b);
                    b.Path.Add(goal);
                    return b;
                }
                const double dt=.025;
                void Step(Bot bot)
                {
                    var old=bot.Eye;
                    while(bot.Waypoint+1<bot.Path.Count&&Across(bot.Path[bot.Waypoint],old)<14)bot.Waypoint++;
                    var delta=(bot.Path[bot.Waypoint]-old) with{Z=0};
                    g.WalkBot(bot,player,dt,delta.Unit,Math.Min(185,delta.Length/dt));
                    Check(scene.CanOccupy(bot.Eye)&&(bot.Eye-old).Length<6&&
                        !g.Bots.Any(other=>other!=bot&&Across(bot.Eye,other.Eye)<BodyWidth-.001),
                        "crossed a solid at "+bot.Eye);
                }
                g.TeamCredits=2500;g.home.Power=180;g.home.HQ.Metal=500;
                void Build(int id,int type)
                {
                    g.sectors[id]=new(id,g.Side,g.Side,false);g.cursor=g.sectors[id].Center;
                    g.BuildShelter(type,worker:19);
                    Check(g.HasWall(Sector.Slot(id,type),g.Side),"facility "+id);
                }
                // Two soldiers fit abreast by the firing slit at E. They
                // have to leave one at a time through the gap at the rear.
                Build(4,0);
                var roof=Pad(4)+SocketHeight;
                var exit=roof-new V(175*g.Side,0,0);
                var a=Guard(1,roof+new V(-20*g.Side,19,0),exit);
                var b=Guard(2,roof+new V(-20*g.Side,-19,0),exit);
                for(int i=0;i<140&&(!g.AtGoal(a)||!g.AtGoal(b));i++)
                {
                    g.Time+=dt;
                    if(!g.AtGoal(a))Step(a);
                    if(!g.AtGoal(b))Step(b);
                }
                Check(g.AtGoal(a)&&g.AtGoal(b),"bunker queue "+a.Eye+" / "+b.Eye);
                runs++;
                g.Bots.Clear();
                // A casualty approaches D with both portal points taken by
                // soldiers receiving aid. Neither patient may be pushed.
                Build(3,2);
                var p=Facility(3,2)+SocketHeight;
                var from=p+new V(10,-190,0);
                var goal=p+new V(4,-86,0);
                a=Guard(3,from,goal);
                a.Health=25;a.RefugeKind=Refuge.Station;a.MedicalSite=3;
                var left=Guard(4,from+new V(-17,28,0),p);
                var right=Guard(5,from+new V(17,28,0),p);
                a.Path.Insert(0,left.Eye);
                Check(!g.AtRefuge(a)&&g.PassStationaryUnit(a),"no available shoulder");
                for(int i=0;i<140&&!g.AtRefuge(a);i++){g.Time+=dt;Step(a);}
                Check(g.AtRefuge(a)&&a.Goal==goal&&left.Home==left.Eye&&right.Home==right.Eye,
                    "station queue "+a.Eye);
                runs++;
                g.Bots.Clear();
                // A wave approaching from one direction must request distinct
                // walkable treatment positions and keep them across replans.
                for(int j=0;j<8;j++)
                {
                    var patient=Guard(10+j,p+new V(-280-40*j,0,0),p);
                    patient.Health=28;
                    var place=g.StationApproach(patient,3);
                    Check(g.InStationRange(3,place)&&scene.CanOccupy(place)&&
                        !g.Bots.Any(unit=>unit!=patient&&Across(place,unit.Goal)<48),"duplicate approach "+place);
                    patient.Goal=place;patient.RefugeKind=Refuge.Station;patient.MedicalSite=3;
                }
                foreach(var patient in g.Bots)
                    Check(g.StationApproach(patient,3)==patient.Goal,"lost reservation");
                runs++;
            }
        }
        Console.WriteLine($"PASS Infantry traffic / {runs} queues, {count} checks");
        return 0;
    }
}
