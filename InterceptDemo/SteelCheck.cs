namespace CadDustLab;
public sealed partial class Combat
{
    internal static void SteelCheck(Action<string,Frame> save)
    {
        static void Test(bool pass,string step){if(!pass)throw new InvalidOperationException("Steel / "+step);}
        foreach(bool east in new[]{false,true})
        {
            Test(RadioVoice.CachedLine(RadioBank.Cue(east,"plant0"),east,UiLanguage.Russian)?.Length>5000,"offline voice");
            Test(RadioVoice.Synthesize(RadioBank.Cue(east,"plant0"),east,UiLanguage.Russian).Levels.Max()>.25,"radio envelope");
        }
        var scene=Scene.Load(ArenaDefinition.Port);
        var p=new Player(scene);
        var g=new Combat(scene,true){PlayerTeam=Team.CT};
        g.BalanceBots();g.RestartRound(p);
        var lobby=new ModelMenu(MatchPlan.From(scene,g,true),g.MaxBots,false);
        using(var source=typeof(Combat).Assembly.GetManifestResourceStream("Art.advisors")!)
        using(var strips=typeof(Combat).Assembly.GetManifestResourceStream("Intercept.advisors.mesh")!)
        {
            Span<byte> expected=stackalloc byte[32];
            strips.ReadExactly(expected);
            Test(expected.SequenceEqual(System.Security.Cryptography.SHA256.HashData(source)),
                "Rebuild advisor portraits with tools/bake-portraits.ps1");
        }
        var conquest=lobby.Draw(true);
        save("model-menu",conquest);
        Test(lobby.Read(new(Dx:125,Dy:-394,Fire:true))==MenuChoice.Network&&!lobby.Draft.Map.Demolition,"room button");
        save("model-network",lobby.Draw(true));
        lobby=new ModelMenu(MatchPlan.From(scene,g,true),g.MaxBots,false);
        Test(lobby.Read(new(Actions:new[]{0x26,13}))==MenuChoice.Network,"room keyboard");
        lobby=new ModelMenu(MatchPlan.From(scene,g,true),g.MaxBots,false);
        Test(lobby.Read(new(Actions:new int[]{'3','4','6','7'}))==MenuChoice.Edit&&lobby.Draft.Map.Demolition&&
            lobby.Draft.RoundLimit==9&&!lobby.Draft.SwitchSides&&lobby.Draft.TeamSettings.Side==Team.T,"model setup");
        var bomb=lobby.Draw(true);
        Test(conquest.Polygons.Count>bomb.Polygons.Count+1000,"Conquest portraits / demolition badges");
        save("model-bomb",bomb);
        Test(lobby.Read(new(Actions:new int[]{27}))==MenuChoice.Cancel&&g.PlayerTeam==Team.CT,"lobby cancel");
        lobby=new ModelMenu(MatchPlan.From(scene,g,true),g.MaxBots,false);
        Test(lobby.Read(new(Dx:-541,Dy:-98,Fire:true))==MenuChoice.Edit&&lobby.Draft.Map.Snow,"snow map click");
        Test(lobby.Read(new(Actions:new int[]{13}))==MenuChoice.Start,"lobby enter");
        void Key(params char[] keys)=>g.Step(.025,p,new(Actions:keys.Select(k=>(int)k).ToArray()));
        void Shot(string name)
        {
            var view=g.Snapshot() with{Freeze=0,Notice=""};
            save(name,scene.Render(g.Time,p.Camera,view));
        }
        Shot("platform");
        var machineKit=g.Snapshot() with{Freeze=0,Notice="",Weapon=Kits["usp"]};
        save("platform-short",scene.Render(g.Time,p.Camera,machineKit));
        Key('B','8');Shot("robot-kits");g.CloseMenu();
        Key('B','8','7');Test(!g.Infiltrator,"XP gate");g.CloseMenu();g.Train(70);
        Key('B','8','7');Test(g.Infiltrator&&g.Armor==50&&g.Weapon.Shape=="knife"&&g.Menu==0&&!g.suitOpen,"select chassis");
        Shot("prism-shop");
        Key('2');Test(g.edgeKit==1&&!g.MenuOpen,"lance");
        g.Time=g.freezeEnds+1;
        Key('Z');g.Time+=.54;Test(g.Veil>.98&&g.SpotPlayer(p.Eye)&&!g.SpotPlayer(p.Eye+new V(300,0,0)),"near/far");
        Shot("prism-veil");Key('Q','4','G','X','F');Test(g.Pulse==null&&g.Weapon.Shape=="knife"&&!g.Driving&&g.primary=="galil","melee only");
        Test(g.Fire(p.Camera)&&g.Veil==0&&g.trails.Count==0,"break on attack");
        Key('Z');Test(g.veilEnd<=g.Time,"lockout");
        Key('3');Test(g.edgeKit==2,"cleaver");Shot("prism-cleaver");
        Key('1');g.Time+=.4;Test(g.edgeKit==0,"blades");Shot("prism-blades");
        g.HurtPlayer(1000,p);g.ReturnPlayer(p,p.Eye,false);
        Test(g.Weapon.Id=="knife"&&g.Infiltrator,"respawn");
        Key('B','8','2','B');Test(!g.Infiltrator&&g.Weapon.Id=="galil","retained kit");
        g.arrivals.Clear();
        var line=new CameraPose(new V(850,-363,48),0,-.076);
        var baseView=g.Snapshot() with{Freeze=0,Hidden=true,Notice="",PlayerEye=line.Eye,PlayerYaw=0,Field=Orders.Empty,Menu=-1};
        var figures=new[]{0,3,2}.Select((t,i)=>new ActorView(i+1,new V(788+i*62,-256,64.03),true,.025,0,false)
            {Kit=t==3?"knife":"galil",Heading=Math.PI+(i-1)*.54,Suit=t,Life=100,Job=t==3?"Призма":t==2?"Тяжёлый":"Штурмовик"}).ToArray();
        void Line(string name,double amount)
        {
            figures[1]=figures[1] with{Veil=amount};
            save(name,scene.Render(g.Time,line,baseView with{Actors=figures}));
        }
        var all=new[]{0,1,2,3}.Select((t,i)=>figures[0] with{Id=i+1,Eye=new V(745+i*70,-256,64.03),
            Kit=t==3?"knife":"galil",Heading=Math.PI+(i-1.5)*.24,Suit=t}).ToArray();
        var wide=line with{Eye=new V(850,-420,52),Pitch=-.055};
        scene.HideInterface=true;
        save("chassis",scene.Render(g.Time,wide,baseView with{Actors=all,PlayerEye=wide.Eye}));
        scene.HideInterface=false;
        Line("prism",0);Line("prism-shift",.57);Line("prism-cloak",1);
        var one=figures[1] with{Veil=0,Heading=Math.PI-.38};
        var portrait=line with{Eye=new V(850,-345,43),Pitch=-.045};
        save("infiltrator",scene.Render(g.Time,portrait,baseView with{Actors=new[]{one},PlayerEye=portrait.Eye}));
        var human=new Combat(scene,true);human.RestartRound(p);
        human.xp=250;human.Handle('B');human.Handle('8');human.Handle('7');Test(!human.Infiltrator&&human.suit==1,"machines only");
        foreach(bool east in new[]{false,true})
        {
            var fleet=new Combat(scene,true){PlayerTeam=east?Team.CT:Team.T};
            fleet.BalanceBots();fleet.RestartRound(p);
            fleet.autoEconomy=false;fleet.TeamCredits=5000;fleet.home.Power=350;fleet.home.Generator=2;fleet.home.Mask=(1<<9)-1;
            fleet.home.HQ.Works=2;
            foreach(int type in new[]{2,3})
            {
                fleet.RequestVehicle(6+type);
                Test(fleet.home.Unit==type,"production "+type+" "+east+" "+fleet.Snapshot().Notice);
            }
            // Advanced production now has ten ground seats. A second scout
            // puts the walker one seat over capacity on both sides.
            fleet.RequestVehicle(7);
            Test(fleet.home.Vehicles.Count(v=>v.Unit==1)==2,"production of second scout");
            fleet.TeamCredits=5000;
            var cash=fleet.TeamCredits;
            double power=fleet.home.Power;
            Test(!fleet.LimitsFor(fleet.home).Fits(4),"walker would exceed ground capacity");
            fleet.RequestVehicle(10);
            Test(fleet.TeamCredits==cash&&fleet.home.Power==power&&fleet.home.Vehicles.Count==4&&
                fleet.home.Vehicles.All(x=>x.Hull==HullCapacity(x.Unit)),"reject walker over ground capacity");
            foreach(int type in new[]{3,2,4})
            {
                if(type==4)
                {
                    var first=fleet.home.Vehicles.First(w=>w.Unit==2);
                    fleet.HitUnit(first,500,false);
                    fleet.RequestVehicle(10);
                    Test(fleet.home.Unit==4&&first.Unit==0&&fleet.LimitsFor(fleet.home).Ground<=fleet.LimitsFor(fleet.home).GroundMax,"replace a lost vehicle within the limit");
                }
                var place=fleet.home.Vehicles.First(w=>w.Unit==type).Position;
                p.Place(scene,place,0);fleet.BoardOrExit(p);
                Test(fleet.Driving&&fleet.home.Unit==type,"enter "+type+" "+east);
                fleet.BoardOrExit(p);Test(!fleet.Driving,"exit "+type+" "+east);
            }
            var st=fleet.Snapshot() with{Freeze=0,Hidden=true,Notice="",Actors=Array.Empty<ActorView>(),BoardingTarget=null};
            var vehicle=st.Economy.Home with{Position=scene.GroundNear(new V(863,-173,64)),Course=-1.24};
            var cam=new CameraPose(new V(843,-420,68),0,.014);
            save(east?"monolith":"bastion",scene.Render(0,cam,st with{PlayerEye=cam.Eye,PlayerYaw=0,Economy=st.Economy with{Home=vehicle}}));
        }
        var map=Scene.Load(ArenaDefinition.Foundry);
        var demo=new Combat(map,true){RoundLimit=3};var a=new Player(map);demo.RestartRound(a);
        Test(demo.Bots.All(b=>Kits[b.WeaponId].Category==1&&b.Wallet==OpeningBudget)&&demo.Money==OpeningBudget,"opening budgets");
        Test(demo.BombView().Carrier==0,"charge");
        foreach(var shot in new[]{("casting",new V(1525,-1013,236),2.27,.20),("depot",new V(1493,2225,72),.16,.045)})
        {
            var cam=new CameraPose(shot.Item2,shot.Item3,shot.Item4);
            var shotState=demo.Snapshot() with{Time=4.2,PlayerEye=cam.Eye,PlayerYaw=cam.Yaw,Freeze=0,Notice="",Actors=Array.Empty<ActorView>()};
            save(shot.Item1,map.Render(4.2,cam,shotState));
        }
        demo.Handle('M');Test(demo.MapOpen,"workshop plan");
        var planState=demo.Snapshot() with{Freeze=0,Notice="",PlayerEye=a.Eye,PlayerYaw=a.Camera.Yaw};
        save("works",map.Render(0,a.Camera,planState));
        demo.Handle('M');Test(!demo.MapOpen,"close plan");
        var teamView=new CameraPose(new V(1536,-1090,216),Math.PI,-.058);
        var squads=all.Select((actor,i)=>actor with{IsCt=i>=2,Suit=1,Kit=i>=2?"usp":"glock",
           Heading=(i-1.5)*.27,Eye=new V(1452+i*56,-1253,232)}).ToArray();
        map.HideInterface=true;
        save("foundry-crews",map.Render(0,teamView,planState with{Field=Orders.Empty,Hidden=true,PlayerEye=teamView.Eye,Actors=squads}));
        foreach(var sample in new[]{("stair",new V(2814,245,65),Math.PI,.17),("bridge",new V(1536,-632,232),0,-.29),("under",new V(868,-402,64),1.53,.1)})
        {
            var c=new CameraPose(sample.Item2,sample.Item3,sample.Item4);
            save(sample.Item1,map.Render(3.9,c,planState with{Field=Orders.Empty,Hidden=true,PlayerEye=c.Eye,Actors=Array.Empty<ActorView>()}));
        }
        map.HideInterface=false;
        a.Place(map,BombSite.Area(0).Center);demo.Time=11;demo.HurtPlayer(999,a);demo.TrackCharge(a);
        Test(demo.looseCharge.HasValue,"drop");
        var ally=demo.Bots.First(b=>!b.IsCt);
        ally.Eye=a.Eye;demo.TrackCharge(a);
        Test(ally.Id==demo.carrier,"recover");
        demo.FinishRound(a,1);demo.RestartRound(a);
        Test(demo.PlayerTeam==Team.CT&&demo.CtWins==1&&demo.TWins==0&&demo.Money==OpeningBudget&&demo.BombView().Marker==null,"halftime");
        demo.FinishRound(a,-1);Test(demo.MatchComplete,"series");
    }
}
