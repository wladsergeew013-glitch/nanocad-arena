namespace CadDustLab;
public sealed partial class Combat
{
    // Personnel receive their own pay. Neither supplies nor promotions debit a team account.
    private void PayBot(Bot bot,int credits)
    {
        if(Demolition||bot==seat||bot.Taken)return;
        bot.Wallet=Math.Min(5000,bot.Wallet+credits);
        int price=350+275*bot.Rank;
        if(bot.Rank>=3||bot.Wallet<price)return;
        bot.Wallet-=price;bot.Rank++;
        if(bot.Alive){bot.WeaponId=KitFor(bot,BaseFor(bot.IsCt).Mask);Restock(bot);}
    }
    private void Recruit(bool local)
    {
        // Keep solo practice and the explicit ceiling intact. Never rebalance a live match.
        if(Demolition||BotCount<3||Bots.Count>=MaxBots)return;
        bool east=local?Side<0:Side>0;
        var spawns=east?scene.CounterSpawns:scene.TerroristSpawns;
        int n=Bots.Count(x=>x.IsCt==east);
        if(n>=spawns.Length-(local?1:0))return;
        if(local&&n>=4)n++;
        var bot=new Bot{Id=Bots.Count+1,IsCt=east,Enemy=!local,Home=scene.GroundNear(spawns[n]),Heading=east?-Math.PI/2:Math.PI/2};
        Bots.Add(bot);ReturnBot(bot,bot.Home,false);
        bot.NextShot=Math.Max(bot.NextShot,freezeEnds+.5);
    }
    private void Template(Bot bot)
    {
        bot.Template=(bot.Template+1)%4;
        if(bot.Alive)
        {
            string model=KitFor(bot,home.Mask);
            if(model!=bot.WeaponId)
            {
                double fill=(double)bot.Magazine/Math.Max(1,Kits[bot.WeaponId].Magazine);
                int stock=bot.ReserveAmmo;
                bot.WeaponId=model;Restock(bot);bot.Magazine=(int)Math.Ceiling(bot.Magazine*fill);
                bot.ReserveAmmo=Math.Min(stock,bot.ReserveAmmo);
            }
        }
        Cue(Sound.Order);
    }
    private void LeaveVehicle(Base vehicle,bool wreck)
    {
        if(vehicle.Driver is not {} pilot)return;
        var exit=wreck?null:ExitPoint(vehicle.Position,vehicle.Course);
        if(!wreck&&exit==null){Show("Нет свободного выхода","No clear exit");return;}
        vehicle.Driver=null;pilot.Pilot=false;pilot.DecideAt=0;pilot.Path.Clear();
        if(wreck)
        {
            pilot.Health=0;pilot.Deaths++;pilot.DeadAt=Time;pilot.Fragment=true;pilot.End=EndEffect.Burst;pilot.DroppedPackage=-1;
            return;
        }
        pilot.Eye=exit!.Value;
        pilot.NextShot=Time+.5;pilot.Speed=0;
        if(pilot.Template>0)pilot.WeaponId=KitFor(pilot,home.Mask);
        waitUntil=Time+2;
    }
    private void CancelPickup()
    {
        if(approaching!=null)
        {
            approaching.DecideAt=0;approaching.Path.Clear();approaching.Waypoint=0;
            approaching=null;
        }
        boardingLimit=0;
    }
    private void ToggleDriver(Bot bot)
    {
        if(approaching==bot){CancelPickup();Cue(Sound.Order);return;}
        if(home.Driver==bot){LeaveVehicle(home,false);Cue(Sound.Order);return;}
        if(Driving||home.Driver!=null||approaching!=null)
        {Show("Место пилота занято","Driver seat occupied");return;}
        if(!bot.Alive||bot.Id==builder||bot==seat||home.Unit==0||home.AirUntil>Time)
        {Show("Нужны свободный боец и техника","Need available unit and vehicle");return;}
        bot.Goal=home.Position;bot.Avoid.Clear();Plan(bot);
        if(bot.Path.Count==0){bot.DecideAt=0;Show("Нет пути до машины","No route to vehicle");return;}
        waitUntil=0;approaching=bot;
        boardingLimit=Math.Max(freezeEnds,Time)+42;
        bot.TargetId=0;bot.StuckTime=0;
        Cue(Sound.Order);Show("Боец идёт к машине    V  Отмена","Approaching vehicle    V  Cancel");
    }
    private void BoardingTick(double dt)
    {
        if(approaching is not {} bot)return;
        if(!bot.Alive||bot==seat||bot.Id==builder||Time>=boardingLimit||home.Unit==0)
        {CancelPickup();Show("Посадка отменена","Boarding cancelled");return;}
        if((home.Position-bot.Eye).Length<=76&&scene.Trace(bot.Eye,home.Position)>.999)
        {
            CancelPickup();
            bot.Pilot=true;bot.Eye=home.Position;bot.Speed=0;home.Driver=bot;
            bot.Goal=home.Route.LastOrDefault();
            if((bot.Priority??rally) is {} goal)DriveOrder(bot,goal);
            Cue(Sound.Shift);Show("Пилот в машине    +12% скорости","Pilot aboard    +12% speed");
            return;
        }
        // Follow the same portals as infantry. An unreachable driver remains on foot.
        if(bot.StuckTime>.45)
        {
            if(bot.Waypoint<bot.Path.Count)bot.Avoid.Add(scene.Navigation.Nearest(bot.Path[bot.Waypoint]).Id);
            Plan(bot);bot.StuckTime=0;
        }
        while(bot.Waypoint<bot.Path.Count&&(bot.Path[bot.Waypoint]-bot.Eye).Length<10)bot.Waypoint++;
        // The pedestrian nav mesh ends at the gate. Continue down the visible
        // access lane under normal hull collision, including the last few metres.
        bool lane=(home.Position-bot.Eye).Length<220&&scene.Trace(bot.Eye,home.Position)>.999;
        if(!lane&&bot.Waypoint>=bot.Path.Count)
        {CancelPickup();Show("Путь к машине закрыт","Vehicle unreachable");return;}
        V d=(lane?home.Position:bot.Path[bot.Waypoint])-bot.Eye;
        var flat=new V(d.X,d.Y,0);
        bot.Heading=Math.Atan2(d.X,d.Y);
        var step=flat.Unit*Math.Min(flat.Length,dt*215);
        int pieces=Math.Max(1,(int)Math.Ceiling(step.Length/4));
        V start=bot.Eye;
        for(int i=0;i<pieces;i++)
        {
            var delta=step*(1.0/pieces);
            if(!scene.TryWalk(bot.Eye,delta,out var p,48)&&
               !scene.TryWalk(bot.Eye,new V(delta.X,0,0),out p,48)&&
               !scene.TryWalk(bot.Eye,new V(0,delta.Y,0),out p,48))break;
            bot.Eye=p;
        }
        double moved=(bot.Eye-start).Length;
        bot.WalkPhase+=moved/100;bot.Travel+=moved;bot.Speed=moved/dt;
        bot.StuckTime=moved<dt*35?bot.StuckTime+dt:0;
    }
    private void DriveOrder(Bot driver,V? goal)
    {
        V target=goal??Strongholds.Approach(Side>0);
        var path=scene.Navigation.Path(home.Position,target);
        if(path.Count==0)return;
        home.Route=path;home.Waypoint=0;driver.Goal=target;
    }
}
