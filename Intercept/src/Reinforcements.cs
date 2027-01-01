namespace CadDustLab;

public readonly record struct Reinforcements(V? Factory,int Hull,V? Capsule,double Landing,double Cooldown,
    int Patient,double Progress,double Respawn)
{
    public AidView Self {get;init;}=default;
}
public readonly record struct Arrival(V Eye,double Start,bool East,bool Local);
public sealed partial record CombatSnapshot
{
    public Reinforcements Support {get;init;}
    public Arrival[] Arrivals {get;init;}=Array.Empty<Arrival>();
}

public sealed partial class Combat
{
    private readonly List<Arrival> arrivals=new();
    private double nextWarpSound;
    private void Materialize(V p,bool east,bool local)
    {
        arrivals.Add(new(p,Time,east,local));
        if(local)Cue(Sound.Warp);
        else if(Time>=nextWarpSound&&(p-lastEye).Length<430)
        {
            WorldSound(Sound.Warp,p,false,.71f);nextWarpSound=Time+.45;
        }
    }
    private V? factory;
    private double aid,playerWave=10;
    private int factoryHull,patient,rescuer;
    internal const int FactoryCost=1000;
    private Reinforcements SupportView()
    {
        if(Demolition)return default;
        DropPod? pod=pods.Count>0?pods[0]:null;
        return new(factory,factoryHull,pod?.Position,Math.Max(0,(pod?.Arrival??0)-Time),Math.Max(0,Ready(0)-Time),patient,aid/2,Dead?Math.Max(0,playerWave-Time+deadAt):0){Self=PlayerAid()};
    }
    private void ResetSupport()
    {
        CancelCare();playerLoss=default;lostKits.Clear();scanCareAt=0;
        foreach(var b in Bots)b.NextCare=0;
        stockedAt=0;arrivals.Clear();nextWarpSound=0;crates.Clear();dropPin=null;deployIndex=0;hold=0;hint="";Array.Clear(pointZap);
        awaitDeployment=landingPlayer=deployRequested=false;factoryReady=building=0;Array.Clear(toolReady,0,toolReady.Length);builder=-1;buildSite=null;
        pods.Clear();podReady.Clear();posts.Clear();factory=null;factoryHull=patient=rescuer=0;aid=0;
    }
    private void Deploy(bool machine,V mark,bool local)
    {
        void Note(string ru,string en){if(local)Show(ru,en);}
        if(!CanFight||Demolition){Note("Дождитесь начала боя","Wait for combat");return;}
        if(!machine){RequestPod(mark,local);return;}
        if(factory!=null){Note("Мини-завод уже работает","Already deployed");return;}
        if((local?TeamCredits:enemyCredits)<FactoryCost){Note("Нужно 1000 влияния","Need 1000 influence");return;}
        var point=scene.Navigation.Nearest(mark).Closest(mark);
        if(Math.Abs(point.X-mark.X)>18||Math.Abs(point.Y-mark.Y)>18||!scene.CanOccupy(point)||
            !scene.TryWalk(point,new V(),out var spot,32)||(spot-Strongholds.Position(false)).Length<420||
            scene.Navigation.Path(spot,Strongholds.Approach(true)).Count==0)
        {Note("Выберите свободную площадку вдали от базы врага","Pick open ground away from the rival base");return;}
        if(!StartFactory(spot,local))return;
        Note(builder==0?"Стойте рядом 8 секунд":"Механик направлен на стройку",builder==0?"Stay for 8 seconds":"Builder dispatched");
        if(local&&!planning){CloseMenu();Cue(Sound.Order);}
    }
    private void HitFactory(double damage)
    {
        if(factory==null)return;
        factoryHull=Math.Max(0,factoryHull-(int)Math.Ceiling(damage));
        if(factoryHull==0){Rubble(factory.Value-new V(0,0,64),StructureSite.Plant,Purchase.Transit,true);factory=null;factoryReady=Time+32;Show("Мини-завод разрушен","Assembly plant lost");}
    }
    private bool AttackFactory(Bot b)
    {
        if(b.IsCt||factory is not {} spot)return false;
        var center=spot-new V(0,0,30);
        if((b.Eye-center).Length>Math.Min(390,Discharge.Engage(Kits[b.WeaponId]))||FireTrace(b.Eye,center)<.999)return false;
        b.Heading=Math.Atan2(spot.X-b.Eye.X,spot.Y-b.Eye.Y);
        if(Time>=b.NextShot)
        {
            b.NextShot=Time+.5;
            StructureShot(b,center);
            HitFactory(10);
        }
        return true;
    }
    private V? FreeExit(V origin,bool forPod=false,bool final=false)
    {
        int first=0;
        if(forPod&&Side>0&&!Dead&&Across(origin,lastEye)<420)
        {
            var delta=lastEye-origin;
            first=Math.Abs(delta.X)>Math.Abs(delta.Y)?delta.X>0?0:2:delta.Y>0?3:1;
        }
        double radius=forPod?CapsuleHull.Exit:scene.InTower(origin)?112:49;
        for(int i=0;i<(forPod?4:8);i++)
        {
            var d=forPod?CapsuleHull.Axis((first+i)%4)*radius:new V(radius*Math.Cos(i*Math.PI/4),radius*Math.Sin(i*Math.PI/4),0);
            if(!scene.TryWalk(origin,d,out var p,40)||scene.Trace(origin,p)<.999||
               (NearCommander(p)&&Across(lastEye,p)<38))continue;
            bool free=true;
            foreach(var b in Bots)if(b.Alive&&SameLevel(p,false,b.Eye,b==seat&&peerBody?.Crouched==true)&&Across(b.Eye,p)<38){free=false;break;}
            if(free&&!FootBlocked(p,p)&&(!forPod||(final||!BlockedLanding(p))&&RampClear(origin,p)))return p;
        }
        return null;
    }
    private void ReturnBot(Bot b,V spot,bool help,bool fromPod=false)
    {
        ClearPatient(b.Id);b.Loss=default;b.BandageAt=0;
        if(!help)ClearTasks(b);
        if(Progression)b.Vest=help?0:SuitArmor((int)BotArmor(b));
        b.SlashTarget=0;b.SlashAt=-100;
        b.DisruptedUntil=0;b.VeilEnd=0;b.LostInCabin=false;b.Health=help?RatedHealth(b,50):MaxLife(b);b.DeadAt=-1;b.Eye=spot;
        if(help)
        {
            // Recover only an unclaimed drop. A picked-up kit stays with its new owner.
            var pack=drops.FirstOrDefault(d=>d.Id==b.DroppedPackage);
            if(b.IsCt){b.ReloadUntil=0;}
            else if(pack!=null)
            {
                drops.Remove(pack);TakeDroppedAmmo(b,pack);b.ReloadUntil=0;
            }
            else {b.WeaponId="arc";Restock(b);}
        }
        else {b.WeaponId=KitFor(b,BaseFor(b.IsCt).Mask);Restock(b);}
        b.Preparing=false;b.ReleasedAt=-100;b.ThreatId=0;b.RetreatUntil=0;b.LastKnown=default;b.LastSeen=-100;
        b.NextShot=Time+.6;
        b.TargetId=b.Waypoint=b.Burst=0;b.Path.Clear();b.Avoid.Clear();b.RepathAt=Time;b.Fragment=false;b.End=EndEffect.None;
        b.StationRetry=0;
        if(!help&&!fromPod)Materialize(spot,b.IsCt,false);
        AssignTask(b);
        if(b==seat)peerBody=null;
    }
    private void ReturnPlayer(Player player,V spot,bool help,bool inCabin=false)
    {
        player.Place(scene,spot,Side*Math.PI/2);lastEye=player.Eye;lastYaw=player.Yaw;
        dropPin=null;landingPlayer=awaitDeployment=deployRequested=false;
        ClearPatient(0);ResetFieldCall();casualtyCamera=null;playerLoss=default;
        ResetTurbines(!help);Health=help?50:100;Armor=help?0:SuitArmor(suit);DeathScene.Reset();Observer.Reset();CloseMenu();
        if(!help)grenadeCount=1;
        string kitNote=CompleteInventory(help);
        if(help)RecoverCarriedKit();
        else
        {
            SupplyKit();
            if(secondary.Length==0)secondary=Side>0?"glock":"usp";
            foreach(string id in stored.Concat(new[]{primary,secondary}))
            {
                if(id.Length==0)continue;
                var kit=Kits[id];magazines[id]=CapacityFor(kit);
                var ammo=kit.Rule.Ammo;
                reserves[ammo.Id]=Math.Max(reserves[ammo.Id],Math.Min(ammo.Limit,kit.Magazine*2));
            }
        }
        lostKits.Clear();
        var equip=Infiltrator?"knife":help&&Owns(lastKit)?lastKit:
            !help&&nextWeapon.Length!=0&&Owns(nextWeapon)?nextWeapon:
            primary.Length>0?primary:secondary.Length>0?secondary:"knife";
        if(Interceptor&&equip=="knife")equip=RangedKit();
        veilEnd=0;Equip(Kits[equip],false);
        damageUntil=hitUntil=killUntil=0;damageSource=null;deadAt=-1;
        patient=rescuer=0;aid=0;if(!help&&!inCabin)Materialize(player.Eye,Side<0,true);else if(help)Cue(Sound.Order);
        if(kitNote.Length!=0){Show(kitNote,kitNote);return;}
        Show(help?"Союзник вернул вас в бой":"Вы снова в строю",help?"Ally revived you":"Reinforcements ready");
    }
    private void SupportTick(Player player,double dt,bool held)
    {
        arrivals.RemoveAll(w=>Time-w.Start>.84);
        PodTick(player);
        if(Dead&&awaitDeployment&&!landingPlayer&&!MatchComplete&&Time-deadAt>1.3&&!MenuOpen)OpenCommand();
        if(Dead&&deployRequested)DeployPlayer(player);
        ManualCare(player,dt,held);
        if(Time>=scanCareAt)
        {
            scanCareAt=Time+.25;
            FindResponder();
            DispatchCare();
            DispatchLiving();
        }
        ConfirmMedic();
    }
}
