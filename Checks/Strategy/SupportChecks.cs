namespace CadDustLab;

public sealed partial class Combat
{
    // Run the desktop's real interaction sequences in the Linux test runner.
    // Rendering the frames also exercises geometry and localized menu text.
    private static int CheckSupport()
    {
        int frames=0;
        void Picture(string name,Frame frame)
        {
            if(frame.Polygons.Count==0||frame.Polygons.Any(p=>p.Points.Any(v=>!double.IsFinite(v.Length))))
                throw new InvalidOperationException("Invalid support frame "+name);
            frames++;
        }
        var root=Directory.CreateTempSubdirectory("Intercept-support-");
        try
        {
            using var report=new StreamWriter(Stream.Null);
            foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
            {
                var scene=Scene.Load(map);
                foreach(bool east in new[]{false,true})
                {
                    CheckCallEconomy(scene,east);
                    foreach(var lang in new[]{UiLanguage.Russian,UiLanguage.English})
                    {
                        var prefs=new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,lang,false);
                        var g=new Combat(scene,true,prefs);
                        g.AirSupportReview(new Player(scene),report,Picture);
                        if(lang==UiLanguage.Russian)new Combat(scene,true,prefs).SightReview(new Player(scene),report,Picture);
                    }
                    Console.WriteLine($"PASS support on {map.Name(UiLanguage.English)} / {(east?"east":"west")} / both languages");
                }
                if(!map.Snow)
                {
                    var game=new Combat(scene,true);
                    var player=new Player(scene);
                    game.RestartRound(player);
                    game.TestSupport(player,key=>Picture(key,scene.Render(game.Time,player.Camera,game.Snapshot())));
                }
            }
            CheckSupplies(root.FullName,Picture);
            Console.WriteLine($"PASS {frames} rendered support frames, supply, purchase, streak and sight checks");
            return 0;
        }
        finally{root.Delete(true);}
    }

    private static void CheckCallEconomy(Scene scene,bool east)
    {
        var g=Range(scene,east,out var p);
        int checks=0;
        void Require(bool good,string step)
        {
            checks++;
            if(!good)throw new InvalidOperationException($"Support / {scene.Arena.Name(UiLanguage.English)} east={east} #{checks} {step}");
        }
        g.Time=g.freezeEnds+54;
        g.TeamCredits=2400;
        g.planAt=g.aiAt=g.incomeAt=1e6;
        g.autoEconomy=false;
        p.Place(scene,new V(852,116,64.03));p.Look(0,164);
        void Input(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),0);
        Input();
        int credits=g.TeamCredits;
        Input('Q','1');
        Require(g.singleReady&&g.TeamCredits==credits&&g.run==0,"select launcher before first kill");
        Input('Q');
        Require(!g.singleReady&&g.TeamCredits==credits,"stow without charge");
        Input('Q','1');g.nextShot=0;
        g.TeamCredits=CallRules.Price(1)-1;
        Require(!g.Fire(p.Camera)&&g.roundsInFlight.Count==0&&!g.singleReady&&g.Shots==0,"recheck funds on trigger");
        g.TeamCredits=credits;
        Input('Q','1');
        Require(g.Fire(p.Camera)&&g.TeamCredits==credits-CallRules.Price(1)&&g.Shots==1,"one launch debit");
        Require(g.home.Funds.Entries[0] is {Kind:Purchase.Support,Item:1,Staff:false}&&g.BudgetView().Launcher>0,"receipt and timer");
        g.Time+=1;
        Input('Q','1');
        Require(g.callsOpen&&!g.singleReady,"cooldown blocks reuse");
        Input('2');
        Require(g.projecting&&g.clearPad,"independent station preview");
        credits=g.TeamCredits;
        g.TeamCredits=CallRules.Price(2)-1;
        g.ConfirmPad();
        Require(g.projecting&&!g.clearPad&&g.postsInPlay.Count==0&&g.TeamCredits==CallRules.Price(2)-1&&g.BudgetView().Station==0,
            "no lost influence or cooldown on failed confirmation");
        g.TeamCredits=credits;
        g.UpdateProjection(p.Camera);g.ConfirmPad();
        Require(g.postsInPlay.Count==1&&!g.projecting&&g.TeamCredits==credits-CallRules.Price(2),"successful retry");
        g.EndRun();
        Require(g.BudgetView().Station>0&&g.BudgetView().Launcher>0,"death cannot clear faction timers");

        var far=Strongholds.Core(!east)+SocketHeight;
        var ally=new Bot{Id=1,IsCt=east,Health=100,Eye=g.lastEye};
        g.Bots.Add(ally);
        for(int i=1;i<=2;i++)g.Earn(null);
        Require(g.tickets==0&&!g.Radar(east).Online&&!g.Intel(far,east),"no award at two");
        g.Earn(null);
        Require(g.Radar(east).Scanning&&g.Intel(far,east)&&!g.Intel(far,east,radar:false)&&
            !g.Radar(!east).Online&&g.Snapshot().Seen(far),"first sweep and independent ground observation");
        g.Time+=CallRules.ScanDuration;
        Require(!g.Radar(east).Scanning&&!g.Snapshot().Seen(far),"fog returns after sweep");
        for(int i=0;i<3;i++)g.Earn(ally);
        Require(!g.Radar(east).Scanning,"multiple observers share cycle");
        g.Time+=CallRules.ScanPeriod-CallRules.ScanDuration;
        Require(g.Radar(east).Scanning,"recurring sweep");
        g.Earn(null);g.Earn(null);
        Require(g.tickets==CallRules.StrikePass,"shared strike");
        g.Earn(null);g.Earn(null);
        Require(g.tickets==(CallRules.StrikePass|CallRules.CruiserPass),"one cruiser");
        credits=g.TeamCredits;
        g.EndRun();g.CheckRadar();
        Require(g.Radar(east).Online&&g.tickets==0&&g.TeamCredits==credits,"ally retains radar only");
        ally.Health=0;g.CheckRadar();
        Require(!g.Radar(east).Online&&!g.Intel(far,east),"last observer lost");

        ally.Health=100;g.TeamCredits=2400;
        Require(!g.PayCall(1,ally),"manual HQ veto");
        g.autoEconomy=true;g.home.Funds.Blocked=1<<(int)Purchase.Gear;
        Require(!g.PayCall(1,ally),"gear veto");
        g.home.Funds.Blocked=0;g.home.Funds.Cash=2250;
        Require(!g.PayCall(1,ally),"player reserve");
        g.home.Funds.Cash=0;g.TeamCredits=1699;
        Require(!g.PayCall(1,ally),"staff leaves recruitment funds");
        g.TeamCredits=2400;
        Require(g.PayCall(1,ally)&&g.TeamCredits==2400-CallRules.Price(1)&&!g.PayCall(2,ally)&&
            g.home.Funds.Entries[0].Staff,"team-wide staff clock and receipt");
        Require(east?!g.PayCall(3)&&!g.PayCall(4):g.PayCall(3)&&g.PayCall(4),"faction supply rules");
    }
}
