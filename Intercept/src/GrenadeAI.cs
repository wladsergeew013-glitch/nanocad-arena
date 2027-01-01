namespace CadDustLab;

public sealed partial class Combat
{
    private static void SupplyExplosives(Bot b,Troop kind,int mask)
    {
        b.Charges=Army.Charges(kind,mask);
        b.Loaded=kind==Troop.Guard?Payload.Skip:Payload.Fragment;
        b.MineStock=kind==Troop.Engineer?1:0;
        b.Preparing=false;b.ThreatId=0;
        b.TossAt=b.TossThink=b.CheckMine=b.RetreatUntil=b.ThreatAt=0;
        b.ChargedAt=b.ReleasedAt=-100;
    }

    private LobPose BotCastPose(Bot b)
    {
        double after=Time-b.ReleasedAt;
        if(!b.Preparing&&(after<0||after>=.24||b.Pilot))return default;
        double age=Time-b.ChargedAt;
        double swing=b.Preparing?Math.Clamp((Time-b.TossAt+CastPoint)/LobPose.SwingDuration,0,LobPose.Launch):
            LobPose.Launch+(1-LobPose.Launch)*after/.24;
        return new(b.Loaded,Math.Clamp(age/.18,0,1),Math.Clamp(age/PullPinTime,0,1),
            Math.Clamp(age/.39,0,1),swing,-1){Active=true,Released=!b.Preparing};
    }

    private bool FriendlyClear(Bot b,V spot,Player player,double radius)
    {
        // Avoid throwing into the route of a friendly advance as well as a
        // crowd at the landing point. Check again at release.
        bool Safe(V eye)=>(spot-eye).Length>radius+28||FireTrace(spot,eye-new V(0,0,29))<.998;
        if(!b.Enemy&&!Dead&&!Driving&&!Safe(player.Eye))return false;
        foreach(var f in Bots)
        {
            if(f.IsCt!=b.IsCt||!f.Alive||f.Pilot)continue;
            if(!Safe(f.Eye))return false;
            if(f.Speed>10&&f.Waypoint<f.Path.Count&&
               !Safe(f.Eye+(f.Path[f.Waypoint]-f.Eye).Unit*Math.Min(87,f.Speed*.52)))return false;
        }
        foreach(var c in flying)if(c.Side==(b.IsCt?-1:1)&&(c.Landing-spot).Length<radius)return false;
        return true;
    }

    private static V ForwardOf(Bot b)=>new(Math.Sin(b.Heading),Math.Cos(b.Heading),0);
    private static double WindUp(Bot b)=>b.Loaded==Payload.Fragment?.72:.46;
    private static double BotFuse(Bot b)=>Payloads.Fuse(b.Loaded)-(b.Loaded==Payload.Fragment?WindUp(b)-PullPinTime:0);

    // Perception supplies the aim point. No target lookup while an enemy is
    // hidden. Only try an arc for recent contact behind cover or a visible group.
    private bool PlanLob(Bot b,Player player,bool memory)
    {
        if(b.Charges==0||b.Pilot||b.Preparing||b.RunningBlade||b.Project!=null||b.Helping>=0||
           b.Health<RatedHealth(b,36)||b.Id==builder||Scout(b)||b.TargetSerial!=0||Time<b.ReactAt||Time<b.TossThink||
           Time-b.LastSeen>1.55||b.LastKnown==default||Time-lastToss[b.IsCt?1:0]<.25||!CanFight)return false;
        var seen=b.LastKnown;
        V delta=seen-b.Eye;
        var ray=delta with{Z=0};
        double length=ray.Length;
        if(length<218||length>660||Math.Abs(delta.Z)>142||ray.Unit.Dot(ForwardOf(b))<.45)return false;
        b.TossThink=Time+.39+b.Id%7*.061;
        bool cover=FireTrace(b.Eye-new V(0,0,9),seen-new V(0,0,37))<.997;
        if(!cover)
        {
            if(memory)return false;
            bool clustered=b.Enemy&&!Dead&&!Driving&&b.TargetId!=-1&&(player.Eye-seen).Length<119&&
                SpotPlayer(b.Eye)&&FireTrace(b.Eye,player.Eye)>.999;
            if(!clustered)foreach(var f in Bots)
            {
                if(f.IsCt==b.IsCt||!f.Alive||f.Pilot||f.Id==b.TargetId||(f.Eye-seen).Length>119||
                    !SpotBot(f,b.Eye)||FireTrace(b.Eye,f.Eye)<.999)continue;
                clustered=true;break;
            }
            if(!clustered)return false;
        }
        double radius=Payloads.Radius(b.Loaded);
        var target=seen-new V(0,0,31);
        if(!FriendlyClear(b,target,player,radius*.61))return false;

        // Test a small set of throws with the same gravity, reflection and
        // fuse as the live projectile. Budget work across large armies.
        lastToss[b.IsCt?1:0]=Time;
        var start=CastOrigin(b.Eye,ray.Unit,b.IsCt?-1:1);
        var flight=seen-start;
        V chosen=default;
        double best=radius*.76;
        for(int k=0;k<5;k++)
        {
            double hang=k switch{0=>1.03,1=>1.29,2=>.79,3=>1.54,_=>1.19};
            double travel=k switch{0=>.79,1=>.81,2=>.7,3=>.89,_=>.96};
            if(b.Loaded==Payload.Skip)travel*=.91;
            double up=(flight.Z-58+.5*GravityLob*hang*hang)/hang;
            V velocity=(flight with{Z=0})*(travel/hang)+new V(0,0,up);
            if(velocity.Length>620)continue;
            var end=EndOfPath(new(start,velocity),b.IsCt?-1:1,b.Loaded,BotFuse(b));
            double miss=(end-target).Length;
            if(miss>=best||FireTrace(end,target)<.999||!FriendlyClear(b,end,player,radius))continue;
            chosen=velocity;best=miss;
            if(best<43)break;
        }
        if(chosen==default)return false;
        b.TossAim=chosen;
        b.Preparing=true;b.ChargedAt=Time;b.TossAt=Time+WindUp(b);
        b.NextShot=b.TossAt+.36;b.Burst=0;b.VeilEnd=0;
        return true;
    }

