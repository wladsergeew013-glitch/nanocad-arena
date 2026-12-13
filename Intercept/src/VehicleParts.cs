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
    internal double Impact(int unit)=>Main.Kind==3?37*Main.Boost:
        (unit is 2 or 4?63:unit==3?45:33)*(Main.Kind==2?1.57:Main.Kind==1?.78:1)*Main.Boost;
    internal double Cycle(int unit)=>Main.Kind switch{3=>2.7,2=>1.1,1=>.19,_=>unit is 2 or 4?.59:.31};
    internal static double Pulse(Part p)=>(p.Kind switch{1=>9,2=>26,3=>18,_=>0})*p.Boost;
    internal static double Interval(Part p)=>p.Kind switch{1=>.42,2=>1.45,3=>.82,_=>0};
    internal static DamageType Effect(int kind)=>kind switch{1=>DamageType.Rapid,2=>DamageType.Siege,3=>DamageType.Air,_=>DamageType.Standard};
    internal static string Name(int slot,int kind,int unit,UiLanguage lang)
    {
        string L(string a,string b)=>lang.Pick(a,b);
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
internal sealed record WorkshopView(int Unit,int Slot,int Choice,double Angle,Rig Current,Part Preview,int Fee,int[] Prices,int[] Grades,bool Upgrade,bool Locked);
public sealed partial record CombatSnapshot { internal WorkshopView? Workshop {get;init;} }
public sealed partial class Combat
{
    private sealed class Equipment
    {
        public Rig Spec;
        public bool Configured;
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
        bench=unit;angle=0;
        ViewSocket(0);Cue(Sound.Order);
    }
    private Rig CurrentRig(int unit)=>Chassis(home,unit)?.GearSet??home.HQ.Equipment[unit].Spec;
    private void ViewSocket(int slot)
    {
        if(!Rig.Slots[bench].Contains(slot))return;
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
            grades[i]=source.Grade(fixture,i,home.Blueprints);
            prices[i]=grades[i]>0?0:Rig.Price(fixture,i);
        }
        var part=new Part(choice,grades[choice]);
        bool installed=current.At(fixture).Kind==choice;
        bool upgrade=installed&&Rig.Upgradable(fixture,part);
        int fee=upgrade?Rig.Upgrade(fixture,part.Grade):prices[choice];
        if(upgrade)part=part with{Level=part.Grade+1};
        return new(bench,fixture,choice,angle,current,part,fee,prices,grades,upgrade,installed&&!upgrade);
    }
    private void ConfirmEquipment()
    {
        if(WorkshopState() is not {} w||w.Locked)return;
        var gear=home.HQ.Equipment[bench];
        if(w.Fee>0&&!Pay(home,Purchase.Module,w.Fee,item:1000+bench*100+fixture*10+choice))
        {Show("Недостаточно влияния","Need more influence");return;}
        var part=w.Preview with{Level=w.Preview.Grade};
        gear.Owned[fixture,choice]=part.Grade;
        if(fixture==0){gear.Configured=true;home.Blueprints|=1<<choice;}
        gear.Spec=gear.Spec.With(fixture,part);
        if(Chassis(home,bench) is {} v)
        {
            v.GearSet=v.GearSet.With(fixture,part);
            if(fixture==0)
            {
                v.CustomModule=true;v.Lock=0;v.Seeker=null;
                v.NextAttack=Math.Max(v.NextAttack,Time+.6);
            }
            else if(fixture<4)v.Servos[fixture-1].Reset(Time+.6);
        }
        Cue(Sound.Buy);
        string name=Rig.Name(fixture,choice,bench,Language);
        Show("Установлено   /   "+name+"   "+Rig.Roman(part.Grade),"Installed   /   "+name+"   "+Rig.Roman(part.Grade));
    }
    private void WorkshopKey(int key)
    {
        if(key is 27 or 'V' or '0'){bench=0;noticeUntil=0;return;}
        if(key=='C'){CloseMenu();return;}
        if(key is >= '1' and <= '5')
        {
            int index=key-'1';var slots=Rig.Slots[bench];
            if(index<slots.Length)ViewSocket(slots[index]);return;
        }
        if(key is 37 or 39){angle=Math.IEEERemainder(angle+(key==37?-.38:.38),Math.Tau);return;}
        if(key is 38 or 40)
        {
            int count=Rig.Count(fixture);choice=(choice+count+(key==38?-1:1))%count;noticeUntil=0;return;
        }
        if(key==13){ConfirmEquipment();return;}
        if(key is 'Q' or 'Z' or 'G'){ChooseSeat(key=='Q'?Delivery.Player:key=='Z'?Delivery.Crew:Delivery.Reserve);return;}
        if(key=='B'&&Chassis(home,bench)!=null&&awaitingSeat?.Unit!=bench){bench=0;noticeUntil=0;return;}
        if(key=='B'||key=='0'+(bench==4?6:bench+6)){RequestVehicle(bench+6);return;}
        if(home.Unit!=bench)return;
        if(key=='F')HoldVehicle();
        if(key=='R')CrewRequest();
    }
}
