using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using CadDustLab;

internal static class AuroraChecks
{
    private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    private static void Put(object obj,string name,object value)
    {
        if(obj.GetType().GetField(name,Flags) is {} f)f.SetValue(obj,value);
        else obj.GetType().GetProperty(name,Flags)!.SetValue(obj,value);
    }
    private static object Read(object obj,string name)=>obj.GetType().GetField(name,Flags) is {} f
        ?f.GetValue(obj)!:obj.GetType().GetProperty(name,Flags)!.GetValue(obj)!;
    private static void Invoke(Combat game,string name,params object[] args)=>typeof(Combat).GetMethod(name,Flags)!.Invoke(game,args);
    public static void Run(string folder,Action<string,Frame> save,Action<Frame>? paint=null)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"aurora-check.txt"),false){AutoFlush=true};
        void Check(bool ok,string step)
        {
            if(!ok)throw new InvalidOperationException("AURORA / "+step);
            report.WriteLine("OK "+step);
        }
        var scene=Scene.Load(ArenaDefinition.Port);
        var item=Combat.Catalog.Single(w=>w.Id=="aurora");
        var origin=new V(-1250,672,178);
        var camera=new CameraPose(origin,Math.PI/2,0);
        Combat g=null!;
        Player p=null!;
        void Reset(bool battle=true)
        {
            Put(scene,"Shelters",Array.Empty<ShelterWall>());
            g=new Combat(scene,battle);p=new Player(scene);
            g.RestartRound(p,true);g.Bots.Clear();
            Put(g,"Time",12d);Put(g,"Weapon",item);
            Put(g,"primary",item.Id);Put(g,"suit",2);
            Put(p,"Eye",camera.Eye);Put(p,"Yaw",camera.Yaw);
            Put(g,"lastEye",p.Eye);Put(g,"lastYaw",p.Yaw);
            ((Dictionary<string,int>)Read(g,"magazines"))[item.Id]=item.Magazine;
            foreach(string side in new[]{"home","rival"})Put(Read(g,side),"Unit",0);
        }
        Combat.Bot Actor(int id,double x,double y=0,bool rival=true)
        {
            var b=new Combat.Bot{Id=id,Enemy=rival,IsCt=rival,Eye=origin+new V(x,y,20),NextShot=999,
                Health=100,Heading=-Math.PI/2,Home=origin+new V(x,y,20)};
            g.Bots.Add(b);return b;
        }
        void Picture(string name,CameraPose view,CombatSnapshot state)
        {
            var image=scene.Render(0,view,state);
            Check(image.Polygons.Any(p=>p.FaceId==-5028),"visible stream "+name);
            var blooms=(System.Collections.IList)Read(image,"Flames");
            Check(blooms.Count>0&&blooms.Count<=128,"bounded projected fire "+name);
            save(name,image);
        }
        var fire=new GameInput(Fire:true);
        // Use the real wheel decoder. Multiple notches in the same frame
        // change nozzle aperture without cycling out of the weapon.
        void Turn(int direction,bool trigger=false)
        {
            var keys=new KeyActions();keys.Wheel(direction*120);
            g.Step(.01,p,new GameInput(Fire:trigger,Actions:keys.Drain()));
        }
        Reset();
        var outer=Actor(1,111,70);var distant=Actor(2,608);
        Turn(-8);Turn(-1,true);
        var fan=g.Snapshot().Streams.Single();
        Check(g.Weapon.Id=="aurora"&&g.Snapshot().FlameMetres==4&&Math.Abs(fan.End(0).X-origin.X-144)<.1&&
            Math.Abs(fan.Across.Length-108)<.01&&outer.Health<100&&distant.Health==100,"wide at 4 m, fringe only");
        Picture("aurora-wide",camera,g.Snapshot());
        double outerLife=outer.Health;
        Turn(8,true);Turn(8,true);Turn(1,true);
        Check(g.Shots==1&&g.Ammo==49&&g.Snapshot().FlameMetres==20&&g.Snapshot().Streams.Single().Across.Length==36,
            "instant adjustment without free sample");
        for(int t=0;t<6;t++)g.Step(.01,p,fire);
        var lance=g.Snapshot().Streams.Single();
        Check(Math.Abs(lance.End(0).X-origin.X-720)<.05&&distant.Health<100&&outer.Health==outerLife&&g.Ammo==48,
            $"narrow at 20 m, distant only {lance.End(0)} {distant.Health} {outer.Health}");
        Picture("aurora-long",camera,g.Snapshot());
        for(int m=19;m>=4;m--)
        {
            Turn(-1);
            Check(g.Snapshot().FlameMetres==m&&g.Weapon.Id=="aurora","scroll to "+m);
        }
        Turn(8);
        Check(g.Snapshot().FlameMetres==12,"return to nominal width");
        Reset();
        Check(scene.Trace(origin,origin+new V(item.Range,0,0))==1,"clear test lane");
        var assault=Actor(1,182,0);
        Check(g.Fire(camera)&&assault.Health==90,"medium assault plating / heat 14 x .68");
        Reset();
        var one=Actor(1,182,0);var two=Actor(2,360,40);
        one.Role=two.Role=2; // original two light targets
        var ally=Actor(3,211,0,false);
        var far=Actor(4,470);var wide=Actor(5,310,-108);
        Check(g.Fire(camera),"immediate response");
        var hot=g.Snapshot();
        var jet=hot.Streams.Single();
        Check(g.Shots==1&&g.Hits==1&&g.Ammo==49&&hot is {Flash:false,Recoil:0,Trails.Length:0},"one charge, no generic shot");
        Check(100-one.Health==100-two.Health&&one.Health==82,"two visible actors once each, including range extension");
        Check(ally.Health==100&&far.Health==100&&wide.Health==100,"allies and out-of-volume actors excluded");
        Check(hot.HeatResult is {Count:2,Loss:36}&&hot.Dealt==36&&jet.Contacts.Length==2,"shared hit feedback");
        Check(jet.Reach.Length==37&&Math.Abs(jet.End(0).X-origin.X-item.Range)<.05,"world strip ends at field boundary");
        Check(!g.Fire(camera)&&g.Ammo==49,"no extra spend on same tick");
        var options=new JsonSerializerOptions{IgnoreReadOnlyProperties=true,MaxDepth=20};
        var bytes=JsonSerializer.SerializeToUtf8Bytes(hot,options);
        var copy=JsonSerializer.Deserialize<CombatSnapshot>(bytes,options)!;
        Check(copy.Streams.Single().End(19)==jet.End(19)&&copy.HeatResult==hot.HeatResult&&bytes.Length<262144,"stream and HUD survive room packet");
        Picture("aurora-contact",camera,hot);
        Picture("aurora-side",new CameraPose(origin+new V(190,-320,35),0,-.1),hot with{Hidden=true,HeatResult=null,HitMarker=false});
        g.Step(.02,p,default);
        Check(g.Snapshot().Streams.Length==0&&g.Ammo==49,"release stops instantly");

        Reset();
        var shielded=Actor(1,284,-25);var clear=Actor(2,284,36);
        var wall=new ShelterWall(origin+new V(126,-100,-86),origin+new V(126.25,4,50),0);
        Put(scene,"Shelters",new[]{wall});g.Fire(camera);
        var clipped=g.Snapshot().Streams.Single();
        Check(shielded.Health==100&&clear.Health<100,"half-cover blocks its own side only");
        Check(clipped.Reach.Any(n=>n<ushort.MaxValue)&&clipped.Reach.Any(n=>n==ushort.MaxValue),"independent edge and opening");
        Check(Enumerable.Range(0,clipped.Reach.Length).Where(i=>clipped.Reach[i]<ushort.MaxValue).All(i=>Math.Abs(clipped.End(i).X-wall.Low.X)<.02),
            "all obstructed rays rendered on near wall face");
        Reset();
        var behind=Actor(1,257);
        Put(scene,"Shelters",new[]{wall with{High=wall.High+new V(0,92,0)}});
        g.Fire(camera);
        Check(g.Snapshot().HeatResult==null&&behind.Health==100&&g.Hits==0,"thin wall stops all damage");
        Picture("aurora-wall",camera,g.Snapshot());
        Reset();
        var baseCam=new CameraPose(Strongholds.Beacon(true)-new V(245,0,0),Math.PI/2,0);
        g.Fire(baseCam);
        Check(g.Snapshot().HeatResult is {Shield:true,Loss:0}&&g.Hits==0,"base shield");
        Reset();
        var sites=(Sector[])Read(g,"sectors");
        sites[3]=sites[3] with{Owner=1};
        var exposed=Read(g,"rival");
        int integrity=(int)Read(exposed,"Integrity");
        g.Fire(baseCam);
        Check(g.Snapshot().HeatResult is {Shield:false,Count:1,Loss:>0} impact&&
            integrity-(int)Read(exposed,"Integrity")==impact.Loss,"open base loses displayed integrity once");
        Reset();
        var hull=Read(g,"rival");Put(hull,"Position",origin+new V(268,0,0));Put(hull,"Unit",2);Put(hull,"Hull",390);
        var after=Actor(4,372);
        g.Fire(camera);
        Check((int)Read(hull,"Hull")==390&&after.Health==100&&g.Hits==0,"armour stops heat, actor behind it protected");
        Reset();
        var last=Actor(2,240);last.Health=4;
        g.Fire(camera);
        Check(last.End==EndEffect.Heat&&g.Kills==1&&g.Snapshot().HeatResult is {Loss:4,Knockout:true},"final impact capped at remaining HP");
        Reset();
        g.Step(.01,p,fire);
        var first=g.Snapshot().Streams.Single();
        Put(p,"Yaw",p.Yaw+.48);g.Step(.02,p,fire);
        Check((first.End(0)-g.Snapshot().Streams.Single().End(0)).Length>130&&g.Shots==1,"intermediate camera frame updates visuals only");
        g.Step(.01,p,new GameInput(Fire:true,Actions:new[]{(int)'B'}));
        Check(g.Snapshot().Streams.Length==0&&g.Ammo==49,"menu interrupts");
        Reset();g.Fire(camera);g.RestartRound(p,true);
        Check(g.Snapshot() is {Streams.Length:0,HeatResult:null},"round reset");

        foreach(double dt in new[]{1.0/120,1.0/30,.08})
        {
            // Use the practice scene to exclude autonomous defenses from the damage total.
            Reset(false);
            var audio=new List<Sound>();g.Played+=audio.Add;
            var target=Actor(1,240);target.Role=2;target.Health=2000;
            Put(g,"rescuer",target.Id);
            var fixedEye=target.Eye;
            bool continuous=true;
            if(dt==.08)g.RecordMatches("Benchmark",Path.Combine(folder,"aurora-demo"));
            double start=g.Time;
            for(int i=0;i<Math.Round(1.6/dt);i++)
            {
                target.Eye=fixedEye;
                g.Step(dt,p,fire);
                continuous&=g.Snapshot().Streams.Length==1;
            }
            Check(continuous&&g.Shots==20&&g.Ammo==30&&g.Hits==20&&target.Health==2000-20*18,
                FormattableString.Invariant($"sustained {dt:F6} / {g.Time-start:F3}s / {g.Shots} charges / {g.Hits} hits / {target.Health:F1} HP"));
            Check(audio.Count(x=>x==Sound.Torch) is >=8 and <=11&&!audio.Contains(Sound.Shot),"overlapping audio cadence");
            if(dt==.08)
            {
                var second=Actor(2,382,-38);second.Health=2000;
                var secondEye=second.Eye;
                for(int i=0;i<5;i++){target.Eye=fixedEye;second.Eye=secondEye;g.Step(.08,p,fire);}
                g.Step(.08,p,default);g.EndRecording();
                var latest=Directory.GetFiles(Path.Combine(folder,"aurora-demo"),"*.html").OrderBy(x=>x).Last();
                var rows=File.ReadAllLines(latest).Where(x=>x.StartsWith("<script>frames.push(")).ToArray();
                int count=0,groups=0,peak=0,marks=0,paths=0;
                foreach(var line in rows)
                {
                    using var doc=JsonDocument.Parse(line["<script>frames.push(".Length..^")</script>".Length]);
                    var h=doc.RootElement.GetProperty("heat");
                    if(h.ValueKind!=JsonValueKind.Object)continue;
                    count+=h.GetProperty("samples").GetInt32();groups+=h.GetProperty("groups").GetInt32();
                    peak=Math.Max(peak,h.GetProperty("peak").GetInt32());
                    var points=h.GetProperty("contacts");
                    if(points.GetArrayLength()==2&&Math.Abs(points[0][0].GetInt32()-points[1][0].GetInt32())>110)marks=2;
                    if(h.GetProperty("paths").GetArrayLength()==12)paths+=h.GetProperty("samples").GetInt32();
                }
                Check(count==25&&groups==5&&peak==2,"replay counts groups once per sample");
                Check(marks==2&&paths==25,"replay separates both contact rings and retains five clipped paths");
            }
        }
        Reset();
        ((Dictionary<string,int>)Read(g,"magazines"))[item.Id]=1;
        g.Step(.08,p,fire);g.Step(.08,p,fire);g.Step(.08,p,fire);
        Check(g.Shots==1&&g.Ammo==0&&g.Snapshot().Streams.Length==0,"empty supply clears effect without further charges");
        Reset();
        var source=Actor(1,220);source.WeaponId="aurora";
        Invoke(g,"CastAurora",source,p,source.Eye,(p.Eye-source.Eye-new V(0,0,21)).Unit,false,item.Damage);
        Check(g.Health<100&&g.Snapshot().HeatResult==null&&g.Snapshot().Streams.Single().Source==1,"other faction stream");
        Reset();
        var peer=Actor(1,15,0,false);var unit=Actor(2,262);
        Put(g,"seat",peer);
        Invoke(g,"CastAurora",peer,null!,peer.Eye,new V(1,0,-.04).Unit,false,item.Damage);
        Check(unit.Health<100&&Read(g,"peerHeatResult") is AuroraResult {Count:1}&&g.Snapshot().HeatResult==null,"peer feedback is private");
        var losses=new Dictionary<DamageType,int>();
        foreach(var type in new[]{DamageType.Heat,DamageType.Acid,DamageType.Plasma,DamageType.Standard})
        {
            Reset();int old=g.Armor;g.HurtPlayer(20,p,null,type);losses[type]=old-g.Armor;
        }
        Check(losses[DamageType.Heat]==5&&losses[DamageType.Standard]==10&&losses[DamageType.Plasma]==20&&losses[DamageType.Acid]==25,"distinct protection costs");
        Check(Balance.Factor(DamageType.Heat,Plating.Heavy)<Balance.Factor(DamageType.Heat,Plating.Light)&&
            Balance.Factor(DamageType.Acid,Plating.Heavy)>Balance.Factor(DamageType.Acid,Plating.Light),"opposed suit profiles");
        var clip=GameAudio.Clip(Sound.Torch);
        Check(clip.Length>5000&&clip.Skip(clip.Length/2).Take(1000).Max(x=>Math.Abs((int)x))>800,"audible sustain");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        {
            scene=Scene.Load(map);
            Reset();
            var start=scene.GroundNear(scene.TerroristSpawns[0]);
            double yaw=Enumerable.Range(0,16).Select(i=>Math.PI/2+(i%2==0?i:-i)*Math.PI/16)
                .OrderByDescending(y=>scene.Trace(start,start+new V(Math.Sin(y),Math.Cos(y),-.034)*item.Range)).First();
            var pose=new CameraPose(start,yaw,-.034);
            Put(p,"Eye",pose.Eye);Put(p,"Yaw",pose.Yaw);Put(g,"lastEye",pose.Eye);Put(g,"lastYaw",pose.Yaw);
            g.Fire(pose);
            var state=g.Snapshot();
            var tag=map.Demolition?"hall":map.Snow?"snow":"port";
            Picture("aurora-"+tag,pose,state);
            Picture("aurora-"+tag+"-phase",pose,state with{Time=state.Time+.09});
        }
        // Unlike acid, PHASE leaves the surface untouched. Check the real
        // damage paths on snow and the rendered poses for both armies.
        scene=Scene.Load(ArenaDefinition.Glacier);
        var phase=Combat.Catalog.Single(w=>w.Id=="phase");
        foreach(bool machine in new[]{false,true})
        {
            Reset();
            var b=Actor(27,100);b.IsCt=machine;b.Eye=scene.GroundNear(scene.TerroristSpawns[0]);
            Invoke(g,"Damage",b,4000d,true,b.Eye,null!,null!,false,null!,phase,null!,null!,null!);
            var shot=g.Snapshot();
            Check(b.End==EndEffect.Mist&&shot.Debris.Length==0&&!shot.Effects.Any(),
                "PHASE no liquid or impact "+machine);
            Reset();Put(g,"PlayerTeam",machine?Team.CT:Team.T);
            Put(p,"Eye",b.Eye);
            g.HurtPlayer(4000,p,null,DamageType.Plasma,EndEffect.Mist);
            Check(g.Dead&&g.Snapshot().Debris.Length==0,"PHASE player no pool "+machine);
            Reset();Invoke(g,"MarkGround",b.Eye,machine);
            Check(g.Snapshot().Debris.Length==1,"ordinary mark control "+machine);
        }
        scene=Scene.Load(ArenaDefinition.Port);Reset();
        foreach(bool machine in new[]{false,true})
        {
            var centre=scene.GroundNear(new V(-1090,672,178));
            var view=new CameraPose(centre+new V(-175,0,50),Math.PI/2,-.34);
            var ages=new[]{0,.132,.209,.267,.372};
            ActorView Target(double age,int id)=>new(id,centre+new V(0,(2-id)*56,0),machine,.1,Math.Min(1,age/.6),false)
                {Suit=2,Heading=-1.73,Kit="galil",End=EndEffect.Mist,FallAge=age};
            var visible=ages.Select((age,i)=>Target(age,i)).ToArray();
            Frame Shot(ActorView[] actors)=>scene.Render(g.Time,view,g.Snapshot() with{
                PlayerEye=view.Eye,PlayerYaw=view.Yaw,Actors=actors,Hidden=true,Notice="",Effects=Array.Empty<Impact>()});
            var shot=Shot(visible);
            save("phase-"+(machine?"collective":"dominion"),shot);
            var heights=new List<double>();
            foreach(double age in new[]{.02,.16,.29,.45,.9})
            {
                var parts=Shot(new[]{Target(age,2)}).Polygons.Where(x=>x.FaceId==-2002).ToArray();
                if(age>.8)Check(parts.Length==0,"PHASE clear "+machine);
                else
                {
                    Check(parts.Length>0,"PHASE visible "+machine+" "+age);
                    heights.Add(parts.SelectMany(x=>x.Points).Average(v=>v.Y));
                }
            }
            Check(heights.Last()>heights.First(),"PHASE rises above origin "+machine);
        }
        if(paint!=null)
        {
            scene=Scene.Load(ArenaDefinition.Port);
            Reset();
            for(int i=1;i<=15;i++)Actor(i,110+i*34,(i%3-1)*35).Health=10000;
            // Render the paired benchmark through the same reusable buffers as the live window.
            // The DLL checker is a separate assembly. Bind once outside the timed loop.
            var type=typeof(Scene).Assembly.GetType("CadDustLab.DisplayProjection",true)!;
            var draw=type.GetMethod("Draw",Flags)!.CreateDelegate<Func<Scene,double,CameraPose?,CombatSnapshot?,Frame>>(
                Activator.CreateInstance(type,nonPublic:true));
            var watch=new Stopwatch();
            using var timing=new StreamWriter(Path.Combine(folder,"aurora-perf.txt"));
            // Compare paired frames in alternating order after a common warm-up.
            var timings=new[]{new List<double>(120),new List<double>(120)};
            int[] polys={0,0};
            for(int i=0;i<150;i++)
            {
                Put(g,"Time",g.Time+.016);
                for(int j=0;j<2;j++)
                {
                    int k=(i+j)%2;
                    watch.Restart();
                    if(k==1&&i%5==0)g.Fire(camera);
                    var state=g.Snapshot();
                    if(k==0)state=state with{Streams=Array.Empty<AuroraJet>(),HeatResult=null,HitMarker=false};
                    var frame=draw(scene,0,camera,state);
                    paint(frame);
                    watch.Stop();
                    if(i>=30)timings[k].Add(watch.Elapsed.TotalMilliseconds);
                    polys[k]=Math.Max(polys[k],frame.Polygons.Count);
                }
            }
            for(int k=0;k<2;k++)
            {
                bool active=k==1;int max=polys[k];
                var durations=timings[k];durations.Sort();
                timing.WriteLine(FormattableString.Invariant($"stream={active} / 1280x720, 15 actors, 120 frames / p50 {durations[59]:F2} ms / p95 {durations[113]:F2} ms / slow {durations.Count(x=>x>1000.0/30)} / max polygons {max}"));
            }
        }
    }
}
