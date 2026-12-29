namespace CadDustLab;

public sealed partial class Scene
{
    private readonly record struct Distant(V[] Vertices,int Color,V Axis,byte Glow=0);
    private readonly record struct SkylineGroup(Bounds Bounds,Distant[] Shapes);
    private const double SunBearing=.84;
    private static V Bearing(double a)=>new(Math.Sin(a),Math.Cos(a),0);
    private static int SkyTone(int a,int b,double t)
    {
        int f=(int)(Math.Clamp(t,0,1)*256);
        int Ch(int shift)=>(((((a>>shift)&255)*(256-f)+((b>>shift)&255)*f)>>8)<<shift);
        return Ch(16)|Ch(8)|Ch(0);
    }

    // The projected vertical extent of a sector controls its colour error.
    // Split the outer rings more finely and let the next band overlap their
    // inner edge. Both vector hosts can use opaque geometry throughout.
    private static void SunGlow(List<Distant> sky,double elevation,double radius,int halo,int disc)
    {
        const int steps=16;
        var sun=(Bearing(SunBearing)+new V(0,0,elevation)).Unit;
        var horizontal=Bearing(SunBearing+Math.PI/2);
        var vertical=horizontal.Cross(sun);
        V Disc(int sector,int n,double r)
        {
            double a=sector*Math.Tau/n;
            return (sun+(horizontal*Math.Cos(a)+vertical*Math.Sin(a))*r)*880;
        }
        static double Falloff(double f)=>Math.Pow(1-f/steps,1.28);
        double Radius(int i)=>radius-Math.Log(Math.Max(.022,Falloff(i)))/21;
        for(int i=steps;i>0;i--)
        {
            double r0=Radius(i-1)*.956,r1=Radius(i);
            int count=Math.Clamp((int)Math.Ceiling(r1*205),12,42);
            byte power=(byte)Math.Round(236*Falloff(i-.5));
            for(int j=0;j<count;j++)
            {
                V a=Disc(j,count,r0),b=Disc(j+1,count,r0),c=Disc(j+1,count,r1),d=Disc(j,count,r1);
                sky.Add(new(new[]{a,b,c,d},halo,sun,power));
            }
        }
        sky.Add(new(Enumerable.Range(0,18).Select(i=>Disc(i,18,radius+.0001)).ToArray(),disc,sun));
    }

    private static void DrawHorizon(List<ScreenPolygon> output,V eye,V right,V up,V forward,double focal,
        DisplayProjection? display,bool winter)
    {
        // Sample elevation even while climbing or diving. The world below
        // the horizon continues as a snow field or as the surface of the bay.
        Span<int> sky=stackalloc int[90];
        for(int i=0;i<sky.Length;i++)
        {
            double step=900d/sky.Length;
            double lo=step*i-450,hi=lo+step,s=(lo+step*.5)/focal;
            double height=(forward.Z+s*up.Z)/Math.Sqrt(1+s*s);
            int c=winter?(height<0?SkyTone(0xDCE2E9,0xBAC9D8,-height*2.9):
                SkyTone(0xDCE2E9,0x697D96,height*1.23)):CoastTone(height);
            sky[i]=c;
            var points=display?.Rent(4)??new V[4];
            points[0]=new(-800,lo,0);points[1]=new(800,lo,0);
            points[2]=new(800,hi,0);points[3]=new(-800,hi,0);
            output.Add(new(points,c));
        }
        // The solar disc and clouds keep their bearings as the eye moves.
        foreach(ref readonly var p in (winter?Overcast:Evening).Value.AsSpan())
        {
            if(p.Axis.Dot(forward)<-.34)continue;
            var poly=ProjectPoints(p.Vertices,default,right,up,forward,focal,display);
            if(poly.Length<3)continue;
            int color=p.Color;
            if(p.Glow!=0)
            {
                // Vector hosts require opaque facets. Sample the same band
                // behind this projected portion of the halo, even at wide
                // angles where world elevation and screen height diverge.
                double y=0;
                foreach(var q in poly)y+=q.Y;
                double row=Math.Clamp((y/poly.Length+450)*(sky.Length/900d)-.5,0,sky.Length-1);
                int band=(int)row;
                int behind=SkyTone(sky[band],sky[Math.Min(band+1,sky.Length-1)],row-band);
                color=SkyTone(behind,color,p.Glow/255d);
            }
            output.Add(new(poly,color));
        }
        // Static landmarks belong in world space. Uniform half-scale keeps
        // the full skyline inside the clip depth without lowering the game's
        // depth precision or letting players travel outside the arena.
        var observer=eye*.5;
        var cone=new RenderCone(observer,right,up,forward,focal);
        foreach(ref readonly var group in (winter?FrozenCity:Harbour).Value.AsSpan())
        {
            if(cone.Outside(group.Bounds))continue;
            foreach(ref readonly var p in group.Shapes.AsSpan())
            {
                var poly=ProjectPoints(p.Vertices,observer,right,up,forward,focal,display);
                if(poly.Length>=3)output.Add(new(poly,p.Color));
            }
        }
    }
}
