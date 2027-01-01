namespace CadDustLab;

public readonly record struct BaseView(bool East,int Research,int Generator,int Gear,int Power,int Unit,V Position,int Hull)
{
    public int VehicleId {get;init;}=default;
    internal int Instance {get;init;}=default;
    public double GlideCooldown {get;init;}=default;
    public bool Gliding {get;init;}=default;
    public double SlamCooldown {get;init;}=default;
    public int RepairEngineer {get;init;}=default;
    public Rig Fitted {get;init;}=default;
    public Pods Pods {get;init;}=default;
    public int Scar {get;init;}=default;
    public V? Wreck {get;init;}=default;
    public int Metal {get;init;}=default;
    public CampusView Campus {get;init;}=default;
    public int LostUnit {get;init;}=default;
    public double LostCourse {get;init;}=default;
    public double Age {get;init;}=default;
    public int TowerLevel {get;init;}=default;
    public int PilotId {get;init;}=default;
    public bool Autonomous {get;init;}=default;
    public bool Recalled {get;init;}=default;
    public bool Vacant=>PilotId==0&&!Autonomous;
    public int BoardingId {get;init;}=default;
    public TravelState Progress {get;init;}=default;
    public V[]? CourseLine {get;init;}=default;
    public double Reserve {get;init;}=default;
    public int Module {get;init;}=default;
    public int Blueprints {get;init;}=default;
    public double Lock {get;init;}=default;
    public V? Seeker {get;init;}=default;
    public V SeekerAxis {get;init;}=default;
    public double AirTime {get;init;}=default;
    public FlightPose Air {get;init;}=default;
    public double Course {get;init;}=default;
    public double? Azimuth {get;init;}=null;
    public double Elevation {get;init;}=0;
    public double Flash {get;init;}=0;
    public double BarrelPulse {get;init;}=0;
    public int Hand {get;init;}=1;
    public double Travel {get;init;}=default;
    public int Integrity {get;init;}=default;
    public int MaxIntegrity {get;init;}=default;
    public int Tower {get;init;}=default;
    public double Turn {get;init;}=default;
    public double CoreCharge {get;init;}=default;
    public double Rebuild {get;init;}=default;
    public bool Alert {get;init;}=default;
    public double CoreHitFor {get;init;}=default;
    public int Science {get;init;}=default;
    public int Mask {get;init;}=default;
}
public readonly record struct Industry(BaseView Home,BaseView Rival,int TowerTier);
public sealed partial record CombatSnapshot { public Industry Economy {get;init;} }

