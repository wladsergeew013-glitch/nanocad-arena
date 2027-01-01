using System.Drawing.Imaging;
namespace CadDustLab;

internal sealed partial class GameWindow
{
    internal void GrenadeReview(string folder,bool take,bool profile)
    {
        Directory.CreateDirectory(folder);
        using var report=File.CreateText(Path.Combine(folder,"grenades.txt"));
        report.AutoFlush=true;
        using var bitmap=new Bitmap(1280,720);
        using var graphics=Graphics.FromImage(bitmap);
        using var painter=new Canvas();
        painter.Resize(bitmap.Size);
        GameAudio.OfflineMix? mix=take?new():null;
        int number=0;
        if(!take)GrenadeChecks.Run(folder,(name,frame)=>{
            painter.Paint(graphics,frame,false,null);
            bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        });
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(var side in new[]{Team.T,Team.CT})
        {
            var field=Scene.Load(map);
            var battle=new Combat(field,true,new CombatPreferences(9,1,4,10,side,UiLanguage.Russian,false));
            battle.CheckGrenades(new Player(field),report,(name,frame)=>{
                painter.Paint(graphics,frame,false,null);
                if(take)name=(number++).ToString("D4");
                bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
                mix?.Frame();
            },mix,profile);
        }
        mix?.Save(Path.Combine(folder,"grenades.wav"));
    }
}

