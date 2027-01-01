namespace CadDustLab;

public sealed partial class Combat
{
    // Fixed chords. A preview, an AI trial and a live throw all integrate this
    // state. No live actor scan in previews, so a hidden enemy cannot bend the HUD.
    private const double LobStep=1.0/50,GravityLob=690;
    private struct LobMotion
    {
        internal V P,Speed;
        internal int Bounces;
        internal bool Sleeping;
        internal double Elapsed;
        internal LobMotion(V start,V velocity){P=start;Speed=velocity;Bounces=0;Sleeping=false;Elapsed=0;}
    }
    private sealed class AirCharge
    {
        internal int Id,Side;
        internal Payload Kind;
        internal Bot? Owner;
        internal bool Contact;
        internal LobMotion Motion;
        internal V Origin;
        internal double Start,Delay;
        internal V Landing;
    }
    private readonly List<AirCharge> flying=new();
    private int nextLob;
    private readonly double[] lastToss=new double[2];
    private V CastOrigin(V eye,V forward,int team,bool left=false)
    {
        var right=new V(forward.Y,-forward.X,0)*(left?-1:1);
        var offset=LobPose.Socket(forward,right);
        var t=FirstSolid(eye,eye+offset,team).Fraction;
        return eye+offset*(t<1?Math.Max(0,t-.025):1);
    }
    private LobMotion Cast(CameraPose eye,int team,bool left)
    {
        var heading=SightAxis(eye.Yaw,Math.Clamp(eye.Pitch+.205,-1.43,1.48));
        var hand=CastOrigin(eye.Eye,new V(Math.Sin(eye.Yaw),Math.Cos(eye.Yaw),0),team,left);
        return new(hand,heading*620);
    }
    private bool FlyStep(ref LobMotion m,int side,Payload kind,double step,out SolidContact wall,AirCharge? live=null,Player? player=null)
    {
        m.Elapsed+=step;
        wall=default;
        if(m.Sleeping)return false;
        // A second reflection in the same step handles floor / wall corners.
        for(int pass=0;pass<3&&step>1e-7;pass++)
        {
            V a=m.P,move=m.Speed*step-new V(0,0,.5*GravityLob*step*step),b=a+move;
            bool detonate=kind==Payload.Impact;
            if(live!=null&&(detonate||live.Contact))
            {
                double end=live.Start+m.Elapsed,frame=Math.Max(.000001,Time-previousFrame);
                var contact=FirstContact(a,b,side,live.Owner,live.Origin,player,
                    Math.Clamp((end-step-previousFrame)/frame,0,1),Math.Clamp((end-previousFrame)/frame,0,1),true,1.9,skipFriends:live.Contact);
                if(live.Contact&&contact.Kind is MossTarget.Actor or MossTarget.Hull)detonate=true;
                wall=new(contact.Fraction,contact.Kind,contact.Id,contact.Vehicle){Normal=contact.Normal};
            }
            else wall=FirstSolid(a,b,side);
            double f=Math.Clamp(wall.Fraction,0,1);
            m.P=a+move*f;
            m.Speed-=new V(0,0,GravityLob*step*f);
            if(f>=1)return false;
            V n=wall.Normal.Unit;
            if(n.Length<.5||Math.Abs(n.Dot(move.Unit))<.0005)n=move.Unit*(-1);
            if(n.Dot(move)>0)n*= -1;
            // Do not push a grazing throw through a thin wall.
            m.P+=n*.45;
            if(detonate)return true;
            double approach=m.Speed.Dot(n);
            double rebound=kind==Payload.Skip?.68:.405;
            var slide=m.Speed-n*approach;
            m.Speed=slide*(kind==Payload.Skip?.79:.59)-n*(approach*rebound);
            m.Bounces++;
            if(m.Bounces>=9||n.Z>.57&&Math.Abs(m.Speed.Z)<32&&slide.Length<100)
            {
                m.Speed=default;m.Sleeping=true;
                return false;
            }
            step*=1-f;
        }
        return false;
    }

