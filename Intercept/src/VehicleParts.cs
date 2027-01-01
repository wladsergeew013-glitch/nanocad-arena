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
        (Titan.Rampart,_)=>286,(Titan.Colossus,_)=>219,
        (_,3)=>37,(1,0)=>16,(1,1)=>14,(2 or 4,0)=>155,(2 or 4,1)=>118,(2 or 4,2)=>198,
        _=>(unit is 2 or 4?63:unit==3?45:33)*(Main.Kind==2?1.57:Main.Kind==1?.78:1)
    });
    internal double Cycle(int unit)=>(unit,Main.Kind) switch
    {
        (Titan.Rampart,_)=>1.15,(Titan.Colossus,_)=>2.65,
        (_,3)=>2.7,(_,2)=>1.1,(1,0)=>.102,(1,1)=>.09,(2 or 4,1)=>1.28,(2 or 4,0)=>1.16,(_,1)=>.19,_=>unit is 2 or 4?.59:.31
    };
    internal bool Cannon(int unit,bool east)=>(Titan.Is(unit)||unit==2||unit==4&&east)&&Main.Kind!=3;
    internal double Reach=>36*(Main.Kind switch{1=>96,2=>102,_=>90});
    internal double ShellHull(double direct)=>direct*(Main.Kind switch{1=>.56,2=>1.35,_=>1});
    internal static double FistHull(double direct)=>direct*.77;
    internal double Velocity=>Main.Kind switch{1=>1836,2=>2520,_=>2160};
    internal double Radius(int unit)=>unit==Titan.Colossus?396:unit==Titan.Rampart?234:unit is 2 or 4?Main.Kind switch{0=>216,1=>288,2=>162,_=>0}:0;
    internal double Splash(int unit)=>unit==Titan.Colossus?225:unit==Titan.Rampart?157:Radius(unit)>0?Main.Boost*(Main.Kind switch{1=>156,2=>97,_=>129}):0;
    internal static double Pulse(Part p)=>(p.Kind switch{1=>9,2=>26,3=>18,_=>0})*p.Boost;
    internal static double Interval(Part p,int unit)=>unit==Titan.Colossus?.109:unit==Titan.Rampart?.141:p.Kind switch{1=>unit==2?.136:.42,2=>1.45,3=>.82,_=>0};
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
        if(Titan.Is(unit)&&slot!=4)return slot==0?Titan.Primary(east,lang):east?L("Термолуч","Heat ray"):L("Автопушка","Autocannon");
        if(Bastion(unit,east)&&slot is 1 or 2)return kind switch{
            0=>L("Силовая клешня","Power claw"),1=>L("Пулемёт","Heavy MG"),
            2=>L("Ударная пушка","Siege gun"),_=>L("Зенит","Zenith")};
        if(slot==0&&unit==4&&east&&kind==1)return L("Осколочный","Fragmentation");
        if(unit==3&&slot is 1 or 2 or 3&&kind!=0)return kind switch
        {1=>L("Пулемёт","Machine gun"),2=>L("Импульс","Pulse gun"),_=>L("Луч ПВО","AA beam")};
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
    internal static int[] Sockets(int unit,bool east)=>Titan.Is(unit)?Array.Empty<int>():Bastion(unit,east)?ArmSockets:Slots[unit];
    internal static int Count(int slot)=>slot==4?3:4;
    // The basic main weapon and the walker's fist are real weapons.
    // Unused turrets and an empty armor slot have nothing to improve.
    internal static int Grade(int slot,int kind,int unit,bool east,int mask)=>
        slot==0||kind!=0||Bastion(unit,east)&&slot is 1 or 2?Tech.ModuleGrade(mask,slot==4):1;
    internal Rig WithTech(int unit,bool east,int mask)
    {
        var rig=this;
        foreach(int slot in Sockets(unit,east))
        {
            Part part=At(slot);
            int grade=Grade(slot,part.Kind,unit,east,mask);
            if(part.Grade!=grade)rig=rig.With(slot,part with{Level=grade});
        }
        return rig;
    }
    internal static string Roman(int grade)=>grade switch{3=>"III",2=>"II",_=>"I"};
}
public readonly record struct ServoPose(double Yaw,double Pitch,double Pulse)
{
    public double Slam {get;init;}=default;
    public double Seize {get;init;}=default;
    public int Bore {get;init;}=default;
}
public readonly record struct Pods(ServoPose Left,ServoPose Right,ServoPose Crown)
{
    internal ServoPose At(int slot)=>slot==1?Left:slot==2?Right:Crown;
}
internal sealed record WorkshopView(int Unit,int Slot,int Choice,double Angle,Rig Current,Part Preview,int Fee,int[] Prices,int[] Grades,bool Upgrade,bool Locked,VehicleOffer Offer)
{
    internal bool LocalSaveFailed {get;init;}
    internal bool Expanded {get;init;}
    internal double Tilt {get;init;}
    internal double Zoom {get;init;}=1;
    internal Rig Shown {get;init;}
    internal int Changed {get;init;}
    internal bool Dirty(int slot)=>(Changed&(1<<slot))!=0;
}
public sealed partial record CombatSnapshot { internal WorkshopView? Workshop {get;init;} }
public sealed partial class Combat
{
    private sealed class Equipment
    {
        public Rig Spec;
        public bool Configured,Customized;
    }
    private int bench,fixture,choice;
    private double angle,workshopTilt,workshopZoom=1;
    private bool rotatingRig,expandedRig;
    private V rigTravel;
    private int rigClick;
    private readonly int[] fittings={-1,-1,-1,-1,-1};
    private Base? workshopVehicle;
    private int workshopSerial;
    private Base? EditedVehicle(int unit)
    {
        if(unit==0)return null;
        if(bench!=unit)return Chassis(home,unit);
        var v=workshopVehicle;
        return v!=null&&v.HQ==home.HQ&&v.Unit==unit&&v.Serial==workshopSerial?v:null;
    }
    private void ViewVehicle(int unit,Base? selected=null,bool fresh=false)
    {
        if(unit is <1 or >4)return;
        workshopVehicle=fresh?null:selected??Chassis(home,unit);
        workshopSerial=workshopVehicle?.Serial??0;
        if(!Driving&&workshopVehicle!=null)home=workshopVehicle;
        bool ownTicket=!fresh&&home.HQ.Queue.Exists(t=>t.Unit==unit&&t.Seat==Delivery.Player);
        workshopSeat=Driving||SeatPending&&!ownTicket?Delivery.Crew:Delivery.Player;
        bench=unit;ResetRigView();expandedRig=false;noticeUntil=0;
        Array.Fill(fittings,-1);
        fixture=Rig.Sockets(unit,Side<0)[0];
        choice=CurrentRig(bench).At(fixture).Kind;Cue(Sound.Order);
    }
    private Rig CurrentRig(int unit)=>(EditedVehicle(unit)?.GearSet??home.HQ.Equipment[unit].Spec)
        .WithTech(unit,Side<0,home.Mask);
    private void ResetRigView()
    {
        angle=workshopTilt=0;workshopZoom=1;rotatingRig=false;
    }

