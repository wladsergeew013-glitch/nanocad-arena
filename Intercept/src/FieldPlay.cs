namespace CadDustLab;

[Flags] public enum Module { None=0, Focus=1, Tempo=2, Bounty=4 }
public enum Sound { Shot, Sidearm, Heavy, Remote, Hit, Down, Hurt, Reload, Buy, Zone, Win, End, Throw, Pulse, Order }
public readonly record struct Trail(V Start,V End,double Time,int Color);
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
    public bool SoundOn {get;init;}
    public bool AllyAvailable {get;init;}
    public double BuyTime {get;init;}
    public Orders Field {get;init;}=Orders.Empty;
}

public sealed partial class Combat
{
    private readonly Dictionary<string,Module> upgrades=new();
    private readonly List<Trail> trails=new();
    private readonly List<Dispatch> events=new();
    private double changeUntil,killUntil,remoteUntil,orbAt;
    private V? damageSource;
    private V orbOrigin,orbEnd;
    private int damageTaken,dealt,change;
    private bool modulesOpen;
    public bool Sprinting {get;private set;}
    public bool WeaponHidden {get;private set;}
    public bool SoundOn {get;private set;}=true;
    public bool HasOrb {get;private set;}=true;
    public Orb? Pulse {get;private set;}
    public bool CanAim=>Weapon.Shape!="knife";
    public Module Installed=>upgrades.GetValueOrDefault(Weapon.Id);
    public double ReloadTime=>Weapon.Reload*(Installed.HasFlag(Module.Tempo)?.74:1);
    public event Action<Sound>? Played;
    private void Cue(Sound sound){if(SoundOn)Played?.Invoke(sound);}
    public static readonly int[] Costs={750,650,450};
    public static bool Fits(WeaponSpec item,int slot)=>item.Shape!="knife" && (slot!=1 || item.Shape!="sniper");
    private void Upgrade(int slot)
    {
        if(slot<1||slot>3||!CheckBuy())return;
        Module mod=(Module)(1<<(slot-1));
        if(!Fits(Weapon,slot)){Show("Несовместимо","Incompatible");return;}
        if((Installed&mod)!=0){Show("Уже установлено","Already installed");return;}
        if(!Spend(Costs[slot-1]))return;
        upgrades[Weapon.Id]=Installed|mod;
        Show("Модуль установлен","Module installed");
    }
    private void Award(int amount)
    {
        int added=Math.Min(MaxMoney-Money,amount);
        Money+=added;change=added;changeUntil=Time+3.6;
    }
    private void ResetEquipment(bool manual)
    {
        if(manual||RoundNumber==0){upgrades.Clear();changeUntil=0;}
        foreach(var item in Catalog)
        {
            if(!Owns(item.Id)||item.Shape=="knife")continue;
            magazines[item.Id]=item.Magazine;
            var pool=item.Rule.Ammo;
            reserves[pool.Id]=Math.Max(reserves[pool.Id],Math.Min(pool.Limit,item.Magazine*2));
        }
        Sprinting=WeaponHidden=modulesOpen=false;
        HasOrb=true;Pulse=null;damageSource=null;damageTaken=dealt=0;
        killUntil=remoteUntil=0;events.Clear();trails.Clear();
        ResetOrders(manual);
    }
    private void TakeOver(Player player)
    {
        if(!CanFight||!Dead)return;
        var ally=Bots.FirstOrDefault(b=>b.Id==Observer.TargetId&&!b.Enemy&&b.Alive&&b!=seat)
            ?? Bots.FirstOrDefault(b=>!b.Enemy&&b.Alive&&b!=seat);
        if(ally==null)return;
        ally.Taken=true;
        player.Place(scene,ally.Eye,ally.Heading);
        lastEye=player.Eye;lastYaw=player.Yaw;lastCrouched=false;
        Health=Math.Min(100,(int)Math.Ceiling(ally.Health));Armor=0;
        var item=Catalog.First(w=>w.Id==ally.WeaponId);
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
        if(east==(PlayerTeam==Team.CT))TeamCredits=Math.Min(5000,TeamCredits+180);
        else enemyCredits=Math.Min(5000,enemyCredits+180);
    }
    private void TraceLight(V origin,V end,int color,bool remote=false)
    {
        if(trails.Count>=24)trails.RemoveAt(0);
        trails.Add(new(origin,end,Time,color));
        if(remote&&Time>=remoteUntil&&(lastEye-origin).Length<1050)
        {remoteUntil=Time+.093;Cue(Sound.Remote);}
    }
    private void ThrowOrb(Player player)
    {
        if(!CanFight||!HasOrb||Dead||MenuOpen||Pulse.HasValue)return;
        HasOrb=false;Scoped=false;orbAt=Time;
        var c=player.Camera;
        orbOrigin=c.Eye-new V(0,0,9);
        var aim=new V(Math.Sin(c.Yaw)*Math.Cos(c.Pitch),Math.Cos(c.Yaw)*Math.Cos(c.Pitch),Math.Sin(c.Pitch));
        orbEnd=orbOrigin+aim*420-new V(0,0,23);
        Pulse=new(orbOrigin,0,false);Cue(Sound.Throw);
    }
    private void UpdateOrb()
    {
        if(Pulse is not {} orb)return;
        double age=Time-orbAt;
        if(orb.Burst){Pulse=age>.46?null:orb with {Age=age};return;}
        double u=Math.Min(1,age/.72);
        var target=orbOrigin+(orbEnd-orbOrigin)*u+new V(0,0,248*u*(1-u));
        double t=scene.Trace(orb.Position,target);
        if(t>=.999 && u<1){Pulse=new(target,age,false);return;}
        var p=orb.Position+(target-orb.Position)*Math.Max(0,t-.05);
        Pulse=new(p,0,true);orbAt=Time;Cue(Sound.Pulse);
        if(tower>0&&owner!=Side&&(TowerCenter-p).Length<155&&scene.Trace(p,TowerCenter)>.999)DamageTower(240,true);
        if(rival.Unit!=0&&(UnitCenter(rival)-p).Length<155&&scene.Trace(p,UnitCenter(rival))>.999)HitUnit(rival,140,true);
        foreach(var b in Bots)
        {
            if(!b.Alive||!b.Enemy)continue;
            var center=b.Eye-new V(0,0,24);
            double distance=(p-center).Length;
            if(distance<155 && scene.Trace(p,center)>.999)
                Damage(b,120-distance*.64,true,center,item:"PULSE");
        }
    }
}
