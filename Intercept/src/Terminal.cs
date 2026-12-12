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
    public bool Complete => West >= Target || East >= Target;

    public TerminalState Tick(bool west, bool east, double elapsed)
    {
        var occupancy = (west, east) switch
        {
            (true, true) => Occupancy.Contested,
            (true, false) => Occupancy.West,
            (false, true) => Occupancy.East,
            _ => Occupancy.Empty
        };
        return this with
        {
            Occupancy = occupancy,
            West = occupancy == Occupancy.West ? Math.Min(Target, West + elapsed) : West,
            East = occupancy == Occupancy.East ? Math.Min(Target, East + elapsed) : East
        };
    }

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

    private void UpdateRound(Player player, double dt)
    {
        if (RoundResult.Length > 0)
        {
            if (!MatchComplete && Time >= resultEnds) RestartRound(player);
            return;
        }
        if (Time < freezeEnds) return;

        int west = 0, east = 0;
        bool westHere = false, eastHere = false;
        void Count(bool isEast, V eye)
        {
            if (isEast) { east++; eastHere |= Terminal.Contains(eye); }
            else { west++; westHere |= Terminal.Contains(eye); }
        }
        if (!Dead) Count(PlayerTeam == Team.CT, player.Eye);
        foreach (var bot in Bots)
            if (bot.Alive) Count(bot.IsCt, bot.Eye);

        double activeTime = Math.Max(0, Math.Min(Time, roundEnds) - Math.Max(Time - dt, freezeEnds));
        var before=Terminal.Occupancy;
        CaptureFlag(westHere,eastHere,activeTime);
        if(Terminal.Occupancy!=before && Terminal.Occupancy!=Occupancy.Empty)Cue(Sound.Zone);
        bool eliminated = west == 0 || east == 0;
        if (!eliminated && !Terminal.Complete && Time < roundEnds) return;

        int result = eliminated ? west.CompareTo(east) : Terminal.Complete ? Terminal.West.CompareTo(Terminal.East) :
            Math.Round(Terminal.West, 3).CompareTo(Math.Round(Terminal.East, 3));
        if (result == 0) result = west.CompareTo(east);
        if (result > 0) TWins++;
        if (result < 0) CtWins++;
        bool won = (result > 0) == (PlayerTeam == Team.T);
        Award(result == 0 ? 2900 : won ? 4100 : 3200);
        Cue(won && result!=0 ? Sound.Win : Sound.End);
        roundResult = result == 0 ? new("НИЧЬЯ", "DRAW")
            : MatchComplete ? (won ? new("ПОБЕДА В МАТЧЕ", "MATCH WON") : new("МАТЧ ПРОИГРАН", "MATCH LOST"))
            : won ? new("РАУНД ВЫИГРАН", "ROUND WON") : new("РАУНД ПРОИГРАН", "ROUND LOST");
        resultEnds = Time + ResultDuration;
        Scoped = false;
        CloseMenu();
        player.StopMotion();
    }
}
