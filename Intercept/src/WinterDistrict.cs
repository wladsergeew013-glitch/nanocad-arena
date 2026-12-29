namespace CadDustLab;

public sealed partial class Scene
{
    // Between the rectangular map and the distant skyline, continue the
    // canal, service streets and frozen industrial yards. The backdrop
    // starts outside the movement hull on all four sides.
    private static void FrozenOutskirts(List<SkylineGroup> city)
    {
        Border(new(TacticalView.West,0,0),new(-1,0,0),TacticalView.South,TacticalView.North,7);
        Border(new(TacticalView.East,0,0),new(1,0,0),TacticalView.South,TacticalView.North,9);
        Border(new(0,TacticalView.North,0),new(0,1,0),TacticalView.West-998,TacticalView.East+998,11);
        Border(new(0,TacticalView.South,0),new(0,-1,0),TacticalView.West-998,TacticalView.East+998,13);

        void Border(V origin,V outwards,double start,double end,int seed)
        {
            V z=new(0,0,1);
            bool river=outwards.Y!=0;
            V side=river?new(1,0,0):new(0,1,0);
            V P(double x,double y,double h=0)=>origin+side*x+outwards*y+z*h;
            var rng=new Random(416+seed);
            var shapes=new List<Distant>();
            void Add(int color,params V[] p)
            {
                for(int i=0;i<p.Length;i++)p[i]*=.5;
                shapes.Add(new(p,color,default));
            }
            void Stroke(V a,V b,double width,int color)
            {
                var off=(b-a).Cross(outwards).Unit*width;
                Add(color,a-off,b-off,b+off,a+off);
            }
            void Flush()
            {
                var points=shapes.SelectMany(q=>q.Vertices).ToArray();
                var low=new V(points.Min(q=>q.X),points.Min(q=>q.Y),points.Min(q=>q.Z));
                var high=new V(points.Max(q=>q.X),points.Max(q=>q.Y),points.Max(q=>q.Z));
                city.Add(new(new(low,high),shapes.ToArray()));
                shapes.Clear();
            }
            const int ash=0x8B9FB2,soot=0x72889F,fog=0xABBDD0,snow=0xD4DFE9;
            int blocks=(int)Math.Round((end-start)/1190);
            double size=(end-start)/blocks;
            for(int i=0;i<blocks;i++)
            {
                double x=start+i*size,b=x+size;
                bool estuary=river&&x<=1050&&b>=670;
                Add(0xBECDDC,P(x,0),P(b,0),P(b,1850),P(x,1850));
                Add(0xB6C7D8,P(x,0),P(x+.68*size,38),P(b,87),P(x+.45*size,341));
                Add(0xA7BBCD,P(x,618),P(b,618),P(b,833),P(x,833));
                Add(0xCBD9E3,P(x,647),P(b,647),P(b,705),P(x,705));
                if(estuary){Flush();continue;}
                // Vary roof height, colour and footprint independently.
                double a=x+rng.Next(15,236),w=size*rng.Next(38,87)*.01;
                double h=rng.Next(122,492),d=rng.Next(892,1976),t=rng.Next(229,798);
                int paint=SkyTone(ash,0xB9C9D7,rng.NextDouble()*.52);
                Add(fog,P(a-179,d-229),P(a+w-213,d-361),P(a+w+21,d+t),P(a,d+t));
                if(i%4!=3)
                {
                    foreach(double edge in new[]{a,a+w})
                        Add(soot,P(edge,d),P(edge,d+t),P(edge,d+t,h),P(edge,d,h));
                    Add(snow,P(a,d,h),P(a+w,d,h),P(a+w,d+t,h),P(a,d+t,h));
                    Add(paint,P(a,d),P(a+w,d),P(a+w,d,h),P(a,d,h));
                    Add(soot,P(a+42,d,42),P(a+w*.63,d,42),P(a+w*.63,d,h*.75),P(a+42,d,h*.75));
                    Stroke(P(a+w*.37,d,37),P(a+w*.37,d,h*.81),19,paint);
                    if((i+seed)%3==0)
                    {
                        double u=a+w*.67;
                        Add(soot,P(u-44,d+t*.48,h),P(u+44,d+t*.48,h),P(u+31,d+t*.48,h+342),P(u-31,d+t*.48,h+342));
                    }
                }
                // Stumps on the windward edge of the service road, some
                // carried away by the blast and others bare to the cambium.
                double m=x+size*.67;
                Add(fog,P(x,105),P(m,470),P(b,162),P(x+size*.58,79));
                Add(0xCEDBE6,P(x,105),P(m,470),P(m,391,65));
                Add(0xABBED1,P(m,391,65),P(m,470),P(b,162));
                for(int tree=0;tree<2;tree++)
                {
                    double u=x+rng.Next(42,1058),y=rng.Next(171,580),rise=rng.Next(97,241);
                    double lean=rng.Next(-53,46);
                    V Branch(double dx,double dy)=>P(u+dx+lean*dy,y,dy*rise);
                    Stroke(Branch(0,0),Branch(0,.64),8,soot);
                    Stroke(Branch(0,.64),Branch(15,.98),4,soot);
                    Stroke(Branch(0,.45),Branch(-44,.73),4,soot);
                    Stroke(Branch(-44,.73),Branch(-39,.91),3,soot);
                    Stroke(Branch(0,.56),Branch(52,.75),3,soot);
                    Stroke(Branch(52,.75),Branch(69,.95),2,soot);
                }
                Flush();
            }
            if(river)
            {
                Add(0x8CA4BD,P(699,0),P(1028,0),P(1196,2970),P(937,2970));
                Add(0x7F99B2,P(740,0),P(965,0),P(1121,2798),P(986,2798));
                Add(0xB1C5D6,P(750,0),P(847,1052),P(812,1307));
                Flush();
            }
        }
    }
}