public sealed partial class Combat
{
    internal void CheckGrenades(Player body,TextWriter report,Action<string,Frame> save,GameAudio.OfflineMix? take,bool profile)
    {
        RestartRound(body,true);
        string tag=(scene.Arena.Snow?"snow":"port")+(Side>0?"-west-":"-east-");
        autoEconomy=false;Time=freezeEnds+6;incomeAt=aiAt=planAt=9999;
        var crew=Bots.ToArray();
        Bots.Clear();TeamCredits=2400;home.Power=100;home.HQ.Metal=800;
        foreach(var unit in home.Vehicles.Concat(rival.Vehicles))unit.Unit=0;
        void Require(bool good,string name)
        {
            if(!good)throw new InvalidOperationException(tag+name+" / "+Menu+" "+Weapon.Id+" "+Snapshot().Notice);
            report.WriteLine("OK "+tag+name);
        }
        void Step(GameInput command=default,double dt=.025)=>Advance(body,command,dt);
        void Key(int key)=>Step(new GameInput(Actions:new[]{key}));
        void Wait(int n,bool fire=false){for(int i=0;i<n;i++)Step(new GameInput(Fire:fire));}
        void Shot(string name)
        {
            if(scene.Arena.Snow&&name is not ("aim" or "armed" or "mine"))return;
            save(tag+name,scene.Render(Time,RenderCamera(body),Snapshot()));
        }
        var hold=new GameInput(Fire:true);
        V street=default;double facing=Math.Atan2(407,83);
        var direction=new V(Math.Sin(facing),Math.Cos(facing),0);
        bool Clear()
        {
            for(int j=0;j<20;j++)
            for(int i=0;i<32;i++)
            {
                V q=new(888+(j%2==0?j:-j)*104,1395+(i%2==0?i:-i)*95,64.03);
                if(!scene.TryGroundAt(q-new V(407,83,0),out var origin)||Math.Abs(origin.Z-64)>1)continue;
                body.Place(scene,origin,facing);street=body.Eye;
                if((street-origin).Length>4||scene.Trace(street-new V(0,0,9),street+new V(580,118,-19))<.999||
                    KitLocation(body,out _).Length>0)continue;
                if(!scene.TryWalk(street,direction*400,out var end,39)||Math.Abs(end.Z-street.Z)>4||
                    scene.Trace(street-BoxHeight+new V(0,0,8),end-BoxHeight+new V(0,0,8))<.999)continue;
                // The winter map also has covered roadways. Reserve a genuinely
                // open lane for the artificial low-wall and escape exercises.
                bool open=true;
                for(int s=0;s<=6;s++)
                {
                    var p=street+direction*(s*87);
                    if(!scene.TryWalk(p,default,out var stand,44)||Math.Abs(stand.Z-street.Z)>4||
                       FirstSolid(p,p+new V(0,0,254),Side).Fraction<1)open=false;
                }
                if(profile&&open)
                {
                    var r=new V(direction.Y,-direction.X,0);
                    for(int j2=-3;j2<=4;j2++)
                    {
                        V point=street+direction*(j2*22)+r*108;
                        if(scene.Trace(street,point)<.999||
                            scene.Trace(street-BoxHeight+new V(0,0,10),point)<.999||
                            scene.Trace(street+new V(0,0,32),point)<.999){open=false;break;}
                    }
                }
                if(open&&ShoulderPose(body.Camera,null).HasValue)return true;
            }
            return false;
        }
        Require(Clear(),"level lane");
        Step();
        if(take!=null)
        {
            if(profile)RecordProfile(body,take,crew.First(b=>!b.Enemy),frame=>save(tag,frame),Require);
            else RecordCast(body,take,frame=>save(tag,frame),Require);
            return;
        }
        int cash=TeamCredits,ammo=Ammo;
        Key('G');Wait(12);
        var path=Snapshot().BeltGrenades;
        Require(path is {Count:1,Active:true,Hand.Armed:false,Path.Length:>2}&&flying.Count==0&&Ammo==ammo,"draw and predict, no instant fire");
        Shot("aim");
        Key('J');Wait(4);
        Require(Throwing&&UseShoulder&&Snapshot().BeltGrenades.Active,"switch to over-shoulder aim");
        Shot("shoulder");Key('J');Wait(4);
        Step(new GameInput(Aim:true));Step();
        Require(!Throwing&&HasOrb&&!Scoped&&flying.Count==0,"secondary safe stow");
        Key('G');Key(27);Step();
        Require(!Throwing&&!MenuOpen&&HasOrb,"escape safe stow");
        Key('I');Key('G');Step();
        Require(inventoryOpen&&packRow==PackView.Grenades,"inventory G");
        Key(39);Key(39);Key(39);Step();Shot("belt");
        Require(packCount==3&&ExtraFee==130&&TeamCredits==cash,"inventory extra cost preview");
        Key(27);if(MapOpen)Key('M');Step();
        Require(!inventoryOpen&&!MapOpen&&TeamCredits==cash&&grenadeCount==1,"inventory cancel");
        Key('B');Key('G');Key('2');Key(39);Key(39);Step();
        Require(grenadeShop&&grenadeUnits==3&&browseGrenade==Payload.Impact,"shop G");
        Shot("shop");
        Key(13);Step();
        Require(!MenuOpen&&selectedGrenade==Payload.Impact&&grenadeCount==3&&TeamCredits==cash-130,"buy two extras once");
        Key('G');Wait(10);Shot("impact");Key('J');Wait(159,true);
        Require(UseShoulder&&Snapshot().BeltGrenades.Hand is {Active:true,Released:false,Wind:1},"third person load");
        Shot("draw-back");
        Require(Throwing&&!Dead&&!Snapshot().BeltGrenades.Hand.Armed&&grenadeCount==2,"pinless hold");
        Step();Wait(6);
        Require(!Dead&&flying.Count==1&&flying[0].Kind==Payload.Impact&&Ammo==ammo,"tap releases on swing");
        Require(UseShoulder&&Snapshot().BeltGrenades.Hand.Released&&Snapshot().Thrown.Count(c=>c.OwnerId==0)==1,
            "third person transfer from hand to flight");
        Shot("release");Wait(44);Key('J');
        Require(!Throwing&&flying.Count==0&&grenadeCount==2&&Ammo==ammo,"impact burst before safety fuse");
        Key('B');Key('G');Key('3');Key(13);Step();
        Require(selectedGrenade==Payload.Skip&&grenadeCount==2&&TeamCredits==cash-130,"swap without another debit");
        Key('G');Wait(10);Step(hold);Step();Wait(12);
        Require(flying.Count==1&&flying[0].Kind==Payload.Skip,"quick tap throws rebound");
        Wait(29);
        Require(flying.Count==1&&flying[0].Motion.Bounces>0,"visible rebound");
        Wait(45);Require(!Dead&&flying.Count==0&&grenadeCount==1,"release timer");
        Key('B');Key('G');Key('1');Key(13);Step();
        Key('G');Wait(12);Wait(5,true);Shot("pull");Wait(19,true);Shot("armed");
        Require(Snapshot().BeltGrenades.Hand is {Armed:true,Timer:>2.7 and <3.15}&&grenadeCount==0,"pin fuse");
        Step(hold with{Actions=new[]{(int)'B',(int)'2',(int)'G',27},Aim=true});
        Require(!MenuOpen&&Throwing&&localThrow.Timed,"no hot stow");
        Wait(18,true);Step();
        V prediction=Snapshot().BeltGrenades.Path![^1].Point;
        Wait(7);
        Require(flying.Count==1&&(prediction-flying[0].Landing).Length<3.6,"cooked path matches release");
        var live=flying[0];
        while(Time<live.Start+live.Delay+.1)Step(dt:.033);
        Require((live.Motion.P-live.Landing).Length<.05&&!Dead&&!HasOrb&&flying.Count==0&&Ammo==ammo,"real landing and one debit");
        Require(Snapshot().Contact==MossTarget.Detonation,"a timed explosion never reports a barrier");
        Key('G');Step();Require(!Throwing&&!HasOrb,"out of grenades");
        Key('B');Key('G');Key('1');Key(13);Step();
        Require(TeamCredits==cash-195&&grenadeCount==1,"buy one after running out");
        Key('G');Wait(12);Wait(106,true);Shot("warning");
        Wait(40,true);
        Require(Dead&&flying.Count==0&&!Throwing,"held detonation");
        ReturnPlayer(body,street,false);Wait(3);
        Require(!Dead&&grenadeCount==1,"one issue per spawn");
        body.Place(scene,street,facing);Step();Key('9');
        int metal=home.HQ.Metal;
        Step(new GameInput(Actions:new[]{(int)'5'}){ToolHeld=true});Step();
        Require(placingKit&&classId==3&&kitIssue.Length==0,"engineer mine preview "+kitIssue);
        Shot("placing");Step(hold);Step();
        Require(laidMines.Count==1&&!placingKit&&home.HQ.Metal==metal-8&&supplyAt>Time,"mine purchase from metal");
        Shot("mine");
        var mine=laidMines[0];var enemy=crew.First(b=>b.Enemy);
        if(!scene.Arena.Snow)
        {
            V target=mine.Point+mine.Normal*3;
            var eye=target+new V(-31,-41,24);
            var view=(target-eye).Unit;
            var lens=new CameraPose(eye,Math.Atan2(view.X,view.Y),Math.Asin(view.Z));
            scene.HideInterface=true;
            try {save(tag+"mine-close",scene.Render(Time,lens,Snapshot() with{Hidden=true}));}
            finally {scene.HideInterface=false;}
        }
        enemy.Eye=mine.Point+BoxHeight;enemy.Health=100;enemy.Pilot=false;
        Bots.Add(enemy);TickMines(body);
        Require(laidMines.Count==1&&enemy.Health==100,"arming delay");
        Time=mine.ArmAt+.1;enemy.IsCt=Side<0;TickMines(body);
        Require(laidMines.Count==1&&enemy.Health==100,"safe friendly");
        enemy.IsCt=Side>0;TickMines(body);
        Require(laidMines.Count==0&&enemy.Health<100,"hostile trigger");
        Bots.Clear();
        // Arming, disarming and a metal reserve are independent of the belt.
        int after=home.HQ.Metal;
        var worker=crew.First(b=>!b.Enemy);
        FitTroop(worker,Troop.Engineer);
        worker.Eye=street;worker.IsCt=Side<0;worker.Enemy=false;
        var near=street+direction*79-BoxHeight;
        Require(worker.Charges==0&&worker.MineStock==1&&PlaceMine(near,worker)&&!PlaceMine(street+direction*211-BoxHeight,worker)
            &&home.HQ.Metal==after-8,"engineer uses metal once");
        body.Look(0,262);Step();Step(new GameInput(Actions:new[]{(int)'E'}){UseHeld=true});Step();
        Require(laidMines.Count==0&&home.HQ.Metal==after-8,"remove at range, no free metal");
        Require(PlaceMine(near)&&!PlaceMine(near+direction*15),"mutual mine spacing");
        laidMines[0]=laidMines[0] with{Side=-Side};
        Time=laidMines[0].ArmAt+.1;
        Step();Step(new GameInput(Actions:new[]{(int)'E'}){UseHeld=true});Step();
        Require(laidMines.Count==0&&home.HQ.Metal==after-16&&!Dead,"disarm hostile mine outside trigger radius");
        home.HQ.Metal=7;
        Require(!PlaceMine(near)&&home.HQ.Metal==7,"no mine without scrap");
        home.HQ.Metal=after;
        body.Place(scene,street,facing);Step();Time+=16;
        classId=0;toolReady[0]=0;
        var ammoSpot=street+direction*65-BoxHeight;
        Require(DeployCache(ammoSpot,false)&&NearbyBox()>=0,"place supply");
        selectedGrenade=Payload.Skip;grenadeCount=2;
        bool carried=tubeCarried;tubeCarried=true;
        Key('X');Step();
        Require(tubeCarried&&!singleReady,"grenade shortcut preserves stowed tube");
        Require(crates[0].Uses==3&&selectedGrenade==Payload.Skip&&grenadeCount==3,"one supply charge for one selected grenade");
        Key('X');Step();
        Require(crates[0].Uses==3&&grenadeCount==3&&!singleReady,"no charge at cap");
        tubeCarried=carried;
        reserves[Weapon.Rule.Ammo.Id]=0;grenadeCount=1;Key('E');Step();
        Require(crates[0].Uses==2&&grenadeCount==1&&reserves[Weapon.Rule.Ammo.Id]>0,"E reloads ammo only");
        crates.Clear();
        int old=TeamCredits;
        Key('I');Key('G');Key(39);Key(13);Key(13);Step();
        Require(MapOpen&&!inventoryOpen&&grenadeCount==2&&TeamCredits==old-65,"inventory live order");
        Key('M');Step();
        old=TeamCredits;HurtPlayer(10000,body);
        void Draft()
        {
            if(!MapOpen)Key('M');
            Key('I');Key('G');Key(39);Key(39);Key(13);Key(13);Step();
        }
        Draft();Require(pendingPack is {Count:3}&&TeamCredits==old,"no debit before spawn");
        ReturnPlayer(body,street,true);
        Require(grenadeCount==2&&TeamCredits==old&&pendingPack==null,"medic cancels future issue without spending");
        HurtPlayer(10000,body);Draft();ReturnPlayer(body,street,false);
        Require(grenadeCount==3&&pendingPack==null&&TeamCredits==old-130,"spawn pays once for two extra");
        body.Place(scene,street,facing);Step();

        // Ground, vertical walls and roofs. Replay at several host time steps.
        void Flight(Payload type,V start,V speed,double fuse,double sample,bool bounce)
        {
            var marks=Predict(new(start,speed),Side,type,fuse);
            AddLob(type,null,start,speed,fuse);var charge=flying[^1];
            while(flying.Contains(charge)){Time+=sample;TickLobs(body);}
            Require((charge.Motion.P-marks[^1].Point).Length<.01&&(!bounce||charge.Motion.Bounces>0),
                "prediction at "+sample+" "+type);
        }
        var keep=scene.Shelters;
        V wall=street+new V(223,0,-64);
        scene.Shelters=keep.Append(new ShelterWall(wall-new V(5,160,1),wall+new V(5,160,240),1)).ToArray();
        foreach(double sample in new[]{.011,.033,.08})
        {
            Flight(Payload.Skip,street+new V(341,27,-10),new(-280,153,43),1.85,sample,true);
            Flight(Payload.Impact,street+new V(341,27,-10),new(-410,71,22),4,sample,false);
            Flight(Payload.Fragment,street+new V(344,8,-9),new(194,0,49),2.88,sample,true);
        }
        var solid=FirstSolid(street,street+direction*327,Side);
        Require(solid.Fraction<.99&&solid.Normal.X<-.9,"wall contact normal");
        var victim=crew.First(b=>b.Enemy);
        victim.IsCt=Side>0;victim.Eye=wall+new V(39,44,64);victim.Pilot=victim.Taken=false;
        victim.Health=100;victim.Vest=0;
        Bots.Add(victim);
        DetonateCharge(Payload.Fragment,null,Side,wall+new V(-16,44,21),body,default);
        Require(victim.Health==100,"blast cannot cross wall");
        // Aim planning consumes verified sight memory only, even when the real
        // enemy moves to another area. A teammate entering the blast aborts.
        FitTroop(worker,Troop.Line,1<<4);
        worker.Eye=street;worker.Heading=facing;worker.Health=100;worker.ReloadUntil=0;
        worker.Pilot=worker.Taken=worker.RunningBlade=false;worker.Project=null;worker.Helping=-1;
        worker.TargetSerial=0;worker.ReactAt=0;worker.LastSeen=Time-4;worker.LastKnown=street+direction*390;
        Bots.Clear();Bots.Add(worker);Bots.Add(victim);
        Require(worker.Charges==2&&worker.MineStock==0&&Army.ChargeFee(Troop.Line,1<<4)==50&&
            Army.ChargeFee(Troop.Line,0)==25&&Army.ChargeFee(Troop.Engineer,0)==0,"troop equipment accounting");
        Require(!PlanLob(worker,body,true),"stale intel rejected");
        worker.LastSeen=Time-.32;
        Require(!PlanLob(worker,body,true),"no path through tall wall");
        scene.Shelters=keep.Append(new ShelterWall(wall-new V(5,144,1),wall+new V(5,144,55),1)).ToArray();
        Time+=2;worker.LastSeen=Time-.3;
        Require(PlanLob(worker,body,true)&&worker.Preparing,"lob over low barricade to last known position "+street);
        var guard=new Bot{IsCt=worker.IsCt,Enemy=false,Id=555,Eye=worker.LastKnown,Health=100};
        Bots.Add(guard);Time+=.82;
        Require(!FinishLob(worker,body,.05)&&worker.Charges==2&&flying.Count==0,"friendly enters before release");
        Time+=2;worker.LastSeen=Time-.46;
        Require(!PlanLob(worker,body,true),"no planning over friendlies");
        Bots.Remove(guard);Time+=2;worker.LastSeen=Time-.32;
        Require(PlanLob(worker,body,true),"resample after lane clears");
        Time=worker.TossAt-.04;
        Require(BotCastPose(worker) is {Active:true,Released:false,Swing:>0}&&flying.Count==0,"wind-up before release");
        Time=worker.TossAt;Require(FinishLob(worker,body,.05)&&worker.Charges==1&&flying.Count==1,"one tactical cast");
        var releaseAxis=ForwardOf(worker);
        var origin=worker.Eye+LobPose.Socket(releaseAxis,new V(releaseAxis.Y,-releaseAxis.X,0));
        Require((flying[0].Origin-origin).Length<.01&&BotCastPose(worker) is {Active:true,Released:true},
            "cast socket, no duplicate in hand");
        Time+=.11;
        Require(BotCastPose(worker) is {Active:true,Released:true,Swing:>.5},"follow-through");
        Time+=.16;Require(!BotCastPose(worker).Active,"arms recover");
        Require(Across(flying[0].Landing,worker.LastKnown)<93&&flying[0].Landing.X>wall.X,"landing beyond cover");
        flying.Clear();scene.Shelters=keep;
        // A live simulation chooses an escape away from a known hostile lane.
        victim.Eye=street+direction*310;
        victim.LastKnown=street;victim.LastSeen=Time-.23;victim.Heading=facing+Math.PI;
        victim.Health=100;victim.ThreatId=0;
        var spot=victim.Eye-BoxHeight+new V(0,0,4);
        AddLob(Payload.Fragment,null,spot,default,1.52);
        var before=victim.Eye;
        Require(!EvadeExplosive(victim,body,.025)&&victim.ThreatId>0&&victim.Eye==before,"grenade reaction delay");
        Time+=.44;
        Require(EvadeExplosive(victim,body,.025)&&Across(victim.EscapeGoal,spot)>100&&
            Across(victim.EscapeGoal,street)>Across(before,street),"escape away from hostile fire");
        for(int i=0;i<48;i++){Time+=.025;EvadeExplosive(victim,body,.025);TickLobs(body);}
        Require(flying.Count==0&&victim.Health==100&&Across(before,victim.Eye)>136,"escape beats fuse");
        Bots.Clear();

        // Supply a mobile engineer, but let the regular planning code select
        // a real perimeter site and debit the appropriate team's scrap.
        FitTroop(worker,Troop.Engineer);
        worker.Pilot=false;worker.Priority=null;worker.Project=null;worker.Helping=-1;
        worker.Health=100;worker.LastSeen=Time-5;
        int site=Sector.Control;
        var saved=sectors[site];V flag=saved.Center;
        sectors[site]=new Sector(site,Side,Side,false);
        Bots.Add(worker);
        int startMetal=home.HQ.Metal;
        for(int i=0;i<16&&laidMines.Count==0;i++)
        {
            if(!scene.TryGroundAt(flag+Heading(Math.Tau*i/16)*116,out var stand))continue;
            worker.Eye=stand;
            worker.CheckMine=0;
            MineApproach(worker);
        }
        Require(laidMines.Count==1&&Across(laidMines[0].Point,flag)>=97&&worker.MineStock==0&&
            home.HQ.Metal==startMetal-8&&worker.Charges==0,"engineer plans perimeter defence");
        laidMines.Clear();sectors[site]=saved;Bots.Clear();
        Require(PlaceMine(street+direction*201-BoxHeight),"mine on a clear road");
        Time=laidMines[0].ArmAt+.1;
        var chassis=rival;
        chassis.Unit=3;chassis.Hull=600;chassis.AirUntil=0;
        chassis.Position=street+direction*201;
        TickMines(body);
        Require(laidMines.Count==1&&chassis.Hull==600,"flyer ignores mine");
        chassis.Unit=2;
        chassis.Position+=direction*(Clearance(2)+13);
        TickMines(body);
        Require(laidMines.Count==0&&chassis.Hull<=480&&chassis.Hull>=380,"track edge triggers one direct hit");
        chassis.Unit=0;
        body.Place(scene,street,facing);
        selectedGrenade=Payload.Fragment;
        Key('G');Wait(15);Wait(36,true);
        int held=grenadeCount;
        double expiry=localThrow.Expiry;
        Require(Throwing&&localThrow.Timed&&expiry>Time,"live fuse before carrier loss");
        HurtPlayer(10000,body);
        Require(Dead&&!Throwing&&grenadeCount==held&&flying.Count==1&&
            Math.Abs(flying[0].Start+flying[0].Delay-expiry)<.001,"death drops the armed grenade with remaining time");
        int serial=flightSerial;
        Time=expiry-.025;TickLobs(body);
        Require(flying.Count==1&&flightSerial==serial,"no early burst after death");
        Time=expiry+.01;TickLobs(body);TickLobs(body);
        Require(flying.Count==0&&flightSerial==serial+1,"one burst after death");
    }

