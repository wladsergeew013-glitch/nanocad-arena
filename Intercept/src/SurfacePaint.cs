namespace CadDustLab;

// Each BSP face owns its paint. Clip in its tangent frame once on load,
// so a seam never paints over a door, a firing slit or another surface.
internal abstract class SurfacePaint
{
    protected readonly V origin,u,v,n;
    protected readonly string mat;
    protected readonly int paint;
    protected readonly List<Freight.Layer> art=new();
    protected readonly Random random;
    protected readonly double l,r,b,t,width,height;
    protected SurfacePaint(V[] points,V normal,string skin,int id,int color)
    {
        mat=skin;n=normal;
        paint=color;
        random=new Random(id*719);
        u=Math.Abs(n.Z)>.5?new V(1,0,0):new V(0,0,1).Cross(n).Unit;
        v=n.Cross(u);
        origin=n*n.Dot(points[0]);
        l=points.Min(p=>p.Dot(u));r=points.Max(p=>p.Dot(u));
        b=points.Min(p=>p.Dot(v));t=points.Max(p=>p.Dot(v));
        width=r-l;height=t-b;
    }
    protected Freight.Layer[] FinishPaint(bool permanentGround=false)
    {
        // The projected area controls when a chip first matters. It is
        // calculated once, leaving a single range test for most layers.
        int used=0;
        for(int i=0;i<art.Count;i++)
        {
            var layer=art[i];var p=layer.Points;
            double area=0;
            for(int j=2;j<p.Length;j++)
                area+=Math.Abs((p[j-1]-p[0]).Cross(p[j]-p[0]).Dot(n))*.5;
            if(area<.52)continue;
            double cutoff=720*Math.Sqrt(area/(mat=="dock"?13:24));
            art[used++]=permanentGround&&layer.Range>=Scene.ClipDepth?layer:
                layer with{Range=Math.Min(layer.Range,cutoff)};
        }
        if(used<art.Count)art.RemoveRange(used,art.Count-used);
        return art.ToArray();
    }
    protected double Pick(double lo,double hi)=>lo+(hi-lo)*random.NextDouble();
    protected V P(double x,double y)=>origin+u*x+v*y;
    protected void Rect(double x,double y,double w,double h,int c,double range=1180)
    {
        double a=Math.Max(x,l),d=Math.Min(x+w,r),lo=Math.Max(b,y),hi=Math.Min(y+h,t);
        if(a+.05>=d||lo+.05>=hi)return;
        art.Add(new(new[]{P(a,lo),P(d,lo),P(d,hi),P(a,hi)},c,range));
    }
    protected void Tri(double x,double y,double x2,double y2,double x3,double y3,int c,double range=940)=>
        Shape(stackalloc V[]{new(x,y,0),new(x2,y2,0),new(x3,y3,0)},c,range);
    protected void Quad(double x,double y,double x2,double y2,double x3,double y3,double x4,double y4,int c,double range=1180)=>
        Shape(stackalloc V[]{new(x,y,0),new(x2,y2,0),new(x3,y3,0),new(x4,y4,0)},c,range);
    protected void Shape(ReadOnlySpan<V> input,int c,double range)
    {
        Span<V> a=stackalloc V[12],d=stackalloc V[12];
        int count=input.Length;input.CopyTo(a);
        for(int j=0;j<4;j++)
        {
            double bound=j==0?l:j==1?r:j==2?b:t;
            double sign=(j&1)==0?1:-1;
            int used=0;var prior=a[count-1];
            double last=sign*((j<2?prior.X:prior.Y)-bound);
            for(int k=0;k<count;k++)
            {
                var p=a[k];
                double delta=sign*((j<2?p.X:p.Y)-bound);
                if(last*delta<0)d[used++]=prior+(p-prior)*(last/(last-delta));
                if(delta>=0)d[used++]=p;
                prior=p;last=delta;
            }
            if(used<3)return;
            count=used;var swap=a;a=d;d=swap;
        }
        var verts=new V[count];
        for(int j=0;j<count;j++)verts[j]=P(a[j].X,a[j].Y);
        art.Add(new(verts,c,range));
    }
    protected void Stripe(double x,double y,double endX,double endY,double w,int c,double range=970)
    {
        var transverse=new V(y-endY,endX-x,0).Unit*(w*.5);
        double dx=transverse.X,dy=transverse.Y;
        Quad(x-dx,y-dy,endX-dx,endY-dy,endX+dx,endY+dy,x+dx,y+dy,c,range);
    }
    protected void Chips(double x,double y,double w,double h,int c,double range=930)
    {
        double a=Pick(.08,.46)*w,z=Pick(.08,.41)*h;
        Quad(x,y+z,x+w-a,y,x+w,y+h-z,x+a,y+h,c,range);
    }
    protected void Crack(double x,double y,double dx,double dy,double w,int c,double range=1170)
    {
        double xx=x+.4*dx-.11*dy,yy=y+.4*dy+.11*dx;
        double xxx=x+.64*dx+.08*dy,yyy=y+.64*dy-.08*dx;
        Stripe(x,y,xx,yy,w,c,range);
        Stripe(xx,yy,xxx,yyy,w*.81,c,range);
        Stripe(xxx,yyy,x+dx,y+dy,w*.63,c,range);
        Tri(xx,yy,xx-w,yy+.73*w,xx-.41*dy,yy+.29*dx,c,range*.83);
    }
}
