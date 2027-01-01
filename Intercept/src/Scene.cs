using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace CadDustLab;

public readonly record struct V(double X,double Y,double Z)
{
    public static V operator +(V a,V b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
    public static V operator -(V a,V b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
    public static V operator *(V a,double b)=>new(a.X*b,a.Y*b,a.Z*b);
    public double Dot(V b)=>X*b.X+Y*b.Y+Z*b.Z;
    public V Cross(V b)=>new(Y*b.Z-Z*b.Y,Z*b.X-X*b.Z,X*b.Y-Y*b.X);
    [JsonIgnore] public double Length=>Math.Sqrt(Dot(this));
    [JsonIgnore] public V Unit=>this*(1/Math.Max(1e-9,Length));
    public static V Read(JsonElement a)=>new(a[0].GetDouble(),a[1].GetDouble(),a[2].GetDouble());
    public override string ToString()=>$"({X:F1},{Y:F1},{Z:F1})";
}
public sealed record Patch(V[] Points,int Color,V? Normal=null,int FaceId=-1)
{
    private V[] vertices=Points;
    private int tint=Color,tag=FaceId;
    public V[] Points {get=>vertices;init=>vertices=value;}
    public int Color {get=>tint;init=>tint=value;}
    public int FaceId {get=>tag;init=>tag=value;}
    public V Center {get;private set;}=CenterOf(Points);
    internal double SortKey,StaticRadius;
    // Atmosphere travels with its world polygon when a BSP plane splits it.
    internal byte Opacity {get;set;}=255;
    internal ushort Mirage {get;set;}
    internal Finish Finish {get;set;}
    // One-based index into this frame's projected particles. Negative means vector fallback.
    internal int FireLayer {get;set;}
    internal ExhaustStroke? Exhaust {get;set;}
    public DraftMark[]? Marks {get;init;}
    private static V CenterOf(V[] points){var sum=new V();foreach(var p in points)sum+=p;return points.Length==0?sum:sum*(1.0/points.Length);}

    // Called exclusively for transient model faces in GeometryScratch. Static
    // geometry, normals, marking data and published ScreenPolygons never enter it.
    internal void Reuse(V[] points,int color,int face)
    {
        System.Diagnostics.Debug.Assert(Normal==null&&Marks==null);
        vertices=points;tint=color;tag=face;Opacity=255;FireLayer=0;Exhaust=null;Mirage=0;Finish=0;Center=CenterOf(points);SortKey=0;
    }
}
// Thousands of faces per view. Store their immutable descriptors in the list
// itself so both the desktop renderer and the CAD worker avoid a heap object per face.
public readonly record struct ScreenPolygon(V[] Points,int Color,int FaceId=-1)
{
    // Optional atmospheric pass. Solid geometry always carries the silhouette.
    public byte Opacity {get;init;}=255;
    internal Finish Finish {get;init;}=0;
    internal ushort Mirage {get;init;}=0;
    internal int FireLayer {get;init;}=0;
}
public sealed record ScreenLabel(V Position,string Text,double Height=20,int Color=0x171918)
{
    internal string? Tooltip {get;init;}
}
public sealed record ScreenStroke(V[] Points,bool Closed=false,int Color=0x171918,int Weight=30);
public sealed record Frame(List<ScreenPolygon> Polygons,V Camera,int VisibleFaces,int VisiblePatches)
{
    public List<ScreenLabel> Labels {get;init;}=new();
    public List<ScreenStroke> Strokes {get;init;}=new();
    internal List<HeatSpot>? Flames {get;init;}
    internal (Desk Tab,UiLanguage Language)? CaptionPage {get;init;}
}

public sealed partial class Scene
{
    private sealed record Face(int Id,V[] Points,V Normal,int Texture,double[] S,double[] T)
    {
        internal V Center=Points.Aggregate(new V(),(a,b)=>a+b)*(1.0/Points.Length);
        internal double Reach,Radius,PaintLimit=double.PositiveInfinity;
    }
    private readonly Dictionary<int,Face> faces=new();
    private readonly string[] materials;
    private readonly double[][] planes;
    private readonly int[][] nodes;
    private readonly int[] leaves;
    private readonly int root;
    private readonly int[][] clipnodes;
    private readonly int[] playerClipRoots;
    private readonly int[] duckClipRoots;
    private readonly MovementGrid? standingGrid,crouchGrid;
    private readonly int[] pointClipRoots;
    private readonly byte[][] visibility;
    private readonly int[][] leafFaces;
    private readonly int faceCapacity;
    private readonly bool[] visibleInLeaf;
    private int lastLeaf=-1;
    internal Winter.Room[] Rooms {get;}
    private readonly V minimum,maximum;
    public readonly V[] TerroristSpawns,CounterSpawns;
    public readonly Navigation Navigation;
    private readonly V[] route;
    private readonly double[] distances;
    private readonly Dictionary<int,List<Patch>> staticLeaves=new();
    private readonly List<Face> extras=new();
    private readonly Dictionary<int,DraftMark[]> drawing=new();
    private readonly DraftMark[][][] linework;
    private readonly int[] surfaceColors;
    private readonly Freight.Layer[][] surfaceArt;
    private readonly Lazy<PlanDrawing> plan;
    public ArenaDefinition Arena {get;}
    public int DrawingMarkCount=>drawing.Values.Sum(m=>m.Length);
    public int LetteringMarkCount {get;}
    public int FaceCount=>faces.Count+extras.Count;
    public double RouteLength=>distances[distances.Length-1];
    public const double Duration=44;
    public static Scene Load(ArenaDefinition arena)
    {
        using var stream=typeof(Scene).Assembly.GetManifestResourceStream(arena.SceneResource)
            ??throw new InvalidOperationException($"В DLL отсутствует карта «{arena.Name(UiLanguage.Russian)}».");
        using var reader=new StreamReader(stream);
        var scene=new Scene(reader.ReadToEnd(),arena);
        _=scene.plan.Value;
        return scene;
    }
    public Scene(string json):this(json,ArenaDefinition.Port){}
    private Scene(string json,ArenaDefinition arena)
    {
        Arena=arena;plan=new(()=>new PlanDrawing(arena));
        using var d=JsonDocument.Parse(json);var r=d.RootElement;
        materials=r.GetProperty("textures").EnumerateArray().Select(t=>t.GetProperty("name").GetString()!).ToArray();
        planes=r.GetProperty("planes").EnumerateArray().Select(p=>p.EnumerateArray().Select(x=>x.GetDouble()).ToArray()).ToArray();
        nodes=r.GetProperty("nodes").EnumerateArray().Select(p=>p.EnumerateArray().Select(x=>x.GetInt32()).ToArray()).ToArray();
        leaves=r.GetProperty("leaves").EnumerateArray().Select(x=>x.GetInt32()).ToArray();root=r.GetProperty("root").GetInt32();
        clipnodes=r.GetProperty("clipnodes").EnumerateArray().Select(p=>p.EnumerateArray().Select(x=>x.GetInt32()).ToArray()).ToArray();
        playerClipRoots=r.GetProperty("playerClipRoots").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
        duckClipRoots=r.GetProperty("duckClipRoots").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
        pointClipRoots=r.GetProperty("pointClipRoots").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
        if(playerClipRoots.Length!=0)standingGrid=MovementGrid.Compile(planes,clipnodes,playerClipRoots[0]);
        if(duckClipRoots.Length!=0)crouchGrid=MovementGrid.Compile(planes,clipnodes,duckClipRoots[0]);
        visibility=r.GetProperty("visibility").EnumerateArray().Select(x=>Convert.FromBase64String(x.GetString()!)).ToArray();
        leafFaces=r.GetProperty("leafFaces").EnumerateArray().Select(x=>x.EnumerateArray().Select(v=>v.GetInt32()).ToArray()).ToArray();
        minimum=V.Read(r.GetProperty("bounds")[0]);maximum=V.Read(r.GetProperty("bounds")[1]);
        Navigation=new Navigation(r.GetProperty("navigation"));
        if(!Arena.Demolition)Roads=new RoadGrid(this,minimum,maximum);
        V[] Spawns(string name)=>r.GetProperty("entities").EnumerateArray().Where(e=>e.GetProperty("classname").GetString()==name).Select(e=>{var p=e.GetProperty("origin").GetString()!.Split(' ').Select(x=>double.Parse(x,System.Globalization.CultureInfo.InvariantCulture)).ToArray();return new V(p[0],p[1],p[2]+28);}).ToArray();
        TerroristSpawns=Spawns("info_player_deathmatch");CounterSpawns=Spawns("info_player_start");
        route=r.GetProperty("route").EnumerateArray().Select(V.Read).ToArray();
        distances=new double[route.Length];for(int i=1;i<route.Length;i++)distances[i]=distances[i-1]+(route[i]-route[i-1]).Length;
        int worldEnd=r.GetProperty("worldFirstFace").GetInt32()+r.GetProperty("worldFaceCount").GetInt32();
        foreach(var f in r.GetProperty("faces").EnumerateArray())
        {
            var face=new Face(f.GetProperty("id").GetInt32(),f.GetProperty("points").EnumerateArray().Select(V.Read).ToArray(),V.Read(f.GetProperty("normal")),f.GetProperty("texture").GetInt32(),f.GetProperty("s").EnumerateArray().Select(x=>x.GetDouble()).ToArray(),f.GetProperty("t").EnumerateArray().Select(x=>x.GetDouble()).ToArray());
            if(face.Id<worldEnd)faces.Add(face.Id,face);else extras.Add(face);
        }
        {
            var all=faces.Values.Concat(extras).Select(f=>new DraftFace(f.Id,f.Points,f.Normal,materials[f.Texture],f.S,f.T)).ToArray();
            drawing=DraftGeometry.Build(all);
            PortGraphics.Paint(drawing,all,arena.Demolition);
            LetteringMarkCount=WallLettering.Apply(drawing,all,arena.Signs);
            foreach(var f in extras)Insert(root,new(f.Points,DraftGeometry.Black,f.Normal,f.Id),staticLeaves);
            foreach(var list in staticLeaves.Values)for(int i=0;i<list.Count;i++)
            {
                var p=list[i];
                foreach(var pt in p.Points)p.StaticRadius=Math.Max(p.StaticRadius,(pt-p.Center).Length+1);
                list[i]=p with{Marks=DraftGeometry.ClipMarks(drawing[p.FaceId],p.Points,p.Normal!.Value)};
            }
        }
        Rooms=Winter.ReadRooms(r);
        var harbor=Harbor.Read(r);
        var footings=arena.Snow||harbor!=null?Winter.Footings(faces.Values.Select(f=>(f.Points,f.Normal,materials[f.Texture]))):Array.Empty<Winter.Foot>();
        if(arena.Snow)scenery=new ScenerySet(this).BakeWinter(footings,r);
        else if(harbor!=null)scenery=new ScenerySet(this).BakeHarbor(harbor);
        ReadBreaches(r);
        faceCapacity=faces.Keys.Max()+1;
        visibleInLeaf=new bool[faceCapacity];
        surfaceColors=new int[faceCapacity];
        surfaceArt=new Freight.Layer[faceCapacity][];
        linework=new DraftMark[4][][];
        for(int variant=0;variant<linework.Length;variant++)
            linework[variant]=new DraftMark[faceCapacity][];
        foreach(var face in faces.Values)
        {
            int id=face.Id;
            surfaceColors[id]=SurfaceColor(materials[face.Texture],face.Normal);
            // A whole quay may be one polygon. Fade large surfaces by their
            // closest possible extent instead of tinting the ground underfoot.
            foreach(var point in face.Points)face.Radius=Math.Max(face.Radius,(point-face.Center).Length);
            face.Reach=Math.Max(0,face.Radius-240);
            if(arena.Demolition&&materials[face.Texture]=="dock")
            {
                double level=face.Points[0].Z;
                if(face.Normal.Z>.9&&level>=168)surfaceColors[id]=0x684338;
                else if(face.Normal.Z>.9&&level>0)surfaceColors[id]=0x705349;
                else if(Math.Abs(face.Normal.Z)<.1)surfaceColors[id]=0x283041;
                else if(face.Normal.Z<-.9)surfaceColors[id]=0x151F2E;
            }
            if(arena.Snow)surfaceColors[id]=Winter.Color(materials[face.Texture],face.Normal,surfaceColors[id]);
            if(harbor!=null)
                surfaceColors[id]=HarborPaint.Color(harbor,materials[face.Texture],face.Normal,face.Center,surfaceColors[id]);
            surfaceArt[id]=arena.Snow?Winter.Panels(face.Points,face.Normal,materials[face.Texture],id,Rooms,footings):
                harbor!=null?HarborPaint.Panels(face.Points,face.Normal,materials[face.Texture],id,surfaceColors[id],harbor,footings):
                Freight.Bake(face.Points,face.Normal,materials[face.Texture],arena.Demolition,id);
            if((arena.Snow||harbor!=null)&&surfaceArt[id].Length>0&&materials[face.Texture]!="dock")
                face.PaintLimit=surfaceArt[id].Max(layer=>layer.Range);
            // Both terminal palettes and both detail levels are ready before the first frame.
            for(int site=0;site<2;site++)
            {
                var full=materials[face.Texture]=="heath"?Array.Empty<DraftMark>():drawing[id].Select(mark=>PortGraphics.Resolve(mark,arena.Demolition?-1:site)).ToArray();
                linework[site+2][id]=full;
                linework[site][id]=full.Where(mark=>mark.Spacing==0).ToArray();
            }
        }
        occupiedNodes=new bool[nodes.Length];
        nodeBounds=new Bounds[nodes.Length];
        indexedFaces=new Face?[faceCapacity];
        foreach(var f in faces.Values)
            if(Arena.Demolition||materials[f.Texture] is not ("night" or "quay"))indexedFaces[f.Id]=f;
        BoundNode(root);
        IndexPanels();
        ViewModels.WarmUp();
    }
    // Frustum clipping in stack buffers: no LINQ, delegates or six temporary arrays per patch.
    private static double FrustumDistance(V p,int plane,double focal)=>plane switch
    {0=>p.Z-4,1=>ClipDepth-p.Z,2=>p.X+p.Z*(800.0/focal),3=>p.Z*(800.0/focal)-p.X,4=>p.Y+p.Z*(450.0/focal),_=>p.Z*(450.0/focal)-p.Y};
    internal static V[] ProjectPoints(V[] vertices,V eye,V right,V up,V forward,double focal=720,DisplayProjection? display=null)
    {
        // Classify once in camera space. Fully visible facets do not need a
        // clipping pass. At a boundary keep the original plane order and math.
        int count=vertices.Length;
        if(count<3)return Array.Empty<V>();
        // Most faces are triangles/quads, completely inside or outside.
        // Allocate clipping buffers only for actual screen boundaries.
        Span<V> a=count<=8?stackalloc V[8]:count<=96?stackalloc V[count]:new V[count];
        int any=0,all=63;
        double side=800/focal,top=450/focal;
        for(int i=0;i<count;i++)
        {
            var v=vertices[i]-eye;
            double x=v.Dot(right),y=v.Dot(up),z=v.Dot(forward),w=side*z,h=top*z;
            a[i]=new(x,y,z);
            int mask=(z<4?1:0)|(z>ClipDepth?2:0)|(x< -w?4:0)|(x>w?8:0)|(y< -h?16:0)|(y>h?32:0);
            any|=mask;all&=mask;
        }
        if(all!=0)return Array.Empty<V>();
        if(any==0)return FinishProjection(a,count,focal,display);
        return ClipBoundary(a,count,any,focal,display);
    }
    private static V[] ClipBoundary(Span<V> input,int count,int any,double focal,DisplayProjection? display)
    {
        int capacity=count+12;
        Span<V> a=capacity<=96?stackalloc V[capacity]:new V[capacity];
        Span<V> b=capacity<=96?stackalloc V[capacity]:new V[capacity];
        input[..count].CopyTo(a);
        for(int plane=0;plane<6;plane++)
        {
            if((any&(1<<plane))==0)continue;
            int n=0;var prev=a[count-1];double dp=FrustumDistance(prev,plane,focal);
            for(int i=0;i<count;i++)
            {
                var next=a[i];double dn=FrustumDistance(next,plane,focal);
                if((dp>=0)!=(dn>=0))b[n++]=prev+(next-prev)*(dp/(dp-dn));
                if(dn>=0)b[n++]=next;
                prev=next;dp=dn;
            }
            var swap=a;a=b;b=swap;count=n;if(count<3)return Array.Empty<V>();
        }
        return FinishProjection(a,count,focal,display);
    }
    private static V[] FinishProjection(Span<V> a,int count,double focal,DisplayProjection? display)
    {
        double area=0;
        for(int i=0;i<count;i++)
        {
            var q=a[i]=new(focal*a[i].X/a[i].Z,focal*a[i].Y/a[i].Z,0);
            if(i>0)area+=a[i-1].X*q.Y-a[i-1].Y*q.X;
        }
        area+=a[count-1].X*a[0].Y-a[count-1].Y*a[0].X;
        if(Math.Abs(area)<.4)return Array.Empty<V>();
        var result=display?.Rent(count)??new V[count];
        a[..count].CopyTo(result);
        if(area<0)Array.Reverse(result);
        return result;
    }
    private double PlaneDistance(V p,int index)
    {var pl=planes[index];return p.X*pl[0]+p.Y*pl[1]+p.Z*pl[2]-pl[3];}
    public int Contents(V p)
    {int n=root;while(n>=0){var a=nodes[n];n=a[PlaneDistance(p,a[0])>=0?1:2];}return leaves[-n-1];}
    private int Leaf(V p)
    {int n=root;while(n>=0){var a=nodes[n];n=a[PlaneDistance(p,a[0])>=0?1:2];}return -n-1;}
    private bool[] VisibleFaces(V eye,out byte[] pvs)
    {
        // The BSP visibility set is independent of rotation. The camera
        // cone and the opaque screen tiles are still rebuilt every frame.
        int leaf=visibility.Length==1?0:Leaf(eye);
        pvs=visibility[leaf];
        var allowed=visibleInLeaf;
        if(lastLeaf==leaf)return allowed;
        lastLeaf=leaf;
        if(leaf==0){Array.Fill(allowed,true);return allowed;}
        Array.Clear(allowed);
        void Mark(int l){foreach(int id in leafFaces[l])if(id<allowed.Length)allowed[id]=true;}
        Mark(leaf);
        for(int i=1;i<leafFaces.Length&&i<=pvs.Length*8;i++)if((pvs[(i-1)>>3]&(1<<((i-1)&7)))!=0)Mark(i);
        return allowed;
    }
    // Exact point-segment BSP trace; solid brush models participate as well as the world.
    internal RoadGrid? Roads {get;}
    // terrain.py appends the rolling surface as a separate movement hull.
    // Its last non-vertical plane encodes floor height plus the 36-unit shift.
    internal double RoadLevel(V p)
    {
        int n=playerClipRoots[^1];
        while(n>=0)
        {
            var node=clipnodes[n];var plane=planes[node[0]];
            if(plane[2]>0)return (plane[3]-p.X*plane[0]-p.Y*plane[1])/plane[2]+28.03;
            n=node[PlaneDistance(p,node[0])>=0?1:2];
        }
        return 64.03;
    }
    private static bool AirborneCargo(CombatSnapshot g)
    {
        if(g.Pods.Length!=0)return true;
        foreach(var p in g.Posts)if(g.Time-p.Landed<.9)return true;
        foreach(var c in g.Front.Crates??Array.Empty<CacheBox>())if(c.Airlift&&g.Time-c.Ready<.9)return true;
        foreach(var p in g.Calls.Pads??Array.Empty<Emplacement>())if(g.Time-p.Ready<.9)return true;
        return false;
    }

    // Both conquest BSPs close at 64 metres. Retain the lower support
    // delivery corridor so the last seconds of a drop remain visible.
    internal const double SkyCeiling=2304,DropCeiling=696;
    // Include the fuselage, raised debris joints and ground below street level.
    internal const double GroundProbe=SkyCeiling+512;
    internal bool OpenColumn(V p)=>p.Z<DropCeiling&&Trace(p,p with{Z=DropCeiling})>=.999;
    public double Trace(V from,V to)=>Trace(from,to,out _);
    public double Trace(V from,V to,out V normal)=>Trace(from,to,out normal,out _);
    internal double Trace(V from,V to,out V normal,out int obstacle,bool ignoreExtractors=false)
    {
        obstacle=-1;
        double best=TraceTerrain(from,to,out normal);
        foreach(ref readonly var wall in CollisionWalls.AsSpan())
        {
            if(from.X<wall.Low.X&&to.X<wall.Low.X||from.X>wall.High.X&&to.X>wall.High.X||
               from.Y<wall.Low.Y&&to.Y<wall.Low.Y||from.Y>wall.High.Y&&to.Y>wall.High.Y)continue;
            if(ignoreExtractors&&wall.Slot<=~BreachView.Limit)continue;
            double t=wall.Fraction(from,to,out var axis);
            if(t<best){best=t;normal=axis;obstacle=wall.Slot<0?~wall.Slot:-1;}
        }
        return best;
    }
    // Render workers read movable obstacles from their snapshot, not from
    // the live game. A peer can be looking at a different wall state.
    internal double TraceTerrain(V from,V to,out V normal)
    {
        double best=1;V foundNormal=new(),closestNormal=new();
        double Visit(int n,V a,V b,double ta,double tb,int depth,V entryNormal)
        {
            if(ta>=best||depth>128)return 1;
            if(n<0){if(leaves[-n-1] is -2 or -6){foundNormal=entryNormal;return ta;}return 1;}
            var node=nodes[n];double da=PlaneDistance(a,node[0]),db=PlaneDistance(b,node[0]);
            if(da>=0&&db>=0)return Visit(node[1],a,b,ta,tb,depth+1,entryNormal);
            if(da<0&&db<0)return Visit(node[2],a,b,ta,tb,depth+1,entryNormal);
            double f=Compat.Clamp(da/(da-db),0,1),tm=ta+(tb-ta)*f;var middle=a+(b-a)*f;
            int near=da>=0?1:2;double hit=Visit(node[near],a,middle,ta,tm,depth+1,entryNormal);
            var pl=planes[node[0]];var boundary=new V(pl[0],pl[1],pl[2])*(near==1?1:-1);
            return hit<1?hit:Visit(node[3-near],middle,b,tm,tb,depth+1,boundary);
        }
        foreach(int hull in pointClipRoots)
        {
            double hit=Visit(hull,from,to,0,1,0,new());
            if(hit<best){best=hit;closestNormal=foundNormal;}
        }
        normal=closestNormal;
        return best;
    }
    // Sample one vertical column. CanOccupy already checks the loaded map's
    // playable limits, including the expanded flanks and dynamic collision.
    internal bool TryGroundAt(V hint,out V ground)
    {
        for(double z=hint.Z+32;z>=hint.Z-160;z-=8)
        {
            var p=hint with{Z=z};
            if(CanOccupy(p)&&TryWalk(p,default,out ground))return true;
        }
        ground=default;
        return false;
    }

    public V GroundNear(V hint)
    {
        V best=hint;double score=double.MaxValue;
        for(int radius=0;radius<=128;radius+=32)
        for(int x=-radius;x<=radius;x+=32)for(int y=-radius;y<=radius;y+=32)
        {
            if(radius>0&&Math.Abs(x)!=radius&&Math.Abs(y)!=radius)continue;
            if(!TryGroundAt(new V(hint.X+x,hint.Y+y,hint.Z),out var grounded))continue;
            double cost=(grounded-hint).Length;
            if(cost<score){score=cost;best=grounded;}
            if(score<2)return best;
        }
        if(score==double.MaxValue)throw new InvalidOperationException($"No standing ground near {hint}");
        return best;
    }
    internal bool ConstructionAt(V eye,bool duck=false)
    {
        if(TowerMask!=0&&InTower(eye,duck))return true;
        foreach(ref readonly var wall in CollisionWalls.AsSpan())if(wall.Overlaps(eye,duck))return true;
        return false;
    }
    public bool CanOccupy(V eye,bool limitArea=true,bool duck=false)=>
        !ConstructionAt(eye,duck)&&CanOccupyTerrain(eye,limitArea,duck);

    public bool CanOccupyTerrain(V eye,bool limitArea=true,bool duck=false)
    {
        if(limitArea&&(eye.X<minimum.X||eye.X>maximum.X||eye.Y<minimum.Y||eye.Y>maximum.Y))return false;
        // Original GoldSrc standing-player hull: 32x32x72, eye 28 above origin.
        var center=eye-new V(0,0,duck?12:28);
        var grid=duck?crouchGrid:standingGrid;
        var roots=duck?duckClipRoots:playerClipRoots;
        if(grid!=null&&!grid.Free(center))return false;
        // All other hulls, including the sloped terrain, retain the original BSP.
        for(int i=grid==null?0:1;i<roots.Length;i++)
        {
            if(!HullFree(roots[i],center))return false;
        }
        return true;
    }
    private bool HullFree(int n,V center)
    {
        while(n>=0){var a=clipnodes[n];n=a[PlaneDistance(center,a[0])>=0?1:2];}
        return n!=-2;
    }
    public bool TryStance(V eye,bool crouched,bool grounded,out V result)
    {
        result=eye;var target=eye+new V(0,0,crouched?-34:34);
        // Standing and crouched BSP hulls were compiled separately. On a ramp
        // their bottom planes differ slightly; a raw 34-unit shift can be solid.
        // Search only vertically, then settle the NEW hull onto the same floor.
        for(int step=0;step<=(grounded?144:0);step++)
        {
            // Either hull can have the higher floor at a BSP seam. Search both
            // sides of the nominal eye height, nearest first, without changing XY.
            double adjustment=step==0?0:((step+1)/2)*.25*(step%2==1?1:-1);
            var candidate=target+new V(0,0,adjustment);
            if(!CanOccupy(candidate,duck:crouched))continue;
            if(Trace(eye,candidate)<.999)continue;
            if(grounded&&TryWalk(candidate,new(),out var floor,20,crouched))
            {
                if(Math.Abs(floor.Z-target.Z)>18.1)continue;
                result=floor;return true;
            }
            if(!grounded){result=candidate;return true;}
        }
        return false;
    }
    public V DropGround(V eye,double yaw)
    {
        var forward=new V(Math.Sin(yaw),Math.Cos(yaw),0);
        foreach(double distance in new[]{64d,32,0})
        {
            var from=eye+forward*distance;
            if(Trace(eye,from)<.999)continue;
            var to=from-new V(0,0,GroundProbe);double fraction=Trace(from,to);
            if(fraction>0&&fraction<1)return from+(to-from)*fraction+new V(0,0,1.5);
        }
        // No floor (e.g. outside valid map bounds): retain a recoverable item at
        // the last position instead of throwing and terminating the entire game.
        return eye;
    }
    private static readonly double[] walkRises={0,4,8,12,16,18};
    public bool TryWalk(V from,V offset,out V result,double maxDrop=192,bool duck=false)
    {
        result=from;var target=from+offset;
        foreach(double rise in walkRises)
        {
            var high=target+new V(0,0,rise);
            if(!CanOccupy(high,duck:duck))continue;
            var low=high;bool floor=false;
            for(int i=0;i<Math.Ceiling(maxDrop/4);i++)
            {
                var next=low-new V(0,0,4);
                if(!CanOccupy(next,false,duck)){floor=true;high=low;low=next;break;}
                low=next;
            }
            if(!floor)continue;
            for(int i=0;i<8;i++){var mid=(low+high)*.5;if(CanOccupy(mid,false,duck))high=mid;else low=mid;}
            result=high+new V(0,0,.02);return true;
        }
        return false;
    }
    internal bool GroupModels {get;set;}=true;
    // Keep only the BSP planes that could actually split the current pose.
    // The usual case is a small tree over a handful of leaves. Reuse it for
    // all surfaces, preserving their order and the original clipping planes.
    private readonly record struct Cut(int Plane,int Front,int Back);
    private readonly List<Cut> modelCuts=new(64);
    private readonly List<Patch> fieldParts=new(256);
    private const int NoLeaf=int.MinValue;

    private void InsertModel(List<Patch> body,Dictionary<int,List<Patch>> target)
    {
        if(body.Count==0)return;
        if(!GroupModels||body.Count<6)
        {
            foreach(var part in body)Insert(root,part,target);
            return;
        }
        // Use the extremal vertices of this pose, including weapon extensions.
        double x0=double.MaxValue,y0=double.MaxValue,z0=double.MaxValue;
        double x1=double.MinValue,y1=double.MinValue,z1=double.MinValue;
        foreach(var part in body)
            foreach(var p in part.Points)
            {
                if(p.X<x0)x0=p.X;if(p.X>x1)x1=p.X;
                if(p.Y<y0)y0=p.Y;if(p.Y>y1)y1=p.Y;
                if(p.Z<z0)z0=p.Z;if(p.Z>z1)z1=p.Z;
            }
        int Subtree(int n,int depth)
        {
            while(n>=0)
            {
                if(depth++>100)return NoLeaf;
                var node=nodes[n];var plane=planes[node[0]];
                double a=plane[0],b=plane[1],c=plane[2];
                double lo=(a>=0?x0:x1)*a+(b>=0?y0:y1)*b+(c>=0?z0:z1)*c-plane[3];
                occupiedNodes[n]=true;
                if(lo>=-.01){n=node[1];continue;}
                double hi=(a>=0?x1:x0)*a+(b>=0?y1:y0)*b+(c>=0?z1:z0)*c-plane[3];
                // Coplanar faces go to the front, even if the rest is behind.
                if(hi<-.01){n=node[2];continue;}
                int first=Subtree(node[1],depth),second=Subtree(node[2],depth);
                if(first==NoLeaf&&second==NoLeaf)return NoLeaf;
                modelCuts.Add(new(node[0],first,second));
                return modelCuts.Count-1;
            }
            return depth>100||leaves[-n-1]==-2?NoLeaf:n;
        }

        modelCuts.Clear();
        int start=Subtree(root,0);
        if(start==NoLeaf)return;
        if(start>=0)
        {
            foreach(var part in body)Insert(start,part,target,model:true);
            return;
        }
        if(!target.TryGetValue(start,out var list))target[start]=list=new();
        list.AddRange(body);
    }

    private void Insert(int n,Patch patch,Dictionary<int,List<Patch>> target,int depth=0,bool model=false)
    {
        if(patch.Points.Length<3)return;
        while(n>=0)
        {
            if(depth++>100)return;
            Cut cut;
            if(model)cut=modelCuts[n];
            else
            {
                if(scratch!=null)occupiedNodes[n]=true;
                var node=nodes[n];cut=new(node[0],node[1],node[2]);
            }
            var plane=planes[cut.Plane];bool front=true,back=true;
            double x=plane[0],y=plane[1],z=plane[2],w=plane[3];
            foreach(var p in patch.Points)
            {
                double d=p.X*x+p.Y*y+p.Z*z-w;
                if(d<-.01)front=false;
                if(d>.01)back=false;
            }
            if(front){n=cut.Front;continue;}
            if(back){n=cut.Back;continue;}
            if(cut.Front!=NoLeaf)Insert(cut.Front,Split(patch,cut.Plane,1),target,depth,model);
            if(cut.Back==NoLeaf)return;
            n=cut.Back;patch=Split(patch,cut.Plane,-1);
            if(patch.Points.Length<3)return;
        }
        if(n==NoLeaf||depth>100||leaves[-n-1]==-2)return;
        if(!target.TryGetValue(n,out var list))target[n]=list=new();
        list.Add(patch);
    }
    private Patch Split(Patch source,int plane,int sign)
    {
        var points=ClipPlane(source.Points,plane,sign);
        Patch part=scratch!=null&&source.Normal==null?scratch.Facet(points,source.Color,source.FaceId)
            :new(points,source.Color,source.Normal,source.FaceId);
        part.Opacity=source.Opacity;part.Mirage=source.Mirage;part.FireLayer=source.FireLayer;part.Exhaust=source.Exhaust;part.Finish=source.Finish;
        return part;
    }
    private V[] ClipPlane(V[] input,int plane,int sign)
    {
        Span<V> result=input.Length+2<=96?stackalloc V[input.Length+2]:new V[input.Length+2];
        int count=0;var a=input[input.Length-1];double da=PlaneDistance(a,plane)*sign;
        foreach(var b in input)
        {
            double db=PlaneDistance(b,plane)*sign;
            if((da>=-1e-7)!=(db>=-1e-7))result[count++]=a+(b-a)*(da/(da-db));
            if(db>=-1e-7)result[count++]=b;
            a=b;da=db;
        }
        var output=scratch?.Vertices(count)??new V[count];result.Slice(0,count).CopyTo(output);return output;
    }
    // Only Render uses this scratch arena; published frames own independent arrays.
    private GeometryScratch? scratch;
    private readonly GeometryScratch renderScratch=new();
    public bool ActorCullingEnabled {get;set;}=true; // diagnostic comparison, not a user setting
    public volatile bool DetailedLinework;

    private static int SurfaceColor(string material,V normal)
    {
        if(material=="heath")
        {
            double light=.86+.28*normal.Z-.42*normal.X+.31*normal.Y;
            int c=normal.Z>.982?0x72875C:normal.Z>.91?0x637757:0x766B55;
            return (int)((c>>16)*light)<<16 | (int)(((c>>8)&255)*light)<<8 | (int)((c&255)*light);
        }
        int baseColor=material switch
        {
            "pier"=>0x55758A,"tram"=>0xCE4E32,"viaduct"=>0x344759,"bridge"=>0xDDD9C4,"keel"=>0x25445B,"gantry"=>0xEDA533,
            "stronghold"=>0x253847,"motorpool"=>0x334858,"night"=>0x917F9E,"dock"=>0x384554,"quay"=>0x49566C,"tower"=>0x324C64,
            "canopy"=>0x28394C,"hangar"=>0x394E68,"cargo"=>0xC95C3F,"frost"=>0x268088,
            "slate"=>0x546577,"crate"=>0xD09343,"signal"=>0x304455,"light"=>0x73F4DA,
            _=>0x415964
        };
        if(material is "night" or "dock" or "light")return baseColor;
        double scale=normal.Z>.5?1.19:normal.Z<-.5?.57:normal.X>.5?.77:normal.Y<-.5?.89:1;
        int Shade(int value)=>Math.Min(255,(int)((value&255)*scale));
        return Shade(baseColor>>16)<<16|Shade(baseColor>>8)<<8|Shade(baseColor);
    }
    public V Position(double distance)
    {
        distance=Compat.Clamp(distance,0,RouteLength);
        for(int i=1;i<route.Length;i++)if(distance<=distances[i])return route[i-1]+(route[i]-route[i-1])*((distance-distances[i-1])/(distances[i]-distances[i-1]));
        return route[route.Length-1];
    }
    public Frame Render(double seconds,CameraPose? camera=null,CombatSnapshot? combat=null)
        =>OpaqueTiles.Cull(ProjectScene(seconds,camera,combat));

    internal Frame ProjectScene(double seconds,CameraPose? camera,CombatSnapshot? combat,DisplayProjection? display=null)
    {
        renderScratch.Reset();scratch=renderScratch;
        bool detailed=DetailedLinework;
        var faceMarks=linework[(detailed?2:0)+(combat?.Terminal.Index??0)];
        if(combat is {Score:true,Rounds:true,Bomb.Enabled:false,Paused:false})
            return SquadBoard.Draw(combat,Arena);
        if(combat is {Menu:>=0 and <6,Score:false,Paused:false})
        {
            var tiles=new List<ScreenPolygon>();var texts=new List<ScreenLabel>();
            Shop.Draw(tiles,texts,combat);
            return new(tiles,combat.PlayerEye,0,0){Labels=texts,Strokes=new()};
        }
        if(combat is {Calls.Open:true,Calls.Strike.Slot:>0,Paused:false,Score:false})
            return StrikeScreen.Render(plan.Value,combat);
        if(combat is {Field.Open:true,Paused:false,Score:false})
            return combat.Bomb.Enabled?plan.Value.Workshops(combat):CommandScreen.Render(plan.Value,combat,display);
        if(combat is {Dead:true,Rounds:true,SpectatorMode:2,DeathCamera:false,Paused:false})return RenderPlan(combat);
        double progress=Compat.Clamp(seconds/Duration,0,1),distance=progress*RouteLength;
        var eye=Position(distance);var forward=(Position(Math.Min(RouteLength,distance+110))-Position(Math.Max(0,distance-25))).Unit;
        if(camera is not null)
        {
            eye=camera.Value.Eye;
            forward=new V(Math.Sin(camera.Value.Yaw)*Math.Cos(camera.Value.Pitch),Math.Cos(camera.Value.Yaw)*Math.Cos(camera.Value.Pitch),Math.Sin(camera.Value.Pitch));
        }
        var right=new V(forward.Y,-forward.X,0); // Y-forward convention, screen right.
        right=right.Unit;var up=right.Cross(forward).Unit;
        if(camera is null)eye+=new V(0,0,Math.Sin(seconds*5)*.65);
        var polygons=display?.Faces??new List<ScreenPolygon>(Arena.Snow?4864:2560);int visibleFaces=0,visiblePatches=0;
        var labels=new List<ScreenLabel>();var strokes=new List<ScreenStroke>();
        double focal=combat is {Drive.Active:true,Drive.Zoom:>1}?720*combat.Drive.Zoom:
            combat?.Scoped==true?720/Math.Tan(combat.Fov*Math.PI/360):720;
        if(camera!=null&&combat is {ShakePercent:>0} impact&&
            (impact.Bursts.Length!=0||impact.Effects.Any(e=>e.Pulse)||impact.Slams.Length!=0||impact.Landing!=null||impact.Wrecks.Length!=0))
            CameraImpact.Sample(impact,eye,right).Apply(ref right,ref up,ref focal);
        var allowed=VisibleFaces(eye,out var pvs);
        static bool Burning(BaseView vehicle)=>vehicle.Unit!=0&&(vehicle.Hull*3<=Combat.HullCapacity(vehicle.Unit)||
            vehicle.BarrelPulse>0||vehicle.Pods.Left.Pulse>0||vehicle.Pods.Right.Pulse>0);
        List<HeatSpot>? flames=combat is {Cruiser:not null} or {Streams.Length:>0} or {Bursts.Length:>0} or {Slams.Length:>0}||
            combat!=null&&(combat.Wrecks.Any(w=>w.Age<2.8)||AirborneCargo(combat)||
            Burning(combat.Economy.Home)||Burning(combat.Economy.Rival)||combat.OtherVehicles.Any(Burning))?new(72):null;
        var lens=new RenderCone(eye,right,up,forward,focal);
        bool outdoor=!Arena.Demolition;
        int Tint(int color,double range)=>outdoor?Mist(color,range,Arena.Snow):color;
        Array.Clear(occupiedNodes);
        void Screen(int color,params V[] p)=>polygons.Add(new(p,color));
        Screen(DraftGeometry.Black,new(-800,-450,0),new(800,-450,0),new(800,450,0),new(-800,450,0));
        if(!Arena.Demolition)DrawHorizon(polygons,eye,right,up,forward,focal,display,Arena.Snow);
        void Project(Patch patch)
        {
            var delta=patch.Center-eye;
            if(patch.Normal.HasValue&&patch.StaticRadius>0&&
                (lens.Outside(patch.Center,patch.StaticRadius)||Occluded(patch.Center,patch.StaticRadius)))return;
            var p=ProjectPoints(patch.Points,eye,right,up,forward,focal,display);
            if(p.Length<3)return;
            double range=delta.Length;
            int tint=outdoor&&patch.FaceId<0?Mist(patch.Color,range,Arena.Snow,true):Tint(patch.Color,range);
            int layer=patch.FireLayer;
            if(patch.Exhaust is {} stroke)
            {
                V Point(V v)
                {
                    var q=v-eye;
                    double k=focal/Math.Max(1,q.Dot(forward));
                    return new(q.Dot(right)*k,q.Dot(up)*k,0);
                }
                if((stroke.Mouth-eye).Dot(forward)<2)return;
                layer=stroke.Add(flames??=new(28),Point(stroke.Mouth),Point(stroke.Tail),Point(stroke.Width));
                if(layer==0)return;
            }
            polygons.Add(new(p,tint,patch.FaceId){Opacity=patch.Opacity,Mirage=patch.Mirage,FireLayer=layer,Finish=patch.Finish});visiblePatches++;
            if(patch.Marks is not null)foreach(var mark in patch.Marks)
                if(detailed||mark.Spacing==0)DraftGeometry.ProjectMark(display,polygons,mark,eye,right,up,forward,focal,patch.FaceId,range,Tint(mark.Color,range));
        }
        PrepareOcclusion(eye,right,up,forward,focal,lens,allowed,display);
        PrepareShadows(eye,lens,allowed,combat?.Actors.Length??0);
        var actors=renderScratch.Leaves;
        if(scenery.Length!=0)SceneryDetails(actors,eye,lens,focal);
        if(combat is not null)
        {
            var weld=new RepairBeam(combat);
            fieldParts.Clear();
            foreach(var p in WorldArt.Field(this,combat,eye,right,up,focal,flames,renderScratch))
            {
                if(fieldParts.Count!=0&&fieldParts[0].FaceId!=p.FaceId)
                {
                    InsertModel(fieldParts,actors);
                    fieldParts.Clear();
                }
                if(weld.Tag!=0&&p.FaceId==weld.Tag)weld.Test(p);
                fieldParts.Add(p);
            }
            InsertModel(fieldParts,actors);
            foreach(var drop in combat.Drops)
            {
                var d=drop.Position-eye;
                if(d.Dot(d)>720*720||d.Dot(forward)<-39||lens.Outside(drop.Position-new V(0,0,30),124))continue;
                foreach(var p in WorldArt.Loot(drop,eye))Insert(root,p,actors);
            }
            if(combat.ShoulderView&&!combat.Dead&&!combat.Drive.Active)
            {
                var self=new ActorView(combat.Viewer,combat.PlayerEye,combat.PlayerTeam==Team.CT,combat.WalkPhase,0,false)
                {
                    Throw=combat.BeltGrenades.Hand,Working=combat.Tools.InHand,WorkPhase=combat.Time*5,
                    Engineer=combat.Tools.InHand&&combat.Tools.Choice!=1,Medic=combat.Tools.InHand&&combat.Tools.Choice==1,
                    RepairPoint=weld.Surface,
                    DressingPoint=combat.Tools.Choice==1?combat.Tools.Care?.Contact:null,
                    Kit=combat.Hidden?"knife":combat.Weapon.Id,Heading=combat.PlayerYaw,Speed=combat.MoveSpeed,
                    Paint=combat.Front.Paint,Attachments=combat.Modules,Launcher=combat.ArcMode,HandTransfer=combat.Shift,
                    Arm=combat.Arm,Carry=combat.Scoped?0:Math.Clamp(1-combat.Recoil*5,0,1),
                    Thrust=combat.Turbines.Burning,PodMask=combat.Turbines.Modules,
                    GunMotion=WeaponMotion.At(combat.Weapon,combat.Time,combat.Recoil),
                    Suit=combat.Bomb.Enabled?0:combat.Pilot.Suit,Veil=combat.Veil,EdgeKit=combat.EdgeKit,EdgeMotion=combat.EdgeMotion,LeftEdge=combat.LeftEdge,EdgeTime=combat.Time,Life=combat.Health
                };
                foreach(var part in Refraction.Draw(WorldArt.Soldier(self,eye,null,combat.Bomb.Enabled,scratch:renderScratch),self,combat.Time,eye))
                    Insert(root,part,actors);
            }
            int downed=0;
            foreach(var a in combat.Actors)if(a.Fall>0&&(a.Eye-eye).Length<440)downed++;
            visibleActors.Clear();
            foreach(var actor in combat.Actors)
            {
                // Allow for extended weapons and separated parts during a fall.
                var center=actor.Eye-new V(0,0,30);
                if(ActorCullingEnabled&&(lens.Outside(center,124)||Occluded(center,124)))continue;
                if(actor.Fall==0&&actor.CareGoal==null&&actor.Veil<=0&&HiddenByPanel(center-eye))continue;
                visibleActors.Add(actor);
            }
            BuildFormation(combat,eye,forward,focal,downed>6);
            for(int i=0;i<visibleActors.Count;i++)
            {
                var actor=visibleActors[i];
                if(actor.Fall>0)
                {
                    InsertModel((List<Patch>)formation[i],actors);
                    continue;
                }
                if(!combat.Bomb.Enabled&&actor.Veil<=0&&Math.Abs(actor.Eye.Z-RoadLevel(actor.Eye))<2.1&&
                    (actor.Eye-eye).Length<945)
                    WorldArt.Footprint(actor,eye,p=>Insert(root,p,actors));
                var body=formation[i];
                if(GroupModels&&actor.Veil<=0&&body is List<Patch> parts)InsertModel(parts,actors);
                else foreach(var patch in Refraction.Draw(body,actor,combat.Time,eye))
                    Insert(root,patch,actors);
            }
            int visibleSprays=0;
            for(int i=combat.Effects.Length-1;i>=0;i--)
            {
                var effect=combat.Effects[i];
                double age=combat.Time-effect.Time;
                if(effect.Pulse)
                {
                    if(age<.19&&(effect.Position-eye).Length<890)
                        foreach(var p in WorldArt.Capacitor(effect,age,eye))Insert(root,p,actors);
                }
                else if(effect.Blood)
                {
                    if(age>.43||visibleSprays>=10||(effect.Position-eye).Length>950)continue;
                    foreach(var p in WorldArt.Spray(effect,age,eye,visibleSprays++))Insert(root,p,actors);
                }
                else
                {
                    foreach(var mark in ImpactDrawing.Cross(effect))Insert(root,mark,actors);
                }
            }
        }
        void DrawNode(int n)
        {
            if(n<0)
            {
                int leaf=-n-1;if(leaf>0&&leaf<=pvs.Length*8&&(pvs[(leaf-1)>>3]&(1<<((leaf-1)&7)))==0)return;
                staticLeaves.TryGetValue(n,out var st);actors.TryGetValue(n,out var ac);
                if(st?.Count>0||ac?.Count>0)
                {
                    layers.Reset();
                    if(st!=null)layers.Add(st,eye,forward);
                    if(ac!=null)layers.Add(ac,eye,forward);
                    layers.Sort();
                    for(int i=0;i<layers.Count;i++)
                        foreach(var p in layers[i])Project(p);
                }
                return;
            }
            ref readonly var bounds=ref nodeBounds[n];
            if(!occupiedNodes[n]&&(lens.Outside(bounds)||Occluded(bounds.Center,bounds.Radius+4)))return;
            var node=nodes[n];bool front=PlaneDistance(eye,node[0])>=0;
            DrawNode(node[front?2:1]);
            for(int id=node[3];id<node[3]+node[4];id++)if(id<allowed.Length&&allowed[id]&&indexedFaces[id] is {} face)
            {
                if(face.Normal.Dot(eye-face.Points[0])<.01||lens.Outside(face.Center,face.Radius+5)||
                    Occluded(face.Center,face.Radius+5))continue;
                double faceDistance=(face.Center-eye).Length;
                double range=faceDistance-face.Reach;
                var outline=ProjectPoints(face.Points,eye,right,up,forward,focal,display);if(outline.Length<3)continue;
                visibleFaces++;
                polygons.Add(new(outline,Tint(surfaceColors[face.Id],range),face.Id));visiblePatches++;
                var art=surfaceArt[face.Id];
                if(art.Length!=0)
                {
                    double distance=faceDistance*(720/focal);
                    bool ground=outdoor&&materials[face.Texture]=="dock";
                    if(outdoor&&!ground&&distance<=face.PaintLimit)
                        distance/=Math.Sqrt(Math.Max(.11,face.Normal.Dot(eye-face.Center)/faceDistance));
                    if(distance<=face.PaintLimit)
                    foreach(ref readonly var layer in art.AsSpan())
                    {
                        if(ground)
                        {
                            // A ground face can span many streets, so use the
                            // actual mark rather than the centre of its leaf.
                            V delta=layer.Points[0]-eye;
                            double sq=delta.Dot(delta),reach=layer.Range*(focal/720);
                            if(layer.Range<ClipDepth&&(sq>reach*reach||sq*Math.Sqrt(sq)>reach*reach*eye.Z))continue;
                        }
                        else if(distance>layer.Range)continue;
                        var poly=ProjectPoints(layer.Points,eye,right,up,forward,focal,display);
                        if(poly.Length>=3)polygons.Add(new(poly,Tint(layer.Color,range),face.Id));
                    }
                }
                if(outdoor&&faceDistance>focal*3.1&&face.Radius*focal<faceDistance*22)continue;
                foreach(var mark in faceMarks[face.Id])
                    DraftGeometry.ProjectMark(display,polygons,mark,eye,right,up,forward,focal,face.Id,faceDistance,Tint(mark.Color,range));
            }
            DrawNode(node[front?1:2]);
        }
        DrawNode(root);
        if(Arena.Snow&&combat is {Paused:false}&&OpenToSnow(eye,combat.Walls))
            Winter.Snowfall(polygons,combat.Time,eye,right,up,forward,focal,display);
        if(camera is not null&&!HideInterface)
        {
            bool results=combat is {Career.Enabled:true,RoundResult.Length:>0,Menu:<0,Paused:false,Score:false};
            if(combat is {Watch.Playing:true,Paused:false})
            {
                if(combat.Watch.Vehicle==0)ViewModels.Draw(polygons,combat);
                LossHud.Draw(polygons,labels,combat);
            }
            else if(results)Suits.DrawService(polygons,labels,combat!);
            else if(combat is {Paused:false,Score:false,Dead:false}&&(combat.Tools.Open||combat.Wheel.Open))
            {
                if(!combat.ShoulderView)ViewModels.Draw(polygons,combat);
                if(combat.Wheel.Open)ToolHud.DrawWeapons(polygons,labels,combat);
                else ToolHud.DrawWheel(polygons,labels,combat);
                FieldMeters.Defense(polygons,labels,combat);
                SectorHud.Draw(polygons,labels,combat);
            }
            else if(combat is {Calls.Open:true,Paused:false,Score:false,Dead:false})
            {
                polygons.Add(new ScreenPolygon(new[]{new V(-800,-450,0),new V(800,-450,0),new V(800,450,0),new V(-800,450,0)},0x040D17){Opacity=123});
                CallHud.Draw(polygons,labels,combat);
            }
            else if(combat is not null)
            {
                if(!combat.Paused&&!combat.Score&&combat.Menu<0&&!combat.Dead&&!combat.Scoped)
                    plan.Value.Radar(polygons,combat,labels);
                bool sight=combat is {Paused:false,Score:false,Menu:<0,Dead:false,Calls.Single:true,Calls.Optic.Raise:>0};
                if(combat is {Paused:false,Score:false,Menu:<0,Dead:false,Calls.Open:false,Drive.Active:false})
                {
                    if(combat.BeltGrenades.Active)ThrowHud.Guide(polygons,combat,eye,forward,right,up,focal);
                    if(!combat.Scoped)ThrowHud.Danger(this,polygons,labels,combat,eye,right,forward);
                }
                if(!sight)GameDrawing.Draw(polygons,combat,labels,strokes,Arena,camera);
                if(combat is {Dead:true,Menu:<0,Paused:false,Score:false,Watch.Id:>0})
                    LossHud.Draw(polygons,labels,combat);
                if(!combat.Paused&&!combat.Score&&combat.Menu<0&&!combat.Dead&&!combat.Scoped&&
                    !combat.Hidden&&!combat.Calls.Open&&!combat.Bomb.Enabled&&combat.Field.Ping is {} destination)
                    Waypoint.InWorld(polygons,labels,combat,destination,eye,forward,right,up,focal);
                if(combat.Projects.Length>0&&!combat.Paused&&!combat.Score&&combat.Menu<0&&!combat.Dead&&!combat.Scoped&&
                    !combat.Hidden&&!combat.Calls.Open&&!combat.Calls.Seated&&!combat.Bomb.Enabled)
                    CrewTags.Draw(this,combat,eye,forward,right,up,focal,polygons,labels);
                AidHud.InWorld(this,combat,eye,forward,right,up,focal,polygons,labels);
                if(!combat.Tools.InHand&&!combat.BeltGrenades.Active&&!combat.Calls.Open&&!combat.Calls.Seated&&!combat.Calls.Single)InspectHud.Draw(this,combat,eye,forward,polygons,labels);
                if(!combat.Tools.InHand&&!combat.BeltGrenades.Active&&!combat.Network.StartsWith("P2")&&!combat.Bomb.Enabled&&!combat.Paused&&!combat.Score&&combat.Menu<0&&!combat.Dead&&!combat.Drive.Active)
                    CallHud.Draw(polygons,labels,combat);
                if(combat is {Paused:false,Score:false,Menu:<0,Calls.Open:false,Field.Open:false,Transmission:{} note})
                {
                    var east=combat.PlayerTeam==Team.CT&&!combat.Bomb.Enabled;
                    int tint=east?Banner.Machine:Banner.Human;
                    PortHud.Box(polygons,-755,31,415,96,0x0B1926);
                    PortHud.Box(polygons,-755,31,4,96,tint);
                    labels.Add(new(new V(-736,92,90),combat.Language.AdviserName(east)+"   /   "+note.Head,15,tint));
                    labels.Add(new(new V(-736,53,90),note.Text,20,0xF0F6FF));
                }
                if(combat is {Paused:false,Score:false,Menu:<0,Dead:false,Calls.Open:false,RocketHit.Until:>0})
                    RocketHud.Draw(polygons,labels,combat);
                if(combat is {Paused:false,Score:false,Menu:<0,Dead:false,Calls.Open:false}&&(combat.Incoming.Length!=0||combat.Pods.Length!=0||combat.Cruiser?.Mark!=null))
                    StrikeScreen.Warning(polygons,labels,combat);
            }
            if(combat is null||(!results&&!combat.Tools.Open&&!combat.Wheel.Open&&!combat.Tools.InHand&&!combat.BeltGrenades.Active&&!combat.Paused&&!combat.Score&&combat.Menu<0&&!combat.Dead&&!combat.Scoped&&!combat.Hidden&&!combat.Drive.Active&&!combat.Calls.Open))
            {
                double gap=4+Math.Min(16,(combat?.Spread??0)*540),outer=gap+8;
                void Reticle(int color,double w,double a,double b)
                {
                    Screen(color,new(-b,-w,0),new(-a,-w,0),new(-a,w,0),new(-b,w,0));
                    Screen(color,new(a,-w,0),new(b,-w,0),new(b,w,0),new(a,w,0));
                    Screen(color,new(-w,-b,0),new(w,-b,0),new(w,-a,0),new(-w,-a,0));
                    Screen(color,new(-w,a,0),new(w,a,0),new(w,b,0),new(-w,b,0));
                }
                Reticle(0x0C1824,2.4,gap-1,outer+1);
                Reticle(0x79FFE0,1.15,gap,outer);
                Screen(0xFFFFFF,new(-1,-1,0),new(1,-1,0),new(1,1,0),new(-1,1,0));
            }
        }
        return new(polygons,eye,visibleFaces,visiblePatches){Labels=labels,Strokes=strokes,Flames=flames};
    }
    internal bool HideInterface {get;set;}
    private Frame RenderPlan(CombatSnapshot combat)
    {
        var shapes=new List<ScreenPolygon>{new(new[]{new V(-800,-450,0),new V(800,-450,0),new V(800,450,0),new V(-800,450,0)},DraftGeometry.Black)};
        var labels=new List<ScreenLabel>();var strokes=new List<ScreenStroke>();
        // CAD draws all text and strokes after the filled polygons. Leave the
        // map fills behind an open dialog, and keep its annotations out of it.
        bool annotated=!combat.Score&&combat.Menu<0&&!combat.Paused;
        plan.Value.AddTo(shapes,labels,strokes,combat.Language);
        double annotationScale=Combat.InterfaceScale(combat.InterfaceSize);
        for(int i=0;i<labels.Count;i++)labels[i]=labels[i] with{Height=labels[i].Height*annotationScale};
        if(!annotated){labels.Clear();strokes.Clear();}
        V P(V p)=>plan.Value.Project(p);
        if(annotated)
        {
            if(combat.Bomb.Enabled&&combat.Bomb.Site<0)
                for(int i=0;i<2;i++)plan.Value.Highlight(shapes,BombSite.Area(i));
            else if(combat.Bomb.Enabled)plan.Value.Highlight(shapes,combat.Terminal);
            else foreach(var s in combat.Sectors)
            {
                var pt=P(s.Center);
                PortHud.Box(shapes,pt.X-14,pt.Y-14,28,28,PlanDrawing.SectorColor(s,combat.PlayerTeam==Team.CT));
                labels.Add(new(pt+new V(-6,-7,90),s.Name,18,0x101C2B));
            }
        }
        foreach(var actor in combat.Actors)
        {
            if(combat.Bomb.Enabled?actor.IsCt!=(combat.PlayerTeam==Team.CT):actor.IsCt!=combat.Economy.Home.East&&(actor.Veil>=.6||!combat.Seen(actor.Eye)))continue;
            var p=P(actor.Eye);bool alive=actor.Fall==0;
            if(alive)
            {
                var d=new V(Math.Sin(actor.Heading),Math.Cos(actor.Heading),0);var r=new V(d.Y,-d.X,0);
                int color=combat.TeamColorOutlines?Banner.Color(actor.IsCt):DraftGeometry.White;
                shapes.Add(new(new[]{p+d*7,p-d*4+r*4,p-d*4-r*4},color));
                if(annotated)
                {
                    // At team spawns several markers can share a line of text.
                    var pos=p+new V(9*annotationScale,3*annotationScale,90);
                    for(int slot=0;slot<=combat.Actors.Length*2;slot++)
                    {
                        double y=pos.Y+(slot%2==0?slot/2:-(slot+1)/2)*18*annotationScale;
                        if(y < -200||y>316)continue;
                        if(labels.Any(l=>l.Position.X<pos.X+46&&l.Position.X+l.Text.Length*l.Height>pos.X
                            &&l.Position.Y<y+16*annotationScale&&l.Position.Y+l.Height+2>y))continue;
                        if(slot!=0)strokes.Add(new(new[]{p,new V(pos.X-2,y+5,85)},Color:0x999999));
                        labels.Add(new(new(pos.X,y,90),$"{(actor.IsCt?"E":"W")}{actor.Id:00}",13*annotationScale,color));
                        break;
                    }
                }
            }
            else {DraftGeometry.AddLine(shapes,p-new V(3,3,0),p+new V(3,3,0),0x777777,1);DraftGeometry.AddLine(shapes,p-new V(-3,3,0),p+new V(-3,3,0),0x777777,1);}
        }
        if(combat.Bomb.Enabled)foreach(var sight in combat.Bomb.Sightings)
            MapIcons.Contact(shapes,P(sight.Position),sight,combat.Time,8);
        if(annotated&&combat.Bomb.Marker is {} marker)MapIcons.Charge(shapes,P(marker),combat.Bomb.State,combat.Time,1.35);
        if(annotated)labels.Add(new(new(-750,352,90),Arena.Title(combat.Language)+combat.Language.Pick(" / ПЛАН"," / SPECTATING"),24*annotationScale,DraftGeometry.White));
        GameDrawing.Draw(shapes,combat,labels,strokes,Arena);
        return new(shapes,new(),faces.Count,0){Labels=labels,Strokes=strokes};
    }
}
