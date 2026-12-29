namespace CadDustLab;

public sealed partial class Scene
{
    // Static geometry is immutable. A dynamic insertion marks its ancestors
    // so a body's silhouette can never be culled by the bounds of the floor.
    private readonly Face?[] indexedFaces;
    private readonly bool[] occupiedNodes;
    private readonly Bounds[] nodeBounds;
    internal readonly struct Bounds
    {
        public readonly V Center;
        public readonly double Radius;
        public Bounds(V low,V high)
        {
            Center=(low+high)*.5;
            Radius=(high-low).Length*.5+.01;
        }
    }
    private (V low,V high) BoundNode(int n)
    {
        V low=new(double.MaxValue,double.MaxValue,double.MaxValue),high=low*(-1);
        void Include(V p)
        {
            low=new(Math.Min(low.X,p.X),Math.Min(low.Y,p.Y),Math.Min(low.Z,p.Z));
            high=new(Math.Max(high.X,p.X),Math.Max(high.Y,p.Y),Math.Max(high.Z,p.Z));
        }
        if(n<0)
        {
            if(staticLeaves.TryGetValue(n,out var list))
                foreach(var patch in list)foreach(var p in patch.Points)Include(p);
            return(low,high);
        }
        var node=nodes[n];
        for(int s=1;s<=2;s++)
        {
            var box=BoundNode(node[s]);
            if(box.low.X>box.high.X)continue;
            Include(box.low);Include(box.high);
        }
        for(int id=node[3];id<node[3]+node[4]&&id<indexedFaces.Length;id++)
            if(indexedFaces[id] is {} f)foreach(var p in f.Points)Include(p);
        if(low.X<=high.X)nodeBounds[n]=new(low,high);
        return (low,high);
    }

    // Beyond the longest 3D diagonal of either conquest map. Visibility is
    // determined by the current view volume, opaque cover and projected size.
    internal const double ClipDepth=16384,Horizon=ClipDepth;
    internal static int Mist(int color,double distance,bool snow,bool moving=false)
    {
        const double clear=1160;
        if(distance<=clear)return color;
        // Preserve the silhouette of moving objects. In the snow, a white
        // overlay used to wash out the whole skyline before a vehicle arrived.
        double t=Math.Min(1,(distance-clear)/(distance+4100));
        int mix=(int)(t*(moving?66:snow?153:163)),sky=snow?0x94B2CA:0xECB986;
        int Channel(int shift)=>((((color>>shift)&255)*(256-mix)+((sky>>shift)&255)*mix)>>8)<<shift;
        return Channel(16)|Channel(8)|Channel(0);
    }

    internal readonly struct RenderCone
    {
        private readonly V eye,right,up,forward;
        private readonly double x,y,rx,ry;
        public RenderCone(V eye,V right,V up,V forward,double focal)
        {
            this.eye=eye;this.right=right;this.up=up;this.forward=forward;
            x=800/focal;y=450/focal;rx=Math.Sqrt(1+x*x);ry=Math.Sqrt(1+y*y);
        }
        public bool Outside(in Bounds b)=>b.Radius==0||Outside(b.Center,b.Radius);
        public bool Outside(V center,double radius)
        {
            var d=center-eye;double z=d.Dot(forward);
            return z+radius<4||z-radius>ClipDepth||Math.Abs(d.Dot(right))>z*x+radius*rx||
                Math.Abs(d.Dot(up))>z*y+radius*ry;
        }
    }

    // One scratch set per scene renderer. Sort only the layer keys, keeping
    // the original order of the fill and details that share a face id.
    private readonly LayerOrder layers=new();
    private sealed class LayerOrder
    {
        private sealed class Bucket
        {
            internal readonly List<Patch> Parts=new();
            internal int Index;
            internal double Depth;
        }
        private readonly Dictionary<int,Bucket> byFace=new();
        private Bucket[] slots=new Bucket[8];
        public int Count{get;private set;}
        public List<Patch> this[int i]=>slots[i].Parts;
        public void Reset()
        {
            for(int i=0;i<Count;i++)slots[i].Parts.Clear();
            Count=0;byFace.Clear();
        }
        public void Add(List<Patch> group,V eye,V forward)
        {
            Bucket? current=null;
            int last=0;
            foreach(var p in group)
            {
                if(p.Normal is {} normal&&normal.Dot(eye-p.Points[0])<.01)continue;
                if(current==null||p.FaceId!=last)
                {
                    last=p.FaceId;
                    if(!byFace.TryGetValue(last,out current))
                    {
                        if(Count==slots.Length)Array.Resize(ref slots,2*Count);
                        current=slots[Count]??=new();
                        current.Index=Count++;current.Depth=0;byFace.Add(last,current);
                    }
                }
                current.Parts.Add(p);
                current.Depth+=(p.Center-eye).Dot(forward);
            }
        }
        private static readonly IComparer<Bucket> FarFirst=Comparer<Bucket>.Create((a,b)=>
        {
            int order=b.Depth.CompareTo(a.Depth);
            return order!=0?order:a.Index.CompareTo(b.Index);
        });
        public void Sort()
        {
            if(Count<=1)return;
            for(int i=0;i<Count;i++)slots[i].Depth/=slots[i].Parts.Count;
            Array.Sort(slots,0,Count,FarFirst);
        }
    }
}
