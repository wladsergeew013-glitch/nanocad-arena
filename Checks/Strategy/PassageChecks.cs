namespace CadDustLab;

public sealed partial class Combat
{
    // Segments from real late-game routes. Replanning the same pair of portals
    // must not pin an infantryman against scenery built after the map loaded.
    private static void CheckPassages(Scene scene,Action<bool,string> check)
    {
        var g=new Combat(scene,true,null,16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        foreach(var b in g.Bots)b.Eye=Strongholds.Rear(b.IsCt);
        var runner=g.Bots.First(b=>b.IsCt&&b.Role==0&&!g.Scout(b));
        var worker=g.Bots.First(b=>b.IsCt&&b.Role==3);
        var side=g.BaseFor(true);
        side.HQ.Metal=2000;
        side.Power=2000;
        g.enemyCredits=8000;
        string map=scene.Arena.Snow?"snow":"port";
        void Build(int id,int type)
        {
            g.sectors[id]=new(id,-1,-1,false);
            g.cursor=Sector.Location(id);
            g.BuildShelter(type,false,worker.Id);
            check(g.endurance[Sector.Slot(id,type)]>0,map+" structure "+id);
        }
        Build(1,0);
        Build(3,1);
        g.RefreshObstacles();
        g.MountGunport(3,worker);
        check((g.improved&(1<<Sector.Slot(3,1)))!=0,map+" gunport");
        var wall=Facility(3,1)+new V(0,0,64.03);
        var roof=Pad(1)+new V(0,0,64.03);
        foreach(int hz in new[]{30,40,60})
        {
            bool Drive(V from,V aim,V goal,bool gate)
            {
                double dt=1d/hz;
                runner.Eye=from;runner.Goal=goal;runner.StuckTime=0;
                runner.RefugeKind=gate?Refuge.Flag:Refuge.None;
                runner.Path.Clear();runner.Path.Add(aim);runner.Waypoint=0;
                bool entered=false;
                for(int i=0;i<2*hz;i++)
                {
                    if(gate&&i%(hz/5)==0)g.UpdateShutter(3,player);
                    var delta=(aim-runner.Eye) with{Z=0};
                    if(delta.Length<14)return !gate||entered;
                    g.WalkBot(runner,player,dt,delta.Unit,Math.Min(230,delta.Length/dt));
                    g.Time+=dt;
                    if(!scene.CanOccupy(runner.Eye))return false;
                    if(gate&&Math.Abs(runner.Eye.X-wall.X)<12&&Math.Abs(runner.Eye.Y-wall.Y-105)<25)entered=true;
                }
                return false;
            }
            check(Drive(roof+new V(88,-82,0),roof+new V(82,-30,0),new V(-1312,-1536,64.03),false),
                $"{map} {hz}Hz clear bunker flank {runner.Eye}");
            foreach(int dir in new[]{1,-1})
                check(Drive(wall+new V(-32*dir,156,0),wall+new V(49*dir,156,0),wall+new V(190*dir,-114,0),true),
                    $"{map} {hz}Hz return through gate {dir} {runner.Eye}");
            // The route clips the outside of an upgraded gate, without using it.
            foreach(int dir in new[]{1,-1})
                check(Drive(wall+new V(-37*dir,185,0),wall+new V(62*dir,141,0),wall+new V(250*dir,-240,0),false),
                    $"{map} {hz}Hz clear outside post {dir} {runner.Eye}");
            // A stale waypoint directly behind the new pillar gives equal
            // and opposite corrections on consecutive steps. Follow the
            // next clear portal even at the middle of the opening.
            foreach(int y in new[]{105,185})
            foreach(int dir in new[]{1,-1})
            {
                var axis=wall+new V(0,y,0);
                runner.Eye=axis;runner.Goal=wall+new V(dir*280,-155,0);
                g.UpdateShutter(3,player);
                runner.Path.Clear();runner.Waypoint=0;
                runner.Path.Add(axis+new V(0,-60,0));
                runner.Path.Add(axis+new V(dir*52,0,0));
                bool clear=true;
                for(int i=0;i<hz/2&&(runner.Eye.X-wall.X)*dir<31;i++)
                {
                    var aim=(runner.Path[0]-runner.Eye) with{Z=0};
                    g.WalkBot(runner,player,1d/hz,aim.Unit,202);
                    clear&=scene.CanOccupy(runner.Eye);
                    g.Time+=1d/hz;
                }
                check(clear&&(runner.Eye.X-wall.X)*dir>=31,$"{map} {hz}Hz clear gate axis {y} {dir}");
            }
        }
        // Two portals, and an actor taking alternating full-speed steps in
        // the first one. The route must exclude the next cell, not its own.
        runner.RefugeKind=Refuge.None;
        runner.Eye=scene.Navigation.Nearest(Strongholds.Approach(true)).Center;
        runner.Goal=Sector.Location(5);
        runner.LastSeen=-100;runner.MarchTime=0;runner.Avoid.Clear();
        g.Plan(runner);
        int start=scene.Navigation.Nearest(runner.Eye).Id;
        int next=runner.Path.Select(p=>scene.Navigation.Nearest(p).Id).First(x=>x!=start);
        var origin=runner.Eye;
        bool turn=false;
        for(int i=0;i<60&&!turn;i++)
        {
            runner.Eye=origin+new V(i%2==0?4:-4,0,0);
            g.Time+=.025;
            turn=g.Circling(runner,.025);
        }
        check(turn,map+" oscillation despite speed");
        g.AvoidPassage(runner);
        check(!runner.Avoid.Contains(start)&&runner.Avoid.Contains(next),map+" next portal");
        g.Plan(runner);
        check(runner.Path.Count>0&&runner.Path.All(p=>scene.Navigation.Nearest(p).Id!=next),map+" alternate path");
        runner.LastSeen=g.Time;
        check(!g.Circling(runner,.025)&&runner.MarchTime==0,map+" firing resets travel check");
        runner.Eye=Strongholds.Rear(true);
        g.Time+=2;
        g.UpdateShutter(3,player);
        check(!scene.CanOccupy(wall+new V(0,105,0)),map+" closed shutter blocks passage");
        g.RestartRound(player,true);
    }
}
