using CadDustLab;
internal static class ArtChecks
{
    internal static void DistantActors(Scene scene,CombatSnapshot state,Action<string,Frame>? save=null)
    {
        // Clear sight line above the port, beyond the old 1050-unit scope cutoff.
        var camera=new CameraPose(new V(850,-500,310),0,-.025);
        var soldier=new ActorView(1,new V(795,700,310),false,.36,0,false){Heading=Math.PI+.55,Speed=110};
        var machine=soldier with{Id=2,Eye=new V(905,700,310),IsCt=true};
        foreach(bool scoped in new[]{false,true})
        {
            var view=state with{PlayerEye=camera.Eye,PlayerYaw=0,Scoped=scoped,Fov=scoped?20:90,
                Weapon=Combat.Catalog.First(w=>w.Id=="orion"),Menu=-1,Freeze=0};
            var basic=scene.Render(view.Time,camera,view with{Actors=new[]{soldier,machine}});
            var equipped=scene.Render(view.Time,camera,view with{Actors=new[]{soldier with{Suit=2},machine with{Suit=3}}});
            foreach(int id in new[]{-2001,-2002})
            {
                int normal=basic.Polygons.Count(p=>p.FaceId==id);
                int armored=equipped.Polygons.Count(p=>p.FaceId==id);
                if(normal==0||armored<=normal)
                    throw new InvalidDataException($"Missing distant armor for {id}, scoped={scoped}: {normal}/{armored}");
            }
            save?.Invoke(scoped?"distant-scope":"distant",equipped);
        }
    }

