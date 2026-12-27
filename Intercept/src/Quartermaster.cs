namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    public bool Automatic {get;init;}
    public bool EngineerOrders {get;init;}
    public int ProductionGoal {get;init;}
    public bool CanExchange {get;init;}
    public string Expense {get;init;}="";
    public bool AtBase {get;init;}
}
public sealed partial class Combat
{
    private bool autoEconomy {get=>home.Funds.Automatic;set=>home.Funds.Automatic=value;}
    private bool planning,autoPlant;
    private double planAt;
    private bool AtGarage=>(lastEye-Strongholds.Bay(Side<0)).Length<142;
    private bool AtBase=>Demolition?(Side>0?lastEye.X<=scene.Arena.West.BuyEdge:lastEye.X>=scene.Arena.East.BuyEdge):
        (lastEye-Strongholds.Position(Side<0)).Length<460;
    private bool CanExchange=>!Driving;
    private void ClearOrder()=>home.HQ.Queue.Clear();
    private int ProductionChoice(Base b,bool east)
    {
        int members=0;
        foreach(var x in Bots)if(x.IsCt==east)members++;
        // Leave infantry to work on structures and objectives. Each tier can
        // support one more concurrent crew if researchers have recruited it.
        int limit=members>=7&&b.Research>=3?3:members>=4&&b.Research>=2?2:1;
        int live=0;bool heavy=false,air=false;
        foreach(var v in b.Vehicles)
        {
            if(v.Unit==0)continue;
            live++;
            if(v.Unit is 2 or 4)heavy=true;
            if(v.Unit==3)air=true;
        }
        if(live>=limit||members==0)return 0;
        if(!heavy&&b.Research>=2)
        {
            // Alternate heavy ground frames after losses. Preserve a ground
            // crew even with a fully researched aircraft factory.
            bool tank=(b.HQ.GroundOrders&1)!=0;
            int best=east==tank?4:2;
            var cap=LimitsFor(b);
            if(cap.Fits(best))return best;
            if(cap.Fits(6-best))return 6-best;
        }
        if(!air&&heavy&&b.HQ.Works>=2&&b.Research>=3&&NearestVehicle(BaseFor(!east),Strongholds.FlightPad(east),510,false)==null)return 3;
        if(Chassis(b,1)==null&&LimitsFor(b).Fits(1))return 1;
        return 0;
    }
    private void ToggleEconomy()
    {
        autoEconomy=!autoEconomy;
        JournalEvent(autoEconomy?"Штаб · Авторежим":"Штаб · Ручной режим");
        bool removed=!autoEconomy&&home.Order>0;
        if(!autoEconomy)
        {
            home.HQ.FieldWork=null;
            ClearOrder();
            if(removed)Show("Ручной режим. Очередь завода снята","Manual mode. Factory queue cancelled");
            if(autoPlant&&Side<0){builder=-1;buildSite=null;building=0;autoPlant=false;}
        }
        planAt=Time;
        Cue(Sound.Order);
        if(!removed)Show(autoEconomy?"Штаб распределяет ресурсы":"Ресурсы под вашим управлением",autoEconomy?"Automatic spending enabled":"You control spending");
    }
    internal static int HullCapacity(int type)=>type==4?485:type==2?430:type==3?225:200;
    internal static int MinimumTech(int type)=>type==4?2:type;
    private void RequestVehicle(int key)
    {
        int wanted=key-6;
        if(awaitingSeat?.Unit==wanted){CancelSeat();return;}
        if(home.Unit!=wanted&&Chassis(home,wanted)!=null)
        {
            if(SelectChassis(wanted)){if(Equipped(home))Show("Автопилот   /   R   На завод","Autopilot   /   R   Recall");else Show(home.Driver!=null?"Выбран пилот #"+home.Driver.Id+"    R  Освободить":"Машина выбрана. Подойдите и нажмите F",
                home.Driver!=null?"Selected pilot #"+home.Driver.Id+"    R  Release":"Selected. Approach and press F");}
            else Show("Сначала остановитесь и освободите место","Land and dismount first");
            return;
        }
        if(home.Unit==wanted)
        {
            if(Equipped(home))Show("Автопилот   /   R   На завод","Autopilot   /   R   Recall");else Show("Уже на поле. R   Назначить или снять пилота","In service. R   Assign or release pilot");return;
        }
        if(home.HQ.Queue.RemoveAll(ticket=>ticket.Unit==wanted)>0)
        {
            planAt=Time;Show("Заказ снят","Order cancelled");
            JournalEvent("Завод · Снят заказ · "+ChassisName(wanted,Side<0,Language));return;
        }
        if(RecipientChoice==Delivery.Player&&SeatPending)
        {Show("Уже есть заказ с посадкой. Отмените его или смените получателя","Another seat is booked. Cancel it or choose a different delivery mode");return;}
        if(RecipientChoice==Delivery.Player&&Infiltrator)
        {Show("Смените «Призму» для пилотирования","Change out of Prism to pilot");return;}
        // Direct purchases stay explicit. A standing HQ queue has FIFO priority.
        if(!autoEconomy||airdrop||home.Order==0&&FactoryBlock(home,wanted,Language)==""&&home.Research>=MinimumTech(wanted)&&home.Generator>0&&
            AffordableChassis(key)&&CanExchange)
        {
            Invest(key,true);return;
        }
        if(RestrictedOrder(wanted))
        {
            Show("Автозаказ ограничен. Y открывает бюджет","Queue restricted. Open the budget with Y");
            return;
        }
        QueueVehicle(wanted,RecipientChoice);
    }
    private bool AffordableChassis(int key)
    {
        var held=MaterialsHeld();
        return home.Power-held.Energy>=Energy[key]&&TeamCredits-held.Cash>=Prices[key];
    }
    private bool RestrictedOrder(int goal)
    {
        if(goal==0)return false;
        var f=home.Funds;
        return !f.Permits(Purchase.Vehicle)||f.Cash+Prices[goal+6]>5000||
            home.Generator==0&&(!f.Permits(Purchase.Grid)||f.Cash+600>5000)||
            home.Research<MinimumTech(goal)&&!f.Permits(Purchase.Study);
    }
    private bool ProductionReady(Base b,int goal)=>b.Research>=MinimumTech(goal)&&
        FactoryBlock(b,goal,Language).Length==0&&WithinLimits(b,Purchase.Vehicle,Prices[goal+6],Energy[goal+6]);
    private void PlanEconomy(bool local)
    {
        Base b=local?home:rival;
        int goal=local?b.Order:0;
        int before=local?TeamCredits:enemyCredits;
        bool east=local?Side<0:Side>0;
        int topic=-1;
        int wanted;
        bool Allowed(Purchase kind)=>!local||b.Funds.Permits(kind);
        planning=true;
        try
        {
            if(goal>0)
            {
                for(int i=6;i<6+MinimumTech(goal);i++)if(!Tech.Has(b.Mask,i)){topic=i;break;}
                // Do not spend the requested vehicle's budget on an unrelated HQ upgrade.
                if(topic<0&&b.Generator>0&&ProductionReady(b,goal)&&CanExchange)
                {
                    if(Chassis(b,goal)!=null)b.HQ.Queue.RemoveAt(0);
                    else Invest(goal+6,true);
                    return;
                }
            }
            else foreach(int i in Development)if(!(i==Tech.Autopilot&&east)&&!Tech.Has(b.Mask,i)){topic=i;break;}
            if(PlanCampus(b,topic,goal))return;
            if(topic>=0&&Allowed(Purchase.Study))Study(b,topic,local);
            if(b.Generator==0&&Allowed(Purchase.Grid)&&!Bots.Any(x=>x.IsCt==east&&x.Project?.Kind==Purchase.Grid))
            {
                ExpandGrid(local);
            }
            else if(goal!=0)
            {
                if(Chassis(b,goal)!=null)b.HQ.Queue.RemoveAt(0);
                else if(CanExchange)Invest(goal+6,true);
            }
            else if(b.Generator>0&&Allowed(Purchase.Vehicle)&&
                    (wanted=ProductionChoice(b,east))>0&&before>=Prices[wanted+6]&&b.Power>=Energy[wanted+6]&&
                    WithinLimits(b,Purchase.Vehicle,Prices[wanted+6],Energy[wanted+6]))
                Invest(6+wanted,local);
            else if(b.Tower==0&&Time>=b.Rebuild&&before>=1350&&Allowed(Purchase.Tower)&&!Bots.Any(x=>x.IsCt==east&&x.Project?.Kind==Purchase.Tower))
            {
                DispatchCoreDefense(east);
            }
            else if(b.Gear<Math.Max(1,Tech.Level(b.Mask,1))&&Allowed(Purchase.Gear))
            {
                Invest(6,local);
            }
            else if(grid.Any(cell=>cell.Owner==0)&&before>=1800&&Allowed(Purchase.Grid))
            {
                ExpandGrid(local);
            }
            if(goal==0&&Allowed(Purchase.Transit)&&before>=1600&&east&&factory==null&&buildSite==null&&Time>factoryReady)
                Deploy(true,new V(1800,523,64.03),local);
            if(goal==0&&Allowed(Purchase.Transit)&&!east&&Bots.Any(x=>!x.IsCt&&!x.Alive&&!x.Pilot&&x.DeadAt>=0&&Time+DropPod.Duration>=x.DeadAt+x.WaveDelay))
            {
                Deploy(false,new V(921,330,64.03),local);
            }
        }
        finally{planning=false;}
    }
}