    private void ViewSocket(int slot)
    {
        if(!Rig.Sockets(bench,Side<0).Contains(slot))return;
        if(fixture!=slot)
        {
            // Different mounts can be tried together. The selected choice is
            // live, the rest of the draft is independent of the installed rig.
            var current=CurrentRig(bench);
            fittings[fixture]=choice==current.At(fixture).Kind?-1:choice;
            fixture=slot;
            choice=fittings[slot]<0?current.At(slot).Kind:fittings[slot];
        }
        noticeUntil=0;
    }
    private void ClearFittings()
    {
        Array.Fill(fittings,-1);
        choice=CurrentRig(bench).At(fixture).Kind;
        noticeUntil=0;
    }
    private WorkshopView? WorkshopState()
    {
        if(!MapOpen||!garageOpen||fundOpen||bench==0)return null;
        var current=CurrentRig(bench);
        int[] grades=new int[Rig.Count(fixture)];
        for(int i=0;i<grades.Length;i++)grades[i]=Rig.Grade(fixture,i,bench,Side<0,home.Mask);
        var shown=current;
        int changed=0;
        foreach(int slot in Rig.Sockets(bench,Side<0))
        {
            int kind=fixture==slot?choice:fittings[slot];
            if(kind<0||kind==current.At(slot).Kind)continue;
            changed|=1<<slot;
            shown=shown.With(slot,new(kind,Rig.Grade(slot,kind,bench,Side<0,home.Mask)));
        }
        return new(bench,fixture,choice,angle,current,shown.At(fixture),0,new int[grades.Length],grades,false,changed==0,WorkshopOffer())
            {Expanded=expandedRig,Tilt=workshopTilt,Zoom=workshopZoom,Shown=shown,Changed=changed,LocalSaveFailed=garageSaveFailed};
    }

