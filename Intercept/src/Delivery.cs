namespace CadDustLab;

internal enum Delivery { Crew, Player, Reserve }
internal enum WorkshopAction { Build, Queue, Claim, Pending, Blocked }
internal readonly record struct VehicleOffer(WorkshopAction Action,string Detail,string QueueHint="");
internal readonly record struct Ticket(int Unit,Delivery Seat);
internal sealed record GaragePlan(Ticket[] Queue,Delivery Next,bool Pilots,bool Engineers,int Seat,int Wait,string[] Status,Rig[] Models);
public sealed partial record CombatSnapshot { internal GaragePlan? Plan {get;init;} internal int BoardingUnit {get;init;} }

public sealed partial class Combat
{
    private Delivery nextSeat,workshopSeat;
    // Number keys in the hangar keep their own recipient. Each workshop
    // starts with an explicit personal order, independent of automatic crews.
    private Delivery RecipientChoice=>garageOpen&&bench>0?workshopSeat:nextSeat;
    private Base? awaitingSeat;
    private void ResetDelivery()
    {
        if(awaitingSeat is {} v)v.ReservedUntil=0;
        awaitingSeat=null;nextSeat=Delivery.Crew;
    }
    private void ChooseSeat(Delivery choice)
    {
        if(garageOpen&&bench>0)workshopSeat=choice;else nextSeat=choice;
        noticeUntil=0;Cue(Sound.Order);
    }
    private void QueueVehicle(int unit,Delivery recipient)
    {
        var queue=home.HQ.Queue;
        queue.Add(new(unit,recipient));
        planAt=Time;
        JournalEvent("Завод · Заказ "+queue.Count+" · "+ChassisName(unit,Side<0,Language)+" · "+Recipient(recipient,Language));
        Show("Заказ №"+queue.Count+"    /    "+Recipient(recipient,UiLanguage.Russian)+"    /    Отмена в мастерской",
            "Queued #"+queue.Count+"    /    "+Recipient(recipient,UiLanguage.English)+"    /    Cancel in workshop");
    }
    private string Recipient(Delivery mode,UiLanguage language)=>Recipient(mode,language,Equipped(home));
    internal static string Recipient(Delivery mode,UiLanguage language,bool auto)=>mode switch{
        Delivery.Crew=>auto?language.Pick("Автопилот","Autopilot"):language.Pick("Бот","Bot"),Delivery.Player=>language.Pick("Вы","You"),_=>language.Pick("Резерв","Hold")};
    private bool SeatPending=>awaitingSeat!=null||home.HQ.Queue.Exists(q=>q.Seat==Delivery.Player);
    private bool BoardingBusy=>Driving||landingPlayer||chair!=null||projecting||singleReady||Infiltrator;
    private int BoardingWait(Base v)=>(int)Math.Ceiling(Math.Max(0,Math.Max(Dead?deadAt+playerWave:freezeEnds,v.AirUntil)-Time));
    private string DeliveryStatus()
    {
        if(Demolition||garageOpen||treeOpen||direct||fundOpen||buildMode!=0)return "";
        if(awaitingSeat is {} v)
        {
            string label=ChassisName(v.Unit,Side<0,Language);
            return label+"   /   "+(BoardingBusy?Language.Pick("Место за вами   M • V","Seat reserved   M • V"):
                Language.Pick("Посадка через ","Boarding in ")+BoardingWait(v)+Language.Pick(" с"," s"));
        }
        var queue=home.HQ.Queue;
        if(queue.Count==0)return "";
        int index=queue.FindIndex(t=>t.Seat==Delivery.Player);
        return index<0?"":ChassisName(queue[index].Unit,Side<0,Language)+Language.Pick("   /   Ваш заказ №","   /   Your order #")+(index+1)+"   /   M • V";
    }
    private void CompleteOrder(Base vehicle,Delivery mode)
    {
        vehicle.CallCrew=mode==Delivery.Crew;
        if(mode==Delivery.Reserve)vehicle.ReservedUntil=Math.Max(Math.Max(Time,freezeEnds),vehicle.AirUntil)+30;
        if(mode==Delivery.Player)awaitingSeat=vehicle;
        JournalEvent("Завод · Готово · "+ChassisName(vehicle.Unit,Side<0,Language)+" · "+Recipient(mode,Language));
    }
    private void CancelSeat(bool lost=false)
    {
        if(awaitingSeat==null)return;
        var name=ChassisName(awaitingSeat.Unit,Side<0,Language);
        awaitingSeat.ReservedUntil=0;
        awaitingSeat=null;
        JournalEvent("Завод · "+name+(lost?" · Потеря машины":" · Место освобождено"));
        if(lost)Show("Машина потеряна   /   "+name+"   /   Посадка отменена",name+" destroyed. Boarding cancelled");
        else Show("Посадка отменена. Машина осталась на поле","Boarding cancelled. Vehicle remains deployed");
    }
    private void BoardDelivery(Player player)
    {
        if(awaitingSeat is not {} v)return;
        if(!Allied(v)||v.Unit==0||MatchComplete){CancelSeat();return;}
        // Delivery reservations are not the timed, unassigned fleet holds.
        // Delay transfer while the player is busy or waiting for the next wave.
        if(BoardingBusy||v.AirUntil>0||BoardingWait(v)>0)return;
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
            else if(v.Autonomous)labels[v.Unit]=v.Returning?L("ОТОЗВАНА","RECALLED"):L("АВТОПИЛОТ","AUTOPILOT");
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
                labels[v.Unit]=Equipped(v)?L("ОЖИДАНИЕ","ON HOLD"):!CanSendCrew(v)?L("ВРУЧНУЮ","MANUAL"):
                    Bots.Count(x=>!x.Enemy&&x.Alive&&x!=seat&&!EnRoute(x))<2?L("МАЛО БОЙЦОВ","LOW STAFF"):
                    AvailableCrew(v,true)==null?L("ВСЕ ЗАНЯТЫ","CREW BUSY"):
                    v.ReassignAt>Time?L("ЖДЁТ ПИЛОТА","AWAITING CREW"):L("ПОДБОР","DISPATCH");
            }
        }
        int wait=awaitingSeat==null?0:BoardingWait(awaitingSeat);
        return new(home.HQ.Queue.ToArray(),RecipientChoice,home.HQ.AutoCrew,home.HQ.Engineers,awaitingSeat?.Unit??0,wait,labels,home.HQ.Equipment.Select(e=>e.Spec).ToArray());
    }
}