public sealed partial class Combat
{
    // A command post owns the economy and roster. Focus only determines which
    // chassis receives input. Each crew has its own route, hull and timers.
    private sealed class Headquarters
    {
        public readonly Treasury Funds=new();
        public readonly CallTimers Calls=new();
        public int Metal=InitialMetal;
        public int CashRemainder,MetalRemainder;
        public int Lab,Works;
        public double Built,Duration,DispatchAt,Touch=-1;
        public int Builder;
        public Purchase? Expansion;
        public bool ReplaceLosses=true;
        public int Additions;
        public double EnlistAt,ReplacementAt;
        public readonly List<Troop> Training=new(3);
        public readonly PowerAccount GridAccount=new();
        public readonly List<Base> Vehicles=new(4);
        public readonly Equipment[] Equipment={new(),new(),new(),new(),new()};
        public readonly Formation[] Groups=new Formation[3];
        public int Generator,Gear,Mask,Tower,TowerTier,Blueprints=15;
        public readonly List<Ticket> Queue=new(4);
        public readonly FactoryLine[] Factories={new(),new()};
        public int Integrity=Strongholds.Integrity,MaxIntegrity=Strongholds.Integrity;
        public double Science=12,Power=30,AlertUntil,CoreHitUntil,Turn,Rebuild,NextZap,DischargeAt;
        public string Expense="";
        public int GroundOrders;
        public bool AutoCrew=true;
        // A manual budget starts with no delegation. A separate opt-in lets
        // field engineers work within treasury limits while HQ stays manual.
        public bool? FieldWork;
        public bool Engineers=>FieldWork??Funds.Automatic;
    }
    private sealed class Base
    {
        public double BumperUntil,RunUp;
        public readonly Headquarters HQ;
        public Base(Headquarters? hq=null)
        {
            HQ=hq??new Headquarters();
            VehicleId=HQ.Vehicles.Count+1;
            HQ.Vehicles.Add(this);
        }
        public readonly int VehicleId;
        public RepairVisit? Service;
        public double RepairAfter,SlamReady;
        public GlidePath? Glide;
        public double GlideReady,GlideRetry;
        public List<Base> Vehicles=>HQ.Vehicles;
        public Formation[] Groups=>HQ.Groups;
        public Treasury Funds=>HQ.Funds;
        public int Research=>Math.Max(1,Tech.Level(Mask,2));
        public int Generator {get=>HQ.Generator;set=>HQ.Generator=value;}
        public int Gear {get=>HQ.Gear;set=>HQ.Gear=value;}
        public int Mask {get=>HQ.Mask;set=>HQ.Mask=value;}
        public int Tower {get=>HQ.Tower;set=>HQ.Tower=value;}
        public int TowerTier {get=>HQ.TowerTier;set=>HQ.TowerTier=value;}
        public int Order=>HQ.Queue.Count==0?0:HQ.Queue[0].Unit;
        public int Blueprints {get=>HQ.Blueprints;set=>HQ.Blueprints=value;}
        public int Integrity {get=>HQ.Integrity;set=>HQ.Integrity=value;}
        public int MaxIntegrity {get=>HQ.MaxIntegrity;set=>HQ.MaxIntegrity=value;}
        public double Science {get=>HQ.Science;set=>HQ.Science=value;}
        public double Power {get=>HQ.Power;set=>HQ.Power=value;}
        public double AlertUntil {get=>HQ.AlertUntil;set=>HQ.AlertUntil=value;}
        public double Turn {get=>HQ.Turn;set=>HQ.Turn=value;}
        public double Rebuild {get=>HQ.Rebuild;set=>HQ.Rebuild=value;}
        public double NextZap {get=>HQ.NextZap;set=>HQ.NextZap=value;}
        public string Expense {get=>HQ.Expense;set=>HQ.Expense=value;}