    // A fixed external camera on the actual throw. The first pair follows
    // normal player input at 25 Hz. The second pair records an AI decision
    // at 50 Hz and plays it at half speed for inspection.
    private void RecordProfile(Player player,GameAudio.OfflineMix mix,Bot bot,Action<Frame> save,Action<bool,string> require)
    {
        SoundOn=true;Stepped+=mix.Add;Played+=kind=>mix.Add(new(kind));
        bool manual=!scene.Arena.Snow;
        var origin=player.Eye;
        V f=new(Math.Sin(player.Yaw),Math.Cos(player.Yaw),0);
        V r=new(f.Y,-f.X,0);
        if(!manual)
        {
            FitTroop(bot,Side<0?Troop.Guard:Troop.Line,1<<4);
            bot.Eye=origin;bot.Heading=player.Yaw;bot.IsCt=Side<0;bot.Enemy=false;
            bot.Pilot=bot.Taken=bot.RunningBlade=false;bot.Project=null;bot.Helping=-1;
            bot.Health=100;bot.TargetSerial=0;bot.ReactAt=0;bot.LastKnown=origin+f*390;
            Bots.Add(bot);
            V wall=origin+new V(223,0,-64);
            scene.Shelters=scene.Shelters.Append(new ShelterWall(wall-new V(5,144,1),wall+new V(5,144,55),1)).ToArray();
        }
        else selectedGrenade=Side>0?Payload.Fragment:Payload.Impact;
        bool seen=false,wind=false,through=false;
        for(int i=0;i<100;i++)
        {
            if(manual)
            {
                Advance(player,new GameInput(Fire:i>=23&&i<53,Actions:i==8?new[]{(int)'G'}:null),.04);
            }
            else
            {
                Time+=.02;
                if(i==21)
                {
                    bot.LastSeen=Time-.23;
                    require(PlanLob(bot,player,true),"AI plans throw");
                }
                if(bot.Preparing)FinishLob(bot,player,.02);
                TickLobs(player);
            }
            var view=Snapshot() with{ShoulderView=manual};
            var hand=manual?view.BeltGrenades.Hand:view.Actors.Single(a=>a.Id==bot.Id).Throw;
            wind|=hand.Active&&!hand.Released&&hand.Wind>.75;
            through|=hand.Released;
            if(flying.Count!=0&&!seen)
            {
                var axis=manual?f:ForwardOf(bot);
                var error=(flying[0].Origin-origin-LobPose.Socket(axis,new V(axis.Y,-axis.X,0))).Length;
                require(hand.Released&&error<.01,"external release, offset "+error.ToString("F3"));
                seen=true;
            }
            double t=i/99d;
            double swing=manual?.68-.84*t:.90-.65*t;
            V target=origin+f*(7+11*t)-new V(0,0,manual?17:16);
            V lens=target+(r*Math.Cos(swing)+f*Math.Sin(swing))*(manual?105:98)+new V(0,0,manual?1:6);
            var toward=target-lens;
            var camera=new CameraPose(lens,Math.Atan2(toward.X,toward.Y),Math.Asin(toward.Unit.Z));
            scene.HideInterface=true;
            try{save(scene.Render(Time,camera,view));}
            finally{scene.HideInterface=false;}
        }
        require(seen&&wind&&through&&!Throwing&&!BotCastPose(bot).Active,"external cast complete");
    }

