namespace CadDustLab;

internal enum Delivery { Crew, Player, Reserve }
internal readonly record struct Ticket(int Unit,Delivery Seat);
internal sealed record GaragePlan(Ticket[] Queue,Delivery Next,bool Pilots,bool Engineers,int Seat,int Wait,string[] Status,Rig[] Models);
public sealed partial record CombatSnapshot { internal GaragePlan? Plan {get;init;} }

public sealed partial class Combat
{
    private Delivery nextSeat;
    private Base? awaitingSeat;
    private void ResetDelivery()
    {
        if(awaitingSeat is {} v)v.ReservedUntil=0;
        awaitingSeat=null;nextSeat=Delivery.Crew;
    }
    private void ChooseSeat(Delivery choice)
    {
        nextSeat=choice;noticeUntil=0;Cue(Sound.Order);
    }
    private void QueueVehicle(int unit)
    {
        var queue=home.HQ.Queue;
        queue.Add(new(unit,nextSeat));
        planAt=Time;
        JournalEvent("Завод · Заказ "+queue.Count+" · "+ChassisName(unit,Side<0,Language)+" · "+Recipient(nextSeat,Language));
        Show("Заказ №"+queue.Count+"   /   "+Recipient(nextSeat,UiLanguage.Russian)+"   /   Повторное нажатие отменит заказ",
            "Queued #"+queue.Count+"   /   "+Recipient(nextSeat,UiLanguage.English)+"   /   Press again to cancel");
    }
    internal static string Recipient(Delivery mode,UiLanguage language)=>mode switch{
        Delivery.Crew=>language.Pick("Бот","Bot"),Delivery.Player=>language.Pick("Вы","You"),_=>language.Pick("Резерв","Hold")};
    private bool SeatPending=>awaitingSeat!=null||home.HQ.Queue.Any(q=>q.Seat==Delivery.Player);
    private void CompleteOrder(Base vehicle,Delivery mode)
    {
        vehicle.CallCrew=mode==Delivery.Crew;
        if(mode!=Delivery.Crew)vehicle.ReservedUntil=Math.Max(Math.Max(Time,freezeEnds),vehicle.AirUntil)+30;
        if(mode==Delivery.Player)
        {
            awaitingSeat=vehicle;
            if(Dead)vehicle.ReservedUntil=Math.Max(vehicle.ReservedUntil,deadAt+playerWave+2);
        }
        JournalEvent("Завод · Готово · "+ChassisName(vehicle.Unit,Side<0,Language)+" · "+Recipient(mode,Language));
    }
    private void CancelSeat()
    {
        if(awaitingSeat==null)return;
        awaitingSeat.ReservedUntil=0;
        awaitingSeat=null;
        Show("Посадка отменена","Boarding cancelled");
    }
    private void BoardDelivery(Player player)
    {
        if(awaitingSeat is not {} v)return;
        if(!Allied(v)||v.Unit==0||v.Driver!=null||v.Pickup!=null||Driving||landingPlayer||
           chair!=null||projecting||singleReady||MatchComplete||Time>=v.ReservedUntil)
        {CancelSeat();return;}
        if(v.AirUntil>0||Dead&&Time-deadAt<playerWave)return;
        // An explicit factory order is the only way to enter from a distance.
        // A living player keeps the current suit, health and inventory. A fallen
        // player must finish their own wave before the normal respawn reset.
        awaitingSeat=null;
        home=v;
        if(Dead)ReturnPlayer(player,BaseSpawn,false,inCabin:true);
        else CloseMenu();
        BeginDrive(player);
        JournalEvent("Завод · Командир в кабине · "+ChassisName(v.Unit,Side<0,Language));
    }
    private GaragePlan? DeliveryView()
    {
        if(!MapOpen||!garageOpen)return null;
        string L(string a,string b)=>Language.Pick(a,b);
        string[] labels=new string[5];
        foreach(var v in home.Vehicles)
        {
            if(v.Unit==0||v.Driver!=null||Driving&&v==home)continue;
            if(v==awaitingSeat)labels[v.Unit]=L("ВАШЕ МЕСТО","YOUR SEAT");
            else if(v.Pickup is {} bot)
            {
                V pos=bot.Eye;
                double length=0;
                if(Across(pos,v.Position)>=220)
                    for(int i=bot.Waypoint;i<bot.Path.Count;i++){length+=Across(pos,bot.Path[i]);pos=bot.Path[i];}
                int seconds=(int)Math.Ceiling(Math.Max(0,length+Across(pos,v.Position)-76)/Math.Max(1,215*BotPace(bot)));
                labels[v.Unit]="#"+bot.Id+"   ~"+Math.Max(1,seconds)+L(" С"," S");
            }
            else if(v.ReservedUntil<=Time&&v.AirUntil<=Time)
            {
                labels[v.Unit]=!CanSendCrew(v)?L("ВРУЧНУЮ","MANUAL"):
                    Bots.Count(x=>!x.Enemy&&x.Alive&&x!=seat&&!EnRoute(x))<2?L("МАЛО БОЙЦОВ","LOW STAFF"):
                    AvailableCrew(v,true)==null?L("ВСЕ ЗАНЯТЫ","CREW BUSY"):
                    v.ReassignAt>Time?L("ЖДЁТ ПИЛОТА","AWAITING CREW"):L("ПОДБОР","DISPATCH");
            }
        }
        int wait=awaitingSeat==null?0:(int)Math.Ceiling(Math.Max(0,Math.Max(Dead?deadAt+playerWave:0,awaitingSeat.AirUntil)-Time));
        return new(home.HQ.Queue.ToArray(),nextSeat,home.HQ.AutoCrew,home.HQ.Engineers,awaitingSeat?.Unit??0,wait,labels,home.HQ.Equipment.Select(e=>e.Spec).ToArray());
    }
}