    private V EndOfPath(LobMotion m,int team,Payload kind,double duration,List<ArcMark>? guide=null)
    {
        guide?.Add(new(m.P,false));
        int samples=0;
        while(m.Elapsed+1e-8<duration&&!m.Sleeping)
        {
            int before=m.Bounces;
            var hit=FlyStep(ref m,team,kind,Math.Min(LobStep,duration-m.Elapsed),out _);
            bool bounce=before!=m.Bounces;
            if(++samples%3==0||bounce||hit)guide?.Add(new(m.P,bounce));
            if(hit)break;
        }
        if(guide is {Count:>0}&&(guide[^1].Point-m.P).Length>.01)guide.Add(new(m.P,false));
        return m.P;
    }
    private ArcMark[] Predict(LobMotion m,int team,Payload kind,double duration)
    {
        var path=new List<ArcMark>(48);
        EndOfPath(m,team,kind,duration,path);
        return path.ToArray();
    }
    private void AddLob(Payload kind,Bot? owner,V p,V speed,double delay)
    {
        int team=owner==null?Side:owner.IsCt?-1:1;
        var motion=new LobMotion(p,speed);
        flying.Add(new(){Id=++nextLob,Side=team,Kind=kind,Owner=owner,Motion=motion,
            Contact=Progression&&kind==Payload.Fragment&&Tech.Has(BaseFor(team<0).Mask,Tech.ContactFuse),
            Origin=p,Start=Time,Delay=delay,Landing=EndOfPath(motion,team,kind,delay)});
    }

    private void TickLobs(Player player)
    {
        if(!CanFight){flying.Clear();return;}
        for(int i=flying.Count-1;i>=0;i--)
        {
            var c=flying[i];ref var m=ref c.Motion;
            var end=Math.Min(c.Delay,Time-c.Start);
            bool hit=false;
            SolidContact wall=default;
            while(!m.Sleeping&&m.Elapsed<c.Delay-1e-8)
            {
                double dt=Math.Min(LobStep,c.Delay-m.Elapsed);
                if(m.Elapsed+dt>end+1e-8)break;
                int before=m.Bounces;
                hit=FlyStep(ref m,c.Side,c.Kind,dt,out wall,c,player);
                if(hit)break;
                if(before!=m.Bounces)
                {
                    if(m.Bounces<4)WorldSound(Sound.GrateA,m.P,false);
                    c.Landing=EndOfPath(m,c.Side,c.Kind,c.Delay);
                }
            }
            if(!hit&&Time+1e-8<c.Start+c.Delay)continue;
            flying.RemoveAt(i);
            bool confirmed=DetonateCharge(c.Kind,c.Owner,c.Side,m.P,player,hit?wall:default);
            if(c.Owner==null)
            {
                var verdict=confirmed?MossTarget.Actor:
                    hit&&wall.Kind is not (MossTarget.Range or MossTarget.Surface or MossTarget.Actor)?wall.Kind:MossTarget.Detonation;
                RangeReport((m.P-c.Origin).Length,verdict);
            }
        }
    }

    private LobView[] FlyingView()
    {
        if(flying.Count==0)return Array.Empty<LobView>();
        var list=new LobView[flying.Count];
        for(int i=0;i<list.Length;i++)
        {
            var c=flying[i];
            list[i]=new(c.Id,c.Side,c.Kind,c.Motion.P,c.Motion.Speed.Unit,Time-c.Start,Math.Max(0,c.Start+c.Delay-Time),c.Motion.Bounces,c.Owner?.Id??0);
        }
        return list;
    }

