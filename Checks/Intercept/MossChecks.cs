using System.Reflection;
using System.Text.Json;
using CadDustLab;

// The same fixtures run against the EXE and the loaded plug-in assembly.
// Only initial conditions and scripted actor motion are synthetic.
internal static class MossChecks
{
    private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    private static void Put(object obj,string name,object value)
    {
        if(obj.GetType().GetField(name,Flags) is {} f)f.SetValue(obj,value);
        else obj.GetType().GetProperty(name,Flags)!.SetValue(obj,value);
    }
    private static object Read(object obj,string name)=>obj.GetType().GetField(name,Flags)!.GetValue(obj)!;
    private static void Invoke(Combat game,string name,params object[] args)=>typeof(Combat).GetMethod(name,Flags)!.Invoke(game,args);
    public static void Run(string folder,Action<string,Frame>? save=null)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"moss-check.txt"),false){AutoFlush=true};
        void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("MOSS IX / "+message);
            report.WriteLine("OK "+message);
        }
        var moss=Combat.Catalog.Single(w=>w.Id=="moss");
        var origin=new V(-1250,672,178);
        var forward=new V(1,0,0);
        var camera=new CameraPose(origin,Math.PI/2,0);
        var scene=Scene.Load(ArenaDefinition.Port);
        Combat game=null!;
        Player player=null!;
        void Reset()
        {
            Put(scene,"Shelters",Array.Empty<ShelterWall>());
            player=new Player(scene);
            game=new Combat(scene,true);
            game.RestartRound(player,true);
            Put(game,"Time",12d);
            game.Bots.Clear();
            Put(game,"Weapon",moss);
            ((Dictionary<string,int>)Read(game,"magazines"))[moss.Id]=moss.Magazine;
            foreach(string side in new[]{"home","rival"})Put(Read(game,side),"Unit",0);
            Put(player,"Eye",camera.Eye);
            Put(player,"Yaw",camera.Yaw);
            Put(game,"lastEye",player.Eye);
        }
        Combat.Bot Actor(int id,double x,double y=0,bool rival=true)
        {
            var b=new Combat.Bot{Id=id,Enemy=rival,IsCt=rival,Eye=origin+new V(x,y,20),NextShot=999};
            game.Bots.Add(b);return b;
        }
        void FrameStep(double dt,Action? move=null)
        {
            Invoke(game,"BeginMossFrame");Put(game,"Time",game.Time+dt);move?.Invoke();
            Invoke(game,"TickMoss",player,dt);
        }
        void Finish(double dt=.08,Action? move=null)
        {
            for(int i=0;i<100&&game.Snapshot().MossFlights.Length!=0;i++)FrameStep(dt,move);
            Check(game.Snapshot().MossFlights.Length==0,"flight terminated");
        }
        void Save(string name,CameraPose view)
        {
            var frame=scene.Render(0,view,game.Snapshot());
            Check(frame.Polygons.Count>0,"render "+name);
            save?.Invoke(name,frame);
        }
        Check(scene.Trace(origin,origin+forward*moss.Range)==1,"fixture has a clear lane");
        double reference=-1;
        foreach(double dt in new[]{1.0/120,1.0/30,.08})
        {
            Reset();
            var actor=Actor(1,385);actor.Role=2; // explicit light kit
            var behind=Actor(2,450);
            if(dt==.08)game.RecordMatches("Benchmark",Path.Combine(folder,"moss-review"));
            game.Step(.01,player,new GameInput(Fire:true));
            Check(game.Shots==1&&game.Ammo==moss.Magazine-1&&game.Snapshot().MossFlights.Length==1&&game.Hits==0,"launch counted exactly once");
            actor.Eye=origin+new V(385,0,20);behind.Eye=origin+new V(450,0,20);
            Check(actor.Health==100&&game.Snapshot().Trails.Length==0,"no instant damage or duplicate tracer");
            FrameStep(.08);FrameStep(.08);
            var airborne=game.Snapshot();
            Check(airborne.MossSplashes.Length==0&&airborne.MossNotice==null&&airborne.MossFlights[0].Center.X>origin.X+200,"moving before contact");
            if(dt==.08)Save("moss-flight",camera);
            Put(game,"Weapon",Combat.Catalog[0]);
            Finish(dt);
            var state=game.Snapshot();
            var m=state.MossSplashes.Single();
            Check(m.Kind==MossTarget.Actor&&m.Target==1&&m.Source==0&&m.Side==1&&actor.Health==m.After&&m.Before==100&&m.Loss==37&&behind.Health==100,"first body only and frozen kit");
            Check(m==state.MossNotice&&state.HitMarker&&game.Hits==1&&state.Dealt==m.Loss,"contact, HUD and damage agree");
            if(reference<0)reference=m.Flight;
            Check(Math.Abs(m.Flight-reference)<1e-8&&Math.Abs(m.Point.X-origin.X-372)<.001,
                FormattableString.Invariant($"step {dt:F6} / contact {m.Flight:F6} / x {m.Point.X:F3}"));
            if(dt==.08)
            {
                Put(game,"Weapon",moss);
                Save("moss-contact",camera);
                game.EndRecording();
                var latest=Directory.GetFiles(Path.Combine(folder,"moss-review"),"*.html").OrderBy(x=>x).Last();
                var rows=File.ReadAllLines(latest).Where(x=>x.StartsWith("<script>frames.push(")).ToArray();
                var marks=rows.SelectMany(x=>{
                    using var doc=JsonDocument.Parse(x["<script>frames.push(".Length..^")</script>".Length]);
                    var array=doc.RootElement.GetProperty("moss");
                    return array.ValueKind==JsonValueKind.Array?array.EnumerateArray().Select(e=>e.Clone()).ToArray():Array.Empty<JsonElement>();
                }).ToArray();
                var row=marks.Single();
                Check(row.GetProperty("kind").GetString()=="Actor"&&row.GetProperty("target").GetInt32()==1&&
                    row.GetProperty("left").GetDouble()==Math.Ceiling(m.After)&&Math.Abs(row.GetProperty("x").GetDouble()-m.Point.X)<.001&&
                    row.GetProperty("ms").GetInt32()==Math.Round(m.Flight*1000),"final journal flush preserved contact");
            }
            for(int i=0;i<7;i++)FrameStep(.08);
            Check(game.Hits==1&&game.Snapshot().MossSplashes.Length==0&&game.Snapshot().MossNotice==null,"no second hit or stale feedback");
        }
        Reset();
        var assault=Actor(1,385);
        game.Step(.01,player,new GameInput(Fire:true));
        assault.Eye=origin+new V(385,0,20);
        Finish();
        Check(game.Snapshot().MossNotice is {Target:1,Loss:42}&&assault.Health==58,
            "medium assault plating / acid 47 x .90");
        // The target traverses the line between sampled frames. End poses
        // alone cannot decide whether a contact happened.
        foreach(double dt in new[]{1.0/120,1.0/30,.08})
        {
            Reset();
            var cross=Actor(1,310,-125);
            game.Fire(camera);
            Finish(dt,()=>cross.Eye=origin+new V(310,-125+600*(game.Time-12),20));
            var m=game.Snapshot().MossSplashes.Single();
            Check(m.Kind==MossTarget.Actor&&m.Target==1&&Math.Abs(m.Point.X-origin.X-297)<.001,"crossing between ticks");
            Reset();
            var away=Actor(1,300);
            game.Fire(camera);
            Finish(dt,()=>away.Eye=origin+new V(300,(game.Time-12)*300,20));
            Check(away.Health==100&&game.Hits==0&&game.Snapshot() is {MossNotice:null,MossSplashes.Length:1,OutOfReach:true,HitMarker:false},"target left and range dissipated without splash");
        }
        Reset();
        var blocked=Actor(2,330);
        var edge=new ShelterWall(origin+new V(260,-5,-17),origin+new V(260.25,8,7),0);
        Put(scene,"Shelters",new[]{edge});
        game.Fire(camera);Finish();
        var wall=game.Snapshot().MossSplashes.Single();
        Check(wall.Kind==MossTarget.Surface&&Math.Abs(wall.Point.X-edge.Low.X)<.001&&blocked.Health==100&&game.Hits==0&&game.Snapshot().MossNotice==null,"thin cover before actor");
        Reset();
        var friend=Actor(1,130,rival:false);blocked=Actor(2,260);
        game.Fire(camera);Finish();
        Check(game.Snapshot().MossSplashes.Single().Kind==MossTarget.Ally&&friend.Health==100&&blocked.Health==100&&game.Hits==0,"friendly obstruction");
        Reset();
        var adjacent=Actor(3,180,40);
        var downward=camera with{Pitch=-.8};
        game.Fire(downward);Finish();
        var ground=game.Snapshot();
        Check(ground.MossSplashes.Single().Kind==MossTarget.Surface&&ground.MossNotice==null&&!ground.HitMarker&&adjacent.Health==100,"ground near actor, no splash damage");
        Save("moss-ground",downward);
        Reset();
        var baseCam=new CameraPose(Strongholds.Beacon(true)-new V(245,0,0),Math.PI/2,0);
        game.Fire(baseCam);Finish();
        var shield=game.Snapshot();
        Check(shield.MossNotice is {Blocked:true,Loss:0}&&game.Hits==0&&!shield.HitMarker,"shielded base, zero damage");
        Save("moss-shield",baseCam);
        Reset();
        var sectors=(Sector[])Read(game,"sectors");
        sectors[3]=sectors[3] with{Owner=1};
        game.Fire(baseCam);Finish();
        Check(game.Snapshot().MossNotice is {Kind:MossTarget.Base,Loss:>0}&&game.Hits==1,"open base accepts one impact");
        Reset();
        var tank=Read(game,"rival");
        Put(tank,"Unit",2);Put(tank,"Position",origin+new V(350,0,0));Put(tank,"Hull",390);
        game.Fire(camera);Finish();
        var hull=game.Snapshot().MossSplashes.Single();
        Check(hull.Kind==MossTarget.Hull&&hull.Before==390&&hull.After==(int)Read(tank,"Hull")&&hull.Loss==0&&game.Hits==0,"armour blocks acid without hit credit");
        Reset();
        var source=Actor(1,240);
        source.WeaponId="moss";
        Invoke(game,"LaunchMoss",source,source.Eye,(player.Eye-source.Eye)-new V(0,0,19),24d);
        Finish();
        var incoming=game.Snapshot().MossSplashes.Single();
        Check(incoming is {Source:1,Target:0,Kind:MossTarget.Actor}&&incoming.After==game.Health&&incoming.GuardAfter==game.Armor&&
            incoming.GuardBefore>incoming.GuardAfter&&game.Snapshot().MossNotice==null,"incoming damage belongs to the correct side");
        Reset();
        var guest=Actor(1,25,rival:false);var foe=Actor(2,285);
        Put(game,"seat",guest);
        Invoke(game,"LaunchMoss",guest,guest.Eye,forward-new V(0,0,.06),moss.Damage);
        Finish();
        Check(foe.Health<100&&Read(game,"peerMossNotice") is MossMark {Target:2}&&game.Snapshot().MossNotice==null&&game.Hits==0,
            "guest receives its own contact");
        Reset();
        // Small, shareable map replay for the acceptance checklist. No fabricated FPS samples.
        game.RecordMatches("Benchmark",Path.Combine(folder,"moss-demo"));
        var model=Actor(1,385);
        Invoke(game,"SampleReview",true);
        void Demo(CameraPose pose)
        {
            Put(player,"Eye",pose.Eye);Put(game,"lastEye",pose.Eye);
            Check(game.Fire(pose),"demo shot");
            for(int j=0;j<20;j++){FrameStep(.05);Invoke(game,"SampleReview",false);}
        }
        Demo(camera);
        Demo(downward);
        game.Bots.Remove(model);
        Demo(camera);
        Demo(baseCam);
        game.EndRecording();
        Reset();game.Fire(camera);game.RestartRound(player,true);
        Check(game.Snapshot() is {MossFlights.Length:0,MossSplashes.Length:0,MossNotice:null},"new round discards pending shots");
    }
}
