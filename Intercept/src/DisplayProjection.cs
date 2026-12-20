namespace CadDustLab;

// Exclusive owner until the next Draw. Desktop draws synchronously. In CAD
// the worker hands its buffer to the UI with the finished vector batch.
internal sealed class DisplayProjection
{
    private readonly V[][][] pools=new V[9][][];
    private readonly int[] used=new int[9];
    internal readonly List<ScreenPolygon> Faces=new(4800);
    private readonly List<ScreenPolygon> visible=new(4800);

    internal V[] Rent(int count)
    {
        if(count<3||count>=pools.Length)return new V[count];
        int i=used[count];
        int limit=count==4?16384:count==3?8192:1024;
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
