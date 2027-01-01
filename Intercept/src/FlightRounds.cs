namespace CadDustLab;

public readonly record struct MissileView(int Id,int Source,V Center,V Axis,double Travel,int Side,bool Rocket,bool Guided)
{
    public bool Cassette {get;init;}=false;
    public bool Grenade {get;init;}=false;
    public int Cannon {get;init;}=0;
}
public readonly record struct BlastView(int Id,V Center,double Start,int Side,bool Rocket,bool Breach=false)
{
    public bool Air {get;init;}=false;
    public double Radius {get;init;}=0;
    public V Direction {get;init;}=default;
    public bool Ground {get;init;}=false;
}
public sealed partial record CombatSnapshot
{
    public RocketReport RocketHit {get;init;}
    public double ShotMeters {get;init;}
    public bool OutOfReach {get;init;}
    public MossTarget Contact {get;init;}
    public bool GuardHit {get;init;}
    public bool Deflected {get;init;}
    public int StructureLeft {get;init;}=-1;
    public MissileView[] Flights {get;init;}=Array.Empty<MissileView>();
    public BlastView[] Bursts {get;init;}=Array.Empty<BlastView>();
}

public sealed partial class Combat
{
    // The slot and its object survive a trip back to the factory. A shot
    // belongs to the specific life observed when the trigger was pressed.
    private readonly record struct VehicleGeneration(int Serial,double LastLoss)
    {
        public VehicleGeneration(Base? vehicle):this(vehicle?.Serial??0,vehicle?.LostAt??0){}
        public bool Matches(Base vehicle)=>vehicle.Serial==Serial&&vehicle.LostAt==LastLoss;
    }

