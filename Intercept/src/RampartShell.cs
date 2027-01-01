namespace CadDustLab;
internal static partial class WorldArt
{
    private static readonly (double,double)[] RamSide={(-30,-6),(-25,-13),(16,-13),(28,-7),(24,6),(15,12),(-20,12),(-30,6)};
    private static readonly (double,double)[] RamCasemate={(-28,-7),(-21,-11),(5,-11),(23,-3),(19,7),(9,11),(-24,11),(-28,5)};
    private static readonly (double,double)[] RamMark={(-10,-5),(2,-9),(10,-5),(10,6),(5,8),(-7,8),(-10,6)};

    private static void RampartHull(Mesh m,V v,V x,V y,double travel,double scale)
    {
        const int carbon=0x172333,steel=0x51677C,dark=0x253448,enamel=0x456789,
            ivory=0xDDE3D8,orange=0xF57C32,red=0xB7492B,lamp=0xFFF0B4;
        V P(double l,double b,double h)=>v+x*l+y*b+Z*h;
        void Block(double l,double b,double h,double a,double w,double rise,int tint,double end=1)=>
            m.Bevel(P(l,b,h),P(l,b,h+rise),x,a,w,tint,end);
        bool fine=m.Hardware;
        // A central keel bridges four separate track bogies. The rear pair
        // is offset outwards and the forward pair extends past the glacis.
        Block(-4,0,-18,56,31,16,carbon,1.08);
        Block(-4,0,-10,61,34,18,dark,1.03);
        Block(-11,0,6,56,33,12,enamel,.91);
        m.Bevel(P(18,0,13),P(56,0,-3),y,22,6.1,enamel,.87);
        m.Bevel(P(25,0,17),P(54,0,4.2),y,10.6,2.1,dark,.91);
        m.Bevel(P(25,0,18.3),P(54,0,5.5),y,8.6,1.8,orange,.93);
        m.Bevel(P(51,0,-6),P(61,0,-7),y,20,7.3,steel,.8);
        m.Bevel(P(56,0,-5),P(62,0,-5),y,12,4.6,carbon,.95);
        m.Bevel(P(-59,0,-2),P(-67,0,-2),y,27,13,dark,.9);
        if(fine)
        {
            for(int j=-4;j<=4;j++)m.Part(P(61.6,j*2.35,-8.6),P(62.65,j*2.35,-1.47),y,.75,.66,steel);
            for(int s=-1;s<=1;s+=2)
            {
                m.Bevel(P(37,0,15.4),P(32,6.2*s,17.65),y,1.77,.67,ivory);
                m.Bevel(P(43,0,12.76),P(38,6.2*s,15),y,1.77,.67,ivory);
            }
            Block(-54,0,18,8,19,1.32,carbon);
            for(int j=-6;j<=6;j++)m.Part(P(-60,j*2.57,19.5),P(-48,j*2.57,19.5),y,.62,.65,steel);
            for(int i=0;i<6;i++)m.Bevel(P(-66.7,-19,8.6-i*3.65),P(-66.7,19,8.6-i*3.65),x,1.36,1.05,steel);
        }
        m.Round(P(-13,0,16),P(-13,0,21.5),x,29.3,28.8,carbon,.98,fine);
        m.Round(P(-13,0,20.8),P(-13,0,22.37),x,28,28,orange,.99,fine);
        for(int s=-1;s<=1;s+=2)
        {
            V side=y*s;
            Tread(m,P(38,34*s,0),x,side,11.43,27,travel/scale);
            Tread(m,P(-37,40*s,0),x,side,12.3,28,travel/scale,true);
            m.Bevel(P(-18,37*s,-9),P(26,35*s,-8),y,10,9,carbon);
            m.Round(P(0,30*s,-5),P(0,48.5*s,-5),x,10,10,dark,.9,fine);
            m.Round(P(0,48.5*s,-5),P(0,49.5*s,-5),x,6.1,6.1,steel,.9,fine);
            m.Round(P(0,49.5*s,-5),P(0,50.4*s,-5),x,3.8,3.8,orange,.87,fine);
            for(int j=0;j<2;j++)
            {
                bool rear=j==1;
                double l=rear?-37:38,b=rear?40:34,h=rear?17.63:15.41,edge=rear?53.24:46.31;
                Block(l-6,b*s,3,28.2,13.43,h-3,enamel,.89);
                m.Shell(P(l-1,edge*s,1),x,Z,side,enamel,steel,RamSide,2.12,.071);
                m.Shell(P(l-9,edge*s,1),x,Z,side,rear?orange:steel,rear?red:dark,RamMark,4.06,.083);
                Block(l+1,b*s,h-.32,12.7,10.5,1.83,rear?steel:orange,.91);
                if(!fine)continue;
                for(int k=-1;k<=1;k+=2)
                {
                    m.Bevel(P(l-9,(edge+4.41)*s,-2),P(l-9+k*5,(edge+4.41)*s,1.32),side,.68,1.27,ivory);
                    for(int e=-1;e<=1;e+=2)m.Round(P(l-9+k*7,(edge+3.46)*s,2+e*5),P(l-9+k*7,(edge+4.67)*s,2+e*5),x,.94,.94,carbon,.91);
                }
                for(int k=0;k<4;k++)
                    m.Part(P(l+5+k*3,(edge+2.03)*s,-5),P(l+7.61+k*3,(edge+2.03)*s,5),side,.57,1.04,carbon);
                for(int k=0;k<2;k++)
                    m.Part(P(l+(k*2-1)*10,(b-8)*s,h+1.79),P(l+(k*2-1)*10,(b+8)*s,h+1.79),x,1.22,.67,dark);
            }
            m.Bevel(P(49,34*s,10),P(64,34*s,-.62),y,12.08,6.25,orange,.84);
            m.Bevel(P(53,34*s,13.7),P(60,34*s,9.42),y,9.27,2.91,carbon,.84);
            m.Bevel(P(58,34*s,11.84),P(60.7,34*s,10.14),y,6.87,1.42,lamp,.84);
            m.Bevel(P(9,34*s,12.5),P(24,34*s,12.5),y,11.6,5.29,dark,.81);
            m.Bevel(P(21,34*s,12.5),P(27,34*s,12.5),y,8,2.12,steel,.88);
            m.Bevel(P(26,34*s,12.5),P(27.5,34*s,12.5),y,6,.96,0x68F0FE);
            for(int k=0;k<2;k++)
            {
                double d=26+9*k;
                m.Round(P(-54,d*s,11),P(-55,d*s,25),x,4.87,4.87,steel,.91,fine);
                m.Round(P(-55,d*s,21),P(-55.5,d*s,26),x,4.86,4.86,dark,.94,fine);
                m.Round(P(-55.5,d*s,26),P(-55.5,d*s,26.29),x,3.2,3.2,0x0B1826,.95,fine);
            }
            if(fine)
            {
                m.Bevel(P(-67,33*s,7),P(-70,33*s,7),y,7.5,2.8,carbon,.86);
                m.Bevel(P(-70,33*s,7),P(-70.5,33*s,7),y,6,1.57,0xFF5331);
                for(int j=0;j<3;j++)
                    m.Bevel(P(39+j*4,15*s,11.23-j*1.72),P(41+j*4,15*s,10.37-j*1.72),y,4.57,.82,steel);
            }
        }
    }

