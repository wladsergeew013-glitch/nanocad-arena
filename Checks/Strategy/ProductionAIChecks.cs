namespace CadDustLab;

public sealed partial class Combat
{
    private static int CheckProductionAI()
    {
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})CheckReserveNode(scene,east);
            foreach(bool east in new[]{false,true})foreach(bool local in new[]{false,true})
                Range(scene,east==local,out _).TestProduction(east,local);
        }
        return 0;
    }

    private static void CheckReserveNode(Scene scene,bool east)
    {
        var g=Range(scene,east,out var p);
        const int node=Tech.FactoryReserve;
        g.autoEconomy=false;g.aiAt=g.incomeAt=1e6;
        g.home.HQ.Lab=2;g.home.Science=36;g.home.Mask=0;
        void Check(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Factory reserve / {scene.Arena.Name(g.Language)} east {east} / {message}");
        }
        bool Known()=>Tech.Has(g.home.Mask,node);
        void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.016);
        void Click(double x,double y)
        {
            g.Advance(p,new GameInput(Dx:x-g.pointer.X,Dy:g.pointer.Y-y,Fire:true){PointerScale=1},.016);
            Keys();
        }
        Check(Tech.Price(node)==36&&Tech.Previous(node)==6&&Tech.LabTier(node)==2&&
            Development[Array.IndexOf(Development,7)+1]==node&&RadioBank.Script(east).ContainsKey("tech"+node),"research rules");
        Check(CommandScreen.NodeAt(new(-612,165,0))==3&&CommandScreen.NodeAt(new(-602,144,0))==3&&
            CommandScreen.NodeAt(new(110,-49,0))==Tech.Autopilot&&
            CommandScreen.NodeAt(new(-507,-329,0))==Tech.InfluenceI&&CommandScreen.NodeAt(new(-198,-329,0))==Tech.InfluenceII,
            "tier columns and research hit targets");
        Keys('M','5','R');
        Check(g.treeOpen&&g.topic==node,"M -> 5 -> R");
        foreach(var lang in new[]{UiLanguage.English,UiLanguage.Russian})
        {
            var frame=scene.Render(g.Time,g.RenderCamera(p),g.Snapshot() with{Language=lang});
            Check(frame.Labels.Any(t=>t.Text==Tech.Topic(node,east,lang))&&frame.Labels.Any(t=>t.Text.Contains(lang.Pick("E у завода","E at factory")))&&
                frame.Labels.Count(t=>t.Text.Contains("90 "))>=2,"instructions "+lang);
        }
        Keys(13);Check(!Known(),"Battery required");
        g.home.Mask=1<<6;g.home.HQ.Lab=1;Keys(13);Check(!Known(),"lab II required");
        g.home.HQ.Lab=2;g.home.Science=35;Keys(13);Check(!Known(),"insufficient science");
        Keys('1');Check(g.topic!=node,"switch topic");
        Click(-198,-49);Check(g.topic==node&&!Known(),"inspect factory branch");
        g.home.Science=36;
        if(east)Keys(13);else Click(461,-293);
        Check(Known()&&g.home.Science<1,"research from keyboard or mouse");
        g.home.Science=36;Keys(13);
        Check(g.home.Science>=36&&g.home.Funds.Entries.Count(row=>row.Kind==Purchase.Study&&row.Item==node)==1,"one-time payment");
        Console.WriteLine($"PASS {scene.Arena.Name(g.Language)} east {east} / Factory reserve tree");
    }

    private void TestProduction(bool east,bool local)
    {
        int side=east?-1:1,tracked=east?4:2,walker=east?2:4,checks=0;
        var spot=Sector.Location(Sector.Control);
        var team=BaseFor(east);
        var other=BaseFor(!east);
        void Check(bool good,string message)
        {
            if(!good)throw new InvalidOperationException($"Production / {scene.Arena.Name(Language)} side {side} local {local} / {message}");
            checks++;
        }
        void Reset(int members=15)
        {
            StartIndustry(true);ResetSectors();Bots.Clear();cruiser=null;
            team=BaseFor(east);other=BaseFor(!east);
            lastEye=Strongholds.Approach(Side<0);
            for(int i=1;i<=members;i++)
                Bots.Add(new Bot{Id=i,IsCt=east,Enemy=!local,Eye=i==1?spot:Strongholds.Approach(east)});
            TeamCredits=enemyCredits=5000;factoryReady=1e6;
            team.Mask=(1<<Tech.Count)-1;
            team.HQ.Works=2;team.HQ.Lab=3;team.Generator=1;
            team.Power=350;team.Science=0;
        }
        Base Build(int model)
        {
            var list=team.Vehicles;
            int before=list.Count,cash=local?TeamCredits:enemyCredits;
            double power=team.Power;
            PlanEconomy(local);
            var built=list[^1];
            Check(list.Count==before+1&&built.Unit==model&&built.Hull==HullCapacity(model),
                $"expected model {model}, got {built.Unit} / {before} -> {list.Count}");
            Check((local?TeamCredits:enemyCredits)==cash-Prices[6+model]&&team.Power==power-Energy[6+model]&&
                team.Funds.Entries[0] is {Kind:Purchase.Vehicle,Staff:true},"one factory debit");
            var cap=LimitsFor(team);
            Check(cap.Ground<=cap.GroundMax&&cap.Air<=cap.AirMax&&
                list.Select(v=>v.VehicleId).Distinct().Count()==list.Count,"capacity and unique identities");
            Time+=6;
            CrewTick(built,.025);
            Check(built.Autonomous||built.Pickup!=null||built.Driver!=null||built.ReservedUntil>Time,
                "new vehicle has a crew assignment or an explicit hold");
            return built;
        }
        Reset(3);
        Check(ProductionChoice(team,east)==0,"keep infantry in a small force");
        Reset(6);
        Build(walker);
        Check(ProductionChoice(team,east)==0,"ordinary patrol already staffed");
        cruiser=new CruiserView(++strikeSerial,-side,0,spot,Time,CruiserView.Armor);
        Check(Build(3).Module==3&&ProductionChoice(team,east)==0,"one urgent counter to a late cruiser");
        Reset();
        team.Mask&=~(1<<Tech.Autopilot);
        foreach(var member in Bots)member.Role=3;
        Check((ProductionChoice(team,east)!=0)==east,"do not divert engineers to an uncrewed vehicle");
        Reset();
        team.HQ.Works=0;
        Check(ProductionChoice(team,east)==0,"factory destroyed");
        team.HQ.Works=2;team.Power=19;
        Check(ProductionChoice(team,east)==0,"insufficient power");
        team.Power=350;
        other.Unit=tracked;other.Hull=HullCapacity(tracked);
        Check(!Intel(other.Position,east)&&ProductionChoice(team,east)==walker,"no knowledge beyond recon");
        other.Position=spot;
        team.Power=Energy[7];
        Check(ProductionChoice(team,east)==0,"save charge for a heavy counter");
        team.Power=350;
        var first=Build(tracked);
        Check(first.Module==2&&first.GearSet.Main.Grade==3&&first.GearSet.Armor.Kind==2,"heavy counter");
        var rig=first.GearSet;
        _=new Base(other.HQ){Unit=walker,Hull=HullCapacity(walker),Position=spot+new V(180,0,0)};
        var second=Build(tracked);
        Check(second!=first&&second.Module==2&&first.GearSet==rig&&second.Position!=first.Position,
            "produce a second heavy without replacing the first");

        Reset();
        other.Unit=3;other.Hull=HullCapacity(3);
        other.Position=other.Position with{Z=FlightRules.Ceiling};
        Check(ProductionChoice(team,east)!=3,"hidden aircraft");
        other.Position=spot with{Z=FlightRules.Ceiling};
        var interceptor=Build(3);
        Check(interceptor.Module==3&&interceptor.GearSet.Left.Kind==1&&interceptor.GearSet.Right.Kind==2,
            "interceptor retains ground support");
        cruiser=new CruiserView(++strikeSerial,-side,0,new V(4090,-1444,64.03),Time,CruiserView.Armor);
        Check(Build(3).Module==3,"second interceptor against cruiser on both maps");
        _=new Base(other.HQ){Unit=3,Hull=HullCapacity(3),Position=other.Position+new V(180,0,0)};
        int income=PayProduction(side,team.HQ);
        if(local)TeamCredits+=income;else enemyCredits+=income;
        Check(Build(3).Module==3,"third interceptor for second visible aircraft");
        var limits=LimitsFor(team);
        Check(limits.Air==limits.AirMax&&limits.Ground==Seats(1,east)&&ProductionChoice(team,east)!=3,
            "full aircraft pool leaves ground capacity untouched");

        Reset();
        team.HQ.Works=1;team.Mask&=~(1<<8);
        cruiser=new CruiserView(++strikeSerial,-side,0,spot,Time,CruiserView.Armor);
        Check(Build(1).GearSet.Left.Kind==3&&team.Unit==1,"ground Zenith when hangar unavailable");

        Reset();
        for(int i=0;i<4;i++)Bots.Add(new Bot{Id=30+i,Enemy=local,IsCt=!east,Eye=spot+new V(0,40*i,0)});
        team.HQ.Works=1;team.Mask=1<<6;
        Check(ProductionChoice(team,east)==0,"save room for first armoured chassis");
        team.Mask|=1<<7;
        var support=Build(walker);
        Check((east?support.Module==1:support.GearSet.Right.Kind==1)&&support.GearSet.Left.Grade==2,
            "anti-infantry escort at tier II");
        team.Mask|=1<<8;team.HQ.Works=2;team.Power=Energy[9]-1;
        Check(ProductionChoice(team,east)==0,"hold out for air support");
        team.Power=Energy[9];
        Check(ProductionChoice(team,east)==3,"launch when the hangar fully charges");
        Reset();
        int flagship=Titan.Model(east);
        var guard=Build(walker);
        Check(guard.Unit==walker,"armoured escort before a superheavy");
        if(local)TeamCredits=5000;else enemyCredits=5000;
        var flagshipUnit=Build(flagship);
        Check(flagshipUnit.GearSet==Titan.Outfitting&&LimitsFor(team).Ground==Seats(1,east)+Seats(walker,east)+6,
            "factory equips one superheavy and accounts for its full weight");
        if(local)TeamCredits=5000;else enemyCredits=5000;
        Check(ProductionChoice(team,east)!=flagship,"no second superheavy");
        Reset();
        team.AlertUntil=Time+5;
        Check(Build(walker).GearSet.Armed,"defend the factory");
        Reset();
        sectors[Sector.Control]=new Sector(Sector.Control,-side,-side,false){Hull=200};
        Check(Build(tracked).Module==2,"siege gun for a spotted sentry");

        if(local)
        {
            Reset();
            team.Funds.Cash=5000;
            Check(ProductionChoice(team,east)==0,"respect delegated reserves");
            team.Funds.Cash=0;
            cruiser=new CruiserView(++strikeSerial,-side,0,spot,Time,CruiserView.Armor);
            var template=new Rig(new(1,1),default,default,default,new(2,1));
            team.HQ.Equipment[1].Spec=template;
            QueueVehicle(1,Delivery.Reserve);
            Check(ProductionChoice(team,east)==0,"priority order");
            var held=Build(1);
            Check(held.ReservedUntil>Time&&team.Order==0&&held.GearSet==template.WithTech(1,east,team.Mask),
                "deliver ordered duplicate unchanged despite air threat");
            Reset();
            QueueVehicle(3,Delivery.Crew);
            var original=Build(3);
            OpenCommand();garageOpen=true;ViewVehicle(3,original);choice=1;
            ConfirmEquipment();CloseMenu();
            var saved=team.HQ.Equipment[3].Spec;
            Check(saved.Main.Kind==1&&original.GearSet==saved,"edit an existing aircraft in the workshop");
            cruiser=new CruiserView(++strikeSerial,-side,0,spot,Time,CruiserView.Armor);
            var dedicated=Build(3);
            Check(dedicated.Module==3&&team.HQ.Equipment[3].Spec==saved&&original.GearSet==saved,
                "new automatic interceptor leaves workshop template untouched");
            team.Funds.Blocked=1<<(int)Purchase.Module;
            other.Unit=3;other.Position=spot with{Z=FlightRules.Ceiling};
            _=new Base(other.HQ){Unit=3,Hull=HullCapacity(3),Position=other.Position+new V(180,0,0)};
            TeamCredits=Math.Min(5000,TeamCredits+PayProduction(side,team.HQ));
            Check(Build(3).GearSet==saved&&dedicated.Module==3&&original.GearSet==saved,
                "disabled automatic fitting uses template without refitting earlier sibling");
            Reset();
            team.Funds.Blocked=1<<(int)Purchase.Module;
            cruiser=new CruiserView(++strikeSerial,-side,0,spot,Time,CruiserView.Armor);
            team.Power=Energy[7];
            Check(ProductionChoice(team,east)==0,"avoid ineffective scout when Zenith fitting is disabled");
            team.Power=350;cruiser=null;
            other.Unit=tracked;other.Position=spot;
            Check(Build(tracked).Module==0,"respect automatic module opt-out");
        }
        Console.WriteLine($"PASS {scene.Arena.Name(Language)} side {side} local {local} / {checks} fleet and factory checks");
    }
}
