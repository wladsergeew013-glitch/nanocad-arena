namespace CadDustLab;

public readonly record struct BaseView(bool East,int Research,int Generator,int Gear,int Power,int Unit,V Position,int Hull)
{
    public int Scar {get;init;}=default;
    public V? Wreck {get;init;}=default;
    public int LostUnit {get;init;}=default;
    public double LostCourse {get;init;}=default;
    public double Age {get;init;}=default;
    public int TowerLevel {get;init;}=default;
    public int PilotId {get;init;}=default;
    public int Module {get;init;}=default;
    public int Blueprints {get;init;}=default;
    public double Lock {get;init;}=default;
    public V? Seeker {get;init;}=default;
    public double AirTime {get;init;}=default;
    public double Course {get;init;}=default;
    public double Travel {get;init;}=default;
    public int Integrity {get;init;}=default;
    public int MaxIntegrity {get;init;}=default;
    public int Tower {get;init;}=default;
    public double Turn {get;init;}=default;
    public double Rebuild {get;init;}=default;
    public bool Alert {get;init;}=default;
    public int Science {get;init;}=default;
    public int Mask {get;init;}=default;
}
public readonly record struct Industry(BaseView Home,BaseView Rival,int TowerTier);
public sealed partial record CombatSnapshot { public Industry Economy {get;init;} }

