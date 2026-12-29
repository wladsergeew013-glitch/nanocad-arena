namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckExtractorTraffic()
    {
        int orders=0,probes=0,crossings=0,rebuilds=0,commands=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var player=new Player(scene);
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),532);
                g.RestartRound(player,true);
                g.Time=g.freezeEnds+16;
                g.autoEconomy=false;
                foreach(var craft in g.home.Vehicles.Concat(g.rival.Vehicles))craft.Unit=0;
                g.Bots.Clear();
                player.Place(scene,Strongholds.Rear(east),0);
                g.lastEye=player.Eye;
                foreach(var s in g.sectors)
                    if(g.Destination(s.Center,true,0,1,false) is not {Yard:-1,Flag:var f}||f!=s.Id)
                        throw new InvalidOperationException("Extractor order intercepted sector "+s.Id);
                for(int node=0;node<g.grid.Length;node++)
                    if(g.Destination(g.grid[node].Point,true,0,1,false) is not {Yard:-1,Node:var n}||n!=node)
                        throw new InvalidOperationException("Extractor order intercepted power node "+node);
                for(int i=0;i<g.yards.Length;i++)
                {
                    var yard=g.yards[i];
                    V pad=yard.Point,body=yard.Extractor+new V(0,0,64.03);
                    string site=$"{(map.Snow?"snow":"port")} {(east?"east":"west")} M{i+1}";
                    void Check(bool good,string label)
                    {
                        if(!good)throw new InvalidOperationException($"Extractor / {site} / {label}");
                        probes++;
                    }
                    V Stand(V hint)
                    {
                        Check(scene.TryGroundAt(hint,out var floor),"invalid approach "+hint);
                        return floor;
                    }
                    Bot Soldier(int id,V eye,int role)
                    {
                        var b=new Bot{Id=id,Home=eye,Eye=eye,Health=100,IsCt=east,Role=role,
                            NextShot=1e6,NextCallAt=1e6,RequestAfter=1e6};
                        g.Bots.Add(b);
                        return b;
                    }
                    void Step(int tick)
                    {
                        bool think=tick%2==0;
                        double dt=think?.032:.048;
                        g.Time+=dt;
                        g.UpdateBots(player,dt,think);
                        g.SalvageTick(dt,player);
                        foreach(var b in g.Bots)
                            if(!scene.CanOccupy(b.Eye)||Across(b.Eye,player.Eye)<31.97)
                                throw new InvalidOperationException($"Extractor / {site} / obstacle or actor overlap at {b.Eye}");
                    }
                    void Build(V from)
                    {
                        g.Bots.Clear();g.ClearMarch();
                        var worker=Soldier(1,Stand(from),3);
                        var job=g.NewSite(worker,Purchase.Reclaim,-1-i,true);
                        Check(job!=null&&g.ToolReach(job.Site,-1-i)&&!yard.Housing.Overlaps(job.Site,false),"no work site");
                        g.StartJob(worker,job!);
                        for(int tick=0;tick<450&&worker.Project!=null;tick++)Step(tick);
                        var result=g.yards[i];
                        Check(result.Hull==ExtractorHull&&result.Owner==g.Side&&!result.Waiting&&worker.Project==null,
                            $"assembly failed from {from} at {worker.Eye} / {result}");
                        Check(scene.CanOccupy(pad)&&!scene.CanOccupy(body),"pad or housing collision");
                        Check(scene.ExtractorCells(i).Length==1&&scene.Navigation.BlockedPassages?.Contains(scene.ExtractorCells(i)[0])==true,
                            "dynamic housing must block one cell");
                        orders++;
                    }

                    void CheckDeliveries()
                    {
                        var from=Stand(pad-new V(96,0,0));
                        var open=Stand(pad-new V(52,0,0));
                        var lip=body-new V(46,0,0);
                        // This position fits an infantry hull. Crates and gun
                        // emplacements are wider, including before assembly.
                        Check(scene.CanOccupy(lip)&&g.StationProblem(from,lip).Length>0&&g.Airspace(from,lip).Length>0,
                            "delivery clips into the housing");
                        Check(g.PadConflict(pad)&&!g.ValidFactory(pad),"capsule or plant clips into the housing");
                        Check(!g.PadConflict(open)&&g.OpenForPod(open),"no safe drop on the free side");
                        Check(g.StationProblem(from,pad).Length==0&&g.Airspace(from,pad).Length==0,
                            "crate or station unexpectedly blocked on free ground");
                    }

                    // Every static pad is accessible before the first capture.
                    // Check the whole circle and both the base and upper volume.
                    Check(scene.CanOccupy(pad)&&(Stand(pad)-pad).Length<.1,"pad center");
                    for(int k=0;k<32;k++)
                    {
                        double a=k*Math.PI/16;
                        var p=Stand(pad+new V(Math.Cos(a),Math.Sin(a),0)*YardRadius);
                        Check(Math.Abs(p.Z-pad.Z)<16&&scene.Trace(p,pad)==1,"pad edge "+p);
                    }
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                    {
                        var sample=body+new V(x*ExtractorRadius,y*ExtractorRadius,0);
                        var floor=sample-new V(0,0,64.03);
                        Check(scene.Trace(floor+new V(0,0,ExtractorHeight),floor+new V(0,0,.03))==1,
                            "terrain in extractor housing "+sample);
                    }
                    var previous=scene.Navigation.BlockedPassages?.ToHashSet()??new HashSet<int>();
                    CheckDeliveries();
                    Build(pad+new V(195,0,0));
                    g.Bots.Clear();
                    CheckDeliveries();
                    player.Place(scene,pad,0);g.lastEye=player.Eye;
                    Check(g.InYard(player.Eye,g.yards[i]),"owner off pad");

                    // Keep the owner on the pad and march opposing squadmates
                    // past the live body from both directions without teleporting.
                    foreach(var offset in new[]{new V(145,0,0),new V(0,122,0)})
                    {
                        g.Bots.Clear();g.ClearMarch();
                        var a=Stand(body-offset);var b=Stand(body+offset);
                        Check(scene.Trace(a,b)<1&&scene.Trace(b,a)<1,"machine not in line of fire");
                        var first=Soldier(1,a,1);var second=Soldier(2,b,1);
                        first.Tasks.Add(new(b,true));g.BeginTask(first);
                        second.Tasks.Add(new(a,true));g.BeginTask(second);
                        for(int tick=0;tick<450&&!(g.AtGoal(first)&&g.AtGoal(second));tick++)
                        {
                            Step(tick);
                            if(Across(first.Eye,second.Eye)<31.97)
                                throw new InvalidOperationException($"Extractor / {site} / infantry overlap at {first.Eye} and {second.Eye}");
                        }
                        Check((first.Eye-b).Length<65&&(second.Eye-a).Length<65,
                            $"blocked {a} to {b} / {first.Eye} and {second.Eye}");
                        crossings++;
                    }

                    // Removal must restore exactly the previous set of cells,
                    // retaining other extractors and the breakable wall closures.
                    g.Bots.Clear();
                    player.Place(scene,Strongholds.Rear(east),0);g.lastEye=player.Eye;
                    g.HitExtractor(i,-g.Side,ExtractorHull);
                    Check(g.yards[i].Wrecked&&scene.CanOccupy(body),"machine still solid after collapse");
                    Check(previous.SetEquals(scene.Navigation.BlockedPassages??new HashSet<int>()),"stale or lost NAV closure");
                    var start=Stand(body-new V(0,96,0));var end=Stand(body+new V(0,96,0));
                    Check(scene.Trace(start,end)==1&&scene.Trace(end,start)==1,"solid ray after collapse");
                    for(int k=0;k<24;k++)
                        Check(scene.TryWalk(start,new V(0,8,0),out start,20),"blocked footprint "+start);
                    Check((start-end).Length<.2,"footprint exit");
                    Build(pad-new V(195,0,0));
                    rebuilds++;

                    // Arriving from the east used to stop even a single ordered
                    // guard in the future machine. Repeat the command with a
                    // player on the pad and a full group converging on him.
                    foreach(int count in new[]{1,4,8})
                    {
                        g.Bots.Clear();g.ClearMarch();g.ResetSalvage();
                        player.Place(scene,count==1?Strongholds.Rear(east):pad,0);g.lastEye=player.Eye;
                        Formation mask=0;
                        for(int j=0;j<count;j++)
                        {
                            V offset=j<5?new(151,(j-2)*43,0):new(196,(j-5)*43,0);
                            var b=Soldier(j+1,Stand(pad+(count==1?new V(151,0,0):offset)),1);
                            mask|=Bit(b);
                        }
                        g.OpenCommand();g.Command('R');
                        g.cursor=count==4?body:pad;g.pointer=g.mapView.Plot(g.cursor);
                        if(count==4)g.MapButtons(new GameInput(Aim:true));
                        else
                        {
                            g.SelectGroup(mask);g.Command('B');
                            if(count==1)
                            {
                                g.extendOrder=true;g.cursor=Sector.Location(Strongholds.Gate(east));g.Command('E');g.extendOrder=false;
                                var route=g.Bots[0].Tasks;
                                Check(route.Count==2&&route[0].Yard==i&&route[1].Flag==Strongholds.Gate(east),"queued gate order");
                            }
                        }
                        g.CloseMenu();
                        Check(g.Bots.All(b=>count==4?g.RallyFor(b)!=null:b.Tasks.Count>0&&b.Tasks[0].Yard==i),"map order");
                        for(int tick=0;tick<285&&g.yards[i].Owner!=g.Side;tick++)Step(tick);
                        Check(g.yards[i].Owner==g.Side&&!g.yards[i].Waiting&&g.yards[i].Hull==ExtractorHull,
                            $"assembly blocked by squad of {count}");
                        if(count==1)
                        {
                            var guard=g.Bots[0];g.StepTasks(guard);g.Time+=4.1;g.StepTasks(guard);
                            Check(guard.Tasks.Count==1&&guard.Tasks[0].Flag==Strongholds.Gate(east),"stalled queue after capture");
                        }
                        g.SetRally(null,false,g.Bots);
                        commands++;
                    }
                    g.Bots.Clear();
                    player.Place(scene,Strongholds.Rear(east),0);g.lastEye=player.Eye;
                }
            }
        }
        Console.WriteLine($"PASS Extractor traffic / {orders} engineer orders, {rebuilds} rebuilds, {crossings} crossing pairs, {commands} map orders, {probes} checks");
        return 0;
    }
}
