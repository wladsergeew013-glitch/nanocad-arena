namespace CadDustLab;

// Restrictions apply to the currently delegated HQ. Direct player actions can
// draw on the reserve. A faction controlled entirely by the AI has no player veto.
public enum Purchase { Grid,Study,Vehicle,Module,Tower,Gear,Transit,Bunker,Cover,Upgrade,Flag,Supply,Refund,Station,Embrasure,Reclaim,Lab,Works,Infantry,Weapon,Support,Grenades,Mine }
internal readonly record struct Payment(int Second,Purchase Kind,int Item,int Influence,double Energy,int Research,bool Staff)
{
    internal int Worker {get;init;}=default;
    internal int Metal {get;init;}=default;
    internal string Title(UiLanguage lang,bool east)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        return Kind switch
        {
            Purchase.Grenades=>L("Гранаты · ","Grenades · ")+Payloads.Name((Payload)Item,east,lang),
            Purchase.Mine=>Payloads.Name(Payload.Mine,east,lang),
            Purchase.Lab=>L("Лаборатория ","Laboratory ")+Item,
            Purchase.Works=>L("Завод ","Factory ")+Item,
            Purchase.Weapon when Item>=0&&Item<Combat.Catalog.Length=>Armory.Name(Combat.Catalog[Item],east),
            Purchase.Weapon=>L("Комплект пехоты","Infantry loadout"),
            Purchase.Infantry=>Army.Name((Troop)Item,east,lang),
            Purchase.Reclaim=>WorkSpecs.Title(Kind,Item,0,lang,east),
            Purchase.Grid=>L("Генератор ","Generator ")+"E"+(Item+1),
            Purchase.Study=>L("Наука · ","Tech · ")+Tech.Topic(Item,east,lang),
            Purchase.Vehicle=>Combat.ChassisName(Item,east,lang),
            Purchase.Module when Item>=1000=>Combat.ChassisName(Item/100%10,east,lang)+" · "+Rig.Name(Item/10%10,Item%10,Item/100%10,lang,east),
            Purchase.Module=>L("Модуль · ","Module · ")+Combat.Attachment(Item,lang),
            Purchase.Tower=>L("Башня базы","Base tower"),
            Purchase.Gear=>L("Снаряжение ","Squad gear ")+Item,
            Purchase.Transit=>east?L("Мини-завод","Assembly plant"):Item==1?L("Капсула + пост","Guarded pod"):L("Капсула","Drop pod"),
            Purchase.Bunker=>L("Бункер ","Bunker ")+(char)('A'+Item),
            Purchase.Cover=>L("Укрытие ","Cover ")+(char)('A'+Item),
            Purchase.Station=>L("Станция ","Station ")+(char)('A'+Item),
            Purchase.Embrasure=>L("Амбразура ","Gunport ")+(char)('A'+Item),
            Purchase.Upgrade=>L("Усиление ","Upgrade ")+(char)('A'+Item),
            Purchase.Flag=>L("Башня ","Sentry ")+(char)('A'+Item),
            Purchase.Support=>CallRules.Name(Item,east,lang),
            Purchase.Supply=>L("Снабжение","Crate"),
            _=>L("Возврат","Refund")
        };
    }
}
internal sealed record FundView(int Blocked,int Cash,int Energy,int Research,Payment[] Entries,int Page,int Pages,int Total);
public sealed partial record CombatSnapshot { internal FundView? Fund {get;init;} }

