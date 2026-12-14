using System.IO;
using System.Text.Json;
#if !LINUX
using System.Windows.Forms;
#endif

namespace CadDustLab;

// Two fixed mailboxes, one writer each. A room is a new, empty, trusted folder.
// All recurring file access and JSON work stays off the game and CAD threads.
public sealed class FolderMatch : IDisposable
{
    internal sealed record Input(long Serial,double X,double Y,double Forward,double Strafe,bool Run,bool Duck,bool Fire,int Taps,int Aim,int Reload,int Jump);
    internal sealed record World(CameraPose Camera,CombatSnapshot Frame);
    private sealed record Packet<T>(Guid Room,long Sequence,T Value);
    private const string Marker="Intercept-024.room";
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
    public FolderMatch(string path,bool snow=false)
    {
        root=Path.GetFullPath(path);
        string marker=Path.Combine(root,snow?"Intercept-024-glacier.room":Marker);
        if(File.Exists(Path.Combine(root,snow?Marker:"Intercept-024-glacier.room")))
            throw new IOException("Хост выбрал другую карту. Выберите ту же карту перед подключением.");
        Host=!File.Exists(marker);
        if(Host&&Directory.EnumerateFileSystemEntries(root).Any())
            throw new IOException("Для нового матча выберите отдельную пустую папку.");
        room=Host?Guid.NewGuid():Guid.ParseExact(ReadText(marker,64),"N");
        string file=Path.Combine(root,Host?"owner.lock":"guest.lock");
        if(File.Exists(file)&&File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint))throw new IOException("Недоступная папка");
        lease=new FileStream(file,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read);
        try
        {
            if(Host)
            {
                using var stamp=new FileStream(marker,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                stamp.Write(System.Text.Encoding.ASCII.GetBytes(room.ToString("N")));
            }
            else
            {
                // A stale marker is not a running match. A real host excludes a writer.
                bool live=false;
                try{using var probe=new FileStream(Path.Combine(root,"owner.lock"),FileMode.Open,FileAccess.Write,FileShare.ReadWrite);}
                catch(IOException ex) when((ex.HResult&65535) is 32 or 33){live=true;}
                if(!live)throw new IOException("Матч завершён. Создайте новую пустую папку.");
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
        Interlocked.Exchange(ref received,Environment.TickCount64);
        return packet.Value;
    }
    private void Pump()
    {
        try
        {
            while(!stop)
            {
                try
                {
                    bool fresh=Environment.TickCount64-Interlocked.Read(ref submitted)<250;
                    try
                    {
                        if(Host&&fresh&&pending is {} state)Write("world.json",state);
                        if(!Host&&fresh&&outgoing is {} keys)Write("input.json",keys);
                    }
                    catch(IOException){ /* The other process may still be reading the last frame. */ }
                    if(Host)
                    {
                        if(Read<Input>("input.json",2048) is {} next)incoming=next;
                    }
                    else
                    {

                        if(Read<World>("world.json",131072) is {Frame:{} f} view &&
                           f.Weapon!=null&&Combat.Catalog.Contains(f.Weapon)&&f.Menu==-1&&!f.Field.Open&&
                           f.Notice!=null&&f.RoundResult!=null&&f.SpectatorName!=null&&f.InterfaceSize is >=1 and <=4&&
                           f.Actors is {Length:<=17}&&f.Actors.All(a=>a!=null&&a.Kit!=null&&Combat.Kits.ContainsKey(a.Kit)&&a.WalkPhase>=0&&a.WalkPhase<1e6)&&
                           f.Effects is {Length:<=48}&&f.Effects.All(a=>a!=null)&&
                           f.Debris is {Length:<=32}&&f.Calls.Pads is {Length:<=8}&&f.Sectors is {Length:4}&&f.Front.Crates is {Length:<=Combat.CrateLimit}&&f.Front.Crates.All(c=>c.Uses is >=1 and <=4&&c.Source>=-1)&&f.Drops is {Length:<=80}&&f.Drops.All(d=>d!=null&&Combat.Catalog.Any(w=>w.Id==d.Weapon))&&
                           f.Scores is {Length:<=17}&&f.Scores.All(a=>a!=null)&&
                           f.Events is {Length:<=4}&&f.Events.All(e=>e.Item!=null)&&f.Trails is {Length:<=32}&&f.OtherVehicles is {Length:<=6})
                            world=view;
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
    private double mouseX,mouseY,peerShot,lastSent;
    private int taps,aims,reloads,jumps;
    private bool peerAim;
    private string NetworkLabel=>link==null?"":(link.Host?"HOST":"P2")+"  /  "+
        (link.Connected?"ONLINE":Language.Pick("ОЖИДАНИЕ","WAITING"))+"  "+new string(link.Name.Where(char.IsLetterOrDigit).Take(12).ToArray());
    public bool IsGuest=>link?.Host==false;
    public void Connect(string directory)
    {
        Disconnect();
        localTime=Time;link=new FolderMatch(directory,scene.Arena.Snow);
        if(link.Host&&BotCount<3){Disconnect();throw new InvalidOperationException("Для игры вдвоём нужны минимум 3 бота.");}
    }
    public void Disconnect()
    {
        bool guest=IsGuest;
        link?.Dispose();link=null;seat=null;peerBody=null;lastPeer=null;peerAim=false;
        if(guest)Time=localTime;
    }
#if !LINUX
    internal void SelectRoom()
    {
        if(link!=null){Disconnect();return;}
        using var picker=new FolderBrowserDialog{Description="Перехват • Новая пустая папка — создать матч, папка ведущего — присоединиться",UseDescriptionForTitle=true,ShowNewFolderButton=true};
        if(picker.ShowDialog()!=DialogResult.OK)return;
        try{Connect(picker.SelectedPath);}
        catch(Exception e){Disconnect();MessageBox.Show(e.Message,"Перехват");}
    }
#endif
    private void SendControls(GameInput input)
    {
        mouseX+=input.Dx;mouseY+=input.Dy;
        if(input.Aim)aims++;if(input.Actions?.Contains((int)'R')==true)reloads++;
        if(input.Jump)jumps++;if(input.Fire)taps++;
        link!.Send(new(++serial,mouseX,mouseY,input.Forward,input.Strafe,input.Walk,input.Duck,input.Fire,taps,aims,reloads,jumps));
        if(link.Latest is {} frame)
        {
            if(frame.Frame.Time>Time&&frame.Frame.Flash&&Time>=peerShot){Cue(Sound.Shot);peerShot=frame.Frame.Time+.085;}
            Time=frame.Frame.Time;
        }
    }
    internal CameraPose ViewPose(Player player)=>IsGuest&&link!.Latest is {} w?w.Camera:RenderCamera(player);
    internal CombatSnapshot ViewState()
    {
        if(IsGuest&&link!.Latest is {} view)return view.Frame with{Network=NetworkLabel};
        return Snapshot() with{Network=NetworkLabel};
    }
    private void PeerTick(double dt)
    {
        if(link?.Host!=true||link.Controls is not {} input)
        {
            if(seat!=null&&seat.Alive&&peerBody?.Crouched==true)seat.Eye=scene.GroundNear(seat.Eye+new V(0,0,34));
            seat=null;peerBody=null;lastPeer=null;return;
        }
        if(seat==null||seat.Taken||seat.Pilot||seat.Enemy||!Bots.Contains(seat))
        {
            seat=Bots.FirstOrDefault(b=>!b.Enemy&&!b.Taken&&!b.Pilot&&!EnRoute(b)&&b.Id!=builder&&b.Project==null);
            if(seat==null)return;
            peerBody=null;
        }
        var b=seat;
        if(peerBody==null||(b.Eye-peerBody.Eye).Length>12)
        {
            peerBody=new Player(scene);peerBody.Place(scene,b.Eye,b.Heading);peerAim=false;
        }
        var old=lastPeer??input;lastPeer=input;
        if(input.Aim!=old.Aim)peerAim=!peerAim;
        var body=peerBody;
        double scale=peerAim?.65:1;
        body.Look(Math.Clamp(input.X-old.X,-800,800)*scale,Math.Clamp(input.Y-old.Y,-800,800)*scale);
        if(!b.Alive||!CanFight)return;
        body.Move(scene,Math.Clamp(input.Forward,-1,1),Math.Clamp(input.Strafe,-1,1),false,dt,
            BotPace(b)<1?230*BotPace(b):input.Run&&!peerAim?345:230,input.Jump!=old.Jump,input.Duck);
        b.Eye=body.Eye;b.Heading=body.Yaw;b.Speed=body.Speed;b.WalkPhase=body.WalkPhase;
        if(b.ReloadUntil>0&&Time>=b.ReloadUntil)
        {
            int amount=Math.Min(Kits[b.WeaponId].Magazine-b.Magazine,b.ReserveAmmo);b.Magazine+=amount;b.ReserveAmmo-=amount;b.ReloadUntil=0;
        }
        if((input.Reload!=old.Reload||b.Magazine==0)&&b.Magazine<Kits[b.WeaponId].Magazine&&b.ReserveAmmo>0&&b.ReloadUntil==0)b.ReloadUntil=Time+Kits[b.WeaponId].Reload*Tech.ReloadScale(BaseFor(b.IsCt).Mask);
        if((!input.Fire&&input.Taps==old.Taps)||Time<b.NextShot||b.Magazine==0||b.ReloadUntil>0)return;
        b.Magazine--;b.NextShot=Time+.115;peerShot=Time;
        var cam=body.Camera;
        var direction=new V(Math.Sin(cam.Yaw)*Math.Cos(cam.Pitch),Math.Cos(cam.Yaw)*Math.Cos(cam.Pitch),Math.Sin(cam.Pitch));
        var end=b.Eye+direction*2500;
        double hit=scene.Trace(b.Eye,end);Bot? victim=null;
        foreach(var other in Bots.Where(e=>e.Alive&&e.Enemy))
        {double t=HitBox(b.Eye,end,other.Eye);if(t<hit){hit=t;victim=other;}}
        double nodeDistance=Strongholds.Intersect(b.Eye,end,Side>0);
        bool node=nodeDistance<1&&nodeDistance<=hit+.000001;
        if(node){hit=nodeDistance;victim=null;}
        var p=b.Eye+(end-b.Eye)*hit;
        TraceLight(b.Eye+direction*24-new V(0,0,5),p,0x82FFE2,true);
        if(node)StrikeBase(Side>0,32,false);
        if(victim!=null){Damage(victim,32,false,p,b);if(!victim.Alive)b.Kills++;}
    }
    private void PublishPeer(Player host)
    {
        if(link?.Host!=true||seat is not {} b||peerBody==null||Time-lastSent<.03)return;
        lastSent=Time;
        var source=Snapshot();
        var actors=source.Actors.Where(a=>a.Id!=b.Id).ToList();
        if(!Dead&&!Driving)actors.Add(new(0,host.Eye,b.IsCt,host.WalkPhase,0,false){Heading=host.Yaw,Speed=host.Speed,Kit=Weapon.Id,Suit=suit,Veil=Veil,EdgeKit=edgeKit,Life=Health,Job=Infiltrator?Language.Pick("Призма","Prism"):Language.Pick("Командир","Commander")});
        var kit=Catalog.First(w=>w.Id==b.WeaponId);
        // The guest can see active construction, but has no orders panel and
        // does not receive enemy plans, budgets, or ownership of an order.
        var sites=source.Projects.Where(job=>job.East==b.IsCt||job.Progress>0)
            .Select(job=>job.East==b.IsCt?job:job with{Cash=0,Energy=0,Directed=false}).ToArray();
        var state=source with{Projects=sites,Blueprint=default,Projection=null,Veil=0,VeilWait=0,VeilSeconds=0,EdgeKit=0,Pilot=source.Pilot with{Suit=(int)BotArmor(b),Open=false},Calls=source.Calls with{Run=b.Streak,Tickets=0,Open=false,Single=false,Seated=false,Pads=source.Calls.Pads.Select(x=>x.Driver==0?x with{Driver=-1}:x).ToArray()},Drive=default,Support=source.Support with{Patient=0,Progress=0,Respawn=0},Actors=actors.ToArray(),PlayerEye=b.Eye,PlayerYaw=b.Heading,Weapon=kit,
            Ammo=b.Magazine,Reserve=b.ReserveAmmo,Health=Math.Clamp((int)b.Health,0,100),Armor=0,Kills=b.Kills,
            Scoped=peerAim,Fov=peerAim?65:90,Flash=Time-peerShot<.075,Recoil=Math.Max(0,1-(Time-peerShot)/.13),
            WalkPhase=b.WalkPhase,MoveSpeed=b.Speed,HitMarker=false,DamagePulse=Math.Max(0,(b.HitUntil-Time)/.18),
            Lost=BotSkills[Difficulty].Damage,DamageFrom=null,Score=false,Menu=-1,Field=source.Field with{Open=false,Selected=0,Selection=0,BoxStart=null,Squad=Array.Empty<SquadMember>()},Dead=!b.Alive,
            Hidden=false,Sprint=false,HasOrb=false,DeathCamera=false,SpectatorMode=0,SpectatorName="P2",
            Front=source.Front with{Flight=null,Target=null,Pinned=false,Issue="",Hint="",Hold=0,Paint=0},ArcMode=false,Shift=1,ArcWait=0,ModulesOpen=false,
            Arrivals=source.Arrivals.Select(w=>w with{Local=false}).ToArray(),
            Modules=Module.None,Money=0,Change=0,AllyAvailable=false,RestartProgress=0,Reload=b.ReloadUntil>0?1-(b.ReloadUntil-Time)/2:0,
            Notice=b.Alive?"P2    /    "+Language.Pick("Управление отрядом у ведущего","Host commands the squad"):""};
        link.Submit(new(peerBody.Camera,state));
    }
}
