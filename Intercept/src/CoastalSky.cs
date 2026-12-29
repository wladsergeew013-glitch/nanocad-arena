namespace CadDustLab;

public sealed partial class Scene
{
    private static readonly Lazy<Distant[]> Evening=new(PortSunset);
    private static readonly Lazy<SkylineGroup[]> Harbour=new(PortRoadstead);

    private static int CoastTone(double elevation)
    {
        if(elevation<0)return SkyTone(0xEEC08B,0xC18455,Math.Sqrt(-elevation)*1.31);
        if(elevation<.17)return SkyTone(0xFFDE9C,0xFDA063,elevation/.17);
        if(elevation<.43)return SkyTone(0xFDA063,0xB46B69,(elevation-.17)/.26);
        return SkyTone(0xB46B69,0x324666,(elevation-.43)/.48);
    }

    private static Distant[] PortSunset()
    {
        var sky=new List<Distant>();
        var random=new Random(1707);
        V z=new(0,0,1);
        for(int i=0;i<53;i++)
        {
            double yaw=i*2.39996,h=.12+.74*random.NextDouble();
            var center=Bearing(yaw)+z*h;
            var span=Bearing(yaw+Math.PI/2)*(.09+random.NextDouble()*.36);
            var rise=z*(.007+.045*random.NextDouble());
            var a=(center-span)*880;var b=(center-span*.11+rise)*880;
            var c=(center+span)*880;var d=(center-span*.31-rise*.23)*880;
            sky.Add(new(new[]{a,b,c,d},h>.41?0x593D58:0xAD5551,center.Unit,131));
            sky.Add(new(new[]{d,c,(center+span*.07-rise*.42)*880},0xFFC36D,center.Unit,156));
        }
        SunGlow(sky,.202,.056,0xFFCB5B,0xFFF0AD);
        return sky.ToArray();
    }

