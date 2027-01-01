namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    // Ages only. The receiver does not need to extrapolate from fire rate
    // (and must not eject a burst for a single short trigger pull).
    public double[] SpentBrass {get;init;}=Array.Empty<double>();
}

public sealed partial class Combat
{
    private readonly Queue<double> spentCases=new(10);
    private void Spent(WeaponSpec gun)
    {
        if(Discharge.For(gun,false).Casing==0)return;
        if(spentCases.Count>=10)spentCases.Dequeue();
        spentCases.Enqueue(Time);
    }
    private double[] Brass(WeaponSpec gun)
    {
        while(spentCases.TryPeek(out double t)&&(Time<t||Time-t>.55))spentCases.Dequeue();
        if(spentCases.Count==0||Dead||Driving||Discharge.For(gun,false).Casing==0)return Array.Empty<double>();
        var ages=spentCases.ToArray();
        for(int i=0;i<ages.Length;i++)ages[i]=Time-ages[i];
        return ages;
    }
}

public static partial class ViewModels
{
    private readonly record struct Offset(double Cos,double Sin,double X,double Y)
    {
        internal V Move(V p)=>new((p.X-330)*Cos-(p.Y+300)*Sin+330+X,(p.X-330)*Sin+(p.Y+300)*Cos-300+Y,0);
        internal bool Static=>Cos==1&&Sin==0&&X==0&&Y==0;
    }
    private static Offset Position(CombatSnapshot game)
    {
        double speed=game.Scoped?0:Math.Min(1,game.MoveSpeed/180);
        double phase=game.WalkPhase*Math.Tau;
        double reload=Math.Sin(Math.PI*game.Reload);
        // The elbow absorbs the short impulse of a braced barrel cluster.
        double weight=game.Weapon.Id=="cyclone"?.42:game.Weapon.Id=="m249"?.77:1;
        double kick=game.Recoil*weight;
        double tilt=reload*.32+kick*(game.Scoped?.008:.027);
        bool dropping=game.Weapon.Id=="icebreaker"&&game.Calls.Discard>0;
        double dx=Math.Sin(phase)*6*speed+kick*(game.Scoped?2:9)+reload*(dropping?224:-96);
        double dy=Math.Abs(Math.Cos(phase))*6*speed+kick*(game.Scoped?7:16)-reload*(dropping?523:120)-(game.Sprint?58:0);
        if(game.Arm is {Active:true,Punch:>0,Left:null})
        {
            var a=new DriveFist(game.Arm.Punch);
            tilt+=a.Coil*.063-.162*a.Extend;
            dx+=a.Extend*125-a.Coil*37;
            dy-=a.Extend*114+a.Coil*23;
        }
        return new(Math.Cos(tilt),Math.Sin(tilt),dx,dy);
    }
    internal static V Muzzle(CombatSnapshot game)
    {
        var tip=Position(game).Move(Select(game).Tip);
        return game.LeftHanded?Flip(tip):tip;
    }
    private static void Flare(List<ScreenPolygon> shapes,CombatSnapshot game,V p)
    {
        var desc=Discharge.For(game.Weapon,Armory.Machine(game));
        bool stream=desc.Path==ShotShape.Heat&&game.Streams.Any(j=>j.Source==game.Viewer);
        double age=game.ShotAge;
        if(!stream&&!game.Flash&&(desc.Casing==0||age>.28))return;
        double seed=game.ShotIndex*2.813;
        double length=desc.Flash*(game.Scoped?.72:1)*(.93+.15*Math.Cos(seed));
        var axis=game.Scoped?new V(0,1,0):new V(-p.X,-p.Y,0).Unit;
        if(axis.Length<.25)axis=new(0,1,0);
        V across=new(axis.Y,-axis.X,0);
        if(!game.Scoped)p+=axis*(game.Weapon.Id=="cyclone"?34:desc.Casing>0?16:12);
        V P(double d,double r)=>p+(axis*d+across*r)*length;
        void Wash(V c,double rx,double ry,int color,double opacity,double phi=0)
        {
            if(opacity<2)return;
            var pts=new V[10];
            for(int i=0;i<pts.Length;i++)
            {
                double a=Math.Tau*i/pts.Length;
                double jitter=1+.088*Math.Sin(3*a+phi);
                pts[i]=c+(axis*(rx*Math.Cos(a))+across*(ry*Math.Sin(a)))*(jitter*length);
            }
            AddPanel(shapes,new(pts,color){Opacity=(byte)Math.Min(255,opacity)});
        }
        void Ray(V start,V end,double size,int tone,int alpha)
        {
            var dir=end-start;
            V width=new V(dir.Y,-dir.X,0).Unit*(length*size);
            AddPanel(shapes,new(new[]{start-width,start+width,end+width*.08,end-width*.08},tone){Opacity=(byte)alpha});
        }
        if(!game.Flash&&!stream)
        {
            double k=age/.28;
            for(int i=0;i<3;i++)
            {
                V q=P(.36+i*.13,.09*Math.Cos(i+seed))+new V(6*Math.Sin(k+i),k*(29+9*i),0);
                Wash(q,.11+.29*k,.14+.21*k,0xBDD2DE,39*(1-k),i+k);
            }
            return;
        }
        if(game.ArcMode)
        {
            int glow=Armory.Machine(game)?0x63FFEE:0xFFA64A;
            for(int i=1;i<=5;i++)
                Wash(P(.18+i*.105,Math.Sin(seed+i)*.18),.56,.31+i*.041,i<3?glow:0xD4DBDE,83-i*9,seed+i);
            Ray(P(.13,0),P(.76,0),.13,glow,219);
            return;
        }
        int tone=desc.Tone;
        double phase=stream?game.Time*23:seed+Math.Min(.1,age)*25;
        bool fire=desc.Casing>0||desc.Path is ShotShape.Heat or ShotShape.Rocket;
        if(fire)
        {
            double spread=desc.Path==ShotShape.Buck?.47:desc.Path==ShotShape.Chain?.39:.325;
            if(stream)spread=.29+.04*Math.Cos(phase);
            double j=game.Weapon.Id=="cyclone"?1.09+.18*Math.Cos(phase):.88+.22*Math.Cos(phase);
            for(int i=4;i>=1;i--)
                Wash(P(.36,0),(.63+i*.23)*j,spread*(1+i*.36),tone,46-i*8,phase+i);
            int rays=desc.Path==ShotShape.Quiet?3:desc.Path is ShotShape.Chain or ShotShape.Buck?11:7;
            for(int i=0;i<rays;i++)
            {
                double a=phase+i*2.47;
                double fan=spread*Math.Sin(a);
                double l=.32+.74*Math.Abs(Math.Cos(a*3));
                Ray(P(.09,fan*.22),P(l*j,fan*1.35),.089,tone,167);
                if(rays>7)Ray(P(l*j,fan),P(l*j+.17,fan*1.29),.014,0xFFEB99,221);
            }
            Wash(P(.26,0),.35,spread,tone,211,phase);
            Ray(P(.08,.02),P(1.34*j,-.045),spread*.66,0xFFF9B2,232);
            Wash(P(.21,0),.37,spread*.56,0xFFFDE6,255,phase+2);
            return;
        }
        bool acid=desc.Path==ShotShape.Fluid;
        for(int i=1;i<=4;i++)Wash(p,.265+i*.17,.26+i*.17,tone,83-13*i,phase+i);
        if(acid||desc.Path==ShotShape.Orb)
        {
            for(int i=0;i<7;i++)
            {
                V q=P(.28+.56*Math.Abs(Math.Sin(phase+i)),Math.Sin(i*2.53+phase)*.36);
                Wash(q,.118,.098,tone,221,phase);
                Wash(q,.059,.046,0xFEFFE3,182);
            }
        }
        else
        {
            int steps=desc.Path==ShotShape.Arc?9:5;
            for(int i=0;i<steps;i++)
            {
                double a=phase+Math.Tau*i/steps;
                Ray(p,P(.91*Math.Sin(a),.74*Math.Cos(a)),.067,tone,197);
            }
            double wide=desc.Path==ShotShape.Lance?2.36:1.04;
            Wash(p,.056,wide,tone,181);
        }
        Wash(p,.315,.27,0xF5FFFF,245);
    }

