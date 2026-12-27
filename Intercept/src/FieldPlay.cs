namespace CadDustLab;

[Flags] public enum Module { None=0, Focus=1, Tempo=2, Bounty=4, Medic=8, Recycle=16, Arc=32 }
public enum Sound { Shot, Sidearm, Heavy, Remote, Hit, Down, Hurt, Reload, Buy, Zone, Win, End, Throw, Pulse, Order, Warp, Arc, Shift, Motor, Hover, Turbine, Brake, Drop, Distant, Cannon, Beam, Torch, Fizz, Ice, Furnace, BootA, BootB, GrateA, GrateB, ServoA, ServoB, CrunchA, CrunchB, Land,
    Optic, Acquired, Ignition, Rift, Detonate, Whine, ServoLoad, Lance, Cleaver,
    Lark, Mica, Anvil, Arc16, Ram, Gate, Swift, Swift25, Wren, Vesper, Strut, Ember, Delta, Ilos, Span, SpanHeavy, Kite, Orion, Weld, Cyclone, Comet, Moss, Phase, Blade,
    Flux, VeilRay, Ion, Nimbus, Iris, Fan, Spark, Chord, Lumen, Wisp, Trace, Split, Vector, Lens, Glint, Zenith, Helios, Pulsar, Lattice, Corona, Nova, Flare, Lysis, NullRay, Shard, Coax, Evaporate, ShieldImpact, Reactor, Ricochet, Harbour, Spin, HelpPing, HelpReply, HelpCare, Panel, Locked, Salvo, Triad, AirAlert, Flyby, Passing }
