using System.Text.Json;

namespace CadDustLab;

public sealed partial class Combat
{
    private static int CheckPortLayout()
    {
        var map=ArenaDefinition.Port;
        using var level=typeof(Scene).Assembly.GetManifestResourceStream(map.SceneResource)!;
        using var parsed=JsonDocument.Parse(level);
        using var chart=typeof(Scene).Assembly.GetManifestResourceStream(map.PlanResource)!;
        using var plan=JsonDocument.Parse(chart);
        var scene=Scene.Load(map);
        int checks=0,paths=0,drives=0;
        var errors=new List<string>();
        void Test(bool ok,string label)
        {
            checks++;
            if(!ok)errors.Add(label);
        }
        var ground=parsed.RootElement.GetProperty("harbor").GetProperty("ground");
        Test(ground.GetRawText()==plan.RootElement.GetProperty("harbor").GetProperty("ground").GetRawText(),
            "Chart and world shoreline mismatch");
        var hulls=plan.RootElement.GetProperty("walls").EnumerateArray().Where(w=>
            w.TryGetProperty("hull",out var tag)&&tag.GetBoolean()).ToArray();
        Test(hulls.Length>0,"No ship hulls on chart");
        foreach(var wall in hulls)
        {
            var p=wall.GetProperty("points");
            var mid=new V((p[0][0].GetDouble()+p[2][0].GetDouble())*.5,
                (p[0][1].GetDouble()+p[2][1].GetDouble())*.5,64.03);
            Test(!scene.CanOccupy(mid),"Chart marks a walkable spot as a ship");
        }
        var port=Harbor.Read(parsed.RootElement)!;
        Test(port.At(410,2420)==Harbor.Soil.Pier&&port.At(-1230,1740)==Harbor.Soil.Pier&&
            port.At(2538,2678)==Harbor.Soil.Pier,"Pier approaches");
        Test(port.At(4570,2210)==Harbor.Soil.Strand&&port.At(-1670,3250)==Harbor.Soil.Salt,
            "Dry beach and salt flat");
        foreach(int rows in new[]{25,96,144,216,336,480})
        foreach(var row in port.Fog(rows))
        {
            double end=TacticalView.West;
            foreach(var run in row)
            {
                Test(Math.Abs(run.L-end)<.001&&run.R>run.L,"Fog gap or overlap");
                end=run.R;
            }
            Test(end==TacticalView.East,"Incomplete fog row");
        }
        Test(scene.LetteringMarkCount>0,"Port number missing");
        foreach(var area in scene.Navigation.Areas.Values)
        {
            var p=area.Center;
            if(!scene.TryGroundAt(p,out var floor)||Math.Abs(floor.Z-p.Z)>32)
                errors.Add($"Blocked cell {area.Id} / {p} / {floor}");
            checks++;
        }
        V P(double x,double y)=>new(x,y,64.03);
        void Walk(V a,V b)
        {
            bool open=scene.TryGroundAt(a with{Z=scene.RoadLevel(a)},out var pos);
            var delta=b-a;
            int n=(int)Math.Ceiling(delta.Length/4);
            for(int i=1;i<=n&&open;i++)
                open=scene.TryWalk(pos,delta*(1d/n),out pos)&&scene.CanOccupy(pos);
            Test(open&&Across(pos,b)<1,$"Broken cut {a} to {b} near {pos}");
        }
        // Open ends and the breach are physically traversable, not just paint.
        foreach(var (a,b) in new[]{
            (P(-1140,2582),P(-276,2582)),(P(1071,1095),P(2055,1095)),
            (P(422,1120),P(422,1780)),(P(3314,3165),P(4413,3165)),
            (P(127,632),P(787,632)),
            (P(-2241,660),P(-1777,660)),(P(3502,760),P(3977,760)),
            (P(4640,3344),P(5270,3344)),(P(-1604,-87),P(-633,-87)),(P(861,292),P(861,842))})
        {
            Walk(a,b);Walk(b,a);
        }
        Test(scene.Trace(P(210,630) with{Z=140},P(571,630) with{Z=140})<.6,"Pier scales overhead cover");
        Test(scene.Trace(P(4791,3290),P(4791,3750))<.6,"Missing beached tug");
        Test(scene.Trace(P(-2210,694) with{Z=151},P(-1780,694) with{Z=151})<.4,"Customs crossbeam");
        Test(scene.Trace(P(1690,1110),P(1690,1600))<.5,"No solid freighter");
        Test(scene.Trace(P(-1020,1880),P(-310,1880))<.64,"No solid wreck");
        Test(scene.Trace(P(-1020,2582),P(-310,2582))>.999,"Breach blocks fire");
        Test(scene.Trace(new(3365,1250,275),new(3365,1720,275))>.999&&
             scene.Trace(new(3190,1250,275),new(3190,1720,275))<.6,"Missing or obstructed bridge break");
        Test(scene.Trace(new(2030,1820,418),new(2030,2400,418))>.999&&
             scene.Trace(new(2340,1820,418),new(2340,2400,418))<.6,"Severed crane boom");
        Test(!scene.OpenColumn(P(422,1512))&&scene.OpenColumn(P(422,3264)),"Crane versus pier landing");
        Test(!scene.OpenColumn(P(-1350,-58))&&scene.OpenColumn(P(-862,-58)),"Ruined shed versus open roof");
        Test(scene.Trace(P(452,2710),P(809,2710))<1,"High quay cover is not solid");
        foreach(var from in scene.TerroristSpawns.Concat(scene.CounterSpawns))
        foreach(var to in Enumerable.Range(0,Sector.Count).Select(Sector.Location)
            .Append(Strongholds.Approach(from.X<864)))
        {
            var path=scene.Navigation.Path(from,to);
            Test(path.Count>1,$"No path {from} -> {to}");
            var prev=from;
            foreach(var p in path.Append(to))
            {
                if(!scene.CanOccupy(p)||scene.Trace(prev,p)<.999)
                    errors.Add($"Portal {prev} to {p} ({from} -> {to})");
                checks++;prev=p;
            }
            paths++;
        }
        foreach(bool east in new[]{false,true})
        foreach(int unit in new[]{1,2})
        foreach(var destination in new[]{P(-1840,1840),P(415,2840),P(4650,3240),P(1600,-1630),P(950,523)})
        {
            var path=scene.Roads!.Path(Strongholds.Bay(east),destination,unit,Array.Empty<ShelterWall>());
            Test(path.Count>0&&Across(path[^1],destination)<200,$"Vehicle {unit} east={east} to {destination}");
            drives++;
        }
        foreach(bool east in new[]{false,true})
        {
            var assault=new Combat(scene,true);
            var player=new Player(scene);
            assault.RestartRound(player,true);
            assault.Time=assault.freezeEnds+40;
            // The centre alone can be free while a corner of the new lab
            // intersects a warehouse, clipping the last portal of the engineer.
            var lab=CampusPad(CampusSlot(east,true))+SocketHeight;
            var works=CampusPad(CampusSlot(east,false))+SocketHeight;
            foreach(int x in new[]{-1,0,1})
            foreach(int y in new[]{-1,0,1})
            {
                Test(scene.CanOccupy(lab+new V(68*x,66*y,0)),$"Lab footprint east={east} {x}/{y}");
                Test(scene.CanOccupy(works+new V(98*x,79*y,0)),$"Factory footprint east={east} {x}/{y}");
            }
            // Test real work points and the last stride, not just a path
            // to a nearby grid cell. No teleportation or enlarged tool range.
            foreach(var approach in new[]{works,Strongholds.Rear(east),BaseGenerator(east)})
            {
                var engineer=new Bot{Role=3,Eye=approach,IsCt=east};
                var job=assault.NewSite(engineer,Purchase.Lab,CampusSlot(east,true),true);
                Test(job!=null,$"Lab work point east={east} from {approach}");
                if(job==null)continue;
                var route=scene.Navigation.Path(approach,job.Site);
                Test(route.Count>0&&(route[^1]-job.Site).Length+14<65&&scene.Trace(route[^1],job.Site)>.999,
                    $"Lab approach east={east} from {approach} to {job.Site}");
            }
            int gate=Strongholds.Gate(east),side=east?1:-1;
            var rifleman=new Bot{Id=77,Eye=Strongholds.Approach(east),Health=100,IsCt=!east,WeaponId="ak47"};
            Test(!assault.AttackBase(rifleman)&&rifleman.FiredAt<0,"Shielded base");
            assault.sectors[gate]=new(gate,side,side,false);
            var core=assault.BaseFor(east);
            int before=core.Integrity;
            Test(assault.AttackBase(rifleman)&&rifleman.FiredAt==assault.Time&&core.Integrity<before&&
                 assault.trails[^1].Source==rifleman.Id&&assault.trails[^1].Gun==rifleman.WeaponId,
                 "Core shot missing or not attributed");
            int after=core.Integrity;
            Test(assault.AttackBase(rifleman)&&core.Integrity==after,"Duplicate core shot");
        }
        foreach(var e in errors.Distinct().Take(22))Console.WriteLine(e);
        Console.WriteLine($"{(errors.Count==0?"PASS":"FAIL")} Port 17 / {scene.Navigation.Areas.Count} navigation cells / {paths} infantry routes / {drives} vehicle routes / {checks} checks / {errors.Count} errors");
        return errors.Count==0?0:1;
    }
}
