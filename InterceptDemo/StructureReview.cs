using System.Drawing.Imaging;
namespace CadDustLab;
internal sealed partial class GameWindow
{
    internal void WorksReview(string folder,bool take)
    {
        Directory.CreateDirectory(folder);
        using var bitmap=new Bitmap(1280,720);
        using var painter=Graphics.FromImage(bitmap);
        using var report=File.CreateText(Path.Combine(folder,"structures.txt"));
        report.AutoFlush=true;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            string tag=map.Snow?"snow":"port";
            foreach(bool east in new[]{false,true})
            {
                if(take&&east!=map.Snow)continue;
                var scene=Scene.Load(map);
                var g=new Combat(scene,true,new CombatPreferences(9,1,6,10,east?Team.CT:Team.T,UiLanguage.Russian,false));
                var mix=new GameAudio.OfflineMix();
                string title=tag+(east?"-east":"-west");
                g.StructureReview(mix,report,(name,frame)=>{
                    canvas.Paint(painter,frame,false,null);
                    bitmap.Save(Path.Combine(folder,title+"-"+name+".png"),ImageFormat.Png);
                },take);
                mix.Save(Path.Combine(folder,title+".wav"));
            }
        }
    }
}

public sealed partial class Combat
{
    internal void StructureReview(GameAudio.OfflineMix mix,TextWriter log,Action<string,Frame> save,bool take)
    {
        var p=new Player(scene);
        RestartRound(p,true);Time=90;TeamCredits=24000;home.Power=2400;home.HQ.Metal=900;
        Bots.Clear();bool east=Side<0;
        bool lab=!east;
        var kind=lab?Purchase.Lab:Purchase.Works;
        int slot=CampusSlot(east,lab);
        var pad=CampusPad(slot);
        var h=home.HQ;
        void Require(bool good,string name)
        {
            string item=(scene.Arena.Snow?"Snow ":"Port ")+(east?"east ":"west ")+name;
            if(!good)throw new InvalidOperationException(item+" @"+Time.ToString("F2"));
            log.WriteLine(item);
        }
        var events=new List<Sound>();
        SoundOn=true;
        Stepped+=s=>{events.Add(s.Kind);mix.Add(s);};
        Played+=s=>{events.Add(s);mix.Add(new(s));};
        // Both views are rendered from a physical site. The clock moves only
        // through the production path used by the assigned engineer.
        V target=pad+new V(0,0,66);
        V sight=new V(-.74,-.67,.31).Unit;
        CameraPose Lens(double distance,double phase=0)
        {
            var dir=new V(sight.X+phase,sight.Y-phase,sight.Z).Unit;
            var at=target+dir*distance;
            return new(at,Math.Atan2(-dir.X,-dir.Y),-Math.Asin(dir.Z));
        }
        var camera=Lens(437);
        lastEye=camera.Eye;lastYaw=camera.Yaw;
        var start=scene.GroundNear(target+new V(24,-175,0));
        var b=new Bot{Id=11,Eye=start,Home=start,Role=3,IsCt=east,Health=110,WeaponId="ak47"};
        Bots.Add(b);
        Require(OrderCampus(home,kind,false)&&h.Builder==b.Id&&b.Project!=null,"engineer assigned");
        b.Eye=b.Project!.Site;
        var remote=new Combat(scene,true){SoundOn=true};
        var heard=new List<Sound>();
        remote.Stepped+=voice=>heard.Add(voice.Kind);
        const double dt=.04;
        int required=lab?300:400;
        int finish=required+30,collapse=finish+38;
        int credits=TeamCredits;
        double[] stages={.04,.18,.38,.72,.92,.99};
        int capture=0,stopped=0,workSteps=0;
        var old=Snapshot();
        remote.HearRoom(old);
        for(int frame=0;frame<collapse+101;frame++)
        {
            Time=90+(1+frame)*dt;
            if(frame==42)b.HitUntil=Time+1.18;
            if(frame>=42&&frame<72)
            {
                double before=h.Built;
                BuildAsEngineer(b,dt);stopped++;
                if(h.Built!=before||Sites().All(s=>!s.Paused))
                    throw new InvalidOperationException("work ran during an interruption");
            }
            else if(frame<=finish+2&&h.Expansion!=null){BuildAsEngineer(b,dt);workSteps++;}
            if(frame==finish+3)Require(h.Expansion==null&&endurance[slot]==CampusHull(lab,1)&&
                (lab?h.Lab:h.Works)==1&&stopped==30&&TeamCredits==credits&&workSteps>=required,
                "commissioned once after "+workSteps+" working frames");
            if(frame<finish-1&&((lab?h.Lab:h.Works)!=0||endurance[slot]!=0))
                throw new InvalidOperationException("online before the last frame");
            if(frame==collapse)Require(DamageFacility(slot,-Side,8500)&&endurance[slot]==0&&(lab?h.Lab:h.Works)==0,"site destroyed");
            var snapshot=Snapshot() with{PlayerEye=camera.Eye,PlayerYaw=camera.Yaw};
            remote.Time=Time;remote.HearRoom(snapshot);remote.HearRoom(snapshot);
            mix.Frame();
            if(take)save("frame-"+frame.ToString("D3"),scene.Render(Time,Lens(445,.25*Math.Sin(frame*.011)),snapshot));
            if(frame==53)save("pause",scene.Render(Time,camera,snapshot));
            if(capture<stages.Length&&h.Built/h.Duration>=stages[capture])
            {
                save("stage-"+capture,scene.Render(Time,camera,snapshot));
                save("far-"+capture,scene.Render(Time,Lens(961),snapshot));
                capture++;
            }
            if(frame==finish+24)save("ready",scene.Render(Time,camera,snapshot));
            if(frame==collapse+5)save("break",scene.Render(Time,camera,snapshot));
            if(frame==collapse+15)save("burst",scene.Render(Time,camera,snapshot));
            if(frame==collapse+100)save("ruins",scene.Render(Time,camera,snapshot));
        }
        Require(capture==6,"six construction stages from two distances");
        var launch=east?Sound.OnlineEast:Sound.OnlineWest;
        foreach(var voice in new[]{Sound.Rivet,Sound.WeldArc,launch,Sound.Collapse})
        {
            int amount=voice==Sound.Rivet?4:voice==Sound.WeldArc?5:1;
            Require(events.Count(x=>x==voice)==amount&&heard.Count(x=>x==voice)==amount,
                voice+" host="+events.Count(x=>x==voice)+" guest="+heard.Count(x=>x==voice));
        }
        for(int i=0;i<88;i++)Remember(new(target,new V(0,0,1),i%2,-1,Time+39));
        Require(DebrisView().Count(x=>x.Slot==slot&&x.East==east&&x.Structure==kind)==1,"ruins survive sustained fighting");
        Time+=2;
        b.Project=null;b.WorkTime=0;
        Require(OrderCampus(home,kind,false)&&b.Project!=null,"rebuild after cooldown");
        b.Eye=b.Project!.Site;
        BuildAsEngineer(b,.04);
        Require(DebrisView().All(x=>x.Slot!=slot),"rebuilding clears the pad immediately");
        StopWork(b,"test");
        Require(Sites().Any(s=>s.Kind==kind&&s.Paused&&s.Worker==-1),"unattended site visible");
        int idx=0;
        foreach(bool machine in new[]{false,true})
        foreach(var type in new[]{Purchase.Bunker,Purchase.Cover,Purchase.Flag,Purchase.Station,Purchase.Grid,Purchase.Tower,
            Purchase.Upgrade,Purchase.Embrasure,Purchase.Works,Purchase.Lab,Purchase.Transit})
        {
            var order=new JobView(1,machine,target+new V(120,12,0),target,type,0,1,0,false,false,0,0);
            foreach(var percent in new[]{0,14,30,55,72,89,99})
            foreach(var range in new[]{270,1180})
            {
                var job=order with{Progress=percent};
                var panels=WorldArt.Assembly(job,Time,Lens(range).Eye).ToArray();
                if(panels.Length<5||panels.Any(f=>f.Points.Any(v=>!double.IsFinite(v.Length))))
                    throw new InvalidOperationException($"invalid geometry {type} {percent} {range}");
                idx++;
            }
        }
        Require(idx==308,"308 close and distant site meshes");
        Require(StructureSite.Key(Purchase.Transit,0,true)!=StructureSite.Key(Purchase.Grid,4,true)
            &&StructureSite.Type(StructureSite.Key(Purchase.Grid,4,true))==Purchase.Grid,"plant independent from generator 5");
        if(take)return;
        RestartRound(p,true);Time=freezeEnds+11;Bots.Clear();
        incomeAt=aiAt=planAt=9999;
        var yard=yards[0].Point;
        p.Place(scene,yard,0);lastEye=p.Eye;
        Require(InYard(lastEye,yards[0]),"reachable metal press");
        var vantage=yard+new V(-182,-127,104);
        var lens=new CameraPose(vantage,Math.Atan2(182,127),-.53);
        for(int i=1;i<=200;i++)
        {
            Time+=.025;
            Interact(p,default,.025);
            SalvageTick(.025,p);
            if(i==82)
            {
                Require(Snapshot() is {YardNumber:1}&&yards[0].Owner==0&&yards[0].Lift*Side>.49,"progress and HUD");
                save("yard",scene.Render(Time,lens,Snapshot()));
            }
        }
        Require(MetalIncome(yards,Side)==BaseMetal+YardYield,"production");
        Bots.Add(new Bot{Id=1,Eye=yard+new V(20,0,0),IsCt=!east,Health=100});
        SalvageTick(.025,p);
        Require(yards[0].Locked&&MetalIncome(yards,Side)==BaseMetal,"contested production");
        save("yard-paused",scene.Render(Time,lens,Snapshot()));
        Require(!InYard(yard+new V(0,0,64),yards[0])&&!InYard(yard+new V(105,0,0),yards[0]),"floor and radius");
        save("board",scene.Render(Time,lens,Snapshot() with{Score=true}));
    }
}
