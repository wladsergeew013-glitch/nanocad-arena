namespace CadDustLab;

public sealed record WeaponSpec(string Id,string Name,int Category,int MenuSlot,int Magazine,double Damage,double Interval,double Reload,string Shape,int Color,int Pellets=1,double Range=4096)
{
    public WeaponRule? CustomRule {get;init;}
    public WeaponRule Rule => CustomRule ?? WeaponRules.All[Id];
    public int Price=>Rule.Price;
}
public readonly record struct GameInput(double Forward=0,double Strafe=0,bool Walk=false,double Dx=0,double Dy=0,bool Fire=false,bool Aim=false,int[]? Actions=null,bool Jump=false,bool Duck=false,bool Score=false)
{
    public double PointerScale {get;init;}=1;
    public bool UseHeld {get;init;}=false;
    public bool WeaponHeld {get;init;}=false;
    public bool ToolHeld {get;init;}=false;
    public bool SpaceHeld {get;init;}=false;
    // Aim stays edge-triggered for infantry, menus and the command map.
    public bool RightHeld {get;init;}=false;
    public bool Middle {get;init;}=false;
}
public sealed record ActorView(int Id,V Eye,bool IsCt,double WalkPhase,double Fall,bool Hit)
{
    internal ArmyPaint.Rack? PreviewPaint {get;init;}public double Heading {get;init;}public double Speed {get;init;}public bool Fragment {get;init;}
 public string Kit {get;init;}="ak47";
 public bool Thrust {get;init;}
 public int PodMask {get;init;}
 public LobPose Throw {get;init;}
 public EndEffect End {get;init;}
 [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
 public BreakPose? Knock {get;init;}
 public double FallAge {get;init;}
 public int Variant {get;init;}
 public double Veil {get;init;}
 public int EdgeKit {get;init;}
 public double EdgeMotion {get;init;}
 public bool LeftEdge {get;init;}
 public double EdgeTime {get;init;}
 public bool Working {get;init;}
 public bool Engineer {get;init;}
 public double WorkPhase {get;init;}
 public int ProjectPercent {get;init;}=-1;
 public AidView Aid {get;init;}
 public bool Medic {get;init;}
 public Specialty Class {get;init;}
 public V? CareGoal {get;init;}
 public double CareProgress {get;init;}
 public V? RepairPoint {get;init;}
 internal V? DressingPoint {get;init;}
 public int Life {get;init;}
 public int LifeLimit {get;init;}=100;
 public string Job {get;init;}="";
 public int Suit {get;init;}
 public int Paint {get;init;}
 public Module Attachments {get;init;}
 public bool Launcher {get;init;}
 public double HandTransfer {get;init;}=1;
 public WeaponMotion GunMotion {get;init;}
 public double Carry {get;init;}
 public ArmState Arm {get;init;}
 internal WeaponSpec Model=>WeaponMesh.Resolve(Kit);
}
public sealed record Impact(V Position,double Time,bool Blood)
{public V Normal {get;init;}public bool Spark {get;init;}public bool Pulse {get;init;}}
public sealed partial record ScoreRow(string Name,bool IsCt,int Kills,int Deaths,bool Dead,string Kit="",int Credits=0,string Job="",bool Working=false,int ProjectPercent=-1);
public sealed partial record CombatSnapshot(double Time,ActorView[] Actors,Impact[] Effects,WeaponSpec Weapon,int Ammo,double Reload,double Recoil,bool Flash,bool HitMarker,int Health,int Armor,int Kills,int Menu,bool Dead,bool Scoped,string Notice,string[] Feed)
{
 public TerminalState Terminal {get;init;}
 public V PlayerEye {get;init;}
 public double PlayerYaw {get;init;}
 public double DamagePulse {get;init;}
 public UiLanguage Language {get;init;}public bool TeamColorOutlines {get;init;}
 public int BotCount {get;init;}=9;public int PendingBotCount {get;init;}=9;public int MaxBots {get;init;}=19;public int InterfaceSize {get;init;}=4;
 public bool LeftHanded {get;init;}
 public int MouseSensitivity {get;init;}=Combat.DefaultSensitivity;public string SensitivityEntry {get;init;}="";public bool SensitivityError {get;init;}public bool LanguageFromSettings {get;init;}
 public int Money {get;init;}public int Reserve {get;init;}public bool Score {get;init;}public ScoreRow[] Scores {get;init;}=Array.Empty<ScoreRow>();public string[] Owned {get;init;}=Array.Empty<string>();public double WalkPhase {get;init;}public double MoveSpeed {get;init;}
 public DropView[] Drops {get;init;}=Array.Empty<DropView>();public int Difficulty {get;init;}public int ZoomLevel {get;init;}public double Fov {get;init;}=90;
 public bool Rounds {get;init;}public bool Paused {get;init;}public bool AutoPaused {get;init;}public int Round {get;init;}public double Remaining {get;init;}public double Freeze {get;init;}public string RoundResult {get;init;}="";public int TWins {get;init;}public int CtWins {get;init;}public bool MatchComplete {get;init;}
 public int SpectatorMode {get;init;}public string SpectatorName {get;init;}="";public double RestartProgress {get;init;}
 public bool DeathCamera {get;init;}public double DeathRemaining {get;init;}public Team PlayerTeam {get;init;}public double Spread {get;init;}}

// Simulation owns mutable state on the UI thread; rendering receives value snapshots only.
public sealed partial class Combat
{
    public static readonly WeaponSpec[] Catalog={
        // Keep internal keys for the inherited handling and ammo rules. The two sides
        // have a distinct fictional arsenal for compact rounds.
        new("glock","LARK P20",1,1,20,27,.19,2.05,"pistol",0x627E8C),
        new("usp","MICA P12",1,2,12,33,.21,2.35,"pistol",0x547984),
        new("deagle","ANVIL H7",1,3,7,48,.37,2.18,"pistol",0xA1B0AD),
        new("arc","ARC 16",1,4,16,30,.155,1.8,"pistol",0xDC7454){CustomRule=new(740,250,new("Arc",35,16,80))},
        new("m3","RAM S8",2,1,8,14,.78,2.48,"shotgun",0x8B7869,7,1250),
        new("xm1014","GATE S7",2,2,7,12,.36,2.55,"shotgun",0x77969A,6,1250),
        new("mp5","SWIFT K30",3,1,30,25,.087,2.35,"smg",0x517F91),
        new("ump45","SWIFT K25",3,2,25,30,.108,2.85,"smg",0x63858D),
        new("tmp","WREN K24",3,3,24,22,.079,2.08,"smg",0x6F8792),
        new("vesper","VESPER 42",3,4,42,19,.063,2.65,"smg",0x45BCA7){CustomRule=new(1900,247,new("Vesper",55,42,126))},
        new("galil","STRUT R35",4,1,35,29,.095,2.56,"rifle",0x7F9386),
        new("ak47","EMBER 30",4,2,30,34,.105,2.65,"rifle",0xB08361),
        new("m4a1","DELTA 30",4,3,30,31,.096,2.8,"rifle",0x597D91),
        new("aug","ILOS R30",4,4,30,30,.097,3.05,"rifle",0x799F93),
        new("scout","SPAN L10",4,5,10,64,.72,2.2,"sniper",0x769082),
        new("awp","SPAN H8",4,6,8,102,1.28,2.8,"sniper",0x839D94),
        new("kite","KITE 24",4,7,24,39,.152,2.05,"rifle",0xF59C41){CustomRule=new(2650,234,new("Kite",60,24,96))},
        new("orion","ORION 6",4,8,6,92,.88,2.48,"sniper",0x8791E6){CustomRule=new(3200,222,new("Orion",80,6,30),190)},
        new("m249","WELD M60",5,1,60,28,.085,4.0,"machinegun",0x778979),
        new("cyclone","CYCLONE 120",5,3,120,22,.048,4.4,"rotor",0xFF774A){CustomRule=new(4100,182,new("Cyclone",190,60,240))},
        new("comet","COMET X3",5,2,3,68,.84,3.2,"pulse",0xAB80FF){CustomRule=new(3100,210,new("Plasma",180,3,12))},
        new("aurora","AURORA",5,4,50,14,.08,2.4,"flare",0xFF7536,1,432){CustomRule=new(2350,221,new("Solar",80,25,150))},
        new("moss","MOSS IX",5,5,14,47,.34,2.3,"acid",0xABEF34,1,710){CustomRule=new(2780,215,new("Moss",90,14,56))},
        new("phase","PHASE",5,6,6,114,1.05,2.75,"vapor",0x59D6FF){CustomRule=new(3950,209,new("Phase",120,6,24))},
        new("salvo","SALVO M3",5,7,3,118,1.26,4.2,"rocket",0xEEAF44,1,2088){CustomRule=new(5200,176,new("Pod",600,3,6))},
        new("knife","UTILITY BLADE",0,0,1,39,.46,0,"knife",0xA4B4B5,1,76)
    };
    internal static readonly Dictionary<string,WeaponSpec> Kits=Catalog.ToDictionary(w=>w.Id);
    private static readonly string[] SquadKits={"kite","vesper","orion","m249","m3","arc","cyclone","comet"};
    private static void Restock(Bot bot)
    {
        var kit=Kits[bot.WeaponId];
        bot.Magazine=kit.Magazine;
        bot.ReserveAmmo=Math.Min(kit.Magazine*3,kit.Rule.Ammo.Limit);
        bot.ReloadUntil=0;
    }
    public sealed class Bot
    {
        public int Id;internal int DroppedPackage,Streak;
        internal double DisruptedUntil;
        internal RewardStock Stock;
        internal int Rewards=>Stock.Mask;
        internal double ScavengeAt,SupplyAfter,RequestAfter,NextStrikeAt,NextCallAt;
        public int Lane,Role;
        internal Troop Commission;
        internal double RequisitionAt;
        internal V MarchMark;
        internal double MarchTime,LastStride;
        internal Refuge RefugeKind;
        internal bool FallingBack=>RefugeKind!=Refuge.None;
        internal int MedicalSite=-1;
        internal double RetryFieldAt,CareDeadline;
        internal bool Resting;
        internal double JoinedUntil;
        internal int SquadSlot=-1,Escort=-1;
        internal bool ScoutFrame;
        public int Covering=-1,ApproachSite=-1;
        public double ApproachAt;
        internal V CoverFocus;
        public int Wallet,Rank,Template;
        internal int Vest;
        public bool RunningBlade;
        internal int Post,AssignedSite;
        internal Assignment Duty;
        internal double LastOrder,WaitedAtSite;
        internal bool Crossed;
        public double WaveDelay=10;
        internal LossKind Loss;
        internal int Helping=-1;
        internal double Treating,NextCare,BlockedCare,DressUntil,BandageAt,NextRepair;
        internal bool Dressing;
        public bool Pilot,CrewKit;
        internal ActorView? Remains;
        public EndEffect End;
        internal BreakPose? Knock;
        public V? Priority;
        internal readonly List<OrderStop> Tasks=new(5);
        internal int Watch=-1;
        internal double StableSince=-1;
        public bool Defend;
        internal double SlashAt=-100;
        internal bool LeftEdge;
        internal int SlashTarget;
        internal double VeilEnd,VeilReady;internal Work? Project;internal double WorkTime,WorkAfter,WorkLimit;
        internal int Stage,Claim=-1;
        internal int TargetSerial;
        internal V Goal;
        internal double FiredAt=-100;
        internal Counter Drawn;
        internal int Tubes;
        internal int Charges,MineStock;
        internal Payload Loaded;
        internal double TossAt,TossThink,ChargedAt,ThreatAt,RetreatUntil,CheckMine,ReleasedAt=-100;
        internal int ThreatId;
        internal V EscapeGoal,TossAim;
        internal bool Preparing;
        internal bool HasTube;
        internal bool HasArc;
        internal double NextArc;
        internal double DecideAt;public bool Enemy,IsCt;public V Eye,Home;public bool LostInCabin;public double Health=100,DeadAt=-1,HitUntil,WalkPhase,Heading,TurnAt,NextShot;public int Deaths,Kills;
        internal V FireAxis;
        internal V AimPoint;internal double SampleAimAt;
        internal V Breakaway;
        internal double BreakawayAt;
        public List<V> Path=new();public int Waypoint,TargetId,Burst;public double ReactAt,LastSeen,RepathAt,StuckTime,Travel,Speed;public V LastKnown;
        public HashSet<int> Avoid=new();
        public double TorchSoundAt;
        internal double StationRetry;
        public string WeaponId="ak47";public int Magazine=30,ReserveAmmo=90;public double ReloadUntil;
        public bool Taken,Fragment;public bool Alive=>Health>0&&!Taken&&!Pilot;
    }
    private readonly Scene scene;
    private readonly Random random;
    private readonly int matchSeed;
    private readonly WeaponHandling handling=new();
    private double shotSpeed;
    private bool shotGrounded=true,shotCrouched;
    public double BulletSpread=>handling.Spread(Weapon,shotSpeed,shotGrounded||Stabilized,shotCrouched,Scoped)*Mounts.Scatter(Installed);
    public V LastShotDirection {get;private set;}
    private readonly List<Impact> effects=new();

