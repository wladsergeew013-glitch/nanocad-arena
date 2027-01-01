namespace CadDustLab;

public sealed partial class Combat
{
    private bool trialCollectiveFlanks;
    private bool trialKeepGunner;

    // Match the desktop duel runner. With no arguments only the fast checks run.
    static int Main(string[] args)
    {
        if(args.Length==2&&args[0]=="--placement-check")return CheckPads(args[1]);
        if(args.Length==1&&args[0]=="--support-check")return CheckSupport();
        if(args.Length==1&&args[0]=="--cruiser-check")return CheckCruisers();
        if(args.Length>0&&args[0]=="--route-audit")return RouteAudit(args);
        if(args.Length==1&&args[0]=="--breach-check")return CheckBreaches();
        if(args.Length==1&&args[0]=="--stationary-traffic")return CheckStationaryTraffic();
        if(args.Length==1&&args[0]=="--factory-reserve")return CheckFactoryReserve();
        if(args.Length==1&&args[0]=="--field-repair")return CheckFieldRepairs();
        if(args.Length==1&&args[0]=="--twin-targets")return CheckTwinTargets();
        if(args.Length==1&&args[0]=="--module-tech")return CheckModuleTech();
        if(args.Length==1&&args[0]=="--series-check")return CheckSeriesProduction();
        if(args.Length==1&&args[0]=="--extractor-check")return CheckExtractors();
        if(args.Length==1&&args[0]=="--extractor-traffic")return CheckExtractorTraffic();
        if(args.Length==1&&args[0]=="--production-ai")return CheckProductionAI();
        if(args.Length==1&&args[0]=="--port-layout-check")return CheckPortLayout();
        if(args.Length==1&&args[0]=="--winter-layout-check")return CheckWinterLayout();
        if(args.Length==1&&args[0]=="--ruin-traffic")return RuinTraffic();
        if(args.Length==1&&args[0]=="--flight-check")return FlightChecks();
        if(args.Length==1&&args[0]=="--visibility-check")return CheckVisibility();
        if(args.Length==2&&args[0]=="--wall-check"){WallReview.Run(args[1]);return 0;}
        if(args.Length==1&&args[0]=="--support-fire")return SupportFire();
        if(args.Length==1&&args[0]=="--column-check")return ColumnChecks();
        if(args.Length==1&&args[0]=="--crowd-check")return CrowdChecks();
        if(args.Length==1&&args[0]=="--armor-check")return ArmorTests();
        if(args.Length==1&&args[0]=="--grenade-tactics")return CheckFieldTactics();
        if(args.Length==1&&args[0]=="--room-fire-check")return CheckRoomFire();
        if(args.Length==1&&args[0]=="--controls-check"){CheckMatchPresets();CheckWeaponHand();return 0;}
        if(args.Length==1&&args[0]=="--direct-fire-check")return CheckDirectFire();
        if(args.Length==1&&args[0]=="--trajectory-check")return CheckTrajectories();
        if(args.Length==1&&args[0]=="--arsenal-check")return CheckArsenal();
        if(args.Length>0&&args[0]=="--front-report")return FrontReport(args);
        if(args.Length==1&&args[0]=="--front-check")return CheckFront();
        if(args.Length==1&&args[0]=="--field-check")
        {
            foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
            {
                var scene=Scene.Load(map);
                foreach(bool east in new[]{false,true})
                {
                    CheckCompound(scene,east);
                    CheckMapIcons(scene,east);
                    CheckFieldWorks(scene,east);
                }
            }
            return 0;
        }
        if(args.Length==1&&args[0]=="--movement-check")return Scene.CheckMovement();
        if(args.Length==1&&args[0]=="--projection-check")return ProjectionCheck.Run();
        if(args.Length==1&&args[0]=="--formation-check")return CheckFormation();
        if(args.Length==1&&args[0]=="--support-sample")
        {
            SupportSample();
            return 0;
        }
        if((args.Length==2||args.Length==3&&args[2] is "--collective-flanks" or "--gate-relief" or "--keep-gunner")&&int.TryParse(args[1],out int seed))
        {
            StrategyTest(args[0],true,false,seed,g=>{
                g.trialCollectiveFlanks=args.Length==3&&args[2]=="--collective-flanks";
                g.trialGateRelief=args.Length==3&&args[2]=="--gate-relief";
                g.trialKeepGunner=args.Length==3&&args[2]=="--keep-gunner";
            });
            return 0;
        }
        if(args.Length!=0){Console.Error.WriteLine("Strategy [--route-audit DIRECTORY port|snow SIZE SECONDS [SEED] | --breach-check | --stationary-traffic | --factory-reserve | --field-repair | --twin-targets | --module-tech | --series-check | --extractor-check | --extractor-traffic | --production-ai | --port-layout-check | --winter-layout-check | --ruin-traffic | --flight-check | --visibility-check | --wall-check DIRECTORY | --cruiser-check | --support-check | --field-check | --placement-check DIRECTORY | --armor-check | --support-fire | --grenade-tactics | --room-fire-check | --controls-check | --direct-fire-check | --trajectory-check | --arsenal-check | --formation-check | --support-sample | NEW_DIRECTORY SEED [--collective-flanks|--gate-relief|--keep-gunner]]");return 2;}
        CheckMatchPresets();
        CheckReliefSurvey();
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                CheckFlanks(scene,east);
                CheckWaves(scene,east,false);
                CheckWaves(scene,east,true);
                CheckRecovery(scene,east);
                CheckSites(scene,east);
                CheckGates(scene,east);
                CheckRelief(scene,east);
                CheckSupportDetail(scene,east);
                CheckGunner(scene,east);
                CheckCompound(scene,east);
                CheckMapIcons(scene,east);
                CheckAssault(scene,east);
                CheckFieldWorks(scene,east);
                CheckSalvage(scene,east);
                CheckCampus(scene,east);
                CheckSmallOpening(scene,east);
                CheckCampaign(scene,east);
                CheckEnemyTuning(scene,east);
                CheckCommander(scene,east);
                CheckOutpost(scene,east,true);
                CheckOutpost(scene,east,false);
            }
        }
        Console.WriteLine("PASS flanks, returns, care, repairs, construction, budgets, gates, squads, map input, assault, vehicle support, stations, gunports and withdrawal / both maps and factions");
        return 0;
    }

    static void CheckGunner(Scene scene,bool east)
    {
        foreach(bool trial in new[]{false,true})
        {
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
            g.RestartRound(new Player(scene),true);
            g.Bots.Clear();
            g.trialKeepGunner=trial;
            for(int i=1;i<=5;i++)
            {
                var member=new Bot{Id=i,IsCt=east};
                g.Bots.Add(member);
                g.JoinSquad(member);
                bool prism=east&&i>=(trial?5:4);
                if(g.Scout(g.Bots[0])!=prism||g.Bots.Count(g.Scout)!=(prism?1:0)||
                    g.Bots[0].Role!=0||i==5&&member.Role!=0)
                    throw new InvalidOperationException($"Assault slot / {east} / {i} / {trial}");
            }
        }
    }

    static void CheckFlanks(Scene scene,bool east)
    {
        var g=new Combat(scene,true);
        g.RestartRound(new Player(scene));
        g.Health=0;
        g.Bots.Clear();
        int side=east?-1:1;
        // A, D and E must be ignored. B and C are safe, F is contested, G is hostile.
        for(int i=0;i<7;i++)g.sectors[i]=new(i,i==6?-side:side,i==6?-side:side,i==5);
        var plant=Sector.Location(4);
        g.factory=plant;
        var rear=Strongholds.Rear(east);
        void Add(int hp,bool pilot=false,bool taken=false) =>
            g.Bots.Add(new Bot{IsCt=east,Health=hp,Pilot=pilot,Taken=taken,Eye=rear});
        Add(65);Add(66);Add(0);Add(12,pilot:true);Add(10,taken:true);
        var enemy=new Bot{IsCt=!east,Eye=Sector.Location(6),Health=30};
        g.Bots.Add(enemy);
        var survey=new FrontSurvey(east);
        using var buffer=new MemoryStream();
        using var writer=new StreamWriter(buffer);
        string prefix="test\t4\tT\t16044";
        void Flush(int phase,string expected)
        {
            survey.Write(StreamWriter.Null,writer,prefix,phase);
            writer.Flush();
            string actual=System.Text.Encoding.UTF8.GetString(buffer.ToArray()).TrimEnd();
            if(actual!=expected)throw new InvalidOperationException($"Expected [{expected}], got [{actual}]");
            buffer.SetLength(0);
        }
        string start=prefix+(east?"\tE":"\tW");
        Flush(0,"");
        survey.Step(g);
        enemy.Eye=Sector.Location(1); // B unsafe despite nominal ownership.
        survey.Step(g);
        Flush(0,start+"\t0\t2\t6\t3\t2\t4\t2\t"+(east?2:0));
        enemy.Eye=plant;
        g.sectors[1]=g.sectors[1] with {Contested=true};
        g.sectors[2]=g.sectors[2] with {Owner=0};
        survey.Step(g);
        Flush(180,start+"\t180\t1\t2\t0\t0\t2\t1\t0");
        g.factory=null;
        g.Bots.Clear();
        survey.Step(g);
        Flush(690,start+"\t690\t1\t2\t0\t0\t0\t0\t0");
    }
}
