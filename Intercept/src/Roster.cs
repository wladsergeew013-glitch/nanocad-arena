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
        vehicle.Driver=null;pilot.Pilot=false;pilot.DecideAt=0;pilot.Path.Clear();
        if(wreck)
        {
            pilot.Health=0;pilot.Deaths++;pilot.DeadAt=Time;pilot.Fragment=true;pilot.DroppedPackage=-1;
            return;
        }
        pilot.Eye=FreeExit(vehicle.Position)??pilot.Home;
        pilot.NextShot=Time+.5;Materialize(pilot.Eye,pilot.IsCt,false);
    }
    private void ToggleDriver(Bot bot)
    {
        if(home.Driver==bot){LeaveVehicle(home,false);Cue(Sound.Order);return;}
        if(!bot.Alive||bot.Id==builder||bot==seat||home.Unit==0||home.AirUntil>Time)
        {Show("Нужны свободный боец и техника","Need available unit and vehicle");return;}
        LeaveVehicle(home,false);
        bot.Pilot=true;bot.Eye=home.Position;home.Driver=bot;
        bot.Path.Clear();bot.TargetId=0;bot.Goal=home.Route.LastOrDefault();
        Cue(Sound.Warp);Show("Пилот назначен    /    +12% скорости","Pilot assigned    /    +12% speed");
    }
    private void DriveOrder(Bot driver,V? goal)
    {
        V target=goal??Strongholds.Approach(Side>0);
        var path=scene.Navigation.Path(home.Position,target);
        if(path.Count==0)return;
        home.Route=path;home.Waypoint=0;driver.Goal=target;
    }
}
