namespace CadDustLab;

public enum MossTarget { Range, Surface, Ally, Actor, Hull, Base, Shield, Flag, Station, Facility, Post, Factory, Cruiser, Breach, Extractor, Detonation }
public readonly record struct MossDrop(int Shot,V Tail,V Center)
{
    public int Source {get;init;}=default;
    public double Age {get;init;}=default;
    public bool Ionic {get;init;}=default;
}
public readonly record struct MossMark(int Shot,int Source,int Side,double Time,double Flight,V Point,
    MossTarget Kind,int Target,double Before,double After,int GuardBefore,int GuardAfter)
{
    public int Loss=>Math.Max(0,(int)Math.Ceiling(Before)-(int)Math.Ceiling(After));
    public bool Blocked=>Kind==MossTarget.Shield;
    public bool Finished=>Before>0&&After<=0;
}
public sealed partial record CombatSnapshot
{
    public MossDrop[] MossFlights {get;init;}=Array.Empty<MossDrop>();
    public MossMark[] MossSplashes {get;init;}=Array.Empty<MossMark>();
    public MossMark? MossNotice {get;init;}
}

public sealed partial class Combat
{
    // One simulation curve shared by the picture and collisions. Partial frames
    // use exactly the same chords as a long tick crossing several nodes.
    private const int MossSegments=24;
    private const double MossDuration=.48,MossStep=MossDuration/MossSegments;
    private readonly record struct MossBolt(int Id,Bot? Owner,int Side,V Origin,V Delta,double Start,double Power,Module Mods)
    {
        public V At(double age)
        {
            double u=Math.Clamp(age/MossDuration,0,1);
            double a=Math.Floor(u*MossSegments)/MossSegments,b=a+1.0/MossSegments;
            return Origin+Delta*u-new V(0,0,14*(a*a+(u-a)*(a+b)));
        }
    }
    private readonly List<MossBolt> mossBolts=new();
    private readonly List<MossMark> mossSplashes=new();
    private readonly Dictionary<Bot,V> mossEyes=new();
    private readonly Dictionary<Base,V> mossCenters=new();
    private MossMark? mossNotice,peerMossNotice;
    private V mossPlayer;
    private int mossSequence;

    private void ResetMoss()
    {
        ClearOrdnance();mossBolts.Clear();mossSplashes.Clear();mossEyes.Clear();mossCenters.Clear();
        mossNotice=peerMossNotice=null;
    }
    private void LaunchMoss(Bot? owner,V origin,V direction,double power)
    {
        var delta=direction.Unit*Kits["moss"].Range;
        int side=owner==null?Side:owner.IsCt?-1:1;
        mossBolts.Add(new(++mossSequence,owner,side,origin,delta,Time,power,owner==null?Installed:Module.None));
        if(owner!=null)NearbyShot(owner,origin+delta,Kits["moss"]);
    }
    private MossDrop[] VisibleMoss()
    {
        if(mossBolts.Count==0)return Array.Empty<MossDrop>();
        var drops=new MossDrop[mossBolts.Count];
        for(int i=0;i<drops.Length;i++)
        {
            var b=mossBolts[i];double t=Time-b.Start;
            drops[i]=new(b.Id,b.At(t-.043),b.At(t)){Source=b.Owner?.Id??0,Age=t,Ionic=b.Side<0&&!Demolition};
        }
        return drops;
    }
    private void BeginMossFrame()
    {
        if(mossBolts.Count==0&&roundsInFlight.Count==0&&flying.Count==0&&Pulse is not {Burst:false})return;
        mossPlayer=lastEye;
        mossEyes.Clear();mossCenters.Clear();
        foreach(var b in Bots)if(b.Alive)mossEyes[b]=b.Eye;
        SaveCenters(home);SaveCenters(rival);
        void SaveCenters(Base team)
        {
            foreach(var b in team.Vehicles)if(b.Unit!=0&&b.AirUntil<=Time)mossCenters[b]=UnitCenter(b);
        }
    }
    private void TickMoss(Player player,double dt)
    {
        if(mossNotice is {} local&&Time-local.Time>.42)mossNotice=null;
        if(peerMossNotice is {} guest&&Time-guest.Time>.42)peerMossNotice=null;
        if(mossSplashes.Count>0)mossSplashes.RemoveAll(mark=>Time-mark.Time>.30);
        if(mossBolts.Count==0||dt<=0)return;
        if(!CanFight){mossBolts.Clear();return;}
        for(int i=0;i<mossBolts.Count;)
        {
            var bolt=mossBolts[i];
            double age=Time-bolt.Start,from=Math.Max(0,age-dt),to=Math.Min(age,MossDuration);
            bool resolved=false;
            for(int node=(int)Math.Floor(from/MossStep)+1;from<to&&node<=MossSegments;node++)
            {
                double next=Math.Min(to,node*MossStep);
                if(next<=from)continue;
                double u=Math.Clamp(1-(age-from)/dt,0,1),v=Math.Clamp(1-(age-next)/dt,0,1);
                if(SweepMoss(bolt,player,from,next,u,v)){resolved=true;break;}
                from=next;
            }
            if(!resolved&&age<MossDuration-1e-10){i++;continue;}
            if(!resolved)MarkMoss(bolt,MossDuration,bolt.At(MossDuration),MossTarget.Range);
            mossBolts.RemoveAt(i);
        }
    }

