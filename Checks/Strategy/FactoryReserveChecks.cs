namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckFactoryReserve()
    {
        var input=new KeyActions();
        const string keys="MVIUNOB";
        foreach(char key in keys)input.Press(key,false,2);
        if(!input.Drain(2).SequenceEqual(keys.Select(k=>(int)k)))throw new InvalidOperationException("workshop input");
        int count=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var g=Range(scene,east,out var p);
                void Fresh()
                {
                    g.RestartRound(p,true);g.Time=g.freezeEnds+1;g.Bots.Clear();
                    g.autoEconomy=false;g.home.HQ.Lab=2;g.home.Generator=1;
                    g.home.Mask=511|(1<<18);g.home.Science=36;g.home.Power=0;
                    g.TeamCredits=0;g.home.HQ.Metal=0;g.home.HQ.Works=1;
                g.VisitFactoryForCheck(p);
                }
                void Check(bool ok,string part)
                {
                    if(!ok)throw new InvalidOperationException($"reserve {map.Name(UiLanguage.English)} east={east} t={g.Time} / {part} / {g.Snapshot().Notice}");
                    count++;
                }
                void Wait(double seconds)
                {
                    g.Time+=seconds;
                    g.FactoryTick(g.home,seconds);
                }
                void Select(int slot)
                {
                    g.pointer=new V(-538+417*slot,-87,0);g.MapClick();
                }
                Fresh();
                var hq=g.home.HQ;
                var first=hq.Factories[0];var second=hq.Factories[1];
                g.ViewVehicle(2);Select(0);
                Check(first.Unit==0&&g.garageOpen&&!g.treeOpen&&g.home.Science==36,"locked workshop stays in place");
                g.CloseMenu();g.OpenCommand();g.Command('5');g.Command('R');g.Command(13);
                Check(g.home.Science==0&&Tech.Has(g.home.Mask,Tech.FactoryReserve),"one research payment");
                g.VisitFactoryForCheck(p);g.ViewVehicle(2);
                Check(g.garageOpen&&!g.treeOpen&&g.WorkshopState()?.Unit==2,"return to workshop after research");
                Select(1);Check(second.Unit==0,"second factory absent");
                g.ViewVehicle(3);Select(0);Check(first.Unit==0,"air production needs second factory");
                g.ViewVehicle(2);g.ViewSocket(0);g.choice=2;g.Command(13);Select(0);
                Check(first.Unit==2&&g.FactoryView(0).Seconds==90&&first.Spec.Main.Kind==2,"first choice via button");
                Wait(23);g.Command('U');
                Check(g.FactoryView(0).Seconds==67,"repeat preserves progress");
                hq.Works=2;g.ViewVehicle(3);g.Command('O');
                Check(second.Unit==3&&g.FactoryView(1).Seconds==90,"second choice via keyboard");
                Wait(66.99);Check(first.Active==null&&second.Active==null,"no premature construction");
                Wait(.01);
                var tank=first.Active!;
                Check(tank!=null&&tank.Unit==2&&tank.Hull==HullCapacity(2)&&tank.Module==2&&tank.FactoryWaiting,"free tank");
                Check(g.home.Power==0&&g.TeamCredits==0&&hq.Metal==0&&g.home.Science==0,"no hidden cost");
                Wait(23);
                var plane=second.Active!;
                Check(plane!=null&&plane.Unit==3&&plane!=tank&&plane.Position!=tank!.Position,"simultaneous independent models");
                Check(hq.GridAccount.ReserveBuilt==2&&hq.GridAccount.Built==0,"two free vehicles and no paid orders");
                int size=hq.Vehicles.Count;
                Wait(240);
                foreach(var vehicle in hq.Vehicles)g.CrewTick(vehicle,.025);
                Check(hq.Vehicles.Count==size&&tank!.FactoryWaiting&&plane!.FactoryWaiting&&
                    !tank.Autonomous&&tank.Pickup==null,"no duplicates or automatic pilot theft");
                g.Command('V');g.Command('U');
                Check(g.EditedVehicle(2)==tank&&g.WorkshopOffer().Action==WorkshopAction.Claim,"access from hangar");
                g.Command('B');g.BoardDelivery(p);
                Check(g.Driving&&g.home==tank&&!tank!.FactoryWaiting&&g.TeamCredits==0,"player boards for free");
                g.OpenCommand();g.Command('V');g.Command('8');
                Check(!g.garageOpen&&g.Driving&&g.TeamCredits==0,"no additional order from cabin");
                g.CloseMenu();g.BoardOrExit(p);
                Check(!g.Driving,"leave cabin for personal order");
                g.VisitFactoryForCheck(p);
                g.TeamCredits=5000;g.home.Power=300;
                g.Command('8');g.Command('N');g.Command('G');g.Command('B');
                var paid=hq.Vehicles.Single(v=>v.Unit==2&&v!=tank);
                Check(paid.Driver==null&&g.TeamCredits==5000-Prices[8]&&g.home.Power==300-Energy[8]&&
                     g.home==paid&&!g.Driving&&first.Active==tank,"paid sibling at factory");
                g.HitUnit(paid,10000,false);Wait(180);
                Check(first.Active==tank&&g.FactoryView(0).Seconds==0&&second.Active==plane,"loss of paid sibling never starts countdown");
                g.ViewVehicle(1);g.Command('U');Wait(180);
                Check(first.Unit==1&&first.Active==tank&&g.FactoryView(0).ActiveUnit==2,"new design leaves live vehicle intact");
                g.HitUnit(tank!,10000,false);
                Check(first.Active==null&&g.FactoryView(0).Seconds==90&&second.Active==plane,"cooldown starts on destruction only");
                int cash=g.TeamCredits;double power=g.home.Power;
                Wait(89.98);Check(first.Active==null,"almost ready");
                Wait(.02);
                Check(first.Active is {Unit:1}&&g.TeamCredits==cash&&g.home.Power==power&&second.Active==plane,"replacement uses selected class");
                Check(hq.GridAccount.Built==1&&hq.GridAccount.ReserveBuilt==3&&hq.GridAccount.Destroyed==2,
                    "one paid and three reserve chassis share losses");
                g.HitUnit(plane!,10000,false);Wait(20);
                hq.Works=0;Wait(160);
                Check(second.Active==null&&g.FactoryView(1).Seconds==70&&first.Active!=null,"destroyed plant suspends countdown only");
                hq.Works=1;Wait(20);
                Check(second.Active==null&&g.FactoryView(1).Seconds==70,"rebuild factory I only");
                hq.Works=2;Wait(70);
                Check(second.Active is {Unit:3},"resume after repair");
                // The two dedicated slots cannot reduce capacity available
                // for normal paid orders, even for the same model.
                Fresh();hq=g.home.HQ;hq.Works=2;
                first=hq.Factories[0];second=hq.Factories[1];
                Check(first.Unit==0&&second.Unit==0&&!Tech.Has(g.home.Mask,Tech.FactoryReserve),"reset");
                g.Study(g.home,Tech.FactoryReserve,true);g.ViewVehicle(1);
                Select(0);Select(1);Wait(90);
                var a=first.Active!;var b=second.Active!;
                Check(a!=null&&b!=null&&a!=b&&a.Position!=b.Position,"same model independent factories");
                int serial=a!.Serial;
                g.HitUnit(a,10000,false);
                g.TeamCredits=5000;g.home.Power=500;g.Command('V');g.Command('7');g.Command('N');g.Command('G');g.Command('B');
                var sibling=hq.Vehicles.Single(v=>v.Unit==1&&v.FactorySlot==0&&v.VehicleId!=1);
                Check(a.Unit==0&&sibling!=a&&first.Active==null&&second.Active==b,"paid hull cannot inherit factory slot");
                Wait(90);
                Check(first.Active==a&&a.Serial>serial&&first.Active!=b&&second.Active==b,"factory keeps its serial slot");
                g.HitUnit(first.Active!,10000,false);g.HitUnit(b!,10000,false);
                g.home.Mask=(1<<6)|(1<<Tech.FactoryReserve);
                var limits=g.LimitsFor(g.home);
                Check(!limits.Fits(1),"ordinary production at capacity");
                Wait(90);
                var expanded=g.LimitsFor(g.home);
                Check(first.Active==a&&second.Active==b&&expanded.GroundMax==limits.GroundMax+4&&
                      expanded.Ground==limits.Ground+4&&!expanded.Fits(1),"each reserve has its own seat");
                g.HitUnit(a,10000,false);
                var after=g.LimitsFor(g.home);
                Check(after.GroundMax==limits.GroundMax+2&&after.Ground==limits.Ground+2&&sibling.Unit==1,
                    "losing reserve preserves paid capacity");
                g.rival.HQ.Works=2;g.rival.Mask=511|(1<<Tech.FactoryReserve);
                g.FactoryTick(g.rival,.025);g.Time+=90;g.FactoryTick(g.rival,.025);
                Check(g.rival.HQ.Factories.Any(line=>line.Active is {FactoryWaiting:false,CallCrew:true}),"enemy can field free vehicles");
            }
        }
        Console.WriteLine($"PASS {count} reserve factory checks, both maps and both teams");
        return 0;
    }
}
