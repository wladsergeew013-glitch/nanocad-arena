namespace CadDustLab;

// Both controllers and the factory preview use these same game values.
public readonly record struct Part(int Kind,int Level)
{
    internal int Grade=>Math.Max(1,Level);
    internal double Boost=>1+.20*(Grade-1);
}
public readonly record struct Rig(Part Main,Part Left,Part Right,Part Crown,Part Armor)
{
    internal Part At(int slot)=>slot switch{0=>Main,1=>Left,2=>Right,3=>Crown,_=>Armor};
    internal Rig With(int slot,Part p)=>slot switch{
        0=>this with{Main=p},1=>this with{Left=p},2=>this with{Right=p},
        3=>this with{Crown=p},_=>this with{Armor=p}};
    internal bool Armed=>Left.Kind+Right.Kind+Crown.Kind>0;
    internal double Speed=>Armor.Kind switch{1=>1.15+.05*(Armor.Grade-1),2=>.84+.02*(Armor.Grade-1),_=>1};
    internal double Guard=>Armor.Kind switch{1=>-.16+.02*(Armor.Grade-1),2=>.18+.04*(Armor.Grade-1),_=>0};
    internal double Impact(int unit)=>Main.Boost*((unit,Main.Kind) switch
    {
        (_,3)=>37,(1,0)=>16,(1,1)=>14,(2 or 4,0)=>155,(2 or 4,1)=>118,(2 or 4,2)=>198,
        _=>(unit is 2 or 4?63:unit==3?45:33)*(Main.Kind==2?1.57:Main.Kind==1?.78:1)
    });
    internal double Cycle(int unit)=>(unit,Main.Kind) switch
    {
        (_,3)=>2.7,(_,2)=>1.1,(1,0)=>.102,(1,1)=>.09,(2 or 4,1)=>1.28,(2 or 4,0)=>1.16,(_,1)=>.19,_=>unit is 2 or 4?.59:.31
    };
    internal bool Cannon(int unit,bool east)=>(unit==2||unit==4&&east)&&Main.Kind!=3;
    internal double Reach=>36*(Main.Kind switch{1=>96,2=>102,_=>90});
    internal double Velocity=>Main.Kind switch{1=>1836,2=>2520,_=>2160};
    internal double Radius(int unit)=>unit is 2 or 4?Main.Kind switch{0=>216,1=>288,2=>162,_=>0}:0;
    internal double Splash(int unit)=>Radius(unit)>0?Main.Boost*(Main.Kind switch{1=>156,2=>97,_=>129}):0;
    internal static double Pulse(Part p)=>(p.Kind switch{1=>9,2=>26,3=>18,_=>0})*p.Boost;
    internal static double Interval(Part p,int unit)=>p.Kind switch{1=>unit==2?.136:.42,2=>1.45,3=>.82,_=>0};
    internal static DamageType Effect(int kind)=>kind switch{1=>DamageType.Rapid,2=>DamageType.Siege,3=>DamageType.Air,_=>DamageType.Standard};
    // The main gun on the flyer has a separate anti-vehicle charge. Using
    // rifle ammunition here made both standard and rapid shots do zero
    // damage in a dogfight, even when the reticle showed a perfect hit.
    internal double MainFactor(int unit,Plating target)=>
        unit==3&&Main.Kind is 0 or 1&&target is Plating.Flyer or Plating.Scout or Plating.Tank?
            Balance.Factor(DamageType.Plasma,target)*(Main.Kind==1?.66:1):
            Balance.Factor(Effect(Main.Kind),target);
    internal static bool Bastion(int unit,bool east)=>unit==4&&!east;
    internal static Rig StandardArms=>new(default,new(0,1),new(1,1),default,default);
    internal static double ArmDamage(Part p)=>(p.Kind switch{0=>165,1=>23,2=>134,_=>44})*p.Boost;
    internal static double ArmCycle(Part p)=>p.Kind switch{0=>1.15,1=>.113,2=>1.36,_=>.57};
    internal static double ArmRange(int kind)=>kind switch{0=>166,1=>1600,2=>2520,_=>FlightRules.AirDefence};
    internal static double ArmSpan(int kind)=>kind switch{0=>33,1=>46,2=>52,_=>38};
    internal static string Name(int slot,int kind,int unit,UiLanguage lang,bool east=false)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        if(Bastion(unit,east)&&slot is 1 or 2)return kind switch{
            0=>L("Силовой кулак","Power fist"),1=>L("Пулемёт","Heavy MG"),
            2=>L("Ударная пушка","Siege gun"),_=>L("Зенит","Zenith")};
        if(slot==0&&unit==4&&east&&kind==1)return L("Осколочный","Fragmentation");
        if(slot==0)return Combat.Loadout(kind,unit,lang);
        if(slot==4)return kind switch{1=>L("Облегчённая","Light shell"),2=>L("Многослойная","Layered shell"),_=>L("Штатная","Standard")};
        return kind switch{1=>L("Искра","Spark"),2=>L("Разлом","Rift"),3=>L("Зенит","Zenith"),_=>L("Пусто","Empty")};
    }
    internal static string Socket(int slot,int unit,bool east,UiLanguage lang)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        bool arms=unit==4&&!east;
        return slot switch{0=>L("Основной","Primary"),4=>L("Броня","Armor"),3=>L("Верхний","Dorsal"),
            1=>unit==1?L("Боковой","Side"):unit==3?L("Л. крыло","L. wing"):arms?L("Л. рука","L. arm"):L("Л. борт","Left"),
            _=>unit==3?L("П. крыло","R. wing"):arms?L("Пр. рука","R. arm"):L("Пр. борт","Right")};
    }
    internal static readonly int[][] Slots={Array.Empty<int>(),new[]{0,1,4},new[]{0,1,2,4},new[]{0,1,2,4},new[]{0,1,2,3,4}};
    private static readonly int[] ArmSockets={1,2,4};
    internal static int[] Sockets(int unit,bool east)=>Bastion(unit,east)?ArmSockets:Slots[unit];
    internal static int Count(int slot)=>slot==4?3:4;
    internal static int Price(int slot,int kind)=>slot switch{
        0=>Combat.VehicleFees[kind],4=>kind switch{1=>250,2=>450,_=>0},
        _=>kind switch{1=>250,2=>400,3=>300,_=>0}};
    internal static int Upgrade(int slot,int level)=>(slot==0?250:slot==4?225:175)*level;
    internal static bool Upgradable(int slot,Part p)=>(slot==0||p.Kind>0)&&p.Grade<3;
    internal static string Roman(int grade)=>grade switch{3=>"III",2=>"II",_=>"I"};
}
public readonly record struct ServoPose(double Yaw,double Pitch,double Pulse);
public readonly record struct Pods(ServoPose Left,ServoPose Right,ServoPose Crown)
{
    internal ServoPose At(int slot)=>slot==1?Left:slot==2?Right:Crown;
}
internal sealed record WorkshopView(int Unit,int Slot,int Choice,double Angle,Rig Current,Part Preview,int Fee,int[] Prices,int[] Grades,bool Upgrade,bool Locked,VehicleOffer Offer);
public sealed partial record CombatSnapshot { internal WorkshopView? Workshop {get;init;} }
public sealed partial class Combat
{
    private sealed class Equipment
    {
        public Rig Spec;
        public bool Configured,Manual;
        public int Selected;
        public readonly int[,] Owned=new int[5,4];
        public int Grade(int slot,int kind,int blueprints)
        {
            int rank=Owned[slot,kind];
            return rank>0?rank:kind==0||slot==0&&(blueprints&(1<<kind))!=0?1:0;
        }
    }
    private int bench,fixture,choice;
    private double angle;
    private void ViewVehicle(int unit)
    {
        if(unit is <1 or >4)return;
        if(!Driving&&Chassis(home,unit) is {} v)home=v;
        workshopSeat=Delivery.Player;
        bench=unit;angle=0;noticeUntil=0;
        ViewSocket(Rig.Sockets(unit,Side<0)[0]);Cue(Sound.Order);
    }
    private Rig CurrentRig(int unit)=>Chassis(home,unit)?.GearSet??home.HQ.Equipment[unit].Spec;
    private void ViewSocket(int slot)
    {
        if(!Rig.Sockets(bench,Side<0).Contains(slot))return;
        fixture=slot;choice=CurrentRig(bench).At(slot).Kind;
        angle=0;noticeUntil=0;
    }
    private WorkshopView? WorkshopState()
    {
        if(!MapOpen||!garageOpen||fundOpen||bench==0)return null;
        var source=home.HQ.Equipment[bench];
        var current=CurrentRig(bench);
        int[] prices=new int[Rig.Count(fixture)],grades=new int[prices.Length];
        for(int i=0;i<prices.Length;i++)
        {
            // The first tier unlocks across compatible sockets and chassis.
            // Each socket keeps its own paid upgrades.
            grades[i]=source.Grade(fixture,i,home.Blueprints);
            if(fixture is >=1 and <=3&&(home.HQ.PodBlueprints&(1<<i))!=0)
                grades[i]=Math.Max(1,grades[i]);
            if(Rig.Bastion(bench,Side<0)&&fixture is 1 or 2&&i==1)grades[i]=Math.Max(1,grades[i]);
            prices[i]=grades[i]>0?0:Rig.Price(fixture,i);
        }
        var part=new Part(choice,grades[choice]);
        bool installed=current.At(fixture).Kind==choice;
        bool upgrade=installed&&(Rig.Upgradable(fixture,part)||
            Rig.Bastion(bench,Side<0)&&fixture is 1 or 2&&part.Grade<3);
        int fee=upgrade?Rig.Upgrade(fixture,part.Grade):prices[choice];
        if(upgrade)part=part with{Level=part.Grade+1};
        return new(bench,fixture,choice,angle,current,part,fee,prices,grades,upgrade,installed&&!upgrade,WorkshopOffer());
    }
    private void ConfirmEquipment()
    {
        if(WorkshopState() is not {} w||w.Locked)return;
        var gear=home.HQ.Equipment[bench];
        if(w.Fee>0&&!Pay(home,Purchase.Module,w.Fee,item:1000+bench*100+fixture*10+choice))
        {Show("Недостаточно влияния","Need more influence");return;}
        var part=w.Preview with{Level=w.Preview.Grade};
        gear.Owned[fixture,choice]=part.Grade;
        gear.Configured=true;
        if(fixture==0)home.Blueprints|=1<<choice;
        else if(fixture<4)
        {
            home.HQ.PodBlueprints|=1<<choice;
            if(gear.Selected==fixture&&choice==0&&!Rig.Bastion(bench,Side<0))gear.Selected=0;
        }
        gear.Spec=gear.Spec.With(fixture,part);
        if(Chassis(home,bench) is {} v)
        {
            v.GearSet=v.GearSet.With(fixture,part);
            if(fixture==0)
            {
                v.Lock=0;v.Seeker=null;
                v.NextAttack=Math.Max(v.NextAttack,Time+.6);
            }
            else if(fixture<4)v.Servos[fixture-1].Reset(Time+.6);
        }
        Cue(Sound.Buy);
        string name=Rig.Name(fixture,choice,bench,Language,Side<0);
        Show("Установлено   /   "+name+"   "+Rig.Roman(part.Grade),"Installed   /   "+name+"   "+Rig.Roman(part.Grade));
    }
    private VehicleOffer WorkshopOffer()
    {
        string L(string ru,string en)=>Language.Pick(ru,en);
        VehicleOffer Block(string message)=>new(WorkshopAction.Blocked,message);
        if(awaitingSeat?.Unit==bench)
        {
            string wait=BoardingBusy?L("Место за вами. Завершите текущее действие","Seat reserved. Finish your current action"):
                L("Ваше место   /   Посадка через ","Your seat   /   Boarding in ")+BoardingWait(awaitingSeat)+L(" с"," s");
            return new(WorkshopAction.Pending,wait);
        }
        var queue=home.HQ.Queue;
        int index=queue.FindIndex(t=>t.Unit==bench);
        if(index>=0)
        {
            string hold=QueueReason(bench,index);
            return new(WorkshopAction.Pending,L("Очередь №","Queue #")+(index+1)+"   /   "+Recipient(queue[index].Seat,Language),hold);
        }
        var vehicle=Chassis(home,bench);
        if(Driving)return Block(L("Сначала выйдите из кабины","Leave your current vehicle first"));
        bool personal=vehicle!=null||workshopSeat==Delivery.Player;
        if(personal&&SeatPending)return Block(L("У вас уже есть заказ с посадкой","You already have a seat reserved"));
        if(personal&&Infiltrator)return Block(L("Смените «Призму» для пилотирования","Change out of Prism to pilot"));
        if(personal&&BoardingBusy)return Block(L("Сначала завершите текущее действие","Finish your current action first"));
        if(vehicle!=null)
        {
            if(vehicle.Driver!=null)return Block(L("Пилот в кабине. Сначала освободите место","Pilot on board. Release the pilot first"));
            if(vehicle.Pickup!=null&&!vehicle.AutomaticCrew)return Block(L("Уже назначен пилот","Pilot already assigned"));
            if(vehicle.AirUntil>0||Across(vehicle.Launch,Strongholds.Bay(Side<0))>730||
                Across(vehicle.Position,vehicle.Launch)>85||vehicle.Unit==3&&vehicle.Position.Z>vehicle.Launch.Z+22)
                return Block(L("Вне завода. Подойдите к машине и нажмите F","Away from factory. Approach and press F"));
            return new(WorkshopAction.Claim,vehicle.Pickup!=null?L("Отозвать бота и сесть","Recall crew and board"):
                Dead?L("Сесть при высадке","Board on deployment"):L("Сесть самому","Board now"));
        }
        int key=bench+6;
        bool direct=!autoEconomy||airdrop;
        bool canBuy=FactoryBlock(home,bench,Language)==""&&home.Generator>0&&home.Research>=MinimumTech(bench)&&AffordableChassis(key);
        if(canBuy&&(direct||home.Order==0))return new(WorkshopAction.Build,"");
        if(!direct&&RestrictedOrder(bench))return Block(L("Заказ ограничен штабом   /   Y   Бюджет","Restricted by HQ   /   Y   Budget"));
        return new(direct?WorkshopAction.Blocked:WorkshopAction.Queue,QueueReason(bench,queue.Count));
    }
    private string QueueReason(int unit,int ahead)
    {
        string L(string ru,string en)=>Language.Pick(ru,en);
        int key=unit+6;
        var needs=new List<string>(4);
        if(FactoryBlock(home,unit,Language) is {Length:>0} block)needs.Add(block);
        if(home.Generator==0)needs.Add(L("генератор","generator"));
        if(home.Research<MinimumTech(unit))
        {
            int topic=Tech.Has(home.Mask,6)?Tech.Has(home.Mask,7)?8:7:6;
            needs.Add(Tech.Topic(topic,Side<0,Language)+" ("+Tech.Price(topic)+L(" ОИ)"," RP)"));
        }
        var held=MaterialsHeld();
        int cash=Prices[key]+held.Cash-TeamCredits;
        int power=(int)Math.Ceiling(Energy[key]+held.Energy-home.Power);
        if(cash>0)needs.Add(cash+L(" ВЛ"," INF"));
        if(power>0)needs.Add(power+L(" Э"," E"));
        if(needs.Count>0)return L("Нужно   ","Need   ")+string.Join(" • ",needs);
        if(ahead>0)return L("Заказов впереди   ","Orders ahead   ")+ahead;
        if(!CanExchange)return L("Для выпуска выйдите из кабины","Leave your current vehicle first");
        if(!WithinLimits(home,Purchase.Vehicle,Prices[key],Energy[key]))return L("Штаб сохраняет резерв   /   Y   Бюджет","HQ reserve   /   Y   Budget");
        return L("Ожидание выпуска на свободную площадку","Waiting for factory and launch pad");
    }
    private void ConfirmChassis()
    {
        var offer=WorkshopOffer();
        switch(offer.Action)
        {
            case WorkshopAction.Build:
            case WorkshopAction.Queue:
                RequestVehicle(bench+6);
                break;
            case WorkshopAction.Claim:
                var v=Chassis(home,bench)!;
                if(v.Pickup!=null)CancelPickup(v);
                v.ReservedUntil=0;v.CallCrew=v.Autonomous=v.Returning=false;awaitingSeat=v;
                Cue(Sound.Order);
                JournalEvent("Завод · Место занято игроком · "+ChassisName(bench,Side<0,Language));
                break;
            case WorkshopAction.Blocked:
                Show(offer.Detail,offer.Detail);
                break;
        }
    }
    private void WorkshopKey(int key)
    {
        if(key is 27 or 'V' or '0'){bench=0;noticeUntil=0;return;}
        if(key=='C'){CloseMenu();return;}
        if(key is >= '1' and <= '5')
        {
            int index=key-'1';var slots=Rig.Sockets(bench,Side<0);
            if(index<slots.Length)ViewSocket(slots[index]);return;
        }
        if(key is 37 or 39){angle=Math.IEEERemainder(angle+(key==37?-.38:.38),Math.Tau);return;}
        if(key is 38 or 40)
        {
            int count=Rig.Count(fixture);choice=(choice+count+(key==38?-1:1))%count;noticeUntil=0;return;
        }
        if(key==13){ConfirmEquipment();return;}
        if(key is 'Q' or 'Z' or 'G'){ChooseSeat(key=='Q'?Delivery.Player:key=='Z'?Delivery.Crew:Delivery.Reserve);return;}
        if(key=='B'){ConfirmChassis();return;}
        if(key=='F'&&(awaitingSeat?.Unit==bench||home.HQ.Queue.Exists(t=>t.Unit==bench)))
        {RequestVehicle(bench+6);return;}
        if(key=='0'+(bench==4?6:bench+6)){RequestVehicle(bench+6);return;}
        if(home.Unit!=bench)return;
        if(key=='F')HoldVehicle();
        if(key=='R')CrewRequest();
    }
}
