namespace CadDustLab;

public sealed partial class Combat
{
    // Observe normal decisions from round start. No position overrides, forced
    // targets, extra resources or spawning. Keep this out of the release build.
    private static int CheckFieldTactics()
    {
        int throws=0,evades=0,placed=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        {
            var scene=Scene.Load(map);
            var team=map.Snow?Team.CT:Team.T;
            var g=new Combat(scene,true,new CombatPreferences(15,1,4,10,team,UiLanguage.English,false),205);
            var player=new Player(scene);
            g.RestartRound(player,true);
            var offered=new HashSet<(int,double)>();
            var releases=new HashSet<int>();
            var responses=new HashSet<(int,int)>();
            var sensors=new HashSet<(int,double)>();
            int peak=0,armed=0;
            for(int step=0;step<3600&&!g.MatchComplete;step++)
            {
                g.Advance(player,default,.05);
                int ready=0;
                foreach(var b in g.Bots)
                {
                    if(!b.Alive||b.Pilot)continue;
                    if(b.Charges>0)ready++;
                    if(b.Preparing)offered.Add((b.Id,b.TossAt));
                    if(b.ThreatId>0&&b.RetreatUntil>g.Time&&b.Speed>0)responses.Add((b.Id,b.ThreatId));
                    if(b.Charges<0||b.Charges>2||b.MineStock is <0 or >1||
                        g.Progression&&b.Role==3&&b.Charges!=0)
                        throw new InvalidOperationException("illegal ordnance stock "+b.Id);
                }
                armed=Math.Max(armed,ready);
                peak=Math.Max(peak,g.Bots.Count);
                foreach(var c in g.flying)if(c.Owner!=null)releases.Add(c.Id);
                foreach(var m in g.laidMines)if(m.Engineer!=null)sensors.Add((m.Engineer.Id,m.ArmAt));
                if(g.laidMines.Count(m=>m.Side==1)>MineLimit||g.laidMines.Count(m=>m.Side==-1)>MineLimit)
                    throw new InvalidOperationException("mine cap");
            }
            Console.WriteLine($"{map.Name(g.Language)} / {g.Time:F1}s / peak {peak} bots / {armed} with grenades / {offered.Count} prepared / {releases.Count} thrown / {responses.Count} evasions / {sensors.Count} mines");
            throws+=releases.Count;evades+=responses.Count;placed+=sensors.Count;
        }
        if(throws==0||evades==0||placed==0)
            throw new InvalidOperationException($"Missing field activity: {throws} throws, {evades} evasions, {placed} mines");
        return 0;
    }
}
