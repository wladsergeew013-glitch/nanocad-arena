namespace CadDustLab;
internal static partial class WorldArt
{
    private static readonly (double,double)[] MantletPlate={(-27,-5),(-19,-11),(5,-11),(16,-4),(15,3),(7,8.85),(-17,9.3),(-26,4)};
    private static readonly (double,double)[] MantletStripe={(-14,-8.6),(5,-8.6),(12,-2.8),(10.7,3.3),(4.5,6.58),(-12.2,6.58)};
    private static readonly (double,double)[] SkirtPlate={(-46,-6),(-39,-17),(24,-17),(36,-7),(29,9),(20,14),(-37,14),(-45,8)};
    private static readonly (double,double)[] DoorPlate={(-16,-11),(2,-11),(9,-5),(9,9),(-14,11),(-19,4)};
    private static readonly (double,double)[] ExhaustPlate={(-41,-4),(-33,-12),(-21,-12),(-21,9),(-38,9)};

    // One closed track path drives the tread blocks on both tracked hulls.
    // The top run is hidden by the shoulder. The run under the wheels moves
    // backwards at ground speed and the return run moves forwards.
    private static void Tread(Mesh m,V root,V x,V y,double width,double length,double travel,bool rear=false)
    {
        const int carbon=0x172333,steel=0x51677C,rubber=0x253448,dust=0x839BB1;
        V P(double l,double b,double h)=>root+x*l+y*b+Z*h;
        double l=length;
        bool fine=m.Hardware;
        m.Bevel(P(-l,0,-10),P(l,0,-10),y,width-1.6,14.4,carbon);
        m.Bevel(P(l-4,0,-8),P(l+7.7,0,-14),y,width-1.6,9,carbon,.71);
        m.Bevel(P(-l+4,0,-9),P(-l-6.1,0,-14),y,width-1.7,9,carbon,.7);
        int wheels=length>35?6:4;
        for(int i=0;i<wheels;i++)
        {
            double at=-l+2+(l-2)*2*i/(wheels-1);
            double z=i==0||i==wheels-1?-14:-15;
            m.Round(P(at,-width+.05,z),P(at,width,z),x,9.23,9.23,rubber,1,fine);
            m.Round(P(at,width,z),P(at,width+1.12,z),x,6.83,6.83,steel,.88,fine);
            m.Round(P(at,width+1.12,z),P(at,width+1.87,z),x,3.55,3.55,carbon,.92,fine);
            if(fine)m.Round(P(at,width+1.87,z),P(at,width+2.17,z),x,1.94,1.94,dust,.94,true);
        }
        ReadOnlySpan<V> path=stackalloc V[]{P(-l+6,0,-24.39),P(-l-5,0,-20.4),P(-l-8,0,-11.3),P(-l+2,0,3.82),
            P(l-13,0,4.62),P(l+6.85,0,-8.4),P(l+8,0,-14.5),P(l+3,0,-21.24),P(l-5,0,-24.39),P(-l+6,0,-24.39)};
        Span<double> distance=stackalloc double[10];
        distance[0]=0;
        for(int j=1;j<path.Length;j++)
        {
            distance[j]=distance[j-1]+(path[j]-path[j-1]).Length;
            m.Part(path[j-1],path[j],y,width-1.34,.83,carbon);
        }
        if(!fine)return;
        double loop=distance[^1];
        int steps=(int)Math.Round(loop/7.87);
        double stride=loop/steps;
        V At(ReadOnlySpan<V> pts,ReadOnlySpan<double> arc,double d)
        {
            d-=loop*Math.Floor(d/loop);
            int i=1;
            while(i<arc.Length-1&&arc[i]<d)i++;
            return pts[i-1]+(pts[i]-pts[i-1])*((d-arc[i-1])/(arc[i]-arc[i-1]));
        }
        for(int i=0;i<steps;i++)
        {
            V a=At(path,distance,i*stride+travel),b=At(path,distance,(i+.94)*stride+travel);
            V q=(a+b)*.5;
            if(q.Z>=root.Z+1.5||rear&&q.Z>=root.Z-1)continue;
            var outer=x.Cross(Z).Cross((b-a).Unit).Unit;
            m.Bevel(a,b,y,width,1.05,rubber);
            m.Bevel(a+(b-a)*.31+outer,b-(b-a)*.29+outer,y,width*.88,.71,steel);
            m.Part(a+y*(width-.1),b+y*(width-.1),y,.37,.73,0x35485B);
        }
    }