    private void SaveEquipment(int model,Rig rig)
    {
        var gear=home.HQ.Equipment[model];
        gear.Configured=gear.Customized=true;
        gear.Spec=rig;
        RememberVehicle(model,rig);
        if(bench==model)ClearFittings();
    }
    private void ConfirmEquipment()
    {
        if(WorkshopState() is not {} w||w.Locked)return;
        // Only this serial is refitted. A gun in another socket keeps its
        // target and cooldown, and a previous production ticket stays sealed.
        if(EditedVehicle(bench) is {} v)
        {
            v.GearSet=w.Shown;
            if(w.Dirty(0))
            {
                v.Lock=0;v.Seeker=null;
                v.NextAttack=Math.Max(v.NextAttack,Time+.6);
            }
            for(int s=1;s<=3;s++)if(w.Dirty(s))
            {
                if(v.Selected==s&&v.GearSet.At(s).Kind==0&&!Rig.Bastion(bench,Side<0))v.Selected=0;
                v.Servos[s-1].Reset(Time+.6);
            }
        }
        SaveEquipment(bench,w.Shown);
        Cue(Sound.Order);
        string name=ChassisName(bench,Side<0,Language);
        Show(name+"   /   Комплект установлен",name+"   /   Loadout fitted");
    }
    private VehicleOffer WorkshopOffer()
    {
        string L(string ru,string en)=>Language.Pick(ru,en);
        VehicleOffer Block(string message)=>new(WorkshopAction.Blocked,message);
        var vehicle=EditedVehicle(bench);
        if(awaitingSeat!=null&&vehicle==awaitingSeat)
        {
            string wait=BoardingBusy?L("Место за вами. Завершите текущее действие","Seat reserved. Finish your current action"):
                L("Ваше место   /   Посадка через ","Your seat   /   Boarding in ")+BoardingWait(awaitingSeat)+L(" с"," s");
            return new(WorkshopAction.Pending,wait);
        }
        var queue=home.HQ.Queue;
        int index=queue.FindIndex(t=>t.Unit==bench&&t.Seat==Delivery.Player);
        if(index>=0&&vehicle==null&&workshopSeat==Delivery.Player)
        {
            string hold=QueueReason(bench,index);
            return new(WorkshopAction.Pending,L("Очередь №","Queue #")+(index+1)+"   /   "+Recipient(queue[index].Seat,Language),hold);
        }
        bool personal=vehicle!=null||workshopSeat==Delivery.Player;
        if(personal&&Driving)return Block(L("Сначала выйдите из кабины","Leave your current vehicle first"));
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
        if(!CanExchange&&workshopSeat==Delivery.Player)return L("Для выпуска выйдите из кабины","Leave your current vehicle first");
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
                // Use the entire preview for this order, even before Enter.
                RequestVehicle(bench+6,WorkshopState()!.Shown);
                break;
            case WorkshopAction.Claim:
                ConfirmEquipment();
                var v=EditedVehicle(bench)!;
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
        rotatingRig=false;
        if(key==WorkshopScreen.Revert){ClearFittings();Cue(Sound.Panel);return;}
        if(key=='X'){expandedRig=!expandedRig;Cue(Sound.Panel);return;}
        if(key is 8 or WorkshopScreen.ResetCamera){ResetRigView();return;}
        if(key is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
        {
            bool add=key==KeyActions.PreviousWeapon;
            if(WorkshopScreen.InModel(pointer,expandedRig))
            {
                workshopZoom=Math.Clamp(workshopZoom+(add?.10:-.10),.69,1.59);
                return;
            }
            if(pointer.X<145||pointer.Y>250||pointer.Y< -88)return;
            key=add?38:40;
        }
        if(key is 27 or 'V' or '0'){bench=0;noticeUntil=0;return;}
        if(key=='C'){CloseMenu();return;}
        if(key is 'U' or 'O'){SelectFactory(key=='U'?0:1);return;}
        if(key=='N')
        {
            ViewVehicle(bench,fresh:true);
            return;
        }
        if(key=='I')
        {
            var current=EditedVehicle(bench);
            var fleet=home.Vehicles;
            int first=current?.VehicleId??0;
            for(int j=0;j<fleet.Count;j++)
            {
                var v=fleet[(first+j)%fleet.Count];
                if(v.Unit==bench){ViewVehicle(bench,v);return;}
            }
            return;
        }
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
        {CancelVehicleOrder(bench);return;}
        if(key=='0'+(bench==4?6:bench+6)){RequestVehicle(bench+6,WorkshopState()!.Shown);return;}
        if(EditedVehicle(bench)!=home)return;
        if(key=='F')HoldVehicle();
        if(key=='R')CrewRequest();
    }
}
