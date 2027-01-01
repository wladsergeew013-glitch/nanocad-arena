namespace CadDustLab;

public sealed record DropView(int Id,string Weapon,V Position,double Heading,int Magazine,int Reserve,double PickupAt){ public double Expires {get;init;}=double.PositiveInfinity; }
public sealed record BotSkill(string Name,string EnglishName,double Reaction,double Accuracy,double Pause,int Burst,double Sight,double Turn,double Memory,int Damage);
public enum Team {T,CT}

public sealed partial class Combat
{
    public static readonly BotSkill[] BotSkills={
        new("Лёгкая","Easy",.65,.25,1.2,3,1400,2.8,3,12),
        new("Обычная","Normal",.42,.42,.8,4,1700,4,5,18),
        new("Сложная","Hard",.27,.6,.55,5,1950,5,7,22),
        new("Эксперт","Expert",.19,.75,.35,6,2200,6,9,26)
    };
    public bool Rounds {get;}
    public int Difficulty {get;private set;}
    public int ZoomLevel {get;private set;}
    public double Fov=>TubeZoom>0?90-56*TubeZoom:ZoomLevel==0?90:Mounts.AimFov(Weapon,Installed,ZoomLevel);
    public double MouseScale=>Fov/90*MouseSensitivity/DefaultSensitivity;
    public int RoundNumber {get;private set;}
    public int TWins {get;private set;}
    public int CtWins {get;private set;}
    private UiMessage roundResult=UiMessage.Empty;
    public string RoundResult=>roundResult.In(Language);
    private double freezeEnds,roundEnds,resultEnds,damageUntil;
    public double FreezeRemaining=>Rounds?Math.Max(0,freezeEnds-Time):0;
    public const double RoundDuration=70,WarmupDuration=8,ResultDuration=4;
    public const int StartMoney=4800,OpeningBudget=800;
    public int RoundLimit {get;internal set;}=7;
    public bool SwitchSides {get;internal set;}=true;
    private int WinsToFinish=>RoundLimit/2+1;
    internal const int VestPrice=650,EliminationPay=550;
    private void Credit(Bot? b,int change,string reason)
    {
        if(b==null)Money+=change;
        else b.Wallet+=change;
        if(Demolition&&reviewHost!=null)JournalEvent($"#{b?.Id??0}   {reason}   {change:+0;-0;0}   /   {b?.Wallet??Money}");
    }
    private static void TakeDroppedAmmo(Bot b,DropView pack)
    {
        // A dropped weapon does not transfer the previous owner's fitted magazine.
        var spec=Kits[pack.Weapon];
        b.Magazine=Math.Min(spec.Magazine,pack.Magazine);
        b.ReserveAmmo=Math.Min(spec.Rule.Ammo.Limit,pack.Reserve+pack.Magazine-b.Magazine);
    }
    private static int Stock(WeaponSpec item)=>Math.Min(item.Rule.Ammo.Limit,item.Magazine*2);
    private void Supply(WeaponSpec item)
    {
        string pool=item.Rule.Ammo.Id;
        reserves[pool]=Math.Max(reserves[pool],Stock(item));
    }
    private static int Absorb(int damage,DamageType kind,ref int vest)
    {
        if(vest<=0)return damage;
        vest=Math.Max(0,vest-Balance.GuardLoss(kind,damage));
        return (damage+1)/2;
    }
    private string BuyForRound(Bot actor,bool clear)
    {
        if(!Demolition)return KitFor(actor,0);
        string basic=actor.IsCt?"usp":"glock";
        if(clear)return basic;
        if(actor.Alive&&Kits[actor.WeaponId].Category>1)return actor.WeaponId;
        // A small reserve makes saving for a preferred kit possible after a lost round.
        var pick=Kits[SquadKits[(actor.Id-1)%SquadKits.Length]];
        bool precision=WantsPrecision(actor);
        if(!precision&&pick.Shape=="sniper")pick=Kits["m4a1"];
        if(pick.Price>actor.Wallet)
        {
            if(actor.Id%3==0)return actor.Alive?actor.WeaponId:basic;
            pick=Catalog.Where(w=>w.Category is >=2 and <=4&&w.Price>0&&w.Price<=actor.Wallet-150&&(precision||w.Shape!="sniper"))
                .OrderByDescending(w=>w.Price).FirstOrDefault();
        }
        if(pick==null||actor.Alive&&pick.Id==actor.WeaponId)return actor.Alive?actor.WeaponId:basic;
        Credit(actor,-pick.Price,pick.Name);
        return pick.Id;
    }
    public bool MatchComplete=>Demolition?TWins>=WinsToFinish||CtWins>=WinsToFinish:roundResult!=UiMessage.Empty;
    public double Remaining=>!Demolition?Math.Max(0,(MatchComplete?resultEnds-ResultDuration:Time)-freezeEnds):Rounds?Math.Min(RoundDuration,Math.Max(0,roundEnds-Time)):0;
    public bool CanFight=>!Rounds||(Time>=freezeEnds&&RoundResult.Length==0);
    public bool CanMove=>!AtGun&&!Dead&&!Driving&&!MenuOpen&&CanFight;
    public Spectator Observer {get;}=new();
    private int lostPlate,lostPods;
    private ArmyPaint.Rack? lostPalette;
    public PlayerDeathScene DeathScene {get;}=new();
    public Team PlayerTeam {get;private set;}
    private Team? requestedTeam;
    public void ChangeTeam(Team team,Player player)
    {
        CloseMenu();if(team==PlayerTeam)return;
        if(Driving||landingPlayer){Show("Сначала завершите высадку или покиньте кабину","Finish deployment or leave the vehicle first");return;}
        if(MatchComplete){Show("Матч завершён","Match finished");return;}
        if(RoundNumber==0){PlayerTeam=team;BalanceBots();RestartRound(player);return;}
        ResetMoss();ResetAurora();
        // Faction state outlives its commander. Never reseed the world or refill the
        // player's inventory when they take over the other side.
        if(builder==0){builder=-1;buildSite=null;building=0;}
        foreach(var engineer in Bots)if(engineer.Project?.Directed==true)StopWork(engineer,"смена команды");
        EndFieldCare();ClearOrder();ResetDelivery();CancelCare();ResetCommander();lostKits.Clear();
        EndRun();
        FlushInfantry();infantryDirty=infantrySaveFailed=false;
        ClearLossView();veilEnd=0;if(suit==3)suit=1;PlayerTeam=team;
        ReadInfantryPages();
        (home,rival)=(rival,home);
        RestoreVehiclePresets();
        (TeamCredits,enemyCredits)=(enemyCredits,TeamCredits);
        orbit=driveSpeed=waitUntil=hold=aid=pingUntil=0;
        foreach(var v in rival.Vehicles){v.ReservedUntil=0;v.FactoryWaiting=v.CallCrew=false;if(v.Autonomous)v.Returning=false;}
        if(!home.HQ.AutoCrew)nextSeat=Delivery.Reserve;
        patient=rescuer=0;ClearGroup();
        rally=null;holdRally=airdrop=armored=false;dropPin=null;deployIndex=0;
        cursor=Strongholds.DropAim(Side<0);
        workSector=-1;hint="";damageSource=null;damageUntil=0;
        // Transfer one spare slot, keeping every other bot and its orders in place.
        // Do not unseat a driver, a builder or a network participant.
        bool east=Side<0;
        // Compare opening slots only. A side that paid for two recruits should
        // not lose either of its extra slots when its commander changes sides.
        int Gain(Base b)=>Progression?b.HQ.Additions:0;
        if(Bots.Count(b=>b.IsCt==east)-Gain(home)>Bots.Count(b=>b.IsCt!=east)-Gain(rival))
        {
            var spare=Bots.Where(b=>b.IsCt==east&&b.Project==null&&!b.Pilot&&!EnRoute(b)&&b.Id!=builder&&b!=seat&&
                !b.Taken&&!pods.Any(d=>d.Id==b.Id)&&!Posted(b)&&b.Helping<0)
                .OrderByDescending(b=>b.SquadSlot).ThenByDescending(b=>b.Id).FirstOrDefault();
            if(spare!=null)
            {
                for(int i=0;i<home.Groups.Length;i++)home.Groups[i]&=~Bit(spare);
                spare.IsCt=!east;spare.Streak=0;spare.Stock=default;spare.JoinedUntil=0;ClearTasks(spare);JoinSquad(spare);
                spare.Home=scene.GroundNear((east?scene.TerroristSpawns:scene.CounterSpawns)[4]);
                spare.Eye=spare.Home;spare.Heading=-Side*Math.PI/2;
                spare.Path.Clear();spare.Avoid.Clear();spare.Waypoint=0;spare.DecideAt=0;
            }
        }
        foreach(var b in Bots)
        {
            ConvertHealth(b,b.Enemy?HealthScale:100,b.IsCt!=east?HealthScale:100);
            b.Enemy=b.IsCt!=east;
            b.TargetId=b.Burst=0;b.LastSeen=0;
            if(!b.Pilot&&!EnRoute(b)&&b.Id!=builder)b.DecideAt=0;
        }
        if(!Dead)
        {
            var spawns=east?scene.CounterSpawns:scene.TerroristSpawns;
            player.Place(scene,spawns[Math.Min(4,spawns.Length-1)],east?scene.Arena.East.SpawnYaw:scene.Arena.West.SpawnYaw);
            lastEye=player.Eye;lastYaw=player.Yaw;lastPitch=player.Pitch;lastCrouched=false;
            Scoped=false;handling.Reset();Sprinting=false;
            if(FreezeRemaining<=0&&!Demolition)Materialize(lastEye,east,true);
        }
        else if(!Demolition){playerLoss=LossKind.Transferred;DeathScene.Reset();lostAnchor=BaseSpawn;fallElevation=.55;fallAzimuth=east?-Math.PI/2:Math.PI/2;OpenCommand();}
        else Observer.Begin(player.Camera,Bots);
        if(Demolition){if(armed<0)ResetBomb();else ResetSight();StartOrders();}
        Show("Команда изменена. Матч продолжается","Team changed. Match in progress");
    }
    private V lastEye;
    private double lastYaw;
    private bool lastCrouched;
    private int nextDrop;
    private readonly List<DropView> drops=new();
    private readonly HashSet<int> ownDropsUnderfoot=new();
    public IReadOnlyList<DropView> Drops=>drops;
    public void SetDifficulty(int level){Difficulty=Compat.Clamp(level,0,3);if(LocalChallenge)ControlsChanged?.Invoke();Show("Сложность: "+BotSkills[Difficulty].Name,"Difficulty: "+BotSkills[Difficulty].EnglishName);}
    public void ToggleScope()
    {
        if(Dead||MenuOpen||reloadEnds>Time||WeaponHidden||!CanAim)return;
        int levels=Weapon.Shape=="sniper"?2:1;
        ZoomLevel=levels==0?0:(ZoomLevel+1)%(levels+1);
        if(Weapon.Shape=="sniper"||Weapon.Id=="aug"||(Installed&Mounts.Optics)!=0)Cue(Sound.Snap);
    }
    public void RestartRound(Player player,bool manual=false)
    {
        fieldCare=null;careView=0;escort.Clear();convoyVehicle=null;
        if(manual&&journal!=null)EndRecording();
        if(Progression&&(manual||RoundNumber==0))
        {
            CareerBook?.Begin();restoredByHand=weldedByHand=0;escortAwards=0;
            FlushInfantry();infantryDirty=infantrySaveFailed=false;
            Array.Clear(infantryLoaded,0,2);ReadInfantryPages();
            finishes.Clear();edgeKit=0;
        }
        if(manual&&MatchComplete)
        {
            TWins=CtWins=RoundNumber=Kills=Deaths=Shots=Hits=0;
            foreach(var bot in Bots)bot.Kills=bot.Deaths=0;
        }
        bool swap=Demolition&&SwitchSides&&!manual&&RoundNumber==RoundLimit/2&&RoundNumber>0;
        if(swap)
        {
            PlayerTeam=PlayerTeam==Team.T?Team.CT:Team.T;
            (TWins,CtWins)=(CtWins,TWins);
            int ct=0,west=0;
            foreach(var b in Bots)
            {
                b.IsCt=!b.IsCt;
                int index=b.IsCt?ct++:west++;
                if(!b.Enemy&&index>=4)index++;
                b.Home=(b.IsCt?scene.CounterSpawns:scene.TerroristSpawns)[index];
            }
        }
        bool fresh=manual||RoundNumber==0||swap;
        bool survived=!Dead&&!fresh;
        if(!survived)
        {
            ResetPilot();
            primary="";secondary=PlayerTeam==Team.CT?"usp":"glock";Weapon=Catalog.First(w=>w.Id==secondary);Armor=0;
            foreach(var key in magazines.Keys.ToArray())magazines[key]=0;
            foreach(var key in reserves.Keys.ToArray())reserves[key]=0;
            magazines[secondary]=MagazineCapacity;magazines["knife"]=1;reserves[Weapon.Rule.Ammo.Id]=PlayerTeam==Team.CT?24:40;
        }
        if(fresh)
        {
            if(Demolition&&Rounds)Credit(null,OpeningBudget-Money,swap?"смена сторон":"старт");
            else Money=Progression?0:StartMoney;
        }
        if(Progression&&!survived)
        {
            primary="galil";Weapon=Kits[primary];StartKit();suit=1;licenses=3;Armor=SuitArmor(suit);
            magazines[primary]=MagazineCapacity;reserves[Weapon.Rule.Ammo.Id]=70;
        }
        squadPage=scorePage=0;ClearMarch();
        if(Bots.Count>BotCount)BalanceBots();
        if(Progression)
        {
            foreach(var b in Bots){b.SquadSlot=-1;b.Commission=Troop.Line;b.RequisitionAt=0;b.Rank=b.Template=0;}
            foreach(var b in Bots)JoinSquad(b);
            // A two-bot squad used to wait for a casualty to get its first
            // engineer. Use the same two supply slots as the starting medic.
            if(link==null)
            {
                foreach(bool east in new[]{false,true})
                    if(Bots.Count(b=>b.IsCt==east)==2)
                        Bots.First(b=>b.IsCt==east&&b.SquadSlot==1).Role=3;
            }
        }
        int kept=Demolition&&survived?grenadeCount:0;
        ResetEquipment(manual||swap);
        if(kept>1)grenadeCount=kept;
        Health=LifeLimit;Scoped=false;CloseMenu();reloadEnds=0;lastShot=-100;spentCases.Clear();hitUntil=0;ResetMoss();ResetAurora();effects.Clear();drops.Clear();ownDropsUnderfoot.Clear();
        freezeEnds=Time+WarmupDuration;roundEnds=freezeEnds+RoundDuration;resultEnds=0;roundResult=UiMessage.Empty;
        if(RoundNumber==0||!manual)RoundNumber++;
        Terminal=new((RoundNumber-1)%2,0,0,Occupancy.Empty);
        ResetBomb();ResetCalls();debris.Clear();
        damageUntil=0;
        aiAccumulator=0;handling.Reset();
        nextShot=freezeEnds;ClearLossView();Observer.Reset();DeathScene.Reset();requestedTeam=null;requestedBotCount=null;
        var playerSpawns=PlayerTeam==Team.CT?scene.CounterSpawns:scene.TerroristSpawns;
        double yaw=PlayerTeam==Team.CT?scene.Arena.East.SpawnYaw:scene.Arena.West.SpawnYaw;
        player.Place(scene,playerSpawns[Math.Min(4,playerSpawns.Length-1)],yaw);
        lastEye=player.Eye;lastYaw=player.Yaw;lastPitch=player.Pitch;lastCrouched=false;shotSpeed=0;shotGrounded=true;shotCrouched=false;
        foreach(var bot in Bots)
        {
            if(fresh&&Demolition)Credit(bot,Money-bot.Wallet,swap?"смена сторон":"старт");
            if(!Demolition)bot.Wallet=0;
            bool keep=Demolition&&!fresh&&bot.Alive;
            int retained=keep?bot.Charges:0;
            if(!keep)bot.Vest=0;
            string choice=BuyForRound(bot,fresh);
            int spare=keep&&choice==bot.WeaponId?bot.ReserveAmmo:0;
            bot.WeaponId=choice;
            if(Demolition&&!fresh&&bot.Vest<40&&bot.Wallet>=VestPrice&&Kits[choice].Category>1)
            {Credit(bot,-VestPrice,"броня");bot.Vest=100;}
            bot.JoinedUntil=0;bot.Streak=0;bot.Stock=default;bot.ScavengeAt=bot.SupplyAfter=bot.RequestAfter=bot.NextCallAt=bot.NextStrikeAt=0;bot.Rank=bot.Template=0;bot.Pilot=bot.CrewKit=false;
            bot.DisruptedUntil=0;bot.VeilReady=bot.VeilEnd=0;bot.Loss=default;bot.Remains=null;bot.LostInCabin=false;bot.Taken=false;bot.Fragment=false;bot.End=EndEffect.None;bot.Eye=bot.Home;bot.Health=MaxLife(bot);bot.DeadAt=-1;if(Progression)bot.Vest=SuitArmor((int)BotArmor(bot));bot.HitUntil=bot.NextCare=bot.BandageAt=0;bot.WalkPhase=0;bot.Speed=0;
            bot.Path.Clear();bot.Waypoint=0;bot.TargetId=0;bot.Burst=0;bot.LastSeen=0;bot.RepathAt=freezeEnds;bot.StuckTime=0;bot.Avoid.Clear();
            bot.NextShot=freezeEnds+.5;
            AssignTask(bot);
            if(Progression)SupplyExplosives(bot,Deployed(bot),BaseFor(bot.IsCt).Mask);
            else
            {
                SupplyExplosives(bot,Troop.Line,0);
                if(Demolition)
                {
                    // Both sides receive the same opening belt. Only extra
                    // charges cost money, just like the human's shop.
                    bot.Charges=Math.Max(1,retained);
                    if(!fresh&&bot.Charges<2&&bot.Wallet>=Payloads.CreditPrice+100&&bot.Id%3!=0)
                    {Credit(bot,-Payloads.CreditPrice,"граната");bot.Charges++;}
                }
            }
            Restock(bot);
            if(Demolition)bot.ReserveAmmo=Math.Max(spare,Stock(Kits[choice]));
            bot.Heading=bot.IsCt?-Math.PI/2:Math.PI/2;
        }
        StartOrders();
        if(swap)Show("Смена сторон   /   "+(Side>0?"Атака":"Защита"),"Sides switched   /   "+(Side>0?"Attack":"Defense"));
        else if(Demolition)Show(Side>0?"Заложите бомбу на A или B":"Защитите A и B",Side>0?"Plant at A or B":"Defend A and B");
        else Show("M   Карта    /    B • V   Техника    /    H   Настройки","M   Map   /   B • V   Vehicles   /   H   Settings");
    }
    private EndEffect playerEnd;
    private static EndEffect FinishEffect(string? shape)=>shape switch
    {
        "rocket"=>EndEffect.Burst, "vapor"=>EndEffect.Mist, "acid"=>EndEffect.Acid, "flare"=>EndEffect.Heat, _=>EndEffect.None
    };
    public void HurtPlayer(double damage,Player player,V? from=null,DamageType kind=DamageType.Standard,
        EndEffect ending=EndEffect.None,Bot? shooter=null)
    {
        if(Dead)return;
        if(damage<=0)return;
        damage=FirePower(damage,shooter);
        if(Driving)
        {
            damageSource=from;
            HitUnit(home,damage*Balance.Factor(kind,Balance.Chassis(home.Unit)),false);
            return;
        }
        if(chair!=null&&from is V origin&&Covered(0,origin,damage,false))return;
        damageUntil=Time+.84;
        damageSource=from;
        int previous=Health;
        int shieldBefore=Armor;
        int taken;
        if(Demolition)
        {
            int vest=Armor;taken=Absorb((int)Math.Ceiling(damage),kind,ref vest);Armor=vest;
        }
        else
        {
            int shield=Armor;
            taken=Balance.InfantryHit(damage,kind,suit switch{2=>Plating.Heavy,1=>Plating.Medium,_=>Plating.Light},ref shield);
            Armor=shield;boosterAt=Time+5;
        }
        ReportDamage(shieldBefore,taken);
        Health=Math.Max(0,Health-taken);damageTaken=previous-Health;
        if(!Dead)return;
        if(Throwing)WorkHand(localThrow,player,null,player,false,false);
        lostPlate=suit;lostPods=Turbines.Modules;lostPalette=ArmyPaint.Active;
        ClearPatient(0);StartObservation(player);ResetFieldCall();playerLoss=Injury(ending);LogLoss(0,Side<0,playerLoss);lostKits.Clear();lastKit=Weapon.Id;
        thrusting=false;holdLift=0;veilEnd=0;playerEnd=ending;patient=rescuer=0;aid=0;
        NoteLoss(Side<0,player.Eye);
        dropPin=null;deployIndex=0;deployRequested=landingPlayer=false;awaitDeployment=!Demolition;Deaths++;WeaponHidden=false;Sprinting=false;deadAt=Time;playerWave=Wave(Side);Scoped=false;CloseMenu();reloadEnds=0;player.StopMotion();handling.Reset();
        EndRun();
        if(ending!=EndEffect.Mist)MarkGround(player.Eye,PlayerTeam==Team.CT);
        else Cue(Sound.Evaporate);
        if(Demolition||PlayerTeam==Team.T)
        {
            while(stored.Count>0)
            {
                if(primary.Length>0)DropOwned(primary,player.Eye,player.Yaw,0);
                primary=stored[0];stored.RemoveAt(0);
            }
            foreach(string id in new[]{primary,secondary})if(id.Length>0)DropOwned(id,player.Eye,player.Yaw,0);
        }
        Weapon=Catalog.First(w=>w.Id=="knife");DeathScene.Begin(scene,player,PlayerTeam);if(Demolition)Observer.Begin(player.Camera,Bots);
    }
    private void AddDrop(string id,V eye,double yaw,int magazine,int reserve,double delay)
    {
        if(id=="knife")return;
        V ground=scene.DropGround(eye,yaw);
        if(drops.Count>=40){ownDropsUnderfoot.Remove(drops[0].Id);drops.RemoveAt(0);}
        drops.Add(new(++nextDrop,id,ground,yaw,magazine,reserve,Time+delay){Expires=Time+30});
    }
    private void DropOwned(string id,V eye,double yaw,double delay)
    {
        if(id=="knife"||!Owns(id))return;
        var spec=Catalog.First(w=>w.Id==id);string other=id==primary?secondary:primary;
        bool shared=(other.Length>0&&Kits[other].Rule.Ammo.Id==spec.Rule.Ammo.Id)||stored.Any(stash=>Kits[stash].Rule.Ammo.Id==spec.Rule.Ammo.Id);
        int spare=shared?0:ReserveFor(spec);
        if(Demolition||PlayerTeam==Team.T)
        {
            AddDrop(id,eye,yaw,magazines[id],spare,delay);
            if(Dead&&Progression)lostKits.Add(nextDrop);
        }
        if(!shared)reserves[spec.Rule.Ammo.Id]=0;magazines[id]=0;
        if(id==primary)primary="";if(id==secondary)secondary="";
    }
    public bool DropCurrent()
    {
        if(Dead||WeaponHidden||Weapon.Shape=="knife"||MenuOpen)return false;
        if(!Demolition&&PlayerTeam==Team.CT)
        {
            if(Weapon.Category!=5||Interceptor&&secondary.Length==0&&stored.Count==0){Show("Орудие встроено в платформу","Integrated into platform");return false;}
            Show("Тяжёлый модуль отключён","Heavy module detached");
        }
        Unissue(Weapon.Id);
        DropOwned(Weapon.Id,lastEye,lastYaw,1.2);
        if(Demolition||PlayerTeam==Team.T)ownDropsUnderfoot.Add(nextDrop);
        if(primary.Length==0&&stored.Count>0){primary=stored[0];stored.RemoveAt(0);}
        string id=primary.Length>0?primary:secondary.Length>0?secondary:"knife";
        Equip(Catalog.First(w=>w.Id==id),false);return true;
    }
    internal void Scavenge(Bot b)
    {
        b.ScavengeAt=Time+.45;
        if(!b.Alive||b.Pilot||b==seat||!Demolition&&(b.IsCt||!Progression))return;
        var foot=b.Eye-new V(0,0,64);
        int Worth(string id)=>Demolition?Kits[id].Price:UnlockXP(id);
        int score=b.Magazine+b.ReserveAmmo==0?-1:Worth(b.WeaponId);
        DropView? pick=null;
        foreach(var item in drops)
        {
            if(item.PickupAt>Time||item.Expires<=Time||item.Magazine+item.Reserve==0||
                (item.Position-foot).Length>78||!Demolition&&Kits[item.Weapon].Category==5&&!(BotArmor(b)==Plating.Heavy||!b.IsCt&&BotArmor(b)==Plating.Medium))continue;
            if(Kits[item.Weapon].Shape=="sniper"&&!WantsPrecision(b))continue;
            int value=Worth(item.Weapon);
            if(value<=score||scene.Trace(b.Eye,item.Position+new V(0,0,8))<.999)continue;
            pick=item;score=value;
        }
        if(pick==null)return;
        JournalEvent($"#{b.Id}   Подбор   /   {Kits[pick.Weapon].Name}");
        drops.Remove(pick);ownDropsUnderfoot.Remove(pick.Id);
        if(Demolition&&b.WeaponId!=pick.Weapon)AddDrop(b.WeaponId,b.Eye,b.Heading,b.Magazine,b.ReserveAmmo,.6);
        b.WeaponId=pick.Weapon;TakeDroppedAmmo(b,pick);
        b.ReloadUntil=0;b.NextShot=Math.Max(Time+(Demolition?SwitchDelay:.4),b.NextShot);
    }
    public bool PickupNearby(bool replace,bool autoEquip=true,DropView? focused=null)
    {
        if(Dead||MenuOpen)return false;
        var foot=lastEye-new V(0,0,lastCrouched?30:64);
        foreach(var drop in focused==null?drops.OrderBy(d=>(d.Position-foot).Length).ToArray():new[]{focused})
        {
            if((drop.Position-foot).Length>(focused==null?42:122)){ownDropsUnderfoot.Remove(drop.Id);continue;}
            if(Time<drop.PickupAt||(!replace&&ownDropsUnderfoot.Contains(drop.Id))||scene.Trace(lastEye,drop.Position+new V(0,0,10))<.999)continue;
            var spec=Catalog.First(w=>w.Id==drop.Weapon);string occupied=spec.Category==1?secondary:primary;
            if(!Demolition&&PlayerTeam==Team.CT){if(replace)Show("Несовместимо с платформой","Incompatible with chassis");return false;}
            if(!Fits(spec,replace))continue;
            if(occupied.Length>0&&!replace)continue;
            if(Owns(drop.Weapon)){Show("Эта модель уже у вас","Already equipped");continue;}
            if(occupied.Length>0)StowOrDrop(spec);
            Repack(spec,drop.Magazine);reserves[spec.Rule.Ammo.Id]=Math.Min(spec.Rule.Ammo.Limit,ReserveFor(spec)+drop.Reserve);
            Acquire(spec);if(autoEquip)Equip(spec,false);drops.Remove(drop);ownDropsUnderfoot.Remove(drop.Id);Show("Подобрано: "+spec.Name,"Picked up "+spec.Name);return true;
        }
        return false;
    }
    internal bool ShowingFall=>FieldCamera.HasValue||DeathScene.Active||Progression&&Dead&&DeathScene.HasBody&&!landingPlayer;
    public CameraPose RenderCamera(Player player)=>PlayingFilm?FilmCamera():Inbound is {} pod?pod.Inside(Time):Driving?chase:Dead?(ShowingFall?FieldCamera??DeathScene.Camera:Rounds&&Demolition?Observer.Camera:player.Camera):mannedPort>=0?PortCamera:UseShoulder?shoulder!.Value:handling.Aim(player.Camera);
}

