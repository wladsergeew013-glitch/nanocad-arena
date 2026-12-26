using System.Diagnostics;
using System.Globalization;
namespace CadDustLab;

// A frame interval ends after the real DIB copy. Keep the 120 Hz ceiling,
// the journal and the message pump. Exclude loading and file export.
internal sealed class ScaleMeter(ScaleCase trial)
{
    internal readonly ScaleCase Trial=trial;
    private readonly record struct Sample(double Time,double Interval,double Logic,double Projection,
        double Raster,double Overlay,double Copy,long Alloc,int Bots,int Alive,int Objects,int Faces,int G0,int G2);
    private readonly List<Sample> samples=new(trial.Live?trial.DurationMs/8:ScaleCase.Count);
    private long previousEnd,beforeBytes;
    private int bots,alive,objects,gen0,gen2;
    private double time,elapsed;
    private bool finished;
    internal bool Complete=>Trial.Live?elapsed>=Trial.DurationMs||finished:samples.Count==ScaleCase.Count;
    internal void Begin()
    {
        beforeBytes=GC.GetAllocatedBytesForCurrentThread();
        gen0=GC.CollectionCount(0);gen2=GC.CollectionCount(2);
    }
    internal void World(Combat g,CombatSnapshot world)
    {
        time=world.Time;bots=g.Bots.Count;alive=0;
        foreach(var b in g.Bots)if(b.Alive||b.Pilot)alive++;
        objects=world.Effects.Length+world.Trails.Length+world.Drops.Length+world.Debris.Length+world.Wrecks.Length;
        finished=g.MatchComplete;
        if(finished&&!Trial.Live||Trial.Tactics!=world.Field.Open)throw new InvalidOperationException("Sample scene changed unexpectedly");
    }
    internal void End(int frame,int faces,long start,long projectedFrom,long paint,long rasterEnd,long copy,long finish)
    {
        static double Ms(long t)=>t*1000d/Stopwatch.Frequency;
        if(frame>ScaleCase.Warm)
        {
            if(finish<copy||copy<rasterEnd||rasterEnd<paint||paint<projectedFrom||projectedFrom<start||start<previousEnd)
                throw new InvalidOperationException("Incomplete presentation");
            elapsed+=Ms(finish-previousEnd);
            samples.Add(new(time,Ms(finish-previousEnd),Ms(projectedFrom-start),Ms(paint-projectedFrom),
                Ms(rasterEnd-paint),Ms(copy-rasterEnd),Ms(finish-copy),GC.GetAllocatedBytesForCurrentThread()-beforeBytes,
                bots,alive,objects,faces,GC.CollectionCount(0)-gen0,GC.CollectionCount(2)-gen2));
        }
        previousEnd=finish;
    }
    private Frame? liveFrame;
    internal void Finish(Frame frame)=>liveFrame=frame;
    internal void Export(string folder)
    {
        int count=samples.Count;
        if(!Complete||count<ScaleCase.Count)throw new InvalidOperationException($"Only {count} completed frames");
        using var rows=new StreamWriter(Path.Combine(folder,"intervals.tsv"));
        rows.WriteLine("time\tms\tlogic\tproject\traster\toverlay\tcopy\tbytes\tbots\talive\tobjects\tfaces\tgc0\tgc2");
        foreach(var v in samples)
            rows.WriteLine(FormattableString.Invariant($"{v.Time:F3}\t{v.Interval:F4}\t{v.Logic:F4}\t{v.Projection:F4}\t{v.Raster:F4}\t{v.Overlay:F4}\t{v.Copy:F4}\t{v.Alloc}\t{v.Bots}\t{v.Alive}\t{v.Objects}\t{v.Faces}\t{v.G0}\t{v.G2}"));
        using var target=new RenderProbe.Target(960,540);
        target.Paint(liveFrame??throw new InvalidOperationException("Missing live frame"),false);
        target.Save(Path.Combine(folder,"scene.png"));
        var durations=samples.Select(v=>v.Interval).OrderBy(n=>n).ToArray();
        double Tail(double p)=>durations[(int)Math.Ceiling(p*count)-1];
        var summary=FormattableString.Invariant($"{Trial.Arena}\t{Trial.Phase}\t{Trial.Size}\t{(Trial.HD?1080:720)}\t{(Trial.Journal?1:0)}\t{count}\t{1000/durations.Average():F2}\t{Tail(.95):F2}\t{Tail(.99):F2}\t{durations.Count(d=>d>1000d/30)}\t{samples.Average(v=>v.Logic):F2}\t{samples.Average(v=>v.Projection):F2}\t{samples.Average(v=>v.Raster):F2}\t{samples.Average(v=>v.Overlay+v.Copy):F2}\t{samples.Average(v=>v.Alloc)/1024:F1}\t{samples.Average(v=>v.Faces):F0}\t{samples.Min(v=>v.Bots)}\t{samples.Max(v=>v.Bots)}\t{samples.Sum(v=>v.G0)}\t{samples.Sum(v=>v.G2)}");
        File.WriteAllText(Path.Combine(folder,"summary.tsv"),
            "map\tphase\tsize\tpixels\tjournal\tframes\tfps\tp95\tp99\tlate\tlogic\tproject\traster\tpresent\talloc_kib\tfaces\tminBots\tmaxBots\tgc0\tgc2\n"+summary+"\n");
    }
}
