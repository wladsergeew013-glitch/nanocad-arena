namespace CadDustLab;

public sealed partial class Combat
{
    internal enum Refuge { None, Depot, Station, Ward, Relay, Flag, Drop }
    // A fresh hit opens a short window to break contact. Once the trip has
    // started, the existing 70% return threshold prevents oscillation.
    private bool CriticalHealth(Bot b)=>Progression&&b.Alive&&
        b.Health<=(b.HitUntil>Time ? .45 : .35)*(100+BaseFor(b.IsCt).Gear*10);
    private bool NeedsRecovery(Bot b)=>b.FallingBack||CriticalHealth(b);

    // Keep an ordinary grunt in the fight until badly hurt, then commit to the
    // trip. The gap prevents a single +3 flag tick from sending it back out.
    private static void LeaveRecovery(Bot b)
    {
        if(!b.FallingBack)return;
        b.RefugeKind=Refuge.None;b.Resting=false;b.MedicalSite=-1;
        b.Path.Clear();b.Avoid.Clear();b.Waypoint=0;b.RepathAt=b.DecideAt=b.StuckTime=0;
        b.RetryFieldAt=0;b.Watch=-1;b.Covering=b.ApproachSite=-1;
    }
    private bool AtDepot(Bot b)
    {
        var port=Depot(b.IsCt)+new V(0,0,44);
        return (b.Eye-port).Length<103&&scene.Trace(b.Eye,port)>.999;
    }
    private bool SafeAidSite(Bot b,int id)
    {
        var s=sectors[id];
        return s.Owner==(b.IsCt?-1:1)&&!s.Contested&&!DefenseContact(b,s,out _);
    }
    private bool RelayOpen(int id)=>sectors[id].Owner==-1&&!sectors[id].Contested&&(improved&(1<<id))!=0&&HasWall(id,-1);
    private bool AtRefuge(Bot b)
    {
        int id=b.MedicalSite;
        return b.RefugeKind switch
        {
            Refuge.Depot=>AtDepot(b),
            Refuge.Ward=>Ward(b.Eye),
            Refuge.Station=>InStationRange(id,b.Eye)&&OpenStation(id,b.IsCt?-1:1),
            Refuge.Relay=>RelayOpen(id)&&(b.Eye-Pad(id)-new V(0,0,152)).Length<330,
            Refuge.Flag=>(b.Eye-sectors[id].Center).Length<155&&!sectors[id].Contested&&sectors[id].Owner==(b.IsCt?-1:1),
            Refuge.Drop=>Across(b.Eye,b.Goal)<68&&scene.Trace(b.Eye,b.Goal-new V(0,0,52))>.999,
            _=>false
        };
    }

    private bool SeekTreatment(Bot b)
    {
        if(!NeedsRecovery(b))return false;
        // A named order overrides self-preservation. An area rally is remembered
        // and resumed after treatment. Don't cancel a paid human assignment.
        if(!b.Alive||!b.Enemy&&b.Priority.HasValue||b.Id==builder&&!autoPlant||
           b.Project is {Directed:true}||b.Health>=.70*(100+BaseFor(b.IsCt).Gear*10))
        {LeaveRecovery(b);return false;}
        if(!b.FallingBack)
        {
            if(b.Id==builder){builder=-1;buildSite=null;building=0;factoryReady=Time+6;}
            StopWork(b,"отход к снабжению");ReleaseCare(b);
            for(int i=0;i<postsInPlay.Count;i++)
                if(postsInPlay[i].Driver==b.Id)postsInPlay[i]=postsInPlay[i] with{Driver=-1};
            b.Watch=b.Claim=b.Covering=b.ApproachSite=-1;b.SlashTarget=0;
            b.DecideAt=0;b.Avoid.Clear();b.StuckTime=0;
        }
        if(Time>=b.DecideAt)
        {
            b.DecideAt=Time+.55+(b.Id%4)*.06;
            FindRefuge(b);
        }
        b.Resting=AtRefuge(b);
        return true;
    }

