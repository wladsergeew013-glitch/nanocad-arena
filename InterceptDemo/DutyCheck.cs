namespace CadDustLab;
public sealed partial class Combat
{
    internal void CheckDuty(Player player,Action save)
    {
        static void Check(bool state,string part)
        {
            if(!state)throw new InvalidOperationException("Pilot duty / "+part);
        }
        foreach(var side in new[]{Team.T,Team.CT})
        {
            if(PlayerTeam!=side)ChangeTeam(side,player);
            RestartRound(player,true);
            var team=Squad().ToArray();
            var pilot=team.First(b=>b.Role==0);
            var next=team.First(b=>b.Role==1);
            var medic=team.Single(b=>b.Role==2);
            bool east=Side<0;
            Time=freezeEnds+1;
            var bay=Strongholds.Bay(east);
            pilot.Eye=Strongholds.Approach(!east);
            next.Eye=bay+new V(36,0,0);
            // Test real return at the home entrance and walk-in with no active
            // pilot nearby. Existing priority and occupied seats must be respected.
            foreach(var unit in team)unit.Eye=Strongholds.Approach(!east);
            Check(!NeedsCrewAtHome(medic,home),"last field specialist stays with the squad");
            if(!east)
            {
                next.Health=0;next.DeadAt=Time-10;
                next.Priority=Sector.Location(1);
                Check(!NeedsCrewAtHome(next,home),"reserved soldier keeps order");
                next.Priority=null;
                Check(NeedsCrewAtHome(next,home),"empty garage can receive relief");
                ReturnToDuty(next);
                Check(next.Alive&&home.Driver==null&&home.Pickup==next&&Across(next.Eye,next.Home)<66,"normal home deployment");
                var parked=home.Position;
                for(int i=0;i<300&&home.Driver==null;i++)
                {
                    CrewTick(home,.025);Time+=.025;
                    Check(home.Position==parked,"unoccupied movement");
                    Check(next.Pilot||Across(next.Eye,lastEye)>=31.99,"relief bypasses commander");
                }
                Check(home.Driver==next&&next.Pilot,$"replacement entered the vehicle. Operator {next.Eye}, commander {lastEye}, bay {bay}, volunteer {home.Pickup?.Eye}, target {(next.Waypoint<next.Path.Count?next.Path[next.Waypoint]:default)}, heading {next.Heading}, stalled {next.StuckTime}");
                LeaveVehicle(home,false);
                Check(home.Driver==null,"driver released");
                waitUntil=0;
                next.Eye=bay+new V(36,0,0);
                Check(SendDriver(home,pilot,true),"volunteer sent");
                home.CrewCheck=Time;
                CrewTick(home,.03);
                Check(home.Pickup!=pilot&&home.Pickup!=null&&pilot.Path.Count==0,"nearer volunteer");
                CancelPickup(home);
                ToggleDriver(pilot);
                Check(home.Pickup==pilot&&!home.AutomaticCrew,"manual selection");
                Time+=2;CrewTick(home,.03);
                Check(home.Pickup==pilot,"explicit appointment protected");
                pilot.Eye=bay;
                CrewTick(home,.03);
                Check(home.Driver==pilot&&pilot.Pilot,"seat");
            }
            else
            {
                Check(!NeedsCrewAtHome(next,home)&&!SendDriver(home,pilot),"autonomous fleet never recruits infantry");
                CrewTick(home,.03);
                Check(!home.Autonomous&&home.Position==bay,"starter handover window");
                Time=freezeEnds+2.01;CrewTick(home,.03);
                Check(home.Autonomous&&home.Driver==null&&home.Pickup==null,"factory autopilot");
            }
            Bot? commander=east?null:pilot;
            int own=Strongholds.Gate(east),gate=Strongholds.Gate(!east);
            sectors[own]=new(own,Side,Side,false);
            if(!east)
            {
                pilot.Priority=Sector.Location(1);
                DriveOrder(pilot,pilot.Priority);
                AssignVehicle(home,Side,pilot);
                Check(home.Destination==Sector.Location(1),"personal order wins");
                pilot.Priority=null;
            }
            else
            {
                rally=Sector.Location(1);AssignVehicle(home,Side,null);
                Check(home.Destination==rally,"autopilot follows rally");
                rally=null;
            }
            // Isolate assault routing after friendly infantry secured both flanks.
            for(int i=0;i<Sector.Count;i++)if(Sector.IncomePoint(i))sectors[i]=new(i,Side,Side,false);
            home.SetTrip(Strongholds.Approach(!east));
            AssignVehicle(home,Side,commander);
            Check(home.Assignment==Sector.Control&&!sectors[Sector.Control].Contains(home.Destination),
                "cover the center before the gate");
            sectors[Sector.Control]=new(Sector.Control,Side,Side,false);
            Time+=6;AssignVehicle(home,Side,commander);
            Check(home.Assignment==gate&&!sectors[gate].Contains(home.Destination),"cover gate from outside");
            home.Position=Sector.Location(gate);
            foreach(var bot in Bots)if(bot!=commander)bot.Eye=Strongholds.Approach(bot.IsCt);
            home.Unit=3;SectorTick(6,player);
            Check(sectors[gate].Owner==0,"aircraft cannot capture");
            home.Unit=1;SectorTick(6,player);
            Check(sectors[gate].Owner==0,"crew and autopilot cannot operate a flag");
            next.Eye=Sector.Location(gate);SectorTick(6,player);
            next.Eye=Strongholds.Approach(east);
            Check(sectors[gate].Owner==Side,"infantry holds sector");
            Time+=2;AssignVehicle(home,Side,commander);
            Check(home.Assignment==Sector.Count&&!sectors[gate].Contains(home.Destination)&&
                Across(home.Destination,Strongholds.Core(!east))<430,"fire lane to exposed core");
            Check(Strongholds.Pressure(719.99)==1&&Strongholds.Pressure(720)==3&&
                Strongholds.Pressure(1199.99)==3&&Strongholds.Pressure(1200)==6,"late phases");
            // The rear guard keeps its post. Only the mobile file that has
            // reached the far gate should get a direct firing lane at the core.
            Check(FrontObjective(next)==own,"guard holds the home gate during a breach");
            var lead=team.Single(bot=>bot.SquadSlot==0);
            (next.SquadSlot,lead.SquadSlot)=(lead.SquadSlot,next.SquadSlot);
            next.Role=0;next.Claim=1;
            Check(FrontObjective(next)==gate,"mobile file responds to open gate");
            Decide(next);
            Check(Across(next.Goal,Strongholds.Approach(!east))>760,"cross the map in stages");
            next.Eye=Sector.Location(gate);Decide(next);
            Check(!sectors[gate].Contains(next.Goal)&&Across(next.Goal,Strongholds.Approach(!east))<180,
                "squad responds to open gate from outside the flag");
            next.Priority=Sector.Location(1);Decide(next);
            Check(next.Goal==Sector.Location(1),"personal infantry objective retained");
            next.Priority=null;
            next.Eye=Strongholds.Approach(east);
            (next.SquadSlot,lead.SquadSlot)=(lead.SquadSlot,next.SquadSlot);
            int integrity=rival.Integrity;
            rival.Tower=40;
            StrikeBase(!east,24,false);
            Check(rival.Tower==28&&rival.Integrity==integrity-12,"tower shares damage");
            StrikeBase(!east,80,false);
            Check(rival.Tower==0&&rival.Integrity==integrity-64,"tower absorption capped");
            Time=freezeEnds+720;
            StrikeBase(!east,10,false);
            Check(rival.Integrity==integrity-94,"second phase");
            Time=freezeEnds+1200;
            StrikeBase(!east,10,false);
            Check(rival.Integrity==integrity-154,"third phase");
            if(!east)save();
            sectors[gate]=new(gate,-Side,-Side,false);
            Time+=2;AssignVehicle(home,Side,commander);
            Check(home.Assignment==gate,"shield restored");
            StrikeBase(!east,80,false);
            Check(rival.Integrity==integrity-154,"closed gate prevents damage");
            sectors[own]=new(own,-Side,-Side,false);
            Time+=2;AssignVehicle(home,Side,commander);
            Check(home.Assignment==own,"defend");
            home.Returning=true;home.SetTrip(bay);
            Time+=3;AssignVehicle(home,Side,commander);
            Check(home.Destination==bay,"return for exchange");
            home.Autonomous=false;home.Driver=null;pilot.Pilot=false;
            SectorTick(7,player);
            Check(sectors[gate].Owner==-Side,"empty vehicle cannot capture");
        }
        RestartRound(player,true);
    }
}
