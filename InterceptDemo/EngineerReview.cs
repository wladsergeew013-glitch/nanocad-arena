using System.Drawing.Imaging;

namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void EngineerReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var log=new StreamWriter(Path.Combine(folder,"engineer-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var team in new[]{Team.T,Team.CT})
        {
            var world=Scene.Load(map);
            var game=new Combat(world,true,new CombatPreferences(15,1,4,10,team,UiLanguage.Russian,false));
            game.ReviewSites(new Player(world),log,Path.Combine(folder,"work-log-"+(map.Snow?"snow":"port")+"-"+team),(name,frame)=>{
                canvas.Paint(painter,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
        GeneratorReview(folder);
        log.WriteLine("ENGINEER CHECKS PASSED");
    }
}
public sealed partial class Combat
{
    internal void ReviewSites(Player player,TextWriter log,string tapes,Action<string,Frame> save)
    {
        var originalTeam=PlayerTeam;
        string id="engineer-"+(scene.Arena.Snow?"snow":"port")+(Side<0?"-east":"-west");
        int count=0;
        void Require(bool good,string description)
        {
            if(!good)throw new InvalidOperationException($"{id} / #{count+1} {description} / {Snapshot().Blueprint} / {Snapshot().Notice}");
            count++;
        }
        void Step(GameInput input)=>Advance(player,input,.016);
        void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
        void Point(V to,bool left=false)
        {
            V d=to-pointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:left));
        }
        void Tap(V pos){Point(pos,true);Point(pos);}
        void Shot(string suffix)=>save(id+"-"+suffix,scene.Render(Time,player.Camera,Snapshot()));
        void Begin()
        {
            RestartRound(player,true);
            Time=freezeEnds+1;autoEconomy=false;home.HQ.FieldWork=false;
            TeamCredits=5000;home.Power=200;
        }
        Begin();
        RecordMatches("engineer-test",tapes);
        int node=Side>0?0:5,flag=Side>0?0:3;
        var worker=Squad().First(b=>b.Role==3);
        Key('M');Key('N');
        Require(MapOpen&&buildMode==1&&!delegateWork,"direct building from command map");
        Tap(new(590,184,0));
        Require(delegateWork&&Foreman()==worker,"switch to engineer by mouse");
        Tap(new(212,48,0));
        Require(buildMode==3,"select generator by mouse");
        Point(mapView.Plot(grid[node].Point));
        Require(Snapshot().Blueprint.Ready,"home node available");
        Shot("choose");
        var fees=TeamCredits;
        Tap(new(257,-287,0));
        Require(worker.Project is {Kind:Purchase.Grid,Directed:true}&&worker.Project.Slot==node,"issue by mouse");
        Require(MaterialsHeld()==(600,0,0)&&fees==TeamCredits,"reserve only");
        Require(!Pay(home,Purchase.Vehicle,fees-599,automatic:false)&&!Pay(home,Purchase.Gear,fees-599,automatic:true),"reserve blocks excess");
        Require(!Pay(home,Purchase.Grid,600,item:node,automatic:false)&&!Pay(home,Purchase.Grid,600,item:node,automatic:true),"other controls respect site reservation");
        Key('F');
        Require(mapView.Level>=2&&TacticalView.Contains(mapView.Plot(grid[node].Point)),"locate job");
        Shot("route");
        Key('R');Point(mapView.Plot(grid[node].Point));
        Require(!Snapshot().Blueprint.Ready,"no duplicates from HQ");
        Key('R');Tap(new(605,-220,0));
        Require(worker.Project==null&&MaterialsHeld()==default&&TeamCredits==fees,"revoke by mouse");
        Point(mapView.Plot(grid[node].Point));Key(13);
        Require(worker.Project?.Slot==node,"assign by keyboard");
        Key('M');Key('M');
        Require(!MapOpen,"close");
        double start=Time;V initial=worker.Eye;
        bool moving=false,working=false;
        for(int i=0;i<630&&worker.Project!=null;i++)
        {
            Advance(player,default,.05);
            if((worker.Eye-initial).Length>110)moving=true;
            if(worker.WorkTime>0)working=true;
        }
        log.WriteLine($"{id} via simulation {Time-start:F2}s  worker #{worker.Id}  {initial} to {worker.Eye}  {worker.Project}");
        Require(moving&&working&&grid[node].Owner==Side&&home.Generator==1,"walk from base and complete");
        Require(home.Funds.Entries.Count(p=>p.Worker==worker.Id&&p.Kind==Purchase.Grid)==1,"one engineer receipt");

        var pending=journal;EndRecording();reviewHost=null;
        Require(pending!=null&&pending.WaitForWrite(10000),"construction journal written");
        var tape=Directory.GetFiles(tapes,"*.html").MaxBy(File.GetLastWriteTimeUtc)!;
        bool motion=false,assembly=false,recordedSite=true;
        foreach(var line in File.ReadLines(tape).Where(l=>l.StartsWith("<script>frames.push(")))
        {
            using var record=System.Text.Json.JsonDocument.Parse(line["<script>frames.push(".Length..^")</script>".Length]);
            foreach(var job in record.RootElement.GetProperty("projects").EnumerateArray())
            {
                if(job.GetProperty("id").GetInt32()!=worker.Id||job.GetProperty("source").GetString()!="player"||job.GetProperty("kind").GetString()!="Grid")continue;
                recordedSite&=job.GetProperty("x").GetInt32()==grid[node].Point.X&&job.GetProperty("y").GetInt32()==grid[node].Point.Y;
                if(job.GetProperty("progress").GetInt32()==0)motion=true;else assembly=true;
            }
        }
        Require(motion&&assembly&&recordedSite,"travel, location and construction in recording");
        Begin();
        worker=Squad().First(b=>b.Role==3);
        sectors[flag]=new(flag,Side,Side,false);
        OpenCommand();Command('N');Command('R');cursor=sectors[flag].Center;
        Command('2');Command(13);
        Require(worker.Project?.Kind==Purchase.Cover,"safe flag order");
        sectors[flag]=sectors[flag] with{Contested=true};
        BuildAsEngineer(worker,.1);
        Require(worker.Project==null&&MaterialsHeld()==default&&TeamCredits==5000&&!Snapshot().Blueprint.Ready,"cancel on contest");
        sectors[flag]=sectors[flag] with{Contested=false};
        Command(13);
        Require(worker.Project?.Directed==true,"reissue");
        Damage(worker,5000,false,worker.Eye);
        Require(worker.Project==null&&MaterialsHeld()==default&&TeamCredits==5000,"death releases full reserve");
        worker.Eye=Facility(flag,1)+new V(-8,19,74);
        cursor=sectors[flag].Center;
        BuildShelter(1);
        Require(TeamCredits==5000&&endurance[flag+Sector.Count]==0&&scene.CanOccupy(worker.Eye),"cover cannot seal in a casualty");
        worker.Eye=worker.Home;
        BuildShelter(1);
        Require(TeamCredits==5000&&home.HQ.Metal==InitialMetal-20&&endurance[flag+Sector.Count]>0,"cover allowed after the casualty leaves");
        Begin();worker=Squad().First(b=>b.Role==3);
        sectors[flag]=new(flag,Side,Side,false);
        OpenCommand();Command('R');Command('N');
        Require(delegateWork,"direct from squad");
        cursor=sectors[flag].Center;
        Command('4');Require(!Snapshot().Blueprint.Ready,"outpost requires bunker");
        home.Funds.Blocked|=1<<(int)Purchase.Tower;
        Command('5');Require(!Snapshot().Blueprint.Ready,"HQ veto");
        home.Funds.Blocked=0;
        var anchor=worker.Eye;
        void WorldShot(JobView job,string name)
        {
            var target=job.Target;var from=job.Feet;
            V dir=((target-from) with{Z=0}).Unit;
            var right=new V(dir.Y,-dir.X,0);
            V look=from+dir*56-new V(0,0,20);
            V eye=look+right*(Side*158)-dir*68+new V(0,0,50);
            var delta=look-eye;
            double yaw=Math.Atan2(delta.X,delta.Y);
            var camera=new CameraPose(eye,yaw,Math.Asin(delta.Unit.Z));
            save(id+"-"+name,scene.Render(Time,camera,Snapshot() with{PlayerEye=eye,PlayerYaw=yaw}));
        }
        var six=new[]{3,1,4,2,5,6};
        home.HQ.Metal=six.Sum(type=>WorkSpecs.Metal(WorkSpecs.Items[type-1]));
        foreach(int type in six)
        {
            var kind=WorkSpecs.Items[type-1];var aim=kind==Purchase.Grid?grid[node].Point:sectors[flag].Center;
            worker.Eye=anchor;
            OpenCommand();Command('N');if(!delegateWork)Command('R');
            cursor=aim;Command('0'+type);
            var state=Snapshot().Blueprint;
            Require(state.Ready,$"type {kind} available");
            int credits=TeamCredits;var power=home.Power;
            Command(13);
            Require(worker.Project?.Kind==kind&&MaterialsHeld()==(state.Cash,state.Energy,WorkSpecs.Metal(kind)),$"{kind} reserve");
            var task=worker.Project!;
            worker.Eye=task.Site;worker.HitUntil=0;
            Require(BuildAsEngineer(worker,1)&&TeamCredits==credits,"assembly");
            worker.HitUntil=Time+.5;
            Require(!BuildAsEngineer(worker,.1)&&worker.WorkTime==0&&Snapshot().Projects.Any(p=>p.Worker==worker.Id&&p.Paused),"pause on hit");
            worker.HitUntil=0;
            Require(ProgressAt(worker.IsCt,task)==1,"hit does not erase foundation");
            BuildAsEngineer(worker,worker.Project!.Duration*.64-1);
            var job=Snapshot().Projects.Single(p=>p.Worker==worker.Id);
            Require(job.Progress==64&&job.Directed,"published progress");
            if(type==3)
            {
                var json=new System.Text.Json.JsonSerializerOptions{IgnoreReadOnlyProperties=true,MaxDepth=20};
                var snapshot=Snapshot();
                var wire=System.Text.Json.JsonSerializer.Serialize(new FolderMatch.World(player.Camera,snapshot),json);
                var peer=System.Text.Json.JsonSerializer.Deserialize<FolderMatch.World>(wire,json)!.Frame;
                Require(peer.Projects.Contains(job)&&peer.Actors.Any(a=>a.Id==worker.Id&&a.Working&&a.Engineer),"co-op world carries engineer and site");
            }
            if(type==3||type==5)
            {
                Command('F');Shot(type==3?"progress":"post");Command('C');
                WorldShot(job,type==3?"generator":"flag");
            }
            BuildAsEngineer(worker,worker.Project!.Duration*.4);
            Require(worker.Project==null&&credits-TeamCredits==state.Cash&&power-home.Power==state.Energy&&
                MaterialsHeld()==default&&home.Funds.Entries[0].Worker==worker.Id&&home.Funds.Entries[0].Kind==kind,$"{kind} exact charge");
        }
        Require(endurance[flag]>0&&endurance[flag+Sector.Count]>0&&(improved&(1<<flag))!=0&&sectors[flag].Hull>0&&home.Tower>0&&home.Generator==1&&home.HQ.Metal==0,"six projects active at exact metal cost");
        CloseMenu();
        foreach(var b in Bots)b.Eye=Strongholds.Rear(b.IsCt);
        var recipient=Bots.First(b=>b.IsCt&&b.Alive);
        recipient.Health=50;
        var pad=Pad(flag);
        // The same side of the bunker faces a container on one map and
        // a clear street on the other. Select a walkable, exposed firing lane.
        bool exposed=false;
        var pivot=SentryPivot(flag);
        for(int i=0;i<16&&!exposed;i++)
        {
            double a=Side>0?i*Math.PI/8:Math.PI-i*Math.PI/8;
            if(!scene.TryGroundAt(pad+new V(225*Math.Cos(a),225*Math.Sin(a),64),out var spot))continue;
            if(FireTrace(SentryMuzzle(pivot,spot),spot)<.9999)continue;
            recipient.Eye=spot;exposed=true;
        }
        Require(exposed,"no unobstructed lane around the bunker");
        OutpostTick(player);
        Require(Side>0?recipient.Health<50:recipient.Health==54,"faction-specific bunker effect");
        var direction=((recipient.Eye-pad) with{Z=0}).Unit;
        var focus=pad+direction*35+new V(0,0,78);
        var normal=direction.Cross(new V(0,0,1));
        V lens=default;
        int best=-1;
        foreach(int rise in scene.Arena.Snow?new[]{160,100}:new[]{80,148})
        foreach(int sign in scene.Arena.Snow?new[]{-1,1}:new[]{1,-1})
        foreach(int drift in new[]{64,-32,145})
        {
            var camera=focus+direction*drift+normal*(sign*265)+new V(0,0,rise);
            int visible=scene.Trace(camera,recipient.Eye)>.999?1:0;
            foreach(var part in new[]{pivot+new V(0,0,13),pad+normal*(sign*61)+new V(0,0,40),pad+new V(0,0,97)})
                if(scene.Trace(camera,part)>.999)visible++;
            if(visible>best){best=visible;lens=camera;}
        }
        var aimVector=(focus-lens).Unit;
        double heading=Math.Atan2(aimVector.X,aimVector.Y);
        var pose=new CameraPose(lens,heading,Math.Asin(aimVector.Z));
        var active=Snapshot() with{PlayerEye=lens,PlayerYaw=heading,Hidden=true,Notice=""};
        var options=new System.Text.Json.JsonSerializerOptions{IgnoreReadOnlyProperties=true,MaxDepth=20};
        var bytes=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new FolderMatch.World(pose,active),options);
        var decoded=System.Text.Json.JsonSerializer.Deserialize<FolderMatch.World>(bytes,options)!;
        Require(decoded.Frame.SentryTips.SequenceEqual(active.SentryTips)&&decoded.Frame.Improved==active.Improved&&
            (Side<0||active.SentryTips[flag]==SentryMuzzle(SentryPivot(flag),recipient.Eye)),"shared outpost aim");
        var outpostFrame=scene.Render(Time,pose,decoded.Frame);
        Require(outpostFrame.Labels.Any(t=>t.Text==(Side>0?"БУНКЕР С АВТОБАШНЕЙ":"РЕМОНТНЫЙ УЗЕЛ")),"upgraded bunker HUD");
        save(id+"-outpost",outpostFrame);
        Begin();worker=Squad().First(b=>b.Role==3);Health=0;OpenCommand();Command('N');
        Require(delegateWork,"order while waiting");
        Command('3');cursor=grid[node].Point;Command(13);
        Require(worker.Project?.Directed==true,"order during deployment");
        Command('R');Require(delegateWork,"no instant build while waiting");
        Command('X');Require(worker.Project==null,"cancel while waiting");
        Begin();worker=Squad().First(b=>b.Role==3);OpenCommand();
        sectors[flag]=new(flag,Side,Side,false);
        Command('N');Command('5');cursor=sectors[flag].Center;Command(13);
        Require(worker.Project?.Kind==Purchase.Flag&&MaterialsHeld()==(800,15,46),"reserve three resources");
        Require(!Pay(home,Purchase.Vehicle,500,186,automatic:false)&&!Pay(home,Purchase.Vehicle,500,186,automatic:true),"energy protected");
        Command('R');Command('3');cursor=grid[node].Point;Command(13);
        Require(worker.Project?.Kind==Purchase.Flag&&grid[node].Tier==0&&TeamCredits==5000&&toolSite?.Kind==Purchase.Grid,
            "personal blueprint does not spend remotely");
        lastEye=grid[node].Point+new V(107,0,0);
        Require(UseTool(true,6.01)&&grid[node].Tier==1&&TeamCredits==4400&&MaterialsHeld()==(800,15,46),
            "personal on-site work honours engineer reserve");
        Command('M');Command('2');
        Require(worker.Project?.Directed==true,"squad rally preserves construction");
        ChangeTeam(Side>0?Team.CT:Team.T,player);
        Require(worker.Project==null&&MaterialsHeld()==default,"side switch withdraws order");
        ChangeTeam(originalTeam,player);
        Require(PlayerTeam==originalTeam,"review returns to its labelled faction");
        Begin();worker=Squad().First(b=>b.Role==3);
        home.HQ.FieldWork=true;
        ExpandGrid(true);
        Require(worker.Project is {Kind:Purchase.Grid,Directed:false}&&MaterialsHeld()==default,"HQ sends engineer without commander reserve");
        StopWork(worker,"проверка");
        home.HQ.FieldWork=false;ExpandGrid(true);
        Require(worker.Project==null,"independent field automation setting");
        Begin();worker=Squad().First(b=>b.Role==3);
        foreach(var b in Bots)b.Eye=Strongholds.Rear(b.IsCt);
        sectors[flag]=new(flag,Side,Side,false);
        OpenCommand();Command('N');cursor=sectors[flag].Center;
        foreach(int type in new[]{7,2,8})
        {
            Command('0'+type);
            if(!delegateWork)Command('R');
            Require(Snapshot().Blueprint.Ready,"new order "+type);
            if(type==7&&Side>0&&!scene.Arena.Snow)Shot("supply-order");
            Command(13);
            Require(worker.Project?.Kind==WorkSpecs.Items[type-1],"new job "+type);
            worker.Eye=worker.Project!.Site;worker.HitUntil=0;
            BuildAsEngineer(worker,worker.Project!.Duration+.1);
            Require(worker.Project==null&&home.Funds.Entries[0].Kind==WorkSpecs.Items[type-1],"new charge "+type);
            worker.Eye=Strongholds.Rear(worker.IsCt);
        }
        Command('C');
        void Portrait(int type,string picture,string label)
        {
            var focal=Facility(flag,type)+new V(0,0,type==2?38:45);
            V lens=default;
            foreach(int k in new[]{1,-1})
            {
                var test=focal+new V((type==2?74:168)*Side,(type==2?134:115)*k,47);
                lens=test;
                if(scene.Trace(test,focal+(test-focal).Unit*40)>.999)break;
            }
            var d=(focal-lens).Unit;
            var pose=new CameraPose(lens,Math.Atan2(d.X,d.Y),Math.Asin(d.Z));
            var frame=scene.Render(Time,pose,Snapshot() with{PlayerEye=lens,PlayerYaw=pose.Yaw,Hidden=true,Notice=""});
            save(id+"-"+picture,frame);
            Require(frame.Labels.Any(t=>t.Text==label),picture+" health and targeting");
        }
        Portrait(2,"station","БОТ СНАБЖЕНИЯ");
        Portrait(1,"gunport","ОГНЕВАЯ ЯЧЕЙКА");
        Begin();home.HQ.Metal=350;
        Key('M');Key('J');
        Require(MapOpen&&buildMode==OfficePage&&home.HQ.Lab==0&&home.HQ.Works==0,"open undeveloped headquarters");
        foreach(var b in Bots)b.Eye=Strongholds.Rear(b.IsCt);
        void Develop(int key)
        {
            Command(key);
            var expected=key=='1'?Purchase.Lab:Purchase.Works;
            Require(home.HQ.Expansion==expected,"start "+expected);
            Time+=1.1;DispatchCampus(home);
            var foreman=Bots.Single(b=>b.Id==home.HQ.Builder);
            foreman.Eye=foreman.Project!.Site;
            BuildAsEngineer(foreman,home.HQ.Duration+.1);
            Require(home.HQ.Expansion==null,"build "+expected);
        }
        Develop('1');Develop('2');Develop('1');
        Command('5');Command('9');
        pointer=new V(716,184,0);noticeUntil=0;
        var panel=Snapshot();
        var office=scene.Render(Time,player.Camera,panel);
        Require(panel.OrdersForHQ.Length==2&&panel.Economy.Home.Campus.Lab==2&&panel.Economy.Home.Campus.Works==1&&
            office.Labels.Any(x=>x.Text=="ПОПОЛНЕНИЕ")&&office.Labels.Any(x=>x.Text=="Штаб"),"HQ and reinforcements rendered");
        save(id+"-office",office);
        var transfer=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new FolderMatch.World(player.Camera,panel),options);
        var remote=System.Text.Json.JsonSerializer.Deserialize<FolderMatch.World>(transfer,options)!.Frame;
        Require(remote.Limits==panel.Limits&&remote.OrdersForHQ.SequenceEqual(panel.OrdersForHQ)&&
            remote.Economy.Home.Campus==panel.Economy.Home.Campus,"network transmits headquarters and limits");
        Command('C');
        foreach(bool lab in new[]{true,false})
        {
            var c=CampusPad(CampusSlot(Side<0,lab))+new V(0,0,lab?82:65);
            var lens2=c+(lab?new V(Side*290,191,110):new V(Side*298,-Side*226,102));
            var d=(c-lens2).Unit;
            var pose2=new CameraPose(lens2,Math.Atan2(d.X,d.Y),Math.Asin(d.Z));
            var pic=scene.Render(Time,pose2,Snapshot() with{PlayerEye=lens2,PlayerYaw=pose2.Yaw,Hidden=true,Notice=""});
            save(id+(lab?"-lab":"-factory"),pic);
            Require(pic.Labels.Any(t=>t.Text==(lab?"ЛАБОРАТОРИЯ 2":"ЗАВОД 1")),"base health and crosshair "+lab);
        }
        if(!scene.Arena.Snow&&Side>0)
        {
            // Static screens only, even when the host PC is in use.
            SetBotCount(BattleSize.Max,player);CloseMenu();
            score=true;
            var full=Snapshot();
            Require(full.Scores.Length==128&&full.Strength(true).Limit==64&&full.Strength(false).Limit==64,"64 per team");
            save(id+"-roster",SquadBoard.Draw(full,scene.Arena));
            score=false;OpenCommand();Command('R');Command('Z');Command('9');
            var last=Snapshot();
            Require(last.Field.Page==6&&last.Field.Squad.Length==63&&last.Field.Chosen(last.Field.Squad[^1].Id),"last page and selection");
            save(id+"-command",scene.Render(Time,player.Camera,last));
        }
        log.WriteLine($"{id}   {count} checks passed");
    }
}
