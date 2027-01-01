namespace CadDustLab;

public sealed partial class Combat
{
    // One observer per rotating mount. Perception has a lower update rate than
    // servo motion. The previous observation is what the gun actually tracks.
    private sealed class Gunner
    {
        private object? contact;
        private int life;
        private double ready,update,last;
        private V sample;
        public void Clear()=>contact=null;
        public bool Observe(object target,V point,double time,BotSkill skill,int seed,out V aim)
        {
            int generation=target is Base vehicle?vehicle.Serial:target is Bot bot?bot.Deaths:0;
            if(target!=contact||life!=generation||time-last>.44||time<last)
            {
                contact=target;life=generation;
                ready=time+skill.Reaction;
                update=time;
            }
            last=time;
            if(time>=update)
            {
                // A slow drift in the sampled bearing avoids per-frame random jitter.
                double phase=time*4.7+seed*2.37;
                double radius=4+13*(1-skill.Accuracy);
                sample=point+new V(Math.Sin(phase),Math.Cos(phase*.89),.37*Math.Sin(phase*.67))*radius;
                update=time+.068+skill.Reaction*.21;
            }
            aim=sample;
            return time>=ready;
        }
    }

    private readonly record struct GunImpact(V Point,Base? Vehicle,Bot? Soldier,Player? Commander,int Ship=0,ProjectileContact Contact=default);
    // Muzzle obstruction and the outgoing ray include friendly hulls and bodies.
    // They stop the tracer without taking friendly fire.
    private GunImpact GunRay(Base shooter,V tip,V axis,double reach,Player player)
    {
        var hit=FirstContact(tip,tip+axis*reach,Machine(shooter)?-1:1,null,tip,player,1,1,true,vehicle:shooter,fromVehicle:true);
        bool actor=hit.Kind==MossTarget.Actor;
        return new(tip+axis*(reach*hit.Fraction),hit.Kind==MossTarget.Hull?hit.Vehicle:null,
            actor?hit.Victim:null,actor&&hit.Victim==null?player:null,hit.Kind==MossTarget.Cruiser?hit.Id:0,hit);
    }

    private bool ClearBore(Base shooter,V pivot,V tip,Player player)
    {
        if(FireTrace(pivot,tip,shooter)<.999)return false;
        if(!Driving&&!Dead&&HitBox(pivot,tip,player.Eye)<1)return false;
        foreach(var bot in Bots)if(bot.Alive&&HitBox(pivot,tip,bot.Eye)<1)return false;
        return true;
    }

    private void TrackContact(Base b,object target,V point,Player player)
    {
        bool ready=b.Gunner.Observe(target,point,Time,BotSkills[Difficulty],b.Unit+7*b.Serial+(Machine(b)?4:0),out var aim);
        b.Look=aim;b.LookUntil=Time+.39;
        b.ScanAt=Time+.055;
        if(!ready||Time<b.NextAttack)return;
        var frame=FrameFor(b,Machine(b));
        var rig=Model(b,Machine(b));
        V pivot=frame.World(rig.Pivot),axis=frame.Vector(rig.Along);
        V tip=frame.World(rig.Tip(b.Module,-b.Hand));
        V delta=aim-pivot;
        if(axis.Dot(delta.Unit)<.9991||axis.Dot(aim-tip)<=0||!ClearBore(b,pivot,tip,player))return;

        if(b.GearSet.Cannon(b.Unit,Machine(b)))
        {
            b.Hand=-b.Hand;b.Burst=Time;
            SendShell(b,tip,axis,false);
            return;
        }
        double reach=FlightRules.Primary(b.Unit);
        var hit=GunRay(b,tip,axis,reach,player);
        b.Hand=-b.Hand;b.Burst=Time;
        bool tank=b.Module==2;
        b.NextAttack=Time+b.GearSet.Cycle(b.Unit)*1.12;
        int side=Machine(b)?-1:1;
        VehicleTrail(b,tip,hit.Point,tank?0xB4C4FF:Banner.Owner(side),hit.Contact.Fraction<1);
        double cost=b.GearSet.Impact(b.Unit)*(b.Unit==1?Discharge.Mounted((hit.Point-tip).Length):1);
        var attack=Rig.Effect(b.Module);
        if(hit.Ship>0&&b.Unit==3)
        {
            AircraftHit(b,hit.Ship,b.GearSet.Impact(b.Unit),false);
            return;
        }
        if(hit.Vehicle is {} hull)
        {
            HitUnit(hull,cost*b.GearSet.MainFactor(b.Unit,Balance.Chassis(hull.Unit)),false);
            return;
        }
        if(hit.Commander==null&&hit.Soldier==null)
        {
            if(hit.Contact.Fraction<1&&hit.Contact.Kind is MossTarget.Facility or MossTarget.Factory or MossTarget.Post or MossTarget.Station or MossTarget.Extractor)
                MountedStructure(hit.Contact,side,hit.Point,cost,tank,false);
            return;
        }
        if(hit.Commander!=null)
        {
            HurtPlayer(cost,player,tip,attack);
            if(Dead){FocusVehicle(b,Language.Pick("Орудие","Cannon"));Record(-1,0,side<0,"AUTO");}
        }
        else Damage(hit.Soldier!,cost,false,hit.Point,item:"AUTO",source:tip,impact:attack);
        if(b.Module!=1||b.Unit==2)return;
        foreach(var other in Bots)
            if(other!=hit.Soldier&&other.Alive&&other.Enemy==Allied(b)&&(other.Eye-hit.Point).Length<80&&FireTrace(hit.Point,other.Eye,b)>.999)
                Damage(other,cost*.45,false,other.Eye,item:"ECHO",source:tip,impact:attack);
    }
}
