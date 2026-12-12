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
            Keys('C','4','5','7','C');
            Check(g.Snapshot().Economy.Home.Generator==1,"generator");
            // Concentrate the opposing bot near the first automatic scout.
            while(g.Time<35&&g.Snapshot().Economy.Home.Unit!=0)
            {
                bot.Eye=g.Snapshot().Economy.Home.Position+new V(52,0,0);
                g.Advance(p,default,.06);
            }
            Check(g.Snapshot().Economy.Home.Unit==0,"vacancy");
            // Stay out of the enemy autonomous vehicle lane while science accrues.
            p.Place(scene,bay+new V(0,east?330:-330,0));
            while(g.Time<(tier==2?35:73))
            {
                bot.Eye=bot.Home;
                g.Advance(p,default,.06);
            }
            Check(!g.Dead,"pilot survived research");
            p.Place(scene,bay+new V(east?28:-28,0,0),east?-Math.PI/2:Math.PI/2);
            Keys('C','5','8');if(tier==3)Keys('9');
            Keys('0','V','6'+tier,'F','C');
            Check(g.Snapshot().Economy.Home.Unit==tier,"build from hangar");
            if(tier==3)
            {
                Check((Strongholds.FlightPad(east)-g.Snapshot().Economy.Home.Position).Length<1,"flight pad");
                for(int i=0;i<60&&!g.Snapshot().Drive.Nearby;i++)Step(new GameInput(Forward:1));
            }
            Keys('F');
            Check(g.Driving,"entry");
            for(int i=0;i<80;i++)Step(new GameInput(Forward:1));
            Check((g.Snapshot().Economy.Home.Position-bay).Length>185,"cleared factory");
            Step(new GameInput(Dx:280,Dy:34));
            if(tier==3)
            {
                for(int i=0;i<42;i++)Step(new GameInput(Jump:true){SpaceHeld=true});
                Check(g.Snapshot().Drive.Altitude>75,"climb");
                Keys('F');
                Check(g.Driving,"exit blocked aloft");
                for(int i=0;i<16;i++)Step(new GameInput(Strafe:-1));
            }
            var pose=g.RenderCamera(p);
            Check(scene.Contents(pose.Eye)!=-2,"camera clear");
            capture?.Invoke(model+"-drive",scene.Render(g.Time,pose,g.Snapshot()));
            if(tier==3)
            {
                // Return to the clear space over the flight pad before landing.
                for(int i=0;i<16;i++)Step(new GameInput(Strafe:1));
                for(int i=0;i<42;i++)Step(new GameInput(Forward:-1));
                for(int i=0;i<70;i++)Step(new GameInput(Duck:true));
            }
            else for(int i=0;i<30;i++)Step(default);
            Keys('F');
            Check(!g.Driving&&scene.CanOccupy(p.Eye),"return to infantry");
            Console.WriteLine(model+" production, travel and return passed.");
        }
    }
}