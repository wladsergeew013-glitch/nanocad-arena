using System.Buffers;
namespace CadDustLab;
internal static partial class WorldArt
{
    // A long track or a gun barrel can cover a nearer hub if a painter
    // uses only polygon centres. Resolve conflicting draws before the scene
    // splits the vehicle into BSP leaves. No z-buffer or CAD-specific calls.
    private struct Plate
    {
        public double Left,Right,Low,High,Near,Far;
        public V Normal;
        public double Offset;
        public int Next;
        public bool Visited;
        public Patch Face;
        private static bool Disjoint(V[] a,V[] b,V eye)
        {
            // Each edge and the eye define a separating plane. This avoids
            // false dependencies between disjoint angled plates with overlapping boxes.
            V prev=a[^1]-eye;
            foreach(var p in a)
            {
                V next=p-eye;
                V plane=prev.Cross(next);
                // Face winding points at the eye (negative signed volume).
                bool separated=true;
                foreach(var q in b)if(plane.Dot(q-eye)<-1e-6){separated=false;break;}
                if(separated)return true;
                prev=next;
            }
            return false;
        }
        public readonly bool Behind(in Plate front,V eye)
        {
            if(Left>=front.Right||Right<=front.Left||Low>=front.High||High<=front.Low||Far<=front.Near)return false;
            if(Near>front.Far)return !Disjoint(Face.Points,front.Face.Points,eye)&&!Disjoint(front.Face.Points,Face.Points,eye);
            if(front.Normal.Dot(Face.Center)>=front.Offset-.0001)return false;
            // Do not reorder intersecting pieces or introduce dependencies
            // between sheets that point away from one another.
            if(Normal.Dot(front.Face.Center)<Offset-.0001)return false;
            foreach(var q in Face.Points)if(front.Normal.Dot(q)>front.Offset+.0001)return false;
            return !Disjoint(Face.Points,front.Face.Points,eye)&&!Disjoint(front.Face.Points,Face.Points,eye);
        }
    }
    private static void ResolvePlates(List<Patch> surfaces,V eye,V center)
    {
        V ahead=(center-eye).Unit;
        V right=ahead.Cross(Math.Abs(ahead.Z)>.94?new V(1,0,0):Z).Unit;
        V up=right.Cross(ahead);
        int n=surfaces.Count;
        // A cruiser has four turbines and a vector fallback for every
        // pocket of gas. Keep plate ordering active throughout its exhaust cycle.
        if(n<2||n>2048)return;
        var pool=ArrayPool<Plate>.Shared;
        Plate[] data=pool.Rent(n);
        try
        {
            for(int i=0;i<n;i++)
            {
                ref var a=ref data[i];
                a.Next=0;a.Visited=false;
                a.Face=surfaces[i];
                a.Near=a.Left=a.Low=double.MaxValue;
                a.Far=a.Right=a.High=double.MinValue;
                var pts=a.Face.Points;
                foreach(var pt in pts)
                {
                    var q=pt-eye;
                    double z=ahead.Dot(q);
                    if(z<.01)return;
                    double x=right.Dot(q)/z,y=up.Dot(q)/z;
                    a.Left=Math.Min(a.Left,x);a.Right=Math.Max(a.Right,x);
                    a.Low=Math.Min(a.Low,y);a.High=Math.Max(a.High,y);
                    a.Near=Math.Min(a.Near,z);a.Far=Math.Max(a.Far,z);
                }
                var normal=(pts[1]-pts[0]).Cross(pts[2]-pts[0]).Unit;
                a.Normal=normal.Dot(eye-pts[0])<0?normal*(-1):normal;
                a.Offset=a.Normal.Dot(pts[0]);
            }
            // A suffix depth bound skips the rest of the already sorted
            // list when no remaining face can be behind this one.
            Span<double> limit=stackalloc double[n];
            double max=0;
            for(int j=n-1;j>=0;j--)limit[j]=max=Math.Max(max,data[j].Far);
            // Iterative postorder keeps cycles bounded for touching armour.
            Span<int> stack=stackalloc int[n];
            int count=0;
            for(int i=0;i<n;i++)
            {
                if(data[i].Visited)continue;
                int top=0;stack[top]=i;data[i].Visited=true;
                while(top>=0)
                {
                    ref var front=ref data[stack[top]];
                    int k=front.Next;
                    while(k<n&&limit[k]>front.Near&&(data[k].Visited||!data[k].Behind(front,eye)))k++;
                    if(k==n||limit[k]<=front.Near){surfaces[count++]=front.Face;top--;continue;}
                    front.Next=k+1;data[k].Visited=true;stack[++top]=k;
                }
            }
        }
        finally
        {
            Array.Clear(data,0,n);
            pool.Return(data);
        }
    }
}
