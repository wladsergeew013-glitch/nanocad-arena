namespace CadDustLab;

// The path, gun mount, collision volumes and rendering share one moving frame.
// X is the bow. At yaw = 0 the horizontal transverse axis points along world Y.
internal readonly record struct AirFrame(V Center,V Forward,V Across,V Up)
{
    internal static AirFrame At(V center,double yaw,double pitch,double bank)
    {
        var f=new V(Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(yaw)*Math.Cos(pitch),Math.Sin(pitch));
        var wing=new V(-Math.Sin(yaw),Math.Cos(yaw),0);
        wing=wing*Math.Cos(bank)+f.Cross(wing)*Math.Sin(bank);
        return new(center,f,wing,f.Cross(wing));
    }
    internal V Point(double x,double y,double z)=>Center+Forward*x+Across*y+Up*z;
    internal V Local(V p)
    {
        var d=p-Center;
        return new(d.Dot(Forward),d.Dot(Across),d.Dot(Up));
    }
}

public readonly record struct CruiserView(int Id,int Side,int Caller,V Patrol,double Started,int Hull)
{
    public const int Armor=810;
    public const double Altitude=1152; // 32 metres above the waterfront.
    internal const double Rise=180,OrbitRadius=342;
    public const double Radius=900,Entry=4,Orbit=18,Exit=Entry+2*Orbit,Lifetime=Exit+4,Fall=1.8;
    internal const double Scale=1.65,Lead=.96,Blast=150,Reload=1.36;
    internal const double GunInterval=.105;
    internal const int BurstSize=6;
    public V? Aim {get;init;}=default;
    public double GunAt {get;init;}=-10;
    public int Barrel {get;init;}=0;
    internal static V Rack(AirFrame pose,int sign)=>pose.Point(-26*Scale,56*sign*Scale,-39*Scale);
    internal static V Muzzle(AirFrame pose,V target,int sign)
    {
        V pivot=pose.Point(30*Scale,0,-36*Scale);
        V axis=(target-pivot).Unit,normal=axis.Cross(pose.Up);
        return pivot+(normal.Length<.01?pose.Across:normal.Unit)*(7*sign*Scale)+axis*(29*Scale);
    }
    public V? Mark {get;init;}=default;
    public CruiserLeg? Course {get;init;}=default;
    internal bool Commandable(int side,double time)=>side==Side&&Hull>0&&time>=Started&&time<Started+Exit-1;
    public double Fires {get;init;}=default;
    public double Lost {get;init;}=-1;
    public double HitAt {get;init;}=-10;
    internal double Remaining(double time)=>Math.Max(0,(Hull>0?Started+Lifetime:Lost+Fall)-time);
    internal bool Patrolling(double time)=>Hull>0&&time-Started>=Entry&&time-Started<Exit;
    internal bool Valid()=>Id>0&&Side is -1 or 1&&Caller>=0&&Hull is >=0 and <=Armor&&
        double.IsFinite(Patrol.Length)&&Fits(Patrol)&&double.IsFinite(Started)&&
        double.IsFinite(Fires)&&double.IsFinite(GunAt)&&Barrel is >=-1 and <=1&&
        (!Aim.HasValue||double.IsFinite(Aim.Value.Length))&&double.IsFinite(HitAt)&&double.IsFinite(Lost)&&(Hull>0?Lost<0:Lost>=Started)&&
        (Course is not {} leg||leg.Valid(Patrol,Started))&&
        (!Mark.HasValue||double.IsFinite(Mark.Value.Length)&&Mark.Value.X is >=TacticalView.West and <=TacticalView.East&&
            Mark.Value.Y is >=TacticalView.South and <=TacticalView.North&&Mark.Value.Z is >=-96 and <=Scene.SkyCeiling);
    internal static bool Fits(V p)=>p.X>=TacticalView.West+Radius&&p.X<=TacticalView.East-Radius&&
        p.Y>=TacticalView.South+Radius&&p.Y<=TacticalView.North-Radius;
    internal AirFrame Pose(double time)
    {
        const double turn=2*Math.PI/Orbit,r=OrbitRadius,speed=r*turn;
        double age=Math.Clamp((Hull>0?time:Lost)-Started,0,Lifetime);
        double at=Started+age;
        double tangent=Course==null&&age<Entry?age-Entry:Math.Max(0,age-Exit);
        double initial=Course?.ArrivalHeading??(Side<0?Math.PI:0);
        double orbit=Math.Max(0,Math.Min(Started+Exit,at)-(Course?.Arrival??Started+Entry));
        double yaw=initial+orbit*turn;
        double u=Math.Abs(tangent)/Entry;
        // The tangent has the same speed as the orbit at both joins. Easing
        // altitude and bank brings the deck level before the departure climb.
        double height=Altitude+Rise*u*u*(3-2*u);
        double pitch=Math.Atan2(Math.Sign(tangent)*Rise*6*u*(1-u)/Entry,speed);
        double bank=-.153*Math.Clamp(Math.Min(Course==null?age-Entry:1.5,Exit-age)/1.5,0,1);
        var center=new V(Patrol.X+r*Math.Sin(yaw)+tangent*speed*Math.Cos(yaw),
            Patrol.Y-r*Math.Cos(yaw)+tangent*speed*Math.Sin(yaw),height);
        if(Course is {} leg&&at<leg.Arrival)
            (center,yaw,pitch,bank)=leg.Fly(Math.Max(leg.Start,at));
        if(Hull==0)
        {
            double t=Math.Clamp(time-Lost,0,Fall);
            center+=new V(Math.Cos(yaw)*speed*t,Math.Sin(yaw)*speed*t,-149*t*t);
            pitch-=.26*t;bank+=Side*.72*t;
        }
        return AirFrame.At(center,yaw,pitch,bank);
    }
    internal double Intersect(V a,V b,double start,double end)
    {
        if(Hull<=0||Math.Max(a.Z,b.Z)<Altitude-180*Scale)return 1;
        V x=Pose(start).Local(a)*(1/Scale),y=Pose(end).Local(b)*(1/Scale);
        double best=1;
        void Box(double p,double q,double r,double s,double z,double h)
        {
            var volume=new ShelterWall(new(p,r,z),new(q,s,h),0);
            best=Math.Min(best,volume.Fraction(x,y,out _));
        }
        if(Side>0)
        {
            Box(-142,115,-39,39,-24,24);
            Box(114,171,-24,24,-14,13);
            Box(-76,14,-24,24,24,45);
            for(int i=-1;i<=1;i+=2)Box(-155,70,i*57-17,i*57+17,-17,16);
        }
        else
        {
            Box(-140,65,-42,42,-25,25);
            Box(-81,-28,-21,21,24,39);
            for(int i=-1;i<=1;i+=2)
            {
                Box(-121,71,i*63-17,i*63+17,-15,16);
                Box(56,167,i*27-15,i*27+15,-13,15);
            }
        }
        Box(8,52,-19,19,-45,-20);
        for(int i=-1;i<=1;i+=2)Box(-49,-6,i*56-12,i*56+12,-33,-14);
        return best;
    }
}

