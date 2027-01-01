using System.Reflection;
using CadDustLab;

internal static class SquadChecks
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    internal static void Run(string folder,Action<string,Frame> save)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"squad-check.txt"),false);
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(bool east in new[]{false,true})
        {
            string tag=(map.Snow?"snow":"port")+(east?"-east":"-west");
            var s=Scene.Load(map);
            var p=new Player(s);
            var g=new Combat(s,true);
            object HQ(bool own)=>typeof(Combat).GetField(own?"home":"rival",Flags)!.GetValue(g)!;
            void Prepare(int n)
            {
                p=new Player(s);g=new Combat(s,true);
                g.RestartRound(p,true);
                if(n!=g.BotCount)g.SetBotCount(n,p);
                if(east)g.ChangeTeam(Team.CT,p);
                foreach(var field in new[]{"planAt","aiAt"})typeof(Combat).GetField(field,Flags)!.SetValue(g,5000d);
                typeof(Combat).GetProperty("Time",Flags)!.SetValue(g,75.2d);
                foreach(bool own in new[]{true,false})
                {
                    var basis=HQ(own);
                    basis.GetType().GetProperty("Science",Flags)!.SetValue(basis,100d);
                    var campus=basis.GetType().GetField("HQ",Flags)!.GetValue(basis)!;
                    campus.GetType().GetField("Lab",Flags)!.SetValue(campus,3);
                }
            }
            void Check(bool valid,string rule)
            {
                if(!valid)throw new InvalidOperationException(tag+" / "+rule+" / "+g.Snapshot().Strength(east));
                report.WriteLine("OK "+tag+" / "+rule);
            }
            void Tick(bool tab=false,params int[] actions)=>g.Advance(p,new GameInput(Score:tab,Actions:actions),.025);
            void Study(bool own,int i)=>typeof(Combat).GetMethod("Study",Flags)!.Invoke(g,new object[]{HQ(own),i,own});
            void NextIntake()=>typeof(Combat).GetProperty("Time",Flags)!.SetValue(g,g.Time+6.1);
            Frame Shot(string key,CombatSnapshot frame)
            {
                var picture=s.Render(g.Time,g.RenderCamera(p),frame);
                Check(picture.Labels.Any(x=>x.Text==frame.MatchClock()||x.Text.EndsWith("  "+frame.MatchClock())),key+" shows the same match time");
                save("squad-"+tag+"-"+key,picture);
                return picture;
            }
            Prepare(9);
            {
                var guard=g.Bots.Single(b=>!b.Enemy&&b.Role==1);
                var foe=g.Bots.Single(b=>b.Enemy&&b.Role==1);
                int gate=east?3:0;
                var flags=(Sector[])typeof(Combat).GetField("sectors",Flags)!.GetValue(g)!;
                flags[gate]=new(gate,east?1:-1,east?1:-1,false);
                void Assign(Combat.Bot b)=>typeof(Combat).GetMethod("Decide",Flags)!.Invoke(g,new object[]{b});
                string Order(Combat.Bot b)
                {
                    var order=typeof(Combat).GetMethod("OrderFor",Flags)!.Invoke(g,new object[]{b})!;
                    return order.GetType().GetProperty("Task",Flags)!.GetValue(order)!.ToString()!;
                }
                Assign(guard);Assign(foe);
                Check(Order(guard)=="Retake"&&Order(foe)=="None","guard recovers home gate without sharing enemy orders");
                var f=Shot("relief",g.Snapshot() with{Score=true});
                Check(f.Labels.Any(x=>x.Text.EndsWith(" "+flags[gate].Name)),"squad board marks the assigned flag");
                guard.Priority=flags[1].Center;
                Assign(guard);
                Check(Order(guard)=="None"&&(V)typeof(Combat.Bot).GetField("Goal",Flags)!.GetValue(guard)! ==flags[1].Center,
                    "personal order overrides gate response");
                guard.Priority=null;
                var location=flags[gate].Center;
                guard.Eye=location+new V(east?290:-290,0,0);
                guard.LastKnown=location;guard.LastSeen=g.Time;
                Assign(guard);
                Check(Order(guard)=="Sweep"&&!flags[gate].Contains(
                    (V)typeof(Combat.Bot).GetField("Goal",Flags)!.GetValue(guard)!),"clear before entering");
                var assault=Shot("clear",g.Snapshot() with{Score=true});
                Check(assault.Labels.Any(l=>l.Text=="Зачистка "+flags[gate].Name),"Tab reports clearance at the gate");
                guard.Priority=flags[1].Center;
                if(!east)
                {
                    flags[1]=new(1,1,1,false);flags[2]=new(2,1,1,false);
                    V Exit()=>(V)typeof(Combat).GetMethod("ExitFor",Flags)!.Invoke(g,new object[]{guard})!;
                    Check((Exit()-Strongholds.Rear(false)).Length<420&&!flags[1].Contains(Exit()),"new infantry marches from HQ even on a forward order");
                    flags[1]=flags[1] with{Contested=true};
                    Check(!flags[1].Contains(Exit()),"disputed spawn excluded");
                }
            }
            Prepare(9);
            Check(g.Snapshot().Strength(east) is {Count:5,Start:5,Limit:5,Next:3},"opening size includes player");
            Check(g.Snapshot().Strength(!east) is {Count:5,Limit:5},"rival starts even");
            Tick(true);
            var initial=g.Snapshot();
            Check(initial.MatchClock()=="01:07"&&initial.Score,"elapsed time excludes opening wait");
            Shot("opening",initial);
            var roles=initial.Scores.Where(b=>b.IsCt==east).Select(b=>b.Class).ToArray();
            Check(roles.Contains(east?Specialty.Mechanic:Specialty.Medic)&&roles.Contains(Specialty.Engineer)&&
                roles.Contains(Specialty.Commander)&&roles.Contains(Specialty.Guard),"roles in opening formation");
            var medic=g.Bots.Single(b=>!b.Enemy&&b.Role==2);
            var protection=typeof(Combat).GetMethod("CrewSpecialist",Flags)!;
            bool Protected(Combat.Bot b)=>(bool)protection.Invoke(g,new object[]{b})!;
            Check(Protected(medic)&&Protected(g.Bots.Single(b=>!b.Enemy&&b.Role==3)),"preserve field specialists");
            Tick(false,'M');Tick(false,'5');Tick(true,'4');
            Check(g.Snapshot().Strength(east).Count==5&&g.Snapshot().Field.Tree,"Tab blocks commands beneath the board");
            Tick(false,'4');
            Check(g.Snapshot().Strength(east).Count==5,"previewing logistics does not recruit");
            Tick(false,13);
            var tree=g.Snapshot();
            Check(tree.Field.Tree&&tree.Strength(east) is {Count:6,Start:5,Limit:8,Next:18},"M 5 4 Enter opens three places and pays for one ally");
            Check(tree.Strength(!east).Count==5&&tree.Scores.Count(x=>x.Joining)==1,"one friendly recruit only");
            Shot("tree",tree);
            Tick(false,'4',13);
            Check(g.Snapshot().Strength(east).Count==6,"research cannot be bought twice");
            Tick(false,'0');
            Shot("map",g.Snapshot());
            Tick(true);Check(g.Snapshot().Score&&g.MapOpen,"Tab keeps map");
            Tick();Check(g.MapOpen&&!g.Snapshot().Score,"Tab release returns to map");
            Tick(false,'R');Shot("orders",g.Snapshot());
            NextIntake();Study(true,18);
            Check(g.Snapshot().Strength(east) is {Count:7,Limit:16,Next:19},"second intake and new ceiling");
            var roster=g.Bots.Select(b=>b.Role).ToArray();
            foreach(var member in g.Bots)typeof(Combat).GetMethod("AssignTask",Flags)!.Invoke(g,new object[]{member});
            Check(g.Bots.Select(b=>b.Role).SequenceEqual(roster),"a new order never changes specialty");
            g.ChangeTeam(east?Team.T:Team.CT,p);
            Check(g.Snapshot().Strength(east) is {Count:7,Start:5,Limit:16}&&g.Snapshot().Strength(!east) is {Count:5,Start:5,Limit:5},"handover preserves unequal research");
            g.ChangeTeam(east?Team.CT:Team.T,p);
            Check(g.Snapshot().Strength(east).Count==7&&g.Snapshot().Strength(!east).Count==5,"reverse handover");
            g.RestartRound(p,true);
            Check(g.Snapshot().MatchClock()=="00:00"&&g.Snapshot().Strength(east) is {Count:5,Next:3},"reset count and clock");
            Prepare(1);Study(true,3);Study(false,18);
            Check(g.Bots.Count==1&&g.Snapshot().Strength(east) is {Limit:1,Next:-1},"practice cap");
            Prepare(15);
            Study(true,18);Check(g.Snapshot().Strength(east).Limit==8,"reserve requires logistics");
            foreach(int topic in new[]{3,18}){NextIntake();foreach(bool ours in new[]{true,false})Study(ours,topic);}
            Check(g.Snapshot().Strength(east) is {Count:10,Start:8,Limit:19}&&g.Snapshot().Strength(!east).Count==10,"ordered research and ten current members");
            var helpers=g.Bots.Where(b=>!b.Enemy&&b.Role==2).ToArray();
            Check(helpers.Length>=2&&!Protected(helpers[0]),"additional medic may board");
            var driver=helpers[1];
            var home=HQ(true);
            home.GetType().GetField("Driver",Flags)!.SetValue(home,driver);
            driver.Pilot=true;
            Check(Protected(helpers[0]),"pilot is not counted as free medic");
            var pick=typeof(Combat).GetMethod("AvailableCrew",Flags)!;
            var at=helpers[0];var previous=at.Eye;
            var bay=(V)home.GetType().GetField("Position",Flags)!.GetValue(home)!;
            at.Eye=bay;
            var auto=pick.Invoke(g,new object[]{home,true}) as Combat.Bot;
            var named=pick.Invoke(g,new object[]{home,false}) as Combat.Bot;
            Check(auto!=null&&auto!=at&&auto.Role!=3&&named==at,"automatic crew respects last medic but manual assignment can use one");
            at.Eye=previous;
            var infantry=g.Bots.Where(b=>!b.Enemy&&b.Alive&&b.Role!=2).Take(2).ToArray();
            void Down(Combat.Bot b,bool critical)=>typeof(Combat).GetMethod("Damage",Flags)!.Invoke(g,
                new object?[]{b,500d,false,b.Eye,null,null,critical,null,null,null,null,null});
            Down(infantry[0],false);Down(infantry[1],true);Down(g.Bots.First(b=>b.Enemy),false);
            var board=g.Snapshot() with{Score=true};
            Check(board.Strength(east) is {Count:10,Foot:7,Pilots:1,Wounded:1,Returning:1},"exclusive duty buckets");
            Check(board.Strength(!east).Wounded==0&&board.Scores.All(a=>a.IsCt==east||a.Seconds==0&&!a.Joining),"no enemy aid deadlines");
            var image=Shot("full",board);
            Check(image.Labels.Any(l=>l.Text=="10 / 19")&&image.Labels.Count(l=>l.Text.StartsWith("#"))==19,"twenty rows visible");
            Shot("english",board with{Language=UiLanguage.English});
            home.GetType().GetField("Driver",Flags)!.SetValue(home,null);
            driver.Pilot=false;
            g.HurtPlayer(500,p);
            for(int i=0;i<56;i++)Tick();
            Check(g.Dead&&!g.MapOpen&&g.Snapshot().Strength(east).Wounded>0,"commander is counted on fall");
            Tick(false,'M');Check(g.MapOpen,"map on demand after fall");
            var deploy=Shot("deploy",g.Snapshot());
            Check(deploy.Labels.Count(l=>l.Text=="ВЫСАДКА   Штаб")==1,"one foreground marker for selected rear spawn");
            // Resolve the actual HQ callout on the frame where another site
            // is selected. Its own gold beacon then replaces the small tag.
            typeof(Combat).GetField("deployIndex",Flags)!.SetValue(g,1);
            var unselected=Shot("deploy-other",g.Snapshot());
            var tagLabel=unselected.Labels.Single(l=>l.Text=="ШТАБ"&&(l.Position.X>-370)==east&&
                l.Position.X<0&&l.Position.Y>=-247&&l.Position.Y<=211);
            var aim=tagLabel.Position+new V(tagLabel.Text.Length*5.2,6.5,-90)-g.Snapshot().Front.Pointer;
            g.Advance(p,new GameInput(Dx:aim.X,Dy:-aim.Y,Fire:true),.025);
            Tick();
            Check(g.Snapshot().Front.Selected==0&&!g.Snapshot().Field.Garage,"click on rendered HQ callout selects rear spawn");
        }
        // A genuine match with the default nine bots, both HQs on automatic.
        // Capture the board in play as well as deterministic layout fixtures.
        var scene=Scene.Load(ArenaDefinition.Port);
        var player=new Player(scene);
        var game=new Combat(scene,true);
        game.RestartRound(player,true);
        string demo=Path.Combine(folder,"squad-demo");
        game.RecordMatches("Benchmark",demo);
        bool seen=false;
        for(int i=0;i<5600&&!game.MatchComplete;i++)
        {
            game.Advance(player,game.Dead&&!game.MapOpen?new GameInput(Actions:new[]{(int)'M'}):game.Dead&&game.Snapshot().Support.Respawn<=0?
                new GameInput(Actions:new[]{13}):default,.05);
            if(i%20!=0)continue;
            var snap=game.Snapshot();
            foreach(bool ct in new[]{false,true})
            {
                var team=snap.Strength(ct);
                if(team.Start!=5||team.Limit is not (5 or 8 or 13 or 16 or 29 or 32 or 61 or 64)||team.Count<5||team.Count>team.Limit||
                   team.Pilots!=game.Bots.Count(b=>b.IsCt==ct&&b.Pilot))
                    throw new InvalidOperationException("Inconsistent live duty count");
            }
            if(!seen&&game.Bots.Count>=15&&snap.Strength(false).Pilots>0)
            {
                seen=true;
                save("squad-live",scene.Render(game.Time,game.RenderCamera(player),snap with{Score=true}));
                save("squad-live-map",scene.Render(game.Time,game.RenderCamera(player),
                    snap with{Field=snap.Field with{Open=true}}));
            }
        }
        game.EndRecording();
        if(game.Bots.Count<31||!seen)throw new InvalidOperationException("Missing HQ reinforcements or crew sample");
        report.WriteLine("OK automatic HQ growth and duty totals");
        Console.WriteLine("Squad checks passed.");
    }
}
