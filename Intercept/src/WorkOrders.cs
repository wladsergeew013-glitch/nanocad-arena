namespace CadDustLab;

// A public value record lets the folder co-op client display the construction
// without exposing the live bot to a renderer or giving it control of payment.
public readonly record struct JobView(int Worker,bool East,V Feet,V Target,Purchase Kind,int Slot,
    int Level,int Progress,bool Directed,bool Paused,int Cash,int Energy)
{
    internal string Title(UiLanguage lang)=>WorkSpecs.Title(Kind,Slot,Level,lang,East);
    internal string State(UiLanguage lang)=>Paused?lang.Pick("Пауза ","Paused ")+Progress+"%":
        Progress==0?lang.Pick("В пути","En route"):(Kind==Purchase.Reclaim?
        Slot<0?lang.Pick("Захват ","Capture "):lang.Pick("Разбор ","Recover "):StructureSite.Stage(Progress,lang)+" ")+Progress+"%";
}
internal readonly record struct BuildView(bool Delegated,int Engineer,string State,string Location,
    V? Target,bool Ready,int Cash,int Energy,bool CanCancel);
public sealed partial record CombatSnapshot
{
    public JobView[] Projects {get;init;}=Array.Empty<JobView>();
    internal BuildView Blueprint {get;init;}
}
internal static class WorkSpecs
{
    internal static readonly Purchase[] Items={Purchase.Bunker,Purchase.Cover,Purchase.Grid,Purchase.Upgrade,Purchase.Flag,Purchase.Tower,Purchase.Station,Purchase.Embrasure,Purchase.Reclaim};
    internal static int Metal(Purchase kind)=>kind switch
    {
        Purchase.Mine=>8,Purchase.Lab=>24,Purchase.Works=>36,
        Purchase.Cover=>20,Purchase.Bunker=>52,Purchase.Station=>36,Purchase.Embrasure=>32,
        Purchase.Tower=>36,Purchase.Upgrade=>40,Purchase.Flag=>46,_=>0
    };
    internal static string Cost(Purchase kind,int cash,int energy,UiLanguage lang)
    {
        string value=cash>0?cash+lang.Pick(" ВЛ"," INF"):"";
        if(energy>0)value+=(cash>0?"  ":"")+energy+lang.Pick(" Э"," E");
        int metal=Metal(kind);
        if(metal>0)value+=(value.Length>0?"  ":"")+metal+lang.Pick(" М"," M");
        return value;
    }
    internal static (int Cash,int Energy) Price(Purchase item,int level)=>item switch
    {
        Purchase.Works=>level==1?(520,4):(730,12),
        Purchase.Lab=>level switch{1=>(400,0),2=>(480,6),_=>(660,12)},
        Purchase.Grid=>(600,0),Purchase.Tower=>(level==1?Orders.Price:800,10),
        Purchase.Flag=>(800,15),Purchase.Bunker or Purchase.Cover or Purchase.Reclaim=>(0,0),
        Purchase.Upgrade=>(550,10),Purchase.Transit=>(1000,20),
        Purchase.Station=>(0,4),Purchase.Embrasure=>(320,6),
        _=>throw new ArgumentOutOfRangeException(nameof(item))
    };
    internal static string Title(Purchase kind,int index,int level,UiLanguage lang,bool east)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        char letter=(char)('A'+index);
        return kind switch
        {
            Purchase.Reclaim=>index<0?L("Захват М","Capture M")+(-index):index>=Sector.Facilities?
                L("Остов техники","Vehicle wreck"):L("Разбор ","Salvage ")+(char)('A'+Combat.FacilityId(index)),
            Purchase.Lab=>L("Лаборатория ","Laboratory ")+level,
            Purchase.Works=>L("Завод ","Factory ")+level,
            Purchase.Grid=>L("Генератор E","Generator E")+(index+1)+"   L"+level,
            Purchase.Flag=>L("Редут ","Post ")+letter,
            Purchase.Tower=>L("Башня базы","Base tower")+"   L"+level,
            Purchase.Bunker=>L("Бункер ","Bunker ")+letter,
            Purchase.Cover=>L("Укрытие ","Cover ")+letter,
            Purchase.Station=>L("Станция снабжения ","Field station ")+letter,
            Purchase.Embrasure=>L("Огневая ячейка ","Gunport ")+letter,
            Purchase.Upgrade=>(east?L("Ремонтный узел ","Repair "):L("Автобашня ","Sentry "))+letter,
            _=>L("Мини-завод","Assembly")
        };
    }
}
public sealed partial class Combat
{
    private bool delegateWork;
    private int namedEngineer;
    private int ExpectedLevel(Purchase kind,int n,bool east)=>kind switch
    {
        Purchase.Lab=>BaseFor(east).HQ.Lab+1,Purchase.Works=>BaseFor(east).HQ.Works+1,
        Purchase.Grid=>grid[n].Tier+1,Purchase.Tower=>BaseFor(east).TowerTier+1,
        Purchase.Upgrade or Purchase.Embrasure=>2,_=>1
    };
    private V JobTarget(Purchase kind,int n,bool east)=>kind switch
    {
        Purchase.Lab or Purchase.Works=>CampusPad(n)+new V(0,0,64.03),
        Purchase.Reclaim=>RecoverySpot(n),Purchase.Grid=>grid[n].Point,Purchase.Tower=>Strongholds.Defense(east),
        Purchase.Flag=>sectors[n].Center,Purchase.Transit=>buildSite??default,
        _=>Facility(n,kind switch{Purchase.Cover or Purchase.Embrasure=>1,Purchase.Station=>2,_=>0})+new V(0,0,64.03)
    };
    private JobView[] Sites()
    {
        if(!Progression)return Array.Empty<JobView>();
        List<JobView>? jobs=null;
        foreach(var b in Bots)
        {
            if(!b.Alive)continue;
            bool plant=builder==b.Id&&buildSite!=null;
            if(!plant&&b.Project==null)continue;
            var kind=plant?Purchase.Transit:b.Project!.Kind;
            int slot=plant?0:b.Project!.Slot;
            int level=plant?1:b.Project!.Level;
            var target=JobTarget(kind,slot,b.IsCt);
            int pct=plant?(int)(100*building/PlantSeconds):WorkProgress(b,true);
            var (cost,power)=WorkSpecs.Price(kind,level);
            // No map, HUD or order data for the opposing team. A scaffold
            // under construction can still be seen in the world at the site.
            (jobs??=new(2)).Add(new(b.Id,b.IsCt,b.Eye,target,kind,slot,level,Math.Clamp(pct,0,99),
                plant?!autoPlant:b.Project!.Directed,plant?!AssemblingPlant&&pct>0:b.HitUntil>Time||pct>0&&!OnSite(b),cost,power));
        }
        if(toolSite is {} site&&!Dead&&!Driving)
        {
            var (cost,power)=WorkSpecs.Price(site.Kind,site.Level);
            int pct=Math.Min(99,(int)(ProgressAt(Side<0,site)*100/site.Duration));
            (jobs??=new(2)).Add(new(0,Side<0,lastEye,site.Site,site.Kind,site.Slot,site.Level,pct,true,toolTick<Time-.1,cost,power));
        }
        if(builder==0&&buildSite is {} pad)
            (jobs??=new(2)).Add(new(0,true,lastEye,pad,Purchase.Transit,0,1,
                Math.Clamp((int)(building*100/PlantSeconds),0,99),true,!AssemblingPlant,FactoryCost,20));
        // A job is keyed by the site. Its physical frame stays up when its
        // assigned engineer is killed, leaves, or gets another order.
        for(int side=0;side<2;side++)
        {
            bool east=side==1;
            var h=BaseFor(east).HQ;
            if(h.Expansion is not {} kind||h.Builder!=0)continue;
            int k=CampusSlot(east,kind==Purchase.Lab);
            var target=JobTarget(kind,k,east);
            bool mine=east==(Side<0)&&!Dead&&Time-h.Touch<=.1;
            (jobs??=new(2)).Add(new(mine?0:-1,east,mine?lastEye:target,target,kind,k,
                ExpectedLevel(kind,k,east),Math.Min(99,(int)(100*h.Built/h.Duration)),false,!mine,0,0));
        }
        foreach(var entry in construction)
        {
            var (east,kind,k)=entry.Key;
            var (level,built)=entry.Value;
            if(built<=0||level!=ExpectedLevel(kind,k,east))continue;
            bool exists=false;
            if(jobs!=null)foreach(var other in jobs)
                if(other.Kind==kind&&other.Slot==k&&other.East==east){exists=true;break;}
            if(exists)continue;
            var target=JobTarget(kind,k,east);
            var order=new Work(kind,k,target,false,level);
            (jobs??=new(2)).Add(new(-1,east,target,target,kind,k,level,
                Math.Clamp((int)(100*built/order.Duration),1,99),false,true,0,0));
        }
        return jobs?.ToArray()??Array.Empty<JobView>();
    }
    private Bot? Foreman()
    {
        Bot? best=null;
        foreach(var b in Bots)
        {
            if(b.Enemy||b.Role!=3||b.Taken||b==seat||namedEngineer>0&&namedEngineer!=b.Id)continue;
            if(b.Project is {Directed:true})return b;
            if(best==null||b.Alive&&!best.Alive)best=b;
            if(b.Alive&&b.Id!=builder&&!EnRoute(b)&&!b.Priority.HasValue)return b;
        }
        return best;
    }
    private void OpenBuild(bool assign)
    {
        namedEngineer=direct&&assign?Squad().FirstOrDefault(b=>b.Role==3&&Picked(b))?.Id??0:0;
        dragTask=null;dragOrigin=null;direct=false;
        buildMode=1;delegateWork=assign||Dead||Foreman()?.Project?.Directed==true;noticeUntil=0;
    }
    private void SwitchBuilder()
    {
        if(Dead){Show("После высадки доступна стройка штабом","Deploy to build directly");return;}
        delegateWork=!delegateWork;
        if(!delegateWork&&buildMode>4)buildMode=1;
        noticeUntil=0;
    }
    private void LocateJob()
    {
        var b=Foreman();
        if(b==null){Show("В отряде нет инженера","No engineer in this squad");return;}
        V focus=b.Project is {} job?JobTarget(job.Kind,job.Slot,b.IsCt):
            b.Id==builder&&buildSite is {} site?site:b.Eye;
        mapView=new TacticalView(Math.Max(2,mapView.Level),0,0).CenterAt(focus);
        pointer=mapView.Plot(focus);LocatePointer();
    }
    private void CancelAssignment()
    {
        if(!delegateWork){toolSite=null;return;}
        if(Foreman() is not {Project:{Directed:true}} worker)return;
        if(worker.Project.Campus){Show("Заказ уже оплачен штабом","HQ order already paid");return;}
        StopWork(worker,"отозван командиром");Cue(Sound.Order);
        Show("Заказ отозван. Расходов нет","Cancelled. No charge");
    }
    private BuildView PreviewBuild(UiLanguage lang,out Bot? engineer,out int slot)
    {
        engineer=null;slot=-1;
        if(buildMode<1||buildMode>WorkSpecs.Items.Length||!MapOpen||Demolition)return default;
        var item=WorkSpecs.Items[buildMode-1];
        bool east=Side<0;
        string L(string ru,string en)=>lang.Pick(ru,en);
        int n=0;
        V? aim=null;
        if(item==Purchase.Reclaim)
        {
            if(MarkedSalvage(out n))aim=RecoverySpot(n);
        }
        else if(item==Purchase.Tower)aim=Strongholds.Defense(east);
        else if(item==Purchase.Grid)
        {
            double near=235;
            for(int i=0;i<grid.Length;i++)
            {
                double d=(cursor-grid[i].Point).Length;
                if(d>=near)continue;
                n=i;near=d;aim=grid[i].Point;
            }
        }
        else
        {
            foreach(var s in sectors)
                if((cursor-s.Center).Length<=235||delegateWork&&Across(cursor,JobTarget(item,s.Id,east))<=76)
                {n=s.Id;aim=JobTarget(item,n,east);break;}
        }
        slot=n;
        var b=engineer=Foreman();
        bool assigned=delegateWork&&b?.Project?.Directed==true;
        int level=ExpectedLevel(item,n,east);
        var (cash,power)=WorkSpecs.Price(item,level);
        string title="";
        BuildView State(string hint,bool allowed=false)=>new(delegateWork,b?.Id??0,hint,title,aim,allowed,cash,power,assigned);
        if(aim==null)return State(item==Purchase.Reclaim?L("Укажите М, остов или чужую постройку","Pick M, a wreck or an enemy structure"):
            item==Purchase.Grid?L("Выберите узел E в зоне обзора","Pick a visible E node"):L("Укажите безопасный флаг команды","Pick a secure allied flag"));
        if(item==Purchase.Grid&&!Intel(aim.Value,east))
        {title=L("Узел E","Node E")+(n+1);return State(L("Нет обзора","Out of sight"));}
        title=WorkSpecs.Title(item,n,level,lang,east);
        if(!CanFight)return State(L("Дождитесь начала боя","Wait for deployment"));
        if(item==Purchase.Reclaim)
        {
            if(!CanSalvage(n,Side))return State(n<0?L("Площадка уже ваша или оспаривается","Already secured or contested"):
                n>=Sector.Facilities?L("Остов ещё горит","Wreck still burning"):
                L("Сначала закрепитесь у флага","Secure the flag first"));
            if(n>=0)title+="   +"+SalvageYield(n)+L(" М"," M");
        }
        else if(item==Purchase.Grid)
        {
            if(grid[n].Owner==-Side)return State(L("Узел занят врагом","Enemy node"));
            if(level>3){title=WorkSpecs.Title(item,n,3,lang,east);return State(L("Третий уровень уже открыт","Maximum level reached"));}
            if(level>1&&level>home.Research)return State(L("Изучите следующий уровень техники","Research next vehicle tier"));
            if(Time<damagedUntil[Sector.GridStart+n])return State(L("Площадка восстанавливается","Pad cooling down"));
        }
        else if(item==Purchase.Tower)
        {
            if(Time<home.Rebuild)return State(L("Башня восстанавливается","Tower cooling down"));
            if(level>3){title=WorkSpecs.Title(item,n,3,lang,east);return State(L("Максимальный уровень","Maximum level reached"));}
            if(level>1+Math.Min(2,Tech.Level(home.Mask,0)))return State(L("Нужно исследование защиты","Research defenses"));
        }
        else
        {
            if(sectors[n].Owner!=Side)return State(L("Сначала захватите флаг","Capture the flag first"));
            if(sectors[n].Contested)return State(L("Сектор оспаривается","Contested sector"));
            if(item==Purchase.Flag)
            {
                if(sectors[n].Hull!=0)return State(L("Редут уже активен","Post already active"));
                if(sectors[n].Rebuild>Time)return State(L("Идёт восстановление","Pad cooling down"));
            }
            else if(item==Purchase.Embrasure)
            {
                int k=n+Sector.Count;
                if(!HasWall(k,Side))return State(L("Сначала постройте укрытие   /   2","Build friendly cover first   /   2"));
                if((improved&(1<<k))!=0)return State(L("Турель уже установлена","Gun already installed"));
            }
            else if(item==Purchase.Upgrade)
            {
                if(!scene.Shelters.Any(w=>w.Slot==n&&w.Side==Side))return State(L("Нужен свой бункер","Allied bunker required"));
                if((improved&(1<<n))!=0)return State(L("Уже улучшено","Already upgraded"));
            }
            else
            {
                int k=Sector.Slot(n,item==Purchase.Station?2:item==Purchase.Cover?1:0);
                if(endurance[k]!=0)return State(HasWall(k,Side)?L("Площадка занята","Pad occupied"):
                    L("9   Разберите чужую постройку","9   Salvage the enemy structure"));
                if(Time<damagedUntil[k])return State(L("Площадка восстанавливается","Pad cooling down"));
            }
        }
        if(assigned)return State(L("Сначала завершите заказ или нажмите X","Finish the current job or press X"));
        int metal=WorkSpecs.Metal(item);
        if(home.HQ.Metal<metal)return State(L("Нужно металла   ","Metal required   ")+metal+L("   /   9   Сбор","   /   9   Salvage"));
        if(TeamCredits<cash||home.Power<power)return State(L("Не хватает ресурсов","Insufficient resources"));
        foreach(var other in Bots)
            if(!other.Enemy&&other.Project is { } w&&w.Kind==item&&w.Slot==n&&(other!=b||!delegateWork))
                return State(L("На объекте уже работает инженер","Site assigned to an engineer"));
        var held=MaterialsHeld();
        if(TeamCredits-held.Cash<cash||home.Power-held.Energy<power||home.HQ.Metal-held.Metal<metal)
            return State(L("Часть ресурсов отложена инженеру","Resources reserved for construction"));
        if(!delegateWork)return State(L("Отметьте место. На площадке удерживайте E","Mark the site. Hold E on location"),true);
        if(b==null)return State(L("В отряде нет инженера","No engineer in this squad"));
        if(b.Pilot||EnRoute(b))return State(L("Инженер назначен пилотом","Engineer assigned as pilot"));
        if(!b.Alive)return State(L("Инженер ждёт высадки","Engineer awaiting deployment"));
        if(b.Id==builder)return State(L("Завершает мини-завод","Assembling a mini-factory"));
        if(b.Priority.HasValue)return State(L("Снимите личный приказ в отряде","Clear personal orders in squad"));
        if(!WithinLimits(home,item,cash,power))return State(L("Резерв или запрет штаба   /   Y","HQ limits or reserve   /   Y"));
        return State(L("ЛКМ или Enter   /   Назначить","Click or Enter   /   Assign"),true);
    }
    private void AssignSite()
    {
        var view=PreviewBuild(Language,out var b,out var n);
        if(!view.Ready||b==null){if(!view.CanCancel)Show(view.State,view.State);return;}
        var kind=WorkSpecs.Items[buildMode-1];
        var work=NewSite(b,kind,n,true);
        if(work==null){Show("Нет свободного подхода","No clear approach");return;}
        if(b.Project!=null)StopWork(b,"замена по приказу");
        StartJob(b,work);
        string label="#"+b.Id+"   /   "+view.Location;
        Show("Назначен инженер "+label,"Engineer assigned "+label);
        Cue(Sound.Order);
    }
}
