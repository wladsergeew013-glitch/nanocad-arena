namespace CadDustLab;

public readonly record struct BombSite(bool Enabled,int Site,int Nearby,double Progress,bool Defusing)
{
    public static TerminalState Area(int index)=>new(index,0,0,Occupancy.Empty);
    public static int At(V pos)=>Area(0).Contains(pos)?0:Area(1).Contains(pos)?1:-1;
    public static string Key(int site)=>site==0?"A":site==1?"B":"A/B";
}

public sealed partial record CombatSnapshot
{
    public BombSite Bomb {get;init;}
    public string TeamTitle(bool east)=>Bomb.Enabled?
        (east?Language.Pick("ЗАЩИТА","DEFENSE"):Language.Pick("АТАКА","ATTACK")):Language.Side(east);
}

public sealed partial class Combat
{
    public bool Demolition=>scene.Arena.Demolition;
    public const double PlantTime=2.5,DefuseTime=4,BombTime=30;
    private int armed=-1,workingSite=-1,operatorId=-1;
    private double progress;
    private void ResetBomb(){armed=workingSite=operatorId=-1;progress=0;}
    private BombSite BombView()=>new(Demolition,armed,BombSite.At(lastEye),progress,armed>=0);
    private V BombGoal(Bot bot)
    {
        int site=armed>=0?armed:bot.IsCt?(bot.Id/2)%2:(RoundNumber-1)%2;
        return BombSite.Area(site).Station(bot.Id);
    }

    private void UpdateBomb(Player player,double dt,bool use,int west,int east)
    {
        bool defusing=armed>=0;
        if(east==0||(!defusing&&west==0)||Time>=roundEnds)
        {
            bool attackWins=defusing?(Time>=roundEnds||east==0):east==0&&west>0;
            FinishRound(player,attackWins?1:-1);
            return;
        }
        int who=-1,site=-1;
        bool Eligible(V position)
        {
            int here=BombSite.At(position);
            return here>=0&&(!defusing||armed==here);
        }
        if(!Dead&&use&&(PlayerTeam==Team.CT)==defusing&&Eligible(player.Eye))
        {
            who=0;site=BombSite.At(player.Eye);
        }
        else
        {
            foreach(var bot in Bots)
            {
                if(!bot.Alive||bot.IsCt!=defusing||!Eligible(bot.Eye))continue;
                if(who<0||bot.Id==operatorId){who=bot.Id;site=BombSite.At(bot.Eye);}
                if(who==operatorId)break;
            }
        }
        if(who!=operatorId||workingSite!=site)progress=0;
        operatorId=who;workingSite=site;
        if(who<0)return;
        progress=Math.Min(1,progress+dt/(defusing?DefuseTime:PlantTime));
        if(progress<1-1e-8)return;
        progress=0;operatorId=workingSite=-1;
        if(defusing)
        {
            FinishRound(player,-1);
            Show("Обезврежено","Defused");
            return;
        }
        armed=site;Terminal=BombSite.Area(site);roundEnds=Time+BombTime;
        Cue(Sound.Zone);
        foreach(var bot in Bots){bot.RepathAt=0;bot.Path.Clear();bot.Waypoint=0;}
        Show("Бомба установлена на "+Terminal.Key,"Planted at "+Terminal.Key);
    }
}