public enum TrailKind { Spark, Scatter, Acid, Fire, Laser, Plasma, Shell, Service, Bullet }
public readonly record struct Trail(V Start,V End,double Time,int Color)
{
    public TrailKind Kind {get;init;}=default;
    public string? Gun {get;init;}=default;
    public bool Secondary {get;init;}=default;
    public double Bearing {get;init;}=default;
    public int Source {get;init;}=default;
    public bool Machine {get;init;}=default;
    public double Life {get;init;}=default;
    public double Size {get;init;}=1;
    public double Duration=>Life>0?Life:Kind==TrailKind.Service?.34:Kind==TrailKind.Laser?.18:Size>4?.285:Size>1?.19:.145;
}
public readonly record struct Dispatch(double Time,int Source,int Victim,bool SourceEast,string Item);
public readonly record struct Orb(V Position,double Age,bool Burst);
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

    private readonly List<Trail> trails=new();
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
        if(WeaponHidden||Time-shiftStart<.5)return;
        arcMode=!arcMode;Scoped=false;shiftStart=Time;nextShot=Math.Max(nextShot,Time+.5);
        Cue(Sound.Shift);
        Show(arcMode?"ДУГА   /   ГРАНАТОМЁТ":"Основной режим",arcMode?"ARC   /   LAUNCHER":"Primary fire");
    }
    public bool Sprinting {get;private set;}
    public bool WeaponHidden {get;private set;}
    public bool SoundOn {get=>Levels.Audible;private set{if(value!=Levels.Audible)SetLevels(Levels.Toggle());}}
    internal void EnableSound(bool on)=>SoundOn=on;
    public bool HasOrb {get;private set;}=true;
    public Orb? Pulse {get;private set;}
    public bool CanAim=>Weapon.Shape!="knife";
    public Module Installed=>Purchased&~disabledMods.GetValueOrDefault(Weapon.Id);
    public double ReloadTime=>Weapon.Reload*(Installed.HasFlag(Module.Tempo)?.74:1)*(Progression?Tech.ReloadScale(home.Mask):1);
    public event Action<Sound>? Played;
    private void Cue(Sound sound){if(SoundOn&&!planning)Played?.Invoke(sound);}
    public static readonly int[] Costs={750,650,450,900,800,1100};
    public static bool Fits(WeaponSpec item,int slot)=>(slot!=6||item.Shape is "rifle" or "smg") && item.Shape!="knife" && (slot!=1 || item.Shape!="sniper");
    private void Upgrade(int slot)
    {
        if(!CheckBuy())return;
        if(slot is >=6 and <=9){finishes[Weapon.Id]=slot-6;Cue(Sound.Order);return;}
        if(slot=='X'-'0')slot=6;
        else if(slot<1||slot>5)return;
        Module mod=(Module)(1<<(slot-1));
        if(!Fits(Weapon,slot)){Show("Несовместимо","Incompatible");return;}
        if((Purchased&mod)!=0)
        {
            disabledMods[Weapon.Id]=disabledMods.GetValueOrDefault(Weapon.Id)^mod;
            if(mod==Module.Arc)arcMode=false;
            Cue(Sound.Order);return;
        }
        if(Progression&&!Attained(ModuleXP(slot-1)))return;
        if(!Spend(Costs[slot-1],"модуль "+mod))return;
        upgrades[Weapon.Id]=Purchased|mod;
        Show("Модуль установлен","Module installed");
    }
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
            magazines[item.Id]=item.Magazine;
            Supply(item);
        }
        arcMode=Sprinting=WeaponHidden=modulesOpen=false;shiftStart=-100;arcReady=0;
        HasOrb=true;Pulse=null;damageSource=null;damageTaken=dealt=0;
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
        player.Place(scene,ally.Eye,ally.Heading);
        lastEye=player.Eye;lastYaw=player.Yaw;lastPitch=player.Pitch;lastCrouched=false;
        Health=Math.Min(100,(int)Math.Ceiling(ally.Health));Armor=Demolition?ally.Vest:0;
        var item=Catalog.First(w=>w.Id==ally.WeaponId);
        if(!Demolition)
        {
            if(stored.Remove(item.Id)){stored.Add(primary);primary=item.Id;}
            else if(!Owns(item.Id))StowOrDrop(item);
        }
        Acquire(item);Equip(item,false);
        magazines[item.Id]=ally.Magazine;reserves[item.Rule.Ammo.Id]=ally.ReserveAmmo;
        if(Ammo==0)Reload();
        DeathScene.Reset();Observer.Reset();damageUntil=0;hitUntil=killUntil=0;
        walkPhase=moveSpeed=0;lastShot=-100;
        foreach(var bot in Bots)if(bot.TargetId==ally.Id)bot.TargetId=0;
        Cue(Sound.Order);
        Show($"Вы управляете бойцом {ally.Id:00}",$"Controlling operator {ally.Id:00}");
    }
    private void Record(int source,int victim,bool east,string item)
    {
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
        ambienceAt=Time+(port?2.36:1.55);
        Cue(Demolition?Sound.Furnace:port?Sound.Harbour:Sound.Ice);
    }
    private void VehicleTrail(Base b,V origin,V end,int color)
    {
        bool heavy=b.Unit==2||b.Unit==4&&b.Module!=1||b.Module==2;
        if(heavy)
        {
            if(trails.Count>=32)trails.RemoveAt(0);
            trails.Add(new(origin,end,Time,color){Size=8,Kind=TrailKind.Shell,Life=.135,Machine=Machine(b)});
        }
        else RapidTrace(origin,end,Machine(b));
        bool personal=b==home&&Driving;
        VehicleVoice(heavy?Machine(b)?Sound.Reactor:Sound.Cannon:
            Machine(b)?Sound.Lattice:Sound.Coax,origin,personal,heavy);
        if(!heavy&&!personal)FlyBy(origin,end);
    }
    private void RapidTrace(V origin,V end,bool machine)
    {
        if(trails.Count>=32)trails.RemoveAt(0);
        trails.Add(new(origin,end,Time,machine?0x52EDE3:0xFFBB55)
            {Kind=TrailKind.Bullet,Life=machine?.105:.084,Machine=machine});
    }
    private void TraceLight(V origin,V end,int color,bool remote=false,string? style=null)
    {
        if(trails.Count>=32)trails.RemoveAt(0);
        var kind=style switch{"shotgun"=>TrailKind.Scatter,"pulse"=>TrailKind.Plasma,"vapor"=>TrailKind.Laser,
            "service"=>TrailKind.Service,_=>TrailKind.Spark};
        trails.Add(new(origin,end,Time,color){Kind=kind,Size=kind switch{TrailKind.Plasma=>4,_=>1}});
        if(remote)RemoteAudio(origin,end,false);
    }
    private void ThrowOrb(Player player)
    {
        if(!CanFight||!HasOrb||Dead||MenuOpen||Pulse.HasValue)return;
        HasOrb=false;Scoped=false;
        Launch(player.Camera,false);
    }
    private void Launch(CameraPose c,bool arc)
    {
        orbAt=Time;
        orbOrigin=c.Eye-new V(0,0,9);
        var aim=new V(Math.Sin(c.Yaw)*Math.Cos(c.Pitch),Math.Cos(c.Yaw)*Math.Cos(c.Pitch),Math.Sin(c.Pitch));
        orbEnd=orbOrigin+aim*(arc?720:420)-new V(0,0,23);
        Pulse=new(orbOrigin,0,false);Cue(arc?Sound.Arc:Sound.Throw);
    }
    private void UpdateOrb()
    {
        if(Pulse is not {} orb)return;
        double age=Time-orbAt;
        if(orb.Burst){Pulse=age>.46?null:orb with {Age=age};return;}
        double u=Math.Min(1,age/.72);
        var target=orbOrigin+(orbEnd-orbOrigin)*u+new V(0,0,248*u*(1-u));
        double t=FireTrace(orb.Position,target);
        if(t>=.999 && u<1){Pulse=new(target,age,false);return;}
        var p=orb.Position+(target-orb.Position)*Math.Max(0,t-.05);
        Pulse=new(p,0,true);orbAt=Time;ShellBurst(p,Side);
        if(!Demolition)
            foreach(var s in sectors)
                if(s.Hull>0&&s.Owner!=Side&&(s.Center-p).Length<155&&FireTrace(p,s.Center)>.999)BreakTower(s.Id,240);
        if(!Demolition&&Side<0)
            for(int j=0;j<posts.Count;j++)
                if(posts[j].Hull>0&&(posts[j].Position-p).Length<155&&FireTrace(p,posts[j].Position)>.999)HitPost(j,200);
        if(!Demolition&&shelterMask!=0)
        {
            int visited=0;
            foreach(var wall in scene.Shelters)
            {
                if((visited&(1<<wall.Slot))!=0||!Sector.IsGrid(wall.Slot)&&wall.Side==Side)continue;
                var center=(wall.Low+wall.High)*.5;
                if((p-center).Length>155||FireTrace(p,center)+.001<wall.Fraction(p,center,out _))continue;
                visited|=1<<wall.Slot;DamageFacility(wall.Slot,Side,250);
            }
        }
        for(int j=0;j<postsInPlay.Count;j++)
        {
            var post=postsInPlay[j];
            if(post.East!=(Side>0)||post.Driver>=0)continue;
            if((post.Eye-p).Length<155&&FireTrace(p,post.Eye)>.999)HitStation(j,150,true);
        }
        var baseCenter=Strongholds.Beacon(Side>0);
        if(!Demolition&&(baseCenter-p).Length<175&&FireTrace(p,baseCenter)>.999)StrikeBase(Side>0,370,true);
        if(!Demolition&&Side>0&&factory is {} plant&&(plant-p).Length<165&&FireTrace(p,plant)>.999)HitFactory(175);
        foreach(var v in rival.Vehicles)if(v.Unit!=0&&v.AirUntil<=Time&&(UnitCenter(v)-p).Length<155&&FireTrace(p,UnitCenter(v),target:v)>.999)HitUnit(v,140,true);
        foreach(var b in Bots)
        {
            if(!b.Alive||!b.Enemy)continue;
            var center=b.Eye-new V(0,0,24);
            double distance=(p-center).Length;
            if(distance<155 && FireTrace(p,center)>.999)
                Damage(b,120-distance*.64,true,center,item:"PULSE",source:p,impact:DamageType.Siege);
        }
    }
}
