using System.IO;
namespace CadDustLab;

// The atelier exports plain triangles and a four-second clip. This decoder
// never opens an external model, runs a script or starts a 3D editor.
internal sealed class GalleryMesh
{
    private readonly record struct Vertex(int Group,V Point);
    private readonly record struct Face(int A,int B,int C,int Tint);
    private readonly Vertex[] vertices;
    private readonly Face[] faces;
    private readonly float[] poses;
    private readonly int stride;
    private static readonly Lazy<GalleryMesh[]> library=new(Read);
    private static GalleryMesh[] Read()
    {
        using var r=new BinaryReader(typeof(GalleryMesh).Assembly.GetManifestResourceStream("Intercept.gallery.mesh")!);
        if(r.ReadInt32()!=0x33474349||r.ReadInt32()!=Names.Length)throw new InvalidDataException("Gallery format");
        var meshes=new GalleryMesh[Names.Length];
        for(int i=0;i<meshes.Length;i++)meshes[i]=new(r);
        return meshes;
    }
    private GalleryMesh(BinaryReader r)
    {
        stride=r.ReadInt32()*12;
        vertices=new Vertex[r.ReadInt32()];faces=new Face[r.ReadInt32()];
        for(int i=0;i<vertices.Length;i++)
            vertices[i]=new(r.ReadInt32(),new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
        for(int i=0;i<faces.Length;i++)faces[i]=new(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32());
        if(vertices.Length>1024)throw new InvalidDataException("Mount budget");
        neutral=new V[vertices.Length];
        for(int i=0;i<neutral.Length;i++)neutral[i]=new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        stroke=r.ReadSingle();
        reach=neutral.Max(p=>p.X);
        panels=new Panel[r.ReadInt32()];
        for(int i=0;i<panels.Length;i++)
        {
            int color=r.ReadInt32();
            var indices=new int[r.ReadInt32()];
            for(int j=0;j<indices.Length;j++)indices[j]=r.ReadInt32();
            panels[i]=new(color,indices);
        }
        poses=new float[120*stride];
        for(int i=0;i<poses.Length;i++)poses[i]=r.ReadSingle();
    }
    // The sample clip never steers a live gun. A world-space mount gets the
    // vehicle's yaw, pitch and active barrel, including a pitched road frame.
    private readonly record struct Panel(int Tint,int[] Index);
    private readonly V[] neutral;
    private readonly Panel[] panels;
    private readonly double stroke,reach;
    internal static GalleryMesh Model(int sample)=>library.Value[sample];
    // Stable order shared by the cooked mesh and the editor's project IDs.
    private static readonly string[] Names={"D12","C9","P8","K2","K4","K7","K8"};
    internal static int Sample(int chassis,bool east,int kind)=>
        chassis!=2?-1:east?3+kind:kind switch{0=>0,2=>1,3=>2,_=>-1};
    internal static int Kind(int sample)=>sample switch{0=>0,1=>2,2=>3,>=3 and <7=>sample-3,_=>throw new ArgumentOutOfRangeException(nameof(sample))};
    internal static string Name(int sample)=>(uint)sample<Names.Length?Names[sample]:"";
    internal static double Offset(int sample)=>sample switch{0 or 2=>.255,3=>.325,6=>.39,_=>0};
    internal const double Size=30;
    internal void Mounted(List<Patch> surfaces,V eye,int id,V pivot,V flat,V side,V vertical,V along,V up,
        double width,int kind,double span,double flash,int hand)
    {
        Span<V> points=stackalloc V[neutral.Length];
        double recoil=width*(kind==3?stroke*Size*BarrelMotion.Stroke(flash):BarrelMotion.Slide(2,kind,flash));
        double tubeLength=(span-Size*.443)/(reach-.443);
        for(int i=0;i<points.Length;i++)
        {
            V p=neutral[i];
            int joint=vertices[i].Group;
            bool tilt=joint>=2;
            double x=p.X*Size,y=p.Y*Size;
            if(joint>=3)
            {
                int sign=joint==3?-1:1;
                x=.443*Size+(p.X-.443)*tubeLength;
                if(kind is 1 or 2||sign==hand)x-=recoil/width;
            }
            points[i]=pivot+((tilt?along:flat)*x+side*y+(tilt?up:vertical)*(p.Z*Size))*width;
        }
        foreach(var face in panels)
        {
            var a=face.Index;
            V start=points[a[0]];
            var normal=(points[a[1]]-start).Cross(points[a[2]]-start);
            if(normal.Dot(eye-start)<=0)continue;
            int color=face.Tint;
            if((color>>24)==0)
            {
                var n=normal.Unit;
                double light=.86+.28*n.Z-.14*n.Y-.09*n.X;
                int Shade(int v)=>Math.Clamp((int)((v&255)*light),0,255);
                color=Shade(color>>16)<<16|Shade(color>>8)<<8|Shade(color);
            }
            var polygon=new V[a.Length];
            for(int j=0;j<a.Length;j++)polygon[j]=points[a[j]];
            surfaces.Add(new(polygon,color&0xffffff,FaceId:id));
        }
    }
    internal static IEnumerable<Patch> Draw(int index,double seconds,V eye)=>library.Value[index].Pose(seconds,eye);
    private List<Patch> Pose(double seconds,V eye)
    {
        int start=(int)(seconds%4*30)*stride;
        double Row(int offset,V p)=>p.X*poses[offset]+p.Y*poses[offset+1]+p.Z*poses[offset+2]+poses[offset+3];
        var points=new V[vertices.Length];
        for(int i=0;i<vertices.Length;i++)
        {
            var v=vertices[i];int k=start+12*v.Group;
            points[i]=new V(Row(k,v.Point),Row(k+4,v.Point),Row(k+8,v.Point))*48;
        }
        var result=new List<Patch>(faces.Length/2);
        var key=new V(.38,-.47,.8);
        foreach(var face in faces)
        {
            V a=points[face.A],b=points[face.B],c=points[face.C];
            var n=(b-a).Cross(c-a);
            if(n.Dot(eye-a)<=0)continue;
            double light=(face.Tint>>24)!=0?1:.73+.44*Math.Max(0,n.Unit.Dot(key))+.15*n.Unit.Z;
            int Tone(int shift)=>Math.Min(255,(int)(((face.Tint>>shift)&255)*light));
            var p=new Patch(new[]{a,b,c},Tone(16)<<16|Tone(8)<<8|Tone(0));
            V d=p.Center-eye;p.SortKey=d.Dot(d);result.Add(p);
        }
        result.Sort((a,b)=>b.SortKey.CompareTo(a.SortKey));
        return result;
    }
}
