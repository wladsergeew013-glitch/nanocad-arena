namespace CadDustLab;

// Worker-owned storage. None of these arrays may escape into a published Frame.
public sealed partial class GeometryScratch
{
    private sealed class Bucket { internal readonly List<V[]> Arrays=new(); internal int Used; }
    private readonly Bucket?[] common=new Bucket[13];
    private readonly Dictionary<int,Bucket> other=new();
    internal readonly Dictionary<int,List<Patch>> Leaves=new();
    public V[] Vertices(int length)
    {
        Bucket? bucket;
        if((uint)length<common.Length)bucket=common[length]??=new();
        else if(!other.TryGetValue(length,out bucket))other[length]=bucket=new();
        if(bucket.Used==bucket.Arrays.Count)bucket.Arrays.Add(new V[length]);
        return bucket.Arrays[bucket.Used++];
    }
    partial void ResetModels();
    public void Reset()
    {
        ResetModels();
        foreach(var bucket in common)if(bucket!=null)bucket.Used=0;
        foreach(var bucket in other.Values)bucket.Used=0;
        foreach(var list in Leaves.Values)list.Clear();
    }
}
