namespace CadDustLab;

public enum ChargeState { Unknown, Carried, Dropped, LastSeen, Planted }
public readonly record struct Sighting(V Position,double At,bool Visible);
public readonly record struct BombSite(bool Enabled,int Site,int Nearby,double Progress,bool Defusing)
{
    public int Carrier {get;init;}=-1;
    public Sighting[] Sightings {get;init;}=Array.Empty<Sighting>();
    public ChargeState State {get;init;}=ChargeState.Unknown;
    public int ReportedSite {get;init;}=-1;
    public V? Marker {get;init;}=default;
    public int Limit {get;init;}=7;
    public string Report(UiLanguage language)
    {
        string L(string a,string b)=>language.Pick(a,b);
        string label=State switch
        {
            ChargeState.Carried=>L("Носитель","Carrier"),
            ChargeState.Dropped=>L("На земле","Dropped"),
            ChargeState.LastSeen=>L("След бомбы","Last seen"),
            _=>L("Нет данных","No signal")
        };
        return !Marker.HasValue?label:label+"  /  "+(ReportedSite>=0?Key(ReportedSite):L("Центр","Middle"));
    }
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
            // The marker uses standing eye height even when the carrier was crouching.
            if(carrier==0&&player.Crouched)lastCharge+=new V(0,0,34);
            looseCharge=lastCharge;carrier=-1;ordersDue=0;
            foreach(var b in Bots)if(!b.IsCt){b.Path.Clear();b.RepathAt=Time;}
        }
        bool Near(V p)=>(p-lastCharge).Length<65&&scene.Trace(p,lastCharge)>.999;
        if(PlayerTeam==Team.T&&!Dead&&Near(player.Eye))carrier=0;
        else if(Bots.FirstOrDefault(b=>b.Alive&&!b.IsCt&&Near(b.Eye)) is {} next)carrier=next.Id;
        if(carrier>=0)
        {
            looseCharge=null;ordersDue=0;
            foreach(var b in Bots)if(!b.IsCt){b.Path.Clear();b.RepathAt=Time;}
        }
    }
    private void ResetBomb()
    {
        ResetSight();
        foreach(var b in Bots)b.RunningBlade=false;
        installed=null;armed=workingSite=operatorId=carrier=-1;progress=0;looseCharge=null;
        if(!Demolition)return;
        var attackers=Bots.Where(b=>!b.IsCt).ToArray();
        if(PlayerTeam==Team.T&&(RoundNumber%2==1||attackers.Length==0))carrier=0;
        else if(attackers.Length>0)carrier=attackers[Math.Max(0,RoundNumber/2)%attackers.Length].Id;
    }
    private V? installed;
    private BombSite BombView()
    {
        bool own=Side>0;
        var state=!Demolition?ChargeState.Unknown:armed>=0?ChargeState.Planted:
            own?(looseCharge!=null?ChargeState.Dropped:ChargeState.Carried):reportState;
        // An observer should not see the opposing team's interaction bar through walls.
        double work=own==(armed<0)?progress:0;
        return new(Demolition,armed,BombSite.At(lastEye),work,armed>=0)
        {
            Carrier=own&&armed<0?carrier:-1,Limit=RoundLimit,
            Sightings=sightings,State=state,ReportedSite=own||armed>=0?-1:alertSite,
            Marker=!Demolition?null:armed>=0?installed??BombSite.Area(armed).Center:own?
                looseCharge??(carrier==0?lastEye:Bots.FirstOrDefault(b=>b.Id==carrier)?.Eye):reportedCharge
        };
    }
    private void UpdateBomb(Player player,double dt,bool use,int west,int east)
    {
        TrackCharge(player);ReportSight();
        if(Time>=ordersDue)RefreshOrders();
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
                // Only react to this bot's own contact. Keep one operator committed
                // once the timer starts, even if a second helper enters the zone.
                if(bot.Id!=operatorId&&bot.TargetId!=0&&roundEnds-Time>(defusing?DefuseTime:PlantTime)+3&&
                    bot.WaitedAtSite<(defusing?3.5:2.25))
                {
                    bot.WaitedAtSite+=dt;continue;
                }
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
        installed=new V(lastCharge.X,lastCharge.Y,Terminal.Center.Z);
        Cue(Sound.Zone);
        RefreshOrders();
        Show("Бомба установлена на "+Terminal.Key,"Planted at "+Terminal.Key);
    }
}
