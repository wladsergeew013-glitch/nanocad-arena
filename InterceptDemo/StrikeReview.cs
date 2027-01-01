namespace CadDustLab;
#if !STRATEGY_LAB
using System.Drawing.Imaging;

internal sealed partial class GameWindow
{
    internal void StrikeReview(string folder)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"strike-check.txt"),false){AutoFlush=true};
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        foreach(var language in new[]{UiLanguage.Russian,UiLanguage.English})
        {
            int w=map.Snow?1600:1280;
            using var bitmap=new Bitmap(w,w*9/16);
            using var graphics=Graphics.FromImage(bitmap);
            canvas.Resize(bitmap.Size);
            var scene=Scene.Load(map);
            var battle=new Combat(scene,true,new CombatPreferences(9,1,4,10,side,language,false));
            battle.AirSupportReview(new Player(scene),report,(name,frame)=>{
                canvas.Paint(graphics,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
    }
}

#endif
public sealed partial class Combat
{
    private void AirFrame(Player pilot,Action<Frame> draw)=>draw(scene.Render(Time,RenderCamera(pilot),Snapshot()));
    internal void AirSupportReview(Player pilot,StreamWriter report,Action<string,Frame> save)
    {
        RestartRound(pilot,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-")+(Language==UiLanguage.Russian?"ru":"en");
        autoEconomy=false;Time=freezeEnds+2;incomeAt=aiAt=planAt=9999;
        var soldiers=Bots.ToArray();
        Bots.Clear();
        foreach(var unit in home.Vehicles.Concat(rival.Vehicles))unit.Unit=0;
        var heard=new List<GameAudio.Voice>();
        var signals=new List<Sound>();
        SoundOn=true;Stepped+=heard.Add;Played+=signals.Add;
        void Require(bool good,string name)
        {
            if(!good)throw new InvalidOperationException(tag+" / "+name+" / "+callPointer+" / "+strike.Problem);
            report.WriteLine("OK "+tag+" / "+name);
        }
        void Step(GameInput command=default)=>Advance(pilot,command,.016);
        void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
        void Point(V p,bool click=false)
        {
            V d=p-callPointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:click){PointerScale=1});
        }
        void Click(V p){Point(p,true);Step();}
        void Select(V p)=>Click(StrikeSelection.FromChart(strike.View.Plot(p)));
        void Picture(string name)
        {
            if(Language==UiLanguage.Russian||name=="line")AirFrame(pilot,f=>save(tag+name,f));
        }
        void Watch(AirPass pass,double at,V eye,V target,string name)
        {
            if(Language!=UiLanguage.Russian)return;
            var delta=target-eye;
            var camera=new CameraPose(eye,Math.Atan2(delta.X,delta.Y),Math.Asin(delta.Z/delta.Length));
            var watch=Snapshot() with{Time=at,ShoulderView=true,Hidden=false,Notice=""};
            bool hidden=scene.HideInterface;
            try
            {
                scene.HideInterface=true;
                save(tag+name,scene.Render(at,camera,watch));
            }
            finally{scene.HideInterface=hidden;}
        }
        void Ordnance(AirPass pass)
        {
            Require(pass.Side==Side&&pass.Valid()&&pass.When(0)==pass.At&&pass.Last>=pass.At&&
                pass.Radius==(pass.Line?180:360)&&pass.Impacts.Length<=(pass.Line?12:9),"flyover footprint");
            var inbound=pass.Jet(pass.Rush-.83);
            var exit=pass.Jet(pass.Last+.73);
            Require(pass.Jet(pass.At-.5).Center.Z>760&&inbound.Forward.Z<-.05&&exit.Forward.Z>.1&&Math.Abs(exit.Across.Z)>.15,"dive and climb");
            for(int i=0;i<pass.Impacts.Length;i++)
            {
                var t0=pass.Released(i);var t1=pass.When(i);var f=pass.Jet(t0);
                var p0=pass.Bomb(i,t0);var p=pass.Bomb(i,(t0+t1)*.5);
                Require((p0-AirPass.Rack(f,i)).Length<.001&&p0.Z<f.Center.Z&&p.Z<p0.Z&&p.Z>pass.Impacts[i].Z&&
                    (p-p0).Dot(pass.Heading)>90&&(pass.Bomb(i,t1)-pass.Impacts[i]).Length<.001&&
                    (i==0||pass.When(i)>=pass.When(i-1)-.0001),"from rail to contact "+i);
            }
            var drop=pass.Released(0)+.20;
            var pose=pass.Jet(drop);
            Watch(pass,drop,pose.Point(225,-343,-138),pose.Point(-19,0,-13),"release-"+(pass.Line?"line":"area"));
            Watch(pass,pass.At-.29,pass.Jet(pass.At-.29).Point(-275,244,131),pass.Jet(pass.At-.29).Point(85,0,-69),"bank-"+(pass.Line?"line":"area"));
        }
        // A straight, open run within one observer's reconnaissance circle.
        V center=default;
        bool Found()
        {
            for(int j=0;j<20;j++)
            for(int i=0;i<32;i++)
            {
                V q=new(888+(j%2==0?j:-j)*104,1395+(i%2==0?i:-i)*95,64.03);
                if(!scene.TryGroundAt(q-new V(407,83,0),out var origin)||Math.Abs(origin.Z-64)>1)continue;
                pilot.Place(scene,origin,Math.Atan2(407,83));lastEye=pilot.Eye;
                if(StrikeProblem(5,q,q,Side)!=""||StrikeProblem(6,q-new V(0,210,0),q+new V(0,210,0),Side)!="")continue;
                if(scene.Trace(origin,q+new V(0,210,0))<.999||scene.Trace(origin,q-new V(0,210,0))<.999||
                    scene.Trace(origin,q)<.999)continue;
                center=q;return true;
            }
            return false;
        }
        Require(Found(),"open run");
        var a=center-new V(0,210,0);var b=center+new V(0,210,0);
        Step();
        xp=260;TeamCredits=1250;
        Key('B');Key('8');Key('3');
        if(MenuOpen)Key('B');
        Key('B');Key('5');Key('7');
        Require(suit==2&&Weapon.Id=="salvo"&&Ammo==3&&Reserve==6&&TeamCredits==920&&!MenuOpen,"shop delivery B 5 7");
        Picture("launcher");
        for(int i=1;i<=9;i++)
        {
            Earn(null);
            if(i==3)Require(Radar(Side<0).Scanning&&tickets==0,"periodic recon at three");
            if(i==4)Require(tickets==0,"strike locked before five");
            if(i is 5 or 6)Require(tickets==CallRules.StrikePass,"one shared strike at five");
            if(i==7)Require(tickets==(CallRules.StrikePass|CallRules.CruiserPass),"cruiser at seven");
        }
        int earned=tickets;
        Require(earned==(CallRules.StrikePass|CallRules.CruiserPass),"no extra award at nine");
        Key('Q');Picture("support");
        Click(new(232,35,0));
        Require(callsOpen&&strike.Slot==5,"area by mouse");
        Select(center);
        Require(strike.Ready&&tickets==earned,"preview does not spend");
        var sample=Snapshot();
        var friend=new ActorView(11,center+new V(-191,11,0),Side<0,0,0,false);
        var foe=friend with{Id=12,Eye=center+new V(12,56,0),IsCt=Side>0};
        var hidden=foe with{Id=13,Veil=1};
        var unknown=foe with{Id=14,Eye=new V(30000,30000,0)};
        Require(StrikeScreen.Plotted(sample,friend)&&StrikeScreen.Plotted(sample,foe)
            &&!StrikeScreen.Plotted(sample,hidden)&&!StrikeScreen.Plotted(sample,unknown)
            &&!StrikeScreen.Plotted(sample,foe with{Fall=.1}),"only allies and known live contacts");
        var preview=scene.Render(Time,RenderCamera(pilot),sample with{Actors=new[]{friend,foe,hidden,unknown}});
        Require(preview.Labels.Any(t=>t.Text==Language.Pick("Свои","Allies")&&t.Color==Banner.Color(Side<0))
            &&preview.Labels.Any(t=>t.Text==Language.Pick("Враг","Enemy")&&t.Color==Banner.Color(Side>0)),"consistent strike map sides");
        if(Language==UiLanguage.Russian)save(tag+"area",preview);
        Key(27);
        Require(!callsOpen&&strike.Slot==0&&attacks.Count==0&&tickets==earned,"escape refunds");
        Key('Q');Key('6');
        Select(a);Select(a+new V(0,50,0));
        Require(strike.To==null&&strike.From!=null&&strike.Problem.Length>0,"invalid length keeps origin");
        Select(b);
        Require(strike.Ready,"correct endpoint");
        Picture("line");
        Step(new GameInput(Aim:true));
        Require(callsOpen&&strike.Slot==0&&attacks.Count==0&&tickets==earned,"back preserves both");
        Click(new(232,-94,0));
        Require(strike.Slot==6,"line by mouse");
        Key(KeyActions.PreviousWeapon);
        Require(strike.View.Level==3,"zoom in");
        Key(KeyActions.NextWeapon);
        Select(a);Select(b);
        Require(strike.Ready,"repeat after zoom");
        Click(new(461,-180,0));
        Require(!callsOpen&&attacks.Count==1&&tickets==CallRules.CruiserPass&&Shots==0,"confirm once and suppress primary");
        var route=attacks.Single().Path;
        Ordnance(route);
        Require(route.Valid()&&route.Line&&route.Impacts.Length>=4&&route.Impacts.Zip(route.Impacts.Skip(1)).All(p=>p.First.Y<p.Second.Y),"ordered pass");
        Require(StrikeProblem(5,Strongholds.Position(true),null,Side)!=""&&StrikeProblem(5,Strongholds.Position(false),null,Side)!="","both HQ zones");
        Require(StrikeProblem(6,new(TacticalView.East-33,110,64),new(TacticalView.East-33,442,64),Side)!="","map border");
        // Freeze movement at the warning, simulate time up to each impact.
        if(rival.Vehicles.Count<2)_=new Base(rival.HQ){Design=4};
        var convoy=rival.Vehicles.Take(2).ToArray();
        Require(convoy.Length==2,"two vehicle slots");
        for(int j=0;j<2;j++)
        {
            var v=convoy[j];v.Unit=2;v.Hull=430;v.Position=j==0?a:b;
            v.NextAttack=v.ReassignAt=v.ReservedUntil=1e6;
        }
        home.Unit=2;home.Hull=430;home.Position=center;
        Time=route.At-.86;StrikeTick(pilot);
        Require(convoy.All(x=>x.Hull==430)&&signals.Count(x=>x==Sound.AirAlert)==1&&heard.Any(x=>x.Kind==Sound.Flyby),"alert and incoming air while idle");
        Time=route.At-.18;StrikeTick(pilot);
        Picture("descent");
        Time=route.At+.005;StrikeTick(pilot);
        Require(convoy[0].Hull<430&&convoy[1].Hull==430&&bursts.Count==1,"first charge alone");
        for(int i=1;i<=16;i++){Time=route.At+i*.0375;StrikeTick(pilot);}
        Require(bursts.Any(z=>z.Air&&z.Center.Z>56),"burst at hull roof");
        Picture("pass");
        Time=route.At+3;StrikeTick(pilot);
        Require(convoy.All(x=>x.Hull is >=225 and <430)&&home.Hull==430&&attacks.Count==0,"column hit, armour limit, friendly protection");
        Require(heard.Any(x=>x.Kind==Sound.Detonate),"local detonation");
        foreach(var v in convoy)v.Unit=0;
        home.Unit=0;bursts.Clear();
        Key('Q');Key('5');
        Require(callsOpen&&strike.Slot==0,"area and line are alternatives");
        Key('Q');
        EndRun();CheckRadar();
        for(int i=1;i<=5;i++)Earn(null);
        Time+=CallRules.ScanDuration+.1;
        Key('Q');Key('5');Select(center);
        Require(strike.Ready,"area after pass");
        V old=lastEye;lastEye=new V(TacticalView.East-800,910,64);
        AimStrike();
        Require(strike.Ready&&strike.Blind&&StrikeProblem(6,a,b,Side,out bool unseen)==""&&unseen,"both blind modes available");
        Require(StrikeProblem(6,a,b,Side,observer:true)!=""&&StrikeProblem(5,center,null,Side,observer:true)!="","bot still needs intel");
        Picture("blind");
        CommitStrike();
        Require(!Intel(center,Side<0),"blind strike grants no vision");
        lastEye=old;
        Require(!callsOpen&&attacks.Count==1&&tickets==0,"area keyboard commit");
        var cluster=soldiers.Where(x=>x.Enemy).Take(4).ToArray();
        foreach(var d in cluster)
        {
            d.Eye=center+new V((d.Id%3-1)*32,(d.Id%2==0?-1:1)*27,0);
            d.Health=100;d.Vest=0;d.Taken=d.Pilot=false;
            Bots.Add(d);
        }
        var ally=soldiers.First(x=>!x.Enemy);
        ally.Eye=center;ally.Health=100;Bots.Add(ally);
        var order=attacks.Single().Path;int before=Kills;
        Ordnance(order);
        var middle=Array.FindIndex(order.Impacts,v=>AirPass.Span(v,center)<4);
        Require(middle>=0,"center charge retained");
        Time=order.When(middle)+.05;StrikeTick(pilot);
        Require(cluster.Length>=3&&cluster.All(x=>!x.Alive)&&Kills==before+cluster.Length,"open cluster");
        Time=order.At+2;StrikeTick(pilot);
        Require(run==5&&tickets==0&&ally.Health==100&&Health==100,"no cascading streak or team damage");
        Require(attacks.Count==0&&bursts.Count==order.Impacts.Length,"area resolves");
        Require(Snapshot().Incoming.Length==0&&Snapshot().Departing.Any(x=>x.Id==order.Id&&x.Valid(true)),"egress has no hit or warning");
        Time=order.Last+AirPass.PullAway+.01;StrikeTick(pilot);
        Require(departing.Count==0&&bursts.Count==order.Impacts.Length,"egress cleanup");
        // A real wall must intercept blast pressure even when the target is
        // inside the circle. Search the loaded collision map for a street edge.
        var victim=cluster[0];victim.Health=100;victim.Vest=0;
        bool Cover()
        {
            for(int y=-1400;y<=2300;y+=93)
            for(int x=-2150;x<=3100;x+=87)
            {
                var hint=new V(x,y,64);
                if(!OpenAirSite(hint,out var hit))continue;
                foreach(var shift in new[]{new V(128,0,0),new V(0,128,0),new V(-128,0,0)})
                {
                    if(!scene.TryGroundAt(hint+shift,out var eye))continue;
                    V mid=eye-new V(0,0,24);
                    if((mid-hit).Length>=145||scene.Trace(hit,mid)>.92)continue;
                    victim.Eye=eye;
                    var direct=new AirPass(11,Side,hint,hint,false,Time,new[]{hit},0);
                    StrikeDamage(new AttackWave(direct,null),hit,pilot);
                    return victim.Health==100;
                }
            }
            return false;
        }
        Require(Cover(),"wall absorbs pressure");
        ResetCalls();Bots.Clear();bursts.Clear();
        var caller=cluster[0];
        caller.Health=100;caller.Stock.Grant(CallRules.StrikePass);caller.Eye=pilot.Eye;caller.ScoutFrame=false;
        Bots.Add(caller);Bots.Add(ally);
        Require(!BotStrike(caller,pilot)&&caller.Rewards==CallRules.StrikePass,"AI keeps ticket against single contact");
        foreach(var mate in soldiers.Where(s=>!s.Enemy&&s!=ally).Take(2))
        {
            mate.Health=100;mate.Eye=center+new V(0,mate.Id%2==0?43:-43,0);
            Bots.Add(mate);
        }
        Require(BotStrike(caller,pilot)&&caller.Rewards==0&&attacks.Count==1,"AI visible group only");
        var hostile=attacks.Single().Path;
        int previous=Health;
        pilot.Place(scene,center-new V(83,0,0),Math.PI*.5);lastEye=pilot.Eye;
        signals.Clear();
        Time=hostile.At-1.6;StrikeTick(pilot);
        Require(signals.Count(v=>v==Sound.AirAlert)==1,"enemy air alarm");
        Picture("warning");
        var elapsed=ally.Travel;
        var here=ally.Eye;
        Require(EvadeStrike(ally,pilot,.04)&&((ally.Eye-here).Length>.01||ally.Travel>elapsed),"AI leaves threatened area");
        caller.Streak=9;Time=hostile.Last+.07;StrikeTick(pilot);
        Require(Health<previous&&caller.Streak==9,"hostile strike damages player without streak");
        ResetCalls();Bots.Clear();
        Require(!callsOpen&&strike.Slot==0&&attacks.Count==0&&departing.Count==0,"round cleanup");
        Bots.AddRange(soldiers);RestartRound(pilot,true);Time=freezeEnds+30;
        TeamCredits=12500;home.Power=240;home.HQ.Metal=1500;
        bool east=Side<0;
        int gate=Strongholds.Gate(east);
        foreach(var unit in Bots)unit.Eye=Strongholds.Rear(unit.IsCt);
        lastEye=Strongholds.Rear(east);
        var engineer=Squad().First(b=>b.Role==3);
        sectors[gate]=new(gate,Side,Side,false);cursor=sectors[gate].Center;
        BuildShelter(1,true,engineer.Id);MountGunport(gate,engineer);
        var post=PortPivot(gate);var target=post+new V(236*Side,0,6);
        pilot.Place(scene,post+new V(-76*Side,0,6),Side*Math.PI/2);
        Advance(pilot,default,0);Advance(pilot,new(Actions:new int[]{'E'}),0);
        Require(mannedPort==gate,"manned controls");
        var defender=Bots.First(x=>x.Enemy);
        defender.Eye=target;defender.Health=100;
        int originalHits=Hits;
        Advance(pilot,new(Fire:true),0);
        var tracer=trails[^1];
        Require(tracer.PortSlot==gate+1&&tracer.MountedGun&&tracer.Machine==east&&!tracer.Miss&&
            Hits==originalHits+1&&(tracer.End-target).Length<32,"manned contact and exact endpoint");
        Time+=.043;
        var view=scene.Render(Time,RenderCamera(pilot),Snapshot());
        Require(view.Polygons.Any(p=>p.FaceId==-5967),"gunport streak visible at sight");
        if(Language==UiLanguage.Russian)save(tag+"gunport",view);
        LeaveGunport();trails.Clear();
        var fighter=new Base(home.HQ){Unit=3,Hull=412,Position=center+new V(0,0,450)};
        var muzzle=fighter.Position+new V(0,51,0);var goal=center+new V(0,488,-39);
        VehicleTrail(fighter,muzzle,goal,0xF5C974,true);
        Require(trails is [{Aerial:true,Miss:false}]&&trails[0].Start==muzzle&&trails[0].End==goal,"air gun uses exact ray");
        Time+=.089;
        var viewer=center+new V(536,-367,138);var look=(muzzle+goal)*.5-viewer;
        var passCamera=new CameraPose(viewer,Math.Atan2(look.X,look.Y),Math.Asin(look.Z/look.Length));
        var shot=scene.Render(Time,passCamera,Snapshot() with{ShoulderView=true});
        Require(shot.Polygons.Any(p=>p.FaceId==-5967),"air streak visible to infantry");
        if(Language==UiLanguage.Russian)save(tag+"aerial",shot);
        Time+=.23;
        Require(!scene.Render(Time,passCamera,Snapshot() with{ShoulderView=true}).Polygons.Any(p=>p.FaceId==-5967),"aerial streak expires");
        Key('H');Key('V');Require(Menu==SettingsMenu&&ShakePercent==100,"camera shake maximum");
        Picture("camera");Key('V');Require(ShakePercent==0&&Preferences.Impact==0,"camera shake off saved");
        Key('V');Require(ShakePercent==35,"light option");Key('V');Key('H');
        Require(ShakePercent==70&&Preferences.Impact==null&&!MenuOpen,"camera defaults");
        var impactBase=Snapshot() with{Wrecks=Array.Empty<ScrapHull>(),Landing=null,Bursts=Array.Empty<BlastView>()};
        V eye=pilot.Eye,right=new V(1,0,0);
        var close=new BlastView(39,eye+right*92,Time-.046,-Side,true){Radius=214};
        var quake=impactBase with{Bursts=new[]{close}};
        var shake=CameraImpact.Sample(quake,eye,right);
        Require(Math.Abs(shake.Roll)>.003&&Math.Abs(shake.Magnification)>.004&&
            Math.Abs(shake.Roll)>Math.Abs(CameraImpact.Sample(quake,eye-right*279,right).Roll),"near burst stronger");
        Require(CameraImpact.Sample(quake,eye-right*650,right)==default&&CameraImpact.Sample(quake with{ShakePercent=0},eye,right)==default&&
            CameraImpact.Sample(quake with{Time=Time+.66},eye,right)==default&&CameraImpact.Sample(quake with{Menu=6},eye,right)==default,"far off expired paused");
        Require(CameraImpact.Sample(impactBase with{Landing=new(eye-new V(0,0,64),.05,1)},eye,right)!=default,"landing impact");
        var stress=CameraImpact.Sample(quake with{Bursts=Enumerable.Repeat(close,32).ToArray()},eye,right);
        Require(Math.Abs(stress.Roll)<=.037&&Math.Abs(stress.Magnification)<=.052,"bounded volley");
        V up=new(0,0,1),axis=new(0,1,0);double focal=720;
        shake.Apply(ref right,ref up,ref focal);
        Require(Math.Abs(right.Dot(up))<1e-10&&Math.Abs(right.Dot(axis))+Math.Abs(up.Dot(axis))<1e-10&&focal>710,"optical axis unchanged");
        if(Language==UiLanguage.Russian)
        {
            save(tag+"tremor",scene.Render(Time,RenderCamera(pilot),quake));
            save(tag+"steady",scene.Render(Time,RenderCamera(pilot),quake with{ShakePercent=0}));
        }
        void SettingsTap(int x,int y)
        {
            V m=new V(x,y,0)-shopPointer;
            Step(new GameInput(Dx:m.X,Dy:-m.Y,Fire:true){PointerScale=1});Step();
        }
        Key('H');
        int shotsBefore=Shots;
        SettingsTap(250,214);Require(Menu==DifficultyMenu,"difficulty entry by mouse");
        SettingsTap(456,Challenge.Adjustment(0)+18);
        SettingsTap(180,Challenge.Adjustment(1)+18);
        Require(HealthScale==110&&DamageScale==90&&Menu==DifficultyMenu,"enemy tuning by mouse");
        if(BotCount>=3){Key('X');Require(OpponentBonus==0,"income setting");}
        AirFrame(pilot,f=>save(tag+"-difficulty",f));
        SettingsTap(250,-277);
        Require(HealthScale==100&&DamageScale==100&&enemyIncome==null,"restore modifiers");
        SettingsTap(-142,Challenge.Row(3)+18);
        Require(Menu==SettingsMenu&&Difficulty==3&&Shots==shotsBefore,"select expert without firing");
        Key('1');Key('2');Require(Menu==SettingsMenu&&Difficulty==1,"restore difficulty by key");Key('H');
        var editor=new ModelMenu(MatchPlan.From(scene,this,false),MaxBots,false);
        editor.Read(new(Actions:new int[]{'H'}));
        editor.Read(new(Actions:new[]{40,39,39,40,37}));
        save(tag+"-difficulty-lobby",editor.Draw(true));
        CheckGunRun(pilot,Require,save);
    }
}
