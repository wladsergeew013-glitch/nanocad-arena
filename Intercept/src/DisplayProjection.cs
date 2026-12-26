namespace CadDustLab;

// Exclusive owner until the next Draw. Desktop draws synchronously. In CAD
// the worker hands its buffer to the UI with the finished vector batch.
internal sealed class DisplayProjection
{
    // Busy formations routinely exceed 30,000 faces. Grow on demand, with
    // separate ceilings for common polygons and rare clipped outlines.
    private readonly V[][][] pools=new V[13][][];
    private readonly int[] used=new int[13];
    internal readonly List<ScreenPolygon> Faces=new(4800);
    private readonly List<ScreenPolygon> visible=new(4800);
    private VectorStorage? packets;

    // Same ownership as screen points. The CAD UI returns its previous
    // storage only after replacing the native arrays, never the active picture.
    internal VectorBatch Pack(Frame frame)=>VectorBatch.Build(frame,packets??=new());

    internal V[] Rent(int count)
    {
        if(count<3||count>=pools.Length)return new V[count];
        int i=used[count];
        int limit=count switch{4=>65536,3=>32768,5 or 6=>8192,_=>2048};
        if(i>=limit)return new V[count];
        used[count]=i+1;
        ref var pool=ref pools[count];
        pool??=new V[256][];
        if(i==pool.Length)Array.Resize(ref pool,2*i);
        return pool[i]??=new V[count];
    }
    internal Frame Project(Scene scene,double time,CameraPose? camera,CombatSnapshot? state)
    {
        Array.Clear(used,0,used.Length);
        Faces.Clear();
        visible.Clear();
        return scene.ProjectScene(time,camera,state,this);
    }
    internal Frame Draw(Scene scene,double time,CameraPose? camera,CombatSnapshot? state)
        =>OpaqueTiles.Cull(Project(scene,time,camera,state),visible);
}
