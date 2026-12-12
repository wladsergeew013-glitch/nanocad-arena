namespace CadDustLab;

// Worker-owned storage. None of these arrays may escape into a published Frame.
public sealed class GeometryScratch
{
    private sealed class Bucket { internal readonly List<V[]> Arrays=new(); internal int Used; }
    private readonly Dictionary<int,Bucket> buckets=new();
    internal readonly Dictionary<int,List<Patch>> Leaves=new();
    public V[] Vertices(int length)
    {
        if(!buckets.TryGetValue(length,out var bucket))buckets[length]=bucket=new();
        if(bucket.Used==bucket.Arrays.Count)bucket.Arrays.Add(new V[length]);
        return bucket.Arrays[bucket.Used++];
    }
    public void Reset()
    {
        foreach(var bucket in buckets.Values)bucket.Used=0;
        foreach(var list in Leaves.Values)list.Clear();
    }
}