        public readonly FleetLog Log=new();
        public bool Encounter,AutomaticCrew,CallCrew,Autonomous;
        public double CrewCheck,LastAdvance,ReservedUntil;
        public V LastPlace;
        public int Assignment=-1;
        public bool Standoff;
        public double Consider,CommitUntil;
        public Bot? Driver,Pickup;
        public double PickupLimit,ReassignAt,RerouteAt;
        public V Wreck;
        public double LostAt=-100,LostCourse;
        public int LostUnit;
        public int Scar;
        public double DamageRemainder;
        public bool Returning;
        public Rig GearSet;
        public bool Manual,FactoryWaiting;
        public int Selected;
        public readonly Servo[] Servos={new(),new(),new()};
        public int Module
        {
            get=>GearSet.Main.Kind;
            set=>GearSet=GearSet with{Main=new Part(value,Tech.ModuleGrade(Mask,false))};
        }
        public double Lock;
        public V? Seeker;
        public V SeekerAxis;
        public Base? LockedPlane;
        public int LockedSerial,LockedShip;
        public int Unit,Hull,Design=1,Serial,FactorySlot;
        public double NextAttack,ScanAt;
        public readonly Gunner Gunner=new();
        public V Position,Launch;
        public Scene? Floor;
        public V FloorLocation;
        public double FloorCourse;
        public VehicleFrame FloorFrame;
        public double Course,Travel,AirUntil;
        public FlightPose Air;
        public double Azimuth,Elevation,LookUntil,Burst=-100;
        public V Look;
        public int Hand=1;
        public List<V> Route=new();
        public int Waypoint;
        public V Destination;
        public int TowerLayout;
        public ShelterWall[]? Walls;
        public Base? GivePass;
        public V PassBay,PassAlong,PassEntry;
        public double LookForGap,PassLimit;
        public double YieldSince=-1,Retry,Adjusted;
        public bool Stalled;
        public void SetTrip(V point)
        {
            Assignment=-1;Standoff=false;Consider=CommitUntil=LastAdvance=0;
            Destination=point;Waypoint=0;Walls=null;Route.Clear();
            GivePass=null;LookForGap=0;YieldSince=-1;Retry=Adjusted=0;Stalled=false;
        }
        public BaseView View(bool east,double time)=>new(east,Research,Generator,Gear,(int)Power,Unit,Position,Hull){
            BarrelPulse=BarrelMotion.Pulse(time-Burst,GearSet.Cannon(Unit,east)),
            Gliding=Glide!=null,GlideCooldown=Math.Max(0,GlideReady-time),
            SlamCooldown=Rig.Bastion(Unit,east)?Math.Max(0,SlamReady-time):0,
            RepairEngineer=Service is {Point:not null} s&&s.Tick==time&&s.Serial==Serial&&s.Worker.Alive?s.Worker.Id:0,
            VehicleId=VehicleId,Instance=Serial,Air=Unit==3?Air:default,Fitted=GearSet,Pods=Rig.Bastion(Unit,east)?new(Servos[0].ArmPose(time,GearSet.Left),Servos[1].ArmPose(time,GearSet.Right),default):
                GearSet.Armed?new(Servos[0].Pose(time),Servos[1].Pose(time),Servos[2].Pose(time)):default,
            Metal=HQ.Metal,Campus=new(HQ.Lab,HQ.Works,HQ.Expansion,HQ.Expansion==null?0:
                Math.Clamp(HQ.Built/HQ.Duration,0,1)){Worker=HQ.Builder},
            Age=time-LostAt,Scar=Scar,LostUnit=LostUnit,LostCourse=LostCourse,
            TowerLevel=TowerTier,Autonomous=Autonomous,Recalled=Returning,PilotId=Driver?.Id??0,BoardingId=Pickup?.Id??0,Reserve=Math.Max(0,ReservedUntil-time),Module=Module,Blueprints=Blueprints,Lock=Lock,Seeker=Seeker,SeekerAxis=Seeker.HasValue?SeekerAxis:default,AirTime=Math.Clamp(AirUntil-time,0,3),Course=Course,Azimuth=Azimuth,Elevation=Elevation,Flash=Math.Clamp(1-(time-Burst)*8,0,1),Hand=Hand,Travel=Travel,Integrity=Integrity,MaxIntegrity=MaxIntegrity,Tower=Tower,Turn=Turn,CoreCharge=Tower>0&&east&&HQ.DischargeAt>0?Math.Clamp(1-(HQ.DischargeAt-time)/.58,0,1):0,Rebuild=Math.Max(0,Rebuild-time),
            Alert=AlertUntil>time,CoreHitFor=Math.Max(0,HQ.CoreHitUntil-time),Science=(int)Science,Mask=Mask};
    }
    private Base home=new(),rival=new();
    private double aiAt;
    private Base BaseFor(bool east)=>east==(PlayerTeam==Team.CT)?home:rival;
    private Industry EconomyView()=>new(
        home.View(Side<0,Time) with{PilotId=Driving?-1:home.Driver?.Id??0,Progress=TravelStatus(home)},
        rival.View(Side>0,Time) with{Progress=TravelStatus(rival)},home.TowerTier);
    public static readonly int[] Prices={0,0,0,1200,600,900,650,850,1350,1750,1550,0,3200,3200};
    public static readonly int[] Energy={0,0,0,0,0,0,0,20,45,65,52,0,95,95};
    private void StartIndustry(bool reset)
    {
        ResetDelivery();ResetDrive();careAt=0;
        if(reset||!Demolition){home=new();rival=new();}
        planAt=aiAt=Time+WarmupDuration+.25;
        foreach(var b in new[]{home,rival}){b.Unit=b.Hull=0;b.Route.Clear();}
        if(!Demolition&&Rounds)
        {
            foreach(bool east in new[]{false,true})
            {
                var b=BaseFor(east);
                if(!east)
            {
                var arms=b.HQ.Equipment[4];
                if(!arms.Configured){arms.Spec=Rig.StandardArms;arms.Configured=true;}
            }
            var spawn=Strongholds.Bay(east);
                b.SetTrip(Strongholds.Approach(!east));
                b.Course=b.Azimuth=east?Math.PI:0;b.Elevation=b.LookUntil=0;b.Burst=-100;b.Travel=0;b.Unit=1;b.Hull=HullCapacity(1);b.Position=b.Launch=spawn;
                b.Serial=1;b.Waypoint=0;b.NextAttack=Time+WarmupDuration+.5;b.ReassignAt=Time+WarmupDuration+2;
            }
        }
    }
    private void Invest(int key,bool local,Rig? draft=null)
    {
        var b=local?home:rival;
        if(key==4){ExpandGrid(local);return;}
        int available=local?TeamCredits:enemyCredits;
        void Note(string ru,string en){if(local)Show(ru,en);}
        if(key==6&&b.Power<5){Note("Нужно 5 энергии","Need 5 energy");return;}
        if(available<Prices[key]){Note("Недостаточно влияния","Not enough influence");return;}
        if(key>=7)
        {
            if(FactoryBlock(b,key-6,Language) is {Length:>0} wait){Note(wait,wait);return;}
            if(b.Generator==0 || b.Research<MinimumTech(key-6)){Note("Нужны генератор и исследование базы","Generator and research required");return;}
            if(b.Power<Energy[key]){Note("Мало энергии","More power required");return;}
            bool requested=local&&(!planning||b.Order>0);
            var ticket=requested&&planning?b.HQ.Queue[0]:new Ticket(key-6,RecipientChoice,draft);
            if(requested&&ticket.Seat==Delivery.Player&&!CanExchange){Note("Сначала выйдите из кабины","Leave the vehicle first");return;}
            bool east=(local?Side:-Side)<0;
            if(!east)
            {
                var arms=b.HQ.Equipment[4];
                if(!arms.Configured){arms.Spec=Rig.StandardArms;arms.Configured=true;}
            }
            var spawn=Strongholds.Bay(east);
            bool air=local&&!planning&&!east&&!Titan.Is(key-6)&&airdrop;
            if(air&&!LandingPoint(cursor,true,out spawn))
            {Note("Сброс закрыт. Нужна видимая свободная площадка","Pick visible, open ground");return;}
            if(air?!ParkingClear(key-6,spawn):!FindPad(key-6,east,out spawn))
            {Note("Площадка занята. Освободите выезд","No clear parking pad");return;}
            if(!Pay(b,Purchase.Vehicle,Prices[key],Energy[key],item:key-6))return;
            // Failed placement, payment or a full vehicle cap must leave the template untouched.
            if(draft is {} plan)SaveEquipment(key-6,plan);
            b=RollOut(b,key-6,east,spawn,air,ticket.Loadout,requested,!requested&&(!local||autoEconomy));
            if(requested)
            {
                CompleteOrder(b,ticket.Seat);
                if(planning)b.HQ.Queue.RemoveAt(0);
            }
        }
        else
        {
            if(b.Gear>=3){Note("Максимальный уровень","Maximum level");return;}
            if(b.Gear>0&&b.Gear>=Tech.Level(b.Mask,1)){Note("Откройте следующий уровень в дереве","Unlock the next tech tier");return;}
            if(!Pay(b,Purchase.Gear,Prices[key],5,item:b.Gear+1))return;
            b.Gear++;
        }
        if(local){Cue(Sound.Buy);Note("Заказ выполнен","Order complete");}
    }
    // Paid orders and the two reserve lines use identical physics, launch
    // positions, cooldowns and loss tracking. Only Invest spends resources.
    private Base RollOut(Base b,int model,bool east,V spawn,bool air,Rig? loadout,bool takeFocus,bool configure,int factorySlot=0)
    {
        bool local=Allied(b);
        // Reuse a vacant slot, never a living chassis. Spending and the
        // list of technology unlocks are shared by all crews on the side.
        bool focus=takeFocus&&!Driving||b.Unit==0;
        b=b.Vehicles.FirstOrDefault(v=>v.Unit==0&&v.FactorySlot==factorySlot&&(factorySlot>0||v.Design==model))
            ??new Base(b.HQ){FactorySlot=factorySlot};
        b.Design=model;
        b.Serial++;b.Gunner.Clear();b.ScanAt=0;
        if(focus){if(local)home=b;else rival=b;}
        if(model!=3)b.HQ.GroundOrders++;
        b.GearSet=Titan.Is(model)?Titan.Outfitting:(loadout??b.HQ.Equipment[model].Spec).WithTech(model,east,b.Mask);
        b.Selected=Rig.Bastion(model,east)?2:0;
        b.Manual=model==2||Rig.Bastion(model,east);
        b.DamageRemainder=0;b.LockedPlane=null;b.LockedSerial=b.LockedShip=0;b.Encounter=false;b.BumperUntil=b.RunUp=0;
        for(int i=0;i<3;i++)b.Servos[i].Reset(Time+.7+i*.15);
        b.ReservedUntil=0;b.FactoryWaiting=b.CallCrew=b.Autonomous=false;
        b.Glide=null;b.GlideReady=b.GlideRetry=0;
        b.Floor=Titan.Is(model)?scene:null;
        b.FloorCourse=double.NaN;
        b.Service=null;b.RepairAfter=b.SlamReady=0;
        b.SetTrip(Strongholds.Approach(!east));
        b.AirUntil=air?Math.Max(freezeEnds,Time)+3:0;
        b.ReassignAt=Time+1;
        b.Returning=false;b.Air=default;b.Scar=0;b.Seeker=null;b.Lock=0;b.Course=b.Azimuth=east?Math.PI:0;b.Elevation=b.LookUntil=0;b.Burst=-100;b.Travel=0;b.Position=b.Launch=spawn;b.Waypoint=0;b.Unit=model;b.Hull=HullCapacity(b.Unit);
        // Commit a loadout at the factory. Changing pilots, altitude or
        // nearby targets must never refit a vehicle in the field.
        if(configure&&!Titan.Is(model))ConfigureProduction(b,east);
        b.NextAttack=Time+.5;
        return b;
    }
    private void EconomyTick(double dt,Player player)
    {
        double active=Math.Min(dt,Math.Max(0,Time-freezeEnds));
        if(home.HQ.Lab>0)home.Science+=active*ScienceRate(home.Mask,Held(sectors,Side));
        if(rival.HQ.Lab>0)rival.Science+=active*ScienceRate(rival.Mask,Held(sectors,-Side));
        if(active>0){DispatchCampus(home);DispatchCampus(rival);}
        if(active>0){FacilitiesTick();SalvageTick(active,player);}
        if(reviewHost!=null&&Strongholds.Pressure(Remaining)!=Strongholds.Pressure(Remaining-active))
            JournalEvent("Урон по открытой базе ×"+Strongholds.Pressure(Remaining));
        if(Time>=incomeAt)
        {
            TeamCredits=Math.Min(5000,TeamCredits+PayProduction(Side,home.HQ));
            enemyCredits=Math.Min(5000,enemyCredits+PayProduction(-Side,rival.HQ));
            if(!Dead)Train(Tech.Has(home.Mask,3)?12:8);
            foreach(var bot in Bots)
                if(bot.Alive||bot.Pilot)PayBot(bot,55+BaseFor(bot.IsCt).Gear*10);
            incomeAt+=5;
        }
        foreach(var b in Bots)
        {
            if(b.Alive||b.Pilot||b.DeadAt<0||Time-b.DeadAt<b.WaveDelay||pods.Any(p=>p.Id==b.Id))continue;
            RefillSlot(b);
        }
        if(active>0){ExpandForce(home,true);ExpandForce(rival,false);}
        if(active>0)
        {
            FactoryTick(home,active);
            FactoryTick(rival,active);
        }
        if(Time>=aiAt){aiAt=Time+6;PlanEconomy(false);}
        if(autoEconomy&&Time>=planAt){planAt=Time+(home.Order>0?1:6);PlanEconomy(true);}
        OutpostTick(player);
        DefenseTick(false,player);DefenseTick(true,player);
        FleetTick(home,Side,dt,active,player);
        FleetTick(rival,-Side,dt,active,player);
        BoardDelivery(player);
    }
    private void FleetTick(Base group,int side,double dt,double active,Player player)
    {
        double generated=dt*Generation(side);
        group.Power+=generated;
        group.HQ.GridAccount.Produced+=generated;
        foreach(var v in group.Vehicles)
        {
            CrewTick(v,dt);
            UnitTick(v,side,dt,player);
            PodTick(v,side<0,player,dt);
            v.Log.Step(v,active,v==home&&Driving,side<0,sectors);
        }
    }
    private void UnitTick(Base b,int side,double dt,Player player)
    {
        if(b.Unit==0)return;
        if(b.AirUntil>Time)return;
        if(b.AirUntil>0)
        {
            if(BlockedLanding(b.Position))
            {
                if(!FindPad(b.Unit,false,out var pad,b)){b.AirUntil=Time+.5;return;}
                b.Position=pad;
                b.SetTrip(Strongholds.Approach(true));
                Show("Точка оспаривается. Техника выйдет с завода","Landing contested. Vehicle rerouted");
            }
            b.AirUntil=0;Cue(Sound.Warp);
        }
        if(b==home&&Driving)
        {
            if(b.Module==3)
            {
                TurnHead(b,dt);
                SkyTick(b,rival,dt,EntryLeft<=0&&((pilotTriggers&1)!=0||!PilotConfig.Manual));
                if(ActiveGroup==0)TrackAuto();
            }
            return;
        }
        if(FlyGlider(b))return;
        var pilot=b.Driver;
        if(!b.Autonomous&&pilot is not {Pilot:true,Health:>0})
        {
            b.Lock=0;b.Seeker=null;
            if(b.Driver!=null)LeaveVehicle(b,true);
            return;
        }
        var opponent=Allied(b)?rival:home;
        AssignVehicle(b,side,pilot);
        double previous=b.Travel;
        FollowRoute(b,dt,player);TurnHead(b,dt);
        b.RunUp=b.Travel>previous+1&&b.YieldSince<0?Math.Min(.5,b.RunUp+dt):0;
        if(pilot!=null)pilot.Eye=CrewPosition(b.Unit,b.Position);
        if(b.Module==3){SkyTick(b,opponent,dt);return;}
        if(!Rig.Bastion(b.Unit,side<0))AutoEngage(b,opponent,side,player);
    }
    private void AutoEngage(Base b,Base opponent,int side,Player player)
    {
        b.Lock=0;b.Seeker=null;
        if(Time<b.ScanAt)return;
        var origin=UnitCenter(b);
        b.ScanAt=Time+.15;
        bool local=side==Side;
        bool cannon=b.GearSet.Cannon(b.Unit,side<0);
        double reach=cannon?1790:b.Unit is 2 or 4?875:b.Unit==1?580:FlightRules.WeaponRange;
        if(b.Unit==3&&cruiser is {Hull:>0} ship&&ship.Side!=side)
        {
            V targetShip=ship.Pose(Time).Center;
            if((targetShip-origin).Length<reach&&FireTrace(origin,targetShip,b)>=.999)
            {
                TrackContact(b,cruiserContact,targetShip,player);
                return;
            }
        }
        bool Visible(V eye)=>(eye-origin).Length<reach&&FireTrace(origin,eye,b)>.999;
        // Preserve the very short opportunity earned by the squad at the gate.
        // A manual order elsewhere still wins, even if the core is visible.
        var objective=Strongholds.Beacon(side>0);
        bool exposed=Strongholds.Open(sectors,side>0)&&Visible(objective);
        if(exposed&&(b.Assignment==Sector.Count||Across(b.Destination,objective)<410))
        {
            b.Gunner.Clear();
            if(!Aligned(b,objective)||Time<b.NextAttack){b.ScanAt=Time+.06;return;}
            b.NextAttack=Time+.85;
            var muzzle=Emit(b,side<0);
            if(cannon){SendShell(b,muzzle,(objective-muzzle).Unit,false);return;}
            VehicleTrail(b,muzzle,objective,Banner.Owner(side));
            StrikeBase(side>0,(18+10*b.Unit)*b.GearSet.Main.Boost,false);
            return;
        }
        Bot? target=null;
        double nearest=reach;
        foreach(var e in Bots)
        {
            if(!e.Alive||e.Enemy!=local||!SpotBot(e,origin))continue;
            double distance=(e.Eye-origin).Length;
            if(distance>=nearest||!Visible(e.Eye))continue;
            nearest=distance;target=e;
        }
        bool you=!local&&!Driving&&!Dead&&SpotPlayer(origin)&&(player.Eye-origin).Length<nearest&&Visible(player.Eye);
        bool tank=b.Module==2;
        if((tank||target==null&&!you)&&NearestVehicle(opponent,origin,tank?reach+105:reach,source:b) is {} hull)
        {
            TrackContact(b,hull,HullAim(hull),player);
            return;
        }
        if(you||target!=null)
        {
            TrackContact(b,you?player:target!,(you?player.Eye:target!.Eye)-new V(0,0,19),player);
            return;
        }
        b.Gunner.Clear();
        foreach(var flag in sectors)
        {
            if(flag.Owner!=-side||flag.Hull==0||!Visible(flag.Center))continue;
            if(!Aligned(b,flag.Center)||Time<b.NextAttack){b.ScanAt=Time+.06;return;}
            b.NextAttack=Time+.92;
            var tip=Emit(b,side<0);
            if(cannon){SendShell(b,tip,(flag.Center-tip).Unit,false);return;}
            VehicleTrail(b,tip,flag.Center,Banner.Owner(side));
            BreakTower(flag.Id,(15+9*b.Unit)*b.GearSet.Main.Boost);
            return;
        }
    }
    private static V HullAim(Base b)=>UnitCenter(b)+(b.Unit==Titan.Colossus?new V(0,0,35*Strongholds.Scale(b.Unit)):default);
    private static V UnitCenter(Base b)=>b.Position+new V(0,0,Strongholds.HullOffset(b.Unit));
    private void HitUnit(Base b,double damage,bool personal,WeaponSpec? fired=null)
    {
        if(b.Unit==0||damage<=0||fired!=null&&Balance.AgainstHull(fired,Balance.Chassis(b.Unit))<=0)return;
        b.Scar=personal||fired!=null?(fired??Weapon).Shape switch{"acid"=>0x96E542,"pulse" or "vapor"=>0xD6A0FF,_=>0xFFAF4F}:0xFFAF4F;
        int before=b.Hull;
        // Bill fractional damage once, not a whole point on every pellet.
        // Otherwise 2.9 and 2.4 (with extra plates) both cost three hull.
        double net=damage*(1-b.GearSet.Guard)+(before==HullCapacity(b.Unit)?0:b.DamageRemainder);
        int hit=Math.Max(0,(int)Math.Ceiling(net-1e-8));
        b.DamageRemainder=net-hit;
        if(hit==0)return;
        b.Service=null;b.RepairAfter=Time+1.6;
        b.Hull=Math.Max(0,b.Hull-hit);
        if(b==home&&Driving)
        {
            damageUntil=Time+.64;damageTaken=before-b.Hull;
            if(damageTaken>0)Cue(Sound.Hurt);
        }
        if(personal&&fired?.Shape!="flare")Confirm(before-b.Hull,b.Hull==0);
        if(b.Hull==0)
        {
            if(personal&&!Allied(b))Decorate(b.Unit);
            FactoryLoss(b);
            b.HQ.GridAccount.Destroyed++;
            b.Autonomous=b.Returning=false;b.LostAt=Time;b.Wreck=UnitCenter(b);b.LostUnit=b.Unit;b.LostCourse=b.Course;
            RememberWreck(b);
            CancelPickup(b);
            if(b==awaitingSeat)CancelSeat(lost:true);
            b.CallCrew=false;b.ReservedUntil=0;if(b==home)DriverLost();
            LeaveVehicle(b,true);b.Glide=null;b.Unit=0;b.Lock=0;b.Seeker=null;WorldSound(Sound.Detonate,b.Wreck,true);
            if(garageOpen&&bench!=0&&workshopVehicle==b&&workshopSerial==b.Serial)
            {
                // Invalidate only the wreck's unfinished changes. A fresh
                // order must use the last fitted loadout and the current seat.
                workshopVehicle=null;workshopSerial=0;rotatingRig=false;
                ClearFittings();
                Show("Машина потеряна. Открыт новый корпус","Vehicle lost. Showing a new hull");
            }
            if(personal)Award(650);
        }
    }
}
