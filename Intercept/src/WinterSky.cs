namespace CadDustLab;

public sealed partial class Scene
{
    private static readonly Lazy<SkylineGroup[]> FrozenCity=new(BuildCity);
    private static readonly Lazy<Distant[]> Overcast=new(BuildClouds);

    private static Distant[] BuildClouds()
    {
        var list=new List<Distant>();
        V z=new(0,0,1);
        var rnd=new Random(681);
        for(int i=0;i<94;i++)
        {
            double yaw=i*2.39996;
            double h=.125+.79*rnd.NextDouble(),width=.09+.46*rnd.NextDouble();
            var center=Bearing(yaw)+z*h;
            var along=Bearing(yaw+Math.PI/2)*width;
            var rise=z*(.008+rnd.NextDouble()*.038);
            int tint=i%4==0?0xF5F7F9:0x55647D;
            byte power=(byte)rnd.Next(11,28);
            list.Add(new(new[]{(center-along)*880,(center-along*.21+rise)*880,
                (center+along)*880,(center+along*.22-rise*.31)*880},tint,center.Unit,power));
        }
        SunGlow(list,.313,.015,0xFFFEF4,0xFFFFF3);
        return list.ToArray();
    }

    private static SkylineGroup[] BuildCity()
    {
        var whole=new List<SkylineGroup>();
        var polygons=new List<Distant>();
        var rng=new Random(4826);
        V z=new(0,0,1),middle=TacticalView.WorldMid;
        void Add(int color,params V[] p)
        {
            for(int i=0;i<p.Length;i++)p[i]*=.5;
            polygons.Add(new(p,color,default));
        }
        void Flush()
        {
            var p=polygons.SelectMany(s=>s.Vertices).ToArray();
            V low=new(p.Min(v=>v.X),p.Min(v=>v.Y),p.Min(v=>v.Z));
            V high=new(p.Max(v=>v.X),p.Max(v=>v.Y),p.Max(v=>v.Z));
            whole.Add(new(new Bounds(low,high),polygons.ToArray()));
            polygons.Clear();
        }
        // The three belts stay outside the playable rectangle. Ground shadows
        // and the return walls remain visible looking down from a fighter.
        for(int layer=0;layer<3;layer++)
        {
            int steps=layer switch{0=>67,1=>48,_=>36};
            double range=layer switch{0=>16700,1=>12000,_=>8990};
            for(int k=0;k<steps;k++)
            {
                double yaw=(k+.13*layer)*Math.Tau/steps;
                var dir=Bearing(yaw);var side=Bearing(yaw+Math.PI/2);
                var center=middle+dir*(range+rng.Next(-395,395));
                V P(double x,double height,double depth=0)=>center+side*x+z*height+dir*depth;
                double sun=Math.Pow(Math.Max(0,dir.Dot(Bearing(SunBearing))),9);
                double cover=(2-layer)*.24+sun*.27;
                int Tint(int c)=>SkyTone(c,0xD5DFE8,cover);
                int paint=Tint(SkyTone(0x7890A4,0x9EAEBD,rng.NextDouble()));
                int shadow=Tint(0x677C90),ice=Tint(0xBECDD8);
                double width=range*Math.PI/steps,total=width*(layer==0?1.12:.45+.5*rng.NextDouble());
                double h=rng.Next(445,1486);
                void Face(double x0,double x1,double bottom,double top,int color)
                {
                    if(x0<x1&&bottom<top)Add(color,P(x0,bottom),P(x1,bottom),P(x1,top),P(x0,top));
                }
                void Line(double x0,double y0,double x1,double y1,double w,int color)
                {
                    var offset=(P(x1,y1)-P(x0,y0)).Cross(dir).Unit*w;
                    Add(color,P(x0,y0)-offset,P(x1,y1)-offset,P(x1,y1)+offset,P(x0,y0)+offset);
                }
                if(layer==0)
                {
                    h+=781;
                    int fog=Tint(0x9EAEBE);
                    Face(-total,total,-74,h,fog);
                    if(k%2==0)Face(-total*.8,0,h-12,h+346,fog);
                    if(k%3==0)Face(-58,61,h-15,h+581,fog);
                    Flush();continue;
                }
                int baseShade=Tint(0xA1B3C3);
                Add(baseShade,P(-total-178,0,-394),P(total-168,0,-487),P(total+256,0,470),P(-total,0,330));
                Add(Tint(0x8FA5B9),P(-total-68,0,-131),P(total-82,0,-180),P(total+73,0,170),P(-total,0,151));
                if(layer==2&&k%9==0)
                {
                    // Lattice transmission pylon and a pair of damaged spans.
                    for(int s=-1;s<=1;s+=2)
                    {
                        Line(s*231,0,s*55,934,17,shadow);
                        Line(s*55,934,0,1120,15,shadow);
                        for(int j=0;j<4;j++)
                            Line(s*(231-j*44),j*232,-s*(183-j*44),j*232+232,9,paint);
                        for(int j=0;j<2;j++)
                        {
                            double y=748+j*231;
                            Line(0,y-58,s*(368-j*87),y+9,13,shadow);
                            Line(0,y+9,s*(368-j*87),y+9,13,shadow);
                        }
                        double last=748;
                        for(int j=1;j<=4;j++)
                        {
                            double t=j*.25,next=748-200*Math.Sin(t*2.2)-t*125;
                            Line(s*(365+247*(j-1)),last,s*(365+247*j),next,7,paint);
                            last=next;
                        }
                    }
                    Flush();continue;
                }
                if(layer==1&&k%5==1)
                {
                    // A derelict heat plant, its flues partly dismantled.
                    int count=rng.Next(1,5);
                    for(int j=0;j<count;j++)
                    {
                        double x=(j-count*.39)*width*.59,height=rng.Next(1045,2259);
                        Add(shadow,P(x-81,0),P(x+81,0),P(x+44,height),P(x-44,height));
                        Face(x-51,x+51,height-55,height,paint);
                        Face(x-48,x+48,height-221,height-144,ice);
                    }
                    h=630;
                }
                if(layer==2&&k%5==3)h*=.44;
                if(layer==1&&k%4==0)h*=1.33;
                double top=h+143+rng.Next(215);
                double broken=total*(rng.NextDouble()*1.14-.45);
                double edge=total*.35;
                // The exposed end of the slab has a fractured outline. The
                // snow-covered roof and two end walls turn with perspective.
                double depth=rng.Next(268,635);
                for(int s=-1;s<=1;s+=2)
                {
                    double x=s*total;
                    Add(shadow,P(x,0),P(x,0,depth),P(x,h,depth),P(x,h));
                }
                Add(ice,P(-total,h,depth),P(total,h,depth),P(total,h),P(-total,h));
                Face(-total,total,0,h,paint);
                Face(-total,-total+edge,0,h,shadow);
                Face(-total,total,h-25,h,ice);
                Face(-total,broken,h,top,paint);
                Add(shadow,P(broken,h),P(broken+edge*.72,h),P(broken+edge*.38,top-125),P(broken,top-105));
                Face(-total,broken,top-22,top,ice);
                if(k%3==2)
                {
                    Face(-total*.65,-total*.57,top-30,top+214,shadow);
                    Face(-total*.5,-total*.45,top-30,top+148,shadow);
                }
                if(layer==2)
                {
                    // Split rows of dark openings with a few surviving snow
                    // shelves. Some facades have lost an entire corner.
                    double x0=-total+edge+31;
                    int windows=Tint(0x62768A);
                    bool shell=k%3==0;
                    for(int floor=0;floor<7;floor++)
                    {
                        double y=h-123-floor*169;
                        if(y<90)break;
                        double reach=total*(.45+rng.NextDouble()*.46);
                        if(k%3==1)reach=total*.82;
                        if(shell)reach=total;
                        Face(x0,reach,y,y+(shell?98:62),windows);
                        if(floor%3==1||shell)Face(x0,reach*.92,y-18,y,ice);
                    }
                    for(int j=0;j<3;j++)
                    {
                        double x=x0+(total*.81-x0)*(j+1)*.25;
                        Face(x,x+(j==0?26:44),78,h-31,paint);
                    }
                    if(shell)
                    {
                        Add(shadow,P(total*.18,h-175),P(total,h*.4),P(total,h-69));
                        Line(total*.17,h-175,total,h*.4,13,ice);
                    }
                    if(k is 1 or 14 or 27 or 33)
                    {
                        double m=top+360,slope=k%2==0?-.3:.06;
                        double Y(double x)=>m-71+slope*x;
                        Line(0,h,0,m,19,shadow);
                        Line(-490,Y(-490),923,Y(923),26,shadow);
                        Line(-456,Y(-456),0,m+111,8,shadow);
                        Line(0,m+111,714,Y(714),8,shadow);
                        Face(-463,-285,Y(-382)-75,Y(-382),shadow);
                        Line(658,Y(658),658,Y(658)-215,6,shadow);
                    }
                }
                // Rubble and blown snow soften the contact with the street.
                double low=rng.Next(86,176);
                Add(baseShade,P(-total-126,0),P(-total*.59,low),P(total*.57,low*.62),P(total+96,0));
                if(layer==2)
                {
                    Add(ice,P(-total-118,0),P(-total*.59,low),P(total*.12,low*.45));
                    Face(total*.69,total*1.1,0,low*1.19,shadow);
                    Face(total*.69,total*1.1,low*1.19,low*1.35,ice);
                }
                Flush();
            }
        }
        FrozenOutskirts(whole);
        return whole.ToArray();
    }
}
