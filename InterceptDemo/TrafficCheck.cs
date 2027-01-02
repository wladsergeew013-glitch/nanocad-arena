using System.Diagnostics;
namespace CadDustLab;
public sealed partial class Combat
{
    internal static void TrafficTest(string folder)
    {
        Directory.CreateDirectory(folder);
        int failures=0;
        using var report=File.CreateText(Path.Combine(folder,"traffic.tsv"));
        report.WriteLine("map\tside\tunit\tcase\tarrived\thullErrors\tseconds\tgap\tpath\tmaxMs\ttickMs");
        foreach(var arena in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(arena);
            var g=new Combat(scene,true);
            var player=new Player(scene);
            g.SetBotCount(15,player);
            foreach(double step in new[]{.04,1d/60,.08})
            foreach(bool east in new[]{false,true})
            foreach(int type in new[]{1,2,3,4})
            foreach(string route in new[]{"A","B","C","D","base","barrier","return","crowd","closed","oncoming","parked"})
            {
                if(type==3&&route is "crowd" or "closed" or "parked")continue;
                g.RestartRound(player,true);
                if(!g.Leg(report,east,type,route,step))failures++;
            }
            scene.Shelters=Array.Empty<ShelterWall>();
        }
        if(failures!=0)throw new InvalidOperationException($"Traffic failed on {failures} legs");
    }