    // The azimuth cradle surrounds the elevation joint. Only the collars
    // and sleeves share the individual barrel's recoil.
    private static void CarrierMantlet(Mesh m,V v,Mount rig,int kind,double flash,int hand)
    {
        const int carbon=0x172333,steel=0x51677C,dark=0x253448,enamel=0x456789,
            ivory=0xDDE3D8,orange=0xF57C32,red=0xB7492B,lens=0x60F7E3;
        V x=rig.Side.Cross(Z),y=rig.Side,head=v+rig.Pivot;
        V P(double l,double b,double h)=>head+x*l+y*b+Z*h;
        bool fine=m.Hardware;
        m.Round(P(-4,0,-18.54),P(-4,0,-11.9),x,20.72,22.64,dark,1,fine);
        m.Round(P(-4,0,-13.7),P(-4,0,-11.7),x,22.47,22.71,steel,1,fine);
        m.Bevel(P(-22,0,-6),P(-16,0,6.6),x,7.56,16.57,enamel,.78);
        m.Bevel(P(-17,0,5),P(-15,0,9),x,8.32,14.22,enamel,.89);
        m.Round(P(-15,3.8,8.46),P(-15,3.8,10.36),x,7.37,7.27,carbon,.96,fine);
        m.Round(P(-15,3.8,10.17),P(-15,3.8,11.67),x,7.26,6.56,steel,1,fine);
        for(int s=-1;s<=1;s+=2)
        {
            V side=y*s;
            m.Bevel(P(-5,s*17.82,-11.88),P(-6,s*17.82,7.1),x,18.86,5.78,enamel,.92);
            m.Shell(P(0,22.27*s,0),x,Z,side,enamel,steel,
                MantletPlate,2.94,.085);
            m.Shell(P(0,25.24*s,0),x,Z,side,orange,red,
                MantletStripe,1.26,.092);
            m.Bevel(P(10,18.77*s,5.44),P(16.73,s*18.77,-4.75),side,4.76,3.27,steel,.95);
            m.Round(P(-2,26.24*s,-.6),P(-2,s*27.8,-.6),x,5.93,5.93,dark,1,fine);
            m.Round(P(-2,s*27.84,-.6),P(-2,s*28.5,-.6),x,4.14,4.14,steel,1,fine);
            m.Bevel(P(-21,s*18.52,5.76),P(6,s*18.52,7.67),side,5.61,2.38,enamel,.72);
            if(!fine)continue;
            for(int j=0;j<3;j++)
            {
                double d=17.03+j*2.83;
                m.Part(P(-d,25.36*s,-4.8),P(-d+1.6,25.36*s,3.91),side,.61,.8,carbon);
            }
            m.Part(P(-5.3,28.61*s,0),P(1.3,28.61*s,0),side,.22,.71,ivory);
            m.Bevel(P(14,s*17.8,3.87),P(16.74,s*17.8,3.18),side,3.91,2.11,dark,.8);
            m.Part(P(16.82,s*17.8,3.14),P(17.37,s*17.8,3.14),side,2.39,.67,lens);
        }
        if(!fine)return;
        m.Bevel(P(-16,-7.2,8.95),P(-16,-7.2,12.76),x,4.71,3.62,dark,.84);
        m.Part(P(-12.23,-7.2,11.27),P(-11.49,-7.2,11.27),y,2.13,.77,lens);
        m.Round(P(-23,13,6.42),P(-23,13,11.7),x,1.67,1.67,steel);
        m.Round(P(-23,13,11.7),P(-25,13,26.15),x,.45,.19,carbon);
        m.Bevel(P(-16,3.5,11.68),P(-16,3.5,12.33),x,3.85,.94,ivory);
        if(kind is not (0 or 2))return;
        for(int s=-1;s<=1;s+=2)
        {
            if(kind==2&&s>0)break;
            double offset=kind==2?0:s*.255*GalleryMesh.Size;
            double stroke=kind==2||s==hand?BarrelMotion.Slide(2,kind,flash):0;
            V Tube(double d)=>head+rig.Along*(d-stroke)+y*offset;
            double r=kind==2?5.84:3.98;
            m.Round(Tube(16),Tube(25),y,r+1.22,r+.65,dark,.97,true);
            m.Round(Tube(24),Tube(26),y,r+.82,r+.75,orange,.93,true);
            for(int j=0;j<(kind==2?6:3);j++)
                m.Round(Tube(26.4+j*2.13),Tube(27.69+j*2.13),y,r+.36,r+.36,steel,.94,true);
            m.Round(Tube(rig.Span-.2),Tube(rig.Span+.06),y,r*.61,r*.61,carbon,.93,true);
        }
    }