    private static void Eject(List<ScreenPolygon> shapes,CombatSnapshot game,V tip)
    {
        if(game.SpentBrass.Length==0||Armory.Machine(game)||game.ArcMode)return;
        var desc=Discharge.For(game.Weapon,false);
        if(desc.Casing==0)return;
        int n=game.ShotIndex-game.SpentBrass.Length;
        bool shell=desc.Casing==4;
        foreach(double age in game.SpentBrass)
        {
            double dt=age-(game.Weapon.Id switch{"m3"=>.175,"scout" or "awp"=>.15,_=>.014});
            double a=++n*4.76;
            if(dt<0||dt>.35)continue;
            double x=tip.X+(game.Scoped?107:235)+dt*(1300+172*Math.Sin(a));
            double y=tip.Y-(game.Scoped?82:174)+dt*(1740+345*Math.Cos(a))-dt*4220*dt;
            V center=new(x,y,0);
            double turn=a+dt*21;
            double radius=desc.Casing==1?3.5:shell?5.1:4.1;
            var axial=new V(Math.Sin(turn),Math.Cos(turn),0)*(radius*(desc.Casing==1?2.21:3.26));
            var width=new V(Math.Cos(turn),-Math.Sin(turn),0)*radius;
            void Strip(double l,double r,double v,double w,int color)=>AddPanel(shapes,
                new(new[]{center+axial*l+width*v,center+axial*l+width*w,center+axial*r+width*w,center+axial*r+width*v},color));
            Strip(-1,1,-1,1,shell?0x802C23:0x9B5E28);
            Strip(-1,1,-.38,.75,shell?0xC34935:0xF1A84E);
            Strip(-1,1,.12,.48,shell?0xEE7850:0xFFF1A4);
            Strip(-1,-.8,-1.13,1.13,0xE2A049);
            Strip(.91,1,-.74,.73,0x542B1C);
        }
    }
}
