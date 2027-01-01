namespace CadDustLab;

public sealed partial class Combat
{
    // Take the short throw path through the same arm, release and contact
    // callbacks as the player without advancing unrelated combatants.
    private void ThrowTestImpact(Player player)
    {
        selectedGrenade=Payload.Impact;
        DrawGrenade();
        WorkHand(localThrow,player,null,player,true,true);
        Time+=.24;
        WorkHand(localThrow,player,null,player,false,false);
        Time+=.15;
        WorkHand(localThrow,player,null,player,false,false);
        if(flying.Count!=1||grenadeCount!=0)throw new InvalidOperationException("impact handoff");
    }
    private static int CheckTrajectories()
    {
        int cases=0;
        var scene=Scene.Load(ArenaDefinition.Glacier);
        var origin=new V(-1090,1220,394);
        var axis=new V(1,0,0);
        void Test(bool ok,string s)
        {
            if(!ok)throw new InvalidOperationException("Trajectory / "+s);
        }
        bool Lane()
        {
            for(int z=479;z>=169;z-=25)
            for(int y=500;y<=2700;y+=50)
            {
                V q=new(-1090,y,z);
                if(scene.Trace(q,q+axis*4100)<1||scene.Trace(q+new V(0,0,48),q+axis*4100+new V(0,0,48))<1||
                    scene.Trace(q-new V(0,0,33),q+axis*4100-new V(0,0,33))<1)continue;
                origin=q;return true;
            }
            return false;
        }
        Test(Lane(),"empty lane");
        foreach(bool east in new[]{false,true})
        {
            var g=Range(scene,east,out var p);
            var team=g.Side;
            var target=new Bot{Health=500,Id=2,Eye=origin+new V(106,0,20),IsCt=!east,Enemy=true};
            var screenAlly=new Bot{Health=500,Id=1,Eye=origin+new V(55,0,20),IsCt=east};
            g.Bots.Add(screenAlly);g.Bots.Add(target);
            void Cast(Payload kind=Payload.Fragment,V? start=null,V? impulse=null,double delay=.86)
            {
                g.flying.Clear();
                g.AddLob(kind,null,start??origin,impulse??axis*620,delay);
            }
            void Wait(double delay)
            {
                g.previousFrame=g.Time;g.Time+=delay;g.TickLobs(p);
            }
            Cast();Wait(.22);
            Test(g.flying.Count==1&&!g.flying[0].Contact&&target.Health==500,"locked frag passes");
            g.home.HQ.Lab=2;g.home.Science=24;
            g.Handle('M');g.Handle('5');g.Handle('G');
            Test(g.treeOpen&&g.topic==Tech.ContactFuse,"fuse selection");
            g.Handle(13);
            Test(g.home.Science==24&&!Tech.Has(g.home.Mask,Tech.ContactFuse),"lab requirement");
            g.home.HQ.Lab=3;g.Handle(13);
            Test(g.home.Science==0&&Tech.Has(g.home.Mask,Tech.ContactFuse)&&!g.flying[0].Contact,"fuse unlocked only for future launches");
            g.CloseMenu();
            Cast();Wait(.12);
            Test(g.flying.Count==1&&screenAlly.Health==500,"allied actor does not trigger fuse");
            Wait(.10);
            Test(g.flying.Count==0&&target.Health<500&&screenAlly.Health==500,"hit on enemy behind ally");
            g.Bots.Clear();
            var tank=g.rival;
            tank.Unit=2;tank.Hull=500;tank.AirUntil=0;tank.Position=origin;
            var pos=UnitCenter(tank);
            Cast(start:pos-axis*135);Wait(.22);
            Test(g.flying.Count==0&&tank.Hull<500,"fuse vs enemy vehicle");
            tank.Unit=0;
            var roof=scene.GroundNear(new V(850,-256,64));
            var down=new V(0,0,-410);
            Cast(start:roof,impulse:down,delay:.55);Wait(.24);
            Test(g.flying.Count==1&&g.flying[0].Motion.Bounces>0,"frag still bounces off terrain");
            Wait(.34);
            Test(g.flying.Count==0,"frag still has a timer");
            Cast(Payload.Skip,roof,down);Wait(.24);
            Test(g.flying.Count==1&&!g.flying[0].Contact,"skip grenade unchanged");
            Cast(Payload.Impact,roof,down);Wait(.24);
            Test(g.flying.Count==0,"impact grenade always triggers");
        }
        Console.WriteLine("PASS contact fuse, ally, vehicle, bounce, fuse timer, both teams");
        int flights=0;
        foreach(bool east in new[]{false,true})
        foreach(double dt in new[]{.08,.025,1d/120})
        foreach(bool crossing in new[]{false,true})
        foreach(bool guidance in new[]{false,true})
        {
            var g=Range(scene,east,out var p);
            var jet=g.rival;
            jet.Unit=3;jet.AirUntil=0;jet.Hull=HullCapacity(3);
            // Fastest light-alloy engine on boost. Start just inside the
            // nominal lock radius so a straight chase needs more than 90 m.
            var velocity=(crossing?new V(0,1,0):axis)*(MaxVelocity(3)*1.25*1.38);
            jet.Position=new V(2050,550,1100);
            var eye=g.lastEye=UnitCenter(jet)-axis*3190;
            g.lastYaw=Math.PI/2;g.lastPitch=0;g.singleReady=true;
            var pose=new CameraPose(eye,g.lastYaw,0);
            g.home.HQ.Lab=1;g.home.Science=18;
            if(guidance)g.Study(g.home,Tech.Guidance,true);
            string label=$"fast aircraft {east} / {dt} / cross {crossing} / lock {guidance}";
            for(int i=0;i<55;i++){g.Time+=.025;g.AimTube(pose,.025,i==0);}
            Test(g.sightUp&&g.liftTime==1&&g.ScopeView().Lock==(guidance?1:0)&&g.home.Science==(guidance?0:18),label+" research");
            g.ShootTube(eye,axis);
            Test(g.roundsInFlight.Single().Guided==guidance&&g.roundsInFlight.Single().Speed>velocity.Length*3,label+" release");
            double at=g.Time;
            while(g.roundsInFlight.Count!=0&&g.Time<at+3)
            {
                g.mossCenters[jet]=UnitCenter(jet);jet.Position+=velocity*dt;
                g.previousFrame=g.Time;g.Time+=dt;g.TickRounds(p,dt);
            }
            Test(!g.roundsInFlight.Any()&&g.Hits==(guidance?1:0)&&
                (guidance?g.rocketHit.Kind==MossTarget.Hull:g.rocketHit.Kind==MossTarget.Range),label+" "+g.rocketHit);
            flights++;
        }
        Console.WriteLine($"PASS {flights} max-boost aircraft, pursuit and crossing, lab gate, 12.5/40/120 Hz");
        Console.WriteLine($"Lane at {origin.X:F0}, {origin.Y:F0}, {origin.Z:F0}");
        foreach(bool east in new[]{false,true})
        foreach(double dt in new[]{.08,.025,1d/120})
        foreach(string weapon in new[]{"moss","comet","salvo","grenade","throw"})
        foreach(bool moves in new[]{false,true})
        foreach(double over in new[]{-1d,0d,1d})
        {
            bool hand=weapon=="throw",orb=hand||weapon=="grenade";
            var battle=Range(scene,east,out var p);
            battle.lastEye=origin;
            var kit=Kits[orb?"aug":weapon];
            // Hand impacts have no artificial range cutoff. Use a short safety
            // fuse here to exercise exact terminal contact and splash beyond it.
            double max=orb?hand?200:720:kit.Range;
            double seconds=hand?.4:orb?OrbLife:weapon=="moss"?MossDuration:max/(weapon=="salvo"?WeaponMesh.RocketSpeed:1680);
            string info=$"{weapon} CT={east} dt={dt:F4} moving={moves} limit +{over}";
            battle.Equip(kit,true);
            var bot=new Bot{IsCt=!east,Enemy=true,Id=2,Health=800};
            battle.Bots.Add(bot);
            V Target(double t)=>origin+new V(max+over+13,moves?470*(t-seconds):0,orb?0:16);
            bot.Eye=Target(0);
            AirCharge? charge=null;
            if(hand)
            {
                battle.AddLob(Payload.Impact,null,origin,new(500,0,.5*GravityLob*seconds),seconds);
                charge=battle.flying.Single();
            }
            else if(orb)battle.LaunchArc(new(origin,Math.PI/2,0));
            else if(kit.Shape=="acid")battle.LaunchMoss(null,origin,axis,kit.Damage);
            else battle.LaunchRound(null,origin,axis,null,kit,kit.Damage);
            double start=battle.Time;
            bool fired=false;
            for(int i=1;i<2000;i++)
            {
                battle.BeginMossFrame();
                bot.Eye=Target(i*dt);
                battle.Time=start+i*dt;
                battle.UpdateOrb(dt);battle.TickLobs(p);battle.TickMoss(p,dt);battle.TickRounds(p,dt);
                if(battle.distanceUntil>0)
                {
                    bool hit=hand?charge!.Motion.P.X<origin.X+max-.1:battle.contact==MossTarget.Actor;
                    if(hand)Test(bot.Health<800&&battle.flying.Count==0,info+" splash on fuse or impact");
                    Test(hit==(over<=0),info+" / contact "+battle.contact);
                    Test(Math.Abs(battle.shotDistance*36-(max+Math.Min(0,over)))<1,info+" / range "+battle.shotDistance*36);
                    if(hit)Test(bot.Health<800,info+" direct damage");
                    if(!hit&&!orb)Test(bot.Health==800,info+" no damage past limit");
                    Test(battle.roundsInFlight.Count+battle.mossBolts.Count==0&&battle.Pulse is null or {Burst:true},info+" consumed");
                    fired=true;break;
                }
                if(hand)
                {
                    var m=charge!.Motion;
                    double age=m.Elapsed;
                    V expect=origin+new V(500*age,0,.5*GravityLob*age*(seconds-age));
                    Test((m.P-expect).Length<.001&&age<=battle.Time-start+.00001,info+" free flight");
                }
                else if(orb&&battle.Pulse is {} body)
                    Test((body.Position-battle.OrbPath((battle.Time-start)/seconds)).Length<.001,info+" shell position");
                if(!orb&&weapon!="moss")
                    Test(Math.Abs((battle.FlightView().Single().Center-origin).Length-max*i*dt/seconds)<.001,info+" plasma/rocket position");
                else if(!orb)
                    Test((battle.VisibleMoss().Single().Center-battle.mossBolts.Single().At(i*dt)).Length<.001,info+" acid position");
            }
            Test(fired,info+" terminated");
            cases++;
        }
        Console.WriteLine($"PASS {cases} swept flights / direct, crossing, +/-1 and exact range, 12.5/40/120 Hz");
        foreach(string id in new[]{"glock","m3","tmp","ump45","scout","phase"})
        {
            var weapon=Kits[id];
            var (near,far,min)=Discharge.Decay(weapon);
            Test(Discharge.Retained(weapon,near)==1&&Math.Abs(Discharge.Retained(weapon,far)-min)<.00001&&
                Math.Abs(Discharge.Retained(weapon,(near+far)/2)-(1+min)*.5)<.00001,id+" attenuation");
            foreach(double over in new[]{-.001,0,.001})
            {
                var g=Range(scene,false,out var body);
                g.Bots.Add(new Bot{Id=8,Eye=origin+new V(weapon.Range+13+over,0,16),Health=800,IsCt=true,Enemy=true});
                var cue=g.FirstContact(origin,origin+axis*weapon.Range,1,null,origin,null,1,1,true);
                Test((cue.Kind==MossTarget.Actor)==(over<=0),id+" instant endpoint "+over);
            }
        }
        ShotReport best=default;
        best.Add(7,MossTarget.Surface,false);best.Add(90,MossTarget.Actor,true);best.Add(21,MossTarget.Surface,false);
        Test(best.Kind==MossTarget.Actor&&best.Guard&&best.Distance==90,"pellet priority");
        Console.WriteLine("PASS 18 hitscan boundaries, six attenuation curves and pellet priority");
        int rockets=0;
        foreach(bool east in new[]{false,true})
        foreach(double dt in new[]{.08,.025,1d/120})
        foreach(bool zoom in new[]{false,true})
        foreach(double distance in new[]{30d,328d,1970d})
        foreach(int suit in new[]{0,1,2})
        foreach(double offset in new[]{0d,15d,17d})
        {
            var g=Range(scene,east,out var p);
            var bot=new Bot{Id=7,Health=130,Vest=suit==0?0:suit==1?100:160,IsCt=!east,Enemy=true,
                Rank=suit==0?0:2,Commission=suit==2?Troop.Heavy:Troop.Line,WeaponId="glock"};
            g.Bots.Add(bot);
            // Cross the lane at constant speed. For grazing shots keep
            // lateral offset fixed through the entire frame.
            V Target(double t)=>origin+new V(distance,offset==0?(t-(distance-13)/WeaponMesh.InterceptorSpeed)*260:offset,16);
            bot.Eye=Target(0);
            g.lastEye=origin;g.singleReady=true;
            if(zoom){g.sightUp=true;g.liftTime=1;}
            g.ShootTube(origin,axis);
            string info=$"Icebreaker {distance}/{offset} {dt} CT={east} optic={zoom} suit={suit}";
            double start=g.Time;
            for(int i=1;i<500&&g.roundsInFlight.Count!=0;i++)
            {
                g.BeginMossFrame();bot.Eye=Target(i*dt);
                g.Time=start+i*dt;
                g.TickRounds(p,dt);
            }
            var hit=g.rocketHit;
            Test(hit.Until>g.Time&&g.roundsInFlight.Count==0&&g.Shots==1,info+" / confirmation");
            if(offset<16)
            {
                Test(hit.Kind==MossTarget.Actor&&hit.Target==7&&g.Hits==1&&g.bursts.Count==1,info+" / contact "+hit.Kind);
                Test(hit.Health==(suit<2?130:94)&&hit.Shield==(suit==0?0:72)&&hit.Destroyed==(suit<2)&&
                    hit.Splash==0&&hit.Others==0&&bot.Alive==(suit==2),info+" / damage "+hit);
            }
            else Test(hit.Kind==MossTarget.Range&&bot.Health==130&&g.Hits==0,info+" / near miss");
            rockets++;
        }
        Console.WriteLine($"PASS {rockets} rocket shots, 3 ranges, 3 suits, crossing, edge, miss, optic, both sides");
        var drill=Range(scene,false,out var pilot);
        Bot Place(int id,V eye,bool ally=false)
        {
            var member=new Bot{Id=id,Enemy=!ally,IsCt=!ally,Health=800,Eye=eye};
            drill.Bots.Add(member);return member;
        }
        var nearVictim=Place(1,origin+new V(35,0,24));
        var farVictim=Place(2,origin+new V(0,116,24));
        var outside=Place(3,origin+new V(0,155,24));
        var friend=Place(4,origin+new V(0,14,24),true);
        var direct=Place(5,origin+new V(0,13,24));
        drill.BurstOrb(origin,new(.8,MossTarget.Actor,5,null,direct,direct.Eye),MossTarget.Actor);
        Test(direct.Health<nearVictim.Health&&nearVictim.Health<farVictim.Health&&farVictim.Health<800&&
            outside.Health==800&&friend.Health==800,"one direct hit and fading splash");
        Test(drill.Hits==1,"one credit per trigger");
        var once=direct.Health;
        drill.Bots.Clear();
        var blocker=drill.home;
        blocker.Unit=2;blocker.Hull=400;blocker.AirUntil=0;
        blocker.Position=origin;
        var center=UnitCenter(blocker);
        var behind=Place(6,center+new V(66,0,24));
        var burst=center-new V(65,0,0);
        Test(drill.FireTrace(burst,behind.Eye-new V(0,0,24))<1,"vehicle occludes blast lane");
        drill.BurstOrb(burst,default,MossTarget.Surface);
        Test(behind.Health==800&&blocker.Hull==400,"allied vehicle occlusion");
        Console.WriteLine($"PASS frag hit {800-once:F0}, decreasing splash, allies and cover");
        foreach(int count in new[]{5,8,11,12,24,32,64})
        {
            Test(MarksmanSlots(count,false)==count/12,"enlistment cap");
            var list=Range(scene,false,out var p);
            for(int n=0;n<count;n++)list.Bots.Add(new Bot{Id=n+1,Health=100,WeaponId="glock"});
            int slots=Math.Max(1,count/12);
            foreach(var member in list.Bots)
                if(list.WantsPrecision(member))member.WeaponId="scout";
            Test(list.Bots.Count(b=>b.WeaponId=="scout")==slots,count+" no over-looting");
        }
        Console.WriteLine("PASS automatic sniper slots for 5..64, salvage allowance");
        return 0;
    }
}
