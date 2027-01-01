namespace CadDustLab;

// A packet contains the actual clipped stream, not a second, client-side trace.
// The three rings have roughly even spacing at the far end of the field.
public readonly record struct AuroraJet(int Source,double At,V Origin,V Axis,V Across,V Up,ushort[] Reach,V[] Contacts)
{
    public bool Ionic {get;init;}=default;
    public double Bearing {get;init;}=default;
    internal const int Rays=37;
    internal const int ContactLimit=8;
    private static readonly V[] disk=MakeDisk();
    private static V[] MakeDisk()
    {
        var result=new V[Rays];
        int i=1;
        for(int ring=1;ring<=3;ring++)
        for(int j=0;j<6*ring;j++)
        {
            double phi=(j+(ring%2==0?.5:0))*Math.Tau/(6*ring);
            result[i++]=new V(Math.Cos(phi),Math.Sin(phi),0)*(ring/3.0);
        }
        return result;
    }
    internal V Line(int ray)=>Axis+Across*disk[ray].X+Up*disk[ray].Y;
    public V End(int ray)=>Origin+Line(ray)*(Reach[ray]/65535.0);
    internal bool Valid()=>Reach is {Length:Rays}&&Contacts is {Length:<=ContactLimit}&&
        Origin.Length<50000&&Axis.Length is >1 and <722&&Across.Length<=108.01&&Up.Length<=108.01&&Contacts.All(v=>v.Length<50000);
}
// All three hosts, including the co-op guest, use the same end plane.
internal static class Nozzle
{
    internal const int Min=4,Default=12,Max=20;
    internal static int Clamp(int metres)=>Math.Clamp(metres,Min,Max);
    internal static double Width(int metres)=>4+(Default-Clamp(metres))*.25;
    internal static int Scroll(int metres,int key)=>Clamp(metres+(key==KeyActions.PreviousWeapon?1:key==KeyActions.NextWeapon?-1:0));
}
public readonly record struct AuroraResult(int Count,int Loss,bool Shield,bool Knockout,double At);
public sealed partial record CombatSnapshot
{
    public AuroraJet[] Streams {get;init;}=Array.Empty<AuroraJet>();
    public AuroraResult? HeatResult {get;init;}
    public int Viewer {get;init;}
    public int FlameMetres {get;init;}=Nozzle.Default;
}

public sealed partial class Combat
{
    private int flameMetres=Nozzle.Default;
    private readonly List<AuroraJet> streams=new(4);
    private readonly Dictionary<(MossTarget,int),SolidContact> heated=new();
    private readonly V[] heatContacts=new V[AuroraJet.ContactLimit];
    private AuroraResult? heatResult,peerHeatResult;
    private double torchSoundAt,torchHitAt;
    private AuroraJet reviewJet;
    private int heatSamples,heatHits,heatGroups,heatPeak,heatLoss,heatShields;

