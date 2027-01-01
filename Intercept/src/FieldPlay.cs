namespace CadDustLab;

[Flags] public enum Module
{
    None=0, Focus=1, Tempo=2, Bounty=4, Medic=8, Recycle=16, Arc=32,
    Scope2=64, Scope3=128, Scope4=256, Brake=512, Precision=1024, SupportGrip=2048, Extended=4096, Drum=8192, VerticalGrip=16384
}
public enum Sound { Shot, Sidearm, Heavy, Remote, Hit, Down, Hurt, Reload, Buy, Zone, Win, End, Throw, Pulse, Order, Warp, Arc, Shift, Motor, Hover, Turbine, Brake, Drop, Distant, Cannon, Beam, Torch, Fizz, Ice, Furnace, BootA, BootB, GrateA, GrateB, ServoA, ServoB, CrunchA, CrunchB, Land,
    Optic, Acquired, Ignition, Rift, Detonate, Whine, ServoLoad, Lance, Cleaver,
    Lark, Mica, Anvil, Arc16, Ram, Gate, Swift, Swift25, Wren, Vesper, Strut, Ember, Delta, Ilos, Span, SpanHeavy, Kite, Orion, Weld, Cyclone, Comet, Moss, Phase, Blade,
    Flux, VeilRay, Ion, Nimbus, Iris, Fan, Spark, Chord, Lumen, Wisp, Trace, Split, Vector, Lens, Glint, Zenith, Helios, Pulsar, Lattice, Corona, Nova, Flare, Lysis, NullRay, Shard, Coax, Evaporate, ShieldImpact, Reactor, Ricochet, Harbour, Spin, HelpPing, HelpReply, HelpCare, Panel, Locked, Salvo, Triad, AirAlert, Flyby, Passing, Chips, Kinetic, Ground, Ready, Chamber, FluxReady, Breech, Seal, Lob, IonLob, Snap, PulseHit, AcidHit, Sentry, Rotary, Slew, Seat, Fold, Descent, Retro, Pallet, Plant, Footing,
    TreadA, TreadB, DriftA, DriftB, StrideA, StrideB, LoadStep, ServoStep, Cloak, Reveal, Scrape, EdgeHit, Approach, Collapse, OnlineWest, OnlineEast, WeldArc, Rivet, ShellImpact, PowerFist }
public enum TrailKind { Spark, Scatter, Acid, Fire, Laser, Plasma, Shell, Service, Bullet }
public readonly record struct Trail(V Start,V End,double Time,int Color)
{
    public TrailKind Kind {get;init;}=default;
    public string? Gun {get;init;}=default;
    public bool Secondary {get;init;}=default;
    public bool Miss {get;init;}=default;
    public bool MountedGun {get;init;}=default;
    public bool Aerial {get;init;}=default;
    public bool Human {get;init;}=default;
    public int PortSlot {get;init;}=default;
    public double Bearing {get;init;}=default;
    public int Source {get;init;}=default;
    public bool Machine {get;init;}=default;
    public double Life {get;init;}=default;
    public double Size {get;init;}=1;
    public double Duration=>Life>0?Life:Kind==TrailKind.Service?.34:Kind==TrailKind.Laser?.18:Size>4?.285:Size>1?.19:.145;
}
public readonly record struct Dispatch(double Time,int Source,int Victim,bool SourceEast,string Item);
public readonly record struct Orb(V Position,double Age,bool Burst)
{
    public V Tail {get;init;}=default;
    public V Axis {get;init;}=default;
    public bool Launched {get;init;}=false;
    public bool Ionic {get;init;}=false;
}
public sealed partial record CombatSnapshot
{
    public string Network {get;init;}="";
    public int Fps {get;init;}
    public Trail[] Trails {get;init;}=Array.Empty<Trail>();
    public Dispatch[] Events {get;init;}=Array.Empty<Dispatch>();
    public Orb? Pulse {get;init;}
    public V? DamageFrom {get;init;}
    public int Lost {get;init;}
    public int Dealt {get;init;}
    public bool Elimination {get;init;}
    public int Change {get;init;}
    public bool Hidden {get;init;}
    public bool Sprint {get;init;}
    public bool HasOrb {get;init;}
    public bool ModulesOpen {get;init;}
    public Module Modules {get;init;}
    public Module Paid {get;init;}
    public bool ArcMode {get;init;}
    public double Shift {get;init;}
    public double ArcWait {get;init;}
    public bool SoundOn {get;init;}
    public bool AllyAvailable {get;init;}
    public Orders Field {get;init;}=Orders.Empty;
}

public sealed partial class Combat
{
    private readonly Dictionary<string,Module> upgrades=new();
    private readonly Dictionary<string,Module> disabledMods=new();
    private readonly Dictionary<string,int> finishes=new();
    private int paint=>finishes.GetValueOrDefault(Weapon.Id);
    public Module Purchased=>upgrades.GetValueOrDefault(Weapon.Id);

