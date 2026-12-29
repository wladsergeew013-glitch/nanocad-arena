namespace CadDustLab;

public sealed partial class Scene
{
    private static readonly Lazy<Distant[]> Evening=new(PortSunset);
    private static readonly Lazy<SkylineGroup[]> Harbour=new(PortRoadstead);

    private static int CoastTone(double elevation)
    {
        if(elevation<0)return SkyTone(0x9FBCC1,0x356374,Math.Sqrt(-elevation)*1.3);
        if(elevation<.32)return SkyTone(0xF5D6AF,0xA5C3CE,elevation/.32);
        return SkyTone(0xA5C3CE,0x507D9D,(elevation-.32)/.68);
    }

    private static Distant[] PortSunset()
    {
        var sky=new List<Distant>();
        var random=new Random(1707);
        V z=new(0,0,1);
        // Wind-driven streaks and a warm lower edge to each cloud shelf.
        for(int i=0;i<42;i++)
        {
            double yaw=i*2.39996,h=.14+.74*random.NextDouble();
            var center=Bearing(yaw)+z*h;
            var span=Bearing(yaw+Math.PI/2)*(.09+random.NextDouble()*.36);
            var rise=z*(.007+.045*random.NextDouble());
            var a=(center-span)*880;var b=(center-span*.11+rise)*880;
            var c=(center+span)*880;var d=(center-span*.31-rise*.23)*880;
            sky.Add(new(new[]{a,b,c,d},0xF6E5CB,center.Unit,79));
            sky.Add(new(new[]{d,c,b},0xF6D0AD,center.Unit,48));
        }
        SunGlow(sky,.274,.038,0xFFEDB6,0xFFFAE0);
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
        // Keep the bottom of the peaks on the waterline. From an aircraft the
        // sea used to be filled down to the nadir with the vertical mountain faces.
        for(int layer=0;layer<2;layer++)
        {
            (V Foot,V Peak) Ridge(int i)
            {
                double yaw=(i%120)*Math.Tau/120,a=yaw+2.7*layer;
                double length=layer==0?21800:16100;
                double h=(layer==0?.106:.031)+.033*Math.Sin(8*a)+.027*Math.Cos(17*a)+.019*Math.Sin(31*a);
                var p=middle+Bearing(yaw)*length;
                return (p,p+z*(length*Math.Max(0,h)));
            }
            var p=Ridge(0);
            for(int i=1;i<=120;i++)
            {
                var q=Ridge(i);
                bool lit=q.Peak.Z>p.Peak.Z;
                int color=layer==0?(lit?0xB9BDBD:0xA7B3BC):(lit?0x819CA7:0x728EA1);
                Face(color,p.Foot,q.Foot,q.Peak,p.Peak);
                if(p.Peak.Z>145&&q.Peak.Z>145)
                {
                    var ridge=(p.Peak+q.Peak)*.5;
                    var shoulder=(p.Foot+q.Foot)*.5+z*(Math.Min(p.Peak.Z,q.Peak.Z)*.18);
                    Face(SkyTone(color,lit?0xE2D9CB:0x537586,.22),lit?p.Peak:q.Peak,ridge,shoulder);
                }
                p=q;
                if(i%6==0)End();
            }
        }
        // A chain of low breakwaters, gantry cranes and freighters frames
        // the fairway. Every point lies beyond the playable dock.
        for(int i=0;i<14;i++)
        {
            var normal=Bearing((i+.25)*Math.Tau/14);
            V axis=new(normal.Y,-normal.X,0);
            var center=middle+normal*(8500+2350*rnd.NextDouble());
            V At(double x,double height,double depth=0)=>center+axis*x+normal*depth+z*height;
            void Quad(int color,double x,double h,double w,double rise)=>
                Face(color,At(x,h),At(x+w,h),At(x+w,h+rise),At(x,h+rise));
            void Brace(double x,double h,double x1,double h1,double w,int color=0x5E7885)=>
                Face(color,At(x-w,h),At(x+w,h),At(x1+w,h1),At(x1-w,h1));
            if(i%3==0)
            {
                Face(0x6C8996,At(-1500,-10,400),At(1250,-10,400),At(1450,0,-200),At(-1350,0,-200));
                for(int j=0;j<8;j++)
                {
                    int x=j*291-1140,h=rnd.Next(100,316);
                    Quad(j%2==0?0x738A92:0x80939A,x,15,300,h);
                    Quad(0xAEB9B6,x,h+15,302,18);
                    if(j%3==0)Quad(0x6F8490,x+116,h,48,178);
                }
                Quad(0x546F7D,-1310,0,2640,56);
                for(int k=-1;k<=1;k+=2)
                {
                    int x=694*k,h=k>0?700:573;
                    Brace(x-217,52,x-104,h,26);Brace(x+157,52,x+46,h,26);
                    Quad(0x7C8580,x-429,h,1260,62);
                    Quad(0x5D7681,x-175,h,170,237);
                    Brace(x-80,h+256,x+793,h+49,10);
                    Brace(x-80,h+256,x-411,h+49,12);
                    Quad(0xAC9988,x-113,h+232,81,30);
                    Quad(0x5D7582,x+570,h-221,14,230);
                    Quad(0x6E7F82,x+541,h-242,74,45);
                }
            }
            else
            {
                Face(0x466878,At(-920,-6,-91),At(1043,-6,-84),At(1291,-6,-175),At(-730,-6,-251));
                Face(0x8B999C,At(-883,124),At(978,124),At(726,124,224),At(-840,124,224));
                for(int k=0;k<8;k++)
                {
                    int h=k%3==0?84:132;
                    Quad(k%2==0?0x7C8385:0x788F98,-458+k*151,117,147,h);
                    Quad(0xA3ADAA,-458+k*151,117+h,147,10);
                }
                Quad(0xB9C1BF,-738,125,236,215);
                Quad(0x5D7580,-750,271,260,32);
                Quad(0x536D7B,-679,330,20,115);
                Quad(0x627880,759,124,16,128);
                Face(0x4F6A78,At(-823,0),At(851,0),At(980,135),At(-887,135));
                Face(0x916F64,At(-823,0),At(851,0),At(872,24),At(-835,24));
            }
            End();
        }
        // Low-profile swells stay fixed to the sea when the pilot turns.
        foreach(int side in new[]{-1,1})
        for(int row=0;row<12;row++)
        for(int j=0;j<2;j++)
        {
            for(int k=0;k<14;k++)
            {
                double x=(row+rnd.NextDouble()-6)*1270,y=side*(250+rnd.NextDouble()*3100);
                V p=middle+(j==0?new V(x,side*3840+y,0):new V(side*6048+y,x*.51,0));
                var width=new V(64+rnd.NextDouble()*285,18,0);var depth=new V(13,11+rnd.NextDouble()*16,0);
                Face(k%4==0?0xA3BCC1:k%2==0?0x658FA0:0x598294,p-width,p+depth,p+width,p-depth);
            }
            End();
        }
        return result.ToArray();
    }
}
