namespace CadDustLab;

// A person's specialty survives assignment to a vehicle. A crew seat counts once,
// even when the actor is absent from the geometry or a guest controls the slot.
public enum Specialty { None, Commander, Assault, Guard, Medic, Mechanic, Engineer, Prism, Partner, Sniper, Heavy, Pilot }
public enum DutyStatus { Foot, Pilot, Wounded, Returning, Landing }

public sealed partial record ScoreRow
{
    public int Id {get;init;}
    public Specialty Class {get;init;}
    public DutyStatus Status {get;init;}
    public int Seconds {get;init;}
    public bool Joining {get;init;}
    public bool Responding {get;init;}
    internal SectorOrder Assignment {get;init;}
}

public readonly record struct TeamStrength(int Foot,int Pilots,int Wounded,int Returning,int Next)
{
    public int Count=>Foot+Pilots+Wounded+Returning;
    public int Limit {get;init;}=default;
    public int Start {get;init;}=default;
}

public sealed partial record CombatSnapshot
{
    public int HomeAdditions {get;init;}
    public int RivalAdditions {get;init;}
    public TeamStrength Strength(bool east)
    {
        int foot=0,crew=0,injured=0,back=0;
        foreach(var member in Scores)
        {
            if(member.IsCt!=east)continue;
            switch(member.Status)
            {
                case DutyStatus.Pilot: crew++;break;
                case DutyStatus.Wounded: injured++;break;
                case DutyStatus.Returning: case DutyStatus.Landing: back++;break;
                default: foot++;break;
            }
        }
        int mask=(Economy.Home.East==east?Economy.Home:Economy.Rival).Mask;
        bool network=MaxBots<=BattleSize.Network;
        int extra=BattleSize.Extra(BotCount,network);
        bool growth=Rounds&&!Bomb.Enabled&&BotCount>=3&&extra>0;
        int opened=growth?Math.Min(extra,Tech.Places(mask,network)):0;
        int next=!growth||opened>=extra?-1:Tech.NextManpower(mask,network);
        int current=foot+crew+injured+back;
        int start=current-(Economy.Home.East==east?HomeAdditions:RivalAdditions);
        return new(foot,crew,injured,back,next){Start=start,Limit=Math.Max(current,start+opened)};
    }

    // Conquest counts elapsed game time after preparation. Demolition keeps its
    // own countdown. Use completed seconds on every conquest screen.
    public string MatchClock()
    {
        int secs=(int)Math.Max(0,Remaining);
        return $"{secs/60:00}:{secs%60:00}";
    }
}

public sealed partial class Combat
{
    private Specialty SpecialtyOf(Bot b)
    {
        if(!Progression)return Specialty.None;
        if(b==seat)return Specialty.Partner;
        if(b.Pilot||b.CrewKit)return Specialty.Pilot;
        if(b.IsCt&&b.ScoutFrame&&b.Role==0)return Specialty.Prism;
        if(b.Role==0&&b.Commission==Troop.Heavy)return Specialty.Heavy;
        if(b.Role==0&&b.Commission==Troop.Marksman)return Specialty.Sniper;
        return b.Role switch{3=>Specialty.Engineer,2=>b.IsCt?Specialty.Mechanic:Specialty.Medic,
            1=>Specialty.Guard,_=>Specialty.Assault};
    }

    private ScoreRow[] ScoreRows()
    {
        var rows=new ScoreRow[Bots.Count+1];
        bool east=PlayerTeam==Team.CT;
        var mine=PlayerAid();
        int slot=0;
        rows[slot++]=new ScoreRow(Language.Pick("Вы","You"),east,Kills,Deaths,Dead,
            Driving?ChassisName(home.Unit,Side<0,Language):Infiltrator?EdgeName(edgeKit,Language):Armory.Name(Weapon,!Demolition&&Side<0),
            Progression?xp:Money,Infiltrator?Language.Pick("Призма","Prism"):Driving?Language.Pick("Пилот","Pilot"):Language.Pick("Командир","Commander"))
        {
            Class=Infiltrator?Specialty.Prism:Specialty.Commander,
            Status=Driving?DutyStatus.Pilot:landingPlayer?DutyStatus.Landing:!Dead?DutyStatus.Foot:
                mine.Open?DutyStatus.Wounded:DutyStatus.Returning,
            Seconds=Dead&&!landingPlayer?(int)Math.Ceiling(Math.Max(0,deadAt+playerWave-Time)):0
        };
        foreach(var b in Bots)
        {
            bool lost=!b.Alive&&!b.Pilot;
            bool show=Progression&&!b.Enemy&&lost;
            bool inbound=show&&pods.Exists(d=>d.Id==b.Id);
            var duty=b.Pilot?DutyStatus.Pilot:!lost?DutyStatus.Foot:inbound?DutyStatus.Landing:
                show&&HelpWindow(b)>0?DutyStatus.Wounded:DutyStatus.Returning;
            rows[slot++]=new ScoreRow(Demolition?(b.IsCt?"CT ":"T ")+b.Id.ToString("00"):Language.BotName(b.IsCt,b.Id),
                b.IsCt,b.Kills,b.Deaths,lost,b.Pilot?ChassisName(RideOf(b)?.Unit??0,b.IsCt,Language):
                Scout(b)?EdgeName(0,Language):Armory.Name(Kits[b.RunningBlade?"knife":b.WeaponId],!Demolition&&b.IsCt),b.Wallet,JobName(b),OnSite(b),WorkProgress(b))
            {
                Id=b.Id,Class=SpecialtyOf(b),Status=duty,Joining=!b.Enemy&&b.JoinedUntil>Time,
                Assignment=OrderFor(b),
                Responding=Progression&&!b.Enemy&&b.Alive&&(b.Helping>=0||b.FallingBack),
                Seconds=show&&!inbound?(int)Math.Ceiling(Math.Max(0,b.DeadAt+b.WaveDelay-Time)):0
            };
        }
        return rows;
    }
}