    private bool Leg(TextWriter report,bool east,int type,string route,double dt)
    {
        var b=BaseFor(east);
        var pilot=Bots.First(x=>x.IsCt==east);
        var bay=type==3?Strongholds.FlightPad(east):Strongholds.Bay(east);
        var target=route.Length==1?Sector.Location(route[0]-'A'):Strongholds.Approach(!east);
        foreach(var bot in Bots)bot.Health=0;
        Health=0;Time=freezeEnds+1;
        pilot.Health=100;pilot.Pilot=true;b.Driver=pilot;
        b.Unit=type;b.Course=east?Math.PI:0;b.Position=bay;b.Travel=0;
        b.Returning=route=="return";
        if(b.Returning)(b.Position,target)=(target,bay);
        b.SetTrip(target);
        pilot.Eye=b.Position;pilot.Goal=target;
        Base other=BaseFor(!east);
        V forward=Heading(east?Math.PI:0);
        other.Unit=0;
        if(route=="crowd")
        {
            int index=0;
            foreach(var bot in Bots.Where(x=>x!=pilot).Take(8))
            {
                bot.Health=100;
                bot.Eye=bay+forward*(136+index/2*40)+new V(0,index%2==0?25:-25,0);
                if(!scene.CanOccupy(bot.Eye))throw new InvalidOperationException("Traffic fixture "+bot.Eye);
                index++;
            }
        }
        if(route=="oncoming")
        {
            other.Unit=type;other.Course=east?0:Math.PI;
            other.Position=type==3?Strongholds.FlightPad(!east):Strongholds.Bay(!east);
            other.SetTrip(Strongholds.Approach(east));
            other.Driver=Bots.First(x=>x.IsCt!=east);other.Driver.Pilot=true;other.Driver.Health=100;
        }
        if(route=="parked")
        {
            other.Unit=1;other.Position=bay+forward*442+new V(0,east?-143:143,0);
        }
        int blockFrame=(int)Math.Round(.24/dt),openFrame=(int)Math.Round(4/dt);
        int errors=0;double start=Time,peak=0;
        bool arrived=false;
        for(int i=0;i<96/dt;i++)
        {
            if(route=="closed"&&i==0)
            {
                var center=bay+forward*115;
                scene.Shelters=new[]{new ShelterWall(new(center.X-13,center.Y-245,0),new(center.X+13,center.Y+245,138),0)};
            }
            if(route=="closed"&&i==openFrame)scene.Shelters=Array.Empty<ShelterWall>();
            if(i==blockFrame&&route=="barrier")
            {
                // A new obstruction across the current lane, with open flanks.
                var center=bay+Heading(east?Math.PI:0)*218;
                scene.Shelters=new[]{new ShelterWall(new(center.X-17,center.Y-126,0),new(center.X+17,center.Y+126,136),0)};
            }
            Time+=dt;
            long stamp=Stopwatch.GetTimestamp();
            FollowRoute(b,dt);
            if(route=="crowd")
                foreach(var bot in Bots)if(bot.Alive)
                {
                    GiveWay(bot,b,dt);
                    if(Across(b.Position,bot.Eye)+.001<Clearance(type))errors++;
                }
            if(route=="closed"&&i<openFrame&&Across(b.Position,bay)>22)errors++;
            if(route=="oncoming")
            {
                FollowRoute(other,dt);
                if(!HullFits(other))errors++;
            }
            if(other.Unit>0&&Math.Abs(UnitCenter(b).Z-UnitCenter(other).Z)<92&&
               Across(b.Position,other.Position)+.001<Clearance(type)+Clearance(other.Unit))errors++;
            peak=Math.Max(peak,Stopwatch.GetElapsedTime(stamp).TotalMilliseconds);
            pilot.Eye=b.Position;
            if(!HullFits(b))errors++;
            var offset=b.Position-target;
            if((offset with{Z=0}).Length<67&&(!b.Returning||Math.Abs(offset.Z)<10)&&
               (route!="oncoming"||Across(other.Position,other.Destination)<67)){arrived=true;break;}
        }
        report.WriteLine(FormattableString.Invariant(
           $"{(scene.Arena.Snow?"ice":"port")}\t{(east?"E":"W")}\t{type}\t{route}\t{(arrived?1:0)}\t{errors}\t{Time-start:F1}\t{((b.Position-target) with{Z=0}).Length:F0}\t{b.Travel:F0}\t{peak:F2}\t{dt*1000:F2}"));
        report.Flush();
        return arrived&&errors==0;
    }
    internal void CheckColumn(Player player,Action<string> save)
    {
        static void Check(bool success,string part)
        {
            if(!success)throw new InvalidOperationException("Column / "+part);
        }
        RestartRound(player,true);
        void Key(char k)=>Advance(player,new GameInput(Actions:new[]{(int)k}),.025);
        void Order(V p,bool append)
        {
            var d=CommandScreen.MapPoint(p)-pointer;
            Advance(player,new GameInput(Dx:d.X,Dy:-d.Y,Aim:true,Walk:append),.025);
        }
        Key('M');if(autoEconomy)Key('T');Key('R');Key('1');Key('V');
        var pilot=home.Pickup;
        Check(pilot!=null&&direct&&MapOpen,"assignment");
        var pos=home.Position;
        for(int i=0;i<600&&home.Driver==null;i++)
        {
            Check(home.Position==pos,"unmanned movement");
            Advance(player,default,.025);
        }
        Check(home.Driver==pilot&&pilot!.Pilot,"pilot reached factory");
        Order(Sector.Location(3),false);Order(Sector.Location(1),true);
        var view=Snapshot();
        Check(view.Drive.CourseLine.Length>2&&pilot!.Tasks.Count==2,"planned route");
        var expected=view.Drive.CourseLine[^1];
        Check(Across(expected,Sector.Location(3))<128,"primary objective");
        save("autopilot");
        Key('M');Key('V');
        Check(MapOpen&&!direct&&!garageOpen&&home.Driver==pilot,"driver visible without remote hangar");
        save("pilot-map");
        Key('R');Key('1');Key('V');
        Check(!pilot!.Pilot&&home.Driver==null&&Snapshot().Drive.CourseLine.Length==0,"dismissal clears preview");
        Key('M');Key('M');
        pos=home.Position;
        for(int i=0;i<30;i++)Advance(player,default,.025);
        Check(home.Position==pos,"dismounted machine stays put");
        RestartRound(player,true);
        Check(TravelStatus()==TravelState.Off,"reset");
    }
    internal void CheckSlope(Player player,Action<Frame> save)
    {
        RestartRound(player,true);
        var pilot=Bots.First(x=>!x.Enemy);
        foreach(var bot in Bots)bot.Health=0;
        pilot.Health=100;pilot.Pilot=true;home.Driver=pilot;
        home.SetTrip(new V(-754,109,64.03));Time=freezeEnds+1;
        V eye=new(-1120,-45,178);
        bool seen=false;
        for(int i=0;i<600;i++)
        {
            Time+=.025;
            FollowRoute(home,.025);
            pilot.Eye=home.Position;
            V center=UnitCenter(home);
            V up=WorldArt.GroundFrame(scene,home.View(false,Time),ref center);
            if(!HullFits(home)||Math.Abs(up.Length-1)>.0001)throw new InvalidOperationException("Wheel clearance");
            if(seen||up.Z>.955||Across(home.Position,home.Destination)>230)continue;
            eye=center+new V(-117,-171,51);
            if(scene.Trace(center,eye)<.999)continue;
            var d=center-eye;
            var camera=new CameraPose(eye,Math.Atan2(d.X,d.Y),Math.Asin(d.Z/d.Length));
            var state=Snapshot();
            save(scene.Render(Time,camera,state with{PlayerEye=eye,PlayerYaw=camera.Yaw,Hidden=true,Notice=""}));
            seen=true;
        }
        if(!seen||Across(home.Position,home.Destination)>25)throw new InvalidOperationException("Bank test "+seen+" "+home.Position);
        RestartRound(player,true);
    }
    private bool HullFits(Base b)
    {
        // Independent sample at the middle of each edge as well as all corners.
        var axis=Heading(b.Course);V side=new(-axis.Y,axis.X,0);
        var center=b.Position+new V(0,0,b.Unit==3?90:18);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            if(!scene.CanOccupy(center+axis*(i*(b.Unit==3?61:b.Unit is 2 or 4?78:48))+side*(j*(b.Unit==3?70:b.Unit is 2 or 4?49:38))))return false;
        return true;
    }
}
