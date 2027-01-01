namespace CadDustLab;
internal static partial class WorldArt
{
    private static Patch Bead(V at,V right,V up,double r,int tint)
    {
        var a=right*r;var b=up*r;
        return new(new[]{at+a,at+a*.5+b*.86,at-a*.5+b*.86,at-a,at-a*.5-b*.86,at+a*.5-b*.86},tint,FaceId:-5013);
    }
    private static IEnumerable<Patch> MossFlight(MossDrop drop,V eye,V right,V up,CombatSnapshot g)
    {
        double time=g.Time;
        // The leading bead stays at the simulated point. Join its tail to
        // the nozzle during ejection without moving the hit or the splash.
        if(drop.Source==g.Viewer&&g.Weapon.Id=="moss"&&drop.Age<.115&&!g.ShoulderView&&!g.Hidden&&!g.Dead)
        {
            var tip=ViewModels.Muzzle(g);
            double focal=g.Scoped?720/Math.Tan(g.Fov*Math.PI/360):720;
            V from=eye+(up.Cross(right)+(right*tip.X+up*tip.Y)*(1/focal))*24;
            double t=Math.Clamp((drop.Age-.05)/.065,0,1);
            drop=drop with{Tail=from+(drop.Tail-from)*t};
        }
        var p=drop.Center;double distance=(p-eye).Length;
        if(distance<24)yield break;
        double r=Math.Min(5.6,distance*.014);
        var axis=(p-drop.Tail).Unit;var side=axis.Cross(eye-p).Unit;
        if(side.Length<.5)side=right;
        var back=(eye-p).Unit;
        yield return new(new[]{p-side*r*.8,p+side*r*.8,drop.Tail},drop.Ionic?0x0FCD9C:0x75BE24,FaceId:-5013);
        yield return Bead(p,right,up,r,drop.Ionic?0x50F893:0x96E72C);
        yield return Bead(p+back*.7,right,up,r*.68,0xD5FF58);
        yield return Bead(p+back+up*(r*.23)-right*(r*.17),right,up,r*.32,0xFFFFDB);
        for(int i=1;i<=4;i++)
        {
            double phase=drop.Shot+i*2.39+time*11;
            var mote=p+(drop.Tail-p)*(i*.2)+(right*Math.Cos(phase)+up*Math.Sin(phase))*r*(1+i*.36);
            if((eye-mote).Length>32)yield return Bead(mote,right,up,r*(.39-i*.045),i%2==0?0xA6EB24:0xDAFF70);
        }
    }
    private static IEnumerable<Patch> MossSplash(MossMark mark,V eye,V right,V up,double time)
    {
        double u=Math.Clamp((time-mark.Time)/.30,0,1);
        var toward=eye-mark.Point;
        if(u>=1||toward.Length<5)yield break;
        double scale=Math.Min(1,toward.Length/170);
        var p=mark.Point+toward.Unit*(scale*2);
        if(mark.Kind==MossTarget.Range)
        {
            for(int i=0;i<5;i++)
            {
                double a=i*Math.Tau/5;
                yield return Bead(p+(right*Math.Cos(a)+up*Math.Sin(a))*(2+u*11)-up*(u*u*10),right,up,2.7*(1-u),0x92C546);
            }
            yield break;
        }
        int color=mark.Blocked?0x52BFFF:mark.Loss>0?0xB7FE39:0x91CE38;
        var burst=scale*(1-u);
        if(u<.55)yield return Bead(p,right,up,8*burst,mark.Blocked?0xD8FAFF:0xE2FF92);
        for(int i=0;i<9;i++)
        {
            double angle=i*Math.Tau/9+mark.Shot;
            var axis=right*Math.Cos(angle)+up*Math.Sin(angle);
            var offset=axis*scale*(6+u*(mark.Blocked?23:19+i%3*7));
            var spot=p+offset-(mark.Blocked?default:Z*(scale*20*u*u));
            yield return Bead(spot,right,up,burst*(2.5+i%3*.75),color);
            if(i%2==0&&!mark.Blocked)
                yield return Bead(spot-offset*.33,right,up,burst*1.72,0xD8FF76);
        }
    }
    private static IEnumerable<Patch> Emission(Trail shot,double t,V side,V right,V up)
    {
        V a=shot.Start,b=shot.End,d=b-a;
        Patch Star(V p,double size,int color)
        {
            V Ray(double angle)=>right*Math.Sin(angle)*size+up*Math.Cos(angle)*size;
            return new(new[]{p+Ray(0),p+Ray(1.05),p+Ray(2.1),p+Ray(3.14),p+Ray(4.19),p+Ray(5.24)},color,FaceId:-5013);
        }
        Patch Beam(V l,V r,double half,int c)=>new(new[]{l-side*half,r-side*half,r+side*half,l+side*half},c,FaceId:-5013);
        if(shot.Kind==TrailKind.Bullet)
        {
            // Short streaks with gaps between rounds, never a travelling orb.
            var axis=d.Unit;
            double length=d.Length;
            double front=length*Math.Min(1,.19+1.42*t);
            V head=a+axis*front;
            double tail=Math.Min(front,shot.Machine?112:76);
            double alpha=Math.Min(1,(1-t)*3);
            int hot=shot.Machine?0xD6FFFC:0xFFEDB1;
            if(t<.44)
            {
                double flare=1-t/.44;
                yield return Star(a,5*flare,shot.Color);
                yield return Beam(a,a+axis*Math.Min(length,17*flare),2.3*flare,hot);
            }
            yield return Beam(head-axis*tail,head,.74*alpha,shot.Color);
            yield return Beam(head-axis*(tail*.47),head,.39*alpha,hot);
            if(!shot.Miss&&t>.55)
            {
                double spread=(t-.55)*26;
                for(int j=0;j<3;j++)
                {
                    var spur=up*Math.Cos(j*2.39+t)+right*Math.Sin(j*2.39+t)-axis*.84;
                    yield return Beam(b+spur*(spread*.23),b+spur*spread,.66*alpha,shot.Color);
                }
            }
            yield break;
        }
        if(shot.Kind==TrailKind.Service)
        {
            double glow=Math.Min(1,4*(1-t));
            yield return Beam(a,b,1.05*glow,0x16999D);
            yield return Beam(a,b,.46*glow,shot.Color);
            for(int i=0;i<3;i++)
            {
                var p=a+d*((t+i/3d)%1);
                yield return Star(p,2.1*glow,0xCCFFF6);
            }
            yield break;
        }
        if(shot.Kind==TrailKind.Laser)
        {
            if(shot.Machine&&shot.Size>3)
            {
                double pulse=Math.Min(1,2.4*(1-t));
                yield return Beam(a,b,shot.Size*pulse*2.35,0x299DCE) with{Opacity=38};
                yield return Beam(a,b,shot.Size*pulse*1.52,0x31C5C6) with{Opacity=70};
                yield return Beam(a,b,3.2*pulse,0x168DB6);
                yield return Beam(a,b,2.06*pulse,shot.Color);
                yield return Beam(a,b,1.04*pulse,0xEDFFFD);
                // The emitter is a lens, the impact throws a fan of hot fragments.
                yield return Star(a,13*pulse,0x7DF9E3) with{Opacity=72};
                yield return Star(a,7*pulse,0xE2FFFF);
                yield return Star(b,14*pulse,0x52FFE1) with{Opacity=66};
                yield return Star(b,5.5*pulse,0xF5FFFF);
                double seed=shot.Time*77;
                for(int i=0;i<7;i++)
                {
                    double phi=seed+i*2.39996;
                    V axis=right*Math.Cos(phi)+up*Math.Sin(phi);
                    V outward=axis*(10+3.1*i)-d.Unit*(6+i*1.65);
                    V tip=b+outward*(.44+t)-Z*(t*t*10);
                    V width=(right*Math.Sin(phi)-up*Math.Cos(phi))*pulse*(1+i%3*.37);
                    V tail=tip-outward*.42;
                    yield return new(new[]{tip,tail+width,tail-width},i%3==0?0x70D7FD:0xFFE9AC,FaceId:-5013);
                }
                yield break;
            }
            yield return Beam(a,b,1.92*(1-t),0x1986EF);
            yield return Beam(a,b,.99*(1-t),0x74EFFF);
            yield return Beam(a,b,.42*(1-t),0xFFFFFF);
            yield return Star(b,12*(1-t),0x86F8FF);yield break;
        }
        if(shot.Kind==TrailKind.Shell&&t<.29)
        {
            yield return Star(a,shot.Size*2.7*(1-t*3),0xFF8A28);
            yield return Star(a,shot.Size*1.6*(1-t*3),0xFFF9AE);
        }
        if(shot.Kind==TrailKind.Plasma)
        {
            V q=a+d*Math.Min(1,1.18*t);
            yield return Star(q,6,shot.Color);
            for(int j=1;j<=4;j++)
                yield return Star(q-d.Unit*j*4+side*(Math.Sin(j*4+16*t)*4),1.9,shot.Color);
        }
        if(t<.68||shot.Kind==TrailKind.Scatter)yield break;
        double phase=(t-.68)/.32;
        var radius=shot.Size*(1+4*phase);
        int color=shot.Kind switch{TrailKind.Plasma=>0xB49AFF,_=>0xFF893D};
        for(int i=0;i<7;i++)
        {
            V outward=right*Math.Cos(i*2.39)+up*Math.Sin(i*2.39);
            yield return Star(b+outward*radius,shot.Size*(1.3-phase),color);
        }
    }
}
