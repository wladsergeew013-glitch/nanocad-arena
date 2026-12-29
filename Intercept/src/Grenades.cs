namespace CadDustLab;

public sealed partial class Combat
{
    internal const double ArcDelay=8,OrbRadius=155,OrbLife=.72;
    private const int OrbSteps=48;

    private void Launch(CameraPose c,bool arc)
    {
        orbAt=Time;
        var aim=new V(Math.Sin(c.Yaw)*Math.Cos(c.Pitch),Math.Cos(c.Yaw)*Math.Cos(c.Pitch),Math.Sin(c.Pitch));
        orbOrigin=c.Eye-new V(0,0,9);
        orbEnd=arc?aim:orbOrigin+aim*420-new V(0,0,23);
        bool ionic=!Demolition&&Side<0;
        Pulse=new(orbOrigin,0,false){Tail=orbOrigin,Axis=aim,Launched=arc,Ionic=ionic};
        Cue(arc?ionic?Sound.IonLob:Sound.Lob:Sound.Throw);
    }

    private static V ArcPath(V origin,V axis,double u)=>origin+axis*(720*u)+new V(0,0,80*u*(1-u)-23*u);
    private V OrbPath(double u,bool arc)=>arc?ArcPath(orbOrigin,orbEnd,u):
        orbOrigin+(orbEnd-orbOrigin)*u+new V(0,0,248*u*(1-u));

    private void UpdateOrb(double dt)
    {
        if(arcReady>0&&Time>=arcReady)
        {
            arcReady=0;
            if(arcMode&&!Dead&&!Driving&&CanFight)Cue(Sound.Seal);
        }
        if(Pulse is not {} orb||dt<=0)return;
        if(!CanFight){Pulse=null;return;}
        double age=Time-orbAt;
        if(orb.Burst){Pulse=age>.46?null:orb with {Age=age};return;}
        double from=orb.Age/OrbLife,to=age>=OrbLife-1e-10?1:age/OrbLife;
        // Keep the hand throw's high arc. The launcher flies on a flatter arc.
        // Match every chord to actor and vehicle positions in that part of the frame.
        for(int step=(int)Math.Floor(from*OrbSteps)+1;from<to&&step<=OrbSteps;step++)
        {
            double next=Math.Min(to,step/(double)OrbSteps);
            if(next<=from)continue;
            double u=Math.Clamp(1-(age-from*OrbLife)/dt,0,1),v=Math.Clamp(1-(age-next*OrbLife)/dt,0,1);
            V a=OrbPath(from,orb.Launched),b=OrbPath(next,orb.Launched);
            var hit=FirstContact(a,b,Side,null,orbOrigin,null,u,v,next>=1);
            if(hit.Fraction<1||next>=1)
            {
                V axis=(b-a).Unit;
                V point=a+(b-a)*hit.Fraction;
                // Keep the source in front of the surface for cover tests.
                var p=hit.Fraction<1?point-axis*.75:point;
                Pulse=orb with{Position=p,Age=0,Burst=true,Axis=axis,Tail=p};
                orbAt=Time;
                ShellBurst(p,Side);
                var kind=hit.Fraction>=1?MossTarget.Range:hit.Kind;
                bool guarded=kind==MossTarget.Actor&&hit.Victim is {Vest:>0};
                BurstOrb(p,hit,kind);
                RangeReport((point-orbOrigin).Length,kind,guarded);
                return;
            }
            from=next;
        }
        var tail=OrbPath(Math.Max(0,to-.085),orb.Launched);
        V center=OrbPath(to,orb.Launched);
        Pulse=orb with{Position=center,Age=age,Tail=tail,Axis=age>0?(center-tail).Unit:orb.Axis};
    }

