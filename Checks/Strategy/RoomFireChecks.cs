namespace CadDustLab;

public sealed partial class Combat
{
    // One process, both ends of a real temporary room. No window and no sound device.
    private static int CheckRoomFire()
    {
        var scene=Scene.Load(ArenaDefinition.Glacier);
        foreach(bool east in new[]{false,true})
        {
            string root=Path.Combine(Path.GetTempPath(),"Intercept-fire-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),205);
                var player=new Player(scene);
                g.RestartRound(player,true);
                g.Time=g.freezeEnds+16;
                g.suit=2;
                using var owner=FolderMatch.Create(root,true,9);
                RoomInfo Current()=>FolderMatch.Find(root).Single();
                var room=Current();
                ExpectArms(room.Status==RoomStatus.Available,"owner lease");
                using(var guest=FolderMatch.Join(room))
                {
                    ExpectArms(Current().Status==RoomStatus.Full,"guest lease");
                    bool rejected=false;
                    try{using var duplicate=FolderMatch.Join(room);}
                    catch(IOException){rejected=true;}
                    ExpectArms(rejected,"stale invitation cannot take an occupied seat");
                }
                ExpectArms(Current().Status==RoomStatus.Available,"seat released");
                using var join=FolderMatch.Join(room);
                g.Attach(owner);
                var sounds=new List<GameAudio.Voice>();
                g.Stepped+=sounds.Add;
                int index=0;
                void Key(bool fire)
                {
                    join.Send(new(++index,0,0,0,0,false,false,fire,index/2,0,0,0));
                    ExpectArms(SpinWait.SpinUntil(()=>owner.Controls?.Serial==index,3000),"mailbox input");
                    g.PeerTick(.016,player);
                }
                Key(false);
                var b=g.seat??throw new InvalidOperationException("missing guest");
                b.Eye=new(888,1395,64);b.Heading=0;b.ReloadUntil=0;
                g.lastEye=b.Eye+new V(64,0,0);g.lastYaw=0;g.EnableSound(true);
                g.Equip(Kits["cyclone"],true);
                g.lastShot=g.Time-.032;
                var victim=new Bot{Id=411,IsCt=!east,Enemy=true,Health=900,WeaponId="ak47",Eye=b.Eye+new V(0,100,18)};
                g.Bots.Add(victim);
                b.WeaponId="m3";b.Magazine=8;b.NextShot=0;
                Key(true);
                ExpectArms(b.Magazine==7&&g.trails.Count(t=>t.Source==b.Id&&t.Machine==east)==7,"network spread");
                ExpectArms(sounds.Any(s=>s.Kind==Armory.Report(Kits["m3"],east)&&s.Pan<-.45),"directional nearby report "+string.Join(", ",sounds));
                g.Time+=.025;
                g.PeerTick(.016);
                ExpectArms(b.Magazine==7,"network interval");
                // Simulate a destination that stays unavailable longer than one heartbeat.
                string mailbox=Path.Combine(root,"world.json");
                if(east)Directory.CreateDirectory(mailbox);
                try
                {
                    g.PublishPeer(player);
                    if(east)Thread.Sleep(330);
                }
                finally{if(east)Directory.Delete(mailbox);}
                ExpectArms(SpinWait.SpinUntil(()=>join.Latest?.Frame.ShotIndex==1,4000),
                    $"mailbox world written={File.Exists(mailbox)} shot={join.Latest?.Frame.ShotIndex}");
                var f=join.Latest!.Frame;
                ExpectArms(f.SpentBrass.Length==(east?0:1)&&f.Flash&&f.ShotAge<.05&&f.Weapon.Id=="m3","guest visual");
                ExpectArms(f.Actors.Any(a=>a.Id==0&&a.GunMotion.Kick>0),"host recoil");
                ExpectArms(victim.Health<900&&f.HitMarker&&f.Dealt==(int)(900-victim.Health)&&f.Contact==MossTarget.Actor&&
                    f.ShotMeters>2&&f.ShotMeters<3&&!g.Snapshot().HitMarker,"P2 has its own confirmed damage, distance and tracer");
                g.Bots.Remove(victim);
                var frame=scene.Render(f.Time,join.Latest!.Camera,f);
                ExpectArms(frame.Polygons.Count>0,"guest rendered");
                b.WeaponId="comet";b.Magazine=3;b.NextShot=0;g.Time+=.8;
                Key(true);
                g.PublishPeer(player);
                ExpectArms(SpinWait.SpinUntil(()=>join.Latest?.Frame.ShotIndex==2,4000),"plasma packet");
                ExpectArms(join.Latest!.Frame.Flights is [{Rocket:false}]&&b.Magazine==2,"guest plasma");

                // Send an actual changed course through the shared room. The
                // guest sees the same ship without opening the host's map.
                ExpectArms(g.DispatchCruiser(new V(888,1395,64.03),null),"room cruiser");
                g.Handle('M');g.Handle('K');
                g.callPointer=StrikeSelection.FromChart(g.strike.View.Plot(new V(-2490,2643,64.03)));
                g.StrikePointer(new GameInput(Fire:true));g.CommitStrike();
                ExpectArms(g.MapOpen&&g.cruiser is {Course:not null},"host map order");
                g.Time+=.08;g.PublishPeer(player);
                ExpectArms(SpinWait.SpinUntil(()=>join.Latest?.Frame.Cruiser==g.cruiser,4000),"guest receives the course");
                var guestFrame=join.Latest!.Frame;
                ExpectArms(!guestFrame.Field.Open&&!guestFrame.Calls.Open&&guestFrame.Calls.Strike==default&&
                    guestFrame.Cruiser!.Value.Pose(guestFrame.Time)==g.cruiser!.Value.Pose(g.Time),"guest view during a turn");
                // Exercise P2 through the real file mailbox, including repeated
                // delivery and loss of the peer while holding a live fuse.
                b.Charges=2;b.Loaded=Payload.Fragment;
                int actions=0,triggers=index/2;
                void CastKey(bool held=false,bool draw=false,double elapsed=.04)
                {
                    if(draw)actions++;
                    if(held)triggers++;
                    join.Send(new(++index,0,0,0,0,false,false,held,triggers,0,0,0,Grenade:actions,LeftHanded:east));
                    ExpectArms(SpinWait.SpinUntil(()=>owner.Controls?.Serial==index,3000),"grenade command");
                    g.Time+=elapsed;g.PeerTick(.016,player);
                }
                CastKey();CastKey(draw:true);
                g.PeerTick(.016,player);
                ExpectArms(g.remoteThrow.Lifted&&g.remoteThrow.Left==east&&b.Charges==2,"idempotent draw");
                CastKey(draw:true);
                ExpectArms(!g.remoteThrow.Lifted&&b.Charges==2,"cancel");
                CastKey(draw:true);CastKey(true);CastKey(true,elapsed:.42);
                g.PublishPeer(player);
                ExpectArms(SpinWait.SpinUntil(()=>join.Latest?.Frame.BeltGrenades is
                    {Hand.Armed:true,Count:1,Path.Length:>1},4000),"live P2 path");
                ExpectArms(g.Snapshot().Actors.Single(a=>a.Id==b.Id).Throw.Armed&&
                    !g.Snapshot().BeltGrenades.Active,"P1 sees the thrower's pose only");
                CastKey();CastKey(elapsed:.16);CastKey(elapsed:.22);
                g.PublishPeer(player);
                ExpectArms(SpinWait.SpinUntil(()=>join.Latest?.Frame.Thrown.Any(t=>t.OwnerId==b.Id)==true,4000),
                    "P2 sees his own projectile");
                ExpectArms(g.flying.Count==1&&!g.remoteThrow.Lifted&&b.Magazine==2&&b.Charges==1,"one P2 delivery");
                CastKey(draw:true);CastKey(true);CastKey(true,elapsed:.39);
                g.Disconnect();
                ExpectArms(g.flying.Count==2&&g.flying.All(c=>c.Owner==b)&&b.Charges==0&&
                    !g.remoteThrow.Lifted,"disconnect drops a live grenade");
                Console.WriteLine($"PASS room {(east?"Collective":"Dominion")} / 7 pellets, 1 trigger, spatial audio, plasma, cruiser course and P2 grenade");
            }
            finally
            {
                // Only files created in this test's fresh, private room.
                foreach(var name in new[]{"input.json","world.json","owner.lock","guest.lock","Intercept-041-glacier.room"})
                    File.Delete(Path.Combine(root,name));
                Directory.Delete(root);
            }
        }
        return 0;
    }
}
