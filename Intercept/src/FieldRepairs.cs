namespace CadDustLab;
public sealed partial class Combat
{
    // One engineer owns one serial while actually walking to it or working.
    // A skipped simulation step (combat, driving, a direct order or injury)
    // expires the claim. Reusing the fleet slot never transfers a repair.
    private sealed class RepairVisit
    {
        public readonly Bot Worker;
        public readonly int Serial;
        public readonly V Origin;
        public double Tick,Work,Blocked;
        public V? Point;
        public RepairVisit(Bot worker,int serial,V origin)
        {Worker=worker;Serial=serial;Origin=origin;}
    }

    private Base? RepairOf(Bot worker)
    {
        if(worker.Role!=3||!worker.Alive)return null;
        foreach(var v in BaseFor(worker.IsCt).Vehicles)
            if(v.Service is {} s&&s.Worker==worker&&s.Tick==Time&&s.Serial==v.Serial)return v;
        return null;
    }

    private bool RepairContact(Bot worker,Base v,out V point)=>
        RepairContact(worker.Eye,worker.IsCt,v,out point);

    private bool RepairContact(V eye,bool east,Base v,out V point)
    {
        point=default;
        if(v.Unit==0||v.Hull<=0||v.Hull>=HullCapacity(v.Unit)||v.AirUntil>Time||
           Time<v.RepairAfter||Time-v.Burst<.8||Across(eye,v.Position)>420||
           Math.Abs(eye.Z-v.Position.Z)>58)return false;
        if(v.Glide!=null)return false;
        if(v.Unit==3&&(InFlight(v)||Math.Abs(v.Position.Z-scene.RoadLevel(v.Position))>5))return false;
        // Intersect the actual oriented vehicle at tool height. Both the
        // engineer's eyes and the welding head must have a clear line. A
        // waist-high wall can hide the work even when the turret is visible.
        var hand=eye-new V(0,0,east?44:35);
        var aim=v.Position-new V(0,0,32);
        var hull=new Bounds3(v.Unit,v.Position,v.Course);
        double fraction=hull.Trace(hand,aim);
        if(fraction<=0||fraction>=1||hull.Depth(eye)>0)return false;
        point=hand+(aim-hand)*fraction;
        return FireTrace(eye,point,target:v)>.999&&FireTrace(hand,point,target:v)>.999;
    }

    private bool FieldRepair(Bot b,Player player,double dt,bool think)
    {
        if(!CanHelp(b)||b.Id==rescuer||b.Helping>=0||b.Priority!=null||b.Tasks.Count>0||RallyFor(b)!=null||
           b.Covering>=0||NeedsRecovery(b)||Time<b.HitUntil+.8||Time-b.LastSeen<1||Time-b.FiredAt<.8)return false;

        var fleet=BaseFor(b.IsCt).Vehicles;
        Base? target=null;
        foreach(var v in fleet)
        {
            if(v.Service is not {} visit)continue;
            if(visit.Serial!=v.Serial||!visit.Worker.Alive||visit.Tick<Time-dt-.0001)
            {v.Service=null;continue;}
            if(visit.Worker==b)target=v;
        }
        V point=default;
        if(target==null)
        {
            if(!think||Time<b.NextRepair)return false;
            b.NextRepair=Time+.35;
            if(Threat(b.Eye,b.IsCt,350))return false;
            double best=double.MaxValue;
            foreach(var v in fleet)
            {
                if(v.Service!=null||v==fieldCare?.Hull||!RepairContact(b,v,out var contact)||Threat(v.Position,b.IsCt,285))continue;
                double rank=Across(b.Eye,contact)+80d*v.Hull/HullCapacity(v.Unit)-(v==home&&Driving?50:0);
                if(rank>=best)continue;
                target=v;best=rank;point=contact;
            }
            if(target==null)return false;
            target.Service=new(b,target.Serial,target.Position);
        }
        else if((target.Position-target.Service!.Origin).Length>18||!RepairContact(b,target,out point)||
            Threat(b.Eye,b.IsCt,350)||Threat(target.Position,b.IsCt,285))
        {
            target.Service=null;b.NextRepair=Time+.8;
            return false;
        }
        var job=target.Service!;
        job.Tick=Time;
        var delta=(point-b.Eye) with{Z=0};
        b.Heading=Math.Atan2(delta.X,delta.Y);
        if(delta.Length>49)
        {
            var prior=b.Eye;
            WalkBot(b,player,dt,delta.Unit,Math.Min(201,(delta.Length-36)/dt));
            job.Point=null;job.Work=0;
            job.Blocked=(prior-b.Eye).Length<dt*22?job.Blocked+dt:0;
            if(job.Blocked>.55){target.Service=null;b.NextRepair=Time+1.4;}
            return true;
        }

        // Half-second pulses, independent of frame rate. Passive depot and
        // flag repairs still run on their own service tick.
        b.Speed=0;
        job.Point=point;job.Work+=dt;
        while(job.Work>=.5-1e-8)
        {
            job.Work-=.5;
            RepairHull(target,b.IsCt,5,AidSource.Service);
            if(target.Hull==HullCapacity(target.Unit))
            {
                target.Service=null;b.NextRepair=Time+.65;b.DecideAt=b.RepathAt=0;
                break;
            }
        }
        return true;
    }
}