public sealed partial record CombatSnapshot
{
    public CruiserView? Cruiser {get;init;}
}

public sealed partial class Combat
{
    // One slot shared by both armies. An order owns it until departure or
    // breakup. A caller dying never redirects a missile to their replacement.
    private CruiserView? cruiser;
    private Bot? cruiserCaller;
    private object cruiserContact=new();
    private double cruiserSearch,previousFrame,interceptAt;
    private string CruiserProblem(V mark,int side,out bool blind,bool observer)
    {
        blind=false;
        if(cruiser!=null)return Language.Pick("Крейсер уже над полем","Airspace occupied");
        return PatrolProblem(mark,side,out blind,observer);
    }
    private string PatrolProblem(V mark,int side,out bool blind,bool observer)
    {
        blind=false;
        if(!CruiserView.Fits(mark))return Language.Pick("Сместите круг внутрь карты","Keep the circle inside the map");
        if(Strongholds.InCompound(mark,false)||Strongholds.InCompound(mark,true)||Strongholds.Reserved(mark,72))
            return Language.Pick("Защищённая зона штаба","HQ protected zone");
        blind=!Intel(mark,side<0);
        return observer&&blind?Language.Pick("Нет разведки в зоне","No sight in this area"):"";
    }
    private bool DispatchCruiser(V mark,Bot? issuer)
    {
        int team=issuer==null?Side:issuer.IsCt?-1:1;
        if(!Progression||!CanFight||CruiserProblem(mark,team,out _,issuer!=null)!="")return false;
        cruiser=new CruiserView(++strikeSerial,team,issuer?.Id??0,mark with{Z=64.03},Time,CruiserView.Armor);
        cruiserContact=new();cruiserCaller=issuer;
        cruiserSearch=Time+CruiserView.Entry;
        gunRounds=0;deckRounds.Clear();
        interceptAt=cruiserSearch+1.25;
        WorldSound(Sound.Flyby,cruiser.Value.Pose(Time).Center,true);
        JournalEvent(FormattableString.Invariant($"#{issuer?.Id??0}   Крейсер   {mark.X:0} {mark.Y:0}"));
        return true;
    }
    private StructureChange HitCruiser(int id,int side,int amount)
    {
        if(cruiser is not {Hull:>0} c||c.Id!=id||side==c.Side||amount<=0)return default;
        int left=Math.Max(0,c.Hull-amount);
        cruiser=c with{Hull=left,HitAt=Time};
        if(left==0)
        {
            cruiser=cruiser.Value with{Lost=Time,Mark=null,Fires=0,Aim=null};
            ShellBurst(c.Pose(Time).Center,c.Side,true);
            JournalEvent("Крейсер сбит");
            Show(c.Side==Side?"Союзный крейсер сбит":"Вражеский крейсер сбит",
                c.Side==Side?"Allied cruiser down":"Enemy cruiser down");
        }
        return new(c.Hull,left,0,0);
    }
    private void AircraftHit(Base attacker,int id,double damage,bool personal)
    {
        var change=HitCruiser(id,Machine(attacker)?-1:1,(int)Math.Round(damage));
        if(change.Before<=change.After)return;
        if(personal){Hits++;Confirm(change.Before-change.After,change.After==0);}
    }
    private static bool Exposed(V spot)=>
        !Strongholds.InCompound(spot,false)&&!Strongholds.InCompound(spot,true)&&!Strongholds.Reserved(spot,0);
    private void CruiserTick(Player player)
    {
        if(cruiser is not {} c)return;
        if(CanFight&&Progression&&deckRounds.Count>0)FlyDeckRounds(c,player);
        if(!CanFight||!Progression||c.Remaining(Time)<=0)
        {
            if(c.Hull<=0&&CanFight)ShellBurst(c.Pose(Time).Center,c.Side,true);
            cruiser=null;cruiserCaller=null;deckRounds.Clear();gunRounds=0;
            return;
        }
        if(c.Hull<=0)return;
        if(c.Mark.HasValue)
        {
            if(deckRounds.Count==0)
            {
                cruiser=c with{Mark=null,Fires=0};
                cruiserSearch=Time+CruiserView.Reload;
                gunRounds=0;
            }
            else if(gunRounds>0&&Time>=gunNext&&Time<c.Fires-.07&&c.Patrolling(Time))
            {
                // Actually reacquire between rounds. An infantryman leaving
                // the marked area can evade the rockets but still draw fire.
                GunPass(c,player);
                gunNext=Time+CruiserView.GunInterval;
                gunRounds--;
            }
            return;
        }
        if(!c.Patrolling(Time)||Time<cruiserSearch||Time-c.Started+CruiserView.Lead>=CruiserView.Exit)return;
        cruiserSearch=Time+.33;
        if(CruiserTarget(c,player,false) is not {} p)return;
        cruiser=c with{Mark=p,Aim=p,Fires=Time+CruiserView.Lead};
        BeginVolley(c,p);
        if(c.Side!=Side&&Across(p,HearingEye)<235)Cue(Sound.AirAlert);
    }

