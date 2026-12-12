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
    private bool autoEconomy=true,planning,autoPlant;
    private double planAt;
    private bool AtGarage=>(lastEye-Strongholds.Bay(Side<0)).Length<142;
    private bool AtBase=>Demolition?(Side>0?lastEye.X<=scene.Arena.West.BuyEdge:lastEye.X>=scene.Arena.East.BuyEdge):
        (lastEye-Strongholds.Position(Side<0)).Length<460;
    private V ParkingSpot=>home.Unit==3?Strongholds.FlightPad(Side<0):Strongholds.Bay(Side<0);
    private bool Parked=>home.Unit!=0&&home.AirUntil<=Time&&(home.Position-ParkingSpot).Length<90;
    private bool CanExchange=>Parked&&!Driving&&home.Driver==null&&home.Pickup==null;
    private void ClearOrder()
    {
        home.Order=0;
        if(!home.Returning)return;
        home.Returning=false;
        if(home.Driver is {} pilot)DriveOrder(pilot,pilot.Priority??rally);
    }
    private void Recall()
    {
        if(home.Order==0||home.Unit==0||Driving||home.AirUntil>Time)return;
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
        // Approach from the open apron. The covered part of the bay is outside the nav mesh.
        V apron=home.Unit==3?bay:bay+new V(Side*126,0,0);
        var path=scene.Navigation.Path(home.Position,apron);
        if(path.Count==0)return;
        path.Add(bay);
        home.Returning=true;home.Route=path;home.Waypoint=0;pilot.Goal=bay;
    }
    private void ToggleEconomy()
    {
        autoEconomy=!autoEconomy;
        if(!autoEconomy)
        {
            ClearOrder();
            if(autoPlant&&Side<0){builder=-1;buildSite=null;building=0;autoPlant=false;}
        }
        planAt=Time;
        Cue(Sound.Order);
        Show(autoEconomy?"Штаб распределяет ресурсы":"Ресурсы под вашим управлением",autoEconomy?"Automatic spending enabled":"You control spending");
    }
    private void RequestVehicle(int key)
    {
        int wanted=key-6;
        if(home.Unit==wanted)
        {
            Show("Уже на поле. R   Назначить или снять пилота","In service. R   Assign or release pilot");return;
        }
        if(home.Order==wanted){ClearOrder();Show("Заказ снят","Order cancelled");return;}
        if(!autoEconomy||airdrop||home.Research>=wanted&&home.Generator>0&&home.Power>=Energy[key]&&TeamCredits>=Prices[key]&&(home.Unit==0||CanExchange))
        {
            Invest(key,true);
            if(home.Unit==wanted)home.Order=0;
            return;
        }
        home.Order=wanted;planAt=Time;waitUntil=0;Recall();
        Show("Заказ принят. Штаб подготовит производство","Queued. HQ will prepare production");
    }
    private void PlanEconomy(bool local)
    {
        Base b=local?home:rival;
        int goal=local?b.Order:0;
        int before=local?TeamCredits:enemyCredits;
        double science=b.Science;
        bool east=local?Side<0:Side>0;
        int topic=-1;
        string order="";
        planning=true;
        try
        {
            if(goal>0)
            {
                for(int i=6;i<6+goal;i++)if(!Tech.Has(b.Mask,i)){topic=i;break;}
            }
            else foreach(int i in Development)if(!Tech.Has(b.Mask,i)){topic=i;break;}
            if(topic>=0)Study(b,topic,local);
            if(b.Generator==0)
            {
                Invest(4,local);order=Language.Pick("Генератор","Generator");
            }
            else if(goal!=0)
            {
                if(b.Unit==goal)b.Order=0;
                else if(b.Unit==0||CanExchange)
                {
                    Invest(goal+6,true);
                    if(b.Unit==goal){b.Order=0;order=ChassisName(b.Unit,east,Language);}
                }
            }
            else if(b.Unit==0&&(!local||!garageOpen))
            {
                // Do not queue expensive aircraft onto a pad already occupied by the enemy.
                var threat=local?rival:home;
                bool contested=threat.Unit!=0&&(threat.Position-Strongholds.FlightPad(east)).Length<510;
                Invest(6+(contested?Math.Min(2,b.Research):b.Research),local);
                if(b.Unit!=0)order=ChassisName(b.Unit,east,Language);
            }
            else if(b.Tower==0&&Time>=b.Rebuild&&before>=1350)
            {
                BuildDefense(local);order=Language.Pick("Охрана базы","Base defense");
            }
            else if(b.Gear<Math.Max(1,Tech.Level(b.Mask,1)))
            {
                Invest(6,local);order=Language.Pick("Отряд","Squad");
            }
            else if(b.Generator<3&&before>=1800)
            {
                Invest(4,local);order=Language.Pick("Генератор","Generator");
            }
            if(goal==0&&before>=1600&&east&&factory==null&&buildSite==null&&Time>factoryReady)
                Deploy(true,new V(1800,523,64.03),local);
            if(goal==0&&!east&&Bots.Any(x=>!x.IsCt&&!x.Alive&&!x.Pilot&&x.DeadAt>=0&&Time-x.DeadAt<6))
            {
                int count=pods.Count;
                Deploy(false,new V(921,330,64.03),local);
                if(pods.Count>count)order+=(order==""?"":" + ")+Language.Pick("Капсула","Pod");
            }
        }
        finally{planning=false;}
        int spent=before-(local?TeamCredits:enemyCredits);
        if(reviewHost!=null&&spent>0)JournalEvent((east?"Машины":"Люди")+" · "+order+" −"+spent);
        if(spent>0)b.Expense=order+"   −"+spent+Language.Pick(" ВЛ"," INF");
        else if(b.Science<science)b.Expense=Language.Pick("Наука ","Tech ")+(topic+1)+"   −"+Tech.Price(topic)+Language.Pick(" ОИ"," RP");
    }
}
