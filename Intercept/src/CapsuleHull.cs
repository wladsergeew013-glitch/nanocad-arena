namespace CadDustLab;

// A pod's position is the standing eye anchor used by the navigation system.
// All shell dimensions and contact tests are measured from its ground plane.
internal static class CapsuleHull
{
    internal const double Half=44, Floor=7, Lintel=100, Height=124, Cannon=136;
    internal const double Gap=70, Exit=90, Body=70, Separation=146, Turret=114, Box=91, Pole=88, Tower=138;
    internal const double RampTime=.42;
    internal static readonly V Up=new(0,0,1);
    internal static V Ground(V spot)=>spot-Up*64;
    internal static V Mount(V spot)=>Ground(spot)+Up*Cannon;
    internal static V Axis(int index)=>index switch
    {
        0=>new(1,0,0),1=>new(0,-1,0),2=>new(-1,0,0),_=>new(0,1,0)
    };

    // The chamfer follows Mesh.Bevel's .36 corner cut. Only the base plate
    // crushes infantry. The projecting feet and exhaust are not a blast radius.
    internal static V Corner(int index)
    {
        var d=Axis(index/2%4);
        return (d+Up.Cross(d)*(index%2==0?.64:-.64))*Half;
    }
    internal static bool Under(V spot,V eye,bool duck)
    {
        double x=Math.Abs(eye.X-spot.X),y=Math.Abs(eye.Y-spot.Y);
        return x<=Half&&y<=Half&&x+y<=Half*1.64&&
            eye.Z+8>spot.Z-64&&eye.Z-(duck?30:64)<spot.Z-10;
    }
    internal static bool Intersects(V spot,ShelterWall piece)
    {
        var bottom=Ground(spot);
        return piece.High.X>spot.X-56&&piece.Low.X<spot.X+56&&piece.High.Y>spot.Y-56&&
            piece.Low.Y<spot.Y+56&&piece.High.Z>bottom.Z&&piece.Low.Z<bottom.Z+Height;
    }
    internal static double Hit(V from,V to,V spot)
    {
        var bottom=Ground(spot);
        var shell=new ShelterWall(bottom-new V(Half,Half,0),bottom+new V(Half,Half,Height),0);
        return shell.Fraction(from,to,out _);
    }
}

public sealed partial class Combat
{
    private bool OpenForPod(V site)
    {
        if(!scene.OpenColumn(site))return false;
        for(int i=0;i<8;i++)
        {
            V offset=CapsuleHull.Corner(i);
            if(!scene.TryWalk(site,offset*.86,out var edge,14)||Math.Abs(edge.Z-site.Z)>14||
                !scene.OpenColumn(site+offset)||scene.Trace(site,site+offset)<.999)return false;
        }
        return true;
    }

    private bool RampClear(V spot,V exit)
    {
        var d=(exit-spot).Unit;
        bool InDoor(V eye,bool duck)
        {
            if(CapsuleHull.Under(spot,eye,duck)||!SameLevel(spot,false,eye,duck))return false;
            V line=eye-spot;
            double along=Math.Clamp(line.Dot(d),0,CapsuleHull.Exit);
            return Across(eye,spot+d*along)<BodyWidth+2;
        }
        if(!Dead&&!Driving&&InDoor(lastEye,lastCrouched))return false;
        foreach(var b in Bots)if(b.Alive&&InDoor(b.Eye,b==seat&&peerBody?.Crouched==true))return false;
        return true;
    }

    // A once-only landing contact, never a projectile or a radial explosion.
    // Environment kills award neither team score, kit XP nor streak credits.
    private void TouchDown(DropPod pod,Player player)
    {
        bool Contact(V eye,bool duck)=>CapsuleHull.Under(pod.Position,eye,duck)&&scene.Trace(pod.Position,eye)>.999;
        double Fatal(double hp,Plating suit)=>(hp+1)/Balance.Factor(DamageType.Collision,suit);
        if(pod.Id!=0&&!Dead&&!Driving&&Contact(player.Eye,player.Crouched))
        {
            HurtPlayer(Fatal(Health,suit==2?Plating.Heavy:suit==1?Plating.Medium:Plating.Light),
                player,kind:DamageType.Collision,ending:EndEffect.Crushed);
            if(Dead)Record(-1,0,Side>0,"DROP");
        }
        foreach(var victim in Bots)
        {
            if(victim.Id==pod.Id||!victim.Alive||!Contact(victim.Eye,victim==seat&&peerBody?.Crouched==true))continue;
            Damage(victim,Fatal(victim.Health,BotArmor(victim)),false,victim.Eye,item:"DROP",impact:DamageType.Collision);
        }
    }

    // Advance the actual actor, so the first-person camera, world mesh, hit
    // volume and remote peers all use one ramp position during disembarkation.
    private Outpost Unload(Outpost post,Player player)
    {
        if(post.Rider<0)return post;
        var b=post.Rider==0?null:Bots.FirstOrDefault(x=>x.Id==post.Rider);
        if(post.Rider==0?Dead||Driving:b==null||!b.Alive)return post with{Rider=-1};
        double u=Math.Clamp((Time-post.Landed-.095)/(CapsuleHull.RampTime-.095),0,1);
        double progress=u*u*(3-2*u);
        var walk=post.Exit-post.Position;
        double yaw=Math.Atan2(walk.X,walk.Y);
        var pos=post.Position+walk*progress+CapsuleHull.Up*(CapsuleHull.Floor*Math.Max(0,1.0-Math.Max(0,progress-.46)/.54));
        if(b==null)
        {
            player.Disembark(pos);
            lastEye=pos;lastCrouched=false;
        }
        else
        {
            b.Eye=pos;b.Heading=yaw;b.Speed=4*u*(1-u)*244;
            b.WalkPhase=progress*1.48;
        }
        return u>=1?post with{Rider=-1}:post;
    }
}
