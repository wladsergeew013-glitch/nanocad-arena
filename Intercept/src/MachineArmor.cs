namespace CadDustLab;
internal static partial class WorldArt
{
    // Chassis geometry has one set of local axes, including when a unit topples.
    // The paint codes are the same material slots as in the army workshop.
    private const int HullTeal=0x197984,HullShadow=0x245664,HullTrim=0xBBD8E0,
        Servo=0x162638,SpindleInk=0x4C657C,Polished=0x83ADB3,Cold=0x73FDF1,Depth=0x0C1928;
    private static void Lens(Mesh m,V c,V normal,V axis,double radius,int light,bool fine=true)
    {
        m.Round(c-normal*(radius*.43),c+normal*(radius*.09),axis,radius,radius,SpindleInk,.93,true);
        m.Round(c+normal*(radius*.08),c+normal*(radius*.18),axis,radius*.81,radius*.81,Depth,.96,true);
        m.Round(c+normal*(radius*.17),c+normal*(radius*.28),axis,radius*.65,radius*.65,light,.8,true);
        if(fine&&light!=0x30515A)
        {
            V spot=c+normal*(radius*.29)+axis*(radius*.13)+normal.Cross(axis)*(.14*radius);
            m.Round(spot,spot+normal*(.06*radius),axis,radius*.24,radius*.20,0xF5FFFE,.94);
        }
    }

