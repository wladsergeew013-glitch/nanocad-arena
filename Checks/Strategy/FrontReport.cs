using System.Globalization;
namespace CadDustLab;

public sealed partial class Combat
{
    private readonly int[] probeCost=new int[2];
    partial void ObserveEnlistment(bool east,int cash)=>probeCost[east?1:0]+=cash;
    // The match can end in the same second as a scheduled sample. Retain
    // the final 25 ms tick so each pair of rows has a distinct timestamp.
    private static double FrontSeconds(int step)=>step/40d;
    // One idle player, default strategy, every simulation tick. Positions are
    // sampled from living infantry only. Pilots, bots awaiting a replacement
    // and dead roster entries do not count as troops holding a street.
    internal static int FrontReport(string[] args)
    {
        if(args.Length<5||args.Length>6||args[2] is not ("port" or "snow")||
           !int.TryParse(args[3],out int size)||size<2||size>64||
           !int.TryParse(args[4],out int seconds)||seconds<10||seconds>1800)
            throw new ArgumentException("--front-report <folder> port|snow <initial team size> <seconds> [seed]");
        int seed=args.Length>5?int.Parse(args[5],CultureInfo.InvariantCulture):16044;
        Directory.CreateDirectory(args[1]);
        var world=Scene.Load(args[2]=="port"?ArenaDefinition.Port:ArenaDefinition.Glacier);
        var g=new Combat(world,true,null,seed);
        var player=new Player(world);
        g.RestartRound(player);
        if(g.BotCount!=size*2-1)g.SetBotCount(size*2-1,player);
        else g.RestartRound(player,true);
        using var rows=new StreamWriter(Path.Combine(args[1],"forces.tsv"));
        using var dots=new StreamWriter(Path.Combine(args[1],"positions.tsv"));
        rows.WriteLine("time\teast\troster\tfoot\tpilots\tnorth\tmid\tsouth\tcluster\tmaxFlag\tflags\thq\tmask\tlab\tcredits\tlimit\tweight\tweightCap\tcontrol\tgate\tspent\tlosses");
        dots.WriteLine("time\teast\tid\tx\ty\tgx\tgy\trole");
        for(int i=0;i<=seconds*40;i++)
        {
            if(i%80==0||g.MatchComplete)
            {
                foreach(bool east in new[]{false,true})
                {
                    double sec=FrontSeconds(i);
                    int side=east?1:0;
                    var team=g.BaseFor(east);
                    var all=g.Bots.Where(b=>b.IsCt==east).ToArray();
                    var foot=all.Where(b=>b.Alive).ToArray();
                    int north=0,south=0,cluster=0;
                    foreach(var b in foot)
                    {
                        if(b.Eye.Y>1232)north++;
                        if(b.Eye.Y<112)south++;
                        int nearby=0;
                        foreach(var p in foot)if(Across(p.Eye,b.Eye)<=200)nearby++;
                        cluster=Math.Max(cluster,nearby);
                        dots.WriteLine(FormattableString.Invariant($"{sec}\t{side}\t{b.Id}\t{b.Eye.X:F0}\t{b.Eye.Y:F0}\t{b.Goal.X:F0}\t{b.Goal.Y:F0}\t{b.Role}"));
                    }
                    int maxFlag=g.sectors.Max(s=>foot.Count(b=>Across(b.Goal,s.Center)<220));
                    int count=all.Length+(east==(g.Side<0)?1:0);
                    rows.WriteLine(FormattableString.Invariant($"{sec}\t{side}\t{count}\t{foot.Length}\t{all.Count(b=>b.Pilot)}\t{north}\t{foot.Length-north-south}\t{south}\t{cluster}\t{maxFlag}\t{g.sectors.Count(s=>s.Owner==(east?-1:1))}\t{team.Integrity}\t{team.Mask}\t{team.HQ.Lab}\t{(g.Allied(team)?g.TeamCredits:g.enemyCredits)}\t{size+g.Manpower(team)}\t{g.InfantryUse(team)}\t{g.InfantryCap(team)}\t{g.sectors[Sector.Control].Owner}\t{g.sectors[Strongholds.Gate(east)].Owner}\t{g.probeCost[side]}\t{all.Sum(b=>b.Deaths)}"));
                }
            }
            if(i==seconds*40||g.MatchComplete)break;
            g.Advance(player,default,.025);
        }
        Console.WriteLine(FormattableString.Invariant($"{args[2]} {size}v{size} seed {seed}, {g.Time:F2}s, {g.Bots.Count} bots. {g.RoundResult}"));
        return 0;
    }
}
