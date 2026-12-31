namespace CadDustLab;

// The simulation retains the reason for a loss even when the underlying mesh is gone.
public enum LossKind { Ordinary, Critical, Cabin, Blast, Dissolved, Transferred }
public enum CareStage { None, Waiting, Coming, Treating, Deploy }
public readonly record struct AidView(CareStage Stage,double Seconds,int Helper,double Progress,LossKind Loss)
{
    public bool Open=>Stage is CareStage.Waiting or CareStage.Coming or CareStage.Treating;
}

public sealed partial class Combat
{
    private const double ReachAid=85, AidSeconds=2, FieldCareDelay=14;
    private LossKind playerLoss;
    private double scanCareAt;
    private readonly List<int> lostKits=new();
    private string lastKit="knife";

    private static LossKind Injury(EndEffect end)=>end switch
    {
        EndEffect.Helmet=>LossKind.Critical,
        EndEffect.Burst or EndEffect.Crushed=>LossKind.Blast,
        EndEffect.Acid or EndEffect.Mist=>LossKind.Dissolved,
        _=>LossKind.Ordinary
    };

    // Zero is the commander. A nonzero target is a real squad slot, never a camera.
    private double HelpWindow(Bot? b)
    {
        if(!Progression||MatchComplete)return 0;
        if(b==null)
            return Dead&&!landingPlayer&&DeathScene.HasBody&&playerLoss==LossKind.Ordinary
                ?Math.Max(0,deadAt+playerWave-Time):0;
        if(b.Health>0||b.Pilot||b.Taken||b.DeadAt<0||b.LostInCabin||b.Loss!=LossKind.Ordinary)return 0;
        return Math.Max(0,b.DeadAt+b.WaveDelay-Time);
    }
    private V CarePoint(Bot? b)=>b?.Eye??DeathScene.Body.Eye;
    private bool CloseEnough(V from,V to)=>(to-from).Length<ReachAid&&scene.Trace(from,to)>.999;
    private bool CanHelp(Bot b)=>b.Alive&&b!=seat&&b.Id!=builder&&b.Project==null&&!EnRoute(b)&&
        b.HitUntil<=Time&&!postsInPlay.Any(post=>post.Driver==b.Id);

    private V? TreatingPoint(Bot b)
    {
        if(!b.Alive||!Progression)return null;
        if(b.Id==rescuer&&aid>0&&HelpWindow(null)>0)return CarePoint(null);
        if(b.Helping<0||b.Treating<=0)return null;
        if(b.Dressing)
        {
            if(b.Helping==0)return !Dead?lastEye:null;
            foreach(var v in Bots)if(v.Id==b.Helping&&v.Alive)return v.Eye;
            return null;
        }
        if(b.Helping==0)return HelpWindow(null)>0?CarePoint(null):null;
        foreach(var v in Bots)if(v.Id==b.Helping&&HelpWindow(v)>0)return v.Eye;
        return null;
    }
    private Bot? AssignedMedic(int id)
    {
        foreach(var b in Bots)if(b.Helping==id&&b.Alive)return b;
        return null;
    }
    private AidView ViewAid(Bot? b)
    {
        int id=b?.Id??0;
        var loss=b?.Loss??playerLoss;
        double seconds=HelpWindow(b);
        if(seconds<=0)return new(CareStage.Deploy,0,-1,0,loss);
        if(aid>0&&(id==0?rescuer>0:!Dead&&patient==id))
            return new(CareStage.Treating,seconds,id==0?rescuer:0,aid/AidSeconds,loss);
        if(AssignedMedic(id) is {} helper)
            return new(helper.Treating>0?CareStage.Treating:CareStage.Coming,seconds,helper.Id,helper.Treating/AidSeconds,loss);
        return new(CareStage.Waiting,seconds,-1,0,loss);
    }
    private AidView PlayerAid()=>Dead&&Progression&&!MatchComplete&&!landingPlayer?ViewAid(null):default;
    private AidView BotAid(Bot b)=>!b.Alive&&Progression&&!b.Enemy&&!MatchComplete?ViewAid(b):default;

    // Picking up the fallen player's gear transfers it permanently. A rescue cannot
    // manufacture another copy, replenish magazines or refund a used consumable.
    private void RecoverCarriedKit()
    {
        foreach(int id in lostKits)
        {
            var pack=drops.FirstOrDefault(d=>d.Id==id);
            if(pack==null)continue;
            drops.Remove(pack);ownDropsUnderfoot.Remove(id);
            var spec=Kits[pack.Weapon];
            if(spec.Category==1)secondary=spec.Id;
            else if(primary.Length==0)primary=spec.Id;
            else stored.Add(spec.Id);
            magazines[spec.Id]=pack.Magazine;
            var ammo=spec.Rule.Ammo;
            reserves[ammo.Id]=Math.Min(ammo.Limit,reserves[ammo.Id]+pack.Reserve);
        }
    }

