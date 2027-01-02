using CadDustLab;
internal static class VehicleTrips
{
    // Exercise purchases and production in a normal match. Park the sole enemy
    // out of the way after the first vehicle is lost so the comparison is repeatable.
    public static void Run(Scene scene,Action<string,Frame>? capture=null)
    {
        foreach(bool east in new[]{false,true})
        foreach(int tier in new[]{2,3})
        {
            string model=tier==2?(east?"hive":"tank"):(east?"vault":"flyer");
            var p=new Player(scene);
            var g=new Combat(scene,true);
            g.SetBotCount(1,p);
            if(east)g.ChangeTeam(Team.CT,p);
            var bot=g.Bots.Single();
            bot.Health=5000;bot.NextShot=double.PositiveInfinity;
            void Check(bool ok,string part)
            {
                if(!ok)throw new InvalidOperationException($"{model} {part} at {g.Time:F1} / {p.Eye} / {g.Snapshot().Drive} / {g.Snapshot().Notice}");
            }
            void Keys(params int[] keys)=>g.Advance(p,new GameInput(Actions:keys),.025);
            void Step(GameInput input){bot.Eye=bot.Home;g.Advance(p,input,.025);}
            var bay=Strongholds.Bay(east);
            p.Place(scene,bay+new V(east?28:-28,0,0),east?-Math.PI/2:Math.PI/2);
            Keys('M','T','J','P','C'); // Keep the entire test fleet parked until the pilot arrives.
            while(g.Time<12)Step(default);
            var node=g.Snapshot().Grid[east?5:0].Point;
            p.Place(scene,node+new V(106,0,0));
            Keys('8','M','4','C');
            Check(g.Snapshot().Economy.Home.Generator==0,"generator not usable from a map click");
            for(int i=0;i<241;i++)Step(new GameInput{UseHeld=true});
            Check(g.Snapshot().Economy.Home.Generator==1,"generator");
            Check(g.Snapshot().CanExchange&&g.Snapshot().Economy.Home.Position==bay,"parked for exchange");
            p.Place(scene,bay+new V(0,east?330:-330,0));
            void UpTo(double second)
            {
                while(g.Time<second)
                {
                    bot.Eye=bot.Home;
                    g.Advance(p,default,.06);
                }
            }
            void Build(int key,int level)
            {
                Keys('C','J',key,'C');
                var before=g.Snapshot().Economy.Home.Campus;
                Check(before.Construction!=null,"start campus "+(char)key+" tier "+level);
                bool lab=key=='1';
                var pad=Combat.CampusPad(Combat.CampusSlot(east,lab));
                p.Place(scene,pad+new V((lab?152:181)*(east?-1:1),0,64.03));
                Keys('8');
                Check(before.Worker==0,"no hidden engineer in practice");
                UpTo(g.Time+1);
                Check(g.Snapshot().Economy.Home.Campus.Progress==0,"no remote assembly");
                double finish=g.Time+(lab?12:16)+4*(level-1)+.3;
                while(g.Time<finish)Step(new GameInput{UseHeld=true});
                var after=g.Snapshot().Economy.Home.Campus;
                Check(after.Construction==null&&(key=='1'?after.Lab:after.Works)==level,"complete campus "+(char)key+" tier "+level);
            }
            Build('1',1);
            Keys('C','5','7',13,'0','C');
            Build('2',1);
            Build('1',2);
            if(tier==3)
            {
                Build('2',2);
                UpTo(48);
                Build('1',3);
            }
            UpTo(tier==2?51:95);
            var bank=g.Snapshot().Economy.Home;
            Check(g.TeamCredits>=Combat.Prices[6+tier]&&bank.Power>=Combat.Energy[6+tier],
                $"vehicle budget {g.TeamCredits} INF {bank.Power} E");
            Check(!g.Dead,"pilot survived research");
            p.Place(scene,bay+new V(east?28:-28,0,0),east?-Math.PI/2:Math.PI/2);
            Keys('C','5','8',13);if(tier==3)Keys('9',13);
            g.CloseMenu();
            p.Place(scene,Combat.CampusPad(Combat.CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
            Keys();Keys('E');
            Check(g.Snapshot().Field.Garage,"factory desk after engineering");
            Keys('6'+tier,'G','B','C');
            Check(g.Snapshot().Economy.Home.Unit==tier,"build from hangar");
            var built=g.Snapshot().Economy.Home;
            Check(g.Snapshot().OtherVehicles.Any(v=>v.Unit==1&&v.Position==bay&&v.Hull>0),"original buggy stays parked");
            if(tier==2)p.Place(scene,built.Position+new V(0,east?-67:67,0));
            if(tier==3)
            {
                Check((Strongholds.FlightPad(east)-g.Snapshot().Economy.Home.Position).Length<1,"flight pad");
                p.Place(scene,built.Position+new V(0,east?-210:210,0),east?0:Math.PI);
                for(int i=0;i<60&&g.Snapshot().BoardingTarget?.Unit!=3;i++)Step(new GameInput(Forward:1));
            }
            Keys('F');
            Check(g.Driving&&g.Snapshot().Economy.Home.Unit==tier&&g.Snapshot().Drive.Entry>.99,"entry");
            var first=g.RenderCamera(p);
            for(int i=0;i<80;i++)Step(new GameInput(Forward:1));
            Check((g.Snapshot().Economy.Home.Position-built.Position).Length>(tier==3?50:145),"cleared factory");
            Check(g.Snapshot().Drive.Entry==0&&first!=g.RenderCamera(p),"link ready");
            Step(new GameInput(Dx:280,Dy:34));
            if(tier==3)
            {
                for(int i=0;i<42;i++)Step(new GameInput(Jump:true){SpaceHeld=true});
                Check(g.Snapshot().Drive.Altitude>75,"climb");
                // Exercise descent and automatic exit on the unobstructed pad below.
                for(int i=0;i<16;i++)Step(new GameInput(Strafe:-1));
            }
            var pose=g.RenderCamera(p);
            Check(scene.Contents(pose.Eye)!=-2,"camera clear");
            capture?.Invoke(model+"-drive",scene.Render(g.Time,pose,g.Snapshot()));
            if(tier==3)
            {
                // Return to the clear space over the flight pad before landing.
                for(int i=0;i<16;i++)Step(new GameInput(Strafe:1));
                var pad=Strongholds.FlightPad(east);
                for(int i=0;i<70;i++)
                {
                    var dx=(g.Snapshot().Economy.Home.Position.X-pad.X)*(east?-1:1);
                    Step(new GameInput(Forward:Math.Clamp(-dx/90,-1,1)));
                }
                Check(g.Snapshot().Drive.Altitude>55,"exit test starts in flight");
            }
            else for(int i=0;i<30;i++)Step(default);
            Keys('F');
            if(tier==3)
            {
                Check(g.Driving&&g.Snapshot().Drive.Landing,"descent started without teleporting");
                for(int i=0;i<500&&g.Driving;i++)Step(default);
            }
            Check(!g.Driving&&scene.CanOccupy(p.Eye),"return to infantry");
            Console.WriteLine(model+" production, travel and return passed.");
        }
    }
}
