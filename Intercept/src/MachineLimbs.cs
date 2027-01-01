namespace CadDustLab;
internal static partial class WorldArt
{
    private static void MotionLink(Mesh m,V c,V side,V forward,double r,double thickness,int light,bool fine)
    {
        m.Round(c-side*thickness,c+side*thickness,forward,r,r,Servo,1,fine);
        var lens=c+side*(thickness+.1);
        m.Round(lens-side*.28,lens+side*.37,forward,r*.78,r*.78,SpindleInk,.96);
        m.Round(lens+side*.35,lens+side*.63,forward,r*.62,r*.62,light,.95,true);
        m.Round(lens+side*.62,lens+side*.79,forward,r*.47,r*.47,Depth,.95,true);
    }
    private static void Strut(Mesh m,V hip,V knee,V toe,V side,V f,V x,int tier,int paint,int light,bool fine,bool air)
    {
        bool thin=tier is 0 or 3,heavy=tier==2;
        double w=heavy?5.01:thin?2.69:4.34;
        V hock=heavy?toe+(knee-toe)*.47-f*.54:toe+Z*(thin?8.21:7.54)-f*(thin?2.16:1.75);
        V along=(knee-hip).Unit;
        if(heavy)
        {
            // A load-bearing thigh, exposed lift rams and a split landing claw.
            m.Bevel(hip-along*1.36,hip+along*6.42,x,5.02,4.8,HullShadow,1.12);
            m.Bevel(hip+along*1.13+f*2.27,knee-along*3.11+f*2.49,x,4.76,2.95,paint,.74);
            m.Bevel(hip+along*1.08+side*3.31,knee-along*5.14+side*3.95,x,2.49,4.81,paint,.63);
            m.Section(3);
            var heel=toe-f*1.62+Z*2.9;
            m.Bevel(heel-Z*2.12,heel+Z*2.72,x,3.61,3.37,paint,.85);
            m.Bevel(heel+f*3.12-Z*2.01,heel+f*2.11+Z*3.11,x,2.46,1.42,HullTrim,.81);
            m.Bevel(toe+Z*1.01,toe-Z*1.67,x,4.05,3.58,Servo,1.09);
        }
        V shin=(hock-knee).Unit;
        m.Section(0);
        m.Round(hip,hip+along*6,x,w*.59,w*.59,Servo,.9);
        m.Bevel(hip+along*2.35,knee-along*2.77,x,w,w*1.1,paint,.72);
        m.Bevel(hip+along*3.89+side*(w*.54),knee-along*5+side*(w*.72),x,w*.58,w*.96,tier==3?0x30435F:HullTrim,.81);
        if(tier==3)m.Bevel(hip+side*1.92,knee+side*5-f*6,x,w*.83,w*1.26,paint,.08);
        if(fine&&tier!=3)
        {
            var a=hip+along*6+side*(w*1.16);
            m.Part(a-f*1.5,a+f*1.65+along*1.21,along,.49,.28,HullShadow);
        }
        m.Section(3);
        m.Round(knee,hock,x,w*.69,w*.73,SpindleInk,.77);
        MotionLink(m,knee,side,f,w*.91,w,light,fine);
        if(!thin)
        {
            m.Bevel(knee-shin*3.86+f*2.17,knee+shin*(heavy?3.49:5.61)+f*2.77,x,w*.78,w*.6,HullTrim,.73);
            m.Bevel(knee+shin*3+side*w*.34,heavy?hock+shin:hock-shin,x,w*.81,w*.87,paint,.81);
        }
        else
        {
            m.Bevel(knee+shin*2.48-f*.4,hock+f*.23,x,w*.87,w,paint,.59);
            if(tier==3)m.Bevel(knee+shin*3.37,hock-f*6,x,w*.73,w*.9,Servo,.12);
        }
        if(fine)
        {
            m.Round(knee-f*1.94+side*w*.49,hock-f*1.68+side*w*.5,x,.84,.88,Polished,.65);
            m.Round(knee+shin*6-f*1.94+side*w*.5,hock-f*1.68+side*w*.5,x,1.27,1.29,Servo,.88);
        }
        V ankle=toe-f*1.41+Z*1.64;
        if(tier==1)
        {
            m.Bevel(hock+Z*3,ankle,x,w,w,paint,1.23);
            m.Bevel(hock+Z*2+f*3,ankle+f*3.42,x,2.77,1.83,HullTrim,1.31);
            m.Bevel(toe-Z*2.77,toe+Z*1.14,x,5.25,8,Servo,.82);
            m.Bevel(toe-f*.04,toe+f*6.28-Z*.97,x,4.87,2.71,paint,.67);
            return;
        }
        if(!heavy)MotionLink(m,hock,side,f,w*.64,w*.78,light,fine);
        m.Round(hock,ankle,x,w*.49,w*.52,Servo,.93);
        if(heavy)
        {
            for(int j=-1;j<=1;j+=2)
                m.Round(hock+side*(j*1.69)+f*.91,ankle+side*(j*1.23)+f*.96,x,.94,.87,Polished);
            m.Bevel(hock+shin*.24+f*1.72,ankle+f*2.16+Z,x,2.38,1.33,Polished,.76);
            m.Bevel(hock-shin*2.29,hock+shin*1.13,x,3.83,3.83,HullShadow,.8);
        }
        else if(fine&&tier==0)
            for(int j=0;j<3;j++)
            {
                var a=hock+(ankle-hock)*(.33+.17*j);
                m.Round(a,a+Z*.56,x,1.65,1.68,HullTeal);
            }
        MotionLink(m,ankle,side,f,w*.63,w*.63,light,fine);
        V drop=air?Z*-3.2:default;
        for(int j=-1;j<=1;j+=2)
        {
            V branch=ankle+x*(j*w*.34);
            var p=toe+x*(j*w*.72)+f*(air?2.81:heavy?6.35:5.1)-Z*1.41+drop;
            m.Bevel(branch,p,x,w*.44,heavy?2.16:2.08,paint,.61);
            m.Bevel(p+Z*.72,p-Z*1.56,x,w*.27,1.73,Depth,1.06);
        }
        m.Bevel(ankle,toe-f*5.4-Z*2.1+drop,x,w*.55,1.56,Servo,.43);
    }

