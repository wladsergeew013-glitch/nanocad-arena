namespace CadDustLab;

public enum Occupancy { Empty, West, East, Contested }

public readonly record struct TerminalState(int Index, double West, double East, Occupancy Occupancy)
{
    public const double Target = 18;
    public const double Radius = 138;
    public V Center => new(864, Index == 0 ? 336 : 1008, 64.03);
    public string Key => Index == 0 ? "A" : "B";
    public bool Contains(V position) => Math.Abs(position.X - Center.X) <= Radius &&
        Math.Abs(position.Y - Center.Y) <= Radius;
    public V Station(int botId)
    {
        // Stagger the slots so four players can enter without bunching at the centre.
        double angle = (botId % 5) * (2 * Math.PI / 5);
        return Center + new V(Math.Cos(angle) * 74, Math.Sin(angle) * 74, 0);
    }
}

public sealed partial class Combat
{
    public TerminalState Terminal { get; private set; }

    private void UpdateRound(Player player, double dt, bool use)
    {
        if (RoundResult.Length > 0)
        {
            if (!MatchComplete && Time >= resultEnds) RestartRound(player);
            return;
        }
        if (Time < freezeEnds) return;

        double activeTime=Math.Min(dt,Time-freezeEnds);
        if(Demolition)
        {
            int west=!Dead&&PlayerTeam==Team.T?1:0,east=!Dead&&PlayerTeam==Team.CT?1:0;
            foreach(var bot in Bots)if(bot.Alive){if(bot.IsCt)east++;else west++;}
            UpdateBomb(player,activeTime,use,west,east);
            return;
        }
        SectorTick(activeTime,player);
        if(home.Integrity<=0||rival.Integrity<=0)
            FinishRound(player,home.Integrity==rival.Integrity?0:home.Integrity==0?-Side:Side);
    }

    private void FinishRound(Player player,int result)
    {
        if (result > 0) TWins++;
        if (result < 0) CtWins++;
        bool won = (result > 0) == (PlayerTeam == Team.T);
        Award(result == 0 ? 2900 : won ? 4100 : 3200);
        Cue(won && result!=0 ? Sound.Win : Sound.End);
        roundResult = result == 0 ? new("НИЧЬЯ", "DRAW")
            : MatchComplete ? (won ? new("ПОБЕДА В МАТЧЕ", "MATCH WON") : new("МАТЧ ПРОИГРАН", "MATCH LOST"))
            : won ? new("РАУНД ВЫИГРАН", "ROUND WON") : new("РАУНД ПРОИГРАН", "ROUND LOST");
        if(!Demolition)
            roundResult=result==0?new("НИЧЬЯ","DRAW"):result>0?new("ЯДРО РАЗРУШЕНО","CORE DESTROYED"):new("ШТАБ РАЗРУШЕН","HQ DESTROYED");
        resultEnds = Time + ResultDuration;
        Scoped = false;
        CloseMenu();
        player.StopMotion();
    }
}
