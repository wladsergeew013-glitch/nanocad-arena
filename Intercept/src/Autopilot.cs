namespace CadDustLab;
public sealed partial class Combat
{
    // Autonomy belongs to the chassis, never to a hidden infantry slot.
    private bool Equipped(Base v)=>Progression&&Tech.Uncrewed(Allied(v)?Side<0:Side>0,v.Mask);
    private void AutomaticCrewTick(Base v)
    {
        if(v.Pickup!=null){CancelPickup(v);v.ReassignAt=Time;}
        if(v.Unit==0||v.AirUntil>0||v==home&&Driving||v==awaitingSeat||v.ReservedUntil>Time)
        {v.Autonomous=false;return;}
        if(v.Driver is {} pilot)
        {
            // Fly a manned aircraft back to a real landing before disembarking.
            // A blocked door or a missed landing must never kill or duplicate a pilot.
            if(v.Unit==3)
            {
                if(!v.Returning){ReturnToFactory(v);return;}
                if(!AtStop(v)||v.Position.Z>65)return;
            }
            if(Time<v.CrewCheck)return;
            v.CrewCheck=Time+.5;
            LeaveVehicle(v,false,automatic:true);
            if(v.Driver!=null)return;
            v.ReservedUntil=0;v.ReassignAt=Time;
            JournalEvent("Автопилот · Пилот #"+pilot.Id+" вернулся в отряд");
        }
        // Keep the factory hand-over interval for an unclaimed chassis. The
        // player has the same chance to reserve either faction's starter.
        if(!v.Autonomous&&!v.Returning&&!v.CallCrew&&Time<v.ReassignAt)return;
        bool run=!Allied(v)||v.HQ.AutoCrew||v.CallCrew||v.Returning;
        if(!run){v.Autonomous=false;return;}
        if(v.Autonomous)return;
        v.Autonomous=true;
        if(!v.Returning)v.SetTrip(Strongholds.Approach(Allied(v)?Side>0:Side<0));
    }
    private void ReturnToFactory(Base v)
    {
        bool east=Allied(v)?Side<0:Side>0;
        var point=v.Launch;
        if((Across(point,Strongholds.Bay(east))>730||!ParkingClear(v.Unit,point,v))&&
            FindPad(v.Unit,east,out var pad,v))point=pad;
        v.Launch=point;
        v.Returning=true;
        v.SetTrip(point);
    }
    private void RecallMachine()
    {
        if(Driving||home.Unit==0||home.AirUntil>Time||home.Driver!=null)
        {Show("Дождитесь свободной машины","Wait for a free vehicle");return;}
        if(awaitingSeat==home)
        {Show("Место уже за вами","Already reserved for you");return;}
        bool release=home.Returning;
        home.ReservedUntil=0;
        if(release)
        {
            home.CallCrew=true;home.Returning=false;
            home.SetTrip(rally??Strongholds.Approach(Side>0));
        }
        else ReturnToFactory(home);
        Cue(Sound.Order);
        JournalEvent("Автопилот · "+ChassisName(home.Unit,Side<0,Language)+(release?" · В бой":" · На завод"));
        if(release)Show("Автопилот вернулся в бой","Autopilot back in action");
        else Show("Возврат на завод   /   R   Вернуть в бой","Returning to factory   /   R   Resume combat");
    }
}
