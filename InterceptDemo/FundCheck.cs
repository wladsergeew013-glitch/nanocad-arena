namespace CadDustLab;
public sealed partial class Combat
{
    internal void CheckFunds(Player player,Action<string> save)
    {
        static void Check(bool test,string label)
        {
            if(!test)throw new InvalidOperationException("HQ / "+label);
        }
        void Key(char k,bool shift=false)
        {
            var actions=new KeyActions();
            actions.Press(k,false);
            Advance(player,new GameInput(Walk:shift,Actions:actions.Drain()),.016);
        }
        void Tap(double x,double y)
        {
            Advance(player,new GameInput(Dx:x-pointer.X,Dy:pointer.Y-y,Fire:true),.016);
            Advance(player,default,.016);
        }
        SetBotCount(15,player);
        RestartRound(player,true);
        // This fixture isolates reserves and permissions after the base is operational.
        home.HQ.Lab=rival.HQ.Lab=3;home.HQ.Works=rival.HQ.Works=2;
        var f=home.Funds;
        Key('M');Tap(544,340);
        Check(Snapshot().Fund?.Total==0&&MapOpen,"click budget");
        for(int i=0;i<8;i++)Key('8');
        for(int i=0;i<5;i++)Key('9');
        Key('0');Tap(-398,241);Tap(-319,241);
        Check(f.Cash==2000&&f.Energy==25&&f.Research==5,"reserve controls");
        PlanEconomy(true);
        Check(TeamCredits==2400&&home.Mask==0&&home.Generator==0&&f.Entries.Count==0,"protected cash and science");
        PlanEconomy(false);
        Check(rival.Mask!=0&&rival.Funds.Entries.Count>0,"opponent still develops");
        for(int i=0;i<7;i++)
        {
            Tap(-547,22-i*56);
            Check(!WithinLimits(home,(Purchase)i)&&WithinLimits(rival,(Purchase)i),"permission "+i);
        }
        Key('Y');Key('6');Key('5');Key('1');Key('\r');Key('0');
        Time=freezeEnds+1;planAt=incomeAt=aiAt=Time+30;
        // Direct construction respects the same site check, but the commander
        // is allowed to spend the reserve at the physical node.
        var generator=grid[0].Point;
        lastEye=generator+new V(106,0,0);
        MarkTool(Purchase.Grid,0,generator);
        Check(UseTool(true,3)&&home.Generator==0,"half-built generator is not online");
        Check(UseTool(true,3),"complete generator");
        Check(home.Mask==1&&home.Gear==1&&home.Generator==1&&TeamCredits==1150,"player overrides reserve");
        Check(f.Entries.Count==3&&f.Entries.All(row=>!row.Staff)&&f.Entries.Sum(row=>row.Influence)==1250&&
            f.Entries.Sum(row=>row.Energy)==5&&f.Entries.Sum(row=>row.Research)==12,"exact debit log");
        void Visit()
        {
            CloseMenu();
            player.Place(scene,CampusPad(CampusSlot(false,false))+new V(185,0,64.03),-Math.PI/2);
            Advance(player,default,.016);Key('E');
            Check(factoryVisit&&garageOpen,"factory counter");
        }
        Key('8');Check(!garageOpen&&home.Order==0,"map has no production shortcut");
        Visit();Key('8');Key('Z');Key('B');
        Check(bench==2&&home.Order==0&&WorkshopOffer().Action==WorkshopAction.Blocked,"reject restricted queue");
        Key('M');Key('M');Key('Y');Key('R');Key('9');Key('9');Key('9');Key('9');Key('9');
        Key('9',true);
        Check(f.Energy==20&&f.Cash==0&&f.Blocked==0&&f.Research==0,"reset and step down");
        Check(WithinLimits(home,Purchase.Gear,650,5)&&!WithinLimits(home,Purchase.Tower,800,10),"exact boundary");
        Visit();Key('8');Key('Z');Key('B');Check(home.Order==2,"permit queued order");
        Key('M');Key('M');Key('Y');Key('3');Check(home.Order==0,"clear restricted order");
        Key('4');rival.Unit=2;
        var oldRig=home.GearSet;
        ConfigureProduction(home,Side<0);
        Check(!home.Funds.Permits(Purchase.Module)&&home.GearSet==oldRig&&f.Entries.Count==3,"automatic fitting restricted");
        Visit();Key('7');Key('1');choice=2;Key((char)13);
        Check(home.Module==2&&TeamCredits==1150&&f.Entries.Count==3,"manual module fitting is always free");
        Key('V');Key('K');Key('T');Key('Y');
        Check(garageOpen&&!autoEconomy&&!fundOpen,"crew controls isolated from budget");
        ChangeTeam(Team.CT,player);
        Check(autoEconomy&&home.Funds!=f&&home.Funds.Blocked==0&&home.Mask!=0,"new side budget");
        var mechanic=Bots.First(x=>x.IsCt&&x.Alive&&x.Role==3);
        var site=new V(1800,523,64.03);
        planning=true;
        try{Check(StartFactory(site,true),"plant started");}finally{planning=false;}
        mechanic.Eye=site;
        BuildTick(4.5);
        var balance=TeamCredits;
        home.Funds.Cash=balance;
        BuildTick(.55);
        Check(TeamCredits==balance&&buildSite==null&&factory==null,"deferred plant payment checked again");
        ChangeTeam(Team.T,player);
        Check(home.Funds==f&&!autoEconomy&&home.Gear==1&&f.Energy==20,"limits follow faction");
        RestartRound(player,true);
        Check(autoEconomy&&home.Funds.Entries.Count==0&&home.Funds.Blocked==0,"reset on new match");
        // Populate the UI from real HQ decisions in a running match, including upkeep
        // of a new vehicle and different tech branches.
        for(int i=0;i<2000&&home.Funds.Entries.Count<10&&!MatchComplete;i++)Advance(player,default,.08);
        Check(home.Funds.Entries.Count>8&&home.Funds.Entries.All(p=>p.Staff),"automatic operation history");
        if(!MapOpen)Key('M');
        Key('Y');Key('8');Key('8');Key('8');Key('9');Key('9');Key('0');Key('0');Key('4');Key('7');
        Check(Snapshot().Fund is {Entries.Length:8,Page:0},"first page");save("budget");
        Tap(704,75);Check(Snapshot().Fund is {Page:1},"older entries");
        Tap(601,75);Check(Snapshot().Fund is {Page:0},"recent entries");
        Key('Y');Check(MapOpen&&!fundOpen,"back to map");
        Health=0;OpenCommand();Key('Y');Key('2');Check(Dead&&fundOpen,"edit while down");
        Language=UiLanguage.English;
        save("budget-en");
        RestartRound(player,true);
        ChangeTeam(Team.CT,player);
        sectors[3]=new(3,-1,-1,false);
        cursor=Sector.Location(3);
        Time=freezeEnds+1;
        int credits=TeamCredits,metal=home.HQ.Metal;
        double power=home.Power;
        BuildShelter();
        Check(endurance[3]>0&&home.HQ.Metal==metal-52&&TeamCredits==credits&&home.Power==power,"bunker uses metal only");
        UpgradeOutpost(3);
        Check((improved&8)!=0&&TeamCredits==credits-550&&home.Power==power-10&&home.HQ.Metal==metal-92,
            "pay all three resources for the relay upgrade");
        ChangeTeam(Team.T,player);
        var machine=Bots.First(x=>x.IsCt);
        var person=Bots.First(x=>!x.IsCt);
        machine.Health=person.Health=40;
        machine.Eye=person.Eye=Pad(3)+new V(96,0,64);
        OutpostTick(player);
        Check(machine.Health==44&&person.Health==40,"repair follows the building owner");
        RestartRound(player,true);
    }
}