    private Bot? NearbyPatient()
    {
        if(!Progression||Dead||Driving||AtGun||projecting||singleReady)return null;
        Bot? best=null;
        double limit=ReachAid;
        foreach(var b in Bots)
        {
            if(b.Enemy||b.Alive||HelpWindow(b)<=0)continue;
            double distance=(lastEye-b.Eye).Length;
            if(distance>=ReachAid||scene.Trace(lastEye,b.Eye)<.999)continue;
            if(patient==b.Id&&aid>0)return b;
            if(distance<limit){best=b;limit=distance;}
        }
        return best;
    }
    private Bot? NearbyHelper()
    {
        if(HelpWindow(null)<=0)return null;
        Bot? best=null;
        double limit=ReachAid;
        V origin=CarePoint(null);
        foreach(var b in Bots)
        {
            if(b.Enemy||b.Helping>0||!CanHelp(b))continue;
            double distance=(origin-b.Eye).Length;
            if(distance>=ReachAid||scene.Trace(origin,b.Eye)<.999)continue;
            if(b.Id==rescuer)return b;
            if(distance<limit){best=b;limit=distance;}
        }
        return best;
    }
    private void ManualCare(Player player,double dt,bool held)
    {
        bool enabled=!MenuOpen||Dead&&MapOpen&&!fundOpen&&!treeOpen&&!garageOpen&&!direct&&buildMode==0;
        var nearby=!enabled?null:Dead?NearbyHelper():NearbyPatient();
        int id=nearby?.Id??0;
        if(patient!=id||!held)aid=0;
        double rate=Dead?1:(classId==1?2:1)*RoleRate(CareerRole.Medic);
        var casualty=Dead?null:nearby;
        if(nearby==null||HelpWindow(casualty)+1e-6<(AidSeconds-aid)/rate-dt)
        {patient=rescuer=0;aid=0;return;}
        patient=id;rescuer=Dead&&held?id:0;
        if(!held)return;
        if(!Dead){hold=0;hint="";}
        // A medic already working on the player keeps their progress on E.
        if(Dead&&AssignedMedic(0) is {Treating:>0}){aid=0;rescuer=0;return;}
        ClearPatient(casualty?.Id??0);
        aid=Math.Min(AidSeconds,aid+dt*rate);
        if(aid<AidSeconds-1e-8)return;
        if(!RestoreAt(player,casualty,Dead?id:0))
            Show("Нет места для подъёма","Not enough room to revive");
        else if(casualty!=null)
        {
            CreditService(CareerRole.Medic,50);
            Cue(Sound.Order);
            Show(Side>0?"Боец поднят":"Машина восстановлена",Side>0?"Ally revived":"Machine repaired");
        }
        aid=0;patient=rescuer=0;
    }
    private bool RestoreAt(Player player,Bot? victim,int helper)
    {
        if(HelpWindow(victim)<=0)return false;
        var origin=CarePoint(victim);
        var hand=helper==0?lastEye:Bots.Find(b=>b.Id==helper)?.Eye??origin;
        if(!TryReviveSite(victim,origin,hand,out var spot))return false;
        double waited=Time-(victim?.DeadAt??deadAt);
        if(victim==null)ReturnPlayer(player,spot,true);
        else
        {
            ReturnBot(victim,spot,true);
            ObserveAid(victim.IsCt,AidSource.Revive,victim.Id,1);
        }
        LogReturn(victim?.Id??0,helper,victim?.IsCt??(Side<0),waited);
        return true;
    }