    private void ResetAurora()
    {
        flameMetres=Nozzle.Default;
        streams.Clear();heated.Clear();
        heatResult=peerHeatResult=null;
        torchSoundAt=torchHitAt=0;
    }
    private int StreamIndex(int id)
    {
        for(int i=0;i<streams.Count;i++)if(streams[i].Source==id)return i;
        return -1;
    }
    private static V HeatDirection(CameraPose camera)=>new(Math.Sin(camera.Yaw)*Math.Cos(camera.Pitch),
        Math.Cos(camera.Yaw)*Math.Cos(camera.Pitch),Math.Sin(camera.Pitch));
    private double HeatNext(double due,double period)
    {
        // Keep the cadence on the simulation clock when a frame ends after a
        // sample boundary. Never bank missed samples while the control is up.
        return (Time-due>=period?Time:due)+period;
    }
    private bool EmitAurora(CameraPose camera)
    {
        var direction=HeatDirection(camera);
        bool continuing=StreamIndex(0)>=0;
        nextShot=HeatNext(continuing?nextShot:Time,Weapon.Interval);
        LastShotDirection=direction;lastShot=-100;
        Shots++;magazines[Weapon.Id]--;
        CastAurora(null,null,camera.Eye,direction,Scoped,Weapon.Damage);
        return true;
    }
    private void FinishAuroraFrame(Player player,bool held)
    {
        if(heatResult is {} h&&Time-h.At>.22)heatResult=null;
        if(peerHeatResult is {} guest&&Time-guest.At>.22)peerHeatResult=null;
        for(int i=streams.Count-1;i>=0;i--)
        {
            var stream=streams[i];
            if(!CanFight||Time-stream.At>.105){streams.RemoveAt(i);continue;}
            if(stream.Source!=0)
            {
                bool live=false;
                foreach(var b in Bots)if(b.Id==stream.Source)
                {
                    live=b.Alive&&b.WeaponId=="aurora"&&(b!=seat||lastPeer is {Fire:true}&&b.ReloadUntil<=Time);
                    break;
                }
                if(!live)streams.RemoveAt(i);
                continue;
            }
            if(!held||Dead||Driving||MenuOpen||WeaponHidden||(Weapon.Shape=="flare"?reloadEnds>Time:LeftGun?.Shape!="flare"||leftDone>Time)||arcMode)
            {streams.RemoveAt(i);continue;}
            // Follow camera movement on intermediate frames without another charge.
            if(stream.At<Time&&((stream.Origin+stream.Axis-player.Eye-HeatDirection(player.Camera)*(flameMetres*36)).Length>.02))
                CastAurora(null,null,player.Eye,HeatDirection(player.Camera),Scoped,0);
        }
    }

