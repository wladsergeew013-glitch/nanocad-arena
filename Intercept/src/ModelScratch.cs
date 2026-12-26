namespace CadDustLab;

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