    private static void ShoulderPlate(Mesh m,V pivot,V f,V side,V x,int tier,int paint,int light,bool fine)
    {
        if(tier is 0 or 3)
        {
            var p=pivot+Z*2;
            m.Bevel(p-side*2.49,p+side*3.77-Z*3.2,f,4.52,3.54,tier==3?paint:HullTrim,.73);
            if(tier==3)m.Bevel(p+side*2.1,p+side*8.01-f*1.66+Z*4.85,f,4.2,2.41,paint,.04);
            return;
        }
        V P(double i,double j,double k)=>pivot+side*i+f*j+Z*k;
        m.Bevel(P(-2,0,3.86),P(4.41,0,3.11),f,6.17,3.52,paint,1.11);
        m.Bevel(P(4.22,0,3.12),P(8.99,0,-1.69),f,6.81,3.84,paint,.85);
        V normal=(side+Z*.8).Unit;
        var axis=(side*.8-Z).Unit;
        m.Stamp(P(9.52,0,3.2),f,axis,normal,HullTrim,SpindleInk,stackalloc (double,double)[]{
            (-5,3.7),(-6,-1.84),(-3.29,-4.33),(3.8,-4.33),(5.95,-1.47),(5.95,4.29)},.10,1.65);
        m.Bevel(P(-1,5.3,4.93),P(7.7,5.28,.88),f,1.09,2.14,HullTrim,.79);
        if(!fine)return;
        for(int j=0;j<2;j++)
        {
            V a=P(9.54,.9-j*1.58,3.2)+normal*.12;
            m.Part(a-axis*1.96,a+axis*1.77+f*1.09,f,.38,.16,HullShadow);
        }
    }

    private static void FlightGun(Mesh m,V elbow,V axis,V side,V x,int paint,int light,bool rotary,double phase)
    {
        V z=x.Cross(axis).Unit;
        V P(double j)=>elbow+axis*j;
        m.Bevel(P(-2),P(8.81),x,6.44,6.55,paint,1.13);
        m.Bevel(P(8.66),P(14.1),x,7.23,7.38,paint,.81);
        m.Bevel(P(2.07)+z*5.53,P(11.04)+z*6.62,x,3.24,1.44,HullTrim,.74);
        m.Round(P(13.45),P(18.64),x,6.3,6.31,SpindleInk,.96,true);
        m.Round(P(14.14),P(15.27),x,6.51,6.51,light,1.01,true);
        m.Round(P(17.31),P(20.32),x,6.77,6.77,paint,.95,true);
        if(rotary)
        {
            m.Round(P(20.22),P(21.36),x,6.14,6.14,Depth,1,true);
            for(int i=0;i<5;i++)
            {
                var angle=i*Math.Tau/5+phase;
                var d=(x*Math.Cos(angle)+z*Math.Sin(angle))*3.27;
                m.Round(P(21)+d,P(34.2)+d,x,1.7,1.7,SpindleInk);
                m.Round(P(33)+d,P(34.84)+d,x,1.79,1.79,Polished);
                m.Round(P(34.77)+d,P(35)+d,x,1.26,1.26,Depth);
            }
            m.Round(P(29),P(30.57),x,5.39,5.39,Servo,1,true);
        }
        else
        {
            m.Round(P(19.72),P(24.67),x,5.32,5.32,light,1,true);
            m.Round(P(21.63),P(22.32),x,5.67,5.67,Servo,1,true);
            m.Round(P(24),P(31),x,6.37,6.37,paint,.86,true);
            Lens(m,P(32.4),axis,z,5.09,light,true);
        }
    }
}