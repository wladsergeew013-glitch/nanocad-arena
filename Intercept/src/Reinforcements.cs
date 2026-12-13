namespace CadDustLab;

public readonly record struct Reinforcements(V? Factory,int Hull,V? Capsule,double Landing,double Cooldown,
    int Patient,double Progress,double Respawn);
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
        if(local||Time>=nextWarpSound&&(p-lastEye).Length<430)
        {
            Cue(Sound.Warp);nextWarpSound=Time+.45;
        }
    }
    private V? factory;
    private double aid,playerWave=10;
    private int factoryHull,patient,rescuer;
    private const int FactoryCost=1000;
    private Reinforcements SupportView()
    {
        if(Demolition)return default;
        DropPod? pod=pods.Count>0?pods[0]:null;
        return new(factory,factoryHull,pod?.Position,Math.Max(0,(pod?.Arrival??0)-Time),Math.Max(0,Ready(0)-Time),patient,aid/2,Dead?Math.Max(0,playerWave-Time+deadAt):0);
    }
    private void ResetSupport()
    {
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
        Note(builder==0?"Стойте рядом 5 секунд":"Механик направлен на стройку",builder==0?"Stay for 5 seconds":"Builder dispatched");
        if(local&&!planning){CloseMenu();Cue(Sound.Order);}
    }
    private void HitFactory(double damage)
    {
        if(factory==null)return;
        factoryHull=Math.Max(0,factoryHull-(int)Math.Ceiling(damage));
        if(factoryHull==0){Rubble(factory.Value-new V(0,0,64),18);factory=null;factoryReady=Time+32;Cue(Sound.Pulse);Show("Мини-завод разрушен","Assembly plant lost");}
    }
    private bool AttackFactory(Bot b)
    {
        if(b.IsCt||factory is not {} spot)return false;
        var center=spot-new V(0,0,30);
        if((b.Eye-center).Length>390||scene.Trace(b.Eye,center)<.999)return false;
        b.Heading=Math.Atan2(spot.X-b.Eye.X,spot.Y-b.Eye.Y);
        if(Time>=b.NextShot)
        {
            b.NextShot=Time+.5;
            TraceLight(b.Eye-new V(0,0,10),center,0xF9B868,true);
            HitFactory(10);
        }
        return true;
    }
    private V? FreeExit(V origin,bool forPod=false)
    {
        double radius=scene.InTower(origin)?112:49;
        for(int i=0;i<8;i++)
        {
            var d=new V(radius*Math.Cos(i*Math.PI/4),radius*Math.Sin(i*Math.PI/4),0);
            if(!scene.TryWalk(origin,d,out var p,40)||scene.Trace(origin,p)<.999||
               (!Dead&&(lastEye-p).Length<38))continue;
            bool free=true;
            foreach(var b in Bots)if(b.Alive&&(b.Eye-p).Length<38){free=false;break;}
            if(free&&(!forPod||!BlockedLanding(p)))return p;
        }
        return null;
    }
    private V ExitFor(bool machine,V fallback)
    {
        if(machine&&factory is {} plant&&!Threat(plant,true,190)&&FreeExit(plant) is {} p)return p;
        if(!machine)
            for(int i=sectors.Length-1;i>=0;i--)
                if(SafeSector(i,false)&&FreeExit(sectors[i].Center) is {} exit)return exit;
        return FreeExit(fallback)??fallback;
    }
    private void ReturnBot(Bot b,V spot,bool help)
    {
        b.VeilEnd=0;b.LostInCabin=false;b.Health=help?50:100+BaseFor(b.IsCt).Gear*10;b.DeadAt=-1;b.Eye=spot;
        if(help)
        {
            // Recover only an unclaimed drop. A picked-up kit stays with its new owner.
            var pack=drops.FirstOrDefault(d=>d.Id==b.DroppedPackage);
            if(b.IsCt){b.ReloadUntil=0;}
            else if(pack!=null)
            {
                drops.Remove(pack);b.Magazine=pack.Magazine;b.ReserveAmmo=pack.Reserve;b.ReloadUntil=0;
            }
            else {b.WeaponId="arc";Restock(b);}
        }
        else {b.WeaponId=KitFor(b,BaseFor(b.IsCt).Mask);Restock(b);}
        b.NextShot=Time+.6;
        b.TargetId=b.Waypoint=b.Burst=0;b.Path.Clear();b.Avoid.Clear();b.RepathAt=Time;b.Fragment=false;b.End=EndEffect.None;
        if(!help)Materialize(spot,b.IsCt,false);
        AssignTask(b);
        if(b==seat)peerBody=null;
    }
    private void ReturnPlayer(Player player,V spot,bool help,bool inCabin=false)
    {
        if(!inCabin)CancelSeat();
        player.Place(scene,spot,Side*Math.PI/2);lastEye=player.Eye;lastYaw=player.Yaw;
        dropPin=null;landingPlayer=awaitDeployment=deployRequested=false;
        Health=help?50:100;Armor=help?0:SuitArmor(suit);HasOrb=true;DeathScene.Reset();Observer.Reset();CloseMenu();
        if(!help&&primary.Length==0&&Side>0)primary="galil";
        if(secondary.Length==0)secondary=Side>0?"glock":"usp";
        foreach(string id in stored.Concat(new[]{primary,secondary}))
        {
            if(id.Length==0)continue;
            var kit=Kits[id];magazines[id]=kit.Magazine;
            var ammo=kit.Rule.Ammo;
            reserves[ammo.Id]=Math.Max(reserves[ammo.Id],Math.Min(ammo.Limit,kit.Magazine*2));
        }
        veilEnd=0;Equip(Kits[Infiltrator?"knife":primary.Length>0?primary:secondary],false);
        damageUntil=hitUntil=killUntil=0;damageSource=null;deadAt=-1;
        patient=rescuer=0;aid=0;if(!help&&!inCabin)Materialize(player.Eye,Side<0,true);else if(help)Cue(Sound.Order);
        Show(help?"Союзник вернул вас в бой":"Вы снова в строю",help?"Ally revived you":"Reinforcements ready");
    }
    private void SupportTick(Player player,double dt,bool held)
    {
        arrivals.RemoveAll(w=>Time-w.Start>.84);
        PodTick(player);
        if(Dead&&!landingPlayer&&!MatchComplete&&Time-deadAt>1.3&&!MenuOpen)
        {awaitDeployment=false;OpenCommand();}
        if(Dead&&deployRequested)DeployPlayer(player);
        if(Driving){patient=rescuer=0;aid=0;return;}
        // Deployment opens before a two-second revive can finish. Accept the
        // held key here, but never borrow E from orders, a shop or a garage.
        bool request=Dead&&MapOpen&&!fundOpen&&!treeOpen&&!garageOpen&&!direct&&!landingPlayer&&
            DeathScene.HasBody&&playerEnd==EndEffect.None&&Time-deadAt<=7;
        held&=Dead?request:!MenuOpen;
        V origin=request?DeathScene.Body.Eye:player.Eye;
        Bot? nearby=null;
        if(!Dead||request)
        {
            double dist=85;
            foreach(var b in Bots)
            {
                if(b.Enemy||b.Taken||b.Pilot||b==seat||b.Alive!=Dead)continue;
                if(!Dead&&(b.DeadAt<0||Time-b.DeadAt>7))continue;
                if(Dead&&(b.Id==builder||EnRoute(b)||b.HitUntil>Time||postsInPlay.Any(post=>post.Driver==b.Id)))continue;
                double length=(b.Eye-origin).Length;
                bool assisting=held&&b.Id==rescuer;
                if(length>=(assisting?85:dist)||scene.Trace(origin,b.Eye)<.999)continue;
                nearby=b;dist=length;
                if(assisting)break;
            }
        }
        int id=nearby?.Id??0;
        if(patient!=id||!held)aid=0;
        if(Dead&&Time-deadAt+2-aid>7.00001){id=0;nearby=null;aid=0;}
        patient=id;rescuer=Dead&&held?id:0;
        if(nearby==null||!held)return;
        aid=Math.Min(2,aid+dt*(!Dead&&classId==1?2:1));
        if(aid<2-1e-8)return;
        if(Dead)
        {
            if(scene.TryWalk(origin,default,out var spot,24))ReturnPlayer(player,spot,help:true);
            else Show("Нет места для подъёма","Not enough room to revive");
        }
        else
        {
            ReturnBot(nearby,nearby.Eye,true);Cue(Sound.Order);
            Show(Side>0?"Боец поднят":"Машина восстановлена",Side>0?"Ally revived":"Machine repaired");
        }
        aid=0;patient=rescuer=0;
    }
}