    internal static void Run(Scene scene,Action<string,Frame> save)
    {
        var p=new Player(scene);
        var g=new Combat(scene,true);
        g.RestartRound(p);
        for(int i=0;i<330;i++)g.Advance(p,default,.025);
        var state=g.Snapshot() with {Notice="",Actors=Array.Empty<ActorView>()};
        DistantActors(scene,state,save);
        var profiles=new HashSet<string>();
        foreach(string name in Combat.Catalog.Select(t=>t.Id))
        {
            var w=Combat.Catalog.Single(x=>x.Id==name);
            var eq=state with{Weapon=w,Ammo=w.Magazine,Reserve=0,Hidden=false,Shift=0};
            var panels=new List<ScreenPolygon>();
            ViewModels.Draw(panels,eq);
            if(panels.Count==0||panels.Any(f=>f.Points.Any(v=>!double.IsFinite(v.X)||!double.IsFinite(v.Y))))
                throw new InvalidDataException("First-person projection "+name);
            if(w.Shape=="pistol"&&panels.SelectMany(f=>f.Points).Any(v=>v.Y< -360&&v.X<245))
                throw new InvalidDataException("Unexpected left cuff "+name);
            if(w.Shape=="pistol")
            {
                var outline=string.Join(",",panels.Select(f=>f.Points.Length));
                if(!profiles.Add(outline))throw new InvalidDataException("Duplicate sidearm mesh "+name);
            }
            save(name,scene.Render(g.Time,p.Camera,eq));
            if(name is "galil" or "glock")save(name=="galil"?"motion":"pistol-motion",scene.Render(g.Time,p.Camera,eq with{Recoil=.56,MoveSpeed=175,WalkPhase=.22}));
        }
        if(profiles.Count!=4)throw new InvalidDataException("Sidearm count");
        var center=new V(827,424,64.03);
        ActorView Body(int i,V point,double age,EndEffect fx,bool machine)=>new(i,point,machine,0,Math.Max(.001,Math.Min(1,age/.6)),false)
            {FallAge=age,Variant=i==2?1:i%3,Heading=-1.24+i*.1,End=fx,Fragment=fx==EndEffect.Burst};
        static CameraPose Camera(V focus,V offset)
        {
            V look=offset*(-1);
            return new(focus+offset,Math.Atan2(look.X,look.Y),Math.Asin(look.Z/look.Length));
        }
        Frame Shot(ActorView[] actors,CameraPose view,Impact[]? fx=null)
        {
            var frame=scene.Render(g.Time,view,state with{Actors=actors,PlayerEye=view.Eye,PlayerYaw=view.Yaw,Hidden=true,Effects=fx??Array.Empty<Impact>()});
            if(frame.Polygons.Any(p=>p.Points.Any(q=>!double.IsFinite(q.X)||!double.IsFinite(q.Y))))
                throw new InvalidDataException("Nonfinite projection");
            return frame;
        }
        void Container(string title,Scene map,V target,V offset)
        {
            var view=Camera(target,offset);
            var level=state;
            if(map.Arena.Demolition)
            {
                var demo=new Combat(map,true);
                var player=new Player(map);
                demo.RestartRound(player);
                for(int i=0;i<330;i++)demo.Advance(player,default,.025);
                level=demo.Snapshot() with{Actors=Array.Empty<ActorView>(),Notice=""};
            }
            var shot=map.Render(level.Time,view,level with{PlayerEye=view.Eye,PlayerYaw=view.Yaw,Hidden=true});
            if(!shot.Polygons.Where(p=>p.FaceId>=0).GroupBy(p=>p.FaceId).Any(group=>group.Count()>=35))
                throw new InvalidDataException("Missing close freight panels "+title);
            save(title,shot);
        }
        Container("freight",scene,new(1048,330,43),new(-155,94,83));
        Container("reefer",scene,new(-1048,392,63),new(187,151,108));
        var foundry=Scene.Load(ArenaDefinition.Foundry);
        Container("cargo",foundry,new(1260,2330,107),new(-57,-166,39));
        var focus=center-new V(0,0,52);
        var close=Camera(focus,new(-128,-32,122));
        var across=Camera(focus,new(122,46,124));
        foreach(var pair in new[]{("fall",.24),("landed",1.58)})
        {
            var people=new[]{Body(1,center+new V(0,-47,0),pair.Item2,EndEffect.Burst,false),
                Body(2,center+new V(0,57,0),pair.Item2,EndEffect.Burst,true)};
            var f=Shot(people,close);
            save(pair.Item1,f);
            save(pair.Item1+"-reverse",Shot(people,across));
            Console.WriteLine($"{pair.Item1} meshes {f.Polygons.Count(x=>x.FaceId==-2001)}/{f.Polygons.Count(x=>x.FaceId==-2002)}");
        }
        var line=new[]{Body(1,center+new V(0,-35,0),2,EndEffect.None,false),Body(4,center+new V(0,44,0),2,EndEffect.None,true)};
        save("fallen-squad",Shot(line,close));
        var slope=scene.GroundNear(new V(530,-192,196));
        save("hillside",Shot(new[]{Body(3,slope,1.3,EndEffect.Helmet,false)},Camera(slope-new V(0,0,55),new(60,-55,75))));
        foreach(var kind in Enum.GetValues<EndEffect>())
        {
            int Count(double age)=>Shot(new[]{Body(2,center,age,kind,false)},close).Polygons.Count(x=>x.FaceId==-2002);
            if(Count(.18)==0||((kind is EndEffect.Mist or EndEffect.Acid)!=(Count(1.65)==0)))
                throw new InvalidDataException("Body lifetime "+kind);
        }
        var times=new List<double>();
        int max=0,visible=0;
        var camera=Camera(focus,new(-186,0,172));
        var hits=Enumerable.Range(0,48).Select(i=>new Impact(center+new V(0,i*5-120,-26),g.Time-.15,true){Spark=i%2==0}).ToArray();
        for(int tick=-10;tick<150;tick++)
        {
            double age=Math.Max(.01,tick*.009);
            var bodies=Enumerable.Range(1,15).Select(i=>Body(i,center+new V(((i-1)/5-1)*59,((i-1)%5-2)*72,0),age,EndEffect.Burst,i%2==0)).ToArray();
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            var frame=Shot(bodies,camera,age<.43?hits:null);
            var vectors=VectorBatch.Build(frame);
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            if(vectors.Chunks.Length==0)throw new InvalidDataException("Empty CAD frame");
            if(tick>=0)times.Add(ms);
            max=Math.Max(max,frame.Polygons.Count);
            if(tick==34)
            {
                visible=frame.Polygons.Where(p=>p.FaceId is <=-2001 and >=-2015).Select(p=>p.FaceId).Distinct().Count();
                save("fall-stress",frame);
            }
        }
        if(visible!=15)throw new InvalidDataException("Incomplete stress frame");
        times.Sort();
        Console.WriteLine($"Simultaneous falls {visible}/15. Scene + CAD batch only. n={times.Count} p50={times[75]:F2}ms p95={times[142]:F2}ms max={times[^1]:F2}ms over 33.3ms={times.Count(t=>t>1000d/30)} peak polygons={max}");
    }
}