    private V? CruiserTarget(CruiserView c,Player player,bool gun)
    {
        V muzzle=c.Pose(Time).Point(30*CruiserView.Scale,0,-49*CruiserView.Scale);
        V? target=null;
        double best=double.MaxValue;
        void Acquire(V center,Base? vehicle=null)
        {
            if(!Exposed(center))return;
            double distance=(center-muzzle).Length;
            if(distance>FlightRules.WeaponRange)return;
            // Keep the requested sector first. Beyond it, allied observers
            // can relay a contact. A radar sweep alone grants no free shot.
            bool local=AirPass.Span(c.Patrol,center)<=CruiserView.Radius;
            double score=distance*(vehicle!=null?(gun?1:.74):(gun?.66:1))+(local?0:FlightRules.WeaponRange);
            if(score>=best||!local&&!Intel(center,c.Side<0,radar:false))return;
            var wall=FirstSolid(muzzle,center,c.Side);
            if(wall.Fraction<.99999&&(vehicle==null||wall.Vehicle!=vehicle))return;
            target=center;best=score;
        }
        foreach(var v in BaseFor(c.Side>0).Vehicles)
            if(v.Unit is >0 and not 3&&v.AirUntil<=Time)Acquire(UnitCenter(v),v);
        foreach(var b in Bots)
            if(b.Alive&&b.IsCt==(c.Side>0)&&SpotBot(b,muzzle))Acquire(b.Eye-new V(0,0,24));
        if(c.Side!=Side&&!Dead&&!Driving&&!landingPlayer&&SpotPlayer(muzzle))Acquire(player.Eye-new V(0,0,24));
        return target;
    }