    private void ReleaseCare(Bot b,double cooldown=0)
    {
        if(b.Helping<0)return;
        if(b.Dressing&&b.Treating>=.5)
        {
            if(b.Helping==0)bandageAt=Time+6;
            else foreach(var v in Bots)if(v.Id==b.Helping){v.BandageAt=Time+6;break;}
        }
        b.Dressing=false;b.Helping=-1;b.Treating=b.BlockedCare=0;b.NextCare=Time+cooldown;
        if(!b.Pilot&&!EnRoute(b)&&b.Id!=builder&&b.Project==null)
        {
            b.Path.Clear();b.Waypoint=b.TargetId=0;b.StuckTime=b.DecideAt=b.RepathAt=0;
            b.Avoid.Clear();
        }
    }
    private void ClearPatient(int id)
    {
        foreach(var b in Bots)if(b.Helping==id)ReleaseCare(b);
    }
    private void CancelCare()
    {
        patient=rescuer=0;aid=0;
        foreach(var b in Bots)ReleaseCare(b);
        ResetFieldCall();casualtyCamera=null;
    }
    private bool ReadyMedic(Bot b)=>b.Role==2&&!NeedsRecovery(b)&&b.Id!=rescuer&&b.NextCare<=Time&&
        (!b.Priority.HasValue||b.Enemy)&&CanHelp(b);

    // Check at most four times a second. Only the chosen medic requests a route.
    // The full journey and the two-second action must fit before the next wave.
    private void DispatchCare()
    {
        foreach(var b in Bots)
        {
            if(b.Helping>=0||!ReadyMedic(b))continue;
            int id=-1;
            double best=double.MaxValue;
            V destination=default;
            void Consider(Bot? victim)
            {
                double left=HelpWindow(victim);
                if(left<=AidSeconds||Time-(victim?.DeadAt??deadAt)<.8)return;
                int who=victim?.Id??0;
                if((who==0?rescuer>0:!Dead&&patient==who&&aid>0)||AssignedMedic(who)!=null)return;
                var point=CarePoint(victim);
                double distance=(point-b.Eye).Length;
                if(distance>550||distance>70+(left-AidSeconds)*180*BotPace(b))return;
                double cost=distance+(who==0?-80:0)+left*12;
                if(cost>=best)return;
                id=who;best=cost;destination=point;
            }
            if(!b.Enemy&&Dead&&!requestedCare)Consider(null);
            foreach(var v in Bots)if(!v.Alive&&v.IsCt==b.IsCt)Consider(v);
            if(id<0)continue;
            List<V>? path=null;
            if(!CloseEnough(b.Eye,destination))
            {
                path=scene.Navigation.Path(b.Eye,destination);
                if(path.Count==0){b.NextCare=Time+1;continue;}
            }
            AssignPatient(b,id,destination,path);
        }
    }
    private bool FollowPatient(Bot medic,Player player,double dt)
    {
        Bot? victim=null;
        if(medic.Helping!=0)
        {
            foreach(var b in Bots)if(b.Id==medic.Helping){victim=b;break;}
            if(victim==null||victim.IsCt!=medic.IsCt){ReleaseCare(medic);return false;}
        }
        else if(medic.Enemy){ReleaseCare(medic);return false;}
        if(medic.Dressing)return Dress(medic,victim,player,dt);
        double left=HelpWindow(victim);
        if(!ReadyMedic(medic)||left<=0||left+dt+1e-6<AidSeconds-medic.Treating)
        {ReleaseCare(medic,.8);return false;}
        var p=CarePoint(victim);
        if(CloseEnough(medic.Eye,p))
        {
            medic.Heading=Math.Atan2(p.X-medic.Eye.X,p.Y-medic.Eye.Y);
            medic.Speed=0;medic.Treating=Math.Min(AidSeconds,medic.Treating+dt);
            if(medic.Treating>=AidSeconds-1e-8)
            {
                // ReturnBot/ReturnPlayer clears the claim synchronously.
                if(RestoreAt(player,victim,medic.Id))medic.NextCare=Time+FieldCareDelay;
                else ReleaseCare(medic,1);
            }
            return true;
        }
        medic.Treating=0;
        if((p-medic.Eye).Length>ReachAid+(left-AidSeconds)*221*BotPace(medic))
        {ReleaseCare(medic,.8);return false;}
        while(medic.Waypoint<medic.Path.Count&&Across(medic.Eye,medic.Path[medic.Waypoint])<12)medic.Waypoint++;
        if(medic.Waypoint==medic.Path.Count){ReleaseCare(medic,1);return false;}
        var d=medic.Path[medic.Waypoint]-medic.Eye;
        var motion=new V(d.X,d.Y,0);
        medic.Heading=Math.Atan2(d.X,d.Y);
        var before=medic.Eye;
        WalkBot(medic,player,dt,motion.Unit,Math.Min(221,motion.Length/dt));
        medic.BlockedCare=(medic.Eye-before).Length<dt*22?medic.BlockedCare+dt:0;
        if(medic.BlockedCare>.9)ReleaseCare(medic,1.2);
        return true;
    }
}