    private static SkylineGroup[] PortRoadstead()
    {
        var result=new List<SkylineGroup>();
        var shapes=new List<Distant>();
        var rnd=new Random(1704);
        V z=new(0,0,1),middle=TacticalView.WorldMid;
        void Face(int color,params V[] p)
        {
            for(int i=0;i<p.Length;i++)p[i]*=.5;
            shapes.Add(new(p,color,default));
        }
        void End()
        {
            var p=shapes.SelectMany(s=>s.Vertices).ToArray();
            V low=new(p.Min(q=>q.X),p.Min(q=>q.Y),p.Min(q=>q.Z));
            V high=new(p.Max(q=>q.X),p.Max(q=>q.Y),p.Max(q=>q.Z));
            result.Add(new(new Bounds(low,high),shapes.ToArray()));
            shapes.Clear();
        }
        // Break up the edge of the arena with sloping sandbanks beyond the
        // BSP. They are drawn first, at the same grade as the dry tidal flat.
        for(int k=0;k<4;k++)
        {
            V a=k switch {0=>new(-5184,4512,0),1=>new(6912,4512,0),2=>new(6912,-3168,0),_=>new(-5184,-3168,0)};
            V b=k switch {0=>new(6912,4512,0),1=>new(6912,-3168,0),2=>new(-5184,-3168,0),_=>new(-5184,4512,0)};
            V d=(b-a).Unit,outside=z.Cross(d);
            for(int j=0;j<12;j++)
            {
                V s=a+(b-a)*(j/12d),f=a+(b-a)*((j+1)/12d);
                bool salt=k==0||k==1&&j<=1||k==3&&j>=10;
                var m=(s+f)*.5+outside*(220+190*rnd.NextDouble());
                var q=s+outside*1970-d*1263;
                Face(salt?0xEED3A2:0xDA955D,s,f,m);
                Face(salt?0xEAC390:0xD39158,s,m,q);
                Face(salt?0xEAC390:0xD39158,m,f,q);
                Face(salt?0xEAC390:0xD39158,f,f+outside*1970,q);
                End();
            }
        }
        // Layered sandstone. Broken plateau rims and dark clefts give each
        // ridge its own silhouette rather than a continuous mountain wall.
        for(int layer=0;layer<3;layer++)
        {
            double radius=layer==0?20700:layer==1?13800:9400;
            int[] sun={0xE99970,0xC07158,0xAF634A},shade={0xCE7D68,0xA95952,0x824045};
            const double turn=Math.Tau/18;
            for(int i=0;i<18;i++)
            {
                double yaw=turn*(i+layer*.47);
                double valley=1-.7*Math.Max(0,Math.Cos(yaw-.56));
                double height=radius*valley*(.54+.7*rnd.NextDouble())*(layer==0?.163:layer==1?.115:.046);
                double shelf=height*(.18+.28*rnd.NextDouble());
                double a=.12+.21*rnd.NextDouble(),b=.68+.17*rnd.NextDouble();
                V At(double t,double h)=>middle+Bearing(yaw+t*turn)*radius+z*h;
                var foot=At(0,0);var toe=At(1,0);
                var high=At(a,height);var ledge=At(b,height*(.98+rnd.NextDouble()*.04));
                var left=At(a-.05,shelf*1.17);var right=At(b+.04,shelf*.88);
                var shelfA=At(a-.01,height*.83);var shelfB=At(b+.01,ledge.Z*.83);
                int tall=shade[layer],hot=sun[layer];
                Face(hot,foot,left,high);
                Face(tall,left,right,shelfB,shelfA);
                Face(SkyTone(hot,tall,.34),shelfA,shelfB,ledge,high);
                Face(SkyTone(hot,0xFFBD6D,.34),shelfA,shelfB,shelfB+z*28,shelfA+z*28);
                Face(tall,right,toe,ledge);
                if(i%3==1)
                {
                    var spur=At(.51,height*1.16);
                    Face(hot,At(.35,height*.79),At(.53,height*.89),spur,At(.42,height*1.14));
                    Face(tall,At(.53,height*.89),At(.65,height*.72),At(.58,height*1.13),spur);
                }
                Face(hot,foot,toe,right,left);
                var split=At(a+.07,shelf*.6);
                Face(SkyTone(hot,0xFDB974,.34),foot,split,high);
                Face(SkyTone(hot,tall,.67),split,right,shelfA);
                if(layer==1||i%2==0)
                {
                    var ridge=At(b-.06,height*.56);
                    Face(SkyTone(tall,0x6E4756,.32),right,At(b+.074,shelf*.46),ridge);
                    Face(hot,At(b-.13,shelf*.89),right,ridge);
                }
                End();
            }
        }
        // Wind-eroded basin and the skeleton of a distant oil terminal.
        for(int i=0;i<24;i++)
        {
            double yaw=i*Math.Tau/24;
            var normal=Bearing(yaw);
            V axis=new(normal.Y,-normal.X,0);
            var center=middle+normal*(7880+650*rnd.NextDouble());
            V At(double x,double height,double depth=0)=>center+axis*x+normal*depth+z*height;
            void Quad(int color,double x,double h,double w,double rise)=>
                Face(color,At(x,h),At(x+w,h),At(x+w,h+rise),At(x,h+rise));
            void Brace(double x,double h,double a,double b,double width,int c)=>
                Face(c,At(x,h),At(x+width,h),At(a+width,b),At(a,b));
            if(i%4==0||i==11||i==14||i==20)
            {
                const int steel=0x6B4444;
                for(int k=0;k<6;k++)
                {
                    double x=-750+250*k;
                    Quad(0x855047,x,0,232,82+rnd.Next(93));
                    Quad(steel,x+25,142,k%2==0?93:37,140+rnd.Next(287));
                    Quad(0xB86146,x+20,231,96,23);
                }
                Brace(-550,0,-432,615,43,steel);Brace(-280,0,-434,615,38,steel);
                Brace(-800,277,339,421,49,steel);Brace(-433,615,292,420,9,steel);
                Brace(-433,615,-695,303,10,steel);Quad(steel,222,215,7,203);
            }
            double tall=80+210*rnd.NextDouble();
            Face(0xBC724D,At(-1500,-54),At(1490,-54),At(-266,tall));
            Face(0xE39858,At(-1500,-54),At(455,35),At(-266,tall));
            Face(0xEBA561,At(-943,-51),At(1457,-51),At(442,tall*.56));
            End();
        }
        return result.ToArray();
    }
}
