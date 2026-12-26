namespace CadDustLab;

// Already projected flat vectors. Z only defines paint order; no 3D scene is sent to CAD.
public sealed record VectorChunk(V[] Vertices,int[] Faces,int[] Colors);
public sealed record VectorBatch(VectorChunk[] Chunks)
{
    public ScreenLabel[] Labels {get;init;}=Array.Empty<ScreenLabel>();
    public ScreenStroke[] Strokes {get;init;}=Array.Empty<ScreenStroke>();
    // Staging lists are thread-local. Public batches own their arrays permanently.
    // The internal overload writes to a single display buffer's private storage.
    private const int MaxVertices=2880;
    private sealed class Workspace
    {
        public readonly List<V> Vertices=new(MaxVertices);
        public readonly List<int> Faces=new(4*MaxVertices),Colors=new(MaxVertices);
    }
    [ThreadStatic] private static Workspace? workspace;
    public static VectorBatch Build(Frame frame)=>Build(frame,null);
    internal static VectorBatch Build(Frame frame,VectorStorage? storage)
    {
        // Keep every per-frame array below the 85 KB large-object heap threshold.
        var work=workspace??=new();
        var vertices=work.Vertices;var faces=work.Faces;var colors=work.Colors;
        vertices.Clear();faces.Clear();colors.Clear();
        storage?.Begin();
        var chunks=new List<VectorChunk>(4);
        void Flush()
        {
            if(vertices.Count==0)return;
            chunks.Add(storage?.Copy(vertices,faces,colors)??new(vertices.ToArray(),faces.ToArray(),colors.ToArray()));
            vertices.Clear();faces.Clear();colors.Clear();
        }
        int order=0;
        foreach(var polygon in frame.Polygons)
        {
            // Vector faces carry RGB only. A translucent halo must never
            // turn into an opaque plate across the sight in the CAD viewport.
            if(polygon.Opacity!=255)continue;
            if(vertices.Count+polygon.Points.Length>MaxVertices)Flush();
            double z=order++*.001;
            int first=vertices.Count,triangles=colors.Count;
            if(TryPolygon(polygon,z,vertices,faces,colors))continue;
            // Undo all ears, including any triangles emitted before detection.
            vertices.RemoveRange(first,vertices.Count-first);
            colors.RemoveRange(triangles,colors.Count-triangles);
            faces.RemoveRange(4*triangles,faces.Count-4*triangles);
            foreach(var (a,b,c) in EvenOdd(polygon.Points))
            {
                if(vertices.Count+3>MaxVertices)Flush();
                int start=vertices.Count;
                vertices.Add(a with{Z=z});vertices.Add(b with{Z=z});vertices.Add(c with{Z=z});
                Triangle(start,start+1,start+2,polygon.Color,faces,colors);
            }
        }
        Flush();return new(chunks.ToArray()){Labels=frame.Labels.ToArray(),Strokes=frame.Strokes.ToArray()};
    }
    private static bool TryPolygon(ScreenPolygon polygon,double z,List<V> vertices,List<int> faces,List<int> colors)
    {
        var p=polygon.Points;int first=vertices.Count;
        foreach(var v in p)vertices.Add(new(v.X,v.Y,z));
        int count=p.Length;
        double area=0;
        if(count<3)return true;
        for(int i=0;i<count-1;i++)area+=Cross(p[i],p[i+1]);
        area+=Cross(p[^1],p[0]);
        if(count==3)
        {
            if(area<0)Triangle(first+2,first+1,first,polygon.Color,faces,colors);
            else Triangle(first,first+1,first+2,polygon.Color,faces,colors);
            return true;
        }
        // Most equipment panels are convex. A fan handles both quads and beveled
        // octagons without the quadratic point-in-triangle loop.
        {
            double sign=area<0?-1:1;bool convex=true;
            var prev=p[^1]-p[^2];
            var middle=p[^1];
            foreach(var point in p)
            {
                var next=point-middle;
                if(sign*Cross(prev,next)<=1e-9){convex=false;break;}
                prev=next;middle=point;
            }
            if(convex)
            {
                for(int i=1;i<count-1;i++)
                {
                    if(area<0)Triangle(first,first+i+1,first+i,polygon.Color,faces,colors);
                    else Triangle(first,first+i,first+i+1,polygon.Color,faces,colors);
                }
                return true;
            }
        }
        Span<int> indices=count<=96?stackalloc int[count]:new int[count];
        for(int i=0;i<count;i++)indices[i]=area<0?count-1-i:i;
        while(count>3)
        {
            bool found=false;
            for(int i=0;i<count;i++)
            {
                int a=indices[(i+count-1)%count],b=indices[i],c=indices[(i+1)%count];
                double turn=Cross(p[b]-p[a],p[c]-p[b]);
                if(Math.Abs(turn)<1e-9){indices.Slice(i+1,count-i-1).CopyTo(indices.Slice(i));count--;found=true;break;}
                if(turn<0)continue;
                bool contains=false;
                for(int j=0;j<count;j++){int k=indices[j];if(k!=a&&k!=b&&k!=c&&Cross(p[b]-p[a],p[k]-p[a])>=-1e-8&&Cross(p[c]-p[b],p[k]-p[b])>=-1e-8&&Cross(p[a]-p[c],p[k]-p[c])>=-1e-8){contains=true;break;}}
                if(contains)continue;
                Triangle(first+a,first+b,first+c,polygon.Color,faces,colors);
                indices.Slice(i+1,count-i-1).CopyTo(indices.Slice(i));count--;found=true;break;
            }
            if(!found)return false;
        }
        if(Cross(p[indices[1]]-p[indices[0]],p[indices[2]]-p[indices[0]])< -1e-9)return false;
        Triangle(first+indices[0],first+indices[1],first+indices[2],polygon.Color,faces,colors);
        return true;
    }