    private void CastAurora(Bot? owner,Player? player,V eye,V axis,bool scoped,double power)
    {
        var spec=Kits["aurora"];
        int source=owner?.Id??0,side=owner==null?Side:owner.IsCt?-1:1;
        int previous=StreamIndex(source);
        bool apply=power>0;
        if(!apply&&previous<0)return;
        var right=new V(axis.Y,-axis.X,0).Unit;
        if(right.Length<.5)right=new(1,0,0);
        var up=right.Cross(axis).Unit;
        var offset=scoped?up*(-2):right*5.8-up*3.5;
        var origin=eye+offset*Math.Max(0,FireTrace(eye,eye+offset)-.001);
        int metres=owner==null?flameMetres:owner==seat?Nozzle.Clamp(lastPeer?.NozzleMetres??Nozzle.Default):Nozzle.Default;
        double reach=metres*36,radius=Nozzle.Width(metres)*18;
        var jet=new AuroraJet(source,apply?Time:streams[previous].At,origin,eye+axis*reach-origin,
            right*radius,up*radius,new ushort[AuroraJet.Rays],Array.Empty<V>()){Ionic=side<0&&!Demolition,Bearing=owner?.Heading??lastYaw};
        Span<V> ends=stackalloc V[AuroraJet.Rays];
        heated.Clear();
        for(int i=0;i<ends.Length;i++)
        {
            var line=jet.Line(i);
            var barrier=FirstSolid(origin,origin+line,side);
            // Round towards the source so a thin wall cannot be crossed on decode.
            jet.Reach[i]=(ushort)(Math.Clamp(barrier.Fraction,0,1)*65535);
            ends[i]=jet.End(i);
            if(apply&&barrier.Kind is not (MossTarget.Surface or MossTarget.Breach))heated.TryAdd((barrier.Kind,barrier.Id),barrier);
        }
        if(!apply)
        {
            streams[previous]=jet with{Contacts=streams[previous].Contacts};
            return;
        }

        int count=0,total=0,n=0;
        bool shield=false,down=false;
        void Note(double before,double after,V point)
        {
            int amount=(int)Math.Ceiling(before)-(int)Math.Ceiling(Math.Max(0,after));
            if(amount<=0)return;
            total+=amount;count++;down|=after<=0;
            if(n<heatContacts.Length)heatContacts[n++]=point;
        }
        void Reward(bool local)
        {
            if(owner==null)return;
            if(local){Earn(owner);Record(owner.Id,0,owner.IsCt,spec.Name);}
            owner.Kills++;PayBot(owner,Demolition?EliminationPay:280);
        }
        bool Shielded(int id)
        {
            if(Demolition||postsInPlay.Count==0)return false;
            int k=CoveringStation(id,origin);
            if(k<0)return false;
            heated.TryAdd((MossTarget.Station,k),new(0,MossTarget.Station,k,null));return true;
        }

        // Test an actor once even when many rays enter the same volume. Gather
        // all obstructions before changing any of them, including a destroyed wall.
        foreach(var b in Bots)
        {
            if(!b.Alive||b==owner||(b.IsCt?-1:1)==side||!HeatContact(origin,axis,reach,radius,ends,b.Eye,out var point)||Shielded(b.Id))continue;
            double before=b.Health;
            Damage(b,power,owner==null,point,owner,source:origin,fired:spec);
            Note(before,b.Health,point);
            if(!b.Alive)Reward(false);
        }
        if(player!=null&&side!=Side&&!Dead&&!Driving&&!landingPlayer&&HeatContact(origin,axis,reach,radius,ends,player.Eye,out var direct)&&!Shielded(0))
        {
            int before=Health;
            HurtPlayer(power,player,origin,DamageType.Heat,EndEffect.Heat,shooter:owner);
            Note(before,Health,direct);
            if(Dead)Reward(true);
        }
        foreach(var hit in heated.Values)
        {
            if(hit.Kind==MossTarget.Shield){shield=true;continue;}
            double amount=hit.Kind==MossTarget.Hull?power:power*.33;
            var change=StrikeSolid(hit.Kind,hit.Id,hit.Vehicle,side,spec,amount,owner==null);
            int loss=change.Before-change.After;
            if(loss>0){total+=loss;count++;down|=change.After<=0;}
        }
        if(n!=0)jet=jet with{Contacts=heatContacts.AsSpan(0,n).ToArray()};
        if(previous<0)streams.Add(jet);else streams[previous]=jet;
        AuroraResult? result=count==0&&!shield?null:new AuroraResult(count,total,shield,down,Time);
        if(owner==null)
        {
            if(Time>=torchSoundAt){Cue(Armory.Report(Kits["aurora"],!Demolition&&Side<0));torchSoundAt=Time+.145;}
            heatResult=result;mossNotice=null;
            dealt=total;hitUntil=killUntil=0;
            if(total>0)
            {
                Hits++;hitUntil=Time+.2;
                if(down)killUntil=hitUntil;
                if(down||Time>=torchHitAt){Cue(down?Sound.Down:Sound.Hit);torchHitAt=Time+.19;}
            }
            if(reviewHost!=null&&!IsGuest)
            {
                if(count>=heatPeak)reviewJet=jet;
                heatSamples++;heatLoss+=total;heatHits+=count;
                heatPeak=Math.Max(heatPeak,count);
                if(count>1)heatGroups++;
                if(shield)heatShields++;
            }
        }
        else
        {
            owner.FiredAt=-100;
            if(owner==seat)peerHeatResult=result;
            if(Time>=owner.TorchSoundAt&&(eye-lastEye).Length<810)
            {NearbyShot(owner,eye+jet.Axis,spec);owner.TorchSoundAt=Time+.21;}
        }
    }

    private static bool HeatContact(V origin,V axis,double reach,double radius,ReadOnlySpan<V> ends,V target,out V contact)
    {
        contact=default;
        var delta=target-new V(0,0,28)-origin;
        double depth=delta.Dot(axis);
        if(depth< -42||depth>reach+42)return false;
        var side=delta-axis*depth;
        if(side.Dot(side)>(radius+56)*(radius+56))return false;
        foreach(var end in ends)
        {
            double f=HitBox(origin,end,target);
            if(f>=1)continue;
            contact=origin+(end-origin)*f;return true;
        }
        return false;
    }
}
