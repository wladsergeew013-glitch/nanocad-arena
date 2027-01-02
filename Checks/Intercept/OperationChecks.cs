using CadDustLab;

internal static class OperationChecks
{
    internal static void Run(Scene scene,Action<string,Frame>? save=null)
    {
        static void Check(bool success,string label)
        { if(!success)throw new InvalidOperationException("Operations: "+label); }
        var p=new Player(scene);
        var g=new Combat(scene,true);
        void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
        void Wait(int ticks){for(int i=0;i<ticks;i++)Keys();}
        CombatSnapshot State()=>g.Snapshot();
        Frame Current()=>scene.Render(g.Time,p.Camera,State());
        g.RestartRound(p);
        Check(State().Automatic&&State().Money==0&&State().Armor>0,"starting kit");
        Keys('M');
        Check(State().Field.Open,"M opens command");
        save?.Invoke("command",Current());
        // The apron still has its own marker, but it no longer opens a store.
        var apron=State();
        var apronView=apron.Field.View;
        V marker=apronView.Vehicle(apron.Economy.Home,apron.Sectors);
        Check((marker-apronView.Plot(Strongholds.Bay(false))).Length>=30&&
            (marker-apronView.Plot(Strongholds.Position(false))).Length>=32&&
            apron.Grid.All(c=>(marker-apronView.Plot(c.Point)).Length>=30),"parking, HQ and generator remain distinct");
        V delta=marker-apron.Front.Pointer;
        g.Advance(p,new GameInput(Dx:delta.X,Dy:-delta.Y,Fire:true){PointerScale=1},.025);
        Check(!State().Field.Garage,"mouse down may still begin a selection rectangle");
        Keys(); // A click ends on release.
        Check(State().Field.Open&&!State().Field.Garage,"parked icon stays on map");
        Keys('T','J','P','C');
        Wait(530);
        var state=State();
        Check(!state.Automatic&&!state.Field.Open&&state.Economy.Home.Generator==0&&state.Pilot.XP>0,"manual budget, passive XP");
        Check(state.Economy.Home.PilotId==0&&state.Economy.Home.Travel==0,"no driver, no movement");
        var node=state.Grid[0].Point;
        p.Place(scene,node+new V(100,0,0),-Math.PI/2);Keys();
        save?.Invoke("node",Current());
        Keys('E');
        void Work(int ticks){for(int i=0;i<ticks;i++)g.Advance(p,new GameInput{UseHeld=true},.025);}
        Work(236);
        Check(State().Grid[0].Tier==0&&State().Projects.Any(j=>j.Worker==0&&j.Progress>90),"physical build in progress");
        int gridBudget=State().Field.Budget;
        Work(6);
        Check(State().Grid[0].Tier==1&&gridBudget-State().Field.Budget==600,"build on foot "+State().Notice);
        p.Place(scene,Combat.Depot(false)+new V(86,0,64.03),-Math.PI/2);Keys();
        g.HurtPlayer(42,p);Keys();
        save?.Invoke("depot",Current());
        Keys('E');
        Check(g.Health==100&&g.Armor==state.Armor,"depot replenishes suit");
        p.Place(scene,Strongholds.Bay(false)+new V(72,0,0),-Math.PI/2);Keys();Keys('E');
        Check(!State().Field.Garage,"no invisible factory on the starter apron");
        int saved=g.TeamCredits;
        Keys('M','V','7','8','9');
        Check(State().Field.Open&&!State().Field.Garage&&g.TeamCredits==saved&&State().ProductionGoal==0,"no order from map");
        save?.Invoke("garage",Current());
        Keys('C','B','V');
        Check(!State().Field.Garage&&g.TeamCredits==saved,"no order from store");
        g.CloseMenu();
        state=State();
        Keys('H','8','2');
        var swapped=State();
        Check(swapped.PlayerTeam==Team.CT&&swapped.Time>=state.Time&&swapped.Round==state.Round&&swapped.Freeze==0&&
            swapped.Grid[0]==state.Grid[0]&&swapped.Economy.Rival.Mask==state.Economy.Home.Mask&&swapped.Pilot.XP==state.Pilot.XP,
            "team switch keeps clock, grid, tech, progress");
        g.HurtPlayer(10000,p);Wait(66);
        Check(g.Dead&&!g.MapOpen,"field camera after death");
        Keys('M');
        Check(g.Dead&&g.MapOpen,"deployment map");
        Keys('H','8','1');
        Check(g.PlayerTeam==Team.T&&g.Dead&&g.MapOpen&&State().Freeze==0,"switch from deployment without free respawn");
        Console.WriteLine("Map, supply, budget, XP, garage and faction handover passed.");
        void Enter(bool east)
        {
            g.CloseMenu();
            for(int i=0;i<5000&&State().Economy.Home.Campus.Works==0;i++)
            {
                foreach(var unit in g.Bots)if(unit.Enemy&&unit.Alive)unit.Eye=unit.Home;
                Keys();
            }
            Check(State().Economy.Home.Campus.Works>0,"engineer has built a factory");
            p.Place(scene,Combat.CampusPad(Combat.CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
            Keys();Keys('E');
            Check(State().Field.Garage&&g.MapOpen&&!g.Dead,"use on-site factory "+State().Notice);
        }
        foreach(bool east in new[]{true,false})
        {
            g=new Combat(scene,true);g.RestartRound(p);
            if(east)Keys('H','8','2');
            if(!east)
            {
                for(int i=0;i<840&&State().Economy.Home.Travel<260;i++)Keys();
                var outpost=State().Economy.Home;
                Check(outpost.PilotId>0&&outpost.Travel>=260,"HQ assigns allied driver "+outpost);
                Keys('M','R');
                var atPress=State();
                var cursor=atPress.Field.View.Vehicle(atPress.Economy.Home,atPress.Sectors)-atPress.Front.Pointer;
                g.Advance(p,new GameInput(Dx:cursor.X,Dy:-cursor.Y,Fire:true){PointerScale=1},.025);
                Keys();
                Check(State().Field.Selection==outpost.PilotId,"select the driver on the map");
                save?.Invoke("pilot-order",Current());
                Keys('M','M');
            }
            Enter(east);
            Keys('8','Z','B');
            var order=State();
            Check(order.Field.Garage&&(order.ProductionGoal==2||order.Economy.Home.Unit==2),"ground order "+order.Notice);
            if(east)save?.Invoke("walker-order",Current());
            Keys('C');
            bool activeCrew=order.Economy.Home is {Unit:1,Travel:>40};
            for(int i=0;i<6400;i++)
            {
                // Isolate the production order as in the flight drill below.
                // A lost headquarters ends a real round and cancels all orders.
                foreach(var unit in g.Bots)if(unit.Enemy&&unit.Alive)unit.Eye=unit.Home;
                Keys();
                if(i%8!=0)continue;
                var b=State().Economy.Home;
                if(b.Unit==1&&(east?b.Autonomous&&b.PilotId==0:b.PilotId>0)&&b.Travel>40)activeCrew=true;
                if(b.Unit==2)break;
            }
            var h=State().Economy.Home;
            Check(activeCrew&&h.Unit==2&&State().ProductionGoal==0,$"automatic production east={east} active={activeCrew} {h} {State().Notice}");
            Check(h.VehicleId>0&&!State().OtherVehicles.Any(v=>v.VehicleId==h.VehicleId&&v.East==east),"one snapshot per delivered vehicle");
            Console.WriteLine($"Factory east={east}: heavy online at {g.Time:F1}s.");
        }
        // Order through the same terminal used by the desktop and CAD clients.
        foreach(bool east in new[]{false,true})
        {
            g=new Combat(scene,true);g.RestartRound(p);
            if(east)Keys('H','8','2');
            // The test measures changes in flight altitude. Keep the opposing
            // infantry at their spawn during this drill: in a full match they
            // can destroy a newly delivered aircraft before anyone boards.
            void FlightTick()
            {
                foreach(var b in g.Bots)if(b.Enemy&&b.Alive)b.Eye=b.Home;
                Keys();
            }
            Enter(east);Keys('9','Z','B','C');
            // Allow the engineer to assemble both buildings, their upgrades and the generator.
            for(int i=0;i<9600;i++)
            {
                if(i%8==0&&State().Economy.Home.Unit==3)break;
                FlightTick();
            }
            Check(State().Economy.Home.Unit==3,"air production "+State().Economy.Home);
            Enter(east);Keys('I','1',40,13);
            if(!east)save?.Invoke("flight-options",Current());
            Keys('C');
            double low=0,high=0;
            for(int i=0;i<1700;i++)
            {
                FlightTick();
                if(i%5!=0)continue;
                var b=State().Economy.Home;
                if(b.Unit!=3)break;
                if(east?!b.Autonomous:b.PilotId<=0)continue;
                if(low==0&&b.Module==1&&b.Position.Z>=510)
                {
                    low=b.Position.Z;
                    Enter(east);Keys('I','1',40,40,13,'C');
                }
                else if(low>0&&b.Module==3&&b.Position.Z>1350)
                {
                    high=b.Position.Z;
                    if(save!=null)
                    {
                        var place=b.Position+new V(0,0,62);
                        var cam=new CameraPose(place+new V(0,-267,39),0,-.14);
                        save(east?"vault-air":"flyer-air",scene.Render(g.Time,cam,State() with{Field=Orders.Empty,Dead=false,Hidden=true,PlayerEye=cam.Eye,AtBase=false,Notice=""}));
                    }
                    break;
                }
            }
            Check(low>=510&&high-low>720,$"support to intercept east={east} {low:F1} to {high:F1}, {State().Economy.Home} {State().Notice}");
            Console.WriteLine($"Pilot east={east}: support Z={low:F1} to interceptor Z={high:F1}.");
        }
        if(save==null)return;
        g=new Combat(scene,true);g.RestartRound(p);Wait(330);
        var empty=State() with{Hidden=true,AtBase=false,Notice="",Actors=Array.Empty<ActorView>()};
        var center=new V(827,424,64.03);
        Frame Capture(CombatSnapshot snapshot,V target,V delta)
        {
            var cam=new CameraPose(target+delta,Math.Atan2(-delta.X,-delta.Y),-Math.Asin(delta.Z/delta.Length));
            return scene.Render(g.Time,cam,snapshot with{PlayerEye=cam.Eye,PlayerYaw=cam.Yaw});
        }
        var human=new ActorView(1,center+new V(167,0,0),false,0,0,false){Kit="galil",Heading=3};
        var fleet=empty.Economy;
        var tank=fleet.Home with{Unit=2,Position=center,Hull=245,Course=.18,Module=2};
        var sample=empty with{
            Sight=new[]{new Recon(center,1080),new Recon(Strongholds.Bay(false),640)},
            Actors=Enumerable.Range(0,8).Select(i=>human with{Id=i+1,IsCt=i>4,
                Eye=new V(90+i*204,595+335*Math.Sin(i*2.5),64)}).ToArray(),
            PlayerEye=center+new V(-115,595,0),
            Economy=fleet with{Home=tank with{Position=center+new V(-540,-397,0),PilotId=9},
                Rival=fleet.Rival with{Unit=3,Position=center+new V(622,610,90),PilotId=11}}};
        var overview=sample with{Field=sample.Field with{Open=true},Front=sample.Front with{Pointer=new V(-644,34,0)}};
        var icons=scene.Render(g.Time,p.Camera,overview);
        save("map-icons",icons);
        save("radar-icons",scene.Render(g.Time,p.Camera,sample));
        var spot=sample.Economy.Rival.Position;
        var over=overview with{Front=overview.Front with{Pointer=new V(-370+(spot.X-864)*Sector.MapScale,-18+(spot.Y-672)*Sector.MapScale,0)}};
        var info=scene.Render(g.Time,p.Camera,over);
        Check(info.Labels.Any(l=>l.Text.Contains("СВОД")&&l.Text.Contains("HP")),"visible aircraft details");
        save("map-flight",info);
        var fog=scene.Render(g.Time,p.Camera,over with{Sight=Array.Empty<Recon>()});
        Check(!fog.Labels.Any(l=>l.Text.Contains("СВОД")),"no aircraft leak through fog");
        var view=empty with{Economy=fleet with{Home=tank},Actors=new[]{human}};
        save("scale",Capture(view,center+new V(19,0,-12),new V(0,-272,44)));
        foreach(double age in new[]{.38,4.0})
        {
            var wreck=tank with{Unit=0,Hull=0,LostUnit=2,LostCourse=.18,Wreck=center+new V(0,0,-15),Age=age};
            save(age<1?"blast":"scrap",Capture(empty with{Economy=fleet with{Home=wreck}},center,new V(-110,-239,43)));
        }
        var flag=new Sector(0,1,1,false){Hull=284};
        var frame=Capture(empty with{Sectors=new[]{flag}.Concat(empty.Sectors.Skip(1)).ToArray()},flag.Center,new V(117,-184,40));
        save("redoubt",frame);
        Check(frame.Labels.Any(x=>x.Text.Contains("284 / 320")),"post HP on hover");
    }
}