    private static void CarrierShell(Mesh m,V v,V x,V y,double travel,double scale)
    {
        const int carbon=0x172333,steel=0x51677C,dark=0x253448,enamel=0x456789,
            ivory=0xDDE3D8,orange=0xF57C32,red=0xB7492B,lamp=0xFFE797;
        bool fine=m.Hardware;
        V P(double along,double side,double h)=>v+x*along+y*side+Z*h;
        void Block(double l,double b,double h,double length,double width,double thick,int c,double tip=1)=>
            m.Bevel(P(l,b,h),P(l,b,h+thick),x,length,width,c,tip);
        Block(-3,0,-20,42,19.5,24,dark,.88);
        Block(-9,0,-6,36,26,19,steel,.95);
        Block(-6,0,8,31,21,6,enamel,.91);
        m.Bevel(P(22,0,9),P(43,0,-7.2),y,17.4,6.14,steel,.88);
        m.Bevel(P(21,0,13),P(44,0,-5),y,12.53,3.55,enamel,.86);
        m.Bevel(P(24,0,15.46),P(43,0,.5),y,3.6,.59,orange,1.12);
        m.Bevel(P(41,0,-7),P(46,0,-9),y,17.1,5,carbon,.93);
        m.Bevel(P(45,0,-8),P(47,0,-9),y,11.31,3.7,dark,.89);
        if(fine)
        {
            for(int j=-4;j<=4;j++)
                m.Part(P(46.7,2.1*j,-12),P(47.53,2.1*j,-6),y,.59,.63,steel);
            Block(-32,0,12.91,8.7,13,1.42,carbon);
            for(int j=-5;j<=5;j++)
                m.Part(P(-39,j*2.15,14.23),P(-25,j*2.15,14.49),y,.64,.59,steel);
            m.Bevel(P(-45.8,0,-4),P(-47.5,0,-4),y,15,12,carbon);
            m.Bevel(P(-47.5,0,-4),P(-48.4,0,-4),y,13.55,10.39,enamel);
            for(int j=0;j<4;j++)m.Part(P(-48.84,-9,-10+4*j),P(-48.84,9,-10+4*j),x,.54,.73,dark);
        }
        m.Round(P(-6,0,13.5),P(-6,0,17),x,20,19,carbon,.96,true);
        m.Round(P(-6,0,16.9),P(-6,0,18),x,18.3,18.3,orange);
        for(int s=-1;s<=1;s+=2)
        {
            V side=y*s;
            Tread(m,P(0,25*s,0),x,side,9.21,44,travel/scale);
            // Sloped track shoulders leave the return run visible at the nose.
            Block(-9,25*s,2.21,35.8,10.5,12.5,enamel,.91);
            m.Shell(P(0,35.4*s,0),x,Z,side,enamel,steel,
                SkirtPlate,2.3,.064);
            m.Shell(P(0,37.68*s,0),x,Z,side,orange,red,
                DoorPlate,1.74,.092);
            m.Shell(P(0,37.64*s,0),x,Z,side,steel,dark,ExhaustPlate,1.87,.094);
            m.Bevel(P(25,25*s,9.8),P(35,25*s,3.22),y,9.66,5.05,orange,.93);
            m.Bevel(P(31,25*s,8.34),P(36.2,25*s,5.74),y,6.42,2.31,carbon,.87);
            m.Bevel(P(35,25*s,6.2),P(36.74,25*s,5.6),y,4.7,1.2,lamp,.8);
            Block(-26,25*s,14.27,11.9,7.44,2.1,steel,.88);
            m.Round(P(-37,25*s,14.37),P(-37,25*s,21.8),x,3.54,3.54,carbon,.85,fine);
            if(!fine)continue;
            m.Round(P(-37,25*s,21.8),P(-37,25*s,23.01),x,3.55,3.55,steel,.91,true);
            m.Round(P(-37,25*s,23.02),P(-37,25*s,23.14),x,2.26,2.26,carbon,.91,true);
            for(int j=0;j<4;j++)
            {
                double d=18+3.1*j;
                m.Part(P(-d,20*s,16.39),P(-d,30*s,16.39),x,.79,.51,carbon);
                m.Bevel(P(14+j*3,37.12*s,-9),P(16+j*3,37.12*s,-2),side,.66,.8,carbon);
            }
            for(int t=-1;t<=1;t+=2)
            {
                m.Bevel(P(-4,37.88*s,-4),P(-4+t*6,37.88*s,.32),side,.47,1.39,ivory);
                for(int h=-1;h<=1;h+=2)
                    m.Round(P(-4+t*9,37.31*s,h*6),P(-4+t*9,38.17*s,h*6),x,.88,.88,steel,.87);
            }
            m.Bevel(P(20,9*s,13.86),P(26,9*s,11.8),y,5,2.55,dark,.91);
            m.Bevel(P(25.1,9*s,12.12),P(26.77,9*s,11.55),y,3.66,1.11,0x88DAF4,.9);
            m.Bevel(P(-43,25*s,6),P(-45.8,25*s,6),y,4.17,2.36,carbon);
            m.Bevel(P(-45.82,25*s,6),P(-46,25*s,6),y,3,1.13,0xFF5331);
        }
    }
}
