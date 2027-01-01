namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    internal CareLink Rescue {get;init;}
}
internal readonly record struct CareLink(bool Called,int Medic,double Bearing,int Metres,int Restored);

public sealed partial class Combat
{
    private bool requestedCare;
    private double answeredAt,reportUntil,bandageAt;
    private int confirmedBy,treatedBy,restored;

    private CareLink LinkView()
    {
        if(!Progression)return default;
        if(!Dead)return Time<reportUntil&&!Driving?new(false,treatedBy,0,0,restored):default;
        if(HelpWindow(null)<=0)return default;
        var helper=AssignedMedic(0);
        if(helper==null)return new(requestedCare,0,0,0,0);
        var delta=helper.Eye-CarePoint(null);
        return new(requestedCare,helper.Id,Math.Atan2(delta.X,delta.Y)-HearingYaw,
            (int)Math.Ceiling(delta.Length/36),0);
    }
    private void ResetFieldCall()
    {
        requestedCare=false;confirmedBy=treatedBy=restored=0;
        answeredAt=reportUntil=bandageAt=0;
    }
    private void CallMedic()
    {
        if(!Progression||HelpWindow(null)<=0||requestedCare||rescuer>0)return;
        requestedCare=true;
        answeredAt=Time+.24;
        Cue(Sound.HelpPing);
        FindResponder();
    }
    private void FindResponder()
    {
        double left=HelpWindow(null);
        if(left<=0){requestedCare=false;confirmedBy=0;return;}
        if(!requestedCare||rescuer>0)return;
        if(AssignedMedic(0)!=null||left<AidSeconds)return;
        // A single request can own at most one claim. Price a real route, not
        // just the straight line through a building. Never take a busy medic.
        var target=CarePoint(null);
        Bot? best=null;
        List<V>? waypoints=null;
        double shortest=double.MaxValue;
        foreach(var b in Bots)
        {
            if(b.Enemy||b.Helping>=0||!ReadyMedic(b))continue;
            double range=ReachAid+Math.Max(0,left-AidSeconds)*182*BotPace(b);
            double distance=(target-b.Eye).Length;
            if(distance>range||distance>=shortest)continue;
            List<V>? path=null;
            if(!CloseEnough(b.Eye,target))
            {
                path=scene.Navigation.Path(b.Eye,target);
                if(path.Count==0||(path[^1]-target).Length>ReachAid)continue;
                double walk=0;
                V previous=b.Eye;
                foreach(var point in path){walk+=(point-previous).Length;previous=point;}
                distance=walk+(target-previous).Length;
                if(distance>range||distance>=shortest)continue;
            }
            best=b;shortest=distance;waypoints=path;
        }
        if(best!=null)AssignPatient(best,0,target,waypoints);
    }
    private void ConfirmMedic()
    {
        if(!requestedCare)return;
        if(HelpWindow(null)<=0){requestedCare=false;confirmedBy=0;return;}
        int helper=AssignedMedic(0)?.Id??0;
        if(helper==0){confirmedBy=0;return;}
        if(helper==confirmedBy||Time<answeredAt)return;
        confirmedBy=helper;
        answeredAt=Time+1.25;
        Cue(Sound.HelpReply);
    }
    private void AssignPatient(Bot b,int id,V p,List<V>? path)
    {
        b.Helping=id;b.Treating=b.BlockedCare=b.StuckTime=0;
        b.TargetId=b.Burst=b.Waypoint=0;b.Goal=p;
        b.Avoid.Clear();
        if(path!=null)b.Path=path;
        else b.Path.Clear();
        if(reviewHost!=null)JournalEvent($"Помощь  #{b.Id} → #{id}  ·  в пути");
    }

    // Treating the living is deliberately weaker than a depot. Only one
    // medic can hold the claim and the recovery limit belongs to the patient.
    private const double DressingRange=100,DressingDuration=4;
    private bool CanDress(Bot? victim)
    {
        if(victim==null)return !Dead&&Health<LifeLimit&&!Driving&&!landingPlayer&&!AtGun&&
            Time>=damageUntil&&Time>=bandageAt;
        return victim.Alive&&victim!=seat&&!EnRoute(victim)&&victim.Health<MaxLife(victim)&&
            (victim.HitUntil==0||Time>=victim.HitUntil+.66)&&Time>=victim.BandageAt;
    }
    private void DispatchLiving()
    {
        foreach(var b in Bots)
        {
            if(b.Helping>=0||!ReadyMedic(b)||Time<b.HitUntil+.66||b.Burst>0||b.TargetId!=0&&Time-b.LastSeen<.8)continue;
            int id=-1;
            double best=double.MaxValue;
            V target=default;
            void Consider(Bot? v)
            {
                if(v!=null&&v==fieldCare?.Ally||!CanDress(v))return;
                var point=v?.Eye??lastEye;
                double d=(point-b.Eye).Length;
                if(d>365)return;
                double cost=d-(v==null?95:0)+(v==null?Health:v.Health*100/RatedHealth(v))*1.25;
                if(cost>=best||AssignedMedic(v?.Id??0)!=null||scene.Trace(b.Eye,point)<.999)return;
                id=v?.Id??0;best=cost;target=point;
            }
            if(!b.Enemy)Consider(null);
            foreach(var v in Bots)if(v!=b&&v.IsCt==b.IsCt)Consider(v);
            if(id<0)continue;
            AssignPatient(b,id,target,null);b.Dressing=true;b.DressUntil=Time+6.5;
        }
    }
    private bool Dress(Bot b,Bot? victim,Player player,double dt)
    {
        var p=victim?.Eye??lastEye;
        var delta=p-b.Eye;
        if(!ReadyMedic(b)||Time<b.HitUntil+.66||b.Burst>0||b.TargetId!=0&&Time-b.LastSeen<.8||
           !CanDress(victim)||Time>=b.DressUntil||
            delta.Length>400||scene.Trace(b.Eye,p)<.999)
        {ReleaseCare(b,1);return false;}
        b.Heading=Math.Atan2(delta.X,delta.Y);
        if(delta.Length>DressingRange)
        {
            if(b.Treating>0){ReleaseCare(b,1);return false;}
            var move=new V(delta.X,delta.Y,0);
            var prior=b.Eye;
            WalkBot(b,player,dt,move.Unit,Math.Min(216,move.Length/dt));
            b.BlockedCare=(prior-b.Eye).Length<dt*22?b.BlockedCare+dt:0;
            if(b.BlockedCare>.55)ReleaseCare(b,1.5);
            return true;
        }
        b.Speed=0;
        int previous=(int)(b.Treating*2+1e-6);
        b.Treating=Math.Min(DressingDuration,b.Treating+dt);
        if((int)(b.Treating*2+1e-6)>previous)
        {
            if(victim==null)
            {
                int before=Health;
                Health=Math.Min(LifeLimit,Health+3);
                if(previous==0){restored=0;Cue(Sound.HelpCare);}
                restored+=Health-before;treatedBy=b.Id;reportUntil=Time+1.45;
                ObserveAid(Side<0,AidSource.Medic,0,Health-before);
            }
            else HealFoot(victim,3,100+10*BaseFor(victim.IsCt).Gear,AidSource.Medic);
        }
        if(b.Treating>=DressingDuration||!CanDress(victim))ReleaseCare(b,5);
        return true;
    }
}
