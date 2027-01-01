namespace CadDustLab;
internal static partial class WorldArt
{
    private static readonly (double,double)[] HiveBlade={(-23,-5),(-11,-15),(6,-13),(19,-1),(7,10),(-13,15),(-27,22),(-19,9)};
    private static readonly (double,double)[] HiveArm={(-22,-7),(-8,-11),(11,-8),(20,3),(12,12),(-11,15),(-20,10)};

    // Alternating diagonal support. Travel is measured in world units so each
    // planted foot travels backwards exactly as far as the chassis moves.
    private static void HiveShell(Mesh m,V v,V x,V y,double travel,double scale)
    {
        const int carbon=0x172333,steel=0x51677C,skin=0x197984,pearl=0xBEDCE4,
            pale=0x49BDB6,shadow=0x245664,power=0x5DFFDA;
        bool fine=m.Hardware;
        V P(double a,double b,double h)=>v+x*a+y*b+Z*h;
        void Collar(double low,double high,double r,int c,double tip=1)=>
            m.Round(P(-4,0,low),P(-4,0,high),x,r,r*.93,c,tip,fine);
        Collar(-11,1,16,carbon,1.52);
        Collar(-6,-2,21,steel,1.13);
        Collar(-2,1,23.5,power);
        Collar(1,13,25,shadow,1.16);
        Collar(11.5,20,29,skin,.84);
        Collar(20,25,19,carbon,.85);
        Collar(24,25.5,16,power);
        Collar(25.5,28,16,steel,.91);
        // Low secondary eye between the forward coxa plates.
        m.Bevel(P(10,0,11),P(24,0,6),y,13,10,skin,.78);
        m.Bevel(P(21,0,7),P(29,0,4),y,9,7,carbon,.78);
        m.Bevel(P(28.7,0,4),P(30,0,4),y,5.3,1.9,power,.8);
        m.Bevel(P(20,0,1),P(27,0,-8),y,6,6,pearl,.44);
        for(int s=-1;s<=1;s+=2)
        {
            m.Bevel(P(-12,10*s,15),P(-34,13*s,19),y,8,7,skin,.79);
            if(fine)
                for(int t=0;t<3;t++)
                    m.Part(P(-21-4*t,9*s,22+t*.61),P(-21-4*t,16*s,22+t*.61),x,1.19,.88,carbon);
            for(int j=-1;j<=1;j+=2)
            {
                double step=travel/(44*scale)+(s==j?.5:0);
                step-=Math.Floor(step);
                double swing=Math.Max(0,step*2-1);
                double lift=10.4*Math.Pow(Math.Sin(Math.PI*swing),2);
                double stride=11-44*step+44*swing*swing*(3-2*swing);
                var d=(x*(j*.78)+y*(s*.63)).Unit;
                var u=Z.Cross(d);
                var hip=P(j*13.4-3,15*s,7.4);
                var knee=P(j*30-1.6+stride*.49,s*30.4,15+lift*.43);
                var heel=P(j*40+stride,s*38.9,-4+lift);
                var toe=P(j*40.6+stride,s*37.27,-25.9+lift);
                V a=heel-knee,b=toe-heel;
                m.Round(hip-u*9,hip+u*9,d,10,10,carbon,1,fine);
                m.Bevel(hip,knee,u,8.52,8.72,steel,.94);
                m.Bevel(hip+Z*2,knee+Z*3,u,10.03,8.11,skin,.87);
                m.Bevel(knee,heel,u,7.12,8.9,carbon,.66);
                m.Bevel(heel,toe,u,4.59,6.23,shadow,.19);
                // Overlapping knee cowl, tapered shin and hardened tip.
                m.Bevel(knee+a*.11+d*3,heel+d*1.94,u,8.76,7.38,skin,.67);
                m.Bevel(knee-Z*3,knee+Z*8.6+d*3,u,10,9.3,pale,.82);
                m.Bevel(knee+Z*8.5+d*3,knee+Z*14.5+d*6,u,8.26,7.6,skin,.14);
                m.Bevel(heel-d*1.6,heel+b*.72-d*1.1,u,6.22,5.7,skin,.47);
                m.Bevel(heel+b*.61,toe,u,3.8,4.5,carbon,.39);
                m.Bevel(heel+b*.42+d*2.7,toe+d*.34,u,2.52,1.5,pearl,.36);
                int outward=-j*s;
                void Pivot(V q,double r,double half)
                {
                    V dir=u*outward;
                    m.Round(q-dir*half,q+dir*half,d,r,r,carbon,1,fine);
                    m.Round(q+dir*half,q+dir*(half+1.35),d,r*.82,r*.82,steel,.88,fine);
                    m.Round(q+dir*(half+1.35),q+dir*(half+1.9),d,r*.59,r*.59,power,.94,fine);
                    if(fine)m.Round(q+dir*(half+1.91),q+dir*(half+2.35),d,r*.42,r*.42,shadow,.82,true);
                }
                Pivot(knee,8.05,9.82);
                Pivot(heel,5.51,6.23);
                if(!fine)continue;
                m.Bevel(heel-a*.32+d*6.92,knee+a*.21+d*8.19,u,3.05,1.35,pearl,.81);
                m.Round(knee-d*3.86,heel-d*6,u,2.31,2.31,pearl,.76);
                m.Round(knee-d*3.95,knee+a*.56-d*6,u,3.12,3.12,carbon,.87);
                m.Bevel(hip+Z*9.78,knee+Z*9.2-d*4,u,2.62,1.24,pearl,.92);
            }
        }
    }