    // Subtract the movement of each target over this part of the frame.
    // Avoid sweeping through a teleport, a new pilot or a respawn.
    private readonly record struct ProjectileContact(double Fraction,MossTarget Kind,int Id,Base? Vehicle,Bot? Victim,V Eye)
    {
        public V Normal {get;init;}=default;
    }
    private ProjectileContact FirstContact(V a,V b,int ownerSide,Bot? owner,V origin,Player? player,double u,double v,bool includeEnd=false,double radius=0,Base? vehicle=null,bool fromVehicle=false,bool skipFriends=false)
    {
        // Trace uses 1 for an empty segment. Probe only the final boundary
        // by a millionth of a world unit, then clamp the contact to the real end.
        var line=b-a;
        double reach=includeEnd&&line.Length>1e-6?1+1e-6/line.Length:1;
        b=a+line*reach;
        var wall=FirstSolid(a,b,ownerSide,u,v,vehicle);
        double first=wall.Fraction;
        var kind=wall.Kind;
        int id=wall.Id;
        Bot? victim=null;
        V eye=default;
        void Actor(Bot? actor,V current,V previous,int side)
        {
            if(skipFriends&&side==ownerSide)return;
            var move=current-previous;
            if(move.Length>90)move=default;
            V start=a+move*(1-u),finish=b+move*(1-v);
            double f=HitBox(start,finish,current);
            if(radius>0&&f>=first)
            {
                // The tracked position is the leading tip. Sweep the casing
                // behind it, without extending the range past the tip.
                var offset=line.Unit*radius;
                double graze=HitBox(start-offset,finish-offset,current,radius);
                if(graze<first)
                {
                    var q=a+(b-a)*graze-offset;
                    var head=current-move*(1-u-(v-u)*graze);
                    var d=q-head;
                    var edge=head+new V(Math.Clamp(d.X,-13,13),Math.Clamp(d.Y,-13,13),Math.Clamp(d.Z,-64,7));
                    // A thin wall or a vehicle separating the two still wins.
                    if(FirstSolid(q,edge,ownerSide,u,v,vehicle).Fraction>=1)f=graze;
                }
            }
            if(f>=first)return;
            first=f;id=actor?.Id??0;kind=side==ownerSide?MossTarget.Ally:MossTarget.Actor;
            victim=actor;eye=current-move*(1-u-(v-u)*f);
        }
        foreach(var actor in Bots)
            if(actor.Alive&&!actor.Pilot&&actor!=owner)
                Actor(actor,actor.Eye,u==1?actor.Eye:mossEyes.GetValueOrDefault(actor,actor.Eye),actor.IsCt?-1:1);
        if((owner!=null||vehicle!=null||fromVehicle)&&player!=null&&!Dead&&!Driving&&!landingPlayer)Actor(null,player.Eye,mossPlayer,Side);
        if(!Demolition&&kind==MossTarget.Actor&&postsInPlay.Count>0)
        {
            int cover=CoveringStation(id,origin);
            if(cover>=0){kind=MossTarget.Station;id=cover;}
        }
        if(first<1)first=Math.Min(1-1e-12,first*reach);
        return new(first,kind,id,kind is MossTarget.Actor or MossTarget.Ally?null:wall.Vehicle,victim,eye){Normal=wall.Normal};
    }
    private bool SweepMoss(MossBolt shot,Player player,double t0,double t1,double u,double v)
    {
        V a=shot.At(t0),b=shot.At(t1);
        var wall=FirstContact(a,b,shot.Side,shot.Owner,shot.Origin,player,u,v,t1>=MossDuration-1e-10);
        var (first,kind,id,_,victim,eye)=wall;
        if(first>=1)return false;
        V point=a+(b-a)*first;
        double age=t0+(t1-t0)*first;
        bool personal=shot.Owner==null;
        var model=Kits["moss"];
        double damage=shot.Power,before=0,after=0;
        int guard=0,remaining=0;
        switch(kind)
        {
            case MossTarget.Actor:
                if(victim!=null)
                {
                    before=victim.Health;guard=victim.Vest;
                    if(personal&&point.Z>eye.Z-10)damage*=2.5;
                    Damage(victim,damage,personal,point,shot.Owner,source:shot.Origin,fired:model,shotModules:shot.Mods);
                    after=Math.Max(0,victim.Health);remaining=victim.Vest;
                }
                else
                {
                    before=Health;guard=Armor;
                    HurtPlayer(damage,player,shot.Origin,Balance.Impact(model),FinishEffect(model.Shape),shooter:shot.Owner);
                    after=Health;remaining=Armor;
                }
                if(shot.Owner is {} killer&&before>0&&after<=0)
                {
                    if(victim==null){Earn(killer);Record(killer.Id,0,killer.IsCt,Armory.Name(model,!Demolition&&killer.IsCt));}
                    killer.Kills++;PayBot(killer,Demolition?EliminationPay:280);
                }
                break;
            default:
                var change=StrikeSolid(kind,id,wall.Vehicle,shot.Side,model,damage,personal);
                before=change.Before;after=change.After;guard=change.Guard;remaining=change.Remaining;
                break;
        }
        if(personal&&before>after&&kind!=MossTarget.Station)
        {
            Hits++;
            if(kind is not (MossTarget.Actor or MossTarget.Hull or MossTarget.Base))Confirm(before-after,after<=0);
        }
        MarkMoss(shot,age,point,kind,id,before,after,guard,remaining);
        return true;
    }
    private void MarkMoss(MossBolt shot,double age,V point,MossTarget kind,int id=-1,
        double before=0,double after=0,int guard=0,int remaining=0)
    {
        var mark=new MossMark(shot.Id,shot.Owner?.Id??0,shot.Side,shot.Start+age,age,point,kind,id,before,after,guard,remaining);
        if(shot.Owner==null)RangeReport(kind==MossTarget.Range?Kits["moss"].Range:(point-shot.Origin).Length,kind,guard>remaining,true);
        {
            if(mossSplashes.Count>=32)mossSplashes.RemoveAt(0);
            mossSplashes.Add(mark);
        }
        MossMark? notice=mark.Loss>0||mark.Blocked?mark:null;
        if(shot.Owner==null)
        {
            mossNotice=notice;
            if(mark.Loss>0){dealt=mark.Loss;killUntil=mark.Finished?Time+.38:0;}
            else hitUntil=killUntil=0;
        }
        else if(shot.Owner==seat)peerMossNotice=notice;
        if(reviewHost!=null&&!IsGuest&&mossLog.Count<128)mossLog.Add(mark);
    }
}