    private sealed class RoundFlight
    {
        public readonly int Id,Side;
        public readonly Bot? Owner;
        public readonly V Origin;
        public readonly WeaponSpec Model;
        public readonly double Power,Launched;
        public readonly VehicleGeneration Life;
        public readonly Module Mods;
        public V Center,Axis;
        public double Travel;
        public readonly double FlightLimit;
        public Base? Tracking;
        public int Ship;
        public bool Guided=>Tracking!=null||Ship!=0;
        public bool Rocket=>Model.Shape=="rocket";
        public bool Grenade=>Model.Id=="arc-shell";
        public int AntiArmor=>Grenade?140:Model.Id=="salvo"?180:270;
        public double Speed=>Grenade?720/OrbLife:Model.Id=="icebreaker"?WeaponMesh.InterceptorSpeed:Rocket?WeaponMesh.RocketSpeed:1680;
        public RoundFlight(int id,int side,Bot? owner,V origin,V axis,Base? target,WeaponSpec model,
            double power,Module mods,double time)
        {
            Id=id;Side=side;Owner=owner;Center=Origin=origin;Axis=axis.Unit;Tracking=target;Life=new(target);
            Model=model;Power=power;Mods=mods;Launched=time;
            FlightLimit=model.Id=="icebreaker"&&target?.Unit==3?WeaponMesh.PursuitRange:model.Range;
        }
    }
    private int flightSerial;
    private RocketReport rocketHit;
    private double distanceUntil,shotDistance;
    private MossTarget contact;
    private bool guardHit,deflected;
    private int structureLeft=-1;
    private void RangeReport(double length,MossTarget kind,bool shield=false,bool acid=false,bool stopped=false,int remaining=-1)
    {
        shotDistance=Math.Max(.01,length/36);
        contact=kind;guardHit=shield;deflected=stopped;structureLeft=remaining;
        distanceUntil=Time+.81;
        ContactSound(kind,shield,length,acid);
    }
    private readonly List<RoundFlight> roundsInFlight=new();
    private readonly List<BlastView> bursts=new();
    private void ShellBurst(V point,int side,bool air=false)
    {
        if(bursts.Count>=32)bursts.RemoveAt(0);
        bursts.Add(new(++flightSerial,point,Time,side,true){Air=air});
        WorldSound(Sound.Detonate,point,true);
    }
    private void ClearOrdnance()
    {
        rocketHit=default;distanceUntil=0;roundsInFlight.Clear();shells.Clear();bursts.Clear();tremors.Clear();ClearSight();
    }
    private int LaunchRound(Bot? owner,V origin,V axis,Base? track,WeaponSpec kit,double damage,int ship=0)
    {
        int team=owner==null?Side:owner.IsCt?-1:1;
        if(kit.Id=="icebreaker"&&!Tech.Has(BaseFor(team<0).Mask,Tech.Guidance))
        {
            track=null;ship=0;
        }
        var round=new RoundFlight(++flightSerial,team,owner,origin,axis,track,kit,damage,
            owner==null&&kit.Shape!="rocket"?Installed:Module.None,Time);
        round.Ship=ship;
        roundsInFlight.Add(round);
        if(owner==null)
        {
            if(kit.Id=="icebreaker")Cue(Side>0?Sound.Ignition:Sound.Rift);
        }
        else if(kit.Id=="icebreaker")WorldSound(team>0?Sound.Ignition:Sound.Rift,origin,true);
        else if(round.Grenade)WorldSound(team>0?Sound.Lob:Sound.IonLob,origin,true);
        else NearbyShot(owner,origin+round.Axis*110,kit);
        return round.Id;
    }
    private MissileView[] FlightView()
    {
        if(roundsInFlight.Count==0&&shells.Count==0&&deckRounds.Count==0)return Array.Empty<MissileView>();
        int count=Math.Min(roundsInFlight.Count,Math.Max(0,128-shells.Count-deckRounds.Count));
        var views=new MissileView[count+shells.Count+deckRounds.Count];
        for(int i=0;i<count;i++)
        {
            var r=roundsInFlight[i];
            views[i]=new(r.Id,r.Owner?.Id??0,r.Center,r.Axis,r.Travel,r.Side,r.Rocket,r.Guided){Cassette=r.Model.Id=="salvo",Grenade=r.Grenade};
        }
        foreach(var missile in deckRounds)views[count++]=missile.View;
        foreach(var s in shells)
            views[count++]=new(s.Id,-1,s.Point,s.Axis,s.Distance,s.Side,false,false){Cannon=Titan.Is(s.Unit)?s.Unit:s.Spec.Main.Kind+1};
        return views;
    }
    private void TickRounds(Player player,double dt)
    {
        if(bursts.Count>0)bursts.RemoveAll(p=>Time-p.Start>(p.Radius>0?1.52:.60));
        if(shells.Count>0&&dt>0)TickCannon(player,dt);
        if(roundsInFlight.Count==0||dt<=0)return;
        if(!CanFight){roundsInFlight.Clear();return;}
        for(int i=0;i<roundsInFlight.Count;)
        {
            var r=roundsInFlight[i];
            double t=Math.Max(Time-dt,r.Launched);
            bool done=false;
            while(t<Time-1e-10)
            {
                double step=Math.Min(.02,Math.Min(Time-t,(r.FlightLimit-r.Travel)/r.Speed));
                double u=Math.Clamp(1-(Time-t)/dt,0,1),v=Math.Clamp(u+step/dt,0,1);
                var a=r.Center;
                if(r.Guided)
                {
                    V towards=default;
                    if(r.Tracking is {} target)
                    {
                        var c=HullAim(target);
                        var moved=c-mossCenters.GetValueOrDefault(target,c);
                        if(target.Unit>0&&r.Life.Matches(target)&&target.AirUntil<=Time&&moved.Length<=110&&InSight(target,a,r.Side))
                        {
                            var delta=c-moved*(1-v)-a;
                            // Lead the observed velocity on crossing runs. Never
                            // predict across a teleport or reacquire a lost lock.
                            var drift=moved*(1/Math.Max(dt,1e-5));
                            double lead=Math.Min(.44,delta.Length/r.Speed);
                            towards=(delta+(drift.Length<=900?drift*lead:default)).Unit;
                        }
                    }
                    else if(cruiser is {} ship&&ship.Id==r.Ship&&SeeCruiser(ship,a,r.Side))
                        towards=(ship.Pose(Time-dt*(1-v)).Center-a).Unit;
                    double dot=towards.Dot(r.Axis);
                    if(dot<.23){r.Tracking=null;r.Ship=0;}
                    else
                    {
                        double arc=Math.Acos(Math.Min(dot,1)),turn=step*(r.Model.Id=="icebreaker"?5.1:2.9);
                        r.Axis=arc<=turn?towards:(r.Axis*Math.Sin(arc-turn)+towards*Math.Sin(turn)).Unit;
                    }
                }
                V b=a+r.Axis*(step*r.Speed);
                if(r.Grenade)b=ArcPath(r.Origin,r.Axis,(r.Travel+step*r.Speed)/720);
                var hit=FirstContact(a,b,r.Side,r.Owner,r.Origin,player,u,v,r.Travel+step*r.Speed>=r.FlightLimit-1e-7,
                    r.Model.Id=="icebreaker"?2.88:0);
                if(r.Owner!=null&&r.Rocket&&!r.Grenade&&r.Travel>=65)
                    PassingRocket(a,a+(b-a)*hit.Fraction,HearingEye,HearingYaw);
                if(hit.Fraction<1||r.Grenade&&r.Travel+step*r.Speed>=720-1e-7)
                {
                    r.Center=a+(b-a)*hit.Fraction;r.Travel+=step*r.Speed*hit.Fraction;
                    Detonate(r,hit,player,t+step*hit.Fraction);
                    done=true;break;
                }
                r.Travel+=step*r.Speed;r.Center=b;t+=step;
                if(r.Travel>=r.FlightLimit-1e-7)
                {
                    if(r.Owner==null)RangeReport(r.Travel,MossTarget.Range);
                    if(r.Rocket)ReportRocket(r,MossTarget.Range,-1,0,0,false,0,0);
                    AddImpact(new(r.Center,Time,false){Spark=true});
                    done=true;break;
                }
            }
            if(!done){i++;continue;}
            if(watchId==r.Id)
            {
                if(watchResult==LaunchResult.Flying)watchResult=LaunchResult.OutOfRange;
                watchEnd=Time+.66;
            }
            roundsInFlight.RemoveAt(i);
        }
    }
    private void Detonate(RoundFlight r,ProjectileContact hit,Player player,double at)
    {
        if(bursts.Count>=32)bursts.RemoveAt(0);
        // Keep the explosion on the exposed side of the impact plane.
        var p=r.Center-r.Axis*.9;
        var cover=r.Rocket?ExposedCover(p,r.Side,108,r.AntiArmor*.62,hit.Kind,hit.Id):null;
        if(r.Owner==null)RangeReport(r.Travel,hit.Kind,hit.Kind==MossTarget.Actor&&hit.Victim is {Vest:>0});
        bursts.Add(new(r.Id,p,at,r.Side,r.Rocket));
        WorldSound(r.Rocket?Sound.Detonate:Sound.Pulse,p,true);
        bool personal=r.Owner==null;
        bool credited=false;
        int hp=0,guard=0,bystanders=0,secondaryLoss=0;
        bool fatal=false;
        if(hit.Kind==MossTarget.Actor)
        {
            double direct=r.Power;
            if(!r.Rocket&&personal&&hit.Eye.Z-r.Center.Z<10)direct*=2.5;
            StrikeInfantry(hit.Victim,direct,true);
        }
        else if(hit.Kind is not (MossTarget.Ally or MossTarget.Breach or MossTarget.Extractor))
        {
            StructureChange changed;
            if(hit.Kind==MossTarget.Cruiser&&r.Model.Id is "icebreaker" or "salvo")
                changed=HitCruiser(hit.Id,r.Side,r.AntiArmor);
            else if(hit.Kind==MossTarget.Hull&&r.Rocket)
            {
                var target=hit.Vehicle!;
                int before=target.Hull;
                HitUnit(target,r.AntiArmor,personal,r.Model);
                changed=new(before,target.Hull,0,0);
            }
            else
            {
                // Preserve the heavy weapon's structure damage when replacing
                // its former instant trace. Only one object takes a direct hit.
                double amount=r.Rocket?r.AntiArmor:hit.Kind switch{
                    MossTarget.Hull=>100,MossTarget.Flag=>195,MossTarget.Base=>275,MossTarget.Factory=>185,_=>180};
                changed=StrikeSolid(hit.Kind,hit.Id,hit.Vehicle,r.Side,r.Model,amount,personal);
            }
            hp=Math.Max(0,changed.Before-Math.Max(0,changed.After));
            guard=Math.Max(0,changed.Guard-changed.Remaining);
            fatal=hp>0&&changed.After<=0;
            if(changed.Before>changed.After&&personal)
            {
                if(hit.Kind is not (MossTarget.Hull or MossTarget.Station or MossTarget.Base))
                    Confirm(changed.Before-changed.After,changed.After==0);
                if(hit.Kind!=MossTarget.Station)credited=true;
            }
        }
        if(r.Rocket&&hit.Kind is not (MossTarget.Ally or MossTarget.Shield or MossTarget.Station))
        {
            foreach(var bot in Bots)
                if(bot.Alive&&!bot.Pilot&&bot!=hit.Victim&&bot!=r.Owner&&bot.IsCt==(r.Side>0))
                    Splash(bot,bot.Eye);
            if(!personal&&r.Side!=Side&&!Dead&&!Driving&&!landingPlayer&&!(hit.Kind==MossTarget.Actor&&hit.Victim==null))
                Splash(null,player.Eye);
        }
        // A collapsed wall or extractor still stopped this round's fragments.
        if(hit.Kind is MossTarget.Breach or MossTarget.Extractor)
        {
            double force=r.Rocket?r.AntiArmor:r.Power;
            var change=hit.Kind==MossTarget.Breach?BreakPanel(hit.Id,r.Center,force):HitExtractor(hit.Id,r.Side,force);
            hp=change.Before-change.After;
            fatal=hp>0&&change.After==0;
            if(personal&&hp>0)Confirm(hp,false);
        }
        BlastCover(cover);
        bool destroyed=hit.Kind==MossTarget.Hull&&hit.Vehicle is {Hull:0};
        // A vehicle owns the fireball and its debris. Keep just the brief
        // contact flash on the armour so two explosions never hide one another.
        if(destroyed&&bursts.Count>0)bursts[^1]=bursts[^1] with{Breach=true};
        if(fatal&&hit.Kind is MossTarget.Cruiser or MossTarget.Breach or MossTarget.Extractor)destroyed=true;
        if(watchId==r.Id)watchResult=destroyed?LaunchResult.Destroyed:
            credited||hp>0&&hit.Kind is (MossTarget.Breach or MossTarget.Extractor)?LaunchResult.Hit:LaunchResult.Impact;
        if(credited)Hits++;
        if(r.Rocket)ReportRocket(r,hit.Kind,hit.Id,hp,guard,fatal,bystanders,secondaryLoss);
        void Splash(Bot? victim,V eye)
        {
            var chest=eye-new V(0,0,18);
            double distance=(chest-p).Length;
            if(distance>=108||FirstSolid(p,chest,r.Side).Fraction<.99999)return;
            StrikeInfantry(victim,(r.Model.Id=="salvo"?66:86)*(1-distance/108));
        }
        void StrikeInfantry(Bot? victim,double power,bool direct=false)
        {
            var type=direct&&r.Model.Id=="icebreaker"?DamageType.RocketContact:Balance.Impact(r.Model);
            double before=victim?.Health??Health;
            int shield=victim?.Vest??Armor;
            if(victim!=null)
                Damage(victim,power,personal,r.Center,r.Owner,source:r.Origin,fired:r.Model,shotModules:r.Mods,impact:type);
            else HurtPlayer(power,player,r.Origin,type,FinishEffect(r.Model.Shape),shooter:r.Owner);
            double after=Math.Max(0,victim?.Health??Health);
            int loss=(int)Math.Ceiling(before-after),spent=Math.Max(0,shield-(victim?.Vest??Armor));
            if(direct){hp=loss;guard=spent;fatal=after==0;}
            else if(loss+spent>0){bystanders++;secondaryLoss+=loss;}
            if(loss+spent>0&&personal)credited=true;
            if(r.Owner is {} killer&&(victim==null?Dead:!victim.Alive))
            {
                if(victim==null){Earn(killer);Record(killer.Id,0,killer.IsCt,Armory.Name(r.Model,!Demolition&&killer.IsCt));}
                killer.Kills++;PayBot(killer,Demolition?EliminationPay:280);
            }
        }
    }
}
