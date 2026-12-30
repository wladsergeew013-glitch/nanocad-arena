namespace CadDustLab;

// Only the rewards earned in this life are tickets. Slots 5 and 6 are
// alternative patterns for one strike, so they spend the same ticket.
public static class CallRules
{
    public const int StrikePass=1<<4,CruiserPass=1<<6;
    internal const int ScanAt=3,StrikeAt=5,CruiserAt=7;
    public static int Progress(int total)=>total%CruiserAt;
    public static int Until(int total,int threshold)
    {
        int left=threshold-Progress(total);
        return left>0?left:left+CruiserAt;
    }
    internal const double ScanDuration=3,ScanPeriod=12;
    public static int Price(int slot)=>slot switch{1=>350,2=>500,3 or 4=>150,_=>0};
    internal static double Recovery(int slot)=>slot switch{1=>20,2=>40,3 or 4=>14,_=>0};
    internal static string Name(int slot,bool east,UiLanguage language)
    {
        string L(string a,string b)=>language.Pick(a,b);
        return slot switch
        {
            1=>east?"RIFT":L("Ледокол","Icebreaker"),
            2=>east?L("Автотурель","Sentry"):L("Станция","Station"),
            3=>L("Аптечка","Medkit"),4=>L("Боезапас","Ammo"),
            5=>L("Налёт","Area strike"),6=>L("Проход","Strafing run"),
            7=>L("Боевой крейсер","Battlecruiser"),
            _=>L("Разведка","Recon")
        };
    }
}

// A second lap may finish before the first ship leaves the sky. A mask alone
// cannot represent both unused calls. Only commit spends a charge.
internal struct RewardStock
{
    internal int Strikes {get;private set;}
    internal int Cruisers {get;private set;}
    internal readonly int Mask=>(Strikes>0?CallRules.StrikePass:0)|(Cruisers>0?CallRules.CruiserPass:0);
    internal void Grant(int pass)
    {
        if(pass==CallRules.StrikePass)Strikes++;
        else if(pass==CallRules.CruiserPass)Cruisers++;
    }
    internal void Spend(int pass)
    {
        if(pass==CallRules.StrikePass&&Strikes>0)Strikes--;
        else if(pass==CallRules.CruiserPass&&Cruisers>0)Cruisers--;
        else throw new InvalidOperationException("No earned support call");
    }
}

public readonly record struct CallBudget(int Available,int Launcher,int Station,int Medkit,int Ammo)
{
    public int Wait(int slot)=>slot switch{1=>Launcher,2=>Station,3=>Medkit,4=>Ammo,_=>0};
}

public readonly record struct RadarSignal(bool Online,double Next)
{
    public bool Scanning=>Online&&Next>CallRules.ScanPeriod-CallRules.ScanDuration;
}

