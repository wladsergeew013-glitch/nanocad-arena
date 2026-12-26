namespace CadDustLab;

// Exact-length arrays: nanoCAD consumes the full arrays, so an oversized
// ArrayPool rental would append invalid indices. Never share between buffers.
internal sealed class VectorStorage
{
    private sealed class Slots<T>
    {
        private readonly int capacity;
        internal Slots(int capacity){this.capacity=capacity;}
        private sealed class Group
        {
            internal readonly List<T[]> Arrays=new();
            internal int Used;
        }
        private readonly Dictionary<int,Group> sizes=new();
        private int total;
        private bool exhausted;

        internal void Begin()
        {
            int reused=0;
            foreach(var pair in sizes)
            {
                reused+=pair.Key*pair.Value.Used;
                pair.Value.Used=0;
            }
            // Relearn the distribution after a large change of scene. This
            // is not a cache of all sizes observed for the lifetime of a match.
            if(exhausted&&reused<capacity/2){sizes.Clear();total=0;}
            exhausted=false;
        }

        internal T[] Copy(List<T> source)
        {
            int size=source.Count;
            if(size==0)return Array.Empty<T>();
            if(!sizes.TryGetValue(size,out var group))sizes[size]=group=new();
            if(group.Used==group.Arrays.Count)
            {
                if(total+size>capacity){exhausted=true;return source.ToArray();}
                group.Arrays.Add(new T[size]);
                total+=size;
            }
            var array=group.Arrays[group.Used++];
            source.CopyTo(array);return array;
        }
    }

    // Grow on demand up to 6 MiB of vertices and 3 MiB of indices/colors.
    private readonly Slots<V> points=new(262144);
    private readonly Slots<int> indices=new(786432);
    internal void Begin(){points.Begin();indices.Begin();}
    internal VectorChunk Copy(List<V> vertices,List<int> faces,List<int> colors)
        =>new(points.Copy(vertices),indices.Copy(faces),indices.Copy(colors));
}
