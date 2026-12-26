namespace CadDustLab;

// The map exporter emits the standing/crouch collision hull as an outer box
// followed by a chain of independent obstacles (World.hull). The floor is a
// separate root. Only replace a chain after recognizing every branch exactly.
internal sealed class MovementGrid
{
    internal readonly record struct Box(V Low,V High)
    {
        internal bool Contains(V p)=>p.X>=Low.X&&p.X<High.X&&p.Y>=Low.Y&&p.Y<High.Y&&p.Z>=Low.Z&&p.Z<High.Z;
    }

    private const double Step=128;
    private readonly Box bounds;
    private readonly int width,height;
    private readonly Box[]?[] cells;
    private int X(double x)=>Math.Clamp((int)((x-bounds.Low.X)/Step),0,width-1);
    private int Y(double y)=>Math.Clamp((int)((y-bounds.Low.Y)/Step),0,height-1);

    private MovementGrid(Box area,int w,int h,List<Box> solids)
    {
        bounds=area;width=w;height=h;
        cells=new Box[w*h][];
        var lists=new List<Box>?[cells.Length];
        foreach(var b in solids)
        {
            for(int y=Y(b.Low.Y);y<=Y(b.High.Y);y++)
            for(int x=X(b.Low.X);x<=X(b.High.X);x++)
                (lists[y*w+x]??=new()).Add(b);
        }
        for(int i=0;i<cells.Length;i++)cells[i]=lists[i]?.ToArray();
    }

    internal bool Free(V p)
    {
        if(!bounds.Contains(p))return false;
        var list=cells[Y(p.Y)*width+X(p.X)];
        if(list!=null)foreach(var b in list)if(b.Contains(p))return false;
        return true;
    }

    internal static MovementGrid? Compile(double[][] planes,int[][] nodes,int root)
    {
        bool Level(int index,int axis,out double level)
        {
            var p=planes[index];level=p[3];
            return p[0]==(axis==0?1:0)&&p[1]==(axis==1?1:0)&&p[2]==(axis==2?1:0)&&double.IsFinite(level);
        }
        // Low planes include equality, high planes exclude it. At each pair
        // both "outside" branches must lead to the very same continuation.
        bool Pair(ref int n,int axis,int outside,out double lo,out double hi)
        {
            lo=hi=0;
            if((uint)n>=nodes.Length)return false;
            var lower=nodes[n];
            if(lower[2]!=outside||!Level(lower[0],axis,out lo)||(uint)lower[1]>=nodes.Length)return false;
            var upper=nodes[lower[1]];
            if(upper[1]!=outside||!Level(upper[0],axis,out hi)||lo>=hi)return false;
            n=upper[2];
            return true;
        }
        bool Read(ref int n,int outside,out Box box)
        {
            box=default;
            if(!Pair(ref n,2,outside,out var z0,out var z1)||
               !Pair(ref n,1,outside,out var y0,out var y1)||
               !Pair(ref n,0,outside,out var x0,out var x1))return false;
            box=new(new(x0,y0,z0),new(x1,y1,z1));
            return true;
        }
        int cursor=root;
        if(!Read(ref cursor,-2,out var area))return null;
        var solids=new List<Box>();
        while(cursor>=0)
        {
            if(cursor>=nodes.Length||solids.Count>=nodes.Length/6)return null;
            int next=nodes[cursor][2];
            if(!Read(ref cursor,next,out var b)||cursor!=-2)return null;
            solids.Add(b);cursor=next;
        }
        if(cursor!=-1)return null;
        int w=(int)Math.Ceiling((area.High.X-area.Low.X)/Step);
        int h=(int)Math.Ceiling((area.High.Y-area.Low.Y)/Step);
        if(w<=0||h<=0||(long)w*h>65536)return null;
        return new(area,w,h,solids);
    }
}
