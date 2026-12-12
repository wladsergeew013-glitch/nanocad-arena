using System.IO;
namespace CadDustLab;
internal static partial class WorldArt
{
    // One immutable Blender mesh per process. Keep independent rigid transforms
    // for the stride and the fallen pose. No Blender or native importer at runtime.
    private static class PrismMesh
    {
        internal readonly record struct Face(int A,int B,int C,V Normal,int Tint,bool Detail);
        internal static readonly Face[] Faces;
        internal static readonly V[] Points;
        static PrismMesh()
        {
            using var stream=typeof(WorldArt).Assembly.GetManifestResourceStream("Intercept.prism.mesh")!;
            using var input=new BinaryReader(stream);
            if(input.ReadUInt32()!=0x31535250)throw new InvalidDataException("Prism mesh");
            int count=input.ReadInt32();
            if(count is <1 or >700)throw new InvalidDataException("Prism triangle budget");
            Faces=new Face[count];
            var points=new List<V>();var ids=new Dictionary<(float,float,float),int>();
            int Point()
            {
                var key=(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                if(ids.TryGetValue(key,out int index))return index;
                index=points.Count;ids.Add(key,index);points.Add(new(key.Item1,key.Item2,key.Item3));
                return index;
            }
            for(int i=0;i<count;i++)
            {
                bool near=input.ReadBoolean();int rgb=input.ReadInt32();
                int a=Point(),b=Point(),c=Point();
                var n=(points[b]-points[a]).Cross(points[c]-points[a]).Unit;
                Faces[i]=new(a,b,c,n,rgb,near);
            }
            Points=points.ToArray();
        }
    }
}
