namespace CadDustLab;
internal static partial class WorldArt
{
    private static readonly (double,double)[] BastionChest={(-6,-5),(6,-5),(8,1),(6.6,6),(-6.6,6),(-8,1)};
    private static readonly (double,double)[] BastionIntake={(-3,-3),(3,-3),(4,2.4),(-4,2.4)};
    private static readonly (double,double)[] BastionChin={(-10,-2),(-6,-4),(6,-4),(10,-2),(10,3),(-10,3)};
    private static readonly (double,double)[] BastionChevron={(-3,-1.7),(3,.24),(3,1.61),(-3,-.25)};
    private static readonly (double,double)[] BastionCollar={(-4.2,-9),(2.6,-9),(5.5,-4),(5,8),(3,10),(-4.5,10)};
    private static readonly (double,double)[] BastionInsignia={(-2.6,-.3),(0,-2.36),(2.6,-.3),(2.6,1),(0,-.8),(-2.6,1)};
    private static readonly (double,double)[] BastionShoulder={(-10,-4),(8.3,-4),(9.5,1.3),(5.6,6.4),(-6.7,6.4),(-10,2)};
    private static readonly (double,double)[] BastionKnee={(-6,-2),(-3,-5),(3,-5),(6,-2),(6,3),(4,5),(-4,5),(-6,3)};

    private sealed partial class Mesh
    {
        // Vehicle plates follow the suspension, including asymmetric terrain tilt.
        public void Shell(V at,V u,V v,V normal,int face,int edge,
            ReadOnlySpan<(double x,double y)> outline,double depth=.7,double lip=.1)
        {
            V D(V p)=>basisZ.Z!=0?Rotate(p):p;
            Stamp(pivot+D(at-pivot)*scale,D(u)*scale,D(v)*scale,D(normal),face,edge,outline,lip,depth*scale);
        }
        public bool Hardware=>(eye-pivot).Length<835*scale;
    }