    private readonly Dictionary<string,int> magazines=new();
    private readonly Dictionary<string,int> reserves=new();
    public readonly List<Bot> Bots=new();
    public WeaponSpec Weapon {get;private set;}=Catalog.First(w=>w.Id=="glock");
    public int Ammo=>magazines[Weapon.Id];
    public int Health {get;private set;}=100;
    public int Armor {get;private set;}
    public int Money {get;private set;}=StartMoney;
    public int Reserve=>ReserveFor(Weapon);
    public int Deaths {get;private set;}
    public double MaxSpeed=>Demolition&&Weapon.Id=="knife"?BladeSpeed:WalkSpeed*Mobility;
    private bool score;
    private double walkPhase,moveSpeed;
    public int Kills {get;private set;}
    public int Shots {get;private set;}
    public int Hits {get;private set;}
    public int Menu {get;private set;}=-1;
    public const int LanguageMenu=8;
    public UiLanguage Language {get;private set;}=UiLanguage.Russian;
    public bool TeamColorOutlines {get;private set;}=true;
    public bool MenuOpen=>Menu>=0||MapOpen||callsOpen||ChoosingKit||RingOpen;
    internal bool LanguageMenuInput(GameInput input)=>Menu==LanguageMenu||input.Actions?.Contains(KeyActions.LanguageKey)==true;
    public bool Dead=>Health<=0;
    public bool Scoped {get=>ZoomLevel>0;private set {if(!value)ZoomLevel=0;else if(ZoomLevel==0)ZoomLevel=1;}}
    public double Time {get;private set;}
    private double nextShot,reloadEnds,reloadStart,lastShot=-100,hitUntil,deadAt,aiAccumulator;
    private string primary="",secondary="glock";
    private UiMessage notice=new("B / И — покупка. Деньги и боезапас конечные.","B — buy. Money and ammo are limited.");
    private double noticeUntil=8;
    public Combat(Scene scene,bool rounds=false):this(scene,rounds,null){}
    internal Combat(Scene scene,bool rounds,CombatPreferences? preferences,int seed=16044)
    {
        matchSeed=seed;random=new Random(seed);
        this.scene=scene;Rounds=rounds;Difficulty=rounds?1:0;lastEye=scene.Position(0);foreach(var w in Catalog){magazines[w.Id]=0;reserves[w.Rule.Ammo.Id]=0;}magazines["glock"]=20;magazines["knife"]=1;reserves["9mm"]=40;
        if(preferences is { } saved)
        {
            Difficulty=saved.Difficulty;InterfaceSize=saved.InterfaceSize;MouseSensitivity=saved.MouseSensitivity;LeftHanded=saved.LeftHanded;
            if(Challenge.Valid(saved.EnemyHealth))enemyHealth=saved.EnemyHealth??100;
            if(Challenge.Valid(saved.EnemyDamage))enemyDamage=saved.EnemyDamage??100;
            if(Challenge.ValidBonus(saved.EnemyIncome))enemyIncome=saved.EnemyIncome;
            ShakePercent=saved.Impact is 0 or 35 or 70 or 100?saved.Impact.Value:StandardShake;
            PlayerTeam=saved.Side;Language=saved.Language;TeamColorOutlines=saved.TeamColorOutlines;
        }
        BotCount=PendingBotCount=Math.Min(preferences?.BotCount??9,MaxBots);BalanceBots();
    }
    public bool LeftHanded {get;private set;}
    internal event Action? ControlsChanged;
    internal void SetSensitivity(int value)
    {
        value=Math.Clamp(value,1,MaximumSensitivity);
        if(value==MouseSensitivity)return;
        MouseSensitivity=value;ControlsChanged?.Invoke();
    }
    internal void SetHand(bool left)
    {
        if(LeftHanded==left)return;
        LeftHanded=left;ControlsChanged?.Invoke();
    }
    internal void NextHud(int dir)=>InterfaceSize=(InterfaceSize+dir-1+MaximumInterfaceSize)%MaximumInterfaceSize+1;
    public void CloseMenu(){specialOrder=0;transfer=null;comparison=null;careerOpen=grenadeShop=false;ClearInventory();mapExpanded=false;LeaveFieldBuild();CancelFieldKit();mapPanning=false;bench=0;fundOpen=false;ClearGroup();strike=default;callsOpen=false;buildMode=0;direct=suitOpen=garageOpen=treeOpen=MapOpen=modulesOpen=precisionMenu=lockerOpen=outfitDrag=benchFromLocker=false;movingOutfit=-1;Menu=-1;LanguageFromSettings=false;SensitivityEntry="";SensitivityError=false;}
    public int ReserveFor(WeaponSpec weapon)=>reserves.GetValueOrDefault(weapon.Rule.Ammo.Id);
    public bool Owns(string id)=>id=="knife"?!Interceptor:id==primary||id==secondary||stored.Contains(id);
    private bool Spend(int amount,string reason)
    {
        if(!Progression)
        {
            if(Money<amount){Show("Недостаточно денег","Not enough money");return false;}
            Credit(null,-amount,reason);change=-amount;changeUntil=Time+2;
        }
        Cue(Sound.Buy);return true;
    }
    private bool CanBuy=>!Dead&&(!Rounds||RoundResult.Length==0);
    private bool CheckBuy()
    {
        if(CanBuy)return true;
        Show("Магазин доступен живому бойцу","Only active players can shop");
        return false;
    }
    public bool BuyAmmo(bool forPrimary)
    {
        if(!CheckBuy())return false;
        string id=forPrimary?primary:secondary;if(id.Length==0){Show("Сначала купите оружие","Buy a weapon first");return false;}
        var spec=Catalog.First(w=>w.Id==id).Rule.Ammo;int current=reserves[spec.Id];
        if(current>=spec.Limit){Show("Запас патронов полный","Ammo reserve is full");return false;}
        if(!Spend(spec.Price,"запас "+spec.Id))return false;
        int amount=Math.Min(spec.Pack,spec.Limit-current);reserves[spec.Id]+=amount;if(Progression)Show("Запас пополнен","Reserve replenished");else Show($"Куплено {amount} патронов за {spec.Price} кр.",$"Bought {amount} rounds for {spec.Price} CR");return true;
    }
    public const int KitPrice=2700;
    private void BuyKit()
    {
        if(!CheckBuy())return;
        if(Progression)
        {
            if(primary!="galil")
            {
                if(stored.Remove("galil")){if(primary!="")stored.Add(primary);}
                else StowOrDrop(Kits["galil"]);
                Equip(Kits["galil"],true);
            }
            else Equip(Kits["galil"],false);
            CloseMenu();return;
        }
        if(primary.Length>0)
        {
            Show("Сначала освободите основной слот","Free your primary slot first");
            return;
        }
        if(!Spend(KitPrice,"набор"))return;
        var item=Catalog.First(w=>w.Id=="galil");
        Equip(item,true);
        reserves[item.Rule.Ammo.Id]=Math.Max(70,reserves[item.Rule.Ammo.Id]);
        if(!Demolition){licenses|=2;suit=Math.Max(suit,1);}
        Armor=Demolition?100:SuitArmor(suit);
        CloseMenu();
        Show("Комплект получен","Kit equipped");
    }
    public void Handle(int key)
    {
        if(landingPlayer)return;
        if(LossKey(key))return;
        if(Progression&&Dead&&key=='Q'&&!MenuOpen){CallMedic();return;}
        if(Demolition&&Rounds)
        {
            if(MapOpen)
            {
                if(key is 'M' or 27 or 'B' or 'H')CloseMenu();
                if(key is not ('B' or 'H'))return;
            }
            else if(key=='M'&&!MenuOpen){MapOpen=true;return;}
        }
        if(MapOpen&&key=='H')CloseMenu();
        if(MapOpen){Command(key);return;}
        if(!Demolition&&Rounds&&RoundResult.Length==0)
        {
            if((key=='M'||key=='C')&&!MenuOpen){OpenCommand();return;}
            if(key=='I'&&!MenuOpen&&Progression&&!IsGuest){OpenCommand();OpenDesk(Desk.Inventory);return;}
            if(key=='V'&&Menu==0&&!Dead&&!suitOpen&&!modulesOpen&&!lockerOpen){CloseMenu();OpenCommand();garageOpen=true;return;}
            if(key=='E'&&!MenuOpen&&!Dead&&!Driving&&AtGarage&&NearbyBox()<0&&NearbyPatient()==null){OpenCommand();garageOpen=true;return;}
        }
        if(Menu==SettingsMenu&&key=='7'){Menu=VolumeMenu;volumeRow=0;return;}
        if(Menu==VolumeMenu){VolumeKey(key);return;}
        if(Menu==SensitivityMenu){HandleSettings(key);return;}
        if(key==KeyActions.LanguageKey){transfer=null;careerOpen=false;comparison=null;modulesOpen=lockerOpen=benchFromLocker=false;if(Menu==LanguageMenu)FinishLanguageMenu();else OpenLanguageMenu(false);return;}
        if(Menu==LanguageMenu)
        {
            switch(key)
            {
                case 0x31: Language=UiLanguage.Russian;FinishLanguageMenu();break;
                case 0x32: Language=UiLanguage.English;FinishLanguageMenu();break;
                case 27: case 0x30: FinishLanguageMenu();break;
                case 0x48: if(LanguageFromSettings)CloseMenu();break;
            }
            return;
        }
        if(Menu==DifficultyMenu&&TuneEnemy(key))return;
        if(Menu==SettingsMenu&&key=='V'){CycleShake();return;}
        if(Menu==SettingsMenu&&key=='9'){SetHand(!LeftHanded);return;}
        if(Menu==SettingsMenu&&key=='8'){Menu=7;Scoped=false;return;}
        if(Menu==7)
        {
            if(key==27||key==0x30){Menu=SettingsMenu;return;}
            if(key=='H'){CloseMenu();return;}
            if(key is 0x31 or 0x32){requestedTeam=key==0x31?Team.T:Team.CT;CloseMenu();}
            return;
        }
        if(key=='H'){transfer=null;careerOpen=false;comparison=null;modulesOpen=lockerOpen=benchFromLocker=false;}
        if(HandleSettings(key))return;
        if(Dead){if(key==27)CloseMenu();return;}
        if(lockerOpen&&Menu==0){LockerKey(key);return;}
        if(grenadeShop&&Menu is >=0 and <6){GrenadeShopKey(key);return;}
        if(key=='G'&&Menu is >=0 and <6&&!suitOpen&&!modulesOpen&&!Infiltrator)
        {OpenGrenadeShop();return;}
        if(key=='R'&&Menu==0&&CanRecall&&!suitOpen&&!modulesOpen){OpenLocker();return;}
        if(InfiltratorKey(key))return;
        if(key==0x42){if(MenuOpen)CloseMenu();else if(CheckBuy()){Menu=0;precisionMenu=false;Scoped=false;}return;}
        if(suitOpen&&Menu==0){SuitAction(key);return;}
        if(Menu is >=0 and <6&&key=='E')
        {
            Menu=0;precisionMenu=false;
            if(modulesOpen)CloseBench();
            else {modulesOpen=true;OpenBench();}
            return;
        }
        if(modulesOpen&&Menu==0){BenchKey(key);return;}
        if(key==27){CloseMenu();return;}
        if(key==0xbc){BuyAmmo(true);return;}if(key==0xbe){BuyAmmo(false);return;}
        if(MenuOpen)
        {
            int digit=key-0x30;if(digit<0||digit>9)return;
            if(Menu==0&&digit==8&&!Demolition){suitOpen=true;return;}
            if(Menu==0&&digit==9){BuyKit();return;}
            if(digit==0){precisionMenu=false;Menu=Menu==0?-1:0;return;}
            if(Menu==4&&digit==9){precisionMenu=!precisionMenu;Cue(Sound.Panel);return;}
            if(Menu==0){if(digit<=5){Menu=digit;precisionMenu=false;}else if(digit is 6 or 7)BuyAmmo(digit==6);else if(digit==8){if(Armor==100)Show("Броня уже полная","Armor is already full");else if(CheckBuy()&&Spend(VestPrice,"броня")){Armor=100;Show("Куплен бронежилет за 650 кр.","Bought body armor for 650 CR");Menu=-1;}}return;}
            var choice=Catalog.FirstOrDefault(w=>w.Category==Menu&&w.MenuSlot==digit);
            if(choice is not null){if(Buy(choice))Menu=-1;}else Show("Такого пункта нет. 0 — назад, B — закрыть","Invalid choice. 0 — back, B — close");return;
        }
        if(Driving)
        {
            if(key is 'X' or 'Z' or >= '1' and <= '4'){GroupKey(key);return;}
            if(key=='G'&&EntryLeft<=0){if(Mount.Hovercraft(home.Unit,Machine(home)))StartGlide();else BastionPulse();return;}
            if(key is 'V' or 'J'){preferCabin=!preferCabin;SaveCameraChoice();SyncCamera();Cue(Sound.Order);}
            if(home.Unit==3&&key is KeyActions.PreviousWeapon or KeyActions.NextWeapon)
                flightZoom=Math.Clamp(flightZoom+(key==KeyActions.PreviousWeapon?1:-1),0,2);
            if(key=='R'){orbit=0;drivePitch=-.225;flightZoom=0;}
            return;
        }
        if(key=='J'&&!Dead)
        {
            wantShoulder=!wantShoulder;
            Show(wantShoulder?"Камера за плечом":"Вид от первого лица",wantShoulder?"Over the shoulder":"First person");
            return;
        }
        if(key=='Z'){if(ExoReady)CycleArm();else VeilKey();return;}
        if(key=='V'){WeaponHidden=!WeaponHidden;Scoped=false;reloadEnds=0;return;}
        if(!Demolition&&key is >= '6' and <= '9'){SelectClass(key-'6');return;}
        if(!Demolition&&key=='5'){FieldAbility();return;}
        if(key==0x52&&!WeaponHidden)Reload();
        if(key==8)DropCurrent();
        if(key is >=0x31 and <=0x34||Progression&&key=='0')SelectSlot(key-0x30);
        if(Weapon.Shape=="flare"&&!WeaponHidden&&!InSupport&&!projecting&&key is KeyActions.PreviousWeapon or KeyActions.NextWeapon)
        {
            flameMetres=Nozzle.Scroll(flameMetres,key);
            return;
        }
        if(key==KeyActions.NextWeapon)CycleWeapon(1);
        if(key==KeyActions.PreviousWeapon)CycleWeapon(-1);
    }
    public void SelectSlot(int slot)
    {
        if(Dead||MenuOpen)return;
        WeaponHidden=false;
        if(Progression){DrawFromBelt(slot);return;}
        if(slot==4)return;
        string id=slot switch{1=>primary,2=>secondary,3=>"knife",_=>""};
        if(id.Length==0){Show($"{slot} — Слот пуст. B — покупка",$"{slot} — Empty slot. B — buy");return;}
        var spec=Catalog.First(w=>w.Id==id);if(Weapon.Id!=id)Equip(spec,false);
        var name=Armory.Name(spec,!Demolition&&Side<0);
        Show($"{slot} — {name}",$"{slot} — {name}");
    }
    public void CycleWeapon(int direction)
    {
        if(Dead||MenuOpen)return;
        if(Progression)
        {
            var belt=BeltView();
            var order=new[]{1,2,0,3,4}.Where(i=>belt.At(i).Length>0).ToArray();
            if(order.Length==0)return;
            int pos=Array.IndexOf(order,belt.Index(Weapon.Id));
            SelectSlot(order[(pos+Math.Sign(direction)+order.Length)%order.Length]);return;
        }
        var slots=new[]{primary}.Concat(stored).Concat(new[]{secondary,"knife"}).Where(id=>id.Length>0).ToArray();
        int index=Array.IndexOf(slots,Weapon.Id),next=(index+Math.Sign(direction)+slots.Length)%slots.Length;
        string id=slots[next];
        if(stored.Remove(id)){stored.Add(primary);primary=id;Equip(Kits[id],false);return;}
        SelectSlot(id==primary?1:id==secondary?2:3);
    }
    private void Acquire(WeaponSpec weapon)
    {if(weapon.Category==1)secondary=weapon.Id;else if(weapon.Category>1)primary=weapon.Id;}
    public bool Buy(WeaponSpec weapon)
    {
        if(!CheckBuy()||!Fits(weapon,true))return false;
        int gate=Tech.Unlock(weapon.Id);
        if(!Demolition&&gate>=0&&!Tech.Has(home.Mask,gate))
        {Show($"Сначала исследуйте модель   M / 5 / {gate+1}",$"Research this model first   M / 5 / {gate+1}");return false;}
        if(Owns(weapon.Id)){Show("Это оружие уже есть","You already own this weapon");return false;}
        if(Progression&&!Attained((CareerBook?.Score??default).WeaponNeed(weapon.Id)))return false;
        int fee=Army.EquipmentCost(weapon.Id);
        if(Progression&&fee>0)
        {
            if(TeamCredits<fee){Show($"Нужно {fee} ВЛ   /   В штабе {TeamCredits}",$"Need {fee} INF   /   HQ {TeamCredits}");return false;}
            if(!Pay(home,Purchase.Weapon,fee,item:Array.IndexOf(Catalog,weapon),automatic:false))return false;
        }
        if(!Spend(weapon.Price,Armory.Name(weapon,!Demolition&&Side<0)))return false;
        StowOrDrop(weapon);
        Equip(weapon,true);return true;
    }
    private void Equip(WeaponSpec weapon,bool buy)
    {
        HideLeft();bladeAt=null;distanceUntil=0;arcMode=false;shiftStart=-100;WeaponHidden=false;Weapon=weapon;lastShot=-100;spentCases.Clear();handling.Reset();reloadEnds=0;Scoped=false;nextShot=Time+(Demolition?SwitchDelay:.12);
        if(buy){Acquire(weapon);RecordIssue(weapon);magazines[weapon.Id]=CapacityFor(weapon);
            if(Progression||Demolition&&Rounds)Supply(weapon);
            var title=Infiltrator&&weapon.Id=="knife"?EdgeName(edgeKit,Language):Armory.Name(weapon,!Demolition&&Side<0);
            if(Progression){RememberInfantry();Show("Выбрано   "+title,"Equipped   "+title);}
            else Show($"Куплено   {title} за {weapon.Price} кр.",$"Bought {title} for {weapon.Price} CR");}
    }
    private void Show(string russian,string english){if(planning)return;notice=new(russian,english);noticeUntil=Time+3;}
    public void Reload()
    {
        ReloadLeft();
        if(Dead||arcMode||reloadEnds>Time||Ammo>=MagazineCapacity||Weapon.Shape=="knife")return;
        if(Reserve==0){Show("Нет запасных патронов. B–6 / B–7 — купить","No spare ammo. B–6 / B–7 — buy");return;}
        Cue(!Demolition&&Side<0?Sound.ServoLoad:Sound.Reload);reloadStart=Time;reloadEnds=Time+ReloadTime;boltAt=Time+ReloadTime*.66;Scoped=false;handling.ClearAccuracy();
    }
    private bool precisionMenu;
    private V shopPointer=new(0,0,0);
    private bool latchFire,middleWasHeld;
    public void Step(double dt,Player player,GameInput input)
    {
        previousFrame=Time;
        BeginMossFrame();
        dt=Compat.Clamp(dt,0,.08);
        if(veilEnd>Time&&veilEnd<=Time+dt&&Infiltrator&&!Dead)
        {CloseSound(Sound.Reveal,player.Eye,true);veilEnd=0;}
        Time+=dt;score=input.Score&&!landingPlayer;walkPhase=player.WalkPhase;moveSpeed=player.Grounded?player.Speed:0;lastEye=player.Eye;lastYaw=player.Yaw;lastPitch=player.Pitch;
        shotSpeed=player.Speed;shotGrounded=player.Grounded;shotCrouched=player.Crouched;lastCrouched=player.Crouched;handling.Step(Weapon,dt);
        if(Menu is >=0 and <6&&!CanBuy)CloseMenu();
        bool choosingLanguage=LanguageMenuInput(input);
        Ambient();
        Engines();
        if(Progression)
        {
            if(pods.Count+crates.Count+postsInPlay.Count!=0)ApproachAudio(dt);
            if(postsInPlay.Count!=0)StationTick();
            if(crates.Count!=0)SupplyTick(dt);
        }
        if(Infiltrator&&Weapon.Shape!="knife")Equip(Kits["knife"],false);
        bool inMenu=MenuOpen||placingKit||Throwing,wasDriving=Driving,hadMapInput=MapOpen&&!callsOpen;
        bool switchMode=input.Middle&&!middleWasHeld;
        middleWasHeld=input.Middle;
        if(switchMode&&!inMenu&&!Driving&&!Dead&&!InSupport&&!projecting&&!Infiltrator&&(Installed&Module.Arc)!=0)
            ChangeMode();
        extendOrder=input.Walk;modifyGroup=input.Duck;
        if(!input.Fire)latchFire=false;
        if(!input.UseHeld)releaseTool=false;
        if(mannedPort>=0)
        {
            if(!CanFight||!PortPowered(mannedPort)||!AtControls(mannedPort,player.Eye))LeaveGunport();
            else if(!inMenu&&!choosingLanguage)AimGunport(input);
        }
        refusedDrop=false;
        if(callsOpen)SupportPointer(input);
        else if(MapOpen&&!Demolition)NavigateMap(input,dt);
        else if(Menu is SettingsMenu or DifficultyMenu)
        {
            double scale=Math.Max(.01,input.PointerScale);
            shopPointer=new(Math.Clamp(shopPointer.X+input.Dx*scale,-790,790),Math.Clamp(shopPointer.Y-input.Dy*scale,-418,440),0);
            if(input.Fire&&!mouseHeld)
            {
                latchFire=true;
                int action=Challenge.Hit(Menu,shopPointer);
                if(action!=0)Handle(action);
            }
        }
        else if(Menu is >=0 and <6)
        {
            double scale=Math.Max(.01,input.PointerScale);
            shopPointer=new(Math.Clamp(shopPointer.X+input.Dx*scale,-790,790),Math.Clamp(shopPointer.Y-input.Dy*scale,-418,440),0);
            if(input.Aim)Handle('0');
            else if(grenadeShop)
            {
                if(input.Fire&&!mouseHeld)
                {
                    latchFire=true;
                    GrenadeShopKey(Shop.GrenadeAt(shopPointer));
                }
            }
            else if(lockerOpen)LockerPointer(input,scale);
            else if(modulesOpen)BenchPointer(input,scale);
            else if(input.Fire&&!mouseHeld)
            {
                latchFire=true;
                int hit=suitOpen&&careerOpen?
                    transfer!=null?Workbench.TransferAt(shopPointer,transfer):Suits.CareerHit(shopPointer):
                    Shop.At(shopPointer,suitOpen,Menu==0&&!Demolition,Infiltrator?-1:Menu,precisionMenu,CanRecall);
                if(hit>=Shop.Tab&&hit<Shop.Tab+6)
                {
                    int tab=hit-Shop.Tab;
                    precisionMenu=tab==4;
                    Menu=tab==5?5:Math.Min(4,tab+1);
                    Cue(Sound.Panel);
                }
                else if(hit!=0)Handle(hit);
            }
        }
        if(input.Actions is not null)foreach(int key in input.Actions)
        {
            if(ScrollScores(key)){inMenu=true;continue;}
            if(CallKey(key)){inMenu=true;continue;}
            if(Infiltrator&&!Driving&&!MenuOpen&&key is 'G' or 'F' or 'Q'){Show("Призма    /    Только ближний бой","Prism    /    Melee only");continue;}
            if(!MenuOpen&&key=='F')BoardOrExit(player);
            else if(!MenuOpen&&!Driving&&!Dead&&key=='G')DrawGrenade();
            else Handle(key);
            if(MenuOpen)inMenu=true;
        }
        if(Throwing)
        {
            bool pressed=input.Fire&&!mouseHeld&&!latchFire;
            inMenu=true;
            WorkHand(localThrow,player,null,player,pressed,input.Fire);
            if(input.Fire)latchFire=true;
            input=input with{UseHeld=false,Middle=false,Aim=false};
        }
        if(placingKit)ConfirmFieldKit(player,input);
        if(projecting)
        {
            inMenu=true;
            UpdateProjection(player.Camera);
            if(input.Aim)projecting=false;
            else if(input.Fire&&!mouseHeld&&!latchFire){latchFire=true;ConfirmPad();}
        }
        if(hadMapInput&&!callsOpen)MapButtons(input);
        extendOrder=modifyGroup=false;
        mouseHeld=input.Fire;
        if(requestedBotCount is { } count){requestedBotCount=null;SetBotCount(count,player);return;}
        if(requestedTeam is { } team){requestedTeam=null;ChangeTeam(team,player);return;}
        ReloadTick();
        bool armTrigger=input.Aim||input.RightHeld;
        ServiceLeft(player.Camera,inMenu||MenuOpen||choosingLanguage||wasDriving,armTrigger);
        if(watchId>0&&(!WatchingShot||input.Aim||!CanFight))LowerTube();
        workingNow=false;
        if(!inMenu&&!AtGun&&!singleReady&&!WatchingShot&&!DroppingTube)Interact(player,input,dt);else {hold=0;hint="";}
        if(!workingNow&&fieldCare!=null)EndFieldCare();
        if(Driving)
        {
            if(MenuOpen||inMenu||!wasDriving||choosingLanguage)
            {
                driveSpeed=0;
                BlockPilotButtons(input);
            }
            else UpdateCabin(player,input,dt);
        }
        else if(Dead)
        {
            DeathScene.Step(scene,dt);
            ObserveFall(input,!MenuOpen&&!inMenu&&!choosingLanguage);
            if(Rounds){if(Demolition&&!choosingLanguage&&!MenuOpen&&!inMenu&&
                (Observer.Step(scene,Bots,player,dt,input,!DeathScene.Active)||input.Actions?.Contains((int)'E')==true))
                TakeOver(player);}
            else if(Time-deadAt>3){Health=100;Armor=0;handling.Reset();DeathScene.Reset();player.Reset(scene);primary="";secondary="glock";Weapon=Catalog[0];foreach(var key in reserves.Keys.ToArray())reserves[key]=0;reserves["9mm"]=40;magazines["glock"]=20;reloadEnds=0;nextShot=Time+.5;Show("Вы вернулись. B / И — покупка","You respawned. B — buy");}
        }
        else if(!wasDriving&&!choosingLanguage&&!MenuOpen&&!inMenu)
        {
            if(singleReady)AimTube(player.Camera,dt,input.Aim);
            else if(ExoReady&&exoHand!=PortHand.Precision)
            {
                if(armTrigger)ArmTrigger(player.Camera);
            }
            else if(input.Aim&&!AtGun&&!WatchingShot&&!DroppingTube&&fieldCare==null)ToggleScope();
            if(input.Fire&&!latchFire&&CanFight&&!WeaponHidden)Fire(player.Camera);
        }
        ResolveCut(player.Camera);
        while(drops.Count>0&&drops[0].Expires<=Time)
        {
            ownDropsUnderfoot.Remove(drops[0].Id);drops.RemoveAt(0);
        }
        effects.RemoveAll(e=>Time-e.Time>(e.Pulse?.55:e.Blood?.6:2));events.RemoveAll(e=>Time-e.Time>5);trails.RemoveAll(t=>Time-t.Time>t.Duration);
        PeerTick(dt,player);
        aiAccumulator+=dt;
        bool think=aiAccumulator>=.05;
        if(think)aiAccumulator%=.05;
        if(CanFight&&dt>0)
        {
            if(Progression&&postsInPlay.Count>0)SentryTick(player);
            if(Rounds&&!Demolition){SupportTick(player,dt,input.UseHeld&&!input.Fire&&!choosingLanguage);EconomyTick(dt,player);FieldTick(dt,player);}
            UpdateBots(player,dt,think);
        }
        UpdateOrb(dt);
        TickLobs(player);
        TickMines(player);
        TickMoss(player,dt);
        TickRounds(player,dt);
        CruiserTick(player);
        StrikeTick(player);
        if(Progression)CheckRadar();
        FinishAuroraFrame(player,(Weapon.Shape=="flare"?input.Fire&&!latchFire:armTrigger&&ExoReady&&LeftGun?.Shape=="flare"&&leftDone<=Time)&&!wasDriving&&!inMenu&&!choosingLanguage);
        if(Rounds)UpdateRound(player,dt,input.UseHeld&&!input.Fire&&!MenuOpen);
        if(MatchComplete&&!Demolition)CancelCare();
        if(!wasDriving&&Driving)BlockPilotButtons(input);
        if(reviewHost!=null&&(!MatchComplete||journal!=null)){SampleReview();if(MatchComplete)EndRecording();}
    }
    public bool Fire(CameraPose camera)
    {
        if(Throwing||Driving||Dead||WatchingShot||DroppingTube||WeaponHidden||MenuOpen||!CanFight||reloadEnds>Time||Time+1e-9<nextShot)return false;
        if(veilEnd>Time)CloseSound(Sound.Reveal,camera.Eye,true);
        veilEnd=0;
        if(mannedPort>=0)return FireGunport();
        if(Infiltrator)return BeginCut(camera);
        if(SupportFire(camera))return true;
        if(arcMode&&(Installed&Module.Arc)!=0)
        {
            if(Time<arcReady||Pulse.HasValue)return false;
            LaunchArc(camera);arcReady=Time+ArcDelay;nextShot=Time+.5;lastShot=Time;Shots++;return true;
        }
        if(Ammo<=0){Reload();return false;}
        if(Weapon.Shape=="knife")return !Interceptor&&BeginCut(camera);
        if(ExoWeapon&&armDelays.GetValueOrDefault(Weapon.Id)>Time+1e-8)return false;
        if(Weapon.Shape=="flare")
        {
            bool fired=EmitAurora(camera);
            if(fired&&ExoWeapon)armDelays[Weapon.Id]=nextShot;
            return fired;
        }
        if(Weapon.Id=="cyclone"&&Time-lastShot>.34)Cue(Side>0||Demolition?Sound.Spin:Sound.Whine);
        nextShot=Weapon.Interval<.155&&Time-lastShot<Weapon.Interval*1.9?HeatNext(nextShot,Weapon.Interval):Time+Weapon.Interval;
        if(ExoWeapon)armDelays[Weapon.Id]=nextShot;
        lastShot=Time;Shots++;magazines[Weapon.Id]--;
        if(!Demolition&&Side<0||arcMode)spentCases.Clear();else Spent(Weapon);
        var aim=handling.Aim(camera);double spread=BulletSpread;
        ShotReport report=default;
        Cue(Armory.Report(Weapon,!Demolition&&Side<0));
        for(int pellet=0;pellet<Weapon.Pellets;pellet++)
        {
            double damage=Weapon.Damage;
            var direction=handling.Direction(aim,spread);
            if(pellet>0)direction=Fan(Weapon,direction,aim.Yaw,Shots,pellet);
            LastShotDirection=direction;
            if(Weapon.Id is "comet" or "salvo"){LaunchRound(null,camera.Eye,direction,null,Weapon,damage);continue;}
            if(Weapon.Shape=="acid"){LaunchMoss(null,camera.Eye,direction,damage);continue;}
            DirectRound(ref report,null,null,camera.Eye,direction,Weapon,pellet);
        }
        if(report.Any)
        {
            RangeReport(report.Distance,report.Kind,report.Guard,stopped:report.Stopped,remaining:report.Remaining);
            if(report.Loss>0)dealt=report.Loss;
        }
        handling.Kick(Weapon,shotSpeed,shotGrounded,shotCrouched,Mounts.Impulse(Installed));
        return true;
    }
    public static double HitBox(V from,V to,V eye,double margin=0)
    {
        var delta=to-from;var min=eye-new V(13+margin,13+margin,64+margin);var max=eye+new V(13+margin,13+margin,7+margin);double low=0,high=1;
        bool Axis(double p,double d,double a,double b)
        {
            if(Math.Abs(d)<1e-9)return p>=a&&p<=b;
            double t0=(a-p)/d,t1=(b-p)/d;if(t0>t1)(t0,t1)=(t1,t0);
            low=Math.Max(low,t0);high=Math.Min(high,t1);return low<=high;
        }
        return Axis(from.X,delta.X,min.X,max.X)&&Axis(from.Y,delta.Y,min.Y,max.Y)&&Axis(from.Z,delta.Z,min.Z,max.Z)?low:double.PositiveInfinity;
    }
    private void AddImpact(Impact impact){if(effects.Count>=48)effects.RemoveAt(0);effects.Add(impact);}
    private void Confirm(double damage,bool eliminated)
    {
        mossNotice=null;heatResult=null;
        dealt=(int)Math.Ceiling(damage);hitUntil=Time+.38;
        if(eliminated)killUntil=Time+.52;
        Cue(eliminated?Sound.Down:Sound.Hit);
    }
    private void Damage(Bot bot,double damage,bool player,V point,Bot? attacker=null,string? item=null,bool critical=false,V? source=null,
        WeaponSpec? fired=null,Module? shotModules=null,DamageType? impact=null,BreakPose? knock=null)
    {
        if(!bot.Alive)return;
        if(!bot.Enemy&&!player&&impact!=DamageType.Collision&&item is not ("STRIKE" or "CRUISER"))
            damage=FirePower(damage,attacker);
        if(!Demolition&&postsInPlay.Count!=0&&(source??attacker?.Eye??(player?lastEye:null)) is V origin&&
            Covered(bot.Id,origin,damage,player))return;
        var model=fired??(player?Weapon:attacker==null?null:Kits[attacker.WeaponId]);
        if(!Demolition&&(impact.HasValue||item!=null||model!=null))
        {
            var kind=impact??(item==null&&model!=null?Balance.Impact(model):DamageType.Standard);
            damage=Balance.InfantryHit(damage,kind,BotArmor(bot),ref bot.Vest);
            if(damage<=0&&!critical)return;
        }
        if(Demolition&&bot.Vest>0&&!critical)
        {
            var hit=item!=null?DamageType.Siege:model==null?DamageType.Standard:Balance.Impact(model);
            damage=Absorb((int)Math.Ceiling(damage),hit,ref bot.Vest);
        }
        if(critical)damage=bot.Health;
        double amount=Math.Min(bot.Health,damage);
        bot.Health-=damage;bot.HitUntil=Time+.18;
        if(fired?.Shape is not ("acid" or "flare")&&(item!=null||model?.Shape!="vapor"))AddImpact(new(point,Time,true){Spark=!Demolition&&bot.IsCt});
        if(player&&fired?.Shape!="flare")Confirm(amount,!bot.Alive);
        if(bot.Alive)return;
        bot.Remains=new ActorView(bot.Id,bot.Eye,bot.IsCt,bot.WalkPhase,.001,false)
        {
            Heading=bot.Heading,Class=SpecialtyOf(bot),Engineer=!Demolition&&bot.Role==3,
            Medic=Progression&&bot.Role==2,Suit=Demolition?0:Scout(bot)?3:(int)BotArmor(bot),
            Kit=Scout(bot)||bot.RunningBlade?"knife":VisibleKit(bot),PreviewPaint=ArmyPaint.Active
        };
        LeaveRecovery(bot);ClearPatient(bot.Id);
        for(int i=0;i<postsInPlay.Count;i++)if(postsInPlay[i].Driver==bot.Id)
            postsInPlay[i]=postsInPlay[i] with{Driver=-1};
        StopWork(bot,"потеря инженера");
        bot.DeadAt=Time;bot.WaveDelay=Wave(bot.IsCt?-1:1);bot.Deaths++;NoteLoss(bot.IsCt,bot.Eye);
        var visual=item==null?model?.Shape:null;
        bot.Knock=knock;
        bot.End=knock is {Caught:true}?EndEffect.Burst:critical?EndEffect.Helmet:item=="DROP"?EndEffect.Crushed:item is "PULSE" or "STRIKE" or "CRUISER" or "SHELL"?EndEffect.Burst:FinishEffect(visual);
        bot.Loss=Injury(bot.End);LogLoss(bot.Id,bot.IsCt,bot.Loss);
        ReleaseCare(bot);
        if(Progression&&HelpWindow(bot)<=0)EndPersonalOrder(bot);
        bot.Fragment=bot.End==EndEffect.Burst||bot.End==EndEffect.None&&damage>65;
        bot.Streak=bot.DroppedPackage=0;bot.Stock=default;bot.HasTube=false;
        if(Demolition||!bot.IsCt)
        {
            AddDrop(bot.WeaponId,bot.Eye,bot.Heading,bot.Magazine,bot.ReserveAmmo,0);
            bot.DroppedPackage=nextDrop;
        }
        if(bot.End!=EndEffect.Mist)MarkGround(bot.Eye,bot.IsCt);
        else WorldSound(Sound.Evaporate,bot.Eye);
        if(attacker!=null&&attacker.IsCt!=bot.IsCt)Earn(attacker);
        if(player&&bot.Enemy){Earn(null);CreditDefeat(item,model);Decorate();}
        if(player)
        {
            var mods=shotModules??Installed;
            var kit=model??Weapon;
            Kills++;Train(mods.HasFlag(Module.Bounty)?50:35);Award(mods.HasFlag(Module.Bounty)?900:EliminationPay,mods.HasFlag(Module.Bounty)?"награда с модулем":"устранение");
            if(!Dead&&(mods.HasFlag(Module.Medic)||(skills&2)!=0))Health=Math.Min(LifeLimit,Health+(mods.HasFlag(Module.Medic)?15:0)+((skills&2)!=0?10:0));
            if(mods.HasFlag(Module.Recycle)&&kit.Shape!="knife")
                reserves[kit.Rule.Ammo.Id]=Math.Min(kit.Rule.Ammo.Limit,ReserveFor(kit)+Mounts.Capacity(kit,mods));
        }
        Record(player?0:attacker?.Id??-1,bot.Id,!bot.IsCt,item??(model==null?"AUTO":Armory.Name(model,!Demolition&&!bot.IsCt)));
    }
    // A tower and its barricades can seal the middle of a static navigation
    // cell. Cache the detour cells until the actual fortifications change.
    private int routedTowers=-1,routedWalls=-1;
    private readonly HashSet<int> occupiedCells=new();
    private bool Fortified(V p)
    {
        if(scene.InTower(p))return true;
        foreach(var wall in scene.Shelters)
            if(!wall.Shutter&&(wall.Overlaps(p,false)||wall.BunkerRoof&&wall.OverBunker(p)))return true;
        return false;
    }
    private void RefreshObstacles()
    {
        if(routedTowers==scene.TowerMask&&routedWalls==shelterMask)return;
        routedTowers=scene.TowerMask;routedWalls=shelterMask;
        occupiedCells.Clear();
        foreach(var cell in scene.Navigation.Areas.Values)
            if(Fortified(cell.Center))occupiedCells.Add(cell.Id);
    }
    private void Plan(Bot bot)
    {
        if(bot.Avoid.Count>12)bot.Avoid.Clear();
        var target=bot.Goal;
        var costs=Progression?MemoryFor(bot.IsCt).At(Time):null;
        // The player can stand on a portal (notably at the eastern snow spawn).
        // Avoid that cell for this trip only. Keep the original route as a fallback
        // in a one-cell passage, where the worker has to wait for the player.
        var avoid=bot.Avoid;
        if(!bot.Enemy&&!Dead&&bot.Project!=null&&Across(bot.Eye,lastEye)<750&&
           Math.Abs(bot.Eye.Z-lastEye.Z)<60&&Across(target,lastEye)>90)
        {
            var cell=scene.Navigation.Nearest(lastEye);
            avoid=new HashSet<int>(avoid){cell.Id};
            foreach(var link in cell.Links)
                if(Across(scene.Navigation.Areas[link[0]].Center,lastEye)<58)avoid.Add(link[0]);
        }
        if(scene.TowerMask!=0||shelterMask!=0)
        {
            RefreshObstacles();
            if(occupiedCells.Count>0)
            {
                if(avoid==bot.Avoid)avoid=new HashSet<int>(avoid);
                avoid.UnionWith(occupiedCells);
            }
        }
        bot.Path=scene.Navigation.Path(bot.Eye,target,avoid,costs);
        if(bot.Path.Count==0&&avoid.Count>0)
        {bot.Avoid.Clear();bot.Path=scene.Navigation.Path(bot.Eye,target,null,costs);}
        // Coarse nav cells can end short of an actual window. Walk the last
        // metres to its seat with normal collision and separation still active.
        if(bot.Watch>=0&&bot.Path.Count>0&&Across(bot.Path[^1],target)<80&&
            scene.CanOccupy(target)&&scene.Trace(bot.Path[^1],target)>.999)
            bot.Path.Add(target);
        bot.Waypoint=0;bot.RepathAt=Time+3+random.NextDouble()*2;
    }
    private void UpdateBots(Player player,double dt,bool assess)
    {
        bool many=LargeBattle;
        if(many)AssembleMarch(dt,assess);
        int phases=Bots.Count>63?4:2;
        foreach(var bot in Bots)
        {
            bool think=assess&&(!many||bot.Id%phases==scanTurn%phases);
            if(!Demolition&&bot.Tasks.Count>1)StepTasks(bot);
            if(bot==seat||EnRoute(bot)){ReleaseCare(bot);continue;}
            double priorSpeed=bot.Speed;
            bot.Speed=0;
            if(!bot.Alive)
            {
                bot.Preparing=false;
                if(Rounds)continue;
                var spawnGap=bot.Home-player.Eye;
                if(!Dead&&Math.Abs(spawnGap.Z)<60&&new V(spawnGap.X,spawnGap.Y,0).Length<40)continue;
                if(Time-bot.DeadAt>10){bot.Eye=bot.Home;bot.Health=RatedHealth(bot);bot.DeadAt=-1;bot.NextShot=Time+1;bot.Path.Clear();bot.TargetId=0;bot.Avoid.Clear();}
                continue;
            }
            if(flying.Count!=0&&EvadeExplosive(bot,player,dt))continue;
            if(bot.Preparing&&FinishLob(bot,player,dt))continue;
            if(!Demolition&&postsInPlay.Count!=0&&ClearGun(bot,dt))continue;
            if(bot.Id==rescuer)
            {
                if(Dead&&DeathScene.HasBody)
                {
                    var delta=DeathScene.Body.Eye-bot.Eye;
                    bot.Heading=Math.Atan2(delta.X,delta.Y);
                }
                continue;
            }
            if(Progression&&pods.Count>0&&EvadePod(bot,player,dt))continue;
            if(Progression&&(attacks.Count>0||cruiser?.Mark!=null)&&EvadeStrike(bot,player,dt))continue;
            if(Progression&&ClearExtractorSite(bot,player,dt))continue;
            // Do not walk away mid-dressing. Evade immediate threats first.
            if(bot==fieldCare?.Ally&&bot.Helping<0&&bot.Project==null&&Time-bot.LastSeen>1&&
               !Threat(bot.Eye,bot.IsCt,480))continue;
            bool retreat=Progression&&SeekTreatment(bot);
            if(bot.Helping>=0&&FollowPatient(bot,player,dt))continue;
            if(Demolition&&think&&drops.Count>0&&Time>=bot.ScavengeAt)Scavenge(bot);
            if(Progression&&think&&!bot.IsCt&&(crates.Count!=0||Time>=bot.RequestAfter))FieldSupport(bot);
            if(!Demolition&&!retreat)
            {
                if(bot.Id!=builder&&GiveWay(bot,dt))continue;
                if(Progression)
                {
                    if(crates.Count>0&&AwaitTube(bot))continue;
                    if(think&&!bot.IsCt&&drops.Count>0&&Time>=bot.ScavengeAt&&Deployed(bot) is Troop.Line or Troop.Guard)Scavenge(bot);
                    if(bot.Project==null&&!AutoSupport(bot)&&!Scout(bot)&&(postsInPlay.Count!=0||think&&(bot.Rewards!=0||Time>=bot.NextCallAt))&&BotCall(bot,player))continue;
                }
                if(Time>=bot.DecideAt)Decide(bot);
                if(bot.Id==builder&&building>0)continue;
                bool defend=!bot.Enemy&&(bot.Priority.HasValue?bot.Defend:RallyFor(bot)!=null&&holdRally);
                bool ordered=!bot.Enemy&&bot.Tasks.Count>0;
                if(!Scout(bot)&&ordered&&bot.Tasks[0].Node>=0&&AttackFacility(bot,Sector.GridStart+bot.Tasks[0].Node))continue;
                if(!Scout(bot)&&!AutoSupport(bot)&&bot.Project==null&&!defend&&Across(bot.Goal,Strongholds.Approach(!bot.IsCt))<180&&AttackBase(bot))continue;
                if(bot.Project==null&&!AutoSupport(bot))
                {
                    if(Siege(bot)&&!Scout(bot)){if(ContestTower(bot)||AttackBase(bot)||AttackFacility(bot))continue;}
                    else if(!Scout(bot)&&(!defend||(bot.Goal-bot.Eye).Length<180)&&(ContestTower(bot)||AttackFacility(bot)||AttackPost(bot)||AttackFactory(bot)||AttackBase(bot)))continue;
                }
                if(!Scout(bot)&&bot.ReserveAmmo==0&&bot.Magazine==0)
                {
                    if(!Progression)bot.WeaponId=KitFor(bot,BaseFor(bot.IsCt).Mask);
                    Restock(bot);bot.NextShot=Time+2;
                }
            }
            // Stay committed to a timed interaction. Do not strafe off the pad
            // or fight while the action is in progress.
            if(Demolition&&operatorId==bot.Id&&progress>0&&workingSite>=0&&BombSite.Area(workingSite).Contains(bot.Eye))
            {
                bot.TargetId=0;bot.RunningBlade=false;continue;
            }
            var skill=BotSkills[Difficulty];
            V? target=null;Bot? other=null;double nearest=skill.Sight;int targetId=0;
            Base? occupied=null;
            bool Sees(V point,Base? vehicle=null)
            {
                var d=point-bot.Eye;double length=d.Length;
                if(length>=nearest||length<1)return false;
                bool nearbyShot=vehicle!=null&&length<630&&Time-vehicle.Burst<.63;
                if(!nearbyShot&&(Math.Sin(bot.Heading)*d.X+Math.Cos(bot.Heading)*d.Y)/length<(Demolition?.45:-.15))return false;
                return FireTrace(bot.Eye,point,target:vehicle)>.999;
            }
            if(think)
            {
                TryVeil(bot);
                if(bot.Enemy&&!Dead&&!Driving&&SpotPlayer(bot.Eye)&&Sees(player.Eye))
                {target=player.Eye;nearest=(bot.Eye-player.Eye).Length;targetId=-1;}
                foreach(var enemy in Bots)
                {
                    if(enemy.Enemy==bot.Enemy||!enemy.Alive||!SpotBot(enemy,bot.Eye)||!Sees(enemy.Eye))continue;
                    target=enemy.Eye;other=enemy;nearest=(bot.Eye-enemy.Eye).Length;targetId=enemy.Id;
                }
                // Only an active vehicle can draw fire. Keep the driver's body out
                // of the infantry target list, regardless of which team owns it.
                if(!Demolition)
                {
                    bool specialist=AntiVehicle(Kits[bot.WeaponId])||bot.Tubes>0||bot.HasArc&&Time>=bot.NextArc;
                    double range=specialist?1380:Scout(bot)?575:945;
                    double oldLimit=nearest;
                    if(specialist&&target!=null)nearest=Math.Min(skill.Sight,Math.Max(nearest*1.35,Math.Min(725,nearest*2)));
                    foreach(var vehicle in BaseFor(!bot.IsCt).Vehicles)
                    {
                        if(!Engaged(vehicle))continue;
                        var center=HullAim(vehicle);
                        if((center-bot.Eye).Length>range||!Sees(center,vehicle))continue;
                        // Never abandon a viable infantry target just to shoot at armour we cannot pierce.
                        if(target!=null&&Discharge.Engage(Kits[bot.WeaponId])>=nearest&&!CanEngage(bot,vehicle,(center-bot.Eye).Length))continue;
                        occupied=vehicle;target=center;other=null;nearest=(bot.Eye-center).Length;
                        targetId=-1-vehicle.VehicleId;
                    }
                    if(occupied==null)nearest=oldLimit;
                }
            }
            else
            {
                if(bot.TargetId==-1&&bot.Enemy&&!Dead&&!Driving&&SpotPlayer(bot.Eye)){target=player.Eye;targetId=-1;}
                else if(!Demolition&&TrackedVehicle(bot) is {} vehicle)
                {occupied=vehicle;target=HullAim(vehicle);targetId=bot.TargetId;}
                else if(bot.TargetId>0)
                {
                    other=Bots.FirstOrDefault(b=>b.Id==bot.TargetId&&b.Alive&&b.Enemy!=bot.Enemy);
                    if(other is not null&&SpotBot(other,bot.Eye)){target=other.Eye;targetId=other.Id;}
                }
                if(target is {} remembered&&!Sees(remembered,occupied)){target=null;other=null;occupied=null;targetId=0;}
                if(target is not null)nearest=(target.Value-bot.Eye).Length;
            }
            // Do not turn to track an unreachable infantry target, abandon
            // an engineering task or interrupt a revive just because it is visible.
            if(occupied==null&&target!=null&&!Scout(bot)&&nearest>Discharge.Engage(Kits[bot.WeaponId]))
            {target=null;other=null;targetId=0;}
            bool support=AutoSupport(bot);
            if(support&&nearest>(bot.Role==2?505:685))
            {target=null;other=null;occupied=null;targetId=0;}
            if(!Demolition)SelectCounter(bot,occupied,nearest);
            // Resolve perception before committing to the tool. A worker
            // returns fire using the same senses and reaction time as infantry.
            if(!retreat&&Progression&&bot.Role==3)
            {
                if(target!=null)
                {
                    bot.WorkTime=0;
                    if(bot.Project is {Directed:false}&&postsInPlay.Count!=0&&BotCall(bot,player))continue;
                }
                else
                {
                    if(think)MineApproach(bot);
                    if(FieldRepair(bot,player,dt,think)||BuildAsEngineer(bot,dt))continue;
                }
            }
            V motion=new();double speed=!Demolition&&bot.IsCt?230:221;
            if(Demolition)
            {
                bool hurry=target==null&&Time-bot.LastSeen>3&&Time>bot.ReloadUntil&&
                    (bot.Goal-bot.Eye).Length>(bot.RunningBlade?735:900)&&Time>freezeEnds&&
                    (!bot.IsCt||reportedCharge is not {} p||(p-bot.Eye).Length>880||armed>=0);
                if(bot.RunningBlade!=hurry)bot.NextShot=Math.Max(bot.NextShot,Time+SwitchDelay);
                bot.RunningBlade=hurry;
                if(hurry)speed=BladeSpeed;
            }
            if(target is not null)
            {
                if(bot.TargetId!=targetId||bot.TargetSerial!=(occupied?.Serial??0)||Time-bot.LastSeen>.38)
                {
                    bot.SlashTarget=0;bot.SampleAimAt=0;bot.TargetId=targetId;
                    bot.TargetSerial=occupied?.Serial??0;
                    bot.ReactAt=Time+skill.Reaction+random.NextDouble()*skill.Reaction*.65;bot.Burst=0;
                }
                bot.LastSeen=Time;bot.LastKnown=target.Value;
                if(think&&!support&&bot.Project==null&&!retreat&&occupied==null&&PlanLob(bot,player,false))continue;
                // A moving target can leave the line of fire between observations.
                if(Time>=bot.SampleAimAt)
                {
                    bot.AimPoint=target.Value;
                    bot.SampleAimAt=Time+.055+skill.Reaction*.24;
                }
                var d=bot.AimPoint-bot.Eye;double desired=Math.Atan2(d.X,d.Y);
                double turn=Compat.Clamp(Math.IEEERemainder(desired-bot.Heading,2*Math.PI),-skill.Turn*dt,skill.Turn*dt);bot.Heading+=turn;
                if(!Scout(bot)&&Rounds&&bot.Magazine<=0&&bot.ReserveAmmo>0)
                {
                    if(bot.ReloadUntil==0)bot.ReloadUntil=Time+Catalog.First(w=>w.Id==bot.WeaponId).Reload*(Progression?Tech.ReloadScale(BaseFor(bot.IsCt).Mask):1);
                    else if(Time>=bot.ReloadUntil){int amount=Math.Min(Catalog.First(w=>w.Id==bot.WeaponId).Magazine,bot.ReserveAmmo);bot.Magazine=amount;bot.ReserveAmmo-=amount;bot.ReloadUntil=0;}
                }
                var currentGun=Kits[bot.WeaponId];
                bool evade=occupied!=null&&!CanEngage(bot,occupied,nearest);
                if(occupied!=null&&bot.Drawn!=Counter.Primary)
                {
                    if(Time>=bot.ReactAt&&Time>=bot.NextShot&&Math.Abs(Math.IEEERemainder(desired-bot.Heading,2*Math.PI))<.095)
                        FireCounter(bot,occupied);
                }
                else if(evade)
                {
                    bot.SlashTarget=0;
                }
                else if(Scout(bot))
                {
                    if(!retreat)
                    {
                        CloseFighter(bot,player,target.Value,other);
                        motion=ScoutApproach(bot,target.Value,other?.Heading??player.Yaw,nearest);
                    }
                }
                else if(bot.WeaponId=="aurora")
                {
                    if(Time>=bot.ReactAt&&Time+1e-9>=bot.NextShot&&nearest<=Kits["aurora"].Range&&
                        Math.Abs(Math.IEEERemainder(desired-bot.Heading,2*Math.PI))<.2&&
                        (!Rounds||bot.Magazine>0)&&FireTrace(bot.Eye,bot.AimPoint,target:occupied)>.999)
                    {
                        if(Rounds){bot.VeilEnd=0;bot.Magazine--;}
                        bot.NextShot=HeatNext(bot.NextShot,Kits["aurora"].Interval);
                        CastAurora(bot,player,bot.Eye,(d-new V(0,0,16)).Unit,false,Kits["aurora"].Damage);
                    }
                }
                else if(Time>=bot.ReactAt&&Time>=bot.NextShot&&Math.Abs(Math.IEEERemainder(desired-bot.Heading,2*Math.PI))<.105)
                {
                    BotBurst(bot,skill,player,occupied,nearest,priorSpeed);
                }
                if(!Scout(bot)&&!Demolition&&Posted(bot))continue;
                bool reposition=Demolition?EvadeAtPost(bot):bot.Role==1||nearest<245||Time-bot.ReactAt<1.35;
                if(!retreat&&evade&&!Siege(bot))
                {
                    motion=BreakLine(bot,target.Value);
                    speed=172;
                }
                else if(!retreat&&!support&&!Siege(bot)&&!Scout(bot)&&nearest<480&&!SecureFlag(bot)&&reposition)
                {
                    // Imperfect intermittent strafing, not a stationary turret.
                    double side=Math.Sin(Time*.9+bot.Id)>0?1:-1;
                    motion=new V(Math.Cos(bot.Heading)*side,-Math.Sin(bot.Heading)*side,0);
                    if(nearest<160)motion-=new V(Math.Sin(bot.Heading),Math.Cos(bot.Heading),0)*.6;
                    if(!Demolition&&bot.Health<RatedHealth(bot,32))motion-=new V(Math.Sin(bot.Heading),Math.Cos(bot.Heading),0);
                    speed=Time<bot.ReactAt?55:110;
                }
                else if(!bot.Resting&&Time>=bot.RepathAt)RequestPath(bot);
            }
            else
            {
                if(think&&!support&&bot.Project==null&&!retreat&&PlanLob(bot,player,true))continue;
                bot.TargetId=0;
                if(!retreat&&Scout(bot)&&StrikeSite(bot,dt))continue;
                bot.SlashTarget=0;
                if(!retreat&&!support&&bot.Project==null&&postsInPlay.Count!=0&&!Scout(bot)&&AttackStation(bot))continue;
                if(AtGoal(bot))
                {
                    // Scan from the assigned position instead of stacking on a teammate.
                    double heading=Demolition?WatchDirection(bot):(bot.Covering>=0?Math.Atan2(bot.CoverFocus.X-bot.Eye.X,bot.CoverFocus.Y-bot.Eye.Y):bot.Watch>=0?Window(bot.Watch).Yaw:(bot.IsCt?-1:1)*Math.PI/2)+Math.Sin(Time*1.6+bot.Id)*.75;
                    bot.Heading+=Compat.Clamp(Math.IEEERemainder(heading-bot.Heading,2*Math.PI),-3*dt,3*dt);
                    continue;
                }
                if(Time>=bot.RepathAt||bot.Waypoint>=bot.Path.Count)RequestPath(bot);
            }
            if(motion.Length<.01)
            {
                if(AtGoal(bot))continue;
                while(bot.Waypoint<bot.Path.Count&&new V(bot.Path[bot.Waypoint].X-bot.Eye.X,bot.Path[bot.Waypoint].Y-bot.Eye.Y,0).Length<14)bot.Waypoint++;
                // Never steer back into the same tower after clearing its flank.
                if(scene.TowerMask!=0||shelterMask!=0)
                    while(bot.Waypoint+1<bot.Path.Count)
                    {
                        var aim=bot.Path[bot.Waypoint];
                        if(Across(aim,bot.Eye)>175||!Fortified(aim))break;
                        bot.Waypoint++;
                    }
                if(bot.Waypoint>=bot.Path.Count){RequestPath(bot);continue;}
                var d=bot.Path[bot.Waypoint]-bot.Eye;motion=new V(d.X,d.Y,0).Unit;
                if(target is null)bot.Heading+=Compat.Clamp(Math.IEEERemainder(Math.Atan2(d.X,d.Y)-bot.Heading,2*Math.PI),-3.5*dt,3.5*dt);
                speed=Math.Min(speed,new V(d.X,d.Y,0).Length/dt);
            }
            WalkBot(bot,player,dt,motion,speed);
        }
    }
    private void WalkBot(Bot bot,Player player,double dt,V motion,double speed)
    {
        // Local steering keeps actors apart; the player also occupies space.
        var separation=Spacing(bot);
        double playerFloor=player.Eye.Z-(player.Crouched?30:64);
        bool nearPlayerFloor=!Dead&&Math.Abs(bot.Eye.Z-64-playerFloor)<60;
        var fromPlayer=new V(bot.Eye.X-player.Eye.X,bot.Eye.Y-player.Eye.Y,0);
        if(nearPlayerFloor&&fromPlayer.Length>1&&fromPlayer.Length<72)
        {
            if(!bot.Enemy&&bot.Project!=null&&bot.Waypoint<bot.Path.Count&&bot.RepathAt-Time<2.8&&
                Across(player.Eye,bot.Path[bot.Waypoint])<40)bot.RepathAt=0;
            separation+=fromPlayer.Unit*(3*(72-fromPlayer.Length)/72);
        }
        // Pure repulsion along a straight queue makes two units walk in lockstep.
        // Steer around the nearer shoulder, keeping right on a head-on tie.
        if(motion.Length>.01&&motion.Dot(separation)<-.17)
        {
            var right=new V(motion.Y,-motion.X,0);
            separation+=right*(separation.Dot(right)<-.05?-1.35:1.35);
        }
        speed*=BotPace(bot);motion=(motion+separation*.7).Unit;
        if(shelterMask!=0)motion=ClearBarricade(bot,motion);
        if(scene.TowerMask!=0)motion=SkirtTower(bot,motion);
        if(postsInPlay.Count!=0)motion=SkirtGun(bot,motion);
        var offset=motion*(speed*dt);
        if(Progression)offset=ScreenStep(bot,offset);
        int steps=Math.Max(1,(int)Math.Ceiling(offset.Length/3));var before=bot.Eye;
        for(int i=0;i<steps;i++)
        {
            var delta=offset*(1.0/steps);
            bool TryMove(V d,out V next,double drop)
            {
                if(!scene.TryWalk(bot.Eye,d,out next,drop)||FootBlocked(bot.Eye,next)||BodyBlocked(bot,next))return false;
                if(!nearPlayerFloor)return true;
                double oldDistance=new V(bot.Eye.X-player.Eye.X,bot.Eye.Y-player.Eye.Y,0).Length;
                double distance=new V(next.X-player.Eye.X,next.Y-player.Eye.Y,0).Length;
                return distance>=40||distance>oldDistance+.001; // Permit escape from an overlapping spawn.
            }
            if(TryMove(delta,out var next,64))bot.Eye=next;
            else
            {
                if(TryMove(new V(delta.X,0,0),out next,32))bot.Eye=next;
                if(TryMove(new V(0,delta.Y,0),out next,32))bot.Eye=next;
            }
        }
        double moved=(bot.Eye-before).Length;
        StepSound(before,bot.Eye,bot.Id,bot.IsCt,bot.Travel,dt,false,veiled:Fade(bot.VeilEnd-Time)>.5,walker:bot);
        bot.Travel+=moved;bot.WalkPhase+=moved/100;bot.Speed=moved/dt;
        if(moved<speed*dt*.15)bot.StuckTime+=dt;else bot.StuckTime=Math.Max(0,bot.StuckTime-dt);
        if(bot.StuckTime>.7||Progression&&Circling(bot,dt))
        {
            bot.MarchTime=0;
            if(Progression&&PassStationaryUnit(bot))return;
            if(Progression)AvoidPassage(bot);
            else if(bot.Waypoint<bot.Path.Count)bot.Avoid.Add(scene.Navigation.Nearest(bot.Path[bot.Waypoint]).Id);
            if(!Demolition&&!bot.FallingBack&&bot.Avoid.Count>=2&&bot.Role!=1)
            {
                bot.Lane=(bot.Lane+1)%4;bot.DecideAt=0;
                if(bot.Stage==3)bot.Goal=Strongholds.Approach(!bot.IsCt);
            }
            bot.StuckTime=0;RequestPath(bot);
        }
    }
    private IEnumerable<ActorView> ActorViews()
    {
        foreach(var b in Bots)
        {
            if(b.Taken||b.Pilot||b.LostInCabin&&!b.Alive)continue;
            double age=b.Alive?0:Math.Max(.001,Time-b.DeadAt);
            // A requisition can wait for influence long after this body has
            // ceased to be a patient. Its last position is not a permanent
            // reservation under a newly built wall or tower.
            if(Progression&&!b.Alive&&age>=b.WaveDelay&&
               (age>30||scene.ConstructionAt(b.Eye)))continue;
            if(!b.Alive&&b.Remains is {} fallen)
            {
                yield return fallen with{Eye=b.Eye,Aid=BotAid(b),Fall=Math.Min(1,age/.6),FallAge=age,
                    Fragment=b.Fragment,Knock=b.Knock,End=b.End,Variant=b.Deaths%4,Job=JobName(b)};
                continue;
            }
            V? careGoal=TreatingPoint(b);
            V? weld=RepairOf(b)?.Service?.Point;
            string shown=VisibleKit(b);
            yield return new(b.Id,b.Eye,b.IsCt,b.WalkPhase,Math.Min(1,age/.6),b.Alive&&b.HitUntil>Time)
            {
                Throw=!b.Alive?default:b==seat?remoteThrow.Lifted?remoteThrow.Pose(Time):default:
                    BotCastPose(b),
                Aid=BotAid(b),Class=SpecialtyOf(b),Medic=Progression&&b.Role==2,CareGoal=careGoal,RepairPoint=weld,
                CareProgress=careGoal!=null?(b.Id==rescuer?aid:b.Treating)/(b.Dressing?DressingDuration:AidSeconds):0,
                Attachments=b.HasArc&&shown==b.WeaponId?Module.Arc:Module.None,
                Launcher=b.Drawn==Counter.Arc,
                Carry=b==seat||!b.Alive?0:Math.Clamp((Time-b.FiredAt-.56)*3,0,1),
                GunMotion=b.Alive&&Time-b.FiredAt<=.53?WeaponMotion.At(Kits[shown],Time,
                    Math.Max(0,1-(Time-b.FiredAt)/Discharge.RecoilTime(Kits[shown]))):default,
                LeftEdge=b.LeftEdge,EdgeTime=Time,EdgeMotion=Scout(b)&&b.Alive&&(b.SlashTarget!=0||Time>=b.SlashAt)?SweepPose(Time-b.SlashAt,0):0,
                Veil=Scout(b)&&b.Alive?Fade(b.VeilEnd-Time):0,Life=(int)Math.Ceiling(b.Health),LifeLimit=MaxLife(b),Job=JobName(b),Engineer=!Demolition&&b.Role==3,WorkPhase=Time*5+b.Id,Working=careGoal!=null||weld!=null||OnSite(b),ProjectPercent=WorkProgress(b),Heading=b.Heading,Speed=b.Speed,Fragment=!b.Alive&&b.Fragment,Kit=Scout(b)||b.RunningBlade?"knife":shown,
                End=b.Alive?EndEffect.None:b.End,Knock=b.Alive?null:b.Knock,Suit=Demolition?0:Scout(b)?3:(int)BotArmor(b),
                FallAge=age,Variant=b.Deaths%4
            };
        }
        if(Dead&&DeathScene.HasBody)yield return DeathScene.Body with
        {Aid=PlayerAid(),FallAge=DeathScene.Elapsed,Variant=Deaths%4,End=playerEnd,Fragment=playerEnd==EndEffect.Burst,
         Kit=lastKit,Suit=lostPlate,Class=lostPlate==3?Specialty.Prism:Specialty.Commander,PodMask=lostPods,PreviewPaint=lostPalette};
    }
    public CombatSnapshot Snapshot()=>new(Time,ActorViews().ToArray(),effects.ToArray(),Weapon,Ammo,reloadEnds>Time?(Time-reloadStart)/Math.Max(.001,reloadEnds-reloadStart):0,Math.Max(0,1-(Time-lastShot)/Discharge.RecoilTime(Weapon)),Discharge.Visible(Weapon,Time-lastShot),Time<hitUntil,Health,Armor,Kills,Menu,Dead,Scoped||TubeZoom>0,Time<noticeUntil?notice.In(Language):DeliveryStatus(),Array.Empty<string>())
    {
        Arm=ArmView(),Turbines=Turbines,Landing=CurrentWave,Slams=Tremors(),CanTransfer=CanTransfer,Transfer=CanTransfer&&careerOpen?transfer:null,
        Career=CareerBook?.View(careerOpen,focusRole,Weapon.Id,focusAlternative)??default,
        BeltGrenades=ThrowSnapshot(localThrow,new(lastEye,lastYaw,lastPitch),Side,grenadeCount,selectedGrenade),
        Thrown=FlyingView(),Mines=MineSnapshot(),ShopGrenade=grenadeShop?browseGrenade:null,ShopUnits=grenadeUnits,
        Streams=streams.ToArray(),HeatResult=heatResult,FlameMetres=flameMetres,
        RocketHit=Time<rocketHit.Until?rocketHit:default,ShotMeters=Time<distanceUntil?shotDistance:0,OutOfReach=Time<distanceUntil&&contact==MossTarget.Range,Contact=contact,GuardHit=guardHit,Deflected=Time<distanceUntil&&deflected,StructureLeft=Time<distanceUntil?structureLeft:-1,Flights=FlightView(),Bursts=bursts.ToArray(),MossFlights=VisibleMoss(),MossSplashes=mossSplashes.ToArray(),MossNotice=mossNotice,
        Drive=DriverState(),Bomb=BombView(),Terminal=Terminal,ShoulderView=UseShoulder,PlayerEye=lastEye,PlayerYaw=mannedPort>=0?PortCamera.Yaw:lastYaw,DamagePulse=Math.Max(0,(damageUntil-Time)/.84),
        DamageFrom=damageSource,Lost=damageTaken,Dealt=dealt,Elimination=Time<killUntil,Change=Time<changeUntil?change:0,
        ArcWait=Math.Max(0,arcReady-Time),ArcMode=arcMode&&(Installed&Module.Arc)!=0,Shift=Math.Clamp((Time-shiftStart)/.5,0,1),Arrivals=arrivals.ToArray(),Trails=trails.ToArray(),Events=events.ToArray(),Hidden=WeaponHidden||Driving,Sprint=Sprinting,HasOrb=HasOrb,Pulse=Pulse,Belt=BeltView(),
        ShotAge=Time-lastShot,ShotIndex=Shots,SpentBrass=Brass(Weapon),EdgeKit=Infiltrator?edgeKit:0,LeftEdge=leftEdge,EdgeMotion=Infiltrator?SweepPose(Time-lastShot-Windup,edgeKit):Weapon.Id=="knife"?Math.Sin(Math.PI*Math.Clamp((Time-lastShot)/.37,0,1)):0,Veil=Veil,VeilSeconds=Math.Max(0,veilEnd-Time),VeilWait=Math.Max(0,veilReady-Time),ShopPointer=shopPointer,DisplayGuns=ShopModels(),Locker=ReadLocker(),CanRecall=CanRecall,PrecisionMenu=Menu==4&&precisionMenu,ModulesOpen=modulesOpen,Tuning=modulesOpen?workbench:default,Modules=Installed,Paid=Purchased,SoundOn=SoundOn,Levels=Levels,VolumeRow=volumeRow,AllyAvailable=Bots.Any(b=>b.Alive&&!b.Enemy&&b!=seat),
        YardNumber=Dead||Driving?0:YardNumberAt(lastEye),Yards=Progression?(MetalYard[])yards.Clone():Array.Empty<MetalYard>(),Wrecks=salvage.ToArray(),
        Limits=Progression?LimitsFor(home):default,OrdersForHQ=home.HQ.Training.ToArray(),ReplaceLosses=home.HQ.ReplaceLosses,
        OpenPositions=Progression?FallenCount(Side<0)+Math.Max(0,Manpower(home)-home.HQ.Additions):0,
        HomeAdditions=home.HQ.Additions,RivalAdditions=rival.HQ.Additions,
        Breaches=breaches,FacilityHealth=shelterMask==0?Array.Empty<int>():(int[])endurance.Clone(),Walls=scene.Shelters,Improved=improved,SentryTips=sentryTips,Grid=Demolition?Array.Empty<EnergyNode>():(EnergyNode[])grid.Clone(),Shelters=shelterMask,Pilot=PilotView(),Pods=pods.ToArray(),Posts=posts.ToArray(),
        Projects=Sites(),Blueprint=PreviewBuild(Language,out _,out _),
        Sight=Demolition?Array.Empty<Recon>():Scouts(Side<0).ToArray(),
        Tools=KitSnapshot(),Wheel=RingView,Projection=projecting?projection:null,ClearPad=clearPad,Calls=CallView(),Incoming=AirView(),Departing=departing.Count==0?Array.Empty<AirPass>():departing.ToArray(),Cruiser=cruiser,Debris=DebrisView(),Snow=scene.Arena.Snow,Sectors=Demolition?Array.Empty<Sector>():sectors.ToArray(),Front=FrontView(),Field=Field,Economy=EconomyView(),OtherVehicles=MotorPool(),BoardingTarget=NearbyChassis(lastEye),Support=SupportView(),
        Language=Language,TeamColorOutlines=TeamColorOutlines,BotCount=BotCount,PendingBotCount=PendingBotCount,MaxBots=MaxBots,InterfaceSize=InterfaceSize,
        MouseSensitivity=MouseSensitivity,LeftHanded=LeftHanded,ShakePercent=ShakePercent,SensitivityEntry=SensitivityEntry,SensitivityError=SensitivityError,LanguageFromSettings=LanguageFromSettings,
        FactoryPass=FactoryTicket(),Badge=medal,Workshop=WorkshopState(),Plan=DeliveryView(),BoardingUnit=awaitingSeat?.Unit??0,BoardingVehicle=awaitingSeat?.VehicleId??0,Fund=Ledger(),Automatic=autoEconomy,EngineerOrders=home.HQ.Engineers,ProductionGoal=home.Order,Expense=home.Expense,CanExchange=CanExchange,AtBase=AtBase,
        Money=Money,Reserve=Reserve,Score=score&&Menu<0,ScorePage=scorePage,WalkPhase=walkPhase,MoveSpeed=moveSpeed,
        Watch=LossOverlay(),NetworkMatch=!LocalChallenge,EnemyHealth=HealthScale,EnemyDamage=DamageScale,EnemyIncome=LocalChallenge?enemyIncome:null,
        Drops=drops.ToArray(),OpponentBonus=OpponentBonus,Difficulty=Difficulty,ZoomLevel=ZoomLevel,Fov=Fov,Spread=BulletSpread,Rounds=Rounds,Round=RoundNumber,Remaining=Remaining,Freeze=FreezeRemaining,RoundResult=RoundResult,TWins=TWins,CtWins=CtWins,MatchComplete=MatchComplete,
        SpectatorMode=(int)Observer.Mode,SpectatorName=Observer.NameIn(Language,Demolition),RestartProgress=Observer.TakeoverProgress,
        Rescue=LinkView(),DeathCamera=ShowingFall,DeathRemaining=DeathScene.Remaining,PlayerTeam=PlayerTeam,
        Owned=(Interceptor?new[]{primary,secondary}:new[]{primary,secondary,"knife"}).Concat(stored).ToArray(),
        Scores=ScoreRows()
    };
}
