using System.Diagnostics;
using System.Reflection;
namespace CadDustLab;

// Simulate the game's two independently owned display buffers. No DWG, native
// geometry allocation, editor event dispatch or screen refresh is timed here.
// This measures managed work, never presented FPS.
internal static class ManagedScale
{
    private delegate Frame Draw(Scene scene,double time,CameraPose? view,CombatSnapshot? state);
    private sealed class Buffer
    {
        internal readonly Draw Render;
        internal readonly Func<Frame,VectorBatch> Pack;
        internal Buffer()
        {
            // Bind once to the implementation IN THE DLL. Keep the rendering
            // pool internal, and don't compile a second engine into this check.
            var type=typeof(Scene).Assembly.GetType("CadDustLab.DisplayProjection",true)!;
            var target=Activator.CreateInstance(type,nonPublic:true)!;
            Render=type.GetMethod("Draw",BindingFlags.NonPublic|BindingFlags.Instance)!.CreateDelegate<Draw>(target);
            Pack=type.GetMethod("Pack",BindingFlags.NonPublic|BindingFlags.Instance)!.CreateDelegate<Func<Frame,VectorBatch>>(target);
        }
    }
    private readonly record struct Sample(double Time,double Logic,double Projection,double Packing,
        long SharedBytes,long PackBytes,int Faces,int Chunks,int Triangles,int G0,int G2)
    {
        internal double Work=>Logic+Projection+Packing;
    }
    internal static void Run(ScaleCase trial,string folder,Action<VectorBatch> validate)
    {
        if(trial.Tactics||trial.Live||trial.Phase=="foot"||!trial.HD)
            throw new ArgumentException("Managed world camera benchmark: use base, front, siege or late without a pixel size");
        Directory.CreateDirectory(folder);
        var scene=Scene.Load(trial.Snow?ArenaDefinition.Glacier:ArenaDefinition.Port);
        scene.DetailedLinework=false;
        var game=new Combat(scene,true);
        var player=new Player(scene);
        game.RestartRound(player);
        trial.Prepare(game,player,folder);
        var buffers=new[]{new Buffer(),new Buffer()};
        var result=new Sample[ScaleCase.Count];
        static double Ms(long a,long b)=>(b-a)*1000d/Stopwatch.Frequency;
        for(int i=0;i<ScaleCase.Warm+result.Length;i++)
        {
            int g0=GC.CollectionCount(0),g2=GC.CollectionCount(2);
            long startBytes=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
            game.Advance(player,default,ScaleCase.Step);
            var view=game.ViewPose(player);
            var world=game.ViewState();
            trial.Observe(i,ref view,ref world);
            long first=Stopwatch.GetTimestamp();
            var buffer=buffers[i%2];
            var frame=buffer.Render(scene,game.Time,view,world);
            long projected=Stopwatch.GetTimestamp(),packedFrom=GC.GetAllocatedBytesForCurrentThread();
            var batch=buffer.Pack(frame);
            long end=Stopwatch.GetTimestamp(),endBytes=GC.GetAllocatedBytesForCurrentThread();
            if(game.MatchComplete||!game.CanFight||batch.Chunks.Length==0)throw new InvalidOperationException("No valid battle frame");
            if(i==0||i==ScaleCase.Warm+result.Length-1)validate(batch);
            if(i<ScaleCase.Warm)continue;
            int triangles=0;
            foreach(var part in batch.Chunks)triangles+=part.Colors.Length;
            result[i-ScaleCase.Warm]=new(game.Time,Ms(start,first),Ms(first,projected),Ms(projected,end),
                packedFrom-startBytes,endBytes-packedFrom,frame.Polygons.Count,batch.Chunks.Length,triangles,
                GC.CollectionCount(0)-g0,GC.CollectionCount(2)-g2);
        }
        var times=result.Select(x=>x.Work).OrderBy(x=>x).ToArray();
        double Tail(double p)=>times[(int)Math.Ceiling(result.Length*p)-1];
        using var rows=new StreamWriter(Path.Combine(folder,"managed-intervals.tsv"));
        rows.WriteLine("time\twork\tlogic\tproject\tpack\tshared_bytes\tpack_bytes\tfaces\tchunks\ttriangles\tgc0\tgc2");
        foreach(var x in result)rows.WriteLine(FormattableString.Invariant($"{x.Time:F3}\t{x.Work:F4}\t{x.Logic:F4}\t{x.Projection:F4}\t{x.Packing:F4}\t{x.SharedBytes}\t{x.PackBytes}\t{x.Faces}\t{x.Chunks}\t{x.Triangles}\t{x.G0}\t{x.G2}"));
        string line=FormattableString.Invariant($"{trial.Arena}\t{trial.Phase}\t{trial.Size}\t{(trial.Journal?1:0)}\t{times.Length}\t{times.Average():F2}\t{Tail(.95):F2}\t{Tail(.99):F2}\t{result.Average(x=>x.Logic):F2}\t{result.Average(x=>x.Projection):F2}\t{result.Average(x=>x.Packing):F2}\t{result.Average(x=>x.SharedBytes)/1024:F1}\t{result.Average(x=>x.PackBytes)/1024:F1}\t{result.Average(x=>x.Faces):F0}\t{result.Average(x=>x.Triangles):F0}\t{result.Sum(x=>x.G0)}\t{result.Sum(x=>x.G2)}");
        File.WriteAllText(Path.Combine(folder,"managed-summary.tsv"),"map\tphase\tsize\tjournal\tframes\twork\tp95\tp99\tlogic\tproject\tpack\tshared_kib\tpack_kib\tfaces\ttriangles\tgc0\tgc2\n"+line+"\n");
        Console.WriteLine(line);
    }
}