    private static void BastionShell(Mesh m,V v,V x,V y,double course,double travel,Rig equipment,Pods poses,bool sockets)
    {
        const int carbon=0x172333,joint=0x253448,steel=0x51677C,cap=0xA9A392,ivory=0xDDE3D8,
            armour=0x456789,red=0xBB4925,paint=0xF57C32,edge=0xFF8A3E,lamp=0xFFE797;
        V stance=v;
        double slam=Math.Max(poses.Left.Slam,poses.Right.Slam);
        if(slam>0)
        {
            double t=RamStroke.Duration*(1-slam);
            double wind=RamStroke.Ease(t/RamStroke.Load),drive=RamStroke.Ease((t-RamStroke.Load)/(RamStroke.Hit-RamStroke.Load)),
                recover=1-RamStroke.Ease((t-RamStroke.Hold)/(RamStroke.Duration-RamStroke.Hold));
            double lean=(wind-2.27*drive)*recover;
            v+=Z*(lean*2.7)-x*(lean*2.31);
        }
        V P(double a,double b,double h)=>v+x*a+y*b+Z*h;
        bool near=m.Hardware;
        double phase=travel/15;
        var fit=equipment==default?Rig.StandardArms:equipment;
        // Protected rotary waist and narrow, recessed driver bay.
        m.Round(P(-2,0,-3),P(-2,0,8),x,11,13,carbon,1,true);
        m.Round(P(-2,0,1),P(-2,0,3),x,12,14,steel,1,true);
        m.Bevel(P(-2,0,5),P(-2,0,26),x,12.7,14.7,joint,1.22);
        m.Bevel(P(-3,0,25),P(-5,0,36),x,13.3,18.3,armour,.87);
        m.Bevel(P(10,0,8),P(16,0,16.3),y,8.1,5.1,red,1.13);
        m.Shell(P(21,0,13),y,Z-x*.22,x+Z*.22,paint,red,
            BastionChest,1.26);
        m.Shell(P(22.5,0,10),y,Z-x*.24,x+Z*.24,armour,carbon,
            BastionIntake,.6);
        for(int i=0;i<3;i++)m.Part(P(23.4-i*.27,0,8.8+i*1.14),P(23.8-i*.27,0,8.8+i*1.14),y,2.5,.28,carbon);
        m.Bevel(P(5,0,26),P(12,0,26),y,9,10,carbon,.93);
        m.Bevel(P(9,0,28),P(13,0,28),y,6.5,5.6,steel,.92);
        m.Bevel(P(13,0,28),P(13.9,0,28),y,5.9,3.8,cap,.94);
        m.Bevel(P(13.9,0,28),P(14.2,0,28),y,5.06,2.9,carbon);
        m.Part(P(14.2,0,28.5),P(14.48,0,28.5),y,4.52,1.06,0x6CBAD4);
        m.Part(P(14.5,0,28.9),P(14.61,0,28.9),y,4.38,.29,0xD5FFFF);
        m.Bevel(P(1,0,35),P(14,0,34),y,10,2.2,armour,.77);
        m.Shell(P(17.5,0,21),y,Z-x*.33,x+Z*.33,armour,joint,
            BastionChin,1.3);
        m.Bevel(P(-18,0,13),P(-18,0,32),x,2,4.5,red);
        // Twin chevrons are the Dominion mark.
        for(int s=-1;s<=1;s+=2)
        {
            V outboard=y*s;
            m.Shell(P(17.99,s*3.2,21),outboard,Z-x*.33,(x+Z*.33).Unit,ivory,steel,
                BastionChevron,.27);
            m.Bevel(P(12,s*12.7,15),P(5,s*13.4,36),y,5.3,6.7,red,.88);
            m.Shell(P(17,s*12,26),outboard,Z-x*.34,(x+Z*.34).Unit,paint,carbon,
                BastionCollar,1);
            m.Shell(P(16.4,s*12,30),outboard,Z-x*.34,(x+Z*.34).Unit,s<0?ivory:armour,joint,
                BastionInsignia,.31);
            m.Bevel(P(12,s*11.4,15),P(20,s*11.4,15),y,4.25,4.2,armour,.85);
            m.Bevel(P(20,s*11.4,15),P(20.8,s*11.4,15),y,3.32,3.32,carbon);
            for(int i=0;i<4;i++)
            {
                V pt=P(20.8,s*11.4+(i%2*2-1)*1.49,15+(i/2*2-1)*1.51);
                m.Round(pt,pt+x*.7,y,1.2,1.2,steel);
                if(near)m.Round(pt+x*.7,pt+x*.85,y,.83,.83,i==0?lamp:ivory);
            }
            if(near)
            {
                m.Round(P(10,s*6.3,32.3),P(13.9,s*6.3,32.3),y,1.78,1.78,joint);
                m.Round(P(13.9,s*6.3,32.3),P(14.31,s*6.3,32.3),y,1.22,1.22,s>0?lamp:0xFF673C);
                for(int i=0;i<3;i++)
                    m.Part(P(15.13-i*.44,s*12.3,32+i*1.3),P(15.64-i*.44,s*12.3,32+i*1.3),y,2.32,.32,carbon);
                foreach(var (a,b) in new[]{(-2.94,-4.4),(3.25,-3.3),(3.25,7.8),(-3.1,7.8)})
                    m.Round(P(17.07-b*.34,s*(12+a),26+b),P(17.5-b*.34,s*(12+a),26+b),y,.41,.41,ivory);
            }
            if(near)
            {
                m.Bevel(P(-6,s*5,35.6),P(-6,s*5,36.65),x,5,3.8,carbon,.93);
                for(int i=0;i<5;i++)m.Bevel(P(-9+i*1.5,s*5,36.63),P(-9+i*1.5,s*5,37.14),x,.45,3,steel);
                for(int i=0;i<3;i++)m.Round(P(-20.2,s*2.1,17.4+i*4.6),P(-20.8,s*2.1,17.4+i*4.6),y,.64,.64,ivory);
            }
            // Tall heat exchangers flank an unobstructed roof.
            m.Bevel(P(-15,s*10,8),P(-15,s*10,32),x,5.5,6.7,joint,.94);
            m.Bevel(P(-16,s*10,14),P(-16,s*10,28),x,5.6,6.2,armour);
            m.Round(P(-15,s*10,28),P(-15,s*10,36),x,4,4,carbon,.84,true);
            m.Round(P(-15,s*10,34),P(-15,s*10,36.4),x,3.67,3.67,steel,1,true);
            m.Round(P(-15,s*10,36.4),P(-15,s*10,36.53),x,2.74,2.74,carbon);
            if(near)for(int i=0;i<5;i++)
                m.Part(P(-21.56,s*10,16+i*2.35),P(-22.2,s*10,16+i*2.35),y,4.4,.63,carbon);

            BastionLeg(m,stance,x,y,s,phase,near);
            int arm=s==1?1:2;
            if(sockets)m.SurfaceId=arm;
            var elbow=stance+Hardpoint.Turn(Hardpoint.Center(4,false,arm),course);
            m.Round(P(-3,s*16,26),P(-3,s*28,26),x,8,8,carbon,1,true);
            m.Round(P(-3,s*24,25),elbow,y,7.4,7.5,steel,.77);
            m.Round(elbow-y*8,elbow+y*8,x,6.7,6.7,carbon,1,true);
            m.Round(elbow+outboard*7,elbow+outboard*9,x,5.4,5.4,steel,.8,true);
            m.Round(elbow+outboard*9,elbow+outboard*9.5,x,3,3,joint);
            m.Bevel(P(-2,s*26.5,21),P(-3,s*24.4,32.6),x,12,8.73,armour,.78);
            m.Bevel(P(-2,s*26.72,21.5),P(-2.25,s*26.4,23.64),x,12.2,8.9,ivory,.96);
            m.Bevel(P(-3,s*24.4,30.5),P(-3,s*24.4,34.5),x,9.43,6.84,steel,.83);
            m.Shell(P(-2,s*34.7,26.9),x,Z-outboard*.32,(outboard+Z*.32).Unit,paint,red,
                BastionShoulder,1.06);
            if(near)
            {
                for(int i=0;i<3;i++)m.Part(P(-5+i*2.8,s*35.1,27),P(-3.3+i*2.8,s*34.05,30.28),outboard,.39,.73,carbon);
                m.Round(P(8.7,s*26,26),P(10.03,s*26,26),y,2.65,2.65,joint,1,true);
                m.Round(P(10.04,s*26,26),P(10.4,s*26,26),y,1.89,1.89,edge);
            }
            BastionArm(m,elbow,course,s,fit.At(arm),poses.At(arm),near);
            if(sockets)m.SurfaceId=-1;
        }
    }