    private static void RampartTurret(Mesh m,V v,V bx,V by,Mount rig,Pods poses,double flash,int hand)
    {
        const int carbon=0x172333,steel=0x51677C,dark=0x253448,enamel=0x456789,
            ivory=0xDDE3D8,orange=0xF57C32,red=0xB7492B,lens=0x63FFDF;
        V x=rig.Side.Cross(Z),y=rig.Side,head=v+rig.Pivot;
        V P(double l,double b,double h)=>head+x*l+y*b+Z*h;
        bool fine=m.Hardware;
        m.Bevel(P(-6,0,-13.1),P(-6,0,9),x,31.5,26.8,enamel,.91);
        m.Bevel(P(-8,0,8),P(-8,0,12.5),x,26,23.3,steel,.95);
        m.Bevel(P(-7,0,12),P(-7,0,13.3),x,24.8,22.7,enamel,.93);
        m.Bevel(P(4,0,12),P(4,0,14.2),x,10,6.1,orange,.89);
        m.Bevel(P(15.91,0,9),P(23,0,9),y,6.4,4.3,dark,.84);
        m.Bevel(P(23,0,9),P(23.62,0,9),y,4.61,1.34,lens,.82);
        m.Round(P(-13,10,12),P(-13,10,16),x,9.3,9.3,carbon,.93,fine);
        m.Round(P(-13,10,16),P(-13,10,18),x,9.2,9.2,steel,.81,fine);
        m.Bevel(P(-15,10,18),P(-12,10,18.79),y,4,1,dark);
        m.Bevel(P(-11,-9,12.37),P(-11,-9,17.41),x,6.3,6.28,carbon,.92);
        m.Bevel(P(-11,-9,17),P(-11,-9,21),x,7.3,7.36,enamel,.9);
        m.Bevel(P(-4,-9,18),P(-3,-9,18),y,4.79,1.37,lens);
        for(int s=-1;s<=1;s+=2)
        {
            V side=y*s;
            m.Bevel(P(-23,19*s,-1),P(-40,19*s,-1),y,8.52,10.4,dark,.91);
            m.Bevel(P(-35,19*s,-2),P(-41,19*s,-2),y,8.34,6.6,steel,.87);
            m.Shell(P(0,23*s,0),x,Z,side,enamel,steel,RamCasemate,5.08,.063);
            m.Shell(P(-9,27.65*s,.16),x,Z,side,orange,red,RamMark,2.1,.084);
            m.Bevel(P(9,21*s,8.11),P(23,20.5*s,1.52),y,6.9,6.17,orange,.8);
            m.Bevel(P(20,21*s,2.47),P(25,21*s,-.06),y,5,4,carbon,.91);
            m.Bevel(P(24,21*s,.77),P(25.46,21*s,.77),y,3.54,1.28,lens,.86);
            if(fine)
            {
                for(int j=0;j<4;j++)m.Part(P(-41.1,13.6*s,1.74-j*2.7),P(-41.1,24*s,1.74-j*2.7),x,.58,.77,carbon);
                m.Round(P(-27,17*s,13),P(-27,17*s,16.4),x,2.43,2.43,dark,.87);
                m.Round(P(-27,17*s,16),P(-32,17*s,s>0?36:31),x,.61,.61,steel,.37);
                for(int j=0;j<3;j++)
                    m.Part(P(5+j*3,28.06*s,3),P(7.21+j*3,28.06*s,-3.3),side,.54,1.05,carbon);
                for(int j=-1;j<=1;j+=2)
                    m.Bevel(P(-9,30.23*s,-2.61),P(-9+j*5.7,30.23*s,1.66),side,.37,1.37,ivory);
            }
            // Each tube slides through its own fixed cradle after ignition.
            double index=s*rig.Port,slide=s==hand?BarrelMotion.Slide(Titan.Rampart,0,flash):0;
            V Rest(double a)=>v+rig.Local(a,index);
            V Q(double a)=>Rest(a-slide);
            void Tube(double a,double b,double r,int tint,double end=1)=>
                m.Round(Q(a),Q(b),y,r,r,tint,end,fine);
            m.Round(Rest(8),Rest(29),y,9.95,9.95,carbon,.89,fine);
            m.Round(Rest(25),Rest(38),y,8.61,8.61,steel,.98,fine);
            m.Round(Rest(27),Rest(30.2),y,8.96,8.96,orange,1,fine);
            Tube(37,56,6.67,dark,.88);
            Tube(55,83,4.92,steel,.96);
            Tube(81,87,5.74,dark);
            Tube(86,90,5.47,orange);
            Tube(89,101.91,6.43,carbon,.96);
            Tube(101.9,103,6.28,steel,.98);
            Tube(103,103.12,4.18,0x0C1424);
            if(fine)
            {
                for(int j=0;j<5;j++)Tube(38+3.3*j,39.7+3.3*j,7.18,j==0?orange:steel);
                for(int j=0;j<3;j++)
                    m.Part(Q(92+3.13*j)+side*6.28-Z*1.72,Q(92+3.13*j)+side*6.28+Z*1.72,side,.41,.76,0x0B1522);
                for(int d=-1;d<=1;d+=2)
                {
                    var shift=rig.Up*(d*6.53);
                    m.Round(Rest(30)+shift,Q(53)+shift,y,1.38,1.38,dark);
                    m.Round(Rest(28)+shift,Rest(34)+shift,y,1.83,1.83,ivory);
                }
            }
            if(flash>0&&s==hand)m.MuzzleBlast(Q(103),rig.Along,y,8.86,flash,false,true,hand);
            var pose=s==1?poses.Left:poses.Right;
            V origin=v+bx*4+by*(54*s)+Z*18;
            V f=bx*Math.Cos(pose.Yaw)+by*Math.Sin(pose.Yaw),across=Z.Cross(f);
            V aim=f*Math.Cos(pose.Pitch)+Z*Math.Sin(pose.Pitch);
            m.Bevel(origin-by*(s*20)-Z*18,origin-Z*9,bx,10.6,7.4,enamel,.92);
            m.Round(origin-Z*13,origin-Z*6,bx,10,10,steel,.79,fine);
            m.Round(origin-Z*7,origin-Z*4,bx,8,8,orange,.95,fine);
            m.Bevel(origin-aim*10,origin+aim*8,across,7.8,7.6,dark,.82);
            m.Bevel(origin-aim*10+Z*4,origin+aim*7+Z*4,across,8.55,4.48,enamel,.92);
            m.Bevel(origin-aim*4+Z*7,origin+aim*5+Z*7,across,7.41,1.91,orange,.86);
            for(int j=-1;j<=1;j+=2)
            {
                bool firing=pose.Pulse>0&&j==(pose.Bore<0?-1:1);
                V q=origin+across*(j*Hardpoint.Spacing);
                double tip=Hardpoint.Span(1)-(firing?BarrelMotion.SideSlide(pose.Pulse):0);
                m.Round(q+aim*5,q+aim*10,across,2.65,2.65,carbon,.96,fine);
                m.Round(q+aim*9,q+aim*(tip-3),across,2.4,2.4,steel,.84,fine);
                m.Round(q+aim*(tip-6),q+aim*tip,across,2.57,2.57,carbon,.93);
                m.Round(q+aim*(tip-5.7),q+aim*(tip-4.1),across,2.62,2.62,orange,.98);
                if(fine)m.Round(q+aim*tip,q+aim*(tip+.13),across,1.38,1.38,0x070E17);
                if(firing)m.MuzzleBlast(q+aim*tip,aim,across,3.8,pose.Pulse,false,false,j);
            }
        }
    }
}
