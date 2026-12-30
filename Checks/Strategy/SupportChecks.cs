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
        Require(g.projecting&&g.clearPad&&!g.singleReady&&g.crates.Count==0&&g.TeamCredits==credits&&g.run==0,"select launcher drop before first kill "+g.problem);
        Input(27);
        Require(!g.projecting&&g.crates.Count==0&&g.TeamCredits==credits,"cancel before charge");
        Input('Q','1');g.nextShot=0;
        g.TeamCredits=CallRules.Price(1)-1;
        g.ConfirmPad();
        Require(g.projecting&&!g.clearPad&&g.crates.Count==0&&g.BudgetView().Launcher==0,"recheck funds at dispatch");
        g.TeamCredits=credits;
        g.Advance(p,new GameInput(Fire:true),0);
        credits-=CallRules.Price(1);
        Require(g.crates.Count==1&&!g.singleReady&&!g.projecting&&g.TeamCredits==credits&&g.Shots==0,"one debit on dispatch");
        var pod=g.crates.Single();
        Require(pod.Launcher&&pod.East==east&&pod.Source==0&&pod.Uses==1&&pod.Ready>g.Time,"correct faction and payload");
        var home=p.Eye;
        p.Place(scene,pod.Ground+new V(0,-62,64));
        Input('E');
        Require(!g.singleReady&&g.crates.Count==1,"cannot take airborne launcher");
        g.Time=pod.Ready+.5;
        var scavenger=new Bot{Id=9,IsCt=east,Health=100,WeaponId="ak47",ReserveAmmo=0,Eye=p.Eye};
        g.FieldSupport(scavenger);
        Require(!g.AwaitTube(scavenger)&&!scavenger.HasTube&&g.crates.Count==1,"commander pod protected");
        g.crates[0]=pod with{East=!east};
        Input('E');
        Require(!g.singleReady&&g.crates.Count==1,"hostile pod locked");
        g.crates[0]=pod;
        Input('E');
        Require(g.singleReady&&g.tubeCarried&&g.crates.Count==0&&g.TeamCredits==credits,"physical pickup");
        Input(27);Input('Q');
        Require(!g.singleReady&&g.tubeCarried&&g.TeamCredits==credits,"stowed, no loss");
        g.TeamCredits=0;
        Input('Q','1');
        Require(g.singleReady&&g.Fire(p.Camera)&&g.TeamCredits==0&&g.Shots==1&&!g.tubeCarried,"no second debit, stowed despite cooldown");
        g.TeamCredits=credits;
        p.Place(scene,home);p.Look(0,164);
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
        Require(g.CallView() is {Run:7,Strikes:1,Cruisers:1}&&CallRules.Progress(g.run)==0,"wrap without losing rewards");
        for(int i=8;i<=21;i++)
        {
            g.Earn(null);
            var view=g.CallView();
            Require(view.Run==i&&view.Strikes==(i+2)/7&&view.Cruisers==i/7,"repeated milestone "+i);
            Require(CallRules.Until(i,5)==(4-i%7+7)%7+1&&g.Radar(east).Online,"countdown and recon "+i);
        }
        for(int i=4;i<=14;i++)g.Earn(ally);
        Require(ally.Stock.Strikes==2&&ally.Stock.Cruisers==2&&ally.Streak==14,"independent AI bank");
        g.stock.Spend(CallRules.CruiserPass);g.stock.Spend(CallRules.StrikePass);
        Require(g.CallView() is {Strikes:2,Cruisers:2}&&g.tickets==(CallRules.StrikePass|CallRules.CruiserPass),"one charge at a time");
        credits=g.TeamCredits;
        g.EndRun();g.CheckRadar();
        Require(g.CallView() is {Run:0,Strikes:0,Cruisers:0},"death clears stock");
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