public sealed partial class Combat
{
    // Keep both clocks on the faction HQ. Respawning, swapping chassis or
    // switching back to this team cannot shorten delivery times.
    private sealed class CallTimers
    {
        public readonly double[] Player=new double[4],Staff=new double[4];
        public double StaffAt,Survey=-1;
    }
    private CallBudget BudgetView()
    {
        var clocks=home.HQ.Calls.Player;
        int Wait(int i)=>(int)Math.Ceiling(Math.Max(0,clocks[i]-Time));
        return new(Math.Max(0,TeamCredits-MaterialsHeld().Cash),Wait(0),Wait(1),Wait(2),Wait(3));
    }
    private string CallProblem(int slot)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        var budget=BudgetView();
        int wait=budget.Wait(slot),missing=CallRules.Price(slot)-budget.Available;
        if(wait>0)return L("Ожидание ","Wait ")+wait+L(" с"," s");
        if(missing>0)return L("Не хватает ","Need ")+missing+L(" ВЛ"," INF");
        return "";
    }
    private bool StaffCanOrder(Base team,int slot)
    {
        // All computer-controlled soldiers draw on one allowance per team.
        // Leave funds for recruiting and construction even in a 64v64 match.
        var clocks=team.HQ.Calls;
        if(Remaining<24||Time<clocks.StaffAt||Time<clocks.Staff[slot-1])return false;
        if(Allied(team)&&(!team.Funds.Automatic||!team.Funds.Permits(Purchase.Support)))return false;
        return (Allied(team)?TeamCredits:enemyCredits)>=1600+CallRules.Price(slot);
    }
    private bool PayCall(int slot,Bot? caller=null)
    {
        bool east=caller?.IsCt??(Side<0);
        if(slot is <1 or >4||east&&slot>=3||!Progression||!CanFight||MatchComplete)return false;
        var team=BaseFor(east);
        var clocks=team.HQ.Calls;
        bool staff=caller!=null;
        if(staff?!caller!.Alive||!StaffCanOrder(team,slot):Dead||Driving||Time<clocks.Player[slot-1])return false;
        if(!Pay(team,Purchase.Support,CallRules.Price(slot),item:slot,automatic:staff))return false;
        (staff?clocks.Staff:clocks.Player)[slot-1]=Time+CallRules.Recovery(slot);
        if(staff)clocks.StaffAt=Time+18;
        return true;
    }

    private bool RadarCrew(bool east)
    {
        if(east==(Side<0)&&!Dead&&run>=CallRules.ScanAt)return true;
        foreach(var b in Bots)
            if(b.IsCt==east&&b.Health>0&&!b.Taken&&b.Streak>=CallRules.ScanAt)return true;
        return false;
    }
    private RadarSignal Radar(bool east)
    {
        double start=BaseFor(east).HQ.Calls.Survey;
        if(start<0||!CanFight||!RadarCrew(east))return default;
        double age=Math.Max(0,Time-start);
        return new(true,CallRules.ScanPeriod-age%CallRules.ScanPeriod);
    }
    private void CheckRadar()
    {
        if(home.HQ.Calls.Survey>=0&&!RadarCrew(Side<0))home.HQ.Calls.Survey=-1;
        if(rival.HQ.Calls.Survey>=0&&!RadarCrew(Side>0))rival.HQ.Calls.Survey=-1;
    }
    internal void Earn(Bot? actor)
    {
        if(!Progression||resolvingStrike||(actor==null?Dead:actor.Health<=0||actor.Taken))return;
        int n=actor==null?++run:++actor.Streak;
        int step=CallRules.Progress(n-1)+1;
        if(step is not (CallRules.ScanAt or CallRules.StrikeAt or CallRules.CruiserAt))return;
        bool east=actor?.IsCt??(Side<0);
        if(step==CallRules.ScanAt)
        {
            // Multiple living observers keep a single periodic sweep alive.
            var timers=BaseFor(east).HQ.Calls;
            if(timers.Survey<0)timers.Survey=Time;
        }
        else
        {
            int reward=step==CallRules.StrikeAt?CallRules.StrikePass:CallRules.CruiserPass;
            if(actor==null)stock.Grant(reward);else actor.Stock.Grant(reward);
        }
        string action=step switch{CallRules.ScanAt=>"Разведка",CallRules.StrikeAt=>"Обстрел",_=>"Боевой крейсер"};
        JournalEvent($"#{actor?.Id??0}   Серия {n}   /   {action}");
        if(actor!=null)return;
        if(step==CallRules.ScanAt)Show($"Серия {n}   /   Разведка каждые 12 с",$"Streak {n}   /   Recon every 12 s");
        else if(step==CallRules.StrikeAt)Show($"Серия {n}   /   Обстрел   Q 5 или Q 6",$"Streak {n}   /   Strike   Q 5 or Q 6");
        else Show($"Серия {n}   /   Боевой крейсер   Q 7",$"Streak {n}   /   Battlecruiser   Q 7");
        Cue(Sound.Order);
    }
}