    private bool FinishLob(Bot b,Player player,double dt)
    {
        if(!CanFight||b.Pilot||b.Charges<1||b.Helping>=0){b.Preparing=false;return false;}
        double angle=Math.Atan2(b.TossAim.X,b.TossAim.Y);
        b.Heading+=Math.Clamp(Math.IEEERemainder(angle-b.Heading,Math.Tau),-4.3*dt,4.3*dt);
        if(Time<b.TossAt)return true;
        b.Preparing=false;b.TossThink=Time+1.5;
        var start=CastOrigin(b.Eye,ForwardOf(b),b.IsCt?-1:1);
        var end=EndOfPath(new(start,b.TossAim),b.IsCt?-1:1,b.Loaded,BotFuse(b));
        if((end-b.LastKnown).Length>Payloads.Radius(b.Loaded)||
           !FriendlyClear(b,end,player,Payloads.Radius(b.Loaded)))return false;
        AddLob(b.Loaded,b,start,b.TossAim,BotFuse(b));
        b.ReleasedAt=Time;
        b.Charges--;b.TossThink=Time+7.5;b.TargetId=0;
        WorldSound(Sound.Throw,b.Eye,true);
        return true;
    }

    // Only a seen projectile or a very close audible bounce starts an escape.
    // Time to react, and how far the trooper can actually run, both matter.
    private bool EvadeExplosive(Bot b,Player player,double dt)
    {
        if(b.Pilot||flying.Count==0)return false;
        AirCharge? danger=null;double soonest=double.MaxValue;
        bool Noticed(AirCharge c)
        {
            if(c.Id==b.ThreatId)return true;
            var relative=c.Motion.P-b.Eye;
            bool audible=c.Motion.Bounces>0&&relative.Length<161;
            return relative.Length<=330&&(audible||relative.Length<=110||ForwardOf(b).Dot(relative.Unit)>=-.32)&&
                FireTrace(b.Eye,c.Motion.P)>=.999;
        }
        foreach(var c in flying)
        {
            double left=c.Start+c.Delay-Time;
            if(c.Side==(b.IsCt?-1:1)&&c.Owner!=b||left>=soonest||left<0||
               (b.Eye-c.Landing).Length>Payloads.Radius(c.Kind)+56)continue;
            if(!Noticed(c))continue;
            danger=c;soonest=left;
        }
        if(danger==null){b.ThreatId=0;return false;}
        if(danger.Id!=b.ThreatId)
        {
            b.ThreatId=danger.Id;
            b.ThreatAt=Time+.14+(b.Id%6)*.041;
            b.RetreatUntil=0;
        }
        if(Time<b.ThreatAt)return false;
        if(b.Preparing){b.Preparing=false;b.TossThink=Time+1.2;}
        var blast=danger.Landing;
        var chest=b.Eye-new V(0,0,28);
        double radius=Payloads.Radius(danger.Kind);
        if(Time>=b.RetreatUntil)
        {
            b.RetreatUntil=Time+.29;
            double reach=Math.Min(198,Math.Max(12,soonest*214*BotPace(b)));
            bool watched=Time-b.LastSeen<3&&b.LastKnown!=default;
            bool Clear(V p)=>FireTrace(blast,p-new V(0,0,28))>.999;
            double Score(V p)
            {
                double d=(p-new V(0,0,28)-blast).Length;
                bool exposed=d<radius&&Clear(p);
                double safety=exposed?d-radius-100:Math.Min(45,d-radius)+47;
                // Prefer a shielded path over charging back into the last
                // known shooter's lane. Stopping in cover is also an option.
                if(watched)
                {
                    if(FireTrace(b.LastKnown,p)>.999)safety-=89;
                    if(FireTrace(b.LastKnown,(p+b.Eye)*.5)>.999)safety-=25;
                    safety+=Math.Clamp((Across(p,b.LastKnown)-Across(b.Eye,b.LastKnown))*.27,-41,32);
                }
                foreach(var c in flying)
                    if(c!=danger&&c.Side!=(b.IsCt?-1:1)&&(c.Landing-p).Length<Payloads.Radius(c.Kind)&&Noticed(c))safety-=115;
                return safety;
            }
            double best=Score(b.Eye);
            b.EscapeGoal=b.Eye;
            var away=(chest-blast) with{Z=0};
            double a=Math.Atan2(away.Y,away.X);
            for(int k=0;k<12;k++)
            {
                var dir=Heading(a+k*Math.Tau/12);
                V p=b.Eye;
                for(int s=0;s<6;s++)
                {
                    if(!scene.TryWalk(p,dir*(reach/6),out var q,47)||FootBlocked(p,q)||
                       Math.Abs(q.Z-p.Z)>31||BodyBlocked(b,q))break;
                    p=q;
                }
                if(Across(b.Eye,p)<9)continue;
                double score=Score(p);
                if(score<=best+.25)continue;
                best=score;b.EscapeGoal=p;
            }
        }
        var run=(b.EscapeGoal-b.Eye) with{Z=0};
        if(run.Length>5)
        {
            WalkBot(b,player,dt,run.Unit,Math.Min(226,run.Length/Math.Max(dt,.001)));
        }
        else if((chest-blast).Length>radius+23)return false;
        return true;
    }
}
