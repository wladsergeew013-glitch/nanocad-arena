namespace CadDustLab;

public sealed partial class Combat
{
    // Short, single-threaded acceptance sample. No screen, network or match recordings.
    // Count boundary crossings, never teleports, and scan the whole fleet, not only
    // the chassis currently selected in the garage. No decisions use this observer.
    private static void SupportSample()
    {
        const double step=.08;
        const int seed=16044;
        Console.WriteLine("map\tseconds\tseed\tcrossings\tunder_fire\tcrew_ticks\tat_flag_ticks\tshots\tcaptures\tdeaths");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.English,false),seed);
            g.Bots.Remove(g.Bots.Last(b=>b.Enemy));
            for(int i=0;i<g.Bots.Count;i++)g.Bots[i].Id=i+1;
            var player=new Player(scene);
            g.RestartRound(player);
            g.Health=0;g.deadAt=-100;g.OpenCommand();
            var before=new V?[BattleSize.Max+1];
            var last=new Dictionary<Base,double>();
            var owners=new int[Sector.Count];
            int flag=0,active=0,cross=0,unsafeEntry=0,shots=0,flips=0;
            for(int i=0;i<2500&&!g.MatchComplete&&g.Remaining<180;i++)
            {
                g.Advance(player,default,step);
                if(!g.CanFight)continue;
                foreach(var s in g.sectors)
                {
                    if(s.Owner!=0&&owners[s.Id]!=s.Owner)flips++;
                    owners[s.Id]=s.Owner;
                }
                foreach(var b in g.Bots)
                {
                    var previous=before[b.Id];
                    before[b.Id]=b.Alive?b.Eye:null;
                    if(!b.Alive||g.Scout(b)||b.Helping>=0||b.Project!=null||previous is not {} p||
                       Across(b.Eye,p)>32)continue;
                    foreach(var s in g.sectors)
                    {
                        if(s.Owner==(b.IsCt?-1:1)||!s.Contains(b.Eye)||s.Contains(p))continue;
                        cross++;
                        if(s.Hull>0||g.Bots.Any(a=>a.Alive&&a.IsCt==b.IsCt&&Across(a.Eye,s.Center)<600&&
                           g.Time-a.LastSeen<=1.4&&Across(a.LastKnown,s.Center)<375))unsafeEntry++;
                    }
                }
                foreach(bool east in new[]{false,true})
                foreach(var v in g.BaseFor(east).Vehicles)
                {
                    if(v.Unit<=0||v.AirUntil>g.Time||!v.Autonomous&&v.Driver==null)continue;
                    active++;
                    if(v.Burst>=0&&last.GetValueOrDefault(v,-1)!=v.Burst)shots++;
                    last[v]=v.Burst;
                    foreach(var s in g.sectors)if(s.Contains(v.Position)){flag++;break;}
                }
            }
            if(!g.Dead||flips==0||g.Time<180)throw new InvalidOperationException("Incomplete support sample");
            Console.WriteLine($"{(map.Snow?"Winter":"Port")}\t180\t{seed}\t{cross}\t{unsafeEntry}\t{active}\t{flag}\t{shots}\t{flips}\t{g.Bots.Sum(b=>b.Deaths)}");
        }
    }
}
