namespace CadDustLab;

// 64 x 36 cells on the common 1600 x 900 plane. The renderer is a painter:
// only a later, opaque, convex surface can hide earlier geometry. Full coverage
// is proved for a cell AND a 3-unit guard band, never sampled at its centre.
internal static class OpaqueTiles
{
    private const int Rows=36,Size=25;
    private const double Pad=Size*.5+3;
    private readonly struct Edge
    {
        private readonly double a,b,c;
        public Edge(V start,V end,double sign)
        {
            double dx=sign*(end.X-start.X),dy=sign*(end.Y-start.Y);
            a=-dy*Size;b=dx*Size;
            c=dx*(-450+Size*.5-start.Y)-dy*(-800+Size*.5-start.X)-Pad*(Math.Abs(dx)+Math.Abs(dy));
        }
        public void Constrain(int y,ref double left,ref double right)
        {
            double cut=-(c+b*y);
            if(a>0)left=Math.Max(left,cut/a);
            else if(a<0)right=Math.Min(right,cut/a);
            else if(cut>=0)left=64;
        }
    }

    private static ulong Mask(int l,int r)=>(ulong.MaxValue<<l)&(ulong.MaxValue>>(63-r));

    internal static void Cover(V[] points,int top,int bottom,Span<ulong> map)
    {
        Span<Edge> edges=stackalloc Edge[points.Length];
        int n=points.Length;
        var a=points[^2];var b=points[^1];double sign=1;
        for(int i=0;i<n;i++)
        {
            var c=points[i];double turn=(b.X-a.X)*(c.Y-b.Y)-(b.Y-a.Y)*(c.X-b.X);
            if(i==0)sign=turn>0?1:-1;
            if(sign*turn<=1e-8)return;
            edges[i]=new(b,c,sign);a=b;b=c;
        }
        for(int y=top;y<=bottom;y++)
        {
            double l=-1,r=64;
            for(int i=0;i<n;i++)edges[i].Constrain(y,ref l,ref r);
            if(l>=r)continue;
            int x0=(int)Math.Floor(l)+1,x1=(int)Math.Ceiling(r)-1;
            if(x0<=x1)map[y]|=Mask(x0,x1);
        }
    }
    public static Frame Cull(Frame original,List<ScreenPolygon>? visible=null)
    {
        var list=original.Polygons;
        if(list.Count<160)return original;
        Span<ulong> cells=stackalloc ulong[Rows];cells.Clear();
        var hidden=System.Buffers.ArrayPool<byte>.Shared.Rent(list.Count);
        try
        {
            int removed=0;
            for(int i=list.Count-1;i>=0;i--)
            {
                hidden[i]=0;var p=list[i].Points;
                if(p.Length<3)continue;
                double x0=p[0].X,x1=x0,y0=p[0].Y,y1=y0;
                for(int j=1;j<p.Length;j++)
                {
                    x0=Math.Min(x0,p[j].X);x1=Math.Max(x1,p[j].X);
                    y0=Math.Min(y0,p[j].Y);y1=Math.Max(y1,p[j].Y);
                }
                if(x0< -800||x1>800||y0< -450||y1>450)continue;
                int t=Math.Min(35,(int)((y0+450)/Size)),b=Math.Min(35,(int)((y1+450)/Size));
                int l=Math.Min(63,(int)((x0+800)/Size)),r=Math.Min(63,(int)((x1+800)/Size));
                ulong mask=Mask(l,r);
                int y=t;
                while(y<=b&&(cells[y]&mask)==mask)y++;
                if(y>b){hidden[i]=1;removed++;continue;}
                if(list[i].Opacity==255&&list[i].FireLayer>=0&&p.Length<=4&&x1-x0>2*Pad&&y1-y0>2*Pad)Cover(p,t,b,cells);
            }
            if(removed==0)return original;
            var kept=visible??new List<ScreenPolygon>(list.Count-removed);
            for(int i=0;i<list.Count;i++)if(hidden[i]==0)kept.Add(list[i]);
            return original with{Polygons=kept};
        }
        finally{System.Buffers.ArrayPool<byte>.Shared.Return(hidden);}
    }
}
