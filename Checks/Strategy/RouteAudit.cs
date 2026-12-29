using System.Globalization;
namespace CadDustLab;

public sealed partial class Combat
{
    // Match-length diagnostic, complementary to the deterministic portal
    // tests. Track sustained immobility only when a soldier should be moving.
    private sealed class StrideSample
    {
        public V Start;
        public double Began,Seen,Report;
        public bool Bad,Inside;
    }
    private static int RouteAudit(string[] args)
    {
        if(args.Length is not (5 or 6)||args[2] is not ("snow" or "port")||
            !int.TryParse(args[3],out int size)||size is <2 or >64||
            !int.TryParse(args[4],out int duration)||duration is <10 or >1800)
            throw new ArgumentException("--route-audit <folder> port|snow <initial team size> <seconds> [seed]");
        int seed=args.Length>5?int.Parse(args[5],CultureInfo.InvariantCulture):16044;
        Directory.CreateDirectory(args[1]);
        var world=Scene.Load(args[2]=="snow"?ArenaDefinition.Glacier:ArenaDefinition.Port);
        var g=new Combat(world,true,new CombatPreferences(size*2-1,1,4,10,Team.T,UiLanguage.English,false),seed);
        var player=new Player(world);
        g.RestartRound(player,true);
        var history=new Dictionary<Bot,StrideSample>();
        using var rows=new StreamWriter(Path.Combine(args[1],"navigation.tsv"));
        rows.WriteLine("type\tsec\tid\teast\tx\ty\tz\tgoalX\tgoalY\tstepX\tstepY\twp\tpath\tavoid\tduration\trole\tjob\tneighbors\twatch\tshot\tblocked\tspeed");
        double longest=0;
        int visits=0,inSolid=0,inWall=0,stops=0,ticks=0;
        for(int i=0;i<duration*40&&!g.MatchComplete;i++)
        {
            g.Advance(player,default,.025);
            if(!g.CanFight||i%4!=3)continue;
            ticks++;
            foreach(var b in g.Bots)
            {
                if(!b.Alive)continue;
                visits++;
                if(!history.TryGetValue(b,out var a))history.Add(b,a=new());
                void Log(string kind)
                {
                    var q=b.Waypoint<b.Path.Count?b.Path[b.Waypoint]:b.Goal;
                    int nearby=g.Bots.Count(c=>c.Alive&&c!=b&&Across(b.Eye,c.Eye)<65);
                    bool blocked=!world.CanOccupy(q)||g.FootBlocked(b.Eye,q);
                    rows.WriteLine(FormattableString.Invariant($"{kind}\t{g.Time:F2}\t{b.Id}\t{b.IsCt}\t{b.Eye.X:F0}\t{b.Eye.Y:F0}\t{b.Eye.Z:F0}\t{b.Goal.X:F0}\t{b.Goal.Y:F0}\t{q.X:F0}\t{q.Y:F0}\t{b.Waypoint}\t{b.Path.Count}\t{b.Avoid.Count}\t{g.Time-a.Began:F1}\t{b.Role}\t{b.Project?.Kind}\t{nearby}\t{b.Watch}\t{g.Time-b.FiredAt:F1}\t{blocked}\t{b.Speed:F1}"));
                }
                bool terrain=!world.CanOccupyTerrain(b.Eye);
                bool wall=!terrain&&!world.CanOccupy(b.Eye);
                if(terrain&&!a.Bad){inSolid++;Log("terrain");}
                if(wall&&!a.Inside){inWall++;Log("wall");}
                a.Bad=terrain;a.Inside=wall;
                bool moving=!g.AtGoal(b)&&!b.Resting&&b.Helping<0&&b!=g.seat&&b.Id!=g.rescuer&&!g.EnRoute(b)&&
                    b.TargetId==0&&g.Time-b.LastSeen>1&&g.Time-b.FiredAt>.9&&
                    !(b.Id==g.builder&&g.building>0)&&Across(b.Goal,b.Eye)>90;
                if(!moving||g.Time-a.Seen>.15||g.Time<a.Seen||Across(b.Eye,a.Start)>43)
                {
                    a.Began=g.Time;a.Start=b.Eye;a.Report=0;
                }
                a.Seen=g.Time;
                double span=g.Time-a.Began;
                longest=Math.Max(longest,span);
                if(span<4||g.Time<a.Report)continue;
                if(a.Report==0)stops++;
                a.Report=g.Time+3;
                Log("wait");
            }
        }
        var summary=FormattableString.Invariant($"{args[2]} {size}v{size} seed={seed} at {g.Time:F1}s / active {ticks} / infantry samples {visits} / terrain {inSolid} / walls {inWall} / waits>4s {stops} / longest {longest:F2}s");
        Console.WriteLine(summary);
        File.WriteAllText(Path.Combine(args[1],"result.txt"),summary+"\n");
        return inSolid==0&&inWall==0?0:1;
    }
}
