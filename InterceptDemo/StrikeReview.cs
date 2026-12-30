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
        Time=order.At+.05;StrikeTick(pilot);
        Require(cluster.Length>=3&&cluster.All(x=>!x.Alive)&&Kills==before+cluster.Length,"open cluster");
        Time=order.At+2;StrikeTick(pilot);
        Require(run==5&&tickets==0&&ally.Health==100&&Health==100,"no cascading streak or team damage");
        Require(attacks.Count==0&&bursts.Count==order.Impacts.Length,"area resolves");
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
        caller.Streak=9;Time=hostile.At+.07;StrikeTick(pilot);
        Require(Health<previous&&caller.Streak==9,"hostile strike damages player without streak");
        ResetCalls();Bots.Clear();
        Require(!callsOpen&&strike.Slot==0&&attacks.Count==0,"round cleanup");
    }
}
