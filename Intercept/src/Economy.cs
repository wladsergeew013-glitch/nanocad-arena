namespace CadDustLab;

public readonly record struct BaseView(bool East,int Research,int Generator,int Gear,int Power,int Unit,V Position,int Hull)
{
    public int Scar {get;init;}=default;
    public V? Wreck {get;init;}=default;
    public double Age {get;init;}=default;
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
        public Bot? Driver;
        public V Wreck;
        public double LostAt=-100;
        public int Scar;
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
        public BaseView View(bool east,double time)=>new(east,Research,Generator,Gear,(int)Power,Unit,Position,Hull){
            Wreck=time-LostAt<1.2?Wreck:null,Age=time-LostAt,Scar=Scar,
            PilotId=Driver?.Id??0,Module=Module,Blueprints=Blueprints,Lock=Lock,Seeker=Seeker,AirTime=Math.Clamp(AirUntil-time,0,3),Course=Course,Travel=Travel,Integrity=Integrity,MaxIntegrity=MaxIntegrity,Tower=Tower,Turn=Turn,Rebuild=Math.Max(0,Rebuild-time),
            Alert=AlertUntil>time,Science=(int)Science,Mask=Mask};
    }
    private Base home=new(),rival=new();
    private double aiAt;
    private Base BaseFor(bool east)=>east==(PlayerTeam==Team.CT)?home:rival;
    private Industry EconomyView()=>new(Driving?home.View(Side<0,Time) with{PilotId=-1}:home.View(Side<0,Time),rival.View(Side>0,Time),home.TowerTier);
    public static readonly int[] Prices={0,0,0,1200,600,900,650,850,1350,1750};
    public static readonly int[] Energy={0,0,0,0,0,0,0,20,45,65};
    private void StartIndustry(bool reset)
    {
        ResetDrive();
        if(reset||!Demolition){home=new();rival=new();}
        aiAt=Time+WarmupDuration+3;
        foreach(var b in new[]{home,rival}){b.Unit=b.Hull=0;b.Route.Clear();}
        if(!Demolition&&Rounds)
        {
            foreach(bool east in new[]{false,true})
            {
                var b=BaseFor(east);
                var spawn=Strongholds.Bay(east);
                b.Route=DriveOut(east);
                if(b.Route.Count==0)continue;
                b.Course=east?Math.PI:0;b.Travel=0;b.Unit=1;b.Hull=135;b.Position=spawn;
                b.Waypoint=0;b.NextAttack=Time+WarmupDuration+.5;
            }
        }
    }
    private List<V> DriveOut(bool east)
    {
        V exit=Strongholds.Bay(east)+new V(east?-126:126,0,0);
        var route=scene.Navigation.Path(exit,Strongholds.Approach(!east));
        if(route.Count!=0)route.Insert(0,exit);
        return route;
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
            if(b.Generator==0 || b.Research<key-6){Note("Нужны генератор и исследование базы","Generator and research required");return;}
            if(b.Power<Energy[key]){Note("Мало энергии","More power required");return;}
            if(b.Unit!=0){Note("Место техники занято","Vehicle slot occupied");return;}
            bool east=(local?Side:-Side)<0;
            var spawn=Strongholds.Bay(east);
            bool air=local&&!east&&airdrop;
            if(air&&!LandingPoint(cursor,true,out spawn))
            {Note("Сброс закрыт. Нужна видимая свободная площадка","Pick visible, open ground");return;}
            if(!air&&key==9)spawn=Strongholds.FlightPad(east);
            b.Route=air||key==9?scene.Navigation.Path(spawn,Strongholds.Approach(!east)):DriveOut(east);
            if(b.Route.Count==0){Note("Нет выезда","No exit");return;}
            b.AirUntil=air?Math.Max(freezeEnds,Time)+3:0;
            if(local)ResetDrive();
            b.Scar=0;b.Seeker=null;b.Lock=0;b.Course=east?Math.PI:0;b.Travel=0;b.Position=spawn;b.Waypoint=0;b.Unit=key-6;b.Hull=key==8?245:135;
            b.Power-=Energy[key];b.NextAttack=Time+.5;
        }
        else
        {
            if(b.Gear>=3){Note("Максимальный уровень","Maximum level");return;}
            if(b.Gear>0&&b.Gear>=Tech.Level(b.Mask,1)){Note("Откройте следующий уровень в дереве","Unlock the next tech tier");return;}
            b.Gear++;b.Power-=5;
        }
        if(local)TeamCredits-=Prices[key];else enemyCredits-=Prices[key];
        if(local){Cue(Sound.Buy);Note("Заказ выполнен","Order complete");}
    }
    private void EconomyTick(double dt,Player player)
    {
        double active=Math.Min(dt,Math.Max(0,Time-freezeEnds));
        home.Science+=active;rival.Science+=active;
        if(Time>=incomeAt)
        {
            TeamCredits=Math.Min(5000,TeamCredits+Income(Side));
            enemyCredits=Math.Min(5000,enemyCredits+Income(-Side));
            if(!Dead){Award(Tech.Has(home.Mask,3)?260:140);Train(8);}
            foreach(var bot in Bots)
                if(bot.Alive||bot.Pilot)PayBot(bot,55+BaseFor(bot.IsCt).Gear*10);
            incomeAt+=5;
        }
        foreach(var b in Bots)
        {
            if(b.Alive||b.Pilot||b.DeadAt<0||Time-b.DeadAt<10||pods.Any(p=>p.Id==b.Id))continue;
            b.Taken=false;
            ReturnBot(b,ExitFor(b.IsCt,b.Home),false);
        }
        if(Time>=aiAt)
        {
            aiAt=Time+6;
            foreach(int index in Development)
                if(!Tech.Has(rival.Mask,index)){Study(rival,index,false);break;}
            if(Side>0&&factory==null&&buildSite==null&&enemyCredits>=1600&&Time>factoryReady)
                Deploy(true,new V(1800,523,64.03),false);
            if(Side<0&&Bots.Any(b=>b.Enemy&&!b.Alive&&Time-b.DeadAt<6))
                Deploy(false,new V(921,330,64.03),false);
            if(rival.Tower==0&&enemyCredits>=1600&&Time>=rival.Rebuild)BuildDefense(false);
            else if(rival.Generator==0)Invest(4,false);
            else if(rival.Unit==0)Invest(6+rival.Research,false);
            else if(rival.Gear<Math.Max(1,Tech.Level(rival.Mask,1)))Invest(6,false);
        }
        OutpostTick(player);
        DefenseTick(false,player);DefenseTick(true,player);
        BoardingTick(dt);
        UnitTick(home,Side,dt,player);UnitTick(rival,-Side,dt,player);
    }
    private void UnitTick(Base b,int side,double dt,Player player)
    {
        double production=Generation(side);
        b.Power=Math.Min(100,b.Power+dt*production);
        if(b.Unit==0||b.Route.Count==0)return;
        if(b.AirUntil>Time)return;
        if(b.AirUntil>0)
        {
            if(BlockedLanding(b.Position))
            {
                b.Position=b.Unit==3?Strongholds.FlightPad(false):Strongholds.Bay(false);
                b.Route=b.Unit==3?scene.Navigation.Path(b.Position,Strongholds.Approach(true)):DriveOut(false);b.Waypoint=0;
                if(b.Route.Count==0)b.Route.Add(b.Position);
                Show("Точка оспаривается. Техника выйдет с завода","Landing contested. Vehicle rerouted");
            }
            b.AirUntil=0;Cue(Sound.Warp);
        }
        if(b==home&&Driving)
        {
            if(b.Module==3)SkyTick(b,rival,dt);
            return;
        }
        if(b!=home||!Parked)FollowRoute(b,dt);
        if(b.Driver!=null)b.Driver.Eye=b.Position;
        if(b==rival)b.Module=home.Unit switch{3=>3,2=>2,_=>b.Unit==2?2:0};
        var opponent=b==home?rival:home;
        if(b.Module==3){SkyTick(b,opponent,dt);return;}
        AutoEngage(b,opponent,side,player);
    }
    private static void FollowRoute(Base b,double dt)
    {
        var d=b.Route[b.Waypoint]-b.Position;
        double step=dt*(b.Driver!=null?1.12:1)*(b.Unit==2?88:b.Unit==1?185:155);
        if(Math.Abs(d.X)+Math.Abs(d.Y)>.1)
            b.Course+=Math.Clamp(Math.IEEERemainder(Math.Atan2(d.Y,d.X)-b.Course,Math.Tau),-dt*4,dt*4);
        b.Travel+=Math.Min(d.Length,step);
        b.Position+=d.Unit*Math.Min(d.Length,step);
        if(d.Length<=step&&b.Waypoint+1<b.Route.Count)b.Waypoint++;
    }
    private void AutoEngage(Base b,Base opponent,int side,Player player)
    {
        b.Lock=0;b.Seeker=null;
        if(Time<b.NextAttack)return;
        var origin=UnitCenter(b);
        b.NextAttack=Time+.25;
        bool local=side==Side;
        bool Visible(V eye)=>(eye-origin).Length<430&&scene.Trace(origin,eye)>.999;
        var target=Bots.FirstOrDefault(e=>e.Alive&&e.Enemy==local&&Visible(e.Eye));
        bool you=!local&&!Driving&&!Dead&&Visible(player.Eye)&&(target==null||(player.Eye-origin).Length<(target.Eye-origin).Length);
        bool tank=b.Module==2;
        var opposite=UnitCenter(opponent);
        bool duel=opponent.Unit!=0&&opponent.AirUntil<=Time&&(opposite-origin).Length<(tank?640:475)&&scene.Trace(origin,opposite)>.999;
        if(duel&&(tank||target==null&&!you))
        {
            b.NextAttack=Time+(tank?1.31:.68);
            double raw=(b.Unit==2?36:b.Unit==3?26:19)*(tank?1.7:1);
            var kind=tank?DamageType.Siege:b.Module==1?DamageType.Rapid:DamageType.Standard;
            TraceLight(origin,opposite,tank?0xB4C4FF:0xF9B459,true);
            HitUnit(opponent,raw*Balance.Factor(kind,Balance.Chassis(opponent.Unit)),false);
            return;
        }
        if(target==null&&!you)
        {
            var objective=Strongholds.Beacon(side>0);
            if(Strongholds.Open(sectors,side>0)&&Visible(objective)){
                b.NextAttack=Time+.85;
                TraceLight(origin,objective,side==1?0xFFBB55:0x79FDFD,true);
                StrikeBase(side>0,18+10*b.Unit,false);
            }
            return;
        }
        b.NextAttack=Time+(b.Module==1?.38:tank?1.31:.75);
        var p=you?player.Eye:target!.Eye;
        TraceLight(origin,p,side==1?0xFFBB55:0x79FDFD,true);
        int cost=b.Unit==1?12:b.Unit==2?27:21;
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
    private static V UnitCenter(Base b)=>b.Position+new V(0,0,b.Unit==3?62:-38);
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
            b.LostAt=Time;b.Wreck=UnitCenter(b);
            if(b==home){CancelPickup();waitUntil=0;DriverLost();}
            LeaveVehicle(b,true);b.Unit=0;b.Lock=0;b.Seeker=null;Cue(Sound.Pulse);
            if(personal)Award(650);
        }
    }
}
