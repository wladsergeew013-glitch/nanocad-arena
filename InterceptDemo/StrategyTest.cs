using System.Diagnostics;
namespace CadDustLab;

public sealed partial class Combat
{
    // One idle player, same seed and tick as --verify. Record a censored match at
    // the time limit rather than invent a winner. This does not measure paint FPS.
    private bool controlRoute;
    internal static void StrategyTest(string folder,bool equal,bool control)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"strategy.tsv"),false);
        report.AutoFlush=true;
        using var traffic=new StreamWriter(Path.Combine(folder,"fleets.tsv"),false){AutoFlush=true};
        traffic.WriteLine("map\tstart\tfaction\tside\tempty_s\tcrew_s\tdelay_s\toncoming_s\tdetours\tshield_s\tsector_s");
        report.WriteLine("map\tstart\tfaction\ttime_s\tfinal\tflags\tkills\tdeaths\trepeats\tmove_pct\tsite_pct\thouse_pct\twatch_pct\twest_hp\teast_hp\twall_ms");
        foreach(var map in new[]{ArenaDefinition.Glacier,ArenaDefinition.Port})
        {
            var scene=Scene.Load(map);
            foreach(int count in equal?new[]{4,6,8}:new[]{5,9,15})
            foreach(var side in new[]{Team.T,Team.CT})
            {
                var sim=new Combat(scene,true,new CombatPreferences(equal?count+1:count,1,4,10,side,UiLanguage.English,false));
                sim.controlRoute=control;
                var player=new Player(scene);
                if(equal)
                {
                    // The commander stays on the deployment screen. Remove the opposing
                    // spare and compact the ids before spawning, not during the match.
                    sim.Bots.Remove(sim.Bots.Last(x=>x.Enemy));
                    for(int i=0;i<sim.Bots.Count;i++)sim.Bots[i].Id=i+1;
                    if(sim.Bots.Count(x=>x.Enemy)!=count/2||sim.Bots.Count!=count)
                        throw new InvalidOperationException("Unequal initial armies");
                }
                sim.RestartRound(player);
                if(equal){sim.Health=0;sim.deadAt=-100;sim.OpenCommand();}
                var timer=Stopwatch.StartNew();
                var recent=new List<(double time,V p,bool ct)>();
                int captures=0,dead=0,repeat=0,move=0,samples=0,site=0,inside=0,watch=0;
                var deaths=new int[32];
                var previous=new int[4];
                for(int i=0;i<22500&&!sim.MatchComplete;i++)
                {
                    sim.Advance(player,default,.08);
                    if(!sim.CanFight&&!sim.MatchComplete)continue;
                    foreach(var s in sim.sectors)
                    {
                        if(s.Owner!=0&&s.Owner!=previous[s.Id])captures++;
                        previous[s.Id]=s.Owner;
                    }
                    foreach(var b in sim.Bots)
                    {
                        if(deaths[b.Id]!=b.Deaths)
                        {
                            deaths[b.Id]=b.Deaths;dead++;
                            recent.RemoveAll(x=>sim.Time-x.time>15);
                            if(recent.Any(x=>x.ct==b.IsCt&&(x.p-b.Eye).Length<180))repeat++;
                            recent.Add((sim.Time,b.Eye,b.IsCt));
                        }
                        if(!b.Alive||i%4!=0)continue;
                        samples++;
                        if(b.Speed>=20)move++;
                        foreach(var s in sim.sectors)if(s.Contains(b.Eye)){site++;break;}
                        foreach(var r in scene.Rooms)
                            if(b.Eye.X>r.X+18&&b.Eye.X<r.Right-18&&b.Eye.Y>r.Y+18&&b.Eye.Y<r.Top-18&&b.Eye.Z<134){inside++;break;}
                        if(sim.Posted(b))watch++;
                    }
                }
                if(equal&&!sim.Dead)throw new InvalidOperationException("Observer entered the match");
                foreach(bool east in new[]{false,true})
                    traffic.WriteLine($"{(map.Snow?"Winter":"Port")}\t{count}\t{side}\t{(east?"E":"W")}\t"+sim.BaseFor(east).Log.Row());
                int kills=sim.Bots.Sum(b=>b.Kills);
                if(captures==0||kills==0||samples==0)throw new InvalidOperationException("Immobile teams");
                double P(int v)=>100d*v/samples;
                string result=sim.MatchComplete?sim.RoundResult:"LIMIT";
                report.WriteLine(FormattableString.Invariant($"{(map.Snow?"Winter":"Port")}\t{count}\t{side}\t{sim.Time:0.0}\t{result}\t{captures}\t{kills}\t{dead}\t{repeat}\t{P(move):0.0}\t{P(site):0.0}\t{P(inside):0.0}\t{P(watch):0.0}\t{sim.BaseFor(false).Integrity}\t{sim.BaseFor(true).Integrity}\t{timer.ElapsedMilliseconds}"));
            }
        }
    }
}
