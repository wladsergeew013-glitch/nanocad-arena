namespace CadDustLab;

internal enum Citation { None,Kill,Double,Triple,Streak,Vehicle,Superheavy }
internal readonly record struct Commendation(Citation Kind,double At,int Points,int Bonus,int Count,int Target);
internal readonly record struct OrderPass(int Model,int Balance,bool Active,string Denied,string Funds,Rig Layout)
{
    internal static int Price(int model)=>model switch{1=>300,2=>600,3=>900,4=>800,Titan.Rampart or Titan.Colossus=>1800,_=>int.MaxValue};
    internal static int Index(int i,bool east)=>i==4?Titan.Model(east):Hangar.Model(i,east);
}
public sealed partial record CombatSnapshot
{
    internal OrderPass FactoryPass {get;init;}
    internal Commendation Badge {get;init;}
}
public sealed partial class Combat
{
    // Match-local currency. It has no conversion to or from the HQ budget.
    private int vouchers,specialOrder,chain;
    private double lastDirect=-100;
    private Commendation medal;
    private void ResetMerit()
    {
        vouchers=specialOrder=0;EndChain();
    }
    private void EndChain(){medal=default;chain=0;lastDirect=-100;}
    private void Decorate(int vehicle=0)
    {
        if(!Progression||IsGuest||MatchComplete)return;
        int points=100,bonus=0;
        Citation type=Citation.Kill;
        if(vehicle!=0)
        {
            bool super=Titan.Is(vehicle);
            type=super?Citation.Superheavy:Citation.Vehicle;
            points=super?450:200;bonus=super?100:45;
        }
        else if(!Dead&&!resolvingStrike)
        {
            chain=Time-lastDirect<=3.75?chain+1:1;
            lastDirect=Time;
            if(run>0&&run%5==0){type=Citation.Streak;points+=100;bonus=30;}
            else if(chain>=3){type=Citation.Triple;points+=50;bonus=15;}
            else if(chain==2){type=Citation.Double;points+=25;bonus=10;}
        }
        // Indirect kills still credit the player's own score and base pay,
        // never the chains that award fresh air strikes.
        if(bonus>0)Train(bonus);
        vouchers+=points;
        bool merge=medal.Kind!=Citation.None&&Time-medal.At<.65;
        if(merge&&medal.Kind>type){type=medal.Kind;vehicle=medal.Target;}
        medal=new(type,Time,points+(merge?medal.Points:0),bonus+(merge?medal.Bonus:0),run,vehicle);
        JournalEvent($"Личный заказ · +{points} ОЗ · {vouchers} ОЗ · +{bonus} XP · серия {run}");
    }
    private bool SpecialPanel=>garageOpen&&bench==0&&specialOrder!=0;
    private string PassProblem(int unit,bool personal)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        if(!Progression||IsGuest||MatchComplete)return L("Заказ недоступен","Order unavailable");
        if(unit is <1 or >4&&unit!=Titan.Model(Side<0))return L("Нет такого шасси","Unknown chassis");
        if(Titan.Is(unit)&&home.Vehicles.Any(v=>v.Unit==unit))return L("Сверхтяжёлая машина уже в строю","Superheavy already deployed");
        if(FactoryBlock(home,unit,Language) is {Length:>0} block)return block;
        if(home.Research<MinimumTech(unit))return L("Исследуйте шасси, ур. ","Research chassis level ")+MinimumTech(unit);
        if(home.Generator==0)return L("Нужен работающий генератор","Generator required");
        if(SeatPending)return L("Вы уже ждёте посадки","Seat already booked");
        if(Infiltrator)return L("Для посадки смените корпус","Change body to pilot");
        if(Driving)return L("Сначала выйдите из кабины","Leave your current vehicle first");
        if(personal)
        {
            int need=OrderPass.Price(unit)-vouchers;
            if(need>0)return L("Нужно ещё ","Need ")+need+L(" ОЗ"," more OP");
        }
        else
        {
            if(!Titan.Is(unit))return L("Через обычный ангар","Use the regular hangar");
            if(home.Order!=0)return L("Завод выполняет очередь штаба","Factory queue in progress");
            if(!AffordableChassis(6+unit))return L("Мало свободных ресурсов","Insufficient free resources");
        }
        return "";
    }
    private OrderPass FactoryTicket()
    {
        int unit=specialOrder;
        if(!SpecialPanel)return new(0,vouchers,false,"","",default);
        var fit=Titan.Is(unit)?Titan.Outfitting:home.HQ.Equipment[unit].Spec.WithTech(unit,Side<0,home.Mask);
        return new(unit,vouchers,true,PassProblem(unit,true),PassProblem(unit,false),fit);
    }
    private void SpecialKey(int key)
    {
        if(key is 'V' or 27 or 'L' or '0' or 8){specialOrder=0;noticeUntil=0;Cue(Sound.Panel);return;}
        if(key is >= '1' and <= '5')
        {
            specialOrder=OrderPass.Index(key-'1',Side<0);noticeUntil=0;Cue(Sound.Panel);return;
        }
        int unit=specialOrder;
        bool personal=key==13;
        if(!personal&&(key!='B'||!Titan.Is(unit)))return;
        void Reject(string text){Show(text,text);Cue(Sound.Locked);}
        if(PassProblem(unit,personal) is {Length:>0} why){Reject(why);return;}
        bool east=Side<0;
        if(!FindPad(unit,east,out V park))
        {Reject(Language.Pick("Нет места для выезда","No room at the exit"));return;}
        if(!personal&&!Pay(home,Purchase.Vehicle,Prices[6+unit],Energy[6+unit],item:unit))return;
        var hull=RollOut(home,unit,east,park,false,null,true,false);
        CompleteOrder(hull,Delivery.Player);
        if(personal)
        {
            vouchers-=OrderPass.Price(unit);
            JournalEvent($"Личный заказ · {ChassisName(unit,east,Language)} · −{OrderPass.Price(unit)} ОЗ · остаток {vouchers}");
        }
        CloseMenu();Cue(Sound.Buy);
        string name=ChassisName(unit,east,Language);
        Show(name+(personal?"   /   личный заказ":"   /   завод"),name+(personal?"   /   personal order":"   /   factory"));
    }
}
