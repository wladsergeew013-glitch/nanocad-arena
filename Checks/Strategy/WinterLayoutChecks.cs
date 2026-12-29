using System.Text.Json;

namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckWinterLayout()
    {
        var map=ArenaDefinition.Glacier;
        using var level=typeof(Scene).Assembly.GetManifestResourceStream(map.SceneResource)!;
        using var parsed=JsonDocument.Parse(level);
        using var chart=typeof(Scene).Assembly.GetManifestResourceStream(map.PlanResource)!;
        using var plan=JsonDocument.Parse(chart);
        foreach(var name in new[]{"rooms","arcades","stairs","breaches"})
            if(parsed.RootElement.GetProperty(name).GetRawText()!=plan.RootElement.GetProperty(name).GetRawText())
                throw new InvalidOperationException("Stale White Quarter plan / "+name);
        return VerifyWinterRooms(Scene.Load(map),parsed.RootElement);
    }

    private static int VerifyWinterRooms(Scene scene,JsonElement layout)
    {
        int count=0,shots=0,flights=0;
        var orders=new List<(V From,V To)>();
        void Require(bool good,string action)
        {
            if(!good)throw new InvalidOperationException($"White Quarter / {action}");
            count++;
        }
        // Check the static grid before RestartRound fills the breakable
        // openings. A high snow bank can leave a valid 2D link under a lintel
        // even though there is no longer room for a standing bot there.
        foreach(var area in scene.Navigation.Areas.Values)
        {
            var hint=area.Center;
            if(!scene.TryGroundAt(hint,out var floor)||Math.Abs(floor.Z-hint.Z)>32)
                throw new InvalidOperationException($"White Quarter / blocked navigation cell {area.Id} at {hint}");
            count++;
        }
        var p=new Player(scene);
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,Team.T,UiLanguage.English,false),205);
        g.RestartRound(p,true);
        g.Time=g.freezeEnds+6;
        g.Bots.Clear();
        g.home.Unit=g.rival.Unit=0;
        foreach(var place in scene.TerroristSpawns.Concat(scene.CounterSpawns).Concat(g.sectors.Select(s=>s.Center))
            .Concat(g.grid.Select(c=>c.Point)))
            Require(scene.CanOccupy(place)&&scene.TryWalk(place,default,out var grounded)&&Math.Abs(grounded.Z-place.Z)<1,
                "spawn, objective or node blocked "+place);

        // Check the physical break as well as both surviving ends. The road
        // underneath still fits a convoy and the broken tip blocks drop pods.
        foreach(int x in new[]{695,860,920,1024})
        {
            V a=new(x,600,64.03),b=new(x,1190,64.03);
            Require(scene.Trace(a,b)==1&&scene.Trace(b,a)==1,"canal sightline "+x);
        }
        foreach(int x in new[]{695,860,920,1230})
        {
            V a=new(x,850,64.03),b=new(x,850,408);
            Require((scene.Trace(a,b)==1)==(x==920),"canal deck "+x);
        }

        // The extra open-ended houses are through routes on the bot grid.
        // Check a straight walk in either direction, including the snow drift
        // by the west entrance, then fire through both staggered windows.
        var arcades=layout.GetProperty("arcades");
        Require(arcades.GetArrayLength()==6,"arcade count");
        foreach(var house in arcades.EnumerateArray())
        {
            double x=house[0].GetDouble(),y=house[1].GetDouble();
            double w=house[2].GetDouble()-x,h=house[3].GetDouble()-y;
            double length=Math.Max(w,h),depth=Math.Min(w,h);
            V Point(double u,double v)=>w>h?new(x+u,y+v,64.03):new(x+v,y+u,64.03);
            var middle=Point(length/2,depth/2);
            foreach(bool forward in new[]{true,false})
            {
                var start=Point(forward?-48:length+48,depth/2);
                var end=Point(forward?length+48:-48,depth/2);
                Require(scene.TryGroundAt(start,out var p0),"arcade entrance "+start);
                Require(scene.Navigation.Path(start,end).Any(v=>Across(v,middle)<48),"arcade bypass "+middle);
                for(int n=0;n<128&&Across(p0,end)>.1;n++)
                {
                    var step=(end-p0) with{Z=0};
                    Require(scene.TryWalk(p0,step.Unit*Math.Min(8,step.Length),out p0,20),
                        "blocked arcade at "+p0);
                }
                Require(Across(p0,end)<.1&&p0.Z<110,"arcade exit "+end);
                var eye=Point(forward?116:length-116,forward?64:depth-64);
                var target=Point(forward?116:length-116,forward?-64:depth+64);
                Require(scene.TryGroundAt(eye,out var rest)&&scene.Trace(rest,target)==1&&scene.Trace(target,rest)==1,
                    "arcade window "+eye);
                var street=Point(forward?length+92:-92,depth/2);
                orders.Add((middle,street));
                orders.Add((street,middle));
            }
        }

        // These are also the four places to which the squad leader can
        // assign defenders. Check both stances from the actual firing point.
        Require(scene.Rooms.Length==12,"hall count");
        for(int i=0;i<scene.Rooms.Length;i++)
        {
            var hall=scene.Rooms[i];
            V left=new(hall.X-48,hall.Y+160,64.03),right=left+new V(544,0,0);
            foreach(bool east in new[]{true,false})
            {
                V a=east?left:right,b=east?right:left;
                var path=scene.Navigation.Path(a,b);
                Require(path.Any(v=>Math.Abs(v.X-hall.X-224)<60&&Math.Abs(v.Y-hall.Y-160)<65),"bot bypass "+hall);
                for(int n=0;n<68;n++)
                    Require(scene.TryWalk(a,new V(east?8:-8,0,0),out a,20)&&Math.Abs(a.Z-64)<.1,"blocked doors "+hall);
            }
            foreach(int side in new[]{0,2})
            {
                int open=0;
                for(int k=0;k<2;k++)
                {
                    var eye=SeatAt(hall,4*i+side+k).Eye;
                    var ray=new V(0,side==0?-132:132,0);
                    Require(scene.CanOccupy(eye)&&scene.Trace(eye,eye+ray)>=1&&scene.Trace(eye+ray,eye)>=1,"firing slit "+eye);
                    Require(scene.TryStance(eye,true,true,out var low),"duck by window "+eye);
                    if(scene.Trace(low,low+ray)>=1)open++;
                }
                Require(open==1,"one low sill and one high sill "+hall);
            }
        }

        // Use the normal player integrator. A trace alone cannot detect a
        // stair with a rise of 19 units or a low edge trapping the standing hull.
        void Walk(V goal)
        {
            p.StopMotion();
            for(int j=0;j<310&&Across(p.Eye,goal)>1.3;j++)
            {
                var d=(goal-p.Eye) with{Z=0};
                p.Move(scene,d.Y,d.X,false,.016,125);
                Require(scene.CanOccupy(p.Eye),"left movement hull "+p.Eye);
            }
            Require(Across(goal,p.Eye)<=1.3&&Math.Abs(goal.Z-p.Eye.Z)<1.5&&p.Grounded,
                $"walk from stairs #{flights} / expected {goal} / reached {p.Eye}");
        }
        foreach(var stair in layout.GetProperty("stairs").EnumerateArray())
        {
            flights++;
            V Point(int i)=>new(stair[i].GetDouble(),stair[i+1].GetDouble(),stair[i+2].GetDouble()+64.03);
            var basePoint=Point(0);var landing=Point(3);
            int right=Math.Sign(landing.X-basePoint.X);
            var hall=scene.Rooms.Single(r=>Math.Abs((r.X+r.Right)/2-basePoint.X-right*224)<1&&
                Math.Abs(Math.Abs((r.Y+r.Top)/2-basePoint.Y)-282)<1);
            int forward=Math.Sign((hall.Y+hall.Top)/2-basePoint.Y);
            V Upper(double x,double y)=>new(basePoint.X+right*x,basePoint.Y+forward*(y+122),landing.Z);
            var entry=Upper(390,164);
            var center=Upper(224,164);
            var slit=Upper(224,250);
            var street=basePoint-new V(right*126,0,0);
            orders.Add((street,Upper(224,251)));
            orders.Add((Upper(224,251),street));
            orders.Add((Upper(222,160),street));
            orders.Add((Upper(391,-110),street));
            orders.Add((Upper(74,161),street));
            for(int step=0;step<10;step++)
            {
                var mark=basePoint+new V(right*(35+30*step),0,(step+1)*15);
                Require((scene.Navigation.Nearest(mark).Closest(mark)-mark).Length<.1&&
                    scene.TryWalk(mark,default,out var foot,20)&&Math.Abs(foot.Z-mark.Z)<.1,
                    "navigation height on step "+mark);
            }
            p.Place(scene,basePoint);
            Walk(landing);Walk(entry);Walk(center);Walk(slit);
            var eye=p.Eye;
            var outside=eye+new V(0,forward*195,0);
            Require(scene.Trace(eye,outside)==1&&scene.Trace(outside,eye)==1,"blocked upper window "+eye);
            p.Move(scene,0,0,false,.02,125,duck:true);
            Require(p.Crouched&&scene.Trace(p.Eye,outside with{Z=p.Eye.Z})<1,"no high cover "+eye);
            p.Move(scene,0,0,false,.02,125);
            Require(!p.Crouched,"trapped behind sill "+eye);
            bool HitFromWindow()
            {
                for(int distance=430;distance<=740;distance+=64)
                foreach(int lateral in new[]{0,95,-95,178,-178})
                {
                    V guess=new(eye.X+lateral,eye.Y+forward*distance,64.03);
                    if(!scene.TryGroundAt(guess,out var target))continue;
                    V aim=target-new V(0,0,17);
                    if(scene.Trace(eye,aim)<1||scene.Trace(aim,eye)<1)continue;
                    var foe=new Bot{Id=8,Enemy=true,IsCt=true,Eye=target,Health=100};
                    g.Bots.Clear();g.Bots.Add(foe);
                    g.Time+=1;g.handling.Reset();g.lastEye=eye;
                    var d=(aim-eye).Unit;
                    int hits=g.Hits;
                    Require(g.Fire(new(eye,Math.Atan2(d.X,d.Y),Math.Asin(d.Z)))&&g.Hits>hits&&foe.Health<100,
                        $"live shot missed {eye} to {target}");
                    return true;
                }
                return false;
            }
            Require(HitFromWindow(),"no open field of fire "+eye);
            shots++;
            Walk(center);Walk(entry);Walk(landing);Walk(basePoint);
        }
        Require(flights==10,"firing deck count");
        int pairs=CheckWinterTraffic(scene,orders);
        Console.WriteLine($"PASS White Quarter / {scene.Rooms.Length} halls, {arcades.GetArrayLength()} arcades, {flights} round trips on foot, {shots} live shots, {pairs} bot pairs, {count} checks");
        return 0;
    }

    // Send two allies in opposite directions, including up and down the same
    // narrow stairs. Swap the order as well: collision steering uses actor IDs.
    private static int CheckWinterTraffic(Scene scene,List<(V From,V To)> orders)
    {
        int pairs=0;
        V Stand(V hint)
        {
            // The western arcade exits onto a snow bank.
            if(scene.TryGroundAt(hint,out var floor)||scene.TryGroundAt(hint+new V(0,0,64),out floor))
                return floor;
            throw new InvalidOperationException("No infantry access at "+hint);
        }
        foreach(bool east in new[]{false,true})
        {
            var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),205);
            var player=new Player(scene);
            g.RestartRound(player,true);
            g.Time=g.freezeEnds+16;
            player.Place(scene,Strongholds.Rear(east),0);
            g.lastEye=player.Eye;
            g.home.Unit=g.rival.Unit=0;
            g.autoEconomy=false;
            Bot Send(int id,V eye,V goal)
            {
                var bot=new Bot{Id=id,Eye=eye,Home=eye,Health=100,IsCt=east,Role=1,
                    NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6};
                g.Bots.Add(bot);
                bot.Tasks.Add(new(goal,true));
                g.BeginTask(bot);
                return bot;
            }
            foreach(var (from,to) in orders)
            {
                g.Bots.Clear();g.ClearMarch();
                V a=Stand(from),b=Stand(to);
                var first=Send(1,a,b);
                var second=Send(2,b,a);
                for(int tick=0;tick<450&&!(g.AtGoal(first)&&g.AtGoal(second));tick++)
                {
                    double dt=tick%2==0?.032:.048;
                    g.Time+=dt;g.UpdateBots(player,dt,tick%2==0);
                    if(!scene.CanOccupy(first.Eye)||!scene.CanOccupy(second.Eye)||
                       Across(first.Eye,second.Eye)<31.97&&Math.Abs(first.Eye.Z-second.Eye.Z)<68)
                        throw new InvalidOperationException($"Infantry overlap at {first.Eye} and {second.Eye}");
                }
                if(!g.AtGoal(first)||!g.AtGoal(second)||(first.Eye-b).Length>65||(second.Eye-a).Length>65)
                    throw new InvalidOperationException($"Blocked route {a} to {b} at {first.Eye} and {second.Eye}");
                pairs++;
            }
        }
        return pairs;
    }
}
