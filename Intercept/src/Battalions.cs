namespace CadDustLab;

// Solo-only field trials. The folder protocol still carries at most 19 bots.
internal static class BattleSize
{
    internal const int Network=15,TeamLimit=64,Max=2*TeamLimit-1;
    private static readonly int[] Trials={23,31,47,63,95,123,127};
    internal static int Change(int current,int dir,bool bomb,int limit,bool pairs=true)
    {
        if(bomb||limit<=Network)return Math.Clamp(current+dir*(pairs&&!bomb&&current%2!=0?2:1),1,Math.Min(limit,Network));
        if(dir>0&&current>=Network)
        {
            foreach(int n in Trials)if(n>current)return Math.Min(n,limit);
            return limit;
        }
        if(dir<0&&current>Network)
        {
            for(int i=Trials.Length-1;i>=0;i--)if(Trials[i]<current)return Trials[i];
            return Network;
        }
        return Math.Clamp(current+dir*(pairs&&current%2!=0?2:1),1,Network);
    }
    internal static int Extra(int bots,bool network=false)=>bots<3?0:Math.Clamp(TeamLimit-StartSlots(bots),0,network?2:59);
    internal static int StartSlots(int botCount)=>(botCount+2)/2;
}

// Network games keep their 32-bit wire representation. Large local squads use
// two words so selecting 1, 33, 65 and 97 always addresses four different bots.
internal readonly record struct Formation(ulong Low,ulong High)
{
    internal static Formation Member(int id)=>id is <1 or >127?default:
        id<64?new(1UL<<id,0):new(0,1UL<<(id-64));
    internal bool Contains(int id)=>(this&Member(id))!=default(Formation);
    internal int Word=>unchecked((int)Low);
    public static implicit operator Formation(int bits)=>new(unchecked((uint)bits),0);
    public static Formation operator |(Formation a,Formation b)=>new(a.Low|b.Low,a.High|b.High);
    public static Formation operator &(Formation a,Formation b)=>new(a.Low&b.Low,a.High&b.High);
    public static Formation operator ^(Formation a,Formation b)=>new(a.Low^b.Low,a.High^b.High);
    public static Formation operator ~(Formation a)=>new(~a.Low,~a.High);
}
public sealed partial record CombatSnapshot
{
    public int ScorePage {get;init;}
}
public sealed partial class Combat
{
    private bool LargeBattle=>Progression&&link==null&&Math.Max(BotCount,Bots.Count)>BattleSize.Network;
    private V[]? eastFormation,westFormation;
    private int squadPage,scorePage;
    // BalanceBots runs before the first ResetOrders and can also run while
    // an old match has open breaches. Staging points must still be free
    // when the next match restores every panel, including cached positions.
    private bool CanStage(V foot)
    {
        foreach(var wall in scene.BreachSites)
            if(wall.Overlaps(foot,false))return false;
        var cell=scene.Navigation.Nearest(foot);
        return cell.Links.Length!=0&&(cell.Closest(foot)-foot).Length<=12;
    }
    private V[] OpeningPositions(bool east,bool full=false)
    {
        var original=east?scene.CounterSpawns:scene.TerroristSpawns;
        if(!LargeBattle&&!full)return original;
        ref var cache=ref (east?ref eastFormation:ref westFormation);
        if(cache!=null)return cache;
        var points=original.Select(scene.GroundNear).ToList();
        var rear=Strongholds.Rear(east);
        var lab=CampusPad(CampusSlot(east,true));
        var plant=CampusPad(CampusSlot(east,false));
        StageColumn(points,east,lab,plant,rear);
        // Fallback for a custom arena without enough space in the departure lanes.
        for(int ring=1;ring<=16&&points.Count<BattleSize.TeamLimit;ring++)
        for(int i=-ring;i<=ring&&points.Count<BattleSize.TeamLimit;i++)
        for(int j=-ring;j<=ring&&points.Count<BattleSize.TeamLimit;j++)
        {
            if(Math.Abs(i)!=ring&&Math.Abs(j)!=ring)continue;
            var hint=rear+new V(i*57,j*57,0)*(east?-1:1);
            if(Across(hint,lab)<136||Across(hint,plant)<162||Across(hint,Strongholds.Bay(east))<160||
               Across(hint,Strongholds.Position(east))<169||Across(hint,rear)<70||
               points.Any(p=>Across(hint,p)<46)||!scene.TryGroundAt(hint,out var foot))continue;
            if(!CanStage(foot))continue;
            points.Add(foot);
        }
        if(points.Count<BattleSize.TeamLimit)throw new InvalidOperationException("Insufficient infantry staging space");
        return cache=points.ToArray();
    }
    private int SquadPages=>Math.Max(1,(Squad().Count()+8)/9);
    private void TurnSquadPage(int step)
    {
        int count=SquadPages;
        squadPage=(squadPage+step+count)%count;
    }
    private int ScorePages=>Math.Max(1,(Math.Max(Bots.Count(b=>b.Enemy),Bots.Count(b=>!b.Enemy)+1)+9)/10);
    private bool ScrollScores(int key)
    {
        if(!score||!LargeBattle||key is not (KeyActions.NextWeapon or KeyActions.PreviousWeapon or 'Q' or 'Z'))return false;
        int n=ScorePages;
        scorePage=(scorePage+n+(key is KeyActions.NextWeapon or 'Q'?1:-1))%n;
        return true;
    }
}