    private bool DetonateCharge(Payload kind,Bot? owner,int side,V center,Player player,SolidContact hit,bool inHand=false)
    {
        ShellBurst(center,side);
        double radius=Payloads.Radius(kind);
        var cover=ExposedCover(center,side,radius,kind==Payload.Impact?255:190);
        bool personal=owner==null,credited=false;
        double force=kind switch{Payload.Mine=>214,Payload.Fragment=>192,Payload.Skip=>163,_=>151};
        double Effect(V eye)
        {
            var target=eye-new V(0,0,34);
            double d=(center-target).Length;
            if(d>=radius||FirstSolid(center,target,side).Fraction<.99999)return 0;
            return force*(1-d/radius);
        }
        foreach(var b in Bots)
        {
            if(!b.Alive||b.Pilot||b!=owner&&(b.IsCt?-1:1)==side)continue;
            double power=b==owner&&inHand?1200:Effect(b.Eye);
            if(power<=0)continue;
            double hp=b.Health;
            Damage(b,power,personal,b.Eye,owner,item:"PULSE",source:center,shotModules:Module.None,impact:DamageType.Siege);
            credited|=personal&&b.Health<hp;
            if(!b.Alive&&owner!=null&&owner!=b){owner.Kills++;PayBot(owner,Demolition?EliminationPay:280);}
        }
        if(credited)Hits++;
        if(!Dead&&!Driving&&!landingPlayer&&(side!=Side||personal))
        {
            var power=inHand&&personal?1200:Effect(player.Eye+(player.Crouched?new V(0,0,17):default));
            if(power>0)
            {
                HurtPlayer(power,player,center,DamageType.Siege,EndEffect.Burst,shooter:owner);
                if(Dead&&owner!=null)
                {Earn(owner);owner.Kills++;PayBot(owner,Demolition?EliminationPay:280);Record(owner.Id,0,owner.IsCt,"PULSE");}
            }
        }
        if(!Demolition)
        {
            // Exposed light vehicles take fragments. A direct impact round or
            // an armed engineer mine is needed to penetrate heavier hardware.
            foreach(var unit in BaseFor(side>0).Vehicles)
            {
                if(unit.Unit==0||unit.AirUntil>Time)continue;
                bool direct=hit.Kind==MossTarget.Hull&&hit.Vehicle==unit;
                if(!direct&&kind!=Payload.Mine&&unit.Unit!=1)continue;
                var point=UnitCenter(unit);
                double d=(point-center).Length;
                if(!direct&&(d>=radius||FireTrace(center,point,target:unit)<.999))continue;
                double power=kind==Payload.Mine?220:direct?185:128;
                HitUnit(unit,direct?power:power*(1-d/radius),personal);
            }
            var gun=ArcCharge;
            void Building(MossTarget what,int id,V p,double power)
            {
                double f=(p-center).Length/radius;
                if(f>=1)return;
                var block=FirstSolid(center,p,side);
                if(block.Fraction<.9999&&(block.Kind!=what||block.Id!=id))return;
                StrikeSolid(what,id,null,side,gun,power*(1-f),personal);
            }
            foreach(var s in sectors)if(s.Owner!=side&&s.Hull>0)Building(MossTarget.Flag,s.Id,s.Center,240);
            for(int i=0;i<postsInPlay.Count;i++)
            {
                var post=postsInPlay[i];
                if(post.East==(side>0)&&post.Active(Time))Building(MossTarget.Station,i,post.Eye,150);
            }
            if(side>0&&factory is {} plant)Building(MossTarget.Factory,0,plant,175);
            if(side<0)for(int j=0;j<posts.Count;j++)if(posts[j].Hull>0)Building(MossTarget.Post,j,posts[j].Position,200);
            var beacon=Strongholds.Beacon(side>0);
            if((beacon-center).Length<radius&&FireTrace(center,beacon)>.999)StrikeBase(side>0,370*(1-(center-beacon).Length/radius),personal);
            int seen=0;
            foreach(var w in scene.Shelters)
            {
                if((seen&(1<<w.Slot))!=0||w.Side==side&&!Sector.IsGrid(w.Slot))continue;
                seen|=1<<w.Slot;Building(MossTarget.Facility,w.Slot,NearestFace(w,center),250);
            }
        }
        BlastCover(cover);
        return credited;
    }
}
