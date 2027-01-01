namespace CadDustLab;
public sealed partial class Combat
{
    // Match the standing hull in Scene.CanOccupy. Use feet, not eye height,
    // when a guest crouches or the player jumps against a standing soldier.
    private const double BodyWidth=32;
    private static bool SameLevel(V a,bool duck,V b,bool otherDuck=false)=>
        a.Z+8>b.Z-(otherDuck?30:64)+.1&&b.Z+8>a.Z-(duck?30:64)+.1;

    private bool BlockedByBot(Bot? moving,V from,V to,bool duck,Bot other)
    {
        if(other==moving||!other.Alive||Math.Abs(to.X-other.Eye.X)>=BodyWidth||
            Math.Abs(to.Y-other.Eye.Y)>=BodyWidth||!SameLevel(to,duck,other.Eye,other==seat&&peerBody?.Crouched==true))return false;
        return Closing(from,to,other.Eye,BodyWidth);
    }
    private bool NearCommander(V p,bool duck=false)=>!Dead&&!Driving&&!landingPlayer&&SameLevel(p,duck,lastEye,lastCrouched);
    internal bool PlayerBlocked(Player actor,V from,V to,bool duck)
    {
        if(FootBlocked(from,to,duck))return true;
        var moving=ReferenceEquals(actor,peerBody)?seat:null;
        if(moving!=null&&NearCommander(to,duck)&&Closing(from,to,lastEye,BodyWidth))return true;
        foreach(var b in Bots)if(BlockedByBot(moving,from,to,duck,b))return true;
        return false;
    }

    private bool StationBody(V from,V to,bool duck=false)
    {
        foreach(var pod in posts)
            if((pod.Hull>0||pod.Guarded==false&&pod.Expire>Time)&&SameLevel(to,duck,pod.Position)&&
                (to==from?Across(to,pod.Position)<CapsuleHull.Body:Closing(from,to,pod.Position,CapsuleHull.Body)))return true;
        foreach(var p in postsInPlay)
            if(p.Active(Time)&&SameLevel(to,duck,p.Eye)&&
               (to==from?Across(to,p.Eye)<PadRadius:Closing(from,to,p.Eye,PadRadius)))return true;
        return false;
    }

    // Final atomic check shared by automatic crew, human seating and rescue.
    private bool SpaceFor(Bot? who,V pos,bool onStation=false)
    {
        if(who!=null&&NearCommander(pos)&&Across(pos,lastEye)<BodyWidth)return false;
        foreach(var b in Bots)
            if(b!=who&&b.Alive&&SameLevel(pos,false,b.Eye,b==seat&&peerBody?.Crouched==true)&&
                Across(pos,b.Eye)<BodyWidth)return false;
        return !FootBlocked(pos,pos,atStation:onStation);
    }

    // A passing hull may cover a casualty during first aid. A short pull
    // towards open ground is allowed only out of that hull and into reach
    // of the medic. Never pull through a second vehicle or a static wall.
    private bool CanPull(V from,V to,V helper)
    {
        if(scene.Trace(from,to)<.999||FireTrace(helper,to)<.999||(helper-to).Length>ReachAid)return false;
        var lower=new V(0,0,38);
        if(scene.Trace(from-lower,to-lower)<.999)return false;
        for(int i=0;i<2;i++)foreach(var v in (i==0?home:rival).Vehicles)
        {
            if(v.Unit==0||v.AirUntil>Time)continue;
            var hull=new Bounds3(v.Unit,v.Position,v.Course);
            if(hull.Trace(from,to)>=.999&&hull.Trace(from-lower,to-lower)>=.999)continue;
            double prior=hull.Depth(from);
            if(prior<=0||hull.Depth((from+to)*.5)>=prior)return false;
        }
        return true;
    }
    private bool TryReviveSite(Bot? victim,V origin,V helper,out V spot)
    {
        if(scene.TryWalk(origin,default,out spot,32)&&Math.Abs(spot.Z-origin.Z)<=36&&SpaceFor(victim,spot))return true;
        // A medic or a moving unit may be leaning over this casualty.
        // Never teleport the revived unit behind cover or onto a roof.
        for(int ring=1;ring<=2;ring++)
        for(int i=0;i<12;i++)
        {
            double r=ring==1?37:53,angle=i*Math.PI/6;
            var step=new V(Math.Cos(angle)*r,Math.Sin(angle)*r,0);
            if(scene.TryWalk(origin,step,out spot,32)&&Math.Abs(spot.Z-origin.Z)<19&&
               CanPull(origin,spot,helper)&&
               SpaceFor(victim,spot))return true;
        }
        spot=default;return false;
    }
}
