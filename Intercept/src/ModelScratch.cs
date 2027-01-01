namespace CadDustLab;

public sealed partial class Scene
{
    // Only the independent poses can be built concurrently. Preserve BSP
    // insertion order, including optical distortion and falling bodies.
    private readonly List<ActorView> visibleActors=new(48);
    private IEnumerable<Patch>[] formation=Array.Empty<IEnumerable<Patch>>();
    private readonly GeometryScratch[] poses=Enumerable.Range(0,Math.Clamp(Environment.ProcessorCount-1,1,7))
        .Select(_=>new GeometryScratch()).ToArray();

    private void BuildFormation(CombatSnapshot combat,V eye,V forward,double focal,bool crowded)
    {
        int count=visibleActors.Count;
        if(count==0)return;
        if(formation.Length<count)Array.Resize(ref formation,Math.Max(16,count*2));
        int workers=Math.Min(poses.Length,Math.Max(1,count/3));
        void Build(int worker)
        {
            var arena=poses[worker];
            arena.Reset();
            for(int i=worker;i<count;i+=workers)
            {
                var actor=visibleActors[i];
                if(actor.Fall>0)
                {
                    var fallen=arena.Model();
                    fallen.AddRange(WorldArt.Fallen(this,actor,eye,combat.Bomb.Enabled,crowded,scratch:arena,focal:focal));
                    formation[i]=fallen;
                    continue;
                }
                int? outline=combat.TeamColorOutlines&&actor.Veil<=0?Banner.Color(actor.IsCt):null;
                // Screen size depends on the lens, including optics and vehicle zoom.
                double depth=(actor.Eye-eye).Dot(forward);
                formation[i]=!combat.Bomb.Enabled&&depth>focal*1.04&&actor.Veil<=0&&!actor.Throw.Active&&!actor.Thrust&&actor.CareGoal==null&&actor.DressingPoint==null&&actor.Arm.Punch<=0
                    ?WorldArt.DistantTroop(actor,eye,arena,depth>focal*2.38)
                    :WorldArt.Soldier(actor,eye,outline,combat.Bomb.Enabled,combat.Bomb.Enabled||depth<focal*.60,arena);
            }
        }
        if(workers==1)Build(0);
        else System.Threading.Tasks.Parallel.For(0,workers,Build);
    }
}

// One arena per Scene. A model can still be in a BSP leaf when the next one is
// built, so references are recycled only at the start of the next projection.
public sealed partial class GeometryScratch
{
    private readonly List<Patch> facets=new();
    private readonly List<List<Patch>> models=new();
    private int nextFacet,nextModel;

    partial void ResetModels()
    {
        for(int i=0;i<nextModel;i++)models[i].Clear();
        nextFacet=nextModel=0;
    }
    internal List<Patch> Model()
    {
        if(nextModel==256)return new(128);
        if(nextModel==models.Count)models.Add(new(256));
        return models[nextModel++];
    }
    internal Patch Facet(V[] points,int color,int face)
    {
        if(nextFacet==65536)return new(points,color,FaceId:face);
        if(nextFacet==facets.Count)facets.Add(new(points,color,FaceId:face));
        else facets[nextFacet].Reuse(points,color,face);
        return facets[nextFacet++];
    }
}