    // Reserve approaches on the service ring, using the goals themselves as
    // short-lived reservations. A death, new order or retreat releases the slot.
    private V StationApproach(Bot b,int id)
    {
        var p=Facility(id,2)+SocketHeight;
        if(b.RefugeKind==Refuge.Station&&b.MedicalSite==id&&InStationRange(id,b.Goal)&&
           scene.CanOccupy(b.Goal))return b.Goal;
        var radial=((b.Eye-p) with{Z=0}).Unit;
        var side=new V(radial.Y,-radial.X,0)*(b.Id%2==0?1:-1);
        for(int j=0;j<16;j++)
        {
            double a=((j+1)/2)*(Math.PI/8)*(j%2==0?1:-1);
            var point=p+(radial*Math.Cos(a)+side*Math.Sin(a))*136;
            bool taken=false;
            foreach(var other in Bots)
            {
                if(other==b||!other.Alive||other.IsCt!=b.IsCt)continue;
                if(Across(point,other.Eye)<BodyWidth+10||
                   other.RefugeKind==Refuge.Station&&other.MedicalSite==id&&Across(point,other.Goal)<48)
                {taken=true;break;}
            }
            if(!taken&&scene.TryGroundAt(point,out var q)&&InStationRange(id,q)&&
               !FootBlocked(b.Eye,q))return q;
        }
        // Saturated or obstructed: retain the ordinary direct approach and
        // allow PassStationaryUnit to go round a patient as a slot frees up.
        return p+radial*86;
    }

    private void FindRefuge(Bot b)
    {
        var fallback=Depot(b.IsCt)+SocketHeight;
        V best=fallback;
        int site=-1;
        Refuge kind=Refuge.Depot;
        bool recent=Time-b.LastSeen<2.1&&Across(b.Eye,b.LastKnown)<675;
        V threat=(b.LastKnown-b.Eye) with{Z=0};
        double cost=Across(b.Eye,fallback);
        void Offer(Refuge type,int id,V point,double penalty)
        {
            var delta=(point-b.Eye) with{Z=0};
            double distance=delta.Length;
            double score=distance+penalty;
            if(type==b.RefugeKind&&id==b.MedicalSite)score-=90;
            if(score>=cost)return;
            // Do not run past a recent sighting to reach a nominally closer
            // supply point. Information comes only from actual observations.
            if(recent&&(Across(point,b.LastKnown)<295||
                distance>65&&delta.Dot(threat.Unit)>.54*distance))return;
            if(!scene.TryGroundAt(point,out var grounded)||Math.Abs(grounded.Z-point.Z)>46)return;
            best=grounded;kind=type;site=id;cost=score;
        }
        if(Time>=b.RetryFieldAt)
        {
            if(scene.Arena.Snow)
            {
                Offer(Refuge.Ward,0,new V(416,1696,64.03),0);
                Offer(Refuge.Ward,1,new V(1312,-352,64.03),0);
            }
            bool field=Tech.Has(BaseFor(b.IsCt).Mask,15);
            foreach(var s in sectors)
            {
                int i=s.Id;
                if(!SafeAidSite(b,i))continue;
                if(OpenStation(i,b.IsCt?-1:1))
                    Offer(Refuge.Station,i,StationApproach(b,i),-135);
                if(b.IsCt&&RelayOpen(i))
                {
                    var p=Pad(i)+SocketHeight;
                    Offer(Refuge.Relay,i,p+((b.Eye-p) with{Z=0}).Unit*164,-50);
                }
                if(field)
                {
                    var u=((b.Eye-s.Center) with{Z=0}).Unit;
                    Offer(Refuge.Flag,i,s.Center+u*112,205);
                }
            }
            if(!b.IsCt&&b.Health<=65&&b.SupplyAfter<=Time)
                foreach(var c in crates)
                {
                    if(!c.Health||!c.Airlift||c.East||c.Uses<=0||Time<c.Ready||
                       c.Source==0&&c.Uses==1&&Time<c.Ready+8||
                       Time+Across(b.Eye,c.Ground)/145>=c.Ready+CrateLifetime)continue;
                    Offer(Refuge.Drop,c.Source,c.Ground+BoxHeight,-200);
                }
        }
        bool replace=b.RefugeKind!=kind||b.MedicalSite!=site||Across(b.Goal,best)>52;
        if(!replace&&Time<b.CareDeadline)return;
        if(!replace&&kind!=Refuge.Depot&&!AtRefuge(b))
        {
            // The source is behind a new obstruction. Fall back to the real
            // base depot and don't reacquire the unreachable point every tick.
            b.RetryFieldAt=Time+15;kind=Refuge.Depot;site=-1;best=fallback;
        }
        if(!replace&&kind==Refuge.Depot&&!AtRefuge(b))
        {
            // Come at the dispenser from its other side.
            best=fallback+new V(0,b.Eye.Y>fallback.Y?-54:54,0);
        }
        b.RefugeKind=kind;b.MedicalSite=site;b.Goal=best;
        b.CareDeadline=Time+Math.Max(5,Across(b.Eye,best)/105+4);
        b.Avoid.Clear();b.Path.Clear();b.Waypoint=0;b.RepathAt=0;b.StuckTime=0;
    }
}