public sealed partial class Combat
{
    private sealed class Treasury
    {
        public int Blocked,Cash,Energy,Research;
        public bool Automatic=true;
        public readonly List<Payment> Entries=new(80);
        public bool Permits(Purchase kind)
        {
            if(kind==Purchase.Lab)kind=Purchase.Study;
            if(kind==Purchase.Works)kind=Purchase.Vehicle;
            if(kind is Purchase.Infantry or Purchase.Support or Purchase.Grenades)kind=Purchase.Gear;
            if(kind is Purchase.Mine or Purchase.Flag or Purchase.Cover or Purchase.Bunker or Purchase.Upgrade or Purchase.Station or Purchase.Embrasure)kind=Purchase.Tower;
            return (Blocked&(1<<(int)kind))==0;
        }
    }
    private bool fundOpen;
    private int fundPage;
    private FundView? Ledger()
    {
        if(!fundOpen||!MapOpen)return null;
        var f=home.Funds;
        int pages=Math.Max(1,(f.Entries.Count+7)/8),page=Math.Min(fundPage,pages-1);
        return new(f.Blocked,f.Cash,f.Energy,f.Research,f.Entries.Skip(page*8).Take(8).ToArray(),page,pages,f.Entries.Count);
    }
    private bool WithinLimits(Base team,Purchase kind,int cash=0,int energy=0,int research=0)
    {
        int metal=WorkSpecs.Metal(kind);
        if(!Allied(team))return team.HQ.Metal>=metal;
        var f=team.Funds;
        var held=MaterialsHeld();
        return f.Permits(kind)&&(metal==0||team.HQ.Metal-held.Metal>=metal)&&(cash==0||TeamCredits-cash-held.Cash>=f.Cash)&&
            (energy==0||team.Power-energy-held.Energy>=f.Energy)&&(research==0||team.Science-research>=f.Research);
    }
    partial void ObserveEnlistment(bool east,int cash);
    partial void ObserveReceipt(bool east,Payment item);
    private void EnterPayment(Base team,Purchase kind,int cash,double energy,int research,bool staff,int item,int worker=0,int reclaimed=0)
    {
        team.HQ.GridAccount.Record(kind,energy);
        int metal=WorkSpecs.Metal(kind)-reclaimed;
        var line=new Payment((int)Remaining,kind,item,cash,energy,research,staff){Worker=worker,Metal=metal};
        var rows=team.Funds.Entries;
        if(rows.Count>=80)rows.RemoveAt(rows.Count-1);
        rows.Insert(0,line);
        bool east=team.HQ==BaseFor(true).HQ;
        ObserveReceipt(east,line);
        if(kind==Purchase.Infantry)ObserveEnlistment(east,cash);
        string title=line.Title(Language,east);
        team.Expense=title+"  "+(kind is Purchase.Refund or Purchase.Reclaim?"+":"−")+
            (research>0?research+Language.Pick(" ОИ"," RP"):metal!=0?Math.Abs(metal)+Language.Pick(" М"," M"):
            Math.Abs(cash)+Language.Pick(" ВЛ"," INF"));
        if(reviewHost!=null)
        {
            string note=UiLanguage.Russian.Faction(east)+" · "+(worker>0?"Инженер #"+worker:staff?"Штаб":"Игрок")+" · "+line.Title(UiLanguage.Russian,east);
            if(kind==Purchase.Tower)note+=" · ур. "+(team.TowerTier+1);
            if(kind==Purchase.Grid)note+=" · ур. "+(grid[item].Tier+1);
            if(cash!=0)note+=" "+(-cash)+" ВЛ";
            if(energy!=0)note+=" "+(-energy).ToString("0.#")+" Э";
            if(research!=0)note+=" "+(-research)+" ОИ";
            if(metal!=0)note+=" "+(-metal)+" М";
            JournalEvent(note);
        }
    }
    private bool Pay(Base team,Purchase kind,int cash,int energy=0,int research=0,int item=0,bool? automatic=null,int worker=0)
    {
        bool staff=automatic??(planning||!Allied(team));
        int metal=WorkSpecs.Metal(kind);
        if(team.HQ.Metal<metal)
        {
            if(!staff)Show($"Нужно {metal} М   /   M → N → 9",$"Need {metal} M   /   M → N → 9");
            return false;
        }
        if(cash<0||energy<0||research<0||(Allied(team)?TeamCredits:enemyCredits)<cash||team.Power<energy||team.Science<research)return false;
        if(Allied(team)&&kind is (Purchase.Grid or Purchase.Tower or Purchase.Cover or Purchase.Flag or Purchase.Bunker or Purchase.Upgrade or Purchase.Station or Purchase.Embrasure)&&SiteReserved(kind,item))
        {
            if(!staff)Show("Заказ уже у инженера","Engineer already assigned");
            return false;
        }
        if(staff&&!WithinLimits(team,kind,cash,energy,research))return false;
        if(!staff&&Allied(team))
        {
            var held=MaterialsHeld();
            if(TeamCredits-cash<held.Cash||team.Power-energy<held.Energy||team.HQ.Metal-metal<held.Metal)
            {
                Show("Ресурсы отложены инженеру. N → X для отмены","Reserved for construction. N then X to cancel");return false;
            }
        }
        if(Allied(team))TeamCredits-=cash;else enemyCredits-=cash;
        team.Power-=energy;team.Science-=research;team.HQ.Metal-=metal;
        EnterPayment(team,kind,cash,energy,research,staff,item,worker);
        return true;
    }
    private void RefundPod(DropPod pod)
    {
        Base team=BaseFor(false);
        int credit=Math.Min(Fare+(pod.Guarded?GuardFee:0),5000-(Allied(team)?TeamCredits:enemyCredits));
        double restored=pod.Guarded?GuardPower:0;
        if(Allied(team))TeamCredits+=credit;else enemyCredits+=credit;
        if(pod.Guarded)team.Power+=GuardPower;
        EnterPayment(team,Purchase.Refund,-credit,-restored,0,pod.Staff,0);
        podReady.Remove(pod.Id);
    }

    private void FundKey(int key,bool decrease=false)
    {
        var f=home.Funds;
        if(key is 'Y' or 'M' or 27){fundOpen=false;noticeUntil=0;return;}
        if(key=='C'){CloseMenu();return;}
        if(key=='T'){ToggleEconomy();return;}
        if(key==0xBC||key==0xBE)
        {
            fundPage=Math.Clamp(fundPage+(key==0xBC?-1:1),0,Math.Max(0,(f.Entries.Count-1)/8));
            return;
        }
        int delta=decrease?-1:1;
        switch(key)
        {
            case >= '1' and <= '7':f.Blocked^=1<<(key-'1');break;
            case '8':f.Cash=Math.Clamp(f.Cash+250*delta,0,5000);break;
            case '9':f.Energy=Math.Max(f.Energy+5*delta,0);break;
            case '0':f.Research=Math.Clamp(f.Research+5*delta,0,100);break;
            case 'R':f.Cash=f.Energy=f.Research=f.Blocked=0;break;
            default:return;
        }
        if(autoPlant&&Side<0&&buildSite.HasValue&&!WithinLimits(home,Purchase.Transit,FactoryCost,20))
        {builder=-1;buildSite=null;building=0;autoPlant=false;}
        if(home.HQ.Queue.RemoveAll(q=>RestrictedOrder(q.Unit))>0)
        {
            planAt=Time;
            Show("Заказ снят по ограничениям штаба","Order removed by HQ limits");
        }
        Cue(Sound.Order);
        JournalEvent($"Лимиты штаба   /   Резерв {f.Cash} ВЛ   {f.Energy} Э   {f.Research} ОИ   /   Отключено {f.Blocked}");
    }
}
