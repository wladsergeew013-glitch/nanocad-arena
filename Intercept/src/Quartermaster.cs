namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    public bool Automatic {get;init;}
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
    private V ParkingSpot=>home.Unit==3?Strongholds.FlightPad(Side<0):Strongholds.Bay(Side<0);
    private bool Parked=>home.Unit!=0&&home.AirUntil<=Time&&(home.Position-ParkingSpot).Length<90;
    private bool CanExchange=>home.AirUntil<=Time&&!Driving&&home.Driver==null&&home.Pickup==null;
    private void ClearOrder()
    {
        home.Order=0;
        if(!home.Returning)return;
        home.Returning=false;
        if(home.Driver is {} pilot)DriveOrder(pilot,pilot.Priority??rally);
    }
    private void Recall()
    {
        if(home.Order==0||home.Unit==0||Driving||home.AirUntil>Time||RestrictedOrder(home.Order))return;
        if(Parked&&home.Pickup!=null)CancelPickup(home);
        if(home.Driver is not {} pilot)return;
        var bay=ParkingSpot;
        if((home.Position-bay).Length<68&&(home.Unit!=3||home.Position.Z-bay.Z<10))
        {
            if(home.Unit==3)home.Position=home.Position with{Z=bay.Z};
            LeaveVehicle(home,false);
            if(home.Driver==null){home.Returning=false;planAt=Time;}
            return;
        }
        if(home.Returning)return;
        home.Returning=true;home.SetTrip(bay);pilot.Goal=bay;
    }
    private void ToggleEconomy()
    {
        autoEconomy=!autoEconomy;
        JournalEvent(autoEconomy?"Штаб · Авторежим":"Штаб · Ручной режим");
        if(!autoEconomy)
        {
            ClearOrder();
            if(autoPlant&&Side<0){builder=-1;buildSite=null;building=0;autoPlant=false;}
        }
        planAt=Time;
        Cue(Sound.Order);
        Show(autoEconomy?"Штаб распределяет ресурсы":"Ресурсы под вашим управлением",autoEconomy?"Automatic spending enabled":"You control spending");
    }
    internal static int HullCapacity(int type)=>type==4?275:type==2?245:135;
    internal static int MinimumTech(int type)=>type==4?2:type;
    private void RequestVehicle(int key)
    {
        int wanted=key-6;
        if(home.Parked.Any(p=>p.View.Unit==wanted))
        {
            if(SelectChassis(wanted)){ClearOrder();Show("Машина выбрана. Подойдите и нажмите F","Selected. Approach and press F");}
            else Show("Сначала остановитесь и освободите место","Land and dismount first");
            return;
        }
        if(home.Unit==wanted)
        {
            Show("Уже на поле. R   Назначить или снять пилота","In service. R   Assign or release pilot");return;
        }
        if(home.Order==wanted){ClearOrder();Show("Заказ снят","Order cancelled");return;}
        if(!autoEconomy||airdrop||home.Research>=MinimumTech(wanted)&&home.Generator>0&&home.Power>=Energy[key]&&TeamCredits>=Prices[key]&&(home.Unit==0||CanExchange))
        {
            Invest(key,true);
            if(home.Unit==wanted)home.Order=0;
            return;
        }
        if(RestrictedOrder(wanted))
        {
            Show("Автозаказ ограничен. Y открывает бюджет","Queue restricted. Open the budget with Y");
            return;
        }
        home.Order=wanted;planAt=Time;waitUntil=0;Recall();
        Show("Заказ принят. Штаб подготовит производство","Queued. HQ will prepare production");
    }
    private bool RestrictedOrder(int goal)
    {
        if(goal==0)return false;
        var f=home.Funds;
        return !f.Permits(Purchase.Vehicle)||f.Cash+Prices[goal+6]>5000||
            home.Generator==0&&(!f.Permits(Purchase.Grid)||f.Cash+600>5000)||
            home.Research<MinimumTech(goal)&&!f.Permits(Purchase.Study);
    }
    private void PlanEconomy(bool local)
    {
        Base b=local?home:rival;
        int goal=local?b.Order:0;
        int before=local?TeamCredits:enemyCredits;
        bool east=local?Side<0:Side>0;
        int topic=-1;
        bool Allowed(Purchase kind)=>!local||b.Funds.Permits(kind);
        planning=true;
        try
        {
            if(goal>0)
            {
                for(int i=6;i<6+MinimumTech(goal);i++)if(!Tech.Has(b.Mask,i)){topic=i;break;}
            }
            else foreach(int i in Development)if(!Tech.Has(b.Mask,i)){topic=i;break;}
            if(topic>=0&&Allowed(Purchase.Study))Study(b,topic,local);
            if(b.Generator==0&&Allowed(Purchase.Grid))
            {
                Invest(4,local);
            }
            else if(goal!=0)
            {
                if(b.Unit==goal)b.Order=0;
                else if(b.Unit==0||CanExchange)
                {
                    Invest(goal+6,true);
                    if(b.Unit==goal)b.Order=0;
                }
            }
            else if(b.Unit==0&&b.Generator>0&&Allowed(Purchase.Vehicle)&&(!local||!garageOpen))
            {
                // Do not queue expensive aircraft onto a pad already occupied by the enemy.
                var threat=local?rival:home;
                bool contested=threat.Unit!=0&&(threat.Position-Strongholds.FlightPad(east)).Length<510;
                int wanted=contested?Math.Min(2,b.Research):b.Research;
                while(wanted>0&&b.Parked.Any(p=>p.View.Unit==wanted))wanted--;
                if(wanted>0)Invest(6+wanted,local);
            }
            else if(b.Tower==0&&Time>=b.Rebuild&&before>=1350&&Allowed(Purchase.Tower))
            {
                BuildDefense(local);
            }
            else if(b.Gear<Math.Max(1,Tech.Level(b.Mask,1))&&Allowed(Purchase.Gear))
            {
                Invest(6,local);
            }
            else if(b.Generator<3&&before>=1800&&Allowed(Purchase.Grid))
            {
                Invest(4,local);
            }
            if(goal==0&&Allowed(Purchase.Transit)&&before>=1600&&east&&factory==null&&buildSite==null&&Time>factoryReady)
                Deploy(true,new V(1800,523,64.03),local);
            if(goal==0&&Allowed(Purchase.Transit)&&!east&&Bots.Any(x=>!x.IsCt&&!x.Alive&&!x.Pilot&&x.DeadAt>=0&&Time-x.DeadAt<6))
            {
                Deploy(false,new V(921,330,64.03),local);
            }
        }
        finally{planning=false;}
    }
}
