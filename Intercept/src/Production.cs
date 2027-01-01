namespace CadDustLab;
public sealed partial record CombatSnapshot { public int OpponentBonus {get;init;} }

public sealed partial class Combat
{
    // Only the uncommanded opponent in a solo field match. Automating the
    // player's treasury never qualifies it. No starting funds or free respawns.
    private int OpponentBonus=>LocalChallenge&&Progression&&BotCount>=3&&enemyIncome is {} fixedBonus
        ?fixedBonus:ProductionBonus(Difficulty,Progression,BotCount,link!=null);
    internal static int ProductionBonus(int level,bool field,int bots,bool network)=>
        !field||bots<3||network?0:level switch{1=>10,2=>15,3=>20,_=>0};

    private static int WithBonus(int amount,int floor,int percent,ref int fraction)
    {
        if(percent==0||amount<=floor)return amount;
        int n=(amount-floor)*percent+fraction;
        fraction=n%100;
        return amount+n/100;
    }
    private int PayProduction(int side,Headquarters hq)
    {
        int percent=side==Side?0:OpponentBonus;
        hq.Metal+=WithBonus(MetalIncome(yards,side),BaseMetal,percent,ref hq.MetalRemainder);
        return WithBonus(Income(side),HeadquartersIncome(BotCount,hq.Mask),percent,ref hq.CashRemainder);
    }
    internal const int BaseMetal=3,BaseInfluence=320,YardYield=9;
    internal const double SciencePerSector=.15,WavePerSector=.5;
}
