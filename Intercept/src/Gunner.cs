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

    private readonly record struct GunImpact(V Point,Base? Vehicle,Bot? Soldier,Player? Commander,int Ship=0);
    // Muzzle obstruction and the outgoing ray include friendly hulls and bodies.
    // They stop the tracer without taking friendly fire.
    private GunImpact GunRay(Base shooter,V tip,V axis,double reach,Player player)
    {
        V end=tip+axis*reach;
        double t=scene.Trace(tip,end);
        Base? hull=FirstHull(tip,end,ref t,shooter);
        Bot? infantry=null;Player? commander=null;
        foreach(var bot in Bots)
        {
            if(!bot.Alive)continue;
            double f=HitBox(tip,end,bot.Eye);
            if(f>=t)continue;
            t=f;hull=null;infantry=bot;
        }
        if(!Driving&&!Dead)
        {
            double f=HitBox(tip,end,player.Eye);
            if(f<t){t=f;hull=null;infantry=null;commander=player;}
        }
        if(cruiser is {Hull:>0} c)
        {
            double contact=c.Intersect(tip,end,Time,Time);
            if(contact<t)return new(tip+axis*(reach*contact),null,null,null,c.Side==(Machine(shooter)?-1:1)?0:c.Id);
        }
        bool local=Allied(shooter);
        return new(tip+axis*(reach*t),hull!=null&&Allied(hull)!=local?hull:null,
            infantry?.Enemy==local?infantry:null,local?null:commander);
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
        double reach=b.Unit==3?FlightRules.WeaponRange:b.Unit is 2 or 4?1270:960;
        var hit=GunRay(b,tip,axis,reach,player);
        b.Hand=-b.Hand;b.Burst=Time;
        bool tank=b.Module==2;
        b.NextAttack=Time+b.GearSet.Cycle(b.Unit)*1.12;
        int side=Machine(b)?-1:1;
        VehicleTrail(b,tip,hit.Point,tank?0xB4C4FF:Banner.Owner(side));
        var attack=Rig.Effect(b.Module);
        if(hit.Ship>0&&b.Unit==3)
        {
            AircraftHit(b,hit.Ship,b.GearSet.Impact(b.Unit),false);
            return;
        }
        if(hit.Vehicle is {} hull)
        {
            HitUnit(hull,b.GearSet.Impact(b.Unit)*b.GearSet.MainFactor(b.Unit,Balance.Chassis(hull.Unit)),false);
            return;
        }
        if(hit.Commander==null&&hit.Soldier==null)return;
        double cost=b.GearSet.Impact(b.Unit);
        if(hit.Commander!=null)
        {
            HurtPlayer(cost,player,tip,attack);
            if(Dead)Record(-1,0,side<0,"AUTO");
        }
        else Damage(hit.Soldier!,cost,false,hit.Point,item:"AUTO",source:tip,impact:attack);
        if(b.Module!=1||b.Unit==2)return;
        foreach(var other in Bots)
            if(other!=hit.Soldier&&other.Alive&&other.Enemy==Allied(b)&&(other.Eye-hit.Point).Length<80&&FireTrace(hit.Point,other.Eye,b)>.999)
                Damage(other,cost*.45,false,other.Eye,item:"ECHO",source:tip,impact:attack);
    }
}