    private static readonly (double,double)[] crownFlank=new (double,double)[]{
                    (5.38,-3.21),(5.5,.9),(1.2,4.7),(-6.46,6.35),(-5.65,4.1),(1.4,-1.65)};
    private static void SensorHead(Mesh m,V c,V up,V f,V x,int paint,int light,int tier,bool fine)
    {
        V P(double i,double j,double k)=>c+x*i+f*j+up*k;
        const int pearl=0xC5E5D9;
        var teal=paint==0xFFCE94?paint:HullTeal;
        var h=tier==0?4.7:tier==1?4:3;
        for(int s=-1;s<=1;s+=2)
        {
            var a=P(s*1.72,-.44,-9);
            var b=P(s*1.84,1.55,-1);
            m.Round(a,b,x,.9,1,Servo);
            m.Round(a+up*2,b-up*2,x,1.04,1.05,Polished);
        }
        m.Round(P(0,.15,-h-2),P(0,1.07,-h),x,2.1,2.7,SpindleInk,1.05);
        if(tier==0)
        {
            // Light service drone. A high, swept ceramic canopy shelters a vertical sensor.
            m.Bevel(P(0,6,-3.18),P(0,-4,2.85),x,3.98,3.35,teal,.71);
            for(int s=-1;s<=1;s+=2)
            {
                var outwards=x*s;
                m.Stamp(P(s*3.48,1,0),f,up,outwards,pearl,HullShadow,crownFlank,.1,.85);
                Lens(m,P(s*3.4,.33,-1.82),outwards,up,1.6,light,fine);
            }
            m.Bevel(P(0,5.41,.4),P(0,-5.13,5.6),x,3.61,1.75,pearl,.53);
            m.Bevel(P(0,7.23,-4.88),P(0,6.31,1),x,2.26,1.08,Depth,1.24);
            m.Bevel(P(0,8.36,-4.36),P(0,7.55,.59),x,.76,.32,light,1.52);
            return;
        }
        if(tier==1)
        {
            // Three independently seated lenses under one octagonal weather hood.
            m.Bevel(P(0,-5.3,-.24),P(0,4.85,.23),x,5.57,5,teal,1.22);
            m.Bevel(P(0,4.8,.23),P(0,5.72,.23),x,6.83,6.13,HullShadow,.90);
            m.Bevel(P(0,5.71,.23),P(0,6.19,.23),x,5.65,5.1,Servo,.95);
            m.Bevel(P(0,6.11,.23),P(0,6.44,.23),x,4.98,4.64,Depth);
            m.Bevel(P(0,.5,5.46),P(0,5.71,6.05),x,3.36,.6,pearl,1.1);
            Lens(m,P(0,6.96,1.78),f,up,2.39,light,fine);
            for(int s=-1;s<=1;s+=2)
            {
                Lens(m,P(s*2.52,6.86,-1.79),f,up,1.62,light,fine);
                m.Bevel(P(s*5.25,.25,-.2),P(s*6.86,.2,-.12),f,3.99,3.37,teal,.84);
                for(int j=0;j<2;j++)
                    m.Part(P(s*6.96,1.55-j*1.83,-2.36),P(s*6.97,.26-j*1.83,2.49),f,.56,.11,pearl);
            }
            m.Bevel(P(0,-4.5,-.4),P(0,-6.12,-.36),x,4.53,3.73,SpindleInk,.85);
            if(fine)for(int j=-1;j<=1;j++)m.Part(P(-3,-6.15,j*1.29),P(3,-6.15,j*1.29),up,.24,.28,Servo);
            return;
        }
        if(tier==2)
        {
            // Low rectangular head. The vanes articulate with the optics, not the engines.
            m.Bevel(P(0,-3.65,0),P(0,4.81,.1),x,4.58,2.84,teal,1.18);
            m.Bevel(P(0,4.74,.1),P(0,5.6,.1),x,5.44,3.32,pearl,.9);
            m.Bevel(P(0,5.57,.1),P(0,6,.1),x,4.47,2.57,Servo,.91);
            m.Bevel(P(-3,6.22,.19),P(3,6.22,.19),up,.73,.32,light);
            for(int s=-1;s<=1;s+=2)
            {
                Lens(m,P(s*2.73,6.29,.19),f,up,1.14,light,fine);
                m.Round(P(s*3.52,-.99,1.64),P(s*5.42,-.99,1.64),f,1.69,1.69,SpindleInk);
                m.Bevel(P(s*4.62,-1.2,1.85),P(s*7,-3.21,8.72),f,1.17,.73,s<0?pearl:teal,.48);
            }
            return;
        }
        FacetHead(m,c,up,f,x,light);
    }
    private static void Shell(Mesh m,V cage,V up,V look,V across,int paint,int light,int tier,bool fine,bool working,int pods=0,bool burning=false,double time=0)
    {
        V P(double i,double j,double k)=>cage+across*i+look*j+up*k;
        bool runner=tier is 0 or 3,heavy=tier==2;
        double w=heavy?14.28:runner?7.41:11.2,d=heavy?9.12:runner?5.55:7.81;
        int shell=paint==0xFFCE94?paint:tier==3?0x30435F:HullTeal;
        if(tier==3)m.Prism(cage,up,look,across,fine,paint==0xFFCE94);
        m.Bevel(P(0,-1,-15.86),P(0,0,-1),across,w*.38,d*.54,Servo,1.64);
        for(int i=0;i<3;i++)
        {
            double q=i*3-12;
            m.Bevel(P(0,-.8,q),P(0,-.6,q+1.88),across,w*(.45+i*.07),d*(.66+i*.054),i==1?SpindleInk:HullShadow,1.1);
        }
        m.Bevel(P(0,-.89,-4.97),P(0,0,5),across,w*.62,d*.88,shell,1.53);
        m.Bevel(P(0,0,4.87),P(0,heavy?0:-1.06,9.01),across,w*.95,d*(heavy?1.12:1.35),shell,.74);
        m.Bevel(P(0,-1,8.52),P(0,-1.31,11.06),across,w*.55,d*.69,Servo,.9);
        m.Bevel(P(0,-1,10.06),P(0,-1.23,11.21),across,w*.56,d*.69,heavy?HullShadow:HullTrim,.91);
        // Diverging armor flanks around a narrow, articulated spine.
        for(int s=-1;s<=1;s+=2)
        {
            V side=across*s;
            var a=P(s*w*.22,d*.96,heavy?-.59:-3.73);var b=P(s*(w+.07),d*.69,7.19);
            var ridge=(b-a).Unit;
            m.Bevel(a-look,b-look,look,1.7,heavy?4.6:2.37,heavy?HullShadow:Servo,.96);
            if(tier==1||tier==3)
            {
                m.Bevel(a+look*.38,b+look*.38,look,1.05,runner?1.18:1.75,HullTrim,1.12);
                m.Bevel(b+look*.4,b-look*6.53+up*2.15,side,runner?1.33:1.87,1,HullTrim,.86);
            }
            if(tier==3)
            {
                m.Bevel(P(s*7,-2,3.98),P(s*16,-9,12.41),look,3.6,2.52,shell,.17);
                m.Bevel(P(s*4,-1,-1.2),P(s*10,-8,-10),look,2.51,1.5,shell,.1);
            }
            else if(tier==0)
            {
                m.Bevel(P(s*3,d-.4,-2),P(s*7.1,d-.61,7.84),look,1.75,2.77,shell,.8);
                m.Part(P(s*3.1,-.8,-12),P(s*4.86,-2,-1),look,.86,.92,Polished);
            }
            else if(heavy)
            {
                m.Bevel(P(s*7,7,-.61),P(s*9.1,7.4,6.41),across,4.66,3.1,shell,1.12);
                for(int j=0;j<3;j++)
                {
                    var vent=P(s*7.96,10.5,1.66+j*1.54);
                    m.Part(vent-side*3,vent+side*2.4+up,look,.53,.65,Depth);
                    m.Part(vent-side*2.72+look*.59,vent+side*2.09+up*.9+look*.59,look,.18,.27,light);
                }
                m.Bevel(P(s*1.44,11.38,4.33),P(s*12.61,.12,10.17),look,1.14,1.81,HullTrim,1.35);
                Engine(m,cage,up,look,across,s,light,shell,pods,burning,fine,time);
            }
            else if(fine)
            {
                var clip=P(s*8.14,6,-1.86);
                m.Bevel(clip+side,clip+side*3.52+up*3.23,look,1.36,2.31,HullShadow,.8);
                m.Part(clip+look*1.48+up,clip+look*1.48+up*2.67+side*1.71,look,.26,.25,light);
            }
        }
        if(heavy)
        {
            m.Bevel(P(0,9.46,-5),P(0,10.92,5.48),across,1.28,1.27,HullTrim,2.61);
            m.Bevel(P(0,-8,-6.79),P(0,-10,8.53),across,6.25,4.77,HullShadow,1.3);
        }
        else if(tier!=3)Lens(m,P(0,d*1.28,2.04),look,up,tier==1?3.29:1.87,light,fine);
        if(tier is 1 or 2)
        {
            var c=P(0,heavy?-15.34:-10.69,2);
            m.Bevel(c-up*6.7,c+up*5.49,across,4.96,2.08,Servo,1.11);
            for(int j=0;j<4;j++)m.Part(c-look*2.18+up*(j*2-3.5)-across*3.7,
                c-look*2.18+up*(j*2-3.5)+across*3.7,up,.46,.31,j==0?light:SpindleInk);
        }
        m.Section(1);
        SensorHead(m,P(0,.84,heavy?17.22:tier==0?18.25:18.16),up,look,across,paint,light,tier,fine);
        m.Section(0);
    }

