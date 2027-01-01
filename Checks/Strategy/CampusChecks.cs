namespace CadDustLab;
public sealed partial class Combat
{
    private static void CheckCampus(Scene scene,bool east)
    {
        int count=0;
        string run=(scene.Arena.Snow?"Winter":"Port")+(east?" east":" west");
        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException($"HQ / {run} / #{count+1} {label}");
            count++;
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),116);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+23;
        int side=g.Side;
        foreach(var b in g.Bots){b.Eye=Strongholds.Rear(b.IsCt);b.LastSeen=-100;}
        g.lastEye=Strongholds.Rear(east);
        g.TeamCredits=g.enemyCredits=8000;g.home.Power=g.rival.Power=180;
        g.home.Science=400;
        var h=g.home.HQ;
        h.Metal=g.rival.HQ.Metal=520;
        var lab=CampusSlot(east,true);var works=CampusSlot(east,false);
        var here=CampusPad(lab)+SocketHeight;
        Check(lab!=works&&lab!=CampusSlot(!east,true)&&scene.CanOccupy(here)&&scene.CanOccupy(CampusPad(works)+SocketHeight),"separate clear building sites");
        Check(h.Lab==0&&h.Works==0&&g.FactoryBlock(g.home,2,g.Language)!="","HQ only, factory required");
        g.Study(g.home,6,true);
        Check(g.home.Mask==0&&g.home.Science==400,"no study before lab");
        g.OpenCommand();
        void Click(int x,int y){g.pointer=new V(x,y,0);g.MapClick();}
        Click(620,248);
        Check(g.buildMode==OfficePage,"open HQ from map with mouse");
        Click(135,130);
        Check(h.Expansion==Purchase.Lab&&g.TeamCredits==7600&&h.Metal==496&&g.home.Power==180,"buy lab I from map");
        g.Command('2');
        Check(h.Expansion==Purchase.Lab&&g.TeamCredits==7600,"cannot double-spend a construction slot");
        void Complete(bool enemy=false)
        {
            var team=enemy?g.rival:g.home;
            g.Time+=1.1;g.DispatchCampus(team);
            var worker=g.Bots.First(b=>b.Id==team.HQ.Builder);
            Check(worker.Role==3&&worker.Alive&&worker.Project is {Campus:true},"real assigned engineer");
            worker.Eye=worker.Project!.Site;worker.HitUntil=0;
            g.BuildAsEngineer(worker,team.HQ.Duration+.1);
        }
        var firstWorker=g.Bots.Single(b=>b.Id==h.Builder);
        g.Time+=23;g.DispatchCampus(g.home);
        Check(h.Lab==0&&h.Built==0,"elapsed time cannot finish a building");
        firstWorker.Eye=firstWorker.Project!.Site;g.BuildAsEngineer(firstWorker,3);
        Check(h.Built==3&&h.Lab==0,"work begins in range");
        firstWorker.Eye=g.lastEye;g.BuildAsEngineer(firstWorker,5);
        Check(h.Built==3,"pause off site");
        g.StopWork(firstWorker,"test");firstWorker.Health=0;
        var reserve=g.Bots.First(b=>!b.Enemy&&b.Role==2);reserve.Role=3;
        g.Time+=2;g.DispatchCampus(g.home);
        Check(h.Builder==reserve.Id&&h.Built==3&&g.TeamCredits==7600,"keep work and charge on substitution");
        firstWorker.Health=100;firstWorker.Eye=g.lastEye;
        var unit=g.Squad().First(b=>b.Role==1);
        unit.Eye=here;
        Complete();
        Check(h.Lab==0&&h.Expansion==Purchase.Lab&&scene.CanOccupy(here),"soldier blocks construction, not crushed");
        unit.Eye=g.lastEye;Complete();reserve.Role=2;reserve.Eye=g.lastEye;
        Check(h.Lab==1&&h.Expansion==null&&g.HasWall(lab,side)&&!scene.CanOccupy(here),"laboratory solid when complete");
        var shot=g.FirstSolid(here-new V(175,0,9),here+new V(175,0,-9),-side);
        Check(shot.Kind==MossTarget.Facility&&shot.Id==lab,"can shoot the laboratory behind active shield");
        g.Study(g.home,6,true);
        Check(Tech.Has(g.home.Mask,6)&&g.home.Science==400-Tech.Price(6),"research at laboratory I");
        g.Study(g.home,7,true);
        Check(!Tech.Has(g.home.Mask,7),"tier II blocked");
        Check(!g.DamageFacility(lab,side,100)&&g.DamageFacility(lab,-side,65),"only enemy fire damages lab");
        Check(!g.OrderCampus(g.home,Purchase.Lab,false),"cannot upgrade under fire");
        g.Time+=5.1;
        Check(g.OrderCampus(g.home,Purchase.Lab,false),"upgrade after cooldown");
        Complete();
        Check(h.Lab==2&&g.endurance[lab]==CampusHull(true,2)-65,"upgrade preserves damage");
        g.Study(g.home,7,true);
        Check(Tech.Has(g.home.Mask,7),"tier II available");
        Check(g.OrderCampus(g.home,Purchase.Lab,false)&&g.DamageFacility(lab,-side,5000),"sabotage interrupts upgrade");
        var stock=g.home.Science;
        g.Time+=14;g.DispatchCampus(g.home);g.Study(g.home,0,true);
        Check(h.Lab==0&&h.Expansion==null&&Tech.Has(g.home.Mask,7)&&!Tech.Has(g.home.Mask,0)&&
            g.home.Science==stock&&scene.CanOccupy(here),"sabotage stops new research, retains old unlocks");
        Click(580,135);Complete();
        Check(h.Works==1&&g.FactoryBlock(g.home,2,g.Language)==""&&g.FactoryBlock(g.home,3,g.Language)!="","factory I ground only");
        g.Command('2');Complete();
        Check(h.Works==2&&g.FactoryBlock(g.home,3,g.Language)=="","factory II unlocks hangar");
        var limits=g.LimitsFor(g.home);
        Check(limits.Ground==2&&limits.GroundMax==6&&limits.Air==0&&limits.AirMax==2,"starter consumes land slots only");
        int tread=east?4:2,walker=east?2:4;
        Check(limits.East==east&&Seats(tread,east)==4&&Seats(walker,east)==3&&
            (limits with{Ground=3}).Fits(walker)&&!(limits with{Ground=3}).Fits(tread),"weight follows chassis, not order in hangar");
        var fleet=limits with{Ground=4};
        Check(fleet.Fits(1)&&!fleet.Fits(4)&&!fleet.Fits(2)&&fleet.Fits(3),"air and ground capacities independent");
        Check(!(fleet with{Air=2}).Fits(3)&&(fleet with{Air=2}).Fits(1),"no unlimited aircraft");
        Check(g.DamageFacility(works,-side,9000)&&h.Works==0&&g.LimitsFor(g.home).Ground==2&&g.FactoryBlock(g.home,1,g.Language)!="","fleet survives factory loss");
        g.Command('1');Complete();
        Check(h.Lab==1&&Tech.Has(g.home.Mask,7),"rebuild starts at first tier");
        g.Command('1');Complete();g.Command('1');Complete();
        g.Study(g.home,8,true);
        Check(h.Lab==3&&Tech.Has(g.home.Mask,8)&&!g.OrderCampus(g.home,Purchase.Lab,false),"lab III and ceiling");
        g.PlanEconomy(false);
        Check(g.rival.HQ.Expansion==Purchase.Lab,"enemy builds laboratory");
        Complete(true);g.PlanEconomy(false);
        Check(g.rival.HQ.Lab==1&&g.rival.HQ.Expansion==Purchase.Works,"enemy builds factory second");

        g.Command('8');
        Check(h.Training.Count==0,"locked heavy cannot queue");
        g.Study(g.home,0,true);g.Study(g.home,1,true);
        Click(110,-160);
        Check(h.Training.SequenceEqual(new[]{Troop.Heavy}),"heavy selected from card");
        g.Command('5');g.Command('9');g.Command('4');
        Check(h.Training.SequenceEqual(new[]{Troop.Heavy,Troop.Engineer,east?Troop.Prism:Troop.Guard}),"three-place faction-specific queue");
        Click(666,-230);g.Command('X');
        Check(h.Training.Count==1,"undo in reverse order");
        int starting=g.InfantryUse(g.home),cash=g.TeamCredits;
        void Fall()
        {
            unit.Health=0;unit.Loss=LossKind.Ordinary;unit.DeadAt=g.Time;unit.WaveDelay=8;
            unit.LostInCabin=false;unit.Pilot=unit.Taken=false;
        }
        Fall();g.RefillSlot(unit);
        Check(g.HelpWindow(unit)>0&&g.InfantryUse(g.home)==starting&&g.TeamCredits==cash&&h.Training.Count==1,"casualty retains its slot while recoverable");
        g.ReturnBot(unit,g.lastEye,true);
        Check(unit.Alive&&g.TeamCredits==cash&&h.Training.Count==1&&Deployed(unit)==Troop.Guard,"field revive is free and keeps original class");
        int heavyCost=Army.Cost(Troop.Heavy);
        Check(heavyCost==230+160+330,"heavy includes both weapons");
        Fall();g.Time+=8.2;g.TeamCredits=heavyCost-1;g.RefillSlot(unit);
        Check(g.InfantryUse(g.home)==starting-1&&g.TeamCredits==heavyCost-1&&!unit.Alive&&h.Training.Count==1,"manual order waits for funding");
        g.Time+=1;g.TeamCredits=heavyCost;
        int steel=h.Metal;double power=g.home.Power;
        g.RefillSlot(unit);g.Time+=1;g.RefillSlot(unit);
        Check(unit.Alive&&Deployed(unit)==Troop.Heavy&&g.BotArmor(unit)==Plating.Heavy&&unit.WeaponId=="cyclone"&&unit.Tubes==3,"heavy returns with heavy loadout");
        Check(g.TeamCredits==0&&steel==h.Metal&&g.home.Power==power&&h.Training.Count==0&&g.InfantryUse(g.home)==starting+2,"one influence payment; heavy costs three slots");
        g.Command('3');Fall();g.Time+=9;g.TeamCredits=500;g.RefillSlot(unit);
        Check(!unit.Alive&&!h.ReplaceLosses&&g.TeamCredits==500,"manual-only mode respected");
        g.Command('3');g.Time+=1;
        int lineCost=Army.Cost(Troop.Line,g.home.Mask);
        Check(lineCost==80+25*Army.Charges(Troop.Line,g.home.Mask),"rifleman includes grenade supplies");
        g.TeamCredits=lineCost;
        Check(h.ReplacementAt<g.Time,"previous call cleared during casualty recovery");
        h.ReplacementAt=g.Time+.95;
        g.RefillSlot(unit);
        Check(!unit.Alive&&g.TeamCredits==lineCost,"shared replacement delay");
        g.Time+=1;g.TeamCredits=lineCost-1;g.RefillSlot(unit);
        Check(!unit.Alive&&g.TeamCredits==lineCost-1,"automatic fallback waits for grenade funding");
        g.Time+=1;g.TeamCredits=lineCost;g.RefillSlot(unit);
        Check(unit.Alive&&Deployed(unit)==Troop.Line&&g.TeamCredits==0,"automatic HQ may replace lost heavy with cheaper rifleman");
        Check(Math.Abs(h.ReplacementAt-g.Time-2.5)<.001,"two and a half seconds between replacements without flags");
        int cap=g.InfantryCap(g.home);g.home.Mask|=1<<3;
        Check(g.InfantryCap(g.home)==cap+5,"logistics opens three places and five weight points");
        Check(!Army.Open(Troop.Prism,false,0)&&Army.Open(Troop.Prism,true,0)&&Army.Kit(Troop.Prism,0,0)=="knife","Collective melee only");
        g.Command('J');Check(g.buildMode==0,"return from HQ to map");
        g.Command('N');g.Command('9');Check(g.buildMode==9,"salvage remains accessible");
        g.ResetSectors();
        Console.WriteLine($"PASS {run}, {count} base / army / capacity checks");
    }
    private static void CheckSmallOpening(Scene scene,bool east)
    {
        var g=new Combat(scene,true,new CombatPreferences(5,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var p=new Player(scene);
        g.RestartRound(p);
        var pair=g.Bots.Where(b=>b.IsCt==east).ToArray();
        var trio=g.Bots.Where(b=>b.IsCt!=east).ToArray();
        if(pair.Length!=2||pair.Count(b=>b.Role==3)!=1||pair.Count(b=>b.Role==0)!=1||
           trio.Length!=3||trio.Count(b=>b.Role==2)!=1||trio.Count(b=>b.Role==3)!=1||
           g.InfantryUse(g.home)!=3||g.InfantryUse(g.rival)!=5)
            throw new InvalidOperationException("Two-bot opening must keep its weight and the opposing medic");
        for(int i=0;i<550&&g.home.HQ.Lab==0;i++)g.Advance(p,default,.08);
        if(g.home.HQ.Lab==0||g.Remaining>35)
            throw new InvalidOperationException("Small squad has no active lab on "+scene.Arena.Snow+" / "+east);
        Console.WriteLine($"PASS opening engineer / {scene.Arena.Snow} / {east} / lab {g.Remaining:F2}s");
    }
}