    private static void BastionLeg(Mesh m,V v,V x,V y,int s,double phase,bool near)
    {
        const int carbon=0x172333,joint=0x253448,steel=0x51677C,metal=0xC2D3D7,
            plate=0x456789,paint=0xE15E2D,rim=0xFF8A3E;
        V o=y*s;
        double step=Math.Sin(phase)*s,lift=Math.Max(0,Math.Cos(phase)*s)*4*Math.Min(1,Math.Abs(phase)*2);
        V hip=v-x*4+o*11,knee=v+x*(6+step*4)+o*14-Z*(10-lift),heel=v+x*(step*8)+o*15-Z*(21.6-lift);
        m.Round(hip-y*6,hip+y*6,x,7.8,7.8,joint,1,true);
        m.Bevel(hip,knee,y,7.7,7.6,plate,.84);
        m.Round(hip+o*6,hip+o*8,x,6.6,6.6,steel,.85,true);
        m.Round(hip+o*8,hip+o*8.6,x,4.8,4.8,carbon,.94,true);
        m.Round(hip+o*8.6,hip+o*9.4,x,2.7,2.7,metal);
        m.Round(heel,knee,y,6,6,carbon,1,true);
        m.Bevel(heel+Z*3,knee,y,8.52,8.55,plate,.95);
        m.Round(knee-y*8.6,knee+y*8.6,x,6.4,6.4,carbon,1,true);
        m.Round(knee+o*8.6,knee+o*9.85,x,5.25,5.25,steel,.85,true);
        m.Round(knee+o*9.85,knee+o*10.4,x,3.54,3.54,joint,1,true);
        m.Round(knee+o*10.4,knee+o*10.95,x,2,2,rim);
        m.Shell(knee+x*8.6,y,Z-x*.23,(x+Z*.23).Unit,paint,joint,
            BastionKnee,1.36);
        if(near)
        {
            for(int j=0;j<2;j++)m.Part(knee+x*(9-j*.42)+Z*(1.9*j),knee+x*(9.6-j*.42)+Z*(1.9*j),y,3.3,.51,joint);
            V ram=heel-x*5,basePin=hip-x*3;
            m.Round(ram,basePin,y,1.81,1.81,metal);
            m.Round(basePin,ram*.65+basePin*.35,y,2.63,2.63,joint);
        }
        m.Round(heel-Z*2,heel+Z*4,x,6.1,6.1,steel,.82,true);
        m.Bevel(heel-Z*4.4,heel-Z*1.6,x,9.7,9.4,carbon,.9);
        m.Bevel(heel-Z*1.6,heel+Z*2,x,8.78,8.52,plate,.74);
        for(int j=-1;j<=1;j+=2)
        {
            var toe=heel+x*10+y*(4.7*j);
            m.Bevel(toe-Z*4.4,toe-Z*2,x,5.6,4.16,carbon,.95);
            m.Bevel(toe-Z*2,toe-x*3+Z*1.25,x,5.7,4.2,steel,.75);
            m.Part(toe+x*5.42-Z*2.85,toe+x*5.66-Z*2.85,y,2.85,.61,paint);
        }
    }
}