    private static void Engine(Mesh m,V c,V z,V f,V x,int sign,int light,int paint,int pods,bool burning,bool fine,double time)
    {
        V outboard=x*sign;
        V a=c+outboard*17.64-f*10.88+z*2.38;
        V P(double i,double j,double k)=>a+outboard*i+f*j+z*k;
        m.Bevel(P(-11,0,4),P(0,0,5),z,4.7,4.1,SpindleInk);
        m.Bevel(P(0,-2.55,-8.55),P(0,0,8.64),x,6.44,6.34,paint,.94);
        m.Bevel(P(0,0,8.49),P(0,.15,11.64),x,6.08,6.1,HullShadow,.65);
        m.Bevel(P(0,-2.44,-9.6),P(0,-2.52,-6.1),x,5.62,5.77,Servo,1.16);
        m.Round(P(0,-2.69,-8.58),P(0,-3.84,-11.57),x,5.11,5.11,SpindleInk,.91,true);
        m.Round(P(0,-3.84,-11.51),P(0,-4,-12.1),x,4.17,4.17,Depth,.96,true);
        m.Round(P(0,-4,-12.06),P(0,-4.14,-12.61),x,3.29,3.48,light,.77,true);
        m.Bevel(P(5.98,-1.04,-3.56),P(6.11,.03,4.43),f,2.8,.61,HullTrim,.74);
        if(fine)
            for(int j=0;j<3;j++)m.Part(P(-3,-8.07,1.1+j*1.79),P(3,-8.07,1.1+j*1.79),z,.54,.39,Servo);
        if(burning)
        {
            double phase=time+(sign<0?.39:0);
            m.Exhaust(P(0,-4.16,-12.71),z*(-1)-f*(.28+.046*Math.Sin(phase*11))+outboard*.064,
                32+2.41*Math.Sin(phase*22)+1.4*Math.Sin(phase*39),3.7,phase,true);
        }
        if((pods&(sign<0?1:2))==0)return;
        m.Round(P(0,0,10.75),P(0,0,14.67),x,2,2,Servo,1.1,true);
        if(sign>0)
        {
            m.Bevel(P(0,-3,15),P(0,5.37,15.31),x,6.17,2.31,paint);
            m.Bevel(P(0,5.14,15.3),P(0,5.99,15.3),x,5.74,2.07,Depth);
            for(int j=-1;j<2;j++)m.Part(P(j*3.3-1.42,6.11,15.33),P(j*3.3+1.42,6.11,15.33),z,.51,.19,light);
        }
        else
        {
            m.Bevel(P(0,-3.25,17.1),P(0,5.11,17.1),x,3.98,5.34,paint);
            m.Bevel(P(0,5,17.1),P(0,5.69,17.1),x,3.66,5.01,Depth);
            for(int j=-1;j<=1;j++)
                for(int i=-1;i<=1;i+=2)Lens(m,P(i*1.53,5.99,17.1+j*2.93),f,z,1.19,light,false);
        }
    }
}