    // Keep the 32-entry snapshot budget shared with the peer protocol.
    // A volley of bot buckshot cannot erase the pilot's last shot before
    // the next rendered frame. Preserve owner and guest shots equally.
    private readonly List<Trail> trails=new(32);
    private void KeepTrail(Trail shot)
    {
        if(trails.Count>=32)
        {
            int remove=trails.FindIndex(static t=>!t.Human&&t.Secondary);
            if(remove<0)remove=trails.FindIndex(static t=>!t.Human);
            if(remove<0)
            {
                if(!shot.Human)return;
                remove=0;
            }
            trails.RemoveAt(remove);
        }
        trails.Add(shot);
    }
    private readonly List<Dispatch> events=new();
    private double changeUntil,killUntil,orbAt;
    private V? damageSource;
    private V orbOrigin,orbEnd;
    private int damageTaken,dealt,change;
    private bool modulesOpen,arcMode;
    private double shiftStart=-100,arcReady;
    private void ChangeMode()
    {
        if((Installed&Module.Arc)==0){Show("Модуль Дуга   B / E / X","Arc module   B / E / X");return;}
        if(WeaponHidden||Time-shiftStart<.5||reloadEnds>Time)return;
        arcMode=!arcMode;Scoped=false;shiftStart=Time;nextShot=Math.Max(nextShot,Time+.5);
        Cue(Sound.Snap);
        Show(arcMode?"ДУГА   /   ГРАНАТОМЁТ":"Основной режим",arcMode?"ARC   /   LAUNCHER":"Primary fire");
    }
    public bool Sprinting {get;private set;}
    public bool WeaponHidden {get;private set;}
    public bool SoundOn {get=>Levels.Audible;private set{if(value!=Levels.Audible)SetLevels(Levels.Toggle());}}
    internal void EnableSound(bool on)=>SoundOn=on;
    public Orb? Pulse {get;private set;}
    public bool CanAim=>Weapon.Shape!="knife"&&!arcMode;
    private Module Fitted(string id)=>upgrades.GetValueOrDefault(id)&~disabledMods.GetValueOrDefault(id);
    public Module Installed=>Fitted(Weapon.Id);
    public int MagazineCapacity=>CapacityFor(Weapon);
    private int CapacityFor(WeaponSpec gun)=>Mounts.Capacity(gun,Fitted(gun.Id));

