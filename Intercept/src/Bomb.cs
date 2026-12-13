namespace CadDustLab;

public readonly record struct BombSite(bool Enabled,int Site,int Nearby,double Progress,bool Defusing)
{
    public int Carrier {get;init;}=-1;
    public int Contacts {get;init;}=0;
    public V? Marker {get;init;}=default;
    public int Limit {get;init;}=7;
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
    public const double PlantTime=2.5,DefuseTime=4,BombTime=40;
    private int armed=-1,workingSite=-1,operatorId=-1;
    private double progress;
    private V? looseCharge;
    private int carrier=-1;
    private V lastCharge;
    private void TrackCharge(Player player)
    {
        if(armed>=0)return;
        if(carrier==0&&!Dead&&PlayerTeam==Team.T){lastCharge=player.Eye;return;}
        if(carrier>0&&Bots.FirstOrDefault(b=>b.Id==carrier&&b.Alive&&!b.IsCt) is {} owner)
        {lastCharge=owner.Eye;return;}
        if(looseCharge==null)
        {
            if(carrier==0)lastCharge=player.Eye;
            else if(Bots.FirstOrDefault(b=>b.Id==carrier) is {} down)lastCharge=down.Eye;
            looseCharge=lastCharge;carrier=-1;
            foreach(var b in Bots)if(!b.IsCt){b.Path.Clear();b.RepathAt=Time;}
        }
        bool Near(V p)=>(p-lastCharge).Length<65&&scene.Trace(p,lastCharge)>.999;
        if(PlayerTeam==Team.T&&!Dead&&Near(player.Eye))carrier=0;
        else if(Bots.FirstOrDefault(b=>b.Alive&&!b.IsCt&&Near(b.Eye)) is {} next)carrier=next.Id;
        if(carrier>=0)
        {
            looseCharge=null;
            foreach(var b in Bots)if(!b.IsCt){b.Path.Clear();b.RepathAt=Time;}
        }
    }
    private void ResetBomb()
    {
        contacts=0;sweepAt=0;alertSite=-1;reportedCharge=null;alertUntil=0;
        foreach(var b in Bots)b.RunningBlade=false;
        armed=workingSite=operatorId=carrier=-1;progress=0;looseCharge=null;
        if(!Demolition)return;
        var attackers=Bots.Where(b=>!b.IsCt).ToArray();
        if(PlayerTeam==Team.T&&(RoundNumber%2==1||attackers.Length==0))carrier=0;
        else if(attackers.Length>0)carrier=attackers[Math.Max(0,RoundNumber/2)%attackers.Length].Id;
    }
    private BombSite BombView()=>new(Demolition,armed,BombSite.At(lastEye),progress,armed>=0)
    {
        Carrier=Side>0&&armed<0?carrier:-1,Limit=RoundLimit,
        Contacts=contacts,
        Marker=!Demolition?null:armed>=0?BombSite.Area(armed).Center:Side>0?
            looseCharge??(carrier==0?lastEye:Bots.FirstOrDefault(b=>b.Id==carrier)?.Eye):reportedCharge
    };
    private V BombGoal(Bot bot)
    {
        int order=0;
        foreach(var ally in Bots){if(ally==bot)break;if(ally.IsCt==bot.IsCt&&ally.Alive)order++;}
        if(!bot.IsCt&&looseCharge is {} spot&&order<2)return spot;
        if(armed>=0)
        {
            if(bot.IsCt&&order<2)return BombSite.Area(armed).Station(order+1);
            return DefendSite(armed,order+2);
        }
        if(bot.IsCt)
        {
            int watch=(order+RoundNumber-1)%2;
            if(alertSite>=0&&Time<alertUntil)watch=alertSite;
            return DefendSite(watch,order);
        }
        int site=(RoundNumber-1)%2;
        if(bot.Id==carrier)return BombSite.Area(site).Station(bot.Id);
        if(order%4==2&&Time-freezeEnds<14)site=1-site;
        return DefendSite(site,order+2);
    }

    private void UpdateBomb(Player player,double dt,bool use,int west,int east)
    {
        TrackCharge(player);ReportSight();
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
        if(!Dead&&use&&(defusing||carrier==0)&&(PlayerTeam==Team.CT)==defusing&&Eligible(player.Eye))
        {
            who=0;site=BombSite.At(player.Eye);
        }
        else
        {
            foreach(var bot in Bots)
            {
                if(!bot.Alive||!defusing&&bot.Id!=carrier||bot.IsCt!=defusing||!Eligible(bot.Eye))continue;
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
