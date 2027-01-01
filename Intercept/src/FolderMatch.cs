using System.IO;
using System.Text.Json;

namespace CadDustLab;

// Two fixed mailboxes, one writer each. A room is a new, empty, trusted folder.
// All recurring file access and JSON work stays off the game and CAD threads.
public sealed partial class FolderMatch : IDisposable
{
    internal sealed record Input(long Serial,double X,double Y,double Forward,double Strafe,bool Run,bool Duck,bool Fire,int Taps,int Aim,int Reload,int Jump,bool Shoulder=false,int NozzleMetres=Nozzle.Default,int Grenade=0,bool LeftHanded=false);
    internal sealed record World(CameraPose Camera,CombatSnapshot Frame);
    private sealed record Packet<T>(Guid Room,long Sequence,T Value);
    // Peers render their own local BSP. A pre-harbor client must never
    // enter the new arena with the old collision and cover locations.
    private const string Marker="Intercept-041-dry-port.room";
    private const string LegacyPort="Intercept-041.room";
    private readonly string root;
    private readonly FileStream lease;
    private readonly Guid room;
    private readonly JsonSerializerOptions json=new(){IgnoreReadOnlyProperties=true,MaxDepth=20};
    private readonly Thread thread;
    private volatile bool stop;
    private volatile World? pending,world;
    private volatile Input? outgoing,incoming;
    private long seen,sequence=DateTime.UtcNow.Ticks,received,submitted;
    public bool Host {get;}
    public bool Connected=>Interlocked.Read(ref received)>0&&Environment.TickCount64-Interlocked.Read(ref received)<1500;
    internal Input? Controls=>Connected?incoming:null;
    internal World? Latest=>world;
    internal void Submit(World frame){pending=frame;Interlocked.Exchange(ref submitted,Environment.TickCount64);}
    internal void Send(Input keys){outgoing=keys;Interlocked.Exchange(ref submitted,Environment.TickCount64);}
    public string Name=>Path.GetFileName(Path.TrimEndingDirectorySeparator(root));
    private FolderMatch(string path,bool snow,Guid? expected)
    {
        root=Path.GetFullPath(path);
        CheckFolder(root);
        Snow=snow;
        Host=!expected.HasValue;
        string marker=Path.Combine(root,Stamp(snow));
        if(Host&&Directory.EnumerateFileSystemEntries(root).Any())
            throw new IOException("Папка занята. Создайте отдельную подпапку или выберите пустую.");
        room=Host?Guid.NewGuid():VerifyHost(root,snow,expected!.Value);
        string file=Path.Combine(root,Host?"owner.lock":"guest.lock");
        if(!Host)Exists(file); // Reject redirected lock files.
        // On Linux FileShare.Read is a shared flock, so both a second writer
        // and the lobby probe could acquire it. Reserve the seat exclusively.
        lease=new FileStream(file,Host?FileMode.CreateNew:FileMode.OpenOrCreate,FileAccess.ReadWrite,
            OperatingSystem.IsLinux()?FileShare.None:FileShare.Read);
        try
        {
            if(Host)
            {
                using var stamp=new FileStream(marker,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                stamp.Write(System.Text.Encoding.ASCII.GetBytes(room.ToString("N")));
            }
            else
            {
                // The host may have left after the scan or during reservation.
                if(!Busy(Path.Combine(root,"owner.lock"))||ReadText(marker,64)!=room.ToString("N"))
                    throw new IOException("Ведущий вышел или матч изменился. Обновите список.");
            }
            thread=new Thread(Pump){IsBackground=true,Name="Port 17 room"};
            thread.Start();
        }
        catch{lease.Dispose();throw;}
    }
    private static string ReadText(string path,int bound)
    {
        if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))throw new IOException("Unexpected link");
        using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        if(f.Length<1||f.Length>bound)throw new InvalidDataException();
        var data=new byte[(int)f.Length];
        for(int offset=0;offset<data.Length;){int read=f.Read(data,offset,data.Length-offset);if(read==0)throw new EndOfStreamException();offset+=read;}
        return System.Text.Encoding.UTF8.GetString(data);
    }
    private void Write<T>(string name,T data)
    {
        string file=Path.Combine(root,name);
        string temp=Path.Combine(root,Guid.NewGuid().ToString("N")+".part");
        using var buffer=new MemoryStream();
        JsonSerializer.Serialize(buffer,new Packet<T>(room,++sequence,data),json);
        bool mine=false;
        try
        {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                mine=true;
                stream.Write(buffer.GetBuffer(),0,(int)buffer.Length);
            }
            File.Move(temp,file,true);
            mine=false;
        }
        finally{if(mine)File.Delete(temp);}
    }
    private T? Read<T>(string name,int max) where T:class
    {
        var packet=JsonSerializer.Deserialize<Packet<T>>(ReadText(Path.Combine(root,name),max),json);
        if(packet==null||packet.Room!=room||packet.Sequence<=seen||packet.Value==null)return null;
        seen=packet.Sequence;
        return packet.Value;
    }
    internal static bool ValidFleet(CombatSnapshot frame)
    {
        // Slots survive the loss of a chassis and are reused by that model.
        // At full capacity each side may have reserved 6 scouts, 4 walkers,
        // 3 tracked vehicles, 3 aircraft and two factory reserves. Each
        // reserve always reuses its own slot, even after changing models.
        // One dedicated superheavy can be produced and reused per faction.
        const int slots=19;
        int west=0,east=0,heavy=0;
        bool Include(BaseView unit)
        {
            if(unit.VehicleId is <1 or >slots||(unit.Unit is <0 or >4&&unit.Unit!=Titan.Model(unit.East))||!unit.Air.Valid)return false;
            if(Titan.Is(unit.Unit))
            {
                int side=unit.East?2:1;
                if((heavy&side)!=0)return false;
                heavy|=side;
            }
            int bit=1<<(unit.VehicleId-1);
            if(((unit.East?east:west)&bit)!=0)return false;
            if(unit.East)east|=bit;else west|=bit;
            return true;
        }
        var a=frame.Economy.Home;
        var b=frame.Economy.Rival;
        if(a.East==b.East||!Include(a)||!Include(b)||frame.OtherVehicles==null||
            frame.OtherVehicles.Length>2*(slots-1))return false;
        foreach(var unit in frame.OtherVehicles)if(!Include(unit))return false;
        return true;
    }
    private void Pump()
    {
        try
        {
            World? sent=null;
            while(!stop)
            {
                try
                {
                    bool fresh=Environment.TickCount64-Interlocked.Read(ref submitted)<250;
                    try
                    {
                        // Retry an unsent snapshot even if a busy share outlasted the heartbeat.
                        // Expired input must never be replayed as a new trigger.
                        if(Host&&pending is {} state&&(fresh||!ReferenceEquals(sent,state)))
                        {
                            Write("world.json",state);
                            sent=state;
                        }
                        if(!Host&&fresh&&outgoing is {} keys)Write("input.json",keys);
                    }
                    catch(IOException){ /* The other process may still be reading the last frame. */ }
                    if(Host)
                    {
                        if(Read<Input>("input.json",2048) is {} next){incoming=next;Interlocked.Exchange(ref received,Environment.TickCount64);}
                    }
                    else
                    {

                        if(Read<World>("world.json",262144) is {Frame:{} f} view &&
                           f.Weapon!=null&&Combat.Catalog.Contains(f.Weapon)&&f.Menu==-1&&!f.Field.Open&&f.Field.Priority is >=-1 and <Sector.Count&&
                           f.Notice!=null&&f.RoundResult!=null&&f.SpectatorName!=null&&f.InterfaceSize is >=1 and <=4&&
                           f.Actors is {Length:<=19}&&f.Actors.All(a=>a!=null&&a.Kit!=null&&Combat.Kits.ContainsKey(a.Kit)&&a.WalkPhase>=0&&a.WalkPhase<1e6)&&
                           f.Effects is {Length:<=48}&&f.Effects.All(a=>a!=null)&&
                           f.Debris is {Length:<=32}&&f.Calls.Pads is {Length:<=8}&&f.Sectors is {Length:Sector.Count}&&f.Sectors.All(s=>s.Id>=0&&s.Id<Sector.Count)&&f.Front.Crates is {Length:<=Combat.CrateLimit}&&f.Front.Crates.All(c=>c.Uses is >=1 and <=4&&c.Source>=-1&&double.IsFinite(c.Bearing)&&(!c.Launcher||c.Airlift&&!c.Health&&c.Uses==1))&&f.Drops is {Length:<=80}&&f.Drops.All(d=>d!=null&&Combat.Catalog.Any(w=>w.Id==d.Weapon))&&
                           f.Scores is {Length:<=20}&&f.Scores.All(a=>a!=null)&&
                           f.Wrecks is {Length:<=Combat.MaxWrecks}&&f.Yards is {Length:<=3}&&f.Yards.All(y=>y.Valid)&&
                           f.OrdersForHQ is {Length:<=3}&&f.OrdersForHQ.All(k=>k>=Troop.Line&&k<=Troop.Prism)&&
                           f.Events is {Length:<=4}&&f.Events.All(e=>e.Item!=null)&&f.Trails is {Length:<=32}&&
                           f.SpentBrass is {Length:<=10}&&f.SpentBrass.All(x=>x>=0&&x<.56)&&
                           f.Streams is {Length:<=20}&&f.Streams.All(j=>j.Valid())&&
                           f.Incoming is {Length:<=4}&&f.Incoming.All(x=>x.Valid())&&
                           f.Departing is {Length:<=4}&&f.Departing.All(x=>x.Valid(true))&&
                           (f.Cruiser==null||f.Cruiser.Value.Valid())&&
                           f.Breaches is {Length:<=BreachView.Limit}&&f.Breaches.All(p=>p.Valid)&&
                           ValidFleet(f)&&
                           f.Flights is {Length:<=128}&&f.Bursts is {Length:<=32}&&f.MossFlights is {Length:<=128}&&f.MossSplashes is {Length:<=32})
                        {world=view;Interlocked.Exchange(ref received,Environment.TickCount64);}
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
                { /* Missing peer, interrupted write or a temporarily unavailable share. */ }
                Thread.Sleep(40);
            }
        }
        finally{lease.Dispose();}
    }
    public void Dispose(){stop=true;thread.Join(200);}
}

public sealed partial class Combat
{
    private FolderMatch? link;
    private FolderMatch.Input? lastPeer;
    private Player? peerBody;
    private Bot? seat;
    private long serial;
    private double localTime;
    private double mouseX,mouseY,peerShot=-100,lastSent;
    private int peerSequence;
    private readonly Queue<double> peerCases=new(10);
    private int taps,aims,reloads,jumps,grenadePress;
    private bool peerRelease;
    private bool peerAim,guestShoulder;
    private string NetworkLabel=>link==null?"":(link.Host?"HOST":"P2")+"  /  "+
        (link.Connected?"ONLINE":Language.Pick("ОЖИДАНИЕ","WAITING"))+"  "+new string(link.Name.Where(char.IsLetterOrDigit).Take(12).ToArray());
    public bool IsGuest=>link?.Host==false;
    internal FolderMatch? RoomLink=>link;
    public void Attach(FolderMatch session)
    {
        if(scene.Arena.Demolition||scene.Arena.Snow!=session.Snow)
            throw new InvalidOperationException("Карта комнаты не совпадает с текущей картой.");
        Disconnect();
        if(careerOpen)CloseMenu();
        localTime=Time;lastSent=-1;ConvertRoster(HealthScale,100);link=session;
    }
    public void Disconnect()
    {
        bool guest=IsGuest;
        ReleasePeerHand();
        int previous=HealthScale;link?.Dispose();link=null;ConvertRoster(previous,HealthScale);seat=null;peerBody=null;lastPeer=null;peerAim=false;
        if(guest){Time=localTime;score=false;}
        guestShoulder=false;heardRoom=null;ResetSoundstage();serial=taps=aims=reloads=jumps=grenadePress=0;peerRelease=remoteThrow.Lifted=false;mouseX=mouseY=0;peerShot=-100;peerSequence=0;peerReportedAt=-100;peerReport=default;peerCases.Clear();peerAim=false;
    }
    private void SendControls(GameInput input)
    {
        score=input.Score;
        double sensitivity=(double)MouseSensitivity/DefaultSensitivity;
        mouseX+=input.Dx*sensitivity;mouseY+=input.Dy*sensitivity;
        if(input.Actions?.Contains((int)'J')==true)guestShoulder=!guestShoulder;
        // Absolute setting survives skipped mailbox writes without duplicating scrolls.
        if(!score&&link!.Latest?.Frame is {Dead:false,Weapon.Shape:"flare"}&&input.Actions is {} actions)
            foreach(int key in actions)flameMetres=Nozzle.Scroll(flameMetres,key);
        if(input.Aim)aims++;if(input.Actions?.Contains((int)'R')==true)reloads++;
        if(input.Jump)jumps++;if(input.Fire)taps++;
        if(!score&&(input.Actions?.Contains((int)'G')==true||
            input.Actions?.Contains(27)==true&&link!.Latest?.Frame.BeltGrenades.Active==true))grenadePress++;
        link!.Send(new(++serial,mouseX,mouseY,input.Forward,input.Strafe,input.Walk,input.Duck,input.Fire,taps,aims,reloads,jumps,guestShoulder,flameMetres,grenadePress,LeftHanded));
        if(link.Latest is {} frame)
        {
            var state=frame.Frame;
            if(state.Time>Time)
            {
                var sound=Armory.Report(state.Weapon,Armory.Machine(state));
                if(state.Streams.Any(s=>s.Source==state.Viewer)&&state.Time>=peerShot)
                {Cue(sound);peerShot=state.Time+.145;}
                else if(state.ShotIndex!=peerSequence&&state.ShotAge<.145&&state.Weapon.Shape!="flare")Cue(sound);
                peerSequence=state.ShotIndex;
            }
            Time=state.Time;
            HearRoom(state);
        }
    }
    public CameraPose ViewPose(Player player)=>IsGuest&&link!.Latest is {} w?w.Camera:RenderCamera(player);
    public CombatSnapshot ViewState()
    {
        if(IsGuest&&link!.Latest is {} view)return view.Frame with{Network=NetworkLabel,Score=score,LeftHanded=LeftHanded,ShakePercent=ShakePercent,MouseSensitivity=MouseSensitivity};
        if(Dead)FinishFilm();
        if(PlayingFilm)return Playback();
        var viewNow=Snapshot() with{Network=NetworkLabel};
        RememberView(viewNow);
        return viewNow;
    }
    private void ReleasePeerHand()
    {
        if(remoteThrow.Lifted&&seat!=null)DropHand(remoteThrow,peerBody?.Eye??seat.Eye,seat);
        peerRelease=remoteThrow.Lifted=false;
    }

    private void PeerTick(double dt,Player? player=null)
    {
        if(link?.Host!=true||link.Controls is not {} input)
        {
            if(seat!=null&&seat.Alive&&peerBody?.Crouched==true)seat.Eye=scene.GroundNear(seat.Eye+new V(0,0,34));
            ReleasePeerHand();
            seat=null;peerBody=null;lastPeer=null;return;
        }
        if(seat==null||seat.Taken||seat.Pilot||seat.Enemy||!Bots.Contains(seat))
        {
            ReleasePeerHand();
            seat=Bots.FirstOrDefault(b=>!b.Enemy&&!b.Taken&&!b.Pilot&&!EnRoute(b)&&b.Id!=builder&&b.Project==null);
            if(seat==null)return;
            peerRelease=remoteThrow.Lifted=seat.Preparing=false;
            peerBody=null;peerMossNotice=null;peerHeatResult=null;peerShot=-100;peerCases.Clear();
        }
        var b=seat;
        if(peerBody==null||(b.Eye-peerBody.Eye).Length>12)
        {
            peerBody=new Player(scene);peerBody.Place(scene,b.Eye,b.Heading);peerAim=false;
        }
        var old=lastPeer??input;lastPeer=input;
        if(remoteThrow.Lifted)
        {
            if(remoteThrow.Pressed<0&&(input.Grenade!=old.Grenade||input.Aim!=old.Aim))
            {remoteThrow.Lifted=false;peerRelease=input.Fire;}
        }
        else if(b.Alive&&CanFight&&b.Charges>0&&input.Grenade!=old.Grenade)
        {
            RaiseHand(remoteThrow,b.Loaded,input.LeftHanded);
            peerAim=false;b.ReloadUntil=0;
        }
        else if(input.Aim!=old.Aim)peerAim=!peerAim;
        var body=peerBody;
        double scale=peerAim?Mounts.AimFov(Kits[b.WeaponId],Module.None,1)/90:1;
        body.Look(Math.Clamp(input.X-old.X,-800,800)*scale,Math.Clamp(input.Y-old.Y,-800,800)*scale);
        if(!b.Alive||!CanFight)
        {
            if(remoteThrow.Lifted&&player!=null)WorkHand(remoteThrow,body,b,player,false,false);
            return;
        }
        body.Move(scene,Math.Clamp(input.Forward,-1,1),Math.Clamp(input.Strafe,-1,1),false,dt,
            BotPace(b)<1?230*BotPace(b):input.Run&&!peerAim&&!remoteThrow.Lifted?345:230,input.Jump!=old.Jump,input.Duck,this);
        b.Eye=body.Eye;b.Heading=body.Yaw;b.Speed=body.Speed;b.WalkPhase=body.WalkPhase;
        if(remoteThrow.Lifted&&player!=null)
        {
            WorkHand(remoteThrow,body,b,player,input.Taps!=old.Taps&&!old.Fire,input.Fire);
            peerRelease=input.Fire;
            return;
        }
        if(peerRelease){peerRelease=input.Fire;return;}
        if(b.ReloadUntil>0&&Time>=b.ReloadUntil)
        {
            int amount=Math.Min(Kits[b.WeaponId].Magazine-b.Magazine,b.ReserveAmmo);b.Magazine+=amount;b.ReserveAmmo-=amount;b.ReloadUntil=0;
        }
        if((input.Reload!=old.Reload||b.Magazine==0)&&b.Magazine<Kits[b.WeaponId].Magazine&&b.ReserveAmmo>0&&b.ReloadUntil==0)b.ReloadUntil=Time+Kits[b.WeaponId].Reload*Tech.ReloadScale(BaseFor(b.IsCt).Mask);
        bool trigger=input.Fire||input.Taps!=old.Taps;
        if(!trigger||b.Magazine==0||b.ReloadUntil>0)return;
        var cam=body.Camera;
        var direction=HeatDirection(cam);
        if(b.DisruptedUntil>Time)
            direction=(direction+new V(Math.Sin(peerSequence*2.323)*.033,Math.Cos(peerSequence*2.323)*.033,Math.Cos(peerSequence*1.52)*.021)).Unit;
        if(b.WeaponId=="aurora")
        {
            if(Time+1e-9>=b.NextShot)
            {
                var kit=Kits[b.WeaponId];
                peerShot=-100;peerSequence++;
                b.Magazine--;b.NextShot=HeatNext(b.NextShot,kit.Interval);
                CastAurora(b,null,b.Eye,direction,peerAim,kit.Damage);
            }
            else if(StreamIndex(b.Id)>=0)CastAurora(b,null,b.Eye,direction,peerAim,0);
            return;
        }
        if(Time+1e-9<b.NextShot)return;
        var spec=Kits[b.WeaponId];
        if(spec.Shape!="knife")b.Magazine--;
        b.NextShot=spec.Interval<.155&&Time-peerShot<spec.Interval*1.9?
            HeatNext(b.NextShot,spec.Interval):Time+spec.Interval;
        peerShot=Time;peerSequence++;
        if(!b.IsCt&&Discharge.For(spec,false).Casing!=0)
        {
            if(peerCases.Count>=10)peerCases.Dequeue();
            peerCases.Enqueue(Time);
        }
        if(spec.Shape=="acid"){LaunchMoss(b,b.Eye,direction,spec.Damage);return;}
        if(spec.Id is "comet" or "salvo"){LaunchRound(b,b.Eye,direction,null,spec,spec.Damage);return;}
        ShotReport report=default;
        for(int pellet=0;pellet<spec.Pellets;pellet++)
            DirectRound(ref report,b,player,b.Eye,Fan(spec,direction,b.Heading,peerSequence,pellet),spec,pellet);
        peerReport=report;peerReportedAt=Time;
    }
    private void PublishPeer(Player host)
    {
        if(link?.Host!=true||seat is not {} b||peerBody==null||Time-lastSent<.03)return;
        lastSent=Time;
        var source=Snapshot();
        var actors=source.Actors.Where(a=>a.Id!=b.Id).ToList();
        if(!Dead&&!Driving)actors.Add(new(0,host.Eye,b.IsCt,host.WalkPhase,0,false){Class=Infiltrator?Specialty.Prism:Specialty.Commander,Heading=host.Yaw,Speed=host.Speed,Kit=Weapon.Id,Throw=source.BeltGrenades.Hand,Paint=source.Front.Paint,Attachments=source.Modules,Launcher=source.ArcMode,HandTransfer=source.Shift,
            PodMask=source.Turbines.Modules,Thrust=source.Turbines.Burning,Arm=source.Arm,GunMotion=WeaponMotion.At(Weapon,Time,source.Recoil),Suit=suit,Veil=Veil,EdgeKit=edgeKit,EdgeMotion=source.EdgeMotion,LeftEdge=source.LeftEdge,EdgeTime=Time,Life=Health,LifeLimit=LifeLimit,Job=Infiltrator?Language.Pick("Призма","Prism"):Language.Pick("Командир","Commander")});
        var kit=Catalog.First(w=>w.Id==b.WeaponId);
        // The guest can see active construction, but has no orders panel and
        // does not receive enemy plans, budgets, or ownership of an order.
        var sites=source.Projects.Where(job=>job.East==b.IsCt||job.Progress>0)
            .Select(job=>job.East==b.IsCt?job:job with{Cash=0,Energy=0,Directed=false}).ToArray();
        var camera=lastPeer?.Shoulder==true&&b.Alive&&!peerAim&&!peerBody.Crouched?ShoulderPose(peerBody.Camera,b):null;
        while(peerCases.TryPeek(out double t)&&(t>Time||Time-t>.55))peerCases.Dequeue();
        // The pad meter belongs to the operator in this camera, even if
        // the host is on a different pad (or nowhere near one).
        int peerYard=b.Alive?YardNumberAt(b.Eye):0;
        var direct=Time-peerReportedAt<.81&&peerReport.Any?peerReport:default;
        bool marked=Time-peerReportedAt<.38&&direct.Loss>0;
        var state=source with{RocketHit=default,Badge=default,FactoryPass=default,
            ShotMeters=direct.Any?direct.Distance/36:0,Contact=direct.Kind,GuardHit=direct.Guard,
            OutOfReach=direct.Any&&direct.Kind==MossTarget.Range,Deflected=direct.Stopped,
            StructureLeft=direct.Any?direct.Remaining:-1,Dealt=marked?direct.Loss:0,Elimination=marked&&direct.Destroyed,
            Arm=default,Wheel=default,Turbines=default,Disrupted=Math.Max(0,b.DisruptedUntil-Time),YardNumber=peerYard,ShoulderView=camera.HasValue,Projects=sites,Blueprint=default,Projection=null,Veil=0,VeilWait=0,VeilSeconds=0,EdgeKit=0,EdgeMotion=0,Pilot=source.Pilot with{Suit=(int)BotArmor(b),Open=false},Calls=source.Calls with{Strike=default,Run=b.Streak,Tickets=0,Strikes=0,Cruisers=0,Carried=false,Open=false,Single=false,Seated=false,Gunport=null,Budget=default,Integrity=0,Left=0,Discard=0,Optic=default,Pads=source.Calls.Pads.Select(x=>x.Driver==0?x with{Driver=-1}:x).ToArray()},Drive=default,Support=source.Support with{Patient=0,Progress=0,Respawn=0,Self=default},Actors=actors.ToArray(),PlayerEye=b.Eye,PlayerYaw=b.Heading,Weapon=kit,
            Ammo=b.Magazine,Reserve=b.ReserveAmmo,Health=Math.Clamp((int)b.Health,0,100),Armor=0,Kills=b.Kills,
            Scoped=peerAim,Fov=peerAim?Mounts.AimFov(kit,Module.None,1):90,Flash=Discharge.Visible(kit,Time-peerShot),Recoil=Math.Clamp(1-(Time-peerShot)/Discharge.RecoilTime(kit),0,1),
            ShotAge=Time-peerShot,ShotIndex=peerSequence,SpentBrass=peerCases.Select(at=>Time-at).ToArray(),
            Viewer=b.Id,HeatResult=peerHeatResult,FlameMetres=Nozzle.Clamp(lastPeer?.NozzleMetres??Nozzle.Default),
            WalkPhase=b.WalkPhase,MoveSpeed=b.Speed,HitMarker=marked||peerMossNotice is {Loss:>0}||peerHeatResult is {Loss:>0},MossNotice=peerMossNotice,DamagePulse=Math.Max(0,(b.HitUntil-Time)/.18),
            Lost=BotSkills[Difficulty].Damage,DamageFrom=null,Score=false,Menu=-1,DisplayGuns=Array.Empty<Fitting>(),Field=source.Field with{Open=false,Selected=0,Selection=0,BoxStart=null,Squad=Array.Empty<SquadMember>()},Dead=!b.Alive,
            Hidden=false,Sprint=false,HasOrb=b.Charges>0,ShopGrenade=null,
            BeltGrenades=ThrowSnapshot(remoteThrow,peerBody.Camera,b.IsCt?-1:1,b.Charges,b.Loaded),Tools=default,DeathCamera=false,SpectatorMode=0,SpectatorName="P2",
            Front=source.Front with{Flight=null,Target=null,Pinned=false,Issue="",Hint="",Hold=0,Paint=0},ArcMode=false,Shift=1,ArcWait=0,ModulesOpen=false,
            Arrivals=source.Arrivals.Select(w=>w with{Local=false}).ToArray(),
            Modules=Module.None,Money=0,Change=0,AllyAvailable=false,RestartProgress=0,Reload=b.ReloadUntil>0?1-(b.ReloadUntil-Time)/2:0,
            Notice=b.Alive?"P2    /    "+Language.Pick("Управление отрядом у ведущего","Host commands the squad"):""};
        link.Submit(new(camera??peerBody.Camera,state));
    }
}
