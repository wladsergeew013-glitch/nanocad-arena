namespace CadDustLab;

public sealed partial class Scene
{
    internal static int CheckMovement()
    {
        int count=0;
        var random=new Random(3813);
        foreach(var arena in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry})
        {
            var scene=Load(arena);
            foreach(bool duck in new[]{false,true})
            {
                int root=(duck?scene.duckClipRoots:scene.playerClipRoots)[0];
                var grid=(duck?scene.crouchGrid:scene.standingGrid)??throw new Exception("Unrecognized map hull");
                void Check(V p)
                {
                    bool pass=grid.Free(p);
                    if(pass!=scene.HullFree(root,p))throw new Exception($"Movement mismatch at {p}, duck={duck}");
                    count++;
                }
                // Compare exact, below and above each obstacle boundary. Work
                // directly in hull coordinates so even 1 ULP differences survive.
                int head=root;
                while(head>=0)
                {
                    int next=scene.clipnodes[head][2];
                    (double lo,double hi) Limits()
                    {
                        var a=scene.clipnodes[head];var b=scene.clipnodes[a[1]];head=b[2];
                        return (scene.planes[a[0]][3],scene.planes[b[0]][3]);
                    }
                    var z=Limits();var y=Limits();var x=Limits();
                    V middle=new((x.lo+x.hi)*.5,(y.lo+y.hi)*.5,(z.lo+z.hi)*.5);
                    for(int axis=0;axis<3;axis++)
                        foreach(double d in axis==0?new[]{x.lo,x.hi}:axis==1?new[]{y.lo,y.hi}:new[]{z.lo,z.hi})
                        foreach(double c in new[]{Math.BitDecrement(d),d,Math.BitIncrement(d)})
                            Check(axis==0?middle with{X=c}:axis==1?middle with{Y=c}:middle with{Z=c});
                    Check(middle);Check(new(x.lo,y.lo,z.lo));Check(new(x.hi,y.hi,z.hi));
                    if(next!=-2)head=next;
                }
                for(int i=0;i<12000;i++)Check(new(random.NextDouble()*9000-3600,
                    random.NextDouble()*5900-2200,random.NextDouble()*800-120));
            }
        }
        double[][] angled={new[]{0.0,0.5,0.5,1.0}};
        int[][] nodes={new[]{0,-1,-2}};
        if(MovementGrid.Compile(angled,nodes,0)!=null)throw new Exception("Unexpected movement shortcut");
        Console.WriteLine($"Movement OK: {count} positions, 3 arenas, standing and crouched");
        return 0;
    }
}