public sealed partial class Combat
{
    private sealed class Base
    {
        public readonly Treasury Funds=new();
        public readonly FleetLog Log=new();
        public readonly List<ParkedChassis> Parked=new(3);
        public bool Encounter,AutomaticCrew;
        public double CrewCheck,LastAdvance;
        public V LastPlace;
        public int Assignment=-1;
        public double Consider,CommitUntil;
        public readonly int[] Groups=new int[3];
        public Bot? Driver,Pickup;
        public double PickupLimit,ReassignAt,RerouteAt;
        public V Wreck;
        public double LostAt=-100,LostCourse;
        public int LostUnit;
        public int Scar,Order;
        public bool Returning,CustomModule;
        public double EvaluateModuleAt;
        public string Expense="";
        public int Module,Blueprints=1;
        public double Lock;
        public V? Seeker;
        public int Generator,Gear,Unit,Hull,Mask,Tower,TowerTier;
        public int Research=>Math.Max(1,Tech.Level(Mask,2));
        public int Integrity=Strongholds.Integrity,MaxIntegrity=Strongholds.Integrity;
        public double Science=12,AlertUntil,Turn,Rebuild,NextZap;
        public double Power=30,NextAttack;
        public V Position;
        public double Course,Travel,AirUntil;
        public List<V> Route=new();
        public int Waypoint;
        public V Destination;
        public ShelterWall[]? Walls;
        public double YieldSince=-1,Retry,Adjusted;
        public bool Stalled;
        public void SetTrip(V point)
        {
            Assignment=-1;Consider=CommitUntil=LastAdvance=0;
            Destination=point;Waypoint=0;Walls=null;Route.Clear();
            YieldSince=-1;Retry=Adjusted=0;Stalled=false;
        }
        public BaseView View(bool east,double time)=>new(east,Research,Generator,Gear,(int)Power,Unit,Position,Hull){
            Wreck=time-LostAt<28?Wreck:null,Age=time-LostAt,Scar=Scar,LostUnit=LostUnit,LostCourse=LostCourse,
            TowerLevel=TowerTier,PilotId=Driver?.Id??0,Module=Module,Blueprints=Blueprints,Lock=Lock,Seeker=Seeker,AirTime=Math.Clamp(AirUntil-time,0,3),Course=Course,Travel=Travel,Integrity=Integrity,MaxIntegrity=MaxIntegrity,Tower=Tower,Turn=Turn,Rebuild=Math.Max(0,Rebuild-time),
            Alert=AlertUntil>time,Science=(int)Science,Mask=Mask};
    }
    private Base home=new(),rival=new();
    private double aiAt;
    private Base BaseFor(bool east)=>east==(PlayerTeam==Team.CT)?home:rival;
    private Industry EconomyView()=>new(Driving?home.View(Side<0,Time) with{PilotId=-1}:home.View(Side<0,Time),rival.View(Side>0,Time),home.TowerTier);
    public static readonly int[] Prices={0,0,0,1200,600,900,650,850,1350,1750,1550};
    public static readonly int[] Energy={0,0,0,0,0,0,0,20,45,65,52};
    private void StartIndustry(bool reset)
    {
        ResetDrive();careAt=0;
        if(reset||!Demolition){home=new();rival=new();}
        planAt=aiAt=Time+WarmupDuration+3;
        foreach(var b in new[]{home,rival}){b.Unit=b.Hull=0;b.Route.Clear();}
        if(!Demolition&&Rounds)
        {
            foreach(bool east in new[]{false,true})
            {
                var b=BaseFor(east);
                var spawn=Strongholds.Bay(east);
                b.SetTrip(Strongholds.Approach(!east));
                b.Course=east?Math.PI:0;b.Travel=0;b.Unit=1;b.Hull=135;b.Position=spawn;
                b.Waypoint=0;b.NextAttack=Time+WarmupDuration+.5;b.ReassignAt=Time+WarmupDuration+2;
            }
        }
    }
    private void Invest(int key,bool local)
    {
        var b=local?home:rival;
        if(key==4){BuildGrid(local,false);return;}
        int available=local?TeamCredits:enemyCredits;
        void Note(string ru,string en){if(local)Show(ru,en);}
        if(key==6&&b.Power<5){Note("Нужно 5 энергии","Need 5 energy");return;}
        if(available<Prices[key]){Note("Недостаточно влияния","Not enough influence");return;}
        if(key>=7)
        {
            if(b.Generator==0 || b.Research<MinimumTech(key-6)){Note("Нужны генератор и исследование базы","Generator and research required");return;}
            if(b.Power<Energy[key]){Note("Мало энергии","More power required");return;}
            if(b.Parked.Any(p=>p.View.Unit==key-6)||b.Unit!=0&&(!local||!CanExchange||b.Unit==key-6))
            {Note("Верните технику на завод и освободите место","Return to the factory and dismount");return;}
            bool east=(local?Side:-Side)<0;
            var spawn=Strongholds.Bay(east);
            bool air=local&&!planning&&!east&&airdrop;
            if(air&&!LandingPoint(cursor,true,out spawn))
            {Note("Сброс закрыт. Нужна видимая свободная площадка","Pick visible, open ground");return;}
            if(air?!ParkingClear(key-6,spawn):!FindPad(key-6,east,out spawn))
            {Note("Площадка занята. Освободите выезд","No clear parking pad");return;}
            if(!Pay(b,Purchase.Vehicle,Prices[key],Energy[key],item:key-6))return;
            Stow(b,east);
            b.SetTrip(Strongholds.Approach(!east));
            b.AirUntil=air?Math.Max(freezeEnds,Time)+3:0;
            if(local)
            {
                ResetDrive();
                // Only a personal order holds the seat. Automatic production needs a pilot immediately.
                if(!planning||b.Order!=0)waitUntil=Math.Max(Time,freezeEnds)+30;
            }
            b.ReassignAt=Time+1;
            b.Returning=false;b.EvaluateModuleAt=0;b.Scar=0;b.Seeker=null;b.Lock=0;b.Course=east?Math.PI:0;b.Travel=0;b.Position=spawn;b.Waypoint=0;b.Unit=key-6;b.Hull=HullCapacity(b.Unit);
            b.NextAttack=Time+.5;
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
    private void EconomyTick(double dt,Player player)
    {
        double active=Math.Min(dt,Math.Max(0,Time-freezeEnds));
        home.Science+=active*(Tech.Has(home.Mask,13)?1.5:1);
        rival.Science+=active*(Tech.Has(rival.Mask,13)?1.5:1);
        if(active>0)FacilitiesTick();
        if(reviewHost!=null&&Strongholds.Pressure(Remaining)!=Strongholds.Pressure(Remaining-active))
            JournalEvent("Урон по открытой базе ×"+Strongholds.Pressure(Remaining));
        if(Time>=incomeAt)
        {
            TeamCredits=Math.Min(5000,TeamCredits+Income(Side));
            enemyCredits=Math.Min(5000,enemyCredits+Income(-Side));
            if(!Dead)Train(Tech.Has(home.Mask,3)?12:8);
            foreach(var bot in Bots)
                if(bot.Alive||bot.Pilot)PayBot(bot,55+BaseFor(bot.IsCt).Gear*10);
            incomeAt+=5;
        }
        foreach(var b in Bots)
        {
            if(b.Alive||b.Pilot||b.DeadAt<0||Time-b.DeadAt<10||pods.Any(p=>p.Id==b.Id))continue;
            b.Taken=false;
            ReturnToDuty(b);
        }
        if(Time>=aiAt){aiAt=Time+6;PlanEconomy(false);}
        if(autoEconomy&&Time>=planAt){planAt=Time+(home.Order>0?1:6);PlanEconomy(true);}
        OutpostTick(player);
        DefenseTick(false,player);DefenseTick(true,player);
        if(autoEconomy)Recall();
        CrewTick(home,dt);CrewTick(rival,dt);
        UnitTick(home,Side,dt,player);UnitTick(rival,-Side,dt,player);
        home.Log.Step(home,active,Driving,Side<0,sectors);
        rival.Log.Step(rival,active,false,Side>0,sectors);
    }
    private void UnitTick(Base b,int side,double dt,Player player)
    {
        double production=Generation(side);
        b.Power+=dt*production;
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
            if(b.Module==3)SkyTick(b,rival,dt);
            return;
        }
        if(b.Driver is not {Pilot:true,Health:>0} pilot)
        {
            b.Lock=0;b.Seeker=null;
            if(b.Driver!=null)LeaveVehicle(b,true);
            return;
        }
        var opponent=b==home?rival:home;
        if(!b.CustomModule&&(b==rival||autoEconomy)&&Time>=b.EvaluateModuleAt)ChooseModule(b,opponent);
        AssignVehicle(b,side,pilot);
        FollowRoute(b,dt);
        pilot.Eye=CrewPosition(b.Unit,b.Position);
        if(b.Module==3){SkyTick(b,opponent,dt);return;}
        AutoEngage(b,opponent,side,player);
    }
    private void AutoEngage(Base b,Base opponent,int side,Player player)
    {
        b.Lock=0;b.Seeker=null;
        if(Time<b.NextAttack)return;
        var origin=UnitCenter(b);
        b.NextAttack=Time+.25;
        bool local=side==Side;
        bool Visible(V eye)=>(eye-origin).Length<430&&scene.Trace(origin,eye)>.999;
        // Preserve the very short opportunity earned by the squad at the gate.
        // A manual order elsewhere still wins, even if the core is visible.
        var objective=Strongholds.Beacon(side>0);
        bool exposed=Strongholds.Open(sectors,side>0)&&Visible(objective);
        if(exposed&&(b.Assignment==4||Across(b.Destination,objective)<410))
        {
            b.NextAttack=Time+.85;
            VehicleTrail(b,origin,objective,Banner.Owner(side));
            StrikeBase(side>0,18+10*b.Unit,false);
            return;
        }
        var target=Bots.FirstOrDefault(e=>e.Alive&&e.Enemy==local&&SpotBot(e,origin)&&Visible(e.Eye));
        bool you=!local&&!Driving&&!Dead&&SpotPlayer(origin)&&Visible(player.Eye)&&(target==null||(player.Eye-origin).Length<(target.Eye-origin).Length);
        bool tank=b.Module==2;
        var opposite=UnitCenter(opponent);
        bool duel=opponent.Unit!=0&&opponent.AirUntil<=Time&&(opposite-origin).Length<(tank?640:475)&&scene.Trace(origin,opposite)>.999;
        if(duel&&(tank||target==null&&!you))
        {
            b.NextAttack=Time+(tank?1.31:.68);
            double raw=(b.Unit is 2 or 4?36:b.Unit==3?26:19)*(tank?1.7:1);
            var kind=tank?DamageType.Siege:b.Module==1?DamageType.Rapid:DamageType.Standard;
            VehicleTrail(b,origin,opposite,tank?0xB4C4FF:0xF9B459);
            HitUnit(opponent,raw*Balance.Factor(kind,Balance.Chassis(opponent.Unit)),false);
            return;
        }
        if(target==null&&!you)
        {
            foreach(var flag in sectors)
            {
                if(flag.Owner!=-side||flag.Hull==0||!Visible(flag.Center))continue;
                b.NextAttack=Time+.92;
                VehicleTrail(b,origin,flag.Center,Banner.Owner(side));
                BreakTower(flag.Id,15+9*b.Unit);
                return;
            }
            return;
        }
        b.NextAttack=Time+(b.Module==1?.38:tank?1.31:.75);
        var p=you?player.Eye:target!.Eye;
        VehicleTrail(b,origin,p,Banner.Owner(side));
        int cost=b.Unit==1?12:b.Unit is 2 or 4?27:21;
        var attack=tank?DamageType.Siege:b.Module==1?DamageType.Rapid:DamageType.Standard;
        if(you){HurtPlayer(cost,player,origin,attack);if(Dead)Record(-1,0,side<0,"AUTO");}
        else Damage(target!,cost*Balance.Factor(attack,BotArmor(target!)),false,p,item:"AUTO");
        if(b.Module==1)
        {
            foreach(var other in Bots)
                if(other!=target&&other.Alive&&other.Enemy==local&&(other.Eye-p).Length<80&&scene.Trace(p,other.Eye)>.999)
                    Damage(other,cost*.45*Balance.Factor(attack,BotArmor(other)),false,other.Eye,item:"ECHO");
        }
        // A vehicle can draw automatic return fire from nearby opposing bots.
        if(target!=null)HitUnit(b,12,false);
    }
    private static V UnitCenter(Base b)=>b.Position+new V(0,0,Strongholds.HullOffset(b.Unit));
    private void HitUnit(Base b,double damage,bool personal)
    {
        if(b.Unit==0)return;
        b.Scar=personal?Weapon.Shape switch{"acid"=>0x96E542,"pulse" or "vapor"=>0xD6A0FF,_=>0xFFAF4F}:0xFFAF4F;
        int before=b.Hull;
        b.Hull=Math.Max(0,b.Hull-(int)Math.Ceiling(damage));
        if(b==home&&Driving)
        {
            damageUntil=Time+.64;damageTaken=before-b.Hull;
            if(damageTaken>0)Cue(Sound.Hurt);
        }
        if(personal)Confirm(damage,b.Hull==0);
        if(b.Hull==0)
        {
            b.Returning=false;b.LostAt=Time;b.Wreck=UnitCenter(b);b.LostUnit=b.Unit;b.LostCourse=b.Course;
            CancelPickup(b);
            if(b==home){waitUntil=0;DriverLost();}
            LeaveVehicle(b,true);b.Unit=0;b.Lock=0;b.Seeker=null;Cue(Sound.Pulse);
            if(personal)Award(650);
        }
    }
}
