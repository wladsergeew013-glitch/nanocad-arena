namespace CadDustLab;
public sealed partial class Combat
{
    internal void ReviewThrusters(Player p,Action<string,Frame> save,TextWriter report)
    {
        RestartRound(p,true);Time=freezeEnds+10;Bots.Clear();
        home.HQ.ReplaceLosses=false;autoEconomy=false;incomeAt=aiAt=planAt=Time+500;
        var site=new V(850,-256,64.03);
        p.Place(scene,site,0);lastEye=p.Eye;lastYaw=0;xp=330;skills=0;
        scene.HideInterface=false;
        var up=new GameInput(Jump:true){SpaceHeld=true};
        void Step(int count=1,GameInput input=default)
        {for(int i=0;i<count;i++)Advance(p,input,.025);}
        void Key(int key){Step(1,new GameInput(Actions:new[]{key}));Step();}
        void Check(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException($"Flight / {part} / {Time} / {p.Eye} / {Turbines} / {Weapon.Id} / {Menu} / {CurrentWave}");
            report.WriteLine("Flight / "+part);
        }
        void FrameAt(string name)=>save(name,scene.Render(Time,RenderCamera(p),Snapshot() with{Notice=""}));
        Step(4);
        var ground=p.Eye;
        Step(15,up);
        Check(!Turbines.Fitted&&p.Eye.Z<ground.Z+48,"medium has a normal jump");
        Step(40);
        SelectSlot(4);Check(Weapon.Id=="knife","medium has blades");
        SuitAction('3');Step(3);
        Check(Interceptor&&!Owns("knife")&&Weapon.Id!="knife"&&BeltView().At(4)==""&&Math.Abs(MaxSpeed-211.2)<.01&&Health==80&&Armor==160,"heavy jet frame, no melee");
        Health=52;FitSuit(1);Check(Health==65,"switch retains damage");
        FitSuit(2);Check(Health==52,"switch cannot recover health");
        Health=LifeLimit;Armor=SuitArmor(suit);
        SelectSlot(4);for(int i=0;i<7;i++)CycleWeapon(1);
        Check(Weapon.Id!="knife"&&!BeltView().At(4).Any()&&!Snapshot().Owned.Contains("knife"),"wheel and key exclude knife");
        Key('I');Key('4');
        Check(inventoryOpen&&packRow==PackView.Blade&&PackOptions().Length==4,"inventory jet sockets");
        ChoosePack(PackOptions()[3]);
        Check(packDraft is {Pods:3}&&jetModules==0,"preview isolated");
        FrameAt("pack-upgrades");
        var designed=packDraft!;
        Check(designed.Valid(true)&&!(designed with{Suit=1}).Valid(true)&&!(designed with{Pods=4}).Valid(true)
            &&!designed.Same(designed with{Pods=2}),"valid loadout for heavy machines only");
        Key(27);Key('M');Step(8);
        Check(!MenuOpen&&jetModules==0,"cancel leaves jet alone");
        Step(3,up);Step(32);
        Check(p.Grounded&&thrustCharge==1&&CurrentWave==null,"short tap never consumes boost or pulses");
        var old=p.Eye;
        Step(24,up);
        Check(!p.Grounded&&p.Eye.Z>old.Z+96&&Turbines.Burning&&thrustCharge<1,"hold for lift");
        FrameAt("flight-hud");
        double consumed=thrustCharge;
        Step(3);
        Check(!Turbines.Burning&&!p.Grounded&&Math.Abs(consumed-thrustCharge)<.00001,"no charge in the air");
        Step(25,up);
        Check(Turbines.Burning&&thrustCharge<consumed,"re-ignition cannot reset reserve");
        int burning=43;
        for(int i=0;i<144&&thrustCharge>0;i++)
        {
            Step(1,up);
            if(!scene.CanOccupy(p.Eye)||p.Eye.Z>ground.Z+223)throw new InvalidOperationException("jet crossed ceiling or world");
            if(thrusting)burning++;
        }
        Check(thrustCharge==0&&burning<139,"boost expires after 3.2 s");
        Step(1,up);
        Check(!thrusting&&thrustCharge==0&&p.VerticalSpeed<0,"gravity takes over while held");
        for(int i=0;i<80&& !p.Grounded;i++)Step(1,up);
        Check(p.Grounded&&CurrentWave!=null&&thrustCharge<.02,"landing shock before recharge");
        Check(Turbines.WaitForPulse>4.9&&Turbines.Release,"landing timer and release hint");
        FrameAt("flight-landing");Step(87,up);
        Check(thrustCharge is >.28 and <.56,"gradual recovery");
        Step(113,up);
        Check(thrustCharge==1&&!Turbines.Burning&&p.Grounded,"full regeneration without restarting under held key");
        Check(Turbines.WaitForPulse<=.001,"ring ready at five seconds");
        Step(2);Step(16,up);
        Check(Turbines.Burning,"next press re-arms jets");Step(201);
        IssueAll(designed);Step(3);
        Check(jetModules==3&&IssuedPreset()?.Pods==3&&Math.Abs(JumpPack.Capacity(3)-2.4)<.001,"both backpack modules survive issue");
        int shield=Armor=43;boosterAt=Time+5;Step(193);
        Check(Armor==shield,"regenerator waits after damage");
        Step(13);Check(Armor==shield+3,"regenerator at rest");
        Step(25,up);
        Check(Stabilized&&!p.Grounded&&Armor==shield+3,"gyro airborne and no regeneration");
        Step(91);
        Check(!Stabilized&&p.Grounded,"gyro shuts off on landing");
        var target=new Bot{Id=6,Enemy=true,IsCt=false,Eye=p.Eye+new V(0,86,0),Health=100};
        var friend=new Bot{Id=7,Enemy=false,IsCt=true,Eye=p.Eye+new V(-61,0,0),Health=100};
        var far=new Bot{Id=8,Enemy=true,IsCt=false,Eye=p.Eye+new V(0,199,0),Health=100};
        Bots.Add(target);Bots.Add(friend);Bots.Add(far);
        void Land(){paidBurn=.5;highWater=p.Eye.Z+120;CheckTouchdown(p,.025);}
        Time+=6;Land();
        Check(affected==1&&target.DisruptedUntil>Time&&BotPace(target)<.6&&target.Health==100&&friend.DisruptedUntil==0&&far.DisruptedUntil==0,"wave affects nearby enemy infantry only");
        double end=target.DisruptedUntil;
        Time+=.4;Land();
        Check(target.DisruptedUntil==end,"short repeated hops cannot stack");
        Time=end+.1;Check(BotPace(target)==1,"stun clears");
        var boundary=scene.Shelters;
        try
        {
            scene.Shelters=boundary.Append(new ShelterWall(p.Eye+new V(-40,31,-63),p.Eye+new V(40,44,12),0x445667){Slot=2,Side=1}).ToArray();
            Time+=6;Land();
            Check(affected==0&&target.DisruptedUntil==end,"solid cover blocks the landing pulse");
        }
        finally{scene.Shelters=boundary;}
        Time+=6;Land();
        Check(affected==1&&target.DisruptedUntil>Time,"pulse can reach the same target once cover is gone");
        Bots.Clear();
        primary=issue[0]="cyclone";Equip(Kits[primary],false);magazines[primary]=120;
        Check(!ArmView().Active,"no fist without second gun");
        home.Mask|=1<<4;stored.Add("m249");issue[1]="m249";magazines["m249"]=60;
        Check(ArmView().Left=="m249","second ranged arm after research");
        Step(19);
        FrameAt("flight-weapons");
        save("flight-mirror",scene.Render(Time,RenderCamera(p),Snapshot() with{Notice="",LeftHanded=true}));
        var hold=new GameInput(Fire:true){RightHeld=true};
        Step(3,hold);
        Check(ArmView().Ammo<60&&Ammo<120,"independent guns");
        Key('Z');Check(ArmView().Precision&&!punchPending,"precision instead of melee");
        Key('Z');Check(ArmView().Left=="m249"&&!punchPending,"return to second gun");
        p.Place(scene,site,0);lastEye=p.Eye;ResetTurbines(true);waveReady=Time-.1;
        Step(4);scene.HideInterface=true;
        bool seen=false,after=false,landed=false;
        for(int i=0;i<66;i++)
        {
            Step(2,i is >=6 and <=36?up:default);
            if(i is not (17 or 34 or 41)&& (landed||CurrentWave is not {Age:>.17}))continue;
            var focus=p.Eye-new V(0,0,26);
            double angle=.68+Math.Sin(i*.061)*.33;
            double distance=147+67*Math.Clamp((i-32)/16.0,0,1);
            var eye=focus+new V(Math.Sin(angle)*distance,-Math.Cos(angle)*distance,46-63*Math.Min(1,Math.Max(0,(p.Eye.Z-ground.Z)/110)));
            var delta=focus-eye;
            var camera=new CameraPose(eye,Math.Atan2(delta.X,delta.Y),Math.Asin(delta.Z/delta.Length));
            var frame=scene.Render(Time,camera,Snapshot() with{ShoulderView=true,Hidden=false,PlayerEye=p.Eye,PlayerYaw=p.Yaw,Time=Time,Notice=""});
            bool visible=frame.Flames?.Any(s=>s.Mode==Vapour.Exhaust)==true;
            if(i==17){seen=visible;save("flight-liftoff",frame);}
            if(i==34)save("flight-air",frame);
            if(i==41)after=!visible;
            if(!landed&&CurrentWave is {Age:>.17}){landed=true;save("flight-pulse",frame);}
        }
        var view=Snapshot() with{Actors=Array.Empty<ActorView>(),PlayerEye=p.Eye,ShoulderView=false,Notice="",Cruiser=null};
        var z=new V(0,0,1);
        Frame Observe(CombatSnapshot game,V at,V offset)
        {
            V dir=offset*(-1);
            return scene.Render(Time,new CameraPose(at+offset,Math.Atan2(dir.X,dir.Y),Math.Asin(dir.Z/dir.Length)),game);
        }
        foreach(bool east in new[]{false,true})
        {
            var name=east?"east":"west";
            var unit=new BaseView(east,0,0,0,0,3,ground+z*359,HullCapacity(3)){Air=new(.21,.38,92)};
            var sample=Observe(view with{OtherVehicles=new[]{unit}},unit.Position+z*29,new V(-295,-197,76));
            Check(sample.Flames?.Count(f=>f.Mode==Vapour.Exhaust&&f.Ionic==east)>=2,"banked engines / "+name);
            save("burner-"+name,sample);
            var fleet=new CruiserView(1,east?-1:1,0,default,Time-14,CruiserView.Armor);
            var at=fleet.Pose(Time);
            var ship=Observe(view with{Cruiser=fleet},at.Center-at.Forward*109,(at.Across*.67-at.Forward-at.Up*.38)*722);
            Check(ship.Flames?.Count(f=>f.Mode==Vapour.Exhaust&&f.Ionic==east)>=2,"cruiser exhaust / "+name);
            save("carrier-"+name,ship);
        }
        var damaged=new BaseView(false,0,0,0,0,2,ground-z*63,100);
        var burningTank=Observe(view with{OtherVehicles=new[]{damaged}},ground-z*15,new V(-137,-125,29));
        Check(burningTank.Flames?.Any(f=>f.Mode==Vapour.Smoke)==true&&burningTank.Flames.Any(f=>f.Mode==Vapour.Combustion),"separate smoke and fuel layers");
        save("burning",burningTank);
        var rocket=new BlastView(70,ground+z*4,Time-.21,1,true){Radius=157,Ground=true};
        save("burst",Observe(view with{Bursts=new[]{rocket}},ground+z*16,new V(-284,-236,43)));
        var cameraEye=ground+z*11;
        var wallCamera=new CameraPose(cameraEye,0,0);
        V forward=new(0,1,0);
        double range=scene.Trace(cameraEye,cameraEye+forward*600)*600;
        var rider=new ActorView(17,cameraEye+forward*(range+87)+z*29,true,0,0,false)
            {Kit="cyclone",Life=100,Heading=0,Suit=2,Thrust=true,PodMask=3,EdgeTime=Time};
        Check(range<540,"occluder in front of rider");
        save("wall-off",scene.Render(Time,wallCamera,view));
        save("wall-on",scene.Render(Time,wallCamera,view with{Actors=new[]{rider}}));
        scene.HideInterface=false;
        Check(seen&&after&&landed,"rendered plumes under thrust, cutoff and touchdown");
    }
}