public enum SpectatorMode {Chase,Free,Plan}
public sealed class Spectator
{
    public SpectatorMode Mode {get;private set;}
    public CameraPose Camera {get;private set;}
    private bool targetIsCt,hasObserved;
    public string TargetName=>NameIn(UiLanguage.Russian);
    internal string NameIn(UiLanguage language,bool bomb=false)=>targetId!=0?bomb?(targetIsCt?"CT ":"T ")+targetId.ToString("00"):language.BotName(targetIsCt,targetId):
        hasObserved?language.Pick("Нет живых игроков","No players alive"):"";
    public int TargetId=>targetId;
    public double TakeoverProgress=>Compat.Clamp(spaceTime/.65,0,1);
    private int targetId;
    private double yaw,pitch,spaceTime;
    private bool spaceDown,fireDown,aimDown,waitSpaceUp;
    public void Reset(){Mode=SpectatorMode.Chase;spaceTime=0;spaceDown=false;waitSpaceUp=true;targetId=0;hasObserved=false;fireDown=false;aimDown=false;}
    public void Begin(CameraPose camera,List<Combat.Bot> bots){Reset();Camera=camera;yaw=camera.Yaw;pitch=.15;Choose(bots,1);if(bots.FirstOrDefault(b=>b.Alive&&!b.Enemy) is {} ally){targetId=ally.Id;targetIsCt=ally.IsCt;}}
    private void Choose(List<Combat.Bot> bots,int direction)
    {
        hasObserved=true;
        var alive=bots.Where(b=>b.Alive).ToArray();if(alive.Length==0){targetId=0;return;}
        int index=Array.FindIndex(alive,b=>b.Id==targetId);index=(index+direction+alive.Length)%alive.Length;
        targetId=alive[index].Id;targetIsCt=alive[index].IsCt;
    }
    public bool Step(Scene scene,List<Combat.Bot> bots,Player player,double dt,GameInput input,bool allowViewChange=true)
    {
        bool space=input.SpaceHeld||input.Jump;
        if(waitSpaceUp){if(!space)waitSpaceUp=false;space=false;}
        if(space){spaceTime+=dt;spaceDown=true;if(spaceTime>=.65){spaceTime=0;spaceDown=false;waitSpaceUp=true;return true;}}
        else if(spaceDown){if(allowViewChange)Mode=(SpectatorMode)(((int)Mode+1)%3);spaceDown=false;spaceTime=0;}
        if(!allowViewChange){fireDown=input.Fire;aimDown=input.Aim;return false;}
        if(input.Fire&&!fireDown)Choose(bots,1);if(input.Aim&&!aimDown)Choose(bots,-1);
        fireDown=input.Fire;aimDown=input.Aim;
        if(!bots.Any(b=>b.Id==targetId&&b.Alive))Choose(bots,1);
        yaw=Math.IEEERemainder(yaw+input.Dx*.0024,Math.PI*2);pitch=Compat.Clamp(pitch-input.Dy*.0024,-1.3,1.3);
        var forward=new V(Math.Sin(yaw)*Math.Cos(pitch),Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(pitch));var right=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        if(Mode==SpectatorMode.Free)
        {
            var move=forward*input.Forward+right*input.Strafe-new V(0,0,input.Duck?1:0);
            Camera=new(Camera.Eye+move*(dt*(input.Walk?140:420)/Math.Max(1,move.Length)),yaw,pitch);
        }
        else if(bots.FirstOrDefault(b=>b.Id==targetId&&b.Alive) is { } target)
        {
            var anchor=target.Eye+new V(0,0,12);var destination=anchor-forward*125+new V(0,0,30);
            double trace=scene.Trace(anchor,destination);var eye=anchor+(destination-anchor)*Math.Max(.05,trace-.04);
            var look=(anchor-eye).Unit;Camera=new(eye,Math.Atan2(look.X,look.Y),Math.Asin(look.Z));
        }
        return false;
    }
}