    // A replacement is not a reload. Only the excess from a smaller housing
    // returns to the shared cartridge pool. Refills use the original supply budget.
    private void Repack(WeaponSpec gun,int loaded)
    {
        int kept=Math.Min(loaded,CapacityFor(gun));
        magazines[gun.Id]=kept;
        if(kept==loaded)return;
        var pool=gun.Rule.Ammo;
        reserves[pool.Id]=Math.Min(pool.Limit,ReserveFor(gun)+loaded-kept);
    }
    public double ReloadTime=>Weapon.Reload*Mounts.Reload(Installed)*(Progression?Tech.ReloadScale(home.Mask)/RoleRate(CareerRole.Assault):1);
    public event Action<Sound>? Played;
    private void Cue(Sound sound){if(SoundOn&&!planning)Played?.Invoke(sound);}
    public static readonly int[] Costs={750,650,450,900,800,1100};
    public static bool Fits(WeaponSpec item,int slot)=>slot is >=1 and <=6&&
        Mounts.Allows(item,(Module)(1<<(slot-1)));
    private void Award(int amount,string reason="объект")
    {
        if(Progression)return;
        int added=amount;
        Credit(null,added,reason);change=added;changeUntil=Time+3.6;
    }
    private void ResetEquipment(bool manual)
    {
        if(manual||RoundNumber==0){upgrades.Clear();disabledMods.Clear();changeUntil=0;}
        foreach(var item in Catalog)
        {
            if(!Owns(item.Id)||item.Shape=="knife")continue;
            magazines[item.Id]=CapacityFor(item);
            Supply(item);
        }
        arcMode=Sprinting=WeaponHidden=modulesOpen=false;shiftStart=-100;arcReady=0;
        ResetThrows(manual);Pulse=null;damageSource=null;damageTaken=dealt=0;
        killUntil=0;ResetSoundstage();events.Clear();trails.Clear();
        ResetOrders(manual);
    }
    private void TakeOver(Player player)
    {
        if(!CanFight||!Dead||landingPlayer)return;
        var ally=Bots.FirstOrDefault(b=>b.Id==Observer.TargetId&&!b.Enemy&&b.Alive&&b!=seat)
            ?? Bots.FirstOrDefault(b=>!b.Enemy&&b.Alive&&b!=seat);
        if(ally==null)return;
        if(!Demolition)
        {
            // The player now occupies this bot slot. The vacated slot rejoins the next wave.
            StopWork(ally,"управление перешло игроку");
            ally.DeadAt=Time;ally.WaveDelay=Wave(Side);ally.Loss=LossKind.Transferred;ally.DroppedPackage=0;
        }
        awaitDeployment=landingPlayer=deployRequested=false;
        if(Demolition&&ally.Id==carrier)carrier=0;
        ally.Taken=true;
        grenadeCount=ally.Charges;selectedGrenade=ally.Loaded;ally.Charges=0;
        player.Place(scene,ally.Eye,ally.Heading);
        lastEye=player.Eye;lastYaw=player.Yaw;lastPitch=player.Pitch;lastCrouched=false;
        Health=Math.Min(LifeLimit,(int)Math.Ceiling(ally.Health));Armor=Demolition?ally.Vest:0;
        var item=Catalog.First(w=>w.Id==ally.WeaponId);
        if(!Demolition)
        {
            if(stored.Remove(item.Id)){stored.Add(primary);primary=item.Id;}
            else if(!Owns(item.Id))StowOrDrop(item);
        }
        Acquire(item);Equip(item,false);
        reserves[item.Rule.Ammo.Id]=ally.ReserveAmmo;Repack(item,ally.Magazine);
        if(Ammo==0)Reload();
        DeathScene.Reset();Observer.Reset();damageUntil=0;hitUntil=killUntil=0;
        walkPhase=moveSpeed=0;lastShot=-100;
        foreach(var bot in Bots)if(bot.TargetId==ally.Id)bot.TargetId=0;
        Cue(Sound.Order);
        Show($"Вы управляете бойцом {ally.Id:00}",$"Controlling operator {ally.Id:00}");
    }
    private void Record(int source,int victim,bool east,string item)
    {
        if(victim==0)FocusAttacker(source,item);
        if(events.Count>=4)events.RemoveAt(0);
        events.Add(new(Time,source,victim,east,item));
        if(reviewHost!=null)JournalEvent($"#{source} → #{victim}  ·  {item}");
        if(Progression)return; // A kill must not finance replacement troops.
        if(east==(PlayerTeam==Team.CT))TeamCredits=Math.Min(5000,TeamCredits+180);
        else enemyCredits=Math.Min(5000,enemyCredits+180);
    }
    private double ambienceAt;
    private void RemoteAudio(V origin,V end,bool large)
    {
        WorldSound(large?Sound.Cannon:(lastEye-origin).Length>1050?Sound.Distant:Sound.Remote,origin,large);
        if(!large)FlyBy(origin,end);
    }
    private void Ambient()
    {
        if(!SoundOn||Time<ambienceAt)return;
        bool port=!Demolition&&!scene.Arena.Snow;
        ambienceAt=Time+.28;
        Cue(Demolition?Sound.Furnace:port?Sound.Harbour:Sound.Ice);
    }
    private void VehicleTrail(Base b,V origin,V end,int color,bool contact=true)
    {
        bool heavy=b.Unit==2||b.Unit==4&&b.Module!=1||b.Module==2;
        bool personal=b==home&&Driving;
        if(b.Unit==3)AirTrace(origin,end,Machine(b),contact,personal,b.Module switch
        {1=>TrailKind.Scatter,2=>TrailKind.Plasma,_=>TrailKind.Bullet});
        else if(heavy)
        {

            KeepTrail(new(origin,end,Time,color){Size=8,Kind=TrailKind.Shell,Life=.135,Machine=Machine(b),Human=personal});
        }
        else RapidTrace(origin,end,Machine(b),contact,personal);
        VehicleVoice(heavy?Machine(b)?Sound.Reactor:Sound.Cannon:
            Machine(b)?Sound.Lattice:Sound.Coax,origin,personal,heavy);
        if(!heavy&&!personal)FlyBy(origin,end);
    }
    private void AirTrace(V origin,V end,bool east,bool contact,bool personal,TrailKind kind)
    {
        // Bright rims separate ion tracers from snow, hot rounds from the port sky.
        int color=kind switch{TrailKind.Plasma=>east?0xB287FF:0xFF6531,TrailKind.Laser=>0x5DDBFF,
            TrailKind.Scatter=>east?0x1DFAAB:0xFF9E23,_=>east?0x03E9FF:0xFFBC30};
        KeepTrail(new(origin,end,Time,color){Aerial=true,Miss=!contact,Human=personal,Kind=kind,Machine=east,
            Life=kind switch{TrailKind.Laser=>.155,TrailKind.Plasma=>.30,TrailKind.Scatter=>.206,_=>.254}});
    }
    private void RapidTrace(V origin,V end,bool machine,bool contact=true,bool personal=false)
    {

        KeepTrail(new(origin,end,Time,machine?0x52EDE3:0xFFBB55)
            {Kind=TrailKind.Bullet,Miss=!contact,Human=personal,Life=machine?.105:.084,Machine=machine});
    }
    private void TraceLight(V origin,V end,int color,bool remote=false,string? style=null)
    {

        var kind=style switch{"shotgun"=>TrailKind.Scatter,"pulse"=>TrailKind.Plasma,"vapor"=>TrailKind.Laser,
            "service"=>TrailKind.Service,_=>TrailKind.Spark};
        KeepTrail(new(origin,end,Time,color){Kind=kind,Size=kind switch{TrailKind.Plasma=>4,_=>1}});
        if(remote)RemoteAudio(origin,end,false);
    }
}