    // A repeatable 25 fps visual check. Drive normal controls. Use the same
    // renderer, audio mixer and ordnance as the live game, with no UI overlays
    // added after capture. The final mine inspection uses an orbit camera.
    private void RecordCast(Player body,GameAudio.OfflineMix take,Action<Frame> save,Action<bool,string> require)
    {
        SoundOn=true;Stepped+=take.Add;Played+=kind=>take.Add(new(kind));
        bool mine=scene.Arena.Snow&&Side>0;
        Payload kind=Side>0?Payload.Fragment:scene.Arena.Snow?Payload.Skip:Payload.Impact;
        bool pin=kind==Payload.Fragment;
        int duration=mine?112:pin?154:kind==Payload.Skip?162:122;
        int ready=pin?10:43,pull=ready+25,release=pull+(pin?41:15);
        int bounces=0;
        bool seen=false;
        for(int frame=0;frame<duration;frame++)
        {
            int key=0;
            bool fire;
            double dx=0,dy=0;
            if(mine)
            {
                if(frame==7)key='9';
                if(frame==15)key='5';
                if(frame is >15 and <=33)dy=6;
                fire=frame==44;
            }
            else
            {
                if(!pin)key=frame switch{1=>'B',4=>'G',7=>'1'+(int)kind,37=>13,_=>0};
                if(frame==ready)key='G';
                fire=frame>=pull&&frame<release;
                if(frame>=ready+2&&frame<ready+20)
                {
                    dx=-2;
                    dy=pin?1.9:kind==Payload.Impact?5.8:3.7;
                }
            }
            var input=new GameInput(Dx:dx,Dy:dy,Fire:fire,Actions:key==0?null:new[]{key}){ToolHeld=key=='5'};
            Advance(body,input,.04);
            if(flying.Count!=0)
            {
                bounces=Math.Max(bounces,flying[0].Motion.Bounces);
                seen|=flying[0].Kind==kind;
            }
            var camera=RenderCamera(body);
            var view=Snapshot();
            bool close=mine&&frame>=62&&laidMines.Count==1;
            if(close)
            {
                var m=laidMines[0];
                var target=m.Point+m.Normal*3;
                double yaw=.62+Math.PI*.004*(frame-62);
                var lens=target-new V(Math.Sin(yaw)*46,Math.Cos(yaw)*46,-26);
                camera=new(lens,yaw,-Math.Atan2(26,46));
                view=view with{Hidden=true};
            }
            scene.HideInterface=close;
            try {save(scene.Render(Time,camera,view));}
            finally {scene.HideInterface=false;}
        }
        if(mine)require(laidMines.Count==1&&laidMines[0].ArmAt<Time,"field mine armed");
        else require(seen&&flying.Count==0&&grenadeCount==0&&(kind!=Payload.Skip||bounces>0),
            "recorded "+kind+", bounces "+bounces);
    }
}
