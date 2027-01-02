namespace CadDustLab;
#if !STRATEGY_LAB
using System.Drawing.Imaging;

internal sealed partial class GameWindow
{
    internal void SightsReview(string folder,bool compareOnly=false)
    {
        Directory.CreateDirectory(folder);
        using var comparisons=File.CreateText(Path.Combine(folder,"compare-check.txt"));
        comparisons.AutoFlush=true;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var field=Scene.Load(map);
            int w=map.Snow?1920:1280;
            using var image=new Bitmap(w,w*9/16);
            using var paint=Graphics.FromImage(image);
            canvas.Resize(image.Size);
            foreach(var team in new[]{Team.T,Team.CT})
                Combat.CheckComparison(folder,field,team,comparisons,(name,frame)=>{
                    canvas.Paint(paint,frame,false,null);
                    image.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
                });
        }
        if(compareOnly)return;
        using var report=File.CreateText(Path.Combine(folder,"sights-check.txt"));
        report.AutoFlush=true;
        using(var target=new Bitmap(1280,720))
        using(var painter=Graphics.FromImage(target))
        {
            canvas.Resize(target.Size);
            OutfitChecks.Run(folder,(name,frame)=>{
                canvas.Paint(painter,frame,false,null);
                target.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        {
            int w=map.Snow?1600:1280;
            using var bitmap=new Bitmap(w,w*9/16);
            using var graphics=Graphics.FromImage(bitmap);
            canvas.Resize(bitmap.Size);
            var field=Scene.Load(map);
            var game=new Combat(field,true,new CombatPreferences(9,1,4,10,side,UiLanguage.Russian,false));
            Combat.CheckLocker(folder,field,side,report,(name,frame)=>{
                canvas.Paint(graphics,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
            game.SightReview(new Player(field),report,(name,frame)=>{
                canvas.Paint(graphics,frame,false,null);
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            });
        }
    }
}

#endif
public sealed partial class Combat
{
    internal void SightReview(Player body,StreamWriter report,Action<string,Frame> save)
    {
        RestartRound(body,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-");
        autoEconomy=false;Time=freezeEnds+2;incomeAt=aiAt=planAt=9999;
        var crew=Bots.ToArray();
        Bots.Clear();
        foreach(var unit in home.Vehicles.Concat(rival.Vehicles))unit.Unit=0;
        var heard=new List<GameAudio.Voice>();
        var signals=new List<Sound>();
        SoundOn=true;Stepped+=heard.Add;Played+=signals.Add;
        void Require(bool good,string name)
        {
            if(!good)throw new InvalidOperationException(tag+name+" / "+Menu+" "+Weapon.Id+" "+Snapshot().Notice);
            report.WriteLine("OK "+tag+name);
        }
        void Step(GameInput command=default)=>Advance(body,command,.025);
        void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
        void Point(double x,double y,bool click=false)
        {
            var d=new V(x,y,0)-shopPointer;
            Step(new GameInput(Dx:d.X,Dy:-d.Y,Fire:click){PointerScale=1});
            if(click)Step();
        }
        void Picture(string name)
        {
            if(!scene.Arena.Snow||name=="integral"||name=="aim"||name=="awp"||name=="arc-flying"||name=="precision")
                save(tag+name,scene.Render(Time,RenderCamera(body),Snapshot()));
        }
        xp=350;TeamCredits=1150;home.Mask= (1<<20)-1;
        V street=default;double facing=0;
        bool Found()
        {
            for(int j=0;j<20;j++)
            for(int i=0;i<32;i++)
            {
                V q=new(888+(j%2==0?j:-j)*104,1395+(i%2==0?i:-i)*95,64.03);
                if(!scene.TryGroundAt(q-new V(407,83,0),out var origin)||Math.Abs(origin.Z-64)>1)continue;
                facing=Math.Atan2(407,83);
                body.Place(scene,origin,facing);street=body.Eye;
                if((street-origin).Length>4||scene.Trace(street-new V(0,0,9),street+new V(580,118,-19))<.999)continue;
                return true;
            }
            return false;
        }
        Require(Found(),"open run");
        Step();
        Require(Reserve==Weapon.Rule.Ammo.Limit&&Ammo==MagazineCapacity,"full supply on first deployment");
        Key('B');Point(-249,-158);Picture("arsenal");Point(-249,-158,true);
        Require(Menu==4&&precisionMenu,"precision has its own category");
        Key('0');Point(-456,349,true);Require(suitOpen,"armor page");
        Key('0');Point(-220,350,true);Require(inventoryOpen&&MapOpen,"inventory from arsenal");
        CloseMenu();
        Key('B');Key('6');Require(Menu==4&&precisionMenu,"B6 without buying ammunition");Key('0');
        Point(-677,259,true);Require(Menu==1,"pistols");
        Point(-303,267,true);Point(-620,185);Require(Menu==3,"submachine guns");Picture("range");
        Point(-155,265,true);Point(-240,-30);
        Require(Menu==4&&!precisionMenu&&Shop.At(shopPointer,false,false,Menu,false)=='7',"assault slots");Picture("assault");
        Point(21,266,true);Point(-249,123);
        Require(Menu==4&&precisionMenu&&Shop.At(shopPointer,false,false,Menu,true)=='6',"sniper slots");Picture("precision");
        Point(-249,123,true);Require(Weapon.Id=="awp"&&!MenuOpen,"mouse purchase");
        foreach(var id in new[]{"awp","scout","orion"})
        {
            if(id!="awp"){Key('B');Key('4');Key('0'+Kits[id].MenuSlot);}
            Require(Weapon.Id==id,"quick buy "+id);
            for(int i=0;i<9;i++)Step();
            Step(new GameInput(Aim:true));Require(ZoomLevel==1,"first optic "+id);Picture(id);
            Step(new GameInput(Aim:true));Require(ZoomLevel==2&&Fov<=24,"second optic "+id);Picture(id+"-high");
            Step(new GameInput(Aim:true));Require(!Scoped,"exit "+id);
        }
        Key('B');Key('4');Key('4');
        for(int i=0;i<9;i++)Step();
        Picture("integral-hip");
        Step(new GameInput(Aim:true));
        Require(Scoped&&Installed==Module.None&&Weapon.Id=="aug"&&Math.Abs(Fov-36.86989765)<1e-5,"fixed 3x sight active");
        Picture("integral");
        Step(new GameInput(Aim:true));
        foreach(var kit in Catalog.Where(w=>w.Shape is not ("knife" or "sniper")))
        foreach(var attachment in Mounts.Options(kit,Socket.Optic))
        {
            var panels=WorldArt.FirstPerson(kit,0,Side<0,true,attachment,false,default,out _);
            bool Crosses(V[] points,double x,double y)
            {
                bool odd=false;
                for(int j=0,k=points.Length-1;j<points.Length;k=j++)
                {
                    var p=points[j];var q=points[k];
                    if((p.Y>y)!=(q.Y>y)&&p.X+(q.X-p.X)*(y-p.Y)/(q.Y-p.Y)>x)odd=!odd;
                }
                return odd;
            }
            if(Mounts.Zoom(kit,attachment)>1)
            {
                Require(panels.Length==0,"optical channel without receiver "+kit.Id+" "+attachment);
                continue;
            }
            bool Covers(double x,double y)=>panels.Any(p=>Crosses(p.Points,x,y));
            if(!scene.Arena.Snow)
            {
                var aim=Snapshot() with{Weapon=kit,Modules=attachment,Scoped=true,Ammo=kit.Magazine,
                    Fov=65,ZoomLevel=1,Reload=0,Recoil=0,Menu=-1,Notice=""};
                var screen=new List<ScreenPolygon>();
                GameDrawing.Draw(screen,aim,new(),new());
                bool dot=screen.Any(p=>p.Color==0xFFF6A7&&Crosses(p.Points,0,.4));
                Require(dot==(attachment==Module.Focus),"reticle follows fitted optic "+kit.Id+" "+attachment);
                if(kit.Id is "usp" or "glock" or "ak47" or "m4a1" or "cyclone" or "aurora" or "m249" or "salvo")
                    save(tag+(dot?"dot-":"iron-")+kit.Id,scene.Render(Time,RenderCamera(body),aim));
            }
            if(attachment==Module.None)
            {
                Require(Covers(0,-.25)&&!Covers(0,.25)&&!Covers(-12,-1)&&!Covers(12,-1),
                    "front blade touches line of fire "+kit.Id);
                Require(Covers(-34,-2)&&Covers(34,-2)&&!Covers(-34,1)&&!Covers(34,1),
                    "rear notch aligned "+kit.Id);
                continue;
            }
            Require(attachment==Module.Focus&&panels.Length>0,"visible sight housing "+kit.Id);
            const int radius=53;
            bool clear=true;
            for(int j=0;j<=16;j++)
            {
                double theta=Math.Tau*j/16;
                if(panels.Any(panel=>Crosses(panel.Points,j==16?0:Math.Sin(theta)*radius,j==16?0:Math.Cos(theta)*radius)))clear=false;
            }
            Require(clear,"sight clearance "+kit.Id+" "+attachment);
        }
        Key('B');Key('E');Key('1');Key(40);Key(13);
        Require(Installed==Module.None&&Purchased==Module.None,"integral scope protected");
        Picture("workbench-fixed");Key('X');Key('B');
        drops.Clear();ownDropsUnderfoot.Clear();
        Require(Installed==Module.Arc&&Weapon.Id=="aug","integral optic and launcher");
        for(int i=0;i<14;i++)Step();
        Step(new GameInput(Aim:true));Require(Scoped,"prism");Picture("aim");
        Step(new GameInput(Aim:true));Key('X');Require(!arcMode,"no toggle from X");Picture("hip");
        for(int i=0;i<26;i++)
        {
            Step(new GameInput{Middle=true});
            if(i==9)Picture("handover");
        }
        Require(arcMode&&!Scoped&&signals.Contains(Sound.Snap),"held wheel switches once");
        Step(new GameInput(Aim:true));Require(!Scoped,"launcher sights");Picture("arc");
        int ammo=Ammo;
        Step(new GameInput(Fire:true));
        Require(Pulse is {Launched:true,Burst:false}&&signals.Contains(Side>0?Sound.Lob:Sound.IonLob)&&Ammo==ammo,"launch");
        for(int i=0;i<5;i++)Step();
        Picture("arc-flying");
        for(int i=0;i<28;i++)Step();
        Require(Pulse is {Burst:true}&&Snapshot().ShotMeters>0&&arcReady>Time,"detonate");Picture("arc-burst");
        signals.Clear();
        for(int i=0;i<291;i++)Step();
        Require(arcReady==0&&signals.Contains(Sound.Seal),"ready sound");
        Step(new GameInput{Middle=true});
        for(int i=0;i<22;i++)Step();
        Require(!arcMode&&Fire(body.Camera)&&Ammo==ammo-1,"resume primary");
        signals.Clear();Reload();
        for(int i=0;i<155;i++)Step();
        Require(Ammo==ammo&&signals.Contains(Side>0?Sound.Ready:Sound.Seal)&&signals.Contains(Side>0?Sound.Chamber:Sound.FluxReady),"synchronised reload");
        ShotsForReview();
        TestArmoryRecall();
        TestSectorHud();
        ReviewKits(body,street,facing,tag,Require,save);
        void TestSectorHud()
        {
            RestartRound(body,true);Time=freezeEnds+6;
            body.Place(scene,street,facing);lastEye=body.Eye;lastYaw=facing;
            bool east=Side<0;
            int own=Strongholds.Gate(east),enemy=Strongholds.Gate(!east);
            sectors[own]=new(own,Side,Side,false);
            sectors[enemy]=new(enemy,-Side,-Side,false);
            sectors[1]=new(1,-Side,-Side,false);
            sectors[2]=new(2,Side,Side,false);
            sectors[4]=new(4,0,.49,true){West=2,East=2};
            sectors[5]=new(5,0,.67,false){West=3,East=1,Capturing=1};
            sectors[6]=new(6,0,0,false);
            CombatSnapshot Check(int hp,string expected,string? picture=null)
            {
                var state=Snapshot() with{Notice="",Field=Field with{Open=false},Menu=-1};
                var labels=new List<ScreenLabel>();
                var aim=SectorHud.Draw(new(),labels,state);
                Require(labels.Count(x=>x.Text.EndsWith(" HP"))==hp&&
                    labels.Any(x=>x.Text==expected)&&labels.Any(x=>x.Text==state.MatchClock())&&
                    sectors.All(s=>labels.Any(x=>x.Text==s.Name))&&aim==SectorHud.Current(state).Where,
                    "front "+expected+" / "+hp);
                if(picture!=null)save(tag+picture,scene.Render(Time,RenderCamera(body),state));
                return state;
            }
            string goal="ЗАХВАТИТЕ "+sectors[enemy].Name;
            Check(0,goal);
            attackSector=6;
            var marked=Check(0,"АТАКУЙТЕ G","front");
            Require(SectorHud.Current(marked).Where==sectors[6].Center,"map priority");
            var patrol=marked with{Field=Orders.Empty with{Rally=street,Hold=true}};
            Require(SectorHud.Current(patrol) is {Defend:true} guard&&guard.Where==street,"defensive rally");
            var moved=marked with{Field=marked.Field with{Ping=street,Signal=RadioCall.Move}};
            Require(SectorHud.Current(moved).Where==street,"temporary radio order");
            attackSector=-1;
            home.AlertUntil=Time+1;
            Check(0,"ЗАЩИТИТЕ БАЗУ");
            Time+=1.1;
            StrikeBase(!east,340,false);
            var held=Check(1,goal,"shield");
            Require(held.Economy.Rival.Integrity==rival.MaxIntegrity&&held.Economy.Home.CoreHitFor==0,"shield blocks");
            Time+=2;
            sectors[own]=new(own,-Side,-Side,false);
            string retake="ВЕРНИТЕ "+sectors[own].Name;
            StrikeBase(east,640,false);
            var alarm=Check(2,retake);
            Require(alarm.Economy.Home.Integrity<home.MaxIntegrity,"unshielded hit");
            Time+=1.1;
            Check(1,retake,"pressure");
            Time+=2;
            Check(0,retake);
            sectors[own]=new(own,Side,Side,false);
            sectors[enemy]=new(enemy,Side,Side,false);
            Time+=5;
            Check(0,"РАЗРУШЬТЕ ЯДРО");
            var here=Sector.Location(4);
            body.Place(scene,here,facing);lastEye=body.Eye;
            var local=Check(0,"РАЗРУШЬТЕ ЯДРО","contest");
            var details=new List<ScreenLabel>();
            SectorHud.Draw(new(),details,local);
            Require(details.Any(t=>t.Text=="СПОРНАЯ")&&details.Any(t=>t.Text=="49%"),"nearby contest");
            Require(details.All(t=>t.Position.Y>334),"clear target card");
            details.Clear();
            SectorHud.Draw(new(),details,local with{Language=UiLanguage.English,InterfaceSize=1});
            Require(details.Any(t=>t.Text=="CONTESTED")&&details.Any(t=>t.Text=="DESTROY CORE"),"English small HUD");
            details.Clear();
            var core=Strongholds.Beacon(east);
            InspectHud.Draw(scene,local,core-new V(0,156,0),new V(0,1,0),new(),details);
            Require(details.Any(t=>t.Text=="СИЛОВОЕ ЯДРО")&&!details.Any(t=>t.Text.EndsWith(" HP")),"inspect without idle core HP");
        }
        void TestWorkshop()
        {
            Require(Weapon.Id=="galil","workshop rifle");
            Key('B');Point(528,-251,true);
            Require(modulesOpen&&workbench.Slot==Socket.Optic&&Installed==Module.None,"click customize");
            var cost=TeamCredits;
            Point(-260,42,true);
            Step(new GameInput(Fire:true){PointerScale=1});
            Step(new GameInput(Dx:46,Dy:33,Fire:true){PointerScale=1});Step();
            Require(Math.Abs(workbench.Turn-.32)>.25&&workbench.Tilt>.27&&!workbench.Dragging,"drag to inspect");
            Key(KeyActions.PreviousWeapon);
            Require(workbench.Size>1,"model zoom");
            Point(148,-387,true);
            Require(workbench.Size==1&&workbench.Turn==.32,"reset inspection");
            foreach(var (i,m) in new[]{(1,Module.Focus),(2,Module.Scope2),(4,Module.Scope4),(3,Module.Scope3)})
            {
                Point(-448,201,true);Point(447,164-67*i,true);
                Require(workbench.Part(Weapon)==m&&(Installed&m)==0,"preview only "+i);
                if(i==3)Picture("workbench-optic");
                Point(492,-372,true);
                Require(Installed==m&&Purchased.HasFlag(m)&&TeamCredits==cost,"apply one optic "+i);
                Key('B');Step(new GameInput(Aim:true));
                Require(Scoped&&Math.Abs(1/Math.Tan(Fov*Math.PI/360)-i)<.00001,"optical scale "+i);
                Picture("rail-"+i);Step(new GameInput(Aim:true));Key('B');Key('E');
            }
            Point(67,204,true);Point(501,108,true);Key(13);
            Require(Installed==(Module.Scope3|Module.Brake),"muzzle socket");
            Point(-567,-164,true);Point(478,100,true);Key(13);
            Require(Installed.HasFlag(Module.Tempo),"feed socket");
            Point(-75,-164,true);Point(467,102,true);Picture("workbench-grip");Point(375,-373,true);
            Require(Installed.HasFlag(Module.SupportGrip),"foregrip");
            Point(484,28,true);Key(13);
            Require(!Installed.HasFlag(Module.SupportGrip)&&Installed.HasFlag(Module.Arc),"launcher replaces grip");
            Point(467,102,true);Key(13);
            Point(161,293,true);Point(493,-35,true);Key(13);
            Require(paint==3&&!Installed.HasFlag(Module.Arc)&&Installed.HasFlag(Module.SupportGrip),"finish and grip saved");
            Key(27);Require(!modulesOpen&&Menu==0,"bench back");
            Picture("fitted");Key('B');
            var held=Installed;
            Key('3');Require(Installed==Module.None&&Weapon.Category==1,"independent sidearm");
            Key('1');Require(Weapon.Id=="galil"&&Installed==held&&paint==3,"rifle state");
            Picture("rail-hip");
        }
        void TestArmoryRecall()
        {
            RestartRound(body,true);Time=freezeEnds+3;
            autoEconomy=false;incomeAt=aiAt=planAt=9999;
            Bots.Clear();xp=400;TeamCredits=1800;home.Mask=(1<<20)-1;
            body.Place(scene,street,facing);lastEye=body.Eye;
            suit=2;
            TestWorkshop();
            Require(Buy(Kits["aug"])&&Buy(Kits["cyclone"]),"buy two rifles");
            int credits=TeamCredits;
            foreach(var (id,number) in new[]{("galil",1),("cyclone",0),(Side<0?"cyclone":"knife",4),("aug",2)})
            {
                Key('0'+number);
                Require(Weapon.Id==id&&HasOrb,"key "+number);
            }
            Key('3');string sidearm=Weapon.Id;Require(Weapon.Category==1,"sidearm");
            Key('0');
            HurtPlayer(10000,body);
            int discarded=drops.Count;
            Require(Dead&&(!Owns("cyclone")||Side<0),"death clears held human weapon");
            ReturnPlayer(body,street,false);
            Require(Ammo==Weapon.Magazine&&Weapon.Id=="cyclone"&&Owns("aug")&&Owns("galil")&&
                drops.Count==discarded&&TeamCredits==credits,"full kit, no duplicate pickup or debit");
            foreach(var id in new[]{"galil","aug","cyclone",sidearm})
                Require(ReserveFor(Kits[id])==Stock(Kits[id])&&magazines[id]==CapacityFor(Kits[id]),"full issued weapon "+id);
            Key('B');Picture("issue");Key('B');
            reserves[Kits["aug"].Rule.Ammo.Id]=3;
            Key('B');Key('4');Key('4');
            Require(Weapon.Id=="aug"&&Reserve==3&&!MenuOpen&&TeamCredits==credits,"select owned rifle without fees or refill");
            Key('3');HurtPlayer(10000,body);ReturnPlayer(body,street,false);
            Require(Weapon.Id==sidearm,"last sidearm");
            Key('0');Key(8);
            Require(!Owns("cyclone"),"drop heavy");
            HurtPlayer(10000,body);ReturnPlayer(body,street,false);
            Require(!Owns("cyclone")&&Owns("aug"),"manual discard persists");
            body.Place(scene,street,facing);lastEye=body.Eye;lastYaw=facing;
            Key('2');
            // Deploy on the outdoor pad. The combat lane can have an overhang.
            body.Place(scene,new V(852,116,64.03),0);body.Look(0,164);Step();
            Key('Q');Key('1');
            Require(projecting&&clearPad&&!singleReady,"open launcher drop "+problem);
            Picture("pod-preview");Step(new GameInput(Fire:true));
            Require(crates.Count==1&&crates[0].Launcher,"confirmed pod");
            Time=crates[0].Ready-.19;body.Look(0,-129);Picture("pod-inbound");
            Time+=.82;Step();
            body.Place(scene,crates[0].Ground+new V(0,-83,64),0);body.Look(0,142);Step();
            Picture("pod-landed");
            Key('E');body.Place(scene,street,facing);
            Require(singleReady&&!EscapeHandledBySupport,"hip keeps launcher on pause");
            Step(new GameInput(Aim:true));for(int i=0;i<17;i++)Step();
            Require(EscapeHandledBySupport&&sightUp&&TubeZoom>.8,"optic");
            Key(27);Require(singleReady&&!sightUp&&!EscapeHandledBySupport,"escape lowers sight without loss");
            Key('Q');Key('Q');Key('1');Require(singleReady,"stowed and recalled");
            void OpenRing()
            {
                Step(new(Actions:new[]{(int)'1'}){WeaponHeld=true});
                for(int i=0;i<9;i++)Step(new(){WeaponHeld=true});
                Require(RingOpen&&MenuOpen&&Snapshot().Wheel.Open,"ring opens by hold");
            }
            int amount=TeamCredits;
            Key('1');Require(!singleReady&&tubeCarried&&Weapon.Id=="galil","aux holsters");
            Picture("carried");
            Key('X');Require(singleReady&&tubeCarried&&TeamCredits==amount,"X restores free");
            Key('0');Require(singleReady&&tubeCarried,"empty slot retains active launcher");
            Step(new(Actions:new[]{(int)'1'}){WeaponHeld=true});Step();
            Require(!singleReady&&Weapon.Id=="galil"&&tubeCarried,"tap draws primary");
            double heading=body.Yaw;
            OpenRing();
            Step(new(Dx:188,Dy:111){WeaponHeld=true});Picture("weapon-wheel");
            Require(WeaponRing.Key(RingView.Hover)=='X'&&body.Yaw==heading,"ring points to launcher");
            Step();Require(singleReady&&!MenuOpen&&TeamCredits==amount,"release on tube");
            OpenRing();Key(27);Require(singleReady&&!RingOpen,"ring escape");
            OpenRing();Key('3');Require(!singleReady&&tubeCarried&&Weapon.Category==1,"ring direct sidearm");
            OpenRing();Key(KeyActions.PreviousWeapon);
            Require(singleReady&&tubeCarried,"wheel scroll navigates");
            OpenRing();Step(new(Aim:true));Require(singleReady&&!sightUp&&!MenuOpen,"ring RMB");
            OpenRing();CancelFieldKit();Step();Require(singleReady&&!RingOpen,"lost focus cancels");
            int pre=Shots;
            OpenRing();Step(new(Dy:-155,Fire:true){WeaponHeld=true});Step(new(Fire:true));
            Require(!singleReady&&Shots==pre&&tubeCarried&&Weapon.Id=="galil","click suppressed until release");
            Step();
            int money=TeamCredits;
            TeamCredits=0;
            OpenRing();Step(new(Dx:-201){WeaponHeld=true});Picture("wheel-medic");Step();
            Require(toolEquipped&&classId==1&&Snapshot().Tools.InHand&&tubeCarried,"draw medkit without cash");Picture("medic-hand");
            Step(new(Fire:true));Step();
            Require(toolEquipped&&Shots==pre&&TeamCredits==0,"cannot fire a rifle through the medkit");
            TeamCredits=money;
            OpenRing();Key('8');Require(toolEquipped&&classId==2,"engineer on weapon ring");Picture("builder-hand");
            Step(new(Fire:true));Step();
            Require(MapOpen&&fieldBuild&&Shots==pre&&TeamCredits==money,"construction preview without payment");
            CloseMenu();OpenRing();Key('7');Step(new(Aim:true));
            Require(!toolEquipped&&!Scoped&&!MenuOpen&&tubeCarried,"RMB stows tool");
            Key('1');Require(!toolEquipped&&Weapon.Id=="galil","back to rifle");
            home.HQ.Lab=1;home.Science=18;
            Key('M');Key('5');Key('U');Require(treeOpen&&topic==Tech.Guidance,"M 5 U guidance");
            Picture("guidance");
            home.Science=18;
            Advance(body,new(Actions:new[]{13}),0);
            Require(Tech.Has(home.Mask,Tech.Guidance)&&Math.Abs(home.Science)<.001,"real guidance study");
            Key(27);Key(27);Require(!MenuOpen,"return to battle");
            Key('X');Require(singleReady,"aux after tech");
            for(int i=0;i<18;i++)Step();
            var target=new Bot{Id=6,Health=120,Vest=100,IsCt=Side>0,Enemy=true,Rank=2,WeaponId="glock"};
            target.Eye=body.Eye+new V(Math.Sin(facing),Math.Cos(facing),0)*354;
            Bots.Add(target);
            int oldShots=Shots;
            Require(Fire(body.Camera),"real launcher action");
            for(int i=0;i<100&&roundsInFlight.Count!=0;i++){BeginMossFrame();Time+=.025;TickRounds(body,.025);}
            Require(!tubeCarried&&!singleReady,"spent tube removed from wheel");
            Require(Shots==oldShots+1&&Snapshot().RocketHit is {Health:120,Shield:72,Destroyed:true,Target:6},"direct rocket "+rocketHit);
            Time+=.124;Picture("rocket-hit");Time+=1.55;
            Require(Snapshot().RocketHit==default,"hit fades");
        }
        void ShotsForReview()
        {
            var target=crew.First(x=>x.Enemy);
            var step=new V(Math.Sin(facing),Math.Cos(facing),0);
            Bots.Add(target);target.Eye=body.Eye+step*140;target.Vest=80;target.Health=100;
            Time+=2;impactAt=0;heard.Clear();handling.Reset();
            Require(Fire(body.Camera)&&Snapshot() is {Contact:MossTarget.Actor,GuardHit:true}&&heard.Exists(v=>v.Kind==Sound.Ground),"shield registration");
            Picture("impact");
            signals.Clear();Reload();Equip(Kits["usp"],true);Bots.Clear();
            for(int i=0;i<150;i++)Step();
            Require(!signals.Contains(Sound.Ready)&&!signals.Contains(Sound.Seal)&&!signals.Contains(Sound.FluxReady)&&!signals.Contains(Sound.Chamber),"no stale reload");
        }
    }
}
