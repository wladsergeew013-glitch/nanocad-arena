namespace CadDustLab;

public sealed partial class Scene
{
    // Cosmetic details use the same BSP clipping and painter as combat
    // models. Any full-size cover, including the tram, belongs to the level
    // brushes and therefore has both a visible and a physical surface.
    private readonly SetCluster[] scenery=Array.Empty<SetCluster>();
    private readonly record struct SetLeaf(int Id,Patch[] Parts);
    private readonly record struct SetCluster(Bounds Box,double Range,int[] Ancestors,SetLeaf[] Leaves);
    private void SceneryDetails(Dictionary<int,List<Patch>> leaves,V eye,in RenderCone lens,double focal)
    {
        foreach(ref readonly var group in scenery.AsSpan())
        {
            var box=group.Box;
            var delta=box.Center-eye;
            double far=group.Range*(focal/720)+box.Radius;
            if(delta.Dot(delta)>far*far||lens.Outside(box)||Occluded(box.Center,box.Radius+1))continue;
            foreach(int n in group.Ancestors)occupiedNodes[n]=true;
            foreach(ref readonly var leaf in group.Leaves.AsSpan())
            {
                if(!leaves.TryGetValue(leaf.Id,out var list))leaves[leaf.Id]=list=new();
                list.AddRange(leaf.Parts);
            }
        }
    }

    private sealed partial class ScenerySet
    {
        private readonly List<SetCluster> clusters=new();
        private readonly Scene scene;
        private readonly int[] parent;
        private readonly Dictionary<int,List<Patch>> clipped=new();
        private readonly HashSet<int> ancestors=new();

        public ScenerySet(Scene owner)
        {
            scene=owner;
            parent=new int[owner.nodes.Length+owner.leaves.Length];
            Array.Fill(parent,-1);
            for(int i=0;i<owner.nodes.Length;i++)
                for(int j=1;j<=2;j++)
                    parent[owner.nodes[i][j]+owner.leaves.Length]=i;
        }
        private readonly List<Patch> parts=new();
        private readonly Random dice=new(4284);
        private static readonly V Up=new(0,0,1),X=new(1,0,0),Y=new(0,1,0);
        private const int Black=0x1E2834,Steel=0x36434F,Rust=0x865B4F,Frost=0xA8BECE,Snow=0xDDEAF2;
        private int id=-710000;
        private double Pick(double lo,double hi)=>lo+(hi-lo)*dice.NextDouble();

        private void Finish(double range)
        {
            if(parts.Count==0)return;
            V low=new(double.MaxValue,double.MaxValue,double.MaxValue),high=low*(-1);
            foreach(var part in parts)foreach(var p in part.Points)
            {
                low=new(Math.Min(low.X,p.X),Math.Min(low.Y,p.Y),Math.Min(low.Z,p.Z));
                high=new(Math.Max(high.X,p.X),Math.Max(high.Y,p.Y),Math.Max(high.Z,p.Z));
            }
            // Clip each static facet exactly once. On a turn the renderer only
            // appends the visible lists, including their occupied ancestors.
            foreach(var part in parts)scene.Insert(scene.root,part,clipped);
            parts.Clear();
            if(clipped.Count==0)return;
            var leaves=new SetLeaf[clipped.Count];
            int i=0;
            foreach(var pair in clipped)
            {
                leaves[i++]=new(pair.Key,pair.Value.ToArray());
                int n=pair.Key;
                for(n=parent[n+scene.leaves.Length];n>=0;n=parent[n+scene.leaves.Length])
                    if(!ancestors.Add(n))break;
            }
            clusters.Add(new(new Bounds(low,high),range,ancestors.ToArray(),leaves));
            clipped.Clear();ancestors.Clear();
        }
        private void Piece(int c,params V[] points)=>parts.Add(new(points,c,null,id--));
        private void Rod(V a,V b,double width,int c,int shade=Black)
        {
            var axis=(b-a).Unit;
            var side=axis.Cross(Math.Abs(axis.Z)>.91?X:Up).Unit*(.5*width);
            var rise=side.Cross(axis);
            if(width<3)
            {
                var slant=rise+side*.6;
                Piece(c,a-slant,b-slant,b+slant,a+slant);
                return;
            }
            Piece(c,a-rise,b-rise,b+rise,a+rise);
            parts.Add(new(new[]{a-side,b-side,b+side,a+side},shade,null,id+1));
        }
    }
}
