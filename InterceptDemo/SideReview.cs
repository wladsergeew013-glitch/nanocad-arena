namespace CadDustLab;

public sealed partial class Combat
{
    // Called after the real entry, aiming and camera checks, on both maps.
    private void SideChecks(Player player,bool east,Action<bool,string> check,Action<string> save)
    {
        var b=home;
        var before=b.GearSet;
        var saved=Bots.ToArray();
        Bots.Clear();
        var dummy=new Bot{Id=1,Enemy=true,IsCt=!east,Health=900};
        Bots.Add(dummy);
        bool fired=false,back=false;
        var audio=new List<GameAudio.Voice>();
        SoundOn=true;
        Stepped+=audio.Add;
        void Reset(int left=1,int right=1)
        {
            b.GearSet=new(new(2,1),new(left,1),new(right,1),default,default);
            foreach(var s in b.Servos)s.Reset(Time);
            trails.Clear();audio.Clear();
            PilotConfig.Manual=true;PilotConfig.Selected=0;
            b.NextAttack=0;b.Azimuth=b.Course;b.Elevation=0;
            CancelGroupInput();
            TrackView(default,2);
        }
        void Frame(GameInput input)
        {
            Time+=.025;
            SyncCamera();
            TrackView(input,.025);
        }
        var buttons=new GameInput{RightHeld=true};
        for(int i=0;i<32&&!fired;i++)
        {
            orbit=0;drivePitch=-.12;
            b.Course=i*Math.PI/16;
            preferCabin=false;SyncCamera();back|=!cockpit;
            preferCabin=true;SyncCamera();
            var station=chase.Eye+Heading(b.Course)*386;
            if(!scene.TryWalk(station,default,out var deck,160))continue;
            dummy.Eye=deck;
            var line=deck-new V(0,0,17)-chase.Eye;
            drivePitch=Math.Asin(line.Z/line.Length)-.12;
            SyncCamera();
            Reset();
            if(sight.State!=DriveTracking.Ready||sight.Point==default||
                (sight.Point-dummy.Eye).Length>40||b.Servos[0].State!=DriveTracking.Ready||
                b.Servos[1].State!=DriveTracking.Ready)continue;
            Frame(buttons);
            fired=true;
        }
        check(fired&&trails.Count==2&&pilotTriggers==6,"RMB drives both installed sponsons");
        check(trails.All(t=>t.Kind==TrailKind.Bullet&&t.Machine==east&&(t.End-sight.Point).Length<.001)&&
            (trails[0].Start-trails[1].Start).Length>35,"different muzzles, one actual reticle contact");
        check(audio.Count(v=>v.Kind==(east?Sound.Lattice:Sound.Coax))==2&&dummy.Health<900,
            "two matching reports and real damage");
        Frame(buttons);
        save("paired");
        check(trails.Count==2,"no duplicate shot during cooldown");
        for(int i=0;i<5;i++)Frame(buttons);
        check(trails.Count==4,"repeat after 136 ms");
        Reset(0,1);Frame(buttons);
        check(trails.Count==1&&pilotTriggers==4,"single right mount");
        Reset(1,0);Frame(buttons);
        check(trails.Count==1&&pilotTriggers==2,"single left mount");
        Reset(1,3);Frame(buttons);
        check(trails.Count==1&&b.Servos[1].State==DriveTracking.WrongTarget,"AA independently refuses ground shot");
        Reset();GroupKey('X');
        double intact=dummy.Health;
        Frame(new GameInput(Fire:true));
        check(pilotTriggers==1&&shells.Count==1&&trails.Count==0&&b.NextAttack>Time&&dummy.Health==intact,
            "left click launches one round after X without instant hit");
        for(int step=0;step<24&&shells.Count>0;step++){BeginMossFrame();Time+=.02;TickRounds(player,.02);}
        check(bursts.Any(q=>q.Radius==162)&&dummy.Health<intact&&shells.Count==0,"tank contact at arrival");
        Time+=.15;save("blast");
        Reset();GroupKey('Z');
        var current=dummy.Health;
        Frame(buttons);
        PodTick(b,east,player,.025);
        check(!PilotConfig.Manual&&dummy.Health<current&&trails.Count==2,"manual pair overrides automatic support");
        PilotConfig.Manual=true;
        var outOfArc=new PilotContact(chase.Eye-Heading(b.Course)*240,default,ContactKind.World,0,null,null);
        TrackPod(1,b.Servos[0],outOfArc,.05,true);
        check(b.Servos[0].State==DriveTracking.Limit&&trails.Count==2,"wrong arc cannot fire");
        var contact=trails[0].End;
        var lateral=Heading(b.Course+Math.PI*.5);
        var soldier=new Bot{Id=2,Enemy=true,IsCt=!east,Eye=contact+lateral*30+new V(0,0,20)};
        var friend=new Bot{Id=3,Enemy=false,IsCt=east,Eye=contact-lateral*30+new V(0,0,20)};
        var far=new Bot{Id=4,Enemy=true,IsCt=!east,Eye=contact+lateral*300+new V(0,0,20)};
        Bots.Add(soldier);Bots.Add(friend);Bots.Add(far);
        current=dummy.Health;
        var salvo=new CannonRound(b,++flightSerial,Side,trails[0].Start,(contact-trails[0].Start).Unit,true,Time){Point=contact};
        var protection=dummy.Vest;
        var directLoss=Balance.InfantryHit(Math.Max(b.GearSet.Impact(b.Unit),b.GearSet.Splash(b.Unit)),DamageType.Standard,BotArmor(dummy),ref protection);
        CannonImpact(salvo,new(.7,MossTarget.Actor,dummy.Id,null,dummy,dummy.Eye),player,Time);
        check(soldier.Health<100&&friend.Health==100&&far.Health==100&&dummy.Health==current-directLoss&&dummy.Vest==protection&&directLoss>0,
            "splash radius, friendly and direct victim exclusions");
        check(back,"chase view has a clear direction");
        Stepped-=audio.Add;
        SoundOn=false;
        b.GearSet=before;trails.Clear();bursts.Clear();
        Bots.Clear();Bots.AddRange(saved);CancelGroupInput();
    }
}
