namespace CadDustLab;
public sealed partial class Combat
{
    // A finite manoeuvre, not flight mode. A diversion uses a new, checked
    // curve from the current point without snapping the vehicle to the floor.
    private readonly record struct GlidePath(V From,V To,double Rise,double Start,double Duration)
    {
        public V At(double t)
        {
            double u=Math.Clamp(t,0,1),h=u*u*(3-2*u);
            double arch=4*u*(1-u);
            return From+(To-From)*h+new V(0,0,Rise*arch*arch);
        }
    }

    private bool GravFree(Base b,V p)
    {
        if(!VehicleSpace(b.Unit,p,b.Course)||!ParkingClear(b.Unit,p,b))return false;
        var hull=new Bounds3(b.Unit,p,b.Course);
        if(!Driving&&!Dead&&hull.Depth(lastEye,lastCrouched)>0)return false;
        foreach(var bot in Bots)
            if(bot.Alive&&bot!=b.Driver&&hull.Depth(bot.Eye,bot==seat&&peerBody?.Crouched==true)>0)return false;
        return true;
    }

    private bool TraceGlide(Base b,V pad,double raise,double duration,out GlidePath path)
    {
        path=new(b.Position,pad,raise,Time,duration);
        if(!GravFree(b,pad))return false;
        int n=(int)Math.Ceiling(((b.Position-pad).Length+raise*2)/11);
        for(int i=1;i<n;i++)
            if(!GravFree(b,path.At((double)i/n)))return false;
        return true;
    }
    private void StartGlide()
    {
        Base b=home;
        if(!Driving||!Mount.Hovercraft(b.Unit,Machine(b))||!CanFight||b.Glide!=null)return;
        if(Time<b.GlideReady){Cue(Sound.Locked);return;}
        V axis=Heading(b.Course);
        bool scout=b.Unit==1;
        double reach=scout?565:468;
        for(int j=0;j<=4;j++)
        {
            var pad=Ride(b.Unit,b.Position+axis*(reach-56*j),b.Course);
            if(!TraceGlide(b,pad,scout?232:197,scout?1.56:1.82,out var path))continue;
            b.Glide=path;b.GlideReady=Time+(scout?6.6:8.25);
            b.RepairAfter=Time+path.Duration+.4;b.Service=null;
            b.RunUp=0;braking=false;glideSpeed=driveSpeed=0;
            Cue(Sound.Warp);
            return;
        }
        Show("Нет места для перелёта","No clear flight path");
        Cue(Sound.Locked);
    }

    private bool FlyGlider(Base b)
    {
        if(b.Glide is not {} run)return false;
        double t=Math.Clamp((Time-run.Start)/run.Duration,0,1);
        V target=run.At(t);
        // Brush sweeps are substepped even on a long tick. A landing that
        // was clear on takeoff can now contain a soldier or a new wall.
        int n=Math.Max(1,(int)Math.Ceiling((target-b.Position).Length/7));
        V delta=(target-b.Position)*(1.0/n);
        for(int i=0;i<n;i++)
        {
            var next=b.Position+delta;
            if(!GravFree(b,next))
            {
                if(Time<b.GlideRetry)return true;
                b.GlideRetry=Time+.18;
                for(int j=0;j<=16;j++)
                {
                    var q=j==0?b.Position:b.Position+Heading(b.Course+(j-1)*Math.PI*.25)*(j>8?196:104);
                    V pad=Ride(b.Unit,q,b.Course);
                    if(!TraceGlide(b,pad,24,.87,out var divert))continue;
                    b.Glide=divert;
                    if(b==home&&Driving)Show("Коррекция посадки","Landing adjusted");
                    return true;
                }
                return true;
            }
            b.Travel+=Across(next,b.Position);
            b.Position=next;
        }
        if(t>=1)
        {
            b.Position=run.To;b.Glide=null;b.GlideRetry=0;
            if(b==home&&Driving)Cue(Sound.Ready);
        }
        return true;
    }
}
