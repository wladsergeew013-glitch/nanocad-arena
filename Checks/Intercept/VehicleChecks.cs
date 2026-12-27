using CadDustLab;

internal static class VehicleChecks
{
    internal static void Run(Scene scene)
    {
        static void Check(bool success,string label)
        { if(!success)throw new InvalidOperationException("Drivers: "+label); }
        var p=new Player(scene);
        foreach(bool east in new[]{false,true})
        {
            var g=new Combat(scene,true);
            g.RestartRound(p);
            if(east)g.ChangeTeam(Team.CT,p);
            void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
            void Wait(int n){for(int i=0;i<n;i++)Keys();}
            V bay=Strongholds.Bay(east);
            Keys('C','V','F','C');
            Check(g.Snapshot().Drive.Wait>24&&!g.Driving,"reserve from hangar");
            Wait(330);
            Check((g.Snapshot().Economy.Home.Position-bay).Length<1,"vehicle parked after launch");
            for(int i=0;i<80&&(p.Eye-bay).Length>86;i++)
                g.Advance(p,new GameInput(Forward:-1,Strafe:1),.025);
            Check(g.Snapshot().Drive.Nearby,$"approach {(east?"Glint":"Buggy")} on foot {p.Eye} bay {bay}");
            int ammo=g.Ammo;
            Keys('F');
            Check(g.Driving&&g.Snapshot().Economy.Home.PilotId==-1,"driver seat");
            var pose=g.RenderCamera(p);
            Check(g.Snapshot().Drive.Cockpit&&scene.Contents(pose.Eye)!=-2&&scene.Trace(p.Eye,pose.Eye)>.999,"cabin in enclosed bay");
            var hud=scene.Render(g.Time,pose,g.Snapshot());
            Check(hud.Labels.Any(x=>x.Text.Contains("КОРПУС"))&&!hud.Labels.Any(x=>x.Text==g.Weapon.Name),"vehicle HUD");
            Keys('C','R','1','V','C');
            Check(g.Driving&&g.Snapshot().Drive.Boarding==0,"seat ownership");
            for(int i=0;i<26;i++)g.Advance(p,new GameInput(Forward:1,Walk:true,Fire:true),.025);
            var run=g.Snapshot();
            Check((bay-p.Eye).Length>55&&run.Drive.Speed>125&&run.Drive.Boost<1,
                $"acceleration {east} {run.Drive} {p.Eye}");
            var aim=run.Drive.Sight;
            Check(aim.State==DriveTracking.Ready&&aim.Pitch>=aim.Low&&aim.Pitch<=aim.High&&
                (aim.Point-g.RenderCamera(p).Eye).Length>1,"cockpit tracking and elevation");
            Check(scene.Render(g.Time,g.RenderCamera(p),run).Labels.Any(t=>t.Text=="УГОЛ "+(-aim.Offset*180/Math.PI).ToString("+0;-0;0")+"°"),"selected group orientation dial");
            Check(g.Ammo==ammo&&g.Shots==0&&!g.Scoped&&run.Drive.Ready>0,"independent energy cooldown");
            for(int i=0;i<22;i++)g.Advance(p,new GameInput(Forward:1,Walk:true),.025);
            Check(g.Snapshot().Drive.Cockpit,"default first person after leaving bay");
            Keys('V');
            Check(!g.Snapshot().Drive.Cockpit&&scene.Trace(p.Eye,g.RenderCamera(p).Eye)>.999,$"camera cleared bay {g.RenderCamera(p)} / {p.Eye} {g.Snapshot().Drive}");
            V moving=p.Eye;
            Keys('F');Check(!g.Driving&&!g.Dead&&scene.CanOccupy(p.Eye)&&(moving-p.Eye).Length is >50 and <96,"one press exit in motion");
            Keys('F');Check(g.Driving&&!g.Snapshot().Drive.Cockpit,"remember the rear camera when re-boarding");
            Wait(14);
            V stop=p.Eye;
            Keys('C');g.Advance(p,new GameInput(Forward:1),.05);Keys('C');
            Check((stop-p.Eye).Length<.1&&g.Driving,"orders while parked");
            Keys('F');
            Check(!g.Driving&&!g.Dead&&scene.CanOccupy(p.Eye)&&(stop-p.Eye).Length is >50 and <96,$"physical exit {g.Driving} {g.MapOpen} {p.Eye} from {stop} {g.Snapshot().Notice}");
            Keys('F');Check(g.Driving,"re-enter");
            int hp=g.Health,before=g.Snapshot().Economy.Home.Hull;
            g.HurtPlayer(14,p);
            Check(g.Health==hp&&g.Snapshot().Economy.Home.Hull<before,"hull absorbs hit");
            g.HurtPlayer(10000,p);
            Check(!g.Driving&&g.Dead&&g.Snapshot().Economy.Home.Unit==0&&g.Snapshot().Wrecks.Count(w=>w.East==east&&w.Model==1&&w.Age==0)==1,"wreck clears driver");
            Check(g.Snapshot().Support.Self is {Stage:CareStage.Deploy,Loss:LossKind.Cabin}&&
                g.Snapshot().Actors.All(a=>a.Id!=0),"lost pilot has no body or aid");
            g.RestartRound(p,true);
            Check(!g.Driving&&g.Snapshot().Drive.Wait==0&&g.Snapshot().Wrecks.Length==0,"reset clears state");
            if(!east)
            {
                Keys('C','R','1','G','V');
                int id=g.Snapshot().Drive.Boarding;
                var bot=g.Bots.Single(b=>b.Id==id);V foot=bot.Eye;
                Check(!bot.Pilot&&bot.Alive&&bot.Template==1,"walking assignment");
                bool visibleOnFoot=false;
                for(int tick=0;tick<327;tick++)
                {
                    Keys();
                    if((foot-bot.Eye).Length>5&&!bot.Pilot&&g.Snapshot().Actors.Any(a=>a.Id==id))
                        visibleOnFoot=true;
                }
                Check(visibleOnFoot&&!bot.Pilot,"walking visible during rendezvous");
                for(int i=0;i<300&&!bot.Pilot;i++)
                {
                    if(g.Snapshot().Drive.Boarding==0)throw new InvalidOperationException($"Pickup ended early {i} {bot.Eye} {g.Snapshot().Field.Squad.First().Target} {g.Snapshot().Economy.Home.Position} {g.Snapshot().Notice}");
                    Keys();
                }
                Check(bot.Pilot&&g.Snapshot().Economy.Home.PilotId==bot.Id&&
                    g.Snapshot().Actors.All(a=>a.Id!=id),$"physical pickup {east} {bot.Eye} {g.Snapshot().Notice}");
                Keys('B');Wait(10);Keys('V');
                Check(!bot.Pilot&&bot.Alive&&bot.Priority!=null&&bot.Template==1&&
                    (bot.Eye-g.Snapshot().Economy.Home.Position).Length is >50 and <95,"policy and order survive exit");
                g.RestartRound(p,true);
                Keys('C','R','1','V');
                bot=g.Bots.Single(b=>b.Id==g.Snapshot().Drive.Boarding);bot.Health=0;bot.DeadAt=g.Time;
                Wait(326);Check(g.Snapshot().Drive.Boarding==0&&!bot.Pilot,"fallen driver cancels reservation");
            }
            else
            {
                Keys('C','R','1','V');
                Check(g.Snapshot().Drive.Boarding==0&&!g.Bots.Any(b=>!b.Enemy&&b.Pilot),"collective rejects crew transfer");
                Keys('M','M');Wait(440);
                Check(g.Snapshot().Economy.Home is {Autonomous:true,PilotId:0,BoardingId:0,Travel:>30},"autonomous deployment");
            }
            // Public API only. Click the starting chassis on the factory screen
            // and take the seat, on the very DLL loaded by this test harness.
            g.RestartRound(p,true);
            if(g.Snapshot().Automatic)Keys('M','T','M');
            Keys('M','V');
            void Click(double x,double y)
            {
                var pt=g.Snapshot().Front.Pointer;
                g.Advance(p,new GameInput(Dx:x-pt.X,Dy:pt.Y-y,Fire:true){PointerScale=1},.025);
                Keys();
            }
            int balance=g.TeamCredits;
            Click(-562,74);
            Check(g.Snapshot().Field.Garage&&!g.Driving&&g.TeamCredits==balance,"opening card is free");
            Click(-390,-377);
            Check(!g.Driving&&g.Snapshot().Drive.Boarding==0,"wait for warmup");
            Wait(330);
            Check(g.Driving&&g.Snapshot().Economy.Home.PilotId==-1&&g.Snapshot().Drive.Cockpit&&
                !g.Snapshot().Field.Open&&g.TeamCredits==balance,$"workshop boarding from reserved start. {g.Driving} pilot {g.Snapshot().Economy.Home.PilotId} open {g.Snapshot().Field.Open} credits {balance} to {g.TeamCredits} {g.Snapshot().Notice}");
            Console.WriteLine($"Drive {(east?"Glint":"Buggy")}: boarding, HUD, boost, controls, impacts, exits and squad pickup passed.");
        }
        VehicleTrips.Run(scene);
        var duel=Scene.Load(ArenaDefinition.Foundry);
        var other=new Combat(duel,true);
        var footman=new Player(duel);
        other.RestartRound(footman);
        other.Advance(footman,new GameInput(Actions:new int[]{'F'}),.05);
        Check(other.Snapshot().Drive==default&&!other.Driving,"demolition ignores drive action");
    }
}
