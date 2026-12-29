namespace CadDustLab;

public sealed partial class Combat
{
    // Use real order assignment, path planning, body avoidance and movement
    // through every door. A connected navigation graph alone is insufficient.
    private static int RuinTraffic()
    {
        var world=Scene.Load(ArenaDefinition.Glacier);
        int routes=0,failed=0,collisions=0,samples=0;
        double longest=0;
        foreach(bool east in new[]{false,true})
        {
            var g=Range(world,east,out var p);
            p.Place(world,Strongholds.Rear(east),0);
            g.home.Unit=g.rival.Unit=0;
            g.lastEye=p.Eye;g.autoEconomy=false;
            for(int i=0;i<world.Rooms.Length;i++)
            {
                var room=world.Rooms[i];
                V Outside(bool right,double offset)
                {
                    var x=right?room.Right:room.X;
                    var middle=(room.Y+room.Top)*.5;
                    foreach(int ahead in new[]{91,65,123,155})
                    {
                        V spot=new(x+(right?ahead:-ahead),middle+offset,64.03);
                        if(world.TryWalk(spot,default,out var ground,45)&&world.CanOccupy(ground)&&
                            (world.Navigation.Nearest(ground).Closest(ground)-ground).Length<28)return ground;
                    }
                    throw new InvalidOperationException($"Room {i}, no clear approach on right={right} offset={offset}");
                }
                void Command(Bot b,V goal,int seat=-1)
                {
                    ClearTasks(b);b.Tasks.Add(new(goal,true,Window:seat));g.BeginTask(b);
                }
                void Traverse(string direction)
                {
                    double start=g.Time;
                    for(int t=0;t<400&&!g.Bots.All(g.AtGoal);t++)
                    {
                        double dt=t%2==0?.032:.048;
                        g.Time+=dt;g.UpdateBots(p,dt,t%2==0);
                        foreach(var b in g.Bots)
                        {
                            samples++;
                            if(!world.CanOccupy(b.Eye)||g.Bots.Any(other=>other!=b&&Across(b.Eye,other.Eye)<31.97&&Math.Abs(b.Eye.Z-other.Eye.Z)<68))
                            {
                                if(collisions++<3)Console.WriteLine($"COLLISION room {i} #{b.Id} {b.Eye}");
                            }
                        }
                    }
                    longest=Math.Max(longest,g.Time-start);
                    foreach(var b in g.Bots)
                    {
                        routes++;
                        if(g.AtGoal(b)&&b.Priority.HasValue&&(b.Eye-b.Priority.Value).Length<(b.Watch>=0?22:65))continue;
                        var next=b.Waypoint<b.Path.Count?b.Path[b.Waypoint]:b.Goal;
                        if(failed++<24)Console.WriteLine($"FAIL east={east} room {i} {direction} #{b.Id} at {b.Eye} target {b.Goal} next {next} WP={b.Waypoint}/{b.Path.Count} avoid={b.Avoid.Count} walked={b.Travel:0}");
                    }
                }
                // Two soldiers enter from each side. Each has a separate
                // firing position and an exit on the opposite side.
                g.Bots.Clear();g.ClearMarch();
                for(int j=0;j<4;j++)
                {
                    var eye=Outside((j%2==0)==east,j<2?-43:43);
                    var b=new Bot{Id=j+1,Eye=eye,Home=eye,IsCt=east,Health=100,Role=1,NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6};
                    g.Bots.Add(b);
                    int window=4*i+j;
                    Command(b,g.Window(window).Eye,window);
                }
                Traverse("post");
                foreach(var b in g.Bots)
                {
                    int j=b.Id-1;
                    Command(b,Outside((j%2!=0)==east,j<2?-43:43));
                }
                Traverse("exit");
            }
        }
        var local=Range(world,true,out var player);
        local.home.Unit=local.rival.Unit=0;
        player.Place(world,Strongholds.Rear(true),0);local.lastEye=player.Eye;
        // Stalemates at C and the west arcade. The first soldier has already
        // reached a guard post and cannot be pushed through the second.
        foreach(var (a,b,goal) in new[]{
            (new V(469.9,3078.7,64.03),new V(476.4,3047.1,67.1),new V(458.6,2981.1,77.9)),
            (new V(607.2,3203.1,64.03),new V(639.2,3196.1,64.03),new V(697,3264,64.03)),
            (new V(-3957.1,-224,64.03),new V(-3926.5,-214.5,64.03),new V(-3979.5,-160.5,64.03))})
        {
            local.Bots.Clear();
            if(!world.TryGroundAt(a,out var pos)||!world.TryGroundAt(b,out var fixedAt)||!world.TryGroundAt(goal,out var post))
                throw new InvalidOperationException("No traversable approach to sentry");
            var soldier=new Bot{Id=1,IsCt=true,Eye=pos,Home=pos,NextShot=1e6};
            var sentry=new Bot{Id=2,IsCt=true,Eye=fixedAt,Home=fixedAt,NextShot=1e6};
            local.Bots.Add(soldier);local.Bots.Add(sentry);
            soldier.Tasks.Add(new(post,true));sentry.Tasks.Add(new(fixedAt,true));
            local.BeginTask(soldier);local.BeginTask(sentry);
            double best=Across(pos,fixedAt);
            for(int j=0;j<175&&!local.AtGoal(soldier);j++)
            {
                local.Time+=.04;local.UpdateBots(player,.04,j%2==0);
                best=Math.Min(best,Across(soldier.Eye,sentry.Eye));
                samples++;
                if(!world.CanOccupy(soldier.Eye)||best<31.96)collisions++;
            }
            routes++;
            if(!local.AtGoal(soldier)||sentry.Eye!=fixedAt)
            {
                Console.WriteLine($"FAIL blocked portal / {pos} via {fixedAt} to {post} now {soldier.Eye} gap {best:0.00}");
                failed++;
            }
        }
        // A soldier queues at B where a friendly firing port shifts the
        // regular portal. An ally standing by the controls blocks the first
        // sideways correction towards the opening.
        local.Bots.Clear();
        var engineer=new Bot{Id=3,IsCt=true,Role=3,Eye=player.Eye,Home=player.Eye,NextShot=1e6};
        local.Bots.Add(engineer);
        local.TeamCredits=12500;local.home.Power=240;local.home.HQ.Metal=1500;
        local.sectors[1]=new(1,-1,-1,false);local.cursor=Sector.Location(1);
        local.BuildShelter(1,true,engineer.Id);local.MountGunport(1,engineer);
        if((local.improved&(1<<Sector.Slot(1,1)))==0)throw new InvalidOperationException("No firing port at B");
        foreach(int hz in new[]{30,40,60})
        {
            local.Bots.Clear();local.ClearMarch();
            V start=new(1787.9,-1770.9,64.03),ally=new(1804.4,-1798.5,64.03),goal=new(1246.7,-1732.1,64.03);
            var runner=new Bot{Id=1,IsCt=true,Eye=start,Home=start,NextShot=1e6,LastSeen=-100};
            var sentry=new Bot{Id=2,IsCt=true,Eye=ally,Home=ally,NextShot=1e6,LastSeen=-100};
            local.Bots.Add(runner);local.Bots.Add(sentry);
            runner.Tasks.Add(new(goal,true));sentry.Tasks.Add(new(ally,true));
            local.BeginTask(runner);local.BeginTask(sentry);
            for(int j=0;j<hz*9&&runner.Eye.X>1560;j++)
            {
                if(j%(hz/5)==0)local.UpdateShutter(1,player);
                local.Time+=1d/hz;local.UpdateBots(player,1d/hz,j%2==0);
                samples++;
                if(!world.CanOccupy(runner.Eye)||Across(runner.Eye,sentry.Eye)<31.97)collisions++;
            }
            routes++;
            if(runner.Eye.X>1560||sentry.Eye!=ally)
            {
                Console.WriteLine($"FAIL blocked gate at B / {hz}Hz now {runner.Eye} ally {sentry.Eye} target {runner.Goal}");
                failed++;
            }
        }
        // A retreating rifleman was sent back into a sentry beside C
        // despite the door being open immediately ahead of him.
        local.Bots.Clear();local.Bots.Add(engineer);
        local.sectors[2]=new(2,-1,-1,false);local.cursor=Sector.Location(2);
        local.BuildShelter(1,true,engineer.Id);local.MountGunport(2,engineer);
        if((local.improved&(1<<Sector.Slot(2,1)))==0)throw new InvalidOperationException("No firing port at C");
        foreach(int hz in new[]{20,30,40,60})
        {
            local.Bots.Clear();local.ClearMarch();
            V start=new(245,3368.2,64.03),ally=new(214.2,3377.2,64.03),goal=new(331.2,3439.5,64.03);
            var runner=new Bot{Id=1,IsCt=true,Eye=start,Home=start,NextShot=1e6,LastSeen=-100};
            var sentry=new Bot{Id=2,IsCt=true,Eye=ally,Home=ally,NextShot=1e6,LastSeen=-100};
            local.Bots.Add(runner);local.Bots.Add(sentry);
            runner.Tasks.Add(new(goal,true));sentry.Tasks.Add(new(ally,true));
            local.BeginTask(runner);local.BeginTask(sentry);
            local.UpdateShutter(2,player);
            // Recreate the stale route chosen while this gate was shut.
            runner.Path=new(){new(204,3392,64.03),new(180,3392,64.03),new(160,3412,64.03),goal};
            runner.Waypoint=0;runner.RepathAt=local.Time+6;
            for(int j=0;j<hz*4&&runner.Eye.X<322;j++)
            {
                if(j%(hz/5)==0)local.UpdateShutter(2,player);
                local.Time+=1d/hz;local.UpdateBots(player,1d/hz,j%2==0);
                samples++;
                if(!world.CanOccupy(runner.Eye)||Across(runner.Eye,sentry.Eye)<31.97)collisions++;
            }
            routes++;
            if(runner.Eye.X<322||sentry.Eye!=ally)
            {
                Console.WriteLine($"FAIL blocked gate at C / {hz}Hz now {runner.Eye} ally {sentry.Eye} target {runner.Goal}");
                failed++;
            }
        }
        Console.WriteLine($"Winter halls {world.Rooms.Length} / arrivals {routes-failed}/{routes} / body checks {samples} / collisions {collisions} / slowest group {longest:0.00}s");
        return failed==0&&collisions==0&&routes>=192?0:1;
    }
}