    // Clipping a concave mark at the screen boundary can produce a folded
    // outline. Split at every vertex and edge crossing. Inside a horizontal
    // band the edge order is fixed, so alternate spans match the EXE fill.
    private static IEnumerable<(V,V,V)> EvenOdd(V[] points)
    {
        var levels=new SortedSet<double>();
        var edges=new List<(V a,V b)>();
        V prev=points[^1];
        foreach(var p in points)
        {
            levels.Add(p.Y);
            if(p.Y!=prev.Y)edges.Add(p.Y<prev.Y?(p,prev):(prev,p));
            prev=p;
        }
        for(int i=0;i<edges.Count;i++)
        for(int j=0;j<i;j++)
        {
            var (a,b)=edges[i];var (c,d)=edges[j];
            double den=Cross(b-a,d-c);
            if(den==0)continue;
            var y=a.Y+(b.Y-a.Y)*Cross(c-a,d-c)/den;
            if(y>Math.Max(a.Y,c.Y)&&y<Math.Min(b.Y,d.Y))levels.Add(y);
        }
        var active=new List<(double lo,double hi)>();
        double bottom=levels.Min;
        foreach(double top in levels)
        {
            if(top-bottom>1e-9)
            {
                active.Clear();
                foreach(var (a,b) in edges)
                {
                    if(a.Y>bottom||b.Y<top)continue;
                    double X(double y)=>a.X+(b.X-a.X)*((y-a.Y)/(b.Y-a.Y));
                    active.Add((X(bottom),X(top)));
                }
                active.Sort((x,y)=>(x.lo+x.hi).CompareTo(y.lo+y.hi));
                for(int k=1;k<active.Count;k+=2)
                {
                    var l=active[k-1];var r=active[k];
                    var a=new V(l.lo,bottom,0);var c=new V(r.hi,top,0);
                    if((r.lo-l.lo)*(top-bottom)>1e-9)yield return(a,new(r.lo,bottom,0),c);
                    if((r.hi-l.hi)*(top-bottom)>1e-9)yield return(a,c,new(l.hi,top,0));
                }
            }
            bottom=top;
        }
    }
    private static void Triangle(int a,int b,int c,int color,List<int> faces,List<int> colors){faces.Add(3);faces.Add(a);faces.Add(b);faces.Add(c);colors.Add(color);}
    private static double Cross(V a,V b)=>a.X*b.Y-a.Y*b.X;
}