    private static double SplashWeight(double distance)=>Math.Clamp(1-distance/OrbRadius,0,1);
    private void BurstOrb(V p,ProjectileContact hit,MossTarget kind)
    {
        // Evaluate splash before damaging the wall or hull that stopped the round.
        // A wall that breaks on this frame still protects whoever is behind it.
        var cover=ExposedCover(p,Side,OrbRadius,210);
        bool credited=false;
        foreach(var b in Bots)
        {
            if(!b.Alive||!b.Enemy||b.Pilot)continue;
            if(kind==MossTarget.Station&&hit.Id<postsInPlay.Count&&postsInPlay[hit.Id].Driver==b.Id)continue;
            var center=b.Eye-new V(0,0,24);
            bool direct=kind==MossTarget.Actor&&hit.Victim==b;
            double weight=SplashWeight((p-center).Length);
            if(!direct&&(weight<=0||FireTrace(p,center)<.999))continue;
            var before=b.Health;
            Damage(b,direct?125:115*weight,true,center,item:"PULSE",source:p,impact:DamageType.Siege);
            credited|=before>b.Health;
        }
        if(credited)Hits++;
        if(Demolition)return;
        foreach(var s in sectors)
        {
            if(s.Hull<=0||s.Owner==Side)continue;
            if(kind==MossTarget.Flag&&s.Id==hit.Id)BreakTower(s.Id,240);
            else if(SplashWeight((p-s.Center).Length) is >0 and var w&&FireTrace(p,s.Center)>.999)BreakTower(s.Id,240*w);
        }
        if(Side<0)for(int j=0;j<posts.Count;j++)
        {
            var post=posts[j];
            if(post.Hull<=0)continue;
            double w=SplashWeight((p-post.Position).Length);
            if(kind==MossTarget.Post&&j==hit.Id)HitPost(j,200);
            else if(w>0&&FireTrace(p,post.Position)>.999)HitPost(j,200*w);
        }
        for(int j=0;j<postsInPlay.Count;j++)
        {
            var post=postsInPlay[j];
            if(post.East!=(Side>0)||!post.Active(Time))continue;
            double w=SplashWeight((p-post.Eye).Length);
            // An occupied station already intercepts splash through Damage/Covered.
            if(post.Driver>=0&&!(kind==MossTarget.Station&&j==hit.Id))continue;
            if(kind==MossTarget.Station&&j==hit.Id)HitStation(j,150,true);
            else if(w>0&&FireTrace(p,post.Eye)>.999)HitStation(j,150*w,true);
        }
        var baseCenter=Strongholds.Beacon(Side>0);
        if(kind is MossTarget.Base or MossTarget.Shield)StrikeBase(Side>0,370,true);
        else if((baseCenter-p).Length<175&&FireTrace(p,baseCenter)>.999)
            StrikeBase(Side>0,370*(1-(p-baseCenter).Length/175),true);
        if(Side>0&&factory is {} plant)
        {
            if(kind==MossTarget.Factory)HitFactory(175);
            else if((plant-p).Length<165&&FireTrace(p,plant)>.999)HitFactory(175-(plant-p).Length*175/165);
        }
        foreach(var unit in rival.Vehicles)
        {
            if(unit.Unit==0||unit.AirUntil>Time||unit.Unit!=1&&Pulse is not {Launched:true})continue;
            var center=UnitCenter(unit);
            double w=SplashWeight((center-p).Length);
            if(kind==MossTarget.Hull&&hit.Vehicle==unit)HitUnit(unit,140,true);
            else if(w>0&&FireTrace(p,center,target:unit)>.999)HitUnit(unit,140*w,true);
        }
        int visited=0;
        foreach(var wall in scene.Shelters)
        {
            if((visited&(1<<wall.Slot))!=0||!Sector.IsGrid(wall.Slot)&&wall.Side==Side)continue;
            var center=(wall.Low+wall.High)*.5;
            double w=kind==MossTarget.Facility&&hit.Id==wall.Slot?1:SplashWeight((p-center).Length);
            if(w<=0||w<1&&FireTrace(p,center)+.001<wall.Fraction(p,center,out _))continue;
            visited|=1<<wall.Slot;DamageFacility(wall.Slot,Side,250*w);
        }
        BlastCover(cover);
    }
}