    private static void HiveHead(Mesh m,V v,Mount rig,int kind,double pulse,int hand)
    {
        const int carbon=0x172333,steel=0x51677C,skin=0x197984,pearl=0xBEDCE4,
            pale=0x49BDB6,shadow=0x245664,power=0x5DFFDA;
        bool fine=m.Hardware;
        double w=rig.Width;
        var y=rig.Side;
        var f=y.Cross(Z);
        V At(double a,double b=0,double h=0)=>v+rig.Pivot+(f*a+y*b+Z*h)*w;
        m.Round(At(-1,0,-18),At(-1,0,-7),f,14*w,14*w,carbon,1.19,fine);
        m.Round(At(-1,0,-13),At(-1,0,-10),f,16*w,16*w,power);
        m.Round(At(0,-29),At(0,29),f,8.7*w,8.7*w,steel,1,fine);
        m.Bevel(At(-22),At(17,0,-2),y,13*w,15*w,shadow,.82);
        // Split swept carapace with a narrow illuminated forehead.
        m.Bevel(At(-8,0,9),At(-25,0,31),y,9.5*w,11*w,skin,.19);
        m.Bevel(At(-19,0,6),At(19,0,4),y,10*w,13*w,skin,.78);
        m.Bevel(At(12,0,9),At(22,0,-12),y,9*w,9*w,carbon,.63);
        m.Bevel(At(12,0,7),At(26,0,4),y,9*w,5*w,carbon,.69);
        m.Bevel(At(24,0,4),At(27,0,4),y,6.11*w,1.83*w,power,.81);
        m.Bevel(At(20,0,.4),At(27,0,-15),y,6*w,5.1*w,pearl,.37);
        m.Bevel(At(-14,0,19),At(22,0,9),y,2.1*w,1.93*w,pearl,.82);
        for(int s=-1;s<=1;s+=2)
        {
            V side=y*s;
            m.Shell(At(0,10*s,4),f*w,Z*w,side,skin,pale,
                HiveBlade,1.8,.11);
            m.Bevel(At(-8,s*10,8),At(-19,s*15,23),y,3.8*w,5*w,pearl,.21);
            m.Round(At(0,13*s),At(0,20*s),f,10*w,10*w,carbon,.87,fine);
            m.Round(At(0,15*s),At(0,17*s),f,9.6*w,9.6*w,power,.98,fine);
            double off=s*Mount.HivePort;
            double drop=0;
            V P(double a,double h=0,double b=0)=>v+rig.Local(a-drop,off+b*s,h);
            var up=rig.Up;
            int heat=kind switch{1=>0xFFCE55,2=>0xBA8AFF,3=>0x73CDFF,_=>power};
            m.Bevel(P(-21),P(16),y,10.6*w,12.7*w,carbon,.93);
            m.Bevel(P(-26,1),P(-13,1),y,7.8*w,10*w,steel,1.28);
            m.Bevel(P(-17,5),P(11,5),y,12*w,11*w,skin,.94);
            m.Bevel(P(10,6),P(22,8),y,11.44*w,9.76*w,skin,.55);
            m.Bevel(P(-15,15),P(10,15),y,3.2*w,1.61*w,pearl,.78);
            m.Shell(P(0,0,10.5),rig.Along*w,up*w,side,pale,shadow,
                HiveArm,1.8,.14);
            m.Round(P(-4,1,11.5),P(-4,1,14),up,8*w,8*w,carbon,.94,fine);
            m.Round(P(-4,1,14),P(-4,1,15),up,5.9*w,5.9*w,heat,.88,fine);
            m.Round(P(-4,1,15),P(-4,1,16),up,4.1*w,4.1*w,shadow,.8,fine);
            if(fine)
                for(int h=-1;h<=1;h++)
                    m.Part(P(-18,1+h*3,12.5),P(-13,1+h*3,12.5),up,1*w,1.34*w,carbon);
            double end=rig.Span;
            void Barrel(double a,double b,double r,int c,double tip=1)=>m.Round(P(a),P(b),y,r*w,r*w,c,tip,fine);
            Barrel(12,20,9,steel,.94);
            Barrel(19,22,8,carbon);
            if(s==hand)drop=BarrelMotion.Slide(2,kind,pulse);
            Barrel(21,end-2.6,kind==3?7.2:kind==1?6.7:4.7,shadow,kind==2?.59:.88);
            if(kind==0)
            {
                Barrel(20,37,6.55,skin,.75);
                Barrel(33,40,5,pearl,.83);
                Barrel(40,42,4.9,heat);
                Barrel(42,51,4.63,carbon,.82);
            }
            if(kind==1)
            {
                for(int i=0;i<4;i++)Barrel(23+3*i,24.3+3*i,7.6,heat);
                Barrel(35,38,7.88,steel);
            }
            if(kind==2)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    m.Bevel(P(16,6*i),P(61,3*i),y,5*w,4.6*w,skin,.54);
                    m.Part(P(20,5.4*i,4.9),P(58,3*i,2.8),up,1.05*w,.56*w,heat,.74);
                }
                Barrel(61,64,4,pearl);
            }
            double r=kind switch{1=>6.93,2=>3.55,3=>8.21,_=>3.93};
            Barrel(end-3,end-.37,r,carbon,.91);
            Barrel(end-.37,end-.1,r*.69,heat,.95);
            Barrel(end-.1,end,r*.4,0xEDFFFF,.91);
            if(kind==3)
                for(int i=-1;i<=1;i+=2)
                    m.Bevel(P(21,i*5.4),P(26.9,i*11),up,2.84*w,7.1*w,pearl,.36);
        }
    }
}
