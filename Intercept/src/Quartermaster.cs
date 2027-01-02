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
    // Measure against the footprint instead of the center. The dispatch apron
    // and the production terminal are intentionally separate locations.
    private bool AtGarage
    {
        get
        {
            if(home.HQ.Works<=0||lastEye.Z is <20 or >116)return false;
            V pad=CampusPad(CampusSlot(Side<0,false));
            V delta=lastEye-pad;
            if(Math.Abs(delta.X)>194||Math.Abs(delta.Y)>175)return false;
            V point=pad+new V(Math.Clamp(delta.X,-98,98),Math.Clamp(delta.Y,-79,79),lastEye.Z);
            var toward=point-lastEye;
            return toward.Length<=96&&(toward.Length<3||scene.Trace(lastEye,point-toward.Unit*2)>.999);
        }
    }
    private bool factoryVisit;
    private void SelectChassisCard(int key)
    {
        int unit=key=='6'?4:key-'6';
        if(!factoryVisit){ViewVehicle(unit);return;}
        // Prefer a free, parked chassis. Never displace an assigned player or
        // issue a paid replacement when a free seat was offered.
        Base? parked=home.Vehicles.FirstOrDefault(v=>v.Unit==unit&&v.Driver==null&&
            (v.Pickup==null||v.AutomaticCrew)&&v.AirUntil<=0&&Across(v.Launch,Strongholds.Bay(Side<0))<=730&&
            Across(v.Position,v.Launch)<=85&&(unit!=3||v.Position.Z<=v.Launch.Z+22));
        ViewVehicle(unit,parked,fresh:parked==null);
        workshopSeat=manageFleet&&parked==null?nextSeat:Delivery.Player;
    }
    private bool AtBase=>Demolition?(Side>0?lastEye.X<=scene.Arena.West.BuyEdge:lastEye.X>=scene.Arena.East.BuyEdge):
        Strongholds.InCompound(lastEye,Side<0);
    private bool CanExchange=>!Driving;
    private bool CanDeliver(Base b)=>!Driving||b.HQ.Queue.Count!=0&&b.HQ.Queue[0].Seat!=Delivery.Player;
    private void ClearOrder()=>home.HQ.Queue.Clear();
    private int ProductionChoice(Base b,bool east)
    {
        if(b.Order!=0||b.Generator==0||b.HQ.Works==0||b.Power<Energy[7])return 0;
        var field=SurveyProduction(b,east);
        // Keep infantry on the flags. One extra counter is possible when a
        // new threat arrives after the ordinary force has already deployed.
        int target=(field.Members+2)/3;
        if(field.Members>=4&&(field.AirThreats>field.AirDefence||field.Armour>field.TankGuns))target++;
        if(field.Fleet>=target||!Equipped(b)&&
            (field.Members<2||field.Fleet>=field.Pilots))return 0;
        var cap=LimitsFor(b);
        // Pick the role before checking the current charge. Otherwise each
        // new 20 power buys another scout and the hangar never reaches 65.
        bool CanPlan(int unit)
        {
            return b.Research>=MinimumTech(unit)&&cap.Fits(unit)&&
                (unit!=3||b.HQ.Works>=2&&!field.PadThreat)&&
                (!Allied(b)||b.Funds.Cash+Prices[unit+6]<=5000)&&FindPad(unit,east,out _);
        }
        int Ready(int unit)
        {
            int key=unit+6;
            return (Allied(b)?TeamCredits:enemyCredits)>=Prices[key]&&b.Power>=Energy[key]&&
                WithinLimits(b,Purchase.Vehicle,Prices[key],Energy[key])?unit:0;
        }
        int tracked=east?4:2,walker=east?2:4;
        bool plane=CanPlan(3),tank=CanPlan(tracked),legs=CanPlan(walker),scout=CanPlan(1);
        if(field.AirThreats>field.Interceptors&&plane&&Ready(3)!=0)return 3;
        if(field.AirThreats>field.AirDefence)
        {
            if(scout&&(b.Funds.Permits(Purchase.Module)||HasAirDefence(b.HQ.Equipment[1].Spec)))return Ready(1);
            if(plane)return 0;
        }
        if(field.NeedsGun)
        {
            if(tank)return Ready(tracked);
            if(legs)return Ready(walker);
            if(plane)return Ready(3);
            if(scout)return Ready(1);
        }
        // A late-game purchase only after the factory can already field a
        // regular escort. Never hold up production to save for a superheavy.
        int flagship=Titan.Model(east);
        if(field.Walkers+field.Tracks>0&&field.Members>=9&&b.HQ.Works>=2&&b.Research>=3&&
            !b.Vehicles.Any(v=>v.Unit==flagship)&&Ready(flagship)!=0&&CanPlan(flagship))return flagship;
        if(!field.Defend&&field.Walkers+field.Tracks>0&&field.Planes==0&&plane)return Ready(3);
        if(field.Escort)
        {
            if(legs)return Ready(walker);
            if(tank)return Ready(tracked);
            // Avoid spending the last three ground points on a second
            // scout while waiting for the first walker, unless under attack.
            if(scout&&(field.Defend||field.Scouts==0||field.Tracks+field.Walkers>0||
                cap.GroundMax-cap.Ground>=Seats(1,east)+Seats(walker,east)))return Ready(1);
        }
        // In quiet sectors assemble a balanced force. Save for heavy armour
        // instead of filling the last ground slots with more starter scouts.
        if(legs&&(!tank||field.Walkers<=field.Tracks))return Ready(walker);
        if(tank)return Ready(tracked);
        if(scout&&field.Scouts==0)return Ready(1);
        return plane?Ready(3):0;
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
    internal static int HullCapacity(int type)=>type==Titan.Rampart?1260:type==Titan.Colossus?1070:type==4?485:type==2?430:type==3?225:200;
    internal static int MinimumTech(int type)=>Titan.Is(type)?3:type==4?2:type;
    private void RequestVehicle(int key,Rig? draft=null)
    {
        int wanted=key-6;
        if(RecipientChoice==Delivery.Player&&SeatPending)
        {Show("Уже есть заказ с посадкой. Отмените его или смените получателя","Another seat is booked. Cancel it or choose a different delivery mode");return;}
        if(RecipientChoice==Delivery.Player&&Infiltrator)
        {Show("Смените «Призму» для пилотирования","Change out of Prism to pilot");return;}
        if(RecipientChoice==Delivery.Player&&Driving)
        {Show("Вы уже в кабине. Выберите бота или резерв","Already driving. Select crew or hold");return;}
        // Direct purchases stay explicit. A standing HQ queue has FIFO priority.
        if(!autoEconomy||airdrop||home.Order==0&&FactoryBlock(home,wanted,Language)==""&&home.Research>=MinimumTech(wanted)&&home.Generator>0&&
            AffordableChassis(key))
        {
            Invest(key,true,draft);return;
        }
        if(RestrictedOrder(wanted))
        {
            Show("Автозаказ ограничен. Бюджет — M → Y","Queue restricted. Open the budget with M → Y");
            return;
        }
        if(draft is {} plan)SaveEquipment(wanted,plan);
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
                if(topic<0&&b.Generator>0&&ProductionReady(b,goal)&&CanDeliver(b))
                {
                    Invest(goal+6,true);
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
                if(CanDeliver(b))Invest(goal+6,true);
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
