using System.Diagnostics;
using System.Drawing.Imaging;
using System.Security.Cryptography;

namespace CadDustLab;

// Time the same camera sweep twice, once in each quality mode. Keep the two
// consumers separate. Preparing a batch does not include nanoCAD UI time.
internal static class RenderProbe
{
    internal static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var timings=new StreamWriter(Path.Combine(folder,"stages.tsv"));
        using var faults=new StreamWriter(Path.Combine(folder,"faults.txt")){AutoFlush=true};
        using var golden=new StreamWriter(Path.Combine(folder,"frames.tsv"));
        timings.WriteLine("map\tdetail\tframe\tpolygons\ttick_ms\tproject_ms\tpack_ms\tpaint720_ms\tpaint1080_ms\ttick_bytes\tproject_bytes\tpack_bytes\tpaint720_bytes\tpaint1080_bytes\traster_ms\tcopy_ms\thud_ms\tstrokes\ttotal_polys\tcull_ms\ttriangles\tall_triangles\tbatches");
        golden.WriteLine("map\tdetail\tframe\traw\tgeometry\t720\t1080");
        // Odd dimensions exercise clipped bands and letterboxing as well as row boundaries.
        const int probeWidth=1365, probeHeight=775;
        var serial=new int[probeWidth*probeHeight];var split=new int[serial.Length];
        var raster=new BandRaster();
        using var small=new Target(1280,720);
        using var large=new Target(1920,1080);
        var display=new DisplayProjection();
        foreach(var name in new[]{"port","snow","falls","foundry"})
        {
            var def=name=="foundry"?ArenaDefinition.Foundry:name=="snow"?ArenaDefinition.Glacier:ArenaDefinition.Port;
            var scene=Scene.Load(def);
            foreach(bool quality in new[]{false,true})
            {
                scene.DetailedLinework=quality;
                var game=new Combat(scene,true);
                var player=new Player(scene);
                FrameTrial.Prepare(scene,game,player);
                if(def.Snow)player.Place(scene,scene.GroundNear(new V(78,366,64.03)),1.10);
                if(def.Demolition)player.Place(scene,scene.TerroristSpawns[0],Math.PI*.5);
                var start=player.Camera;
                const int total=90;
                for(int frame=-24;frame<total;frame++)
                {
                    long a=Now(),m0=Bytes();
                    game.Advance(player,default,FrameTrial.Step);
                    var snap=game.ViewState();
                    double t=frame*Math.Tau/total;
                    var pose=new CameraPose(start.Eye,start.Yaw+1.12*Math.Sin(t),-.07+.18*Math.Sin(t*2));
                    if(name=="falls"){pose=FrameTrial.FallCamera;snap=FrameTrial.Falls(snap,frame+24);}
                    long b=Now(),m1=Bytes();
                    var raw=display.Project(scene,game.Time,pose,snap);
                    long classified=Now();
                    var view=OpaqueTiles.Cull(raw);
                    long c=Now(),m2=Bytes();
                    VectorBatch? batch=null;
                    try{batch=VectorBatch.Build(view);}
                    catch(InvalidOperationException)
                    {
                        faults.WriteLine($"{name} detail={quality} frame={frame}");
                        foreach(var p in view.Polygons)
                        {
                            try{VectorBatch.Build(new(new(){p},view.Camera,0,0));}
                            catch(InvalidOperationException){faults.WriteLine($"{name} {quality} {frame} {p.FaceId} {p.Color:X} "+string.Join(" ",p.Points.Select(v=>FormattableString.Invariant($"{v.X:R},{v.Y:R}"))));}
                        }
                    }
                    long d=Now(),m3=Bytes();
                    small.Paint(view,quality);
                    long e=Now(),m4=Bytes();
                    large.Paint(view,quality);
                    long f=Now(),m5=Bytes();
                    if(frame<0)continue;
                    var key=$"{name}\t{(quality?1:0)}\t{frame}";
                    var full=VectorBatch.Build(raw);
                    timings.WriteLine(FormattableString.Invariant($"{key}\t{view.Polygons.Count}\t{Ms(b-a):F4}\t{Ms(c-b):F4}\t{Ms(d-c):F4}\t{Ms(e-d):F4}\t{Ms(f-e):F4}\t{m1-m0}\t{m2-m1}\t{m3-m2}\t{m4-m3}\t{m5-m4}\t{Ms(large.RasterEnd-e):F4}\t{Ms(large.CopyEnd-large.RasterEnd):F4}\t{Ms(f-large.CopyEnd):F4}\t{view.Strokes.Count}\t{raw.Polygons.Count}\t{Ms(c-classified):F4}\t{batch?.Chunks.Sum(c=>c.Colors.Length)}\t{full.Chunks.Sum(c=>c.Colors.Length)}\t{batch?.Chunks.Length}"));
                    bool sample=frame%30==0;
                    if(frame==0&&name!="falls")small.Save(Path.Combine(folder,$"{name}-{(quality?1:0)}.png"));
                    string pixel720=sample?small.Hash():"-",pixel1080=sample?large.Hash():"-";
                    golden.WriteLine($"{key}\t{Raw(raw)}\t{Signature(full)}\t{pixel720}\t{pixel1080}");
                    if(sample)
                    {
                        var owned=scene.ProjectScene(game.Time,pose,snap);
                        if(Raw(raw)!=Raw(owned))throw new InvalidOperationException($"Desktop/CAD geometry mismatch at {key}");
                        small.Paint(owned,quality);large.Paint(owned,quality);
                        if(pixel720!=small.Hash()||pixel1080!=large.Hash())throw new InvalidOperationException($"Owned vs reused pixels at {key}");
                        if(frame==0&&name=="foundry")large.Save(Path.Combine(folder,$"foundry-1080-{(quality?1:0)}.png"));
                        raster.Draw(view,serial,probeWidth,probeHeight,0,3.594f,probeWidth/1600f,quality,true);
                        raster.Draw(view,split,probeWidth,probeHeight,0,3.594f,probeWidth/1600f,quality);
                        if(!serial.AsSpan().SequenceEqual(split))throw new InvalidOperationException($"Band mismatch at {key}");
                        small.Paint(raw,quality);large.Paint(raw,quality);
                        if(pixel720!=small.Hash()||pixel1080!=large.Hash())throw new InvalidOperationException($"Coverage mismatch at {key}");
                    }
                }
                timings.Flush();golden.Flush();
            }
        }
        static long Now()=>Stopwatch.GetTimestamp();
        static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
        static double Ms(long v)=>v*1000d/Stopwatch.Frequency;
        if(faults.BaseStream.Length!=0)throw new InvalidOperationException("Failed CAD frames. See faults.txt");
    }
    internal static string Raw(Frame frame)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<int> item=stackalloc int[3];
        foreach(var p in frame.Polygons)
        {
            item[0]=p.FaceId;item[1]=p.Points.Length;item[2]=p.Color;
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(item));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(p.Points.AsSpan()));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    internal static string Signature(VectorBatch batch)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach(var chunk in batch.Chunks)
        {
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(chunk.Vertices.AsSpan()));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(chunk.Faces.AsSpan()));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(chunk.Colors.AsSpan()));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    internal sealed class Target(int width,int height):IDisposable
    {
        private readonly Bitmap buffer=new(width,height,PixelFormat.Format32bppPArgb);
        private readonly Canvas canvas=new();
        public void Save(string file)=>buffer.Save(file,ImageFormat.Png);
        private Graphics? graphics;
        public void Paint(Frame f,bool quality)
        {
            canvas.Resize(buffer.Size);
            graphics??=Graphics.FromImage(buffer);
            canvas.Paint(graphics,f,quality,null);graphics.Flush();
        }
        public long RasterEnd=>canvas.RasterEnd;
        public long CopyEnd=>canvas.CopyEnd;
        public string Hash()
        {
            using var png=new MemoryStream();buffer.Save(png,ImageFormat.Png);
            return Convert.ToHexString(SHA256.HashData(png.GetBuffer().AsSpan(0,(int)png.Length)));
        }
        public void Dispose(){canvas.Dispose();graphics?.Dispose();buffer.Dispose();}
    }
}
