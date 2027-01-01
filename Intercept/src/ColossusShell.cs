namespace CadDustLab;
internal static partial class WorldArt
{
    // Each foot dwells on the ground through 65% of its stride. Only one
    // diagonal pair can be swinging at a time. Solve at the knee in the
    // radial plane defined by the hip and foot, preserving both limb lengths.
    private static void Spire(Mesh m,V v,V x,V y,double travel,double scale,double time)
    {
        const int carbon=0x172333,steel=0x51677C,skin=0x197984,pearl=0xBEDCE4,
            pale=0x49BDB6,shadow=0x245664,power=0x5DFFDA,deep=0x15344E;
        bool fine=m.Hardware;
        void Collar(double low,double high,double radius,double tip,int tint)=>
            m.Round(v+Z*low,v+Z*high,x,radius,.98*radius,tint,tip/radius,fine);
        Collar(9,24,2.1,14.3,pearl);
        Collar(23,30,14.45,22.95,shadow);
        Collar(29,35,23.54,25.9,carbon);
        Collar(34,36,26.24,26,power);
        Collar(36,48,26.43,21.62,skin);
        Collar(47,54,22,14.8,shadow);
        Collar(52,106,9,10.4,carbon);
        for(int i=0;i<8;i++)
        {
            double h=53.6+6.46*i,d=Math.Abs(i-3.63);
            Collar(h,h+2.21,12+d,13.8+d,steel);
            Collar(h+2.2,h+4.49,13.81+d,12.4+d,i==0||i==7?skin:shadow);
            if(fine||i==3)Collar(h+4.54,h+5.61,10.57,10.48,power);
        }
        Collar(103,112,16.3,22,deep);
        Collar(105,107,18.3,19.94,pale);
        for(int s=-1;s<=1;s+=2)
        {
            m.Round(v+y*(s*12)+Z*48-x*8,v+y*(s*11)+Z*108-x*9,y,2.1,2.28,pearl,.92,fine);
            for(int j=-1;j<=1;j+=2)
            {
                Titan.Leg(v,x,y,travel,scale,s,j,out var hip,out var knee,out var foot,out var tip);
                V radial=(x*j+y*(s*.9)).Unit,side=Z.Cross(radial);
                void Joint(V p,double r)
                {
                    m.Round(p-side*r,p+side*r,radial,r,r,carbon,1,fine);
                    for(int d=-1;d<=1;d+=2)
                    {
                        V q=side*d*r;
                        m.Round(p+q*.69,p+q*1.07,radial,r*.85,r*.85,skin,.84,fine);
                        m.Round(p+q*1.06,p+q*1.14,radial,r*.59,r*.59,power,.98,fine);
                        if(fine)m.Round(p+q*1.14,p+q*1.24,radial,r*.39,r*.39,deep,.83,true);
                    }
                }
                V upper=(knee-hip).Unit,lower=(foot-knee).Unit;
                V front=side.Cross(lower).Unit*(-1);
                m.Bevel(hip,knee,side,10.4,9.12,deep,.61);
                m.Bevel(hip+upper*6,knee-upper*8,side,11.31,9.49,skin,.67);
                m.Bevel(hip+upper*4-Z*5,knee-upper*5-Z*6,side,7,5.67,shadow,.49);
                m.Bevel(hip+upper*9+Z*6,knee-upper*7+Z*5,side,4.23,3.54,pearl,.42);
                m.Bevel(knee,foot,side,7.36,8.52,carbon,.46);
                m.Bevel(knee+lower*5,foot-lower*17,side,9.65,10.58,skin,.49);
                m.Bevel(knee+lower*3+front*6,knee+lower*31+front*6,side,7.36,7.56,shadow,.55);
                m.Bevel(knee+lower*9+front*13,knee+lower*32+front*9,side,3.7,1.76,pearl,.18);
                m.Bevel(knee+lower*32+front*6,foot-lower*11+front*3.86,side,2.16,2.19,pale,.28);
                m.Bevel(knee+front*4,knee+front*11+Z*19,side,7.86,8,skin,.058);
                m.Bevel(foot-lower*14,foot,side,5.53,6.11,steel,.74);
                m.Bevel(foot+Z*2,tip,side,6.34,6.52,shadow,.17);
                m.Bevel(foot+Z*3+radial*4,tip+Z*1.21,side,5.64,4,pearl,.15);
                m.Bevel(foot-Z*3,tip+Z*2-radial*10,side,4.24,4.2,carbon,.24);
                if(fine)
                {
                    m.Round(hip+radial*4-Z*9,knee+lower*23-front*4,side,2.84,2.84,carbon,.88,true);
                    m.Round(hip+radial*7-Z*9,knee+lower*23-front*4,side,1.83,1.83,power);
                    for(int k=0;k<3;k++)
                    {
                        V a=knee+lower*(9+4*k)+front*(12.67-.72*k);
                        m.Part(a-side*4,a+side*4,front,1.26,.84,carbon);
                    }
                }
                Joint(hip,11.5);Joint(knee,9.68);Joint(foot,5.4);
            }
        }
        // Exposed energy socket for the turntable.
        double pulse=.59+.41*Math.Cos(time*4);
        Collar(110,114,17.4,18,0x24B2BC);
        Collar(111,111.7+pulse,17.84,17.9,power);
    }
    // Head is one traverse unit. The core tilts inside it while both
    // external emitters have their own servo axes at fixed lateral offsets.
    private static readonly (double,double,double,double,double)[] SpireCrown={
        (-22,0,-1,1,.6),(-16,0,0,13,16),(-5,0,1,18,24),(12,0,0,22,28),
        (25,0,-5,18,23),(42,0,-14,12,17),(60,0,-25,6,9),(72,0,-31,1,1)};
    private static readonly (double,double,double,double,double)[] SpireVeil={
        (-5,0,0,6,4),(1,0,3,11,7),(23,1,6,11,10),(40,0,3,8,7),(55,-4,0,1,.87)};
    private static void SpireHead(Mesh m,V v,Mount rig,Pods poses,double flash,double time)
    {
        const int carbon=0x172333,steel=0x51677C,skin=0x197984,pearl=0xBEDCE4,
            pale=0x49BDB6,shadow=0x245664,power=0x5DFFDA,deep=0x15344E;
        V x=rig.Side.Cross(Z),y=rig.Side,head=v+rig.Pivot;
        V P(double l,double b,double h)=>head+x*l+y*b+Z*h;
        bool fine=m.Hardware;
        m.Skin(head,Z,y,x,skin,shadow,pale,SpireCrown);
        m.Bevel(P(-21,0,7),P(-37,0,74),y,10.7,13.2,shadow,.035);
        m.Bevel(P(-22,0,8),P(-28,0,64),y,5,7.3,pale,.063);
        m.Bevel(P(18,0,14),P(-11,0,57),y,13.4,10.4,deep,.31);
        m.Bevel(P(24,0,16),P(-9,0,56),y,6.1,6.28,carbon,.35);
        m.Bevel(P(25.44,0,18),P(-6.9,0,56),y,3.8,5.84,power,.048);
        m.Bevel(P(22,0,18),P(29,0,17),y,9.12,6.6,deep,.87);
        m.Bevel(P(29,0,17),P(30,0,16),y,6.86,2.77,power,.9);
        m.Round(P(-16,0,1),P(17,0,0),y,18,17,deep,.89,fine);
        for(int s=-1;s<=1;s+=2)
        {
            V side=y*s;
            m.Skin(P(5,15*s,12),Z,y,x,skin,shadow,pale,SpireVeil,s);
            m.Bevel(P(23,11*s,10),P(-6,7*s,57),y,6.36,8.4,pearl,.106);
            m.Bevel(P(24.1,13*s,9.3),P(6,14*s,39),y,2.83,6.22,skin,.29);
            m.Bevel(P(-7,16*s,2),P(-9,38*s,4),x,13.6,11.67,shadow,.64);
            m.Bevel(P(-9,27*s,7),P(-41,55*s,47),y,8.66,11.54,skin,.045);
            m.Bevel(P(-7,31*s,8),P(-34,51*s,42),y,3.13,5.28,pearl,.067);
            m.Bevel(P(-11,36*s,0),P(-30,56*s,17),y,5,6.43,shadow,.082);
            m.Bevel(P(8,19*s,-7),P(20,15*s,-22),y,6.29,8.4,skin,.36);
            m.Bevel(P(15,17*s,-13),P(21,13*s,-26),y,2.72,5.53,pearl,.19);
            V q=P(-6,23*s,7);
            m.Round(q-side*7,q+side*7,x,12.34,12.34,carbon,.91,fine);
            m.Round(q+side*6.5,q+side*8,x,9.24,9.24,pale,.93,fine);
            m.Round(q+side*8,q+side*9,x,7.54,7.54,deep,.92,fine);
            m.Round(q+side*9,q+side*10,x,5.13,5.13,power,.86,fine);
            if(fine)
            {
                m.Round(q+side*10,q+side*11,x,3.18,3.18,0xEDFFFD,.81,true);
                for(int j=0;j<4;j++)
                {
                    V w=P(-10-j*2.4,(16.1-j*1.08)*s,24+4*j);
                    m.Part(w-x*3,w+x*4,side,.79,.92,deep);
                }
            }
            // A gun pod sits under a fixed shoulder at the tip of each boom.
            V seat=P(-6,41*s,7);
            var pose=s==1?poses.Left:poses.Right;
            V aim=x*Math.Cos(pose.Yaw)+y*Math.Sin(pose.Yaw),across=Z.Cross(aim);
            V f=aim*Math.Cos(pose.Pitch)+Z*Math.Sin(pose.Pitch),u=f.Cross(across);
            V emitter=seat-Z*15;
            m.Bevel(seat-x*10,seat+x*6,y,9.76,8.41,skin,.73);
            m.Round(seat,emitter,x,5.9,5.9,carbon,.71,fine);
            m.Round(seat-Z*3,seat-Z*6,x,7.7,7.7,pearl,.82,fine);
            m.Round(emitter-f*10,emitter+f*10,across,8.95,9.44,deep,.89,fine);
            m.Round(emitter+f*6,emitter+f*17,across,8,8,skin,.67,fine);
            m.Round(emitter+f*13,emitter+f*17,across,6.63,6.63,pearl,.86,fine);
            m.Round(emitter+f*17,emitter+f*20,across,5.46,5.46,carbon,1,fine);
            m.Round(emitter+f*20,emitter+f*23,across,3.85,3.85,power,.52,fine);
            for(int j=-1;j<=1;j+=2)
                m.Bevel(emitter+u*(8*j)-f*4,emitter+u*(4*j)+f*27,across,5.56,4.24,skin,.11);
            if(pose.Pulse>0)m.Round(emitter+f*23,emitter+f*(23+10*pose.Pulse),across,3.99,3.99,0xE2FFFF,.15);
        }
        V n=rig.Along,up=rig.Up;
        double slide=BarrelMotion.Slide(Titan.Colossus,0,flash);
        V A(double d)=>head+n*(d-slide);
        m.Round(head-n*4,head+n*23,y,13.82,13.82,carbon,1,fine);
        m.Round(A(17),A(31),y,13.57,13.57,steel,.89,fine);
        m.Round(A(19),A(24),y,13.85,13.85,skin,.93,fine);
        m.Round(A(26),A(29),y,13.35,13.35,power,.93,fine);
        m.Round(A(30),A(34),y,12.43,12.43,deep,.92,fine);
        m.Round(A(34),A(37),y,8.7,8.7,0x489FEA,.75,fine);
        m.Round(A(37),A(37.8),y,5.3+.74*Math.Sin(time*5),5.31,0xB7F9FF,.83,fine);
        if(flash>0)m.MuzzleBlast(A(37),n,y,11.42,flash,true,true,1);
        for(int j=0;j<6;j++)
        {
            var a=j*Math.PI/3;
            V r=y*Math.Cos(a)+up*Math.Sin(a);
            m.Bevel(A(13)+r*13.4,A(38)+r*10.83,n.Cross(r),4.21,4.14,j%3==0?pearl:skin,.28);
        }
    }
}
