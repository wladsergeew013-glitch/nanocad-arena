namespace CadDustLab;
public sealed partial class Combat
{
    // Personnel receive their own pay. Neither supplies nor promotions debit a team account.
    private void PayBot(Bot bot,int credits)
    {
        if(bot==seat||bot.Taken)return;
        if(Demolition){Credit(bot,credits,"устранение");return;}
        bot.Wallet+=credits>=280?35:credits>=200?50:8;
        int price=100*(1+bot.Rank);
        if(bot.Rank>=3||bot.Wallet<price)return;
        bot.Rank++;
        if(bot.Alive)
        {
            var kit=KitFor(bot,BaseFor(bot.IsCt).Mask);
            if(Army.EquipmentCost(kit)>Army.EquipmentCost(bot.WeaponId))return;
            bot.WeaponId=kit;Restock(bot);
        }
    }
    private int Manpower(Base team)=>!Progression?0:Math.Min(BattleSize.Extra(BotCount,link!=null),
        Tech.Places(team.Mask,link!=null));
    private void ExpandForce(Base team,bool local)
    {
        if(Time<team.HQ.EnlistAt||team.HQ.Additions>=Manpower(team))return;
        if(local&&team.Order>0&&team.HQ.Training.Count==0&&ProductionReady(team,team.Order))return;
        // Failed attempts never create unpaid slots or consume an order.
        if(team.HQ.Training.Count==0&&(!team.HQ.ReplaceLosses||local&&!autoEconomy))return;
        int topic=Tech.Has(team.Mask,20)?20:Tech.Has(team.Mask,19)?19:Tech.Has(team.Mask,18)?18:3;
        if(Recruit(local,topic)==0)team.HQ.EnlistAt=Time+1;
    }
    private int Recruit(bool local,int topic)
    {
        var team=local?home:rival;
        if(Time<team.HQ.EnlistAt||team.HQ.Additions>=Manpower(team)||Bots.Count>=BattleSize.Max)return 0;
        if(local&&!autoEconomy&&team.HQ.Training.Count==0)return 0;
        bool east=local?Side<0:Side>0;
        var spawns=OpeningPositions(east,link==null);
        int n=Bots.Count(x=>x.IsCt==east);
        if(n+(local?1:0)>=BattleSize.TeamLimit)return 0;
        // The extra slots are reinforcement exits, not part of the opening formation.
        int slot=local&&n>=4?n+1:n;
        V spawn=spawns[slot%spawns.Length];
        if(slot>=spawns.Length||!scene.TryGroundAt(spawn,out spawn)||FootBlocked(spawn,spawn)||
           !Dead&&Across(lastEye,spawn)<38||Bots.Any(x=>x.Alive&&Across(x.Eye,spawn)<38))
        {
            bool found=false;
            foreach(var origin in spawns)
            {
                if(FreeExit(origin) is not {} free||Bots.Any(x=>Across(x.Home,free)<38))continue;
                spawn=free;found=true;break;
            }
            if(!found)return 0; // keep the influence and the pending order
        }
        var bot=new Bot{Id=Bots.Count+1,IsCt=east,Enemy=!local,Home=spawn,Heading=east?-Math.PI/2:Math.PI/2,
            Health=0,DeadAt=Time,WaveDelay=0,WeaponId="galil",Taken=true};
        JoinSquad(bot,false);
        // Research opens a slot. The soldier still costs influence, just
        // like a replacement. Empty positions are retried by EconomyTick.
        if(!PurchaseReplacement(bot))return 0;
        Bots.Add(bot);team.HQ.Additions++;
        team.HQ.EnlistAt=Time+(link!=null?2.5:1.55);
        bot.Taken=false;ReturnBot(bot,BarracksExit(east,bot.SquadSlot)??bot.Home,false);
        bot.NextShot=Math.Max(bot.NextShot,freezeEnds+.5);
        bot.JoinedUntil=Time+16;
        if(reviewHost!=null)recruits.Add(new[]{bot.Id,east?-1:1,topic});
        return bot.Id;
    }
    private void Template(Bot bot)
    {
        bot.Template=(bot.Template+1)%4;
        if(Progression)
        {
            Show("Шаблон следующего пополнения","Next reinforcement template");
            Cue(Sound.Order);return;
        }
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
    private void LeaveVehicle(Base vehicle,bool wreck,bool automatic=false)
    {
        if(vehicle.Driver is not {} pilot)return;
        var exit=wreck?null:ExitPoint(vehicle.Position,vehicle.Course,vehicle.Unit);
        if(!wreck&&exit==null){if(!automatic)Show("Нет свободного выхода","No clear exit");return;}
        vehicle.Returning=false;vehicle.Driver=null;pilot.Pilot=false;pilot.DecideAt=0;pilot.Path.Clear();
        if(wreck)
        {
            pilot.Loss=LossKind.Cabin;LogLoss(pilot.Id,pilot.IsCt,pilot.Loss);ReleaseCare(pilot);
            EndPersonalOrder(pilot);pilot.LostInCabin=true;pilot.Streak=0;pilot.Stock=default;pilot.Health=0;pilot.Deaths++;pilot.DeadAt=Time;pilot.WaveDelay=Wave(pilot.IsCt?-1:1);pilot.Fragment=true;pilot.End=EndEffect.Burst;pilot.DroppedPackage=-1;
            return;
        }
        pilot.Eye=exit!.Value;
        pilot.NextShot=Time+.5;pilot.Speed=0;
        if(!Progression&&pilot.Template>0)pilot.WeaponId=KitFor(pilot,vehicle.Mask);
        vehicle.ReservedUntil=Time+15;vehicle.Lock=0;vehicle.Seeker=null;
    }
    private void CancelPickup(Base b)
    {
        if(b.Pickup is {} bot)
        {
            bot.DecideAt=0;bot.Path.Clear();bot.Waypoint=0;
            bot.CrewKit=false;b.Pickup=null;
        }
        b.PickupLimit=0;b.ReassignAt=Time+(b.AutomaticCrew?1:6);b.AutomaticCrew=false;
    }
    private bool CanSendCrew(Base vehicle)=>!Equipped(vehicle)&&vehicle!=awaitingSeat&&(!Allied(vehicle)||vehicle.HQ.AutoCrew||vehicle.CallCrew);
    private void CrewRequest()
    {
        if(home.FactoryWaiting&&Equipped(home)&&!Driving&&home!=awaitingSeat)
        {
            home.FactoryWaiting=false;home.CallCrew=true;home.ReassignAt=Time;
            Cue(Sound.Order);Show("Отправлено в бой","Dispatched");return;
        }
        if(Equipped(home)){RecallMachine();return;}
        if(home.Driver is {} pilot){ToggleDriver(pilot);return;}
        if(approaching!=null){ToggleDriver(approaching);return;}
        if(Driving||home.Unit==0){Show("Нет свободной техники","No free vehicle");return;}
        var pick=AvailableCrew(home,false);
        if(pick==null){Show("Нет свободного бойца","No available crew");return;}
        ToggleDriver(pick);
    }
    private string DriverIssue(Bot bot)
    {
        if(Equipped(home))return Language.Pick("Работает автопилот. Боец останется в отряде","Autopilot active. Unit stays with squad");
        if(approaching==bot||home.Driver==bot)return "";
        if(Driving||home.Driver!=null||approaching!=null)return Language.Pick("Место пилота занято","Driver seat occupied");
        if(!bot.Alive||bot.Enemy||EnRoute(bot)||bot.Id==builder||bot==seat||home.Unit==0||home.AirUntil>Time)
            return Language.Pick("Нужны свободный боец и техника","Need available unit and vehicle");
        if(home==awaitingSeat)return Language.Pick("Сначала отмените свою посадку","Cancel your boarding first");
        return "";
    }
    private void ToggleDriver(Bot bot)
    {
        if(DriverIssue(bot) is {Length:>0} reason){Show(reason,reason);return;}
        if(approaching==bot){CancelPickup(home);waitUntil=Time+15;Cue(Sound.Order);return;}
        if(home.Driver==bot){LeaveVehicle(home,false);Cue(Sound.Order);return;}
        if(!SendDriver(home,bot)){Show("Нет пути до машины","No route to vehicle");return;}
        home.FactoryWaiting=home.CallCrew=false;waitUntil=0;
        Cue(Sound.Order);Show("Боец идёт к машине    R  Отмена в ангаре","Pilot en route    R  Cancel in garage");
    }
    // A named order can still put a specialist in the seat. Automatic pickup
    // must keep a medic on foot, including when a fresh wave leaves the base.
    private bool CrewSpecialist(Bot b)
    {
        if(b.Role==3)return true;
        if(b.Role!=2)return false;
        foreach(var other in Bots)
            if(other!=b&&other.IsCt==b.IsCt&&other.Role==2&&other.Alive&&other!=seat&&
                !EnRoute(other)&&!Posted(other))return false;
        return true;
    }
    private Bot? AvailableCrew(Base b,bool automatic)
    {
        var faction=!Allied(b);
        return Bots.Where(x=>x.Enemy==faction&&x.Alive&&x.Id!=builder&&x!=seat&&!EnRoute(x)&&x.Project==null&&
            (!automatic||!NeedsRecovery(x)&&x.Priority==null&&!CrewSpecialist(x)&&x.Helping<0&&x.Id!=rescuer&&!Posted(x))).OrderBy(x=>(x.Eye-b.Position).Length).FirstOrDefault();
    }
    private bool SendDriver(Base b,Bot bot,bool automatic=false)
    {
        if(b==awaitingSeat||Equipped(b))return false;
        LeaveRecovery(bot);ReleaseCare(bot);bot.Goal=b.Position;bot.Avoid.Clear();Plan(bot);
        if(bot.Path.Count==0&&(bot.Eye-b.Position).Length>Clearance(b.Unit)+37){bot.DecideAt=0;return false;}
        b.Pickup=bot;b.AutomaticCrew=automatic;b.CrewCheck=Time+1;
        // A crew assignment never grants a free shield recharge. Do not
        // change a human operator or a specialist diverted by a direct order.
        if(Progression&&bot!=seat&&Deployed(bot) is Troop.Line or Troop.Guard)
        {
            bot.CrewKit=true;
            bot.Vest=Math.Min(bot.Vest,SuitArmor((int)Plating.Light));
        }
        b.PickupLimit=Math.Max(freezeEnds,Time)+42;
        bot.TargetId=0;bot.StuckTime=0;
        return true;
    }
    // A replacement may enter at their existing home spawn on the next normal
    // wave. They still have to walk to the vehicle and find a clear door.
    private bool NeedsCrewAtHome(Bot b)=>BaseFor(b.IsCt).Vehicles.Any(v=>NeedsCrewAtHome(b,v));
    private bool NeedsCrewAtHome(Bot b,Base vehicle)
    {
        if(b==seat||b.Priority!=null||b.Taken||CrewSpecialist(b)||b.Id==builder)return false;
        if(Equipped(vehicle)||vehicle.Unit==0||vehicle.Driver!=null||vehicle.AirUntil>Time||
            Allied(vehicle)&&(vehicle==home&&Driving||!CanSendCrew(vehicle)||vehicle.ReservedUntil>Time))return false;
        if(vehicle.Pickup is {} held&&(!vehicle.AutomaticCrew||Across(held.Eye,vehicle.Position)<600))return false;
        V bay=Strongholds.Bay(b.IsCt);
        if(Across(vehicle.Launch,bay)>730||Across(vehicle.Position,vehicle.Launch)>85||Threat(b.Home,b.IsCt,225))return false;
        bool others=false;
        foreach(var member in Bots)
        {
            if(member==b||member.IsCt!=b.IsCt||!member.Alive||member==seat)continue;
            others=true;
            if(member.Project==null&&!EnRoute(member)&&member.Priority==null&&Across(member.Eye,vehicle.Position)<460&&member.Id!=builder&&
                !CrewSpecialist(member)&&member.Helping<0&&member.Id!=rescuer&&!Posted(member))return false;
        }
        return others;
    }
    private void ReturnToDuty(Bot b)
    {
        Base? vehicle=null;
        foreach(var v in BaseFor(b.IsCt).Vehicles)
            if(NeedsCrewAtHome(b,v)){vehicle=v;break;}
        if(vehicle==null||FreeExit(b.Home) is not {} spot)
        {ReturnBot(b,ExitFor(b),false);return;}
        ObserveWave(b.IsCt,WaveExit.Crew);
        ReturnBot(b,spot,false);
        var previous=vehicle.Pickup;
        if(CrewSpecialist(b)||!SendDriver(vehicle,b,true))return;
        if(previous!=null)
        {
            previous.DecideAt=0;previous.Path.Clear();previous.Waypoint=0;previous.StuckTime=0;
        }
    }

    private void CrewTick(Base vehicle,double dt)
    {
        if(vehicle.FactoryWaiting&&Allied(vehicle))return;
        if(Equipped(vehicle)){AutomaticCrewTick(vehicle);return;}
        vehicle.Autonomous=false;
        if(vehicle.Unit==0||vehicle.AirUntil>Time||vehicle.Driver!=null||vehicle==home&&Driving)return;
        if(vehicle.Pickup==null)
        {
            if(Time<vehicle.ReassignAt||Allied(vehicle)&&(!CanSendCrew(vehicle)||vehicle.ReservedUntil>Time))return;
            vehicle.ReassignAt=Time+1;
            // Keep at least one foot soldier for flags in a small training match.
            if(Bots.Count(x=>x.Enemy==(!Allied(vehicle))&&x.Alive&&x!=seat&&!EnRoute(x))<2)return;
            if(AvailableCrew(vehicle,true) is {} crew)SendDriver(vehicle,crew,true);
            return;
        }
        var bot=vehicle.Pickup;
        if(!bot.Alive||bot==seat||bot.Id==builder||vehicle.AutomaticCrew&&NeedsRecovery(bot)||Time>=vehicle.PickupLimit||bot.Enemy!=(!Allied(vehicle)))
        {CancelPickup(vehicle);return;}
        // Approach the actual side or nose before boarding. A centre-only
        // radius let a bot jump into a narrow vehicle from across the lane.
        if((vehicle.Position-bot.Eye).Length<=Clearance(vehicle.Unit)+37&&
           new Bounds3(vehicle.Unit,vehicle.Position,vehicle.Course).Depth(bot.Eye)>=-12&&
           FireTrace(bot.Eye,vehicle.Position,target:vehicle)>.999)
        {
            bool crew=bot.CrewKit;
            CancelPickup(vehicle);
            bot.CrewKit=crew;
            vehicle.CallCrew=false;bot.Pilot=true;bot.Eye=CrewPosition(vehicle.Unit,vehicle.Position);bot.Speed=0;vehicle.Driver=bot;
            vehicle.Assignment=-1;vehicle.Consider=0;
            bot.Goal=vehicle.Destination;
            if(Allied(vehicle))
            {
                if((bot.Priority??RallyFor(bot)) is {} goal)DriveOrder(bot,goal);
                Cue(Sound.Shift);
            }
            return;
        }
        // A newly deployed ally near the factory can relieve a distant volunteer.
        // Never replace an assigned driver or override an individual order.
        if(vehicle.AutomaticCrew&&Time>=vehicle.CrewCheck&&CanSendCrew(vehicle))
        {
            vehicle.CrewCheck=Time+1;
            double remaining=Across(bot.Eye,vehicle.Position);
            if(bot.Priority!=null){CancelPickup(vehicle);return;}
            if(remaining>565&&AvailableCrew(vehicle,true) is {} next&&
                Across(next.Eye,vehicle.Position)<Math.Min(420,remaining*.38)&&SendDriver(vehicle,next,true))
            {
                bot.DecideAt=0;bot.Path.Clear();bot.Waypoint=0;bot.StuckTime=0;
                return;
            }
        }
        // Follow the same portals as infantry. An unreachable driver remains on foot.
        if(bot.StuckTime>.45)
        {
            if(bot.Waypoint<bot.Path.Count)bot.Avoid.Add(scene.Navigation.Nearest(bot.Path[bot.Waypoint]).Id);
            Plan(bot);bot.StuckTime=0;
        }
        while(bot.Waypoint<bot.Path.Count)
        {
            var pivot=bot.Path[bot.Waypoint];
            if((pivot-bot.Eye).Length>=10)
            {
                if((pivot-bot.Eye).Length>67||bot.Waypoint+1>=bot.Path.Count||
                   !((NearCommander(pivot)&&Across(lastEye,pivot)<BodyWidth)||BodyBlocked(bot,pivot))||
                   scene.Trace(bot.Eye,bot.Path[bot.Waypoint+1])<.999)break;
            }
            bot.Waypoint++;
        }
        // The pedestrian nav mesh ends at the gate. Continue down the visible
        // access lane under normal hull collision, including the last few metres.
        bool lane=(vehicle.Position-bot.Eye).Length<220&&scene.Trace(bot.Eye,vehicle.Position)>.999;
        if(!lane&&bot.Waypoint>=bot.Path.Count)
        {CancelPickup(vehicle);return;}
        V d=(lane?vehicle.Position:bot.Path[bot.Waypoint])-bot.Eye;
        var flat=new V(d.X,d.Y,0);
        bot.Heading=Math.Atan2(d.X,d.Y);
        var step=flat.Unit*Math.Min(flat.Length,dt*215*BotPace(bot));
        int pieces=Math.Max(1,(int)Math.Ceiling(step.Length/4));
        V start=bot.Eye;
        for(int i=0;i<pieces;i++)
        {
            var delta=step*(1.0/pieces);
            bool TryAdvance(V walk,out V pos)
            {
                return scene.TryWalk(bot.Eye,walk,out pos,48)&&!FootBlocked(bot.Eye,pos)&&
                    !BodyBlocked(bot,pos)&&(!NearCommander(pos)||!Closing(bot.Eye,pos,lastEye,BodyWidth));
            }
            if(!TryAdvance(delta,out var p))
            {
                // A waiting commander can stand on the line to the garage.
                // Slide along the nearer shoulder without crossing a body.
                var tangent=new V(delta.Y,-delta.X,0);
                var push=Spacing(bot);
                if(NearCommander(bot.Eye)&&Across(lastEye,bot.Eye)<39)push+=(bot.Eye-lastEye).Unit;
                if(push.Dot(tangent)<-.001)tangent*=-1;
                if(!TryAdvance(delta*.60+tangent*.8,out p)&&!TryAdvance(tangent,out p)&&
                   !TryAdvance(delta*.60-tangent*.8,out p)&&!TryAdvance(tangent*(-1),out p)&&
                   !TryAdvance(tangent*.8-delta*.60,out p))break;
            }
            bot.Eye=p;
        }
        double moved=(bot.Eye-start).Length;
        StepSound(start,bot.Eye,bot.Id,bot.IsCt,bot.Travel,dt,false,veiled:Fade(bot.VeilEnd-Time)>.5,walker:bot);
        bot.WalkPhase+=moved/100;bot.Travel+=moved;bot.Speed=moved/dt;
        bot.StuckTime=moved<dt*35?bot.StuckTime+dt:0;
    }
    private void DriveOrder(Bot driver,V? goal)
    {
        V target=goal??Strongholds.Approach(Side>0);
        if(RideOf(driver) is not {} vehicle||vehicle.Returning)return;
        vehicle.SetTrip(target);driver.Goal=target;
    }
}