    private void CruiserDamage(CruiserView ship,V hit,Player player)
    {
        bool local=ship.Side==Side,personal=local&&ship.Caller==0;
        var cover=ExposedCover(hit,ship.Side,CruiserView.Blast,95);
        var issuer=cruiserCaller;
        double Force(V center,Base? vehicle=null)
        {
            double d=(center-hit).Length;
            if(d>=CruiserView.Blast||!Exposed(center))return 0;
            var wall=FirstSolid(hit,center,ship.Side);
            if(wall.Fraction<.99999&&(vehicle==null||wall.Vehicle!=vehicle))return 0;
            return 1-d*d/(CruiserView.Blast*CruiserView.Blast);
        }
        foreach(var bot in Bots)
        {
            if(!bot.Alive||bot.Enemy!=local)continue;
            double amount=Force(bot.Eye-new V(0,0,24))*48;
            if(amount<=0)continue;
            Damage(bot,amount,personal,bot.Eye,issuer,"CRUISER",source:hit,shotModules:Module.None,impact:DamageType.Siege);
            if(!bot.Alive&&issuer!=null){issuer.Kills++;PayBot(issuer,280);}
        }
        if(!local&&!Dead&&!Driving&&!landingPlayer)
        {
            double amount=Force(player.Eye-new V(0,0,24))*48;
            if(amount>0)
            {
                HurtPlayer(amount,player,hit,DamageType.Siege,EndEffect.Burst);
                if(Dead&&issuer!=null)
                {issuer.Kills++;PayBot(issuer,280);Record(issuer.Id,0,issuer.IsCt,"CRUISER");}
            }
        }
        foreach(var unit in (local?rival:home).Vehicles)
        {
            if(unit.Unit==0||unit.Unit==3||unit.AirUntil>Time)continue;
            double amount=Force(UnitCenter(unit),unit)*98;
            if(amount>0)HitUnit(unit,amount,personal);
        }
        BlastCover(cover);
    }
}
