using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.Json;

namespace CadDustLab;

// The simulation hands immutable, quantised samples to a bounded queue. No
// file access or serialisation on the nanoCAD editor / WinForms thread.
internal sealed class MatchJournal : IDisposable
{
    // Enough headroom for the accelerated replay test during thread-pool startup.
    private readonly BlockingCollection<object> rows=new(256);
    private readonly Task writer;
    private volatile bool failed;
    private int skipped;
    internal bool Failed=>failed;
    internal MatchJournal(string folder,string host,ArenaDefinition arena)
    {
        // This writer blocks between samples for the whole match. Do not
        // compete with rendering or other jobs on the shared thread pool.
        writer=Task.Factory.StartNew(()=>Write(folder,host,arena),System.Threading.CancellationToken.None,
            TaskCreationOptions.LongRunning,TaskScheduler.Default);
    }
    private void Write(string folder,string host,ArenaDefinition arena)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var id=DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N")[..6];
            using var file=new FileStream(Path.Combine(folder,id+".html"),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
            using var output=new StreamWriter(file,new UTF8Encoding(false));
            var assembly=typeof(Scene).Assembly;
            using var template=new StreamReader(assembly.GetManifestResourceStream("Intercept.review.html")!);
            using var map=assembly.GetManifestResourceStream(arena.PlanResource)!;
            using var plan=JsonDocument.Parse(map);
            var root=plan.RootElement;
            var world=new{host,version=assembly.GetName().Version?.ToString(3),rooms=Winter.ReadRooms(root),arena=arena.Name(UiLanguage.Russian),port=!arena.Demolition,bounds=root.GetProperty("bounds"),
                walls=root.GetProperty("walls").EnumerateArray().Where(a=>a.GetProperty("depth").GetInt32()==0).Select(a=>a.GetProperty("points")).ToArray()};
            output.WriteLine(template.ReadToEnd().Replace("/*WORLD*/",JsonSerializer.Serialize(world)));
            int count=0;
            foreach(var row in rows.GetConsumingEnumerable())
            {
                output.WriteLine("<script>frames.push("+JsonSerializer.Serialize(row)+")</script>");
                if(++count==1||count%4==0)output.Flush();
            }
            output.WriteLine("<script>lost="+skipped+"</script></body></html>");
        }
        catch(Exception){failed=true;} // Optional telemetry cannot bring down the editor.
    }
    internal void Push(object row)
    {
        if(!failed&&!rows.TryAdd(row))skipped++;
    }
    internal bool WaitForWrite(int timeoutMs)=>writer.Wait(timeoutMs)&&!failed;
    public void Dispose()
    {
        rows.CompleteAdding();
        WaitForWrite(600);
    }
}
public sealed partial class Combat
{
    private MatchJournal? journal;
    private string? reviewHost,reviewFolder;
    private double nextReview,startReview,frameTotal,slowest;
    private int frames,lateFrames;
    // Tenths of a millisecond, bounded even if simulation time is stopped.
    // On overflow preserve totals and omit the percentile for this interval.
    private readonly int[] intervalTicks=new int[128];
    private readonly List<MossMark> mossLog=new(8);
    private readonly List<string> reportEvents=new(12);
    private readonly List<int[]> aidLog=new(4);
    private readonly List<int[]> recruits=new(4);
    // Each event is [patient, side, helper, delayMs]. Negative helper IDs
    // distinguish a new recoverable loss (-1) from a final loss (-2).
    private void LogLoss(int id,bool east,LossKind loss)
    {
        if(reviewHost!=null&&Progression)aidLog.Add(new[]{id,east?-1:1,loss==LossKind.Ordinary?-1:-2,0});
    }
    private void LogReturn(int id,int helper,bool east,double delay)
    {
        if(reviewHost==null)return;
        aidLog.Add(new[]{id,east?-1:1,helper,(int)Math.Round(delay*1000)});
        JournalEvent($"Помощь  #{helper} → #{id}  ·  {delay:0.0} с");
    }
    private List<int[]>? AidMarkers()
    {
        if(!Progression)return null;
        List<int[]>? result=null;
        void Status(Bot? b)
        {
            if(HelpWindow(b)<=0)return;
            var a=ViewAid(b);
            (result??=new()).Add(new[]{b?.Id??0,a.Helper,(int)Math.Ceiling(a.Seconds*10),(int)Math.Round(a.Progress*100)});
        }
        if(Dead)Status(null);
        foreach(var b in Bots)if(!b.Alive)Status(b);
        return result;
    }

    public void RecordMatches(string host,string? folder=null)
    {
        reviewHost=host;reviewFolder=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Intercept","Replays");
    }
    public void EndRecording()
    {
        if(journal!=null)
        {
            SampleReview(force:true);
            journal.Dispose();journal=null;
        }
        ClearHeatSample();mossLog.Clear();reportEvents.Clear();aidLog.Clear();recruits.Clear();
        frames=lateFrames=0;slowest=frameTotal=0;
    }
    private void ClearHeatSample()=>heatSamples=heatHits=heatGroups=heatPeak=heatLoss=heatShields=0;
    public void Presented(double seconds)
    {
        if(reviewHost==null||IsGuest||seconds<=0||!double.IsFinite(seconds))return;
        frameTotal+=seconds;slowest=Math.Max(slowest,seconds);
        if(seconds>1d/30)lateFrames++;
        if(frames<intervalTicks.Length)intervalTicks[frames]=(int)Math.Min(int.MaxValue,Math.Round(seconds*10000));
        frames++;
    }
    private void JournalEvent(string text)
    {
        if(reviewHost!=null&&reportEvents.Count<80)reportEvents.Add(text);
    }
    private void SampleReview(bool force=false)
    {
        if(reviewHost==null||IsGuest||journal?.Failed==true)return;
        if(journal==null)
        {
            startReview=Time;nextReview=Time;
            journal=new MatchJournal(reviewFolder!,reviewHost,scene.Arena);
        }
        if(!force&&Time<nextReview)return;
        nextReview=Time+.25;
        static int Q(double n)=>(int)Math.Round(n);
        int[] Unit(Base b,bool local,bool driving)=>new[]{b.Unit,Q(b.Position.X),Q(b.Position.Y),Q(b.Position.Z),b.Hull,
            local&&driving?-1:b.Driver?.Id??0,b.Integrity,b.Tower,b.Mask,b.Generator,Q(b.Power),b.Order,b.Module,
            (int)TravelStatus(b),b.Pickup?.Id??0,Q(b.Log.Empty*100),Q(b.Log.Delayed*100),
            Q(b.Log.Traffic*100),b.Log.Bypasses,Q(b.Log.Shield*100),Q(b.Log.OnSite*100),Q(b.Log.Crewed*100),
            Q(b.Destination.X),Q(b.Destination.Y),b.AirUntil>Time?1:0,b.Design,b.Serial,b.Autonomous?1:0,Q(b.Log.Automatic*100)};
        int[][] Others(Base selected)=>selected.Vehicles.Where(v=>v!=selected).Select(v=>Unit(v,false,false)).ToArray();
        int[] Actor(Bot b)=>new[]{b.Id,b.IsCt?-1:1,Q(b.Eye.X),Q(b.Eye.Y),Q(b.Eye.Z),b.Alive||b.Pilot?Q(b.Health):0,b.Kills,
            b.Deaths,b.Wallet,b.Pilot?6:b==seat?8:EnRoute(b)?5:OnSite(b)?4:Posted(b)?9:b.Priority.HasValue?b.Defend?3:2:b.TargetId!=0?1:0,
            Q(b.Goal.X),Q(b.Goal.Y),b.TargetId,b.Role,b.Claim,b.Rank,b.Template,(int)SpecialtyOf(b)};
        int Wrecks(Base team)=>salvage.Count(v=>v.East==(team.HQ==BaseFor(true).HQ));
        string view=reviewHost=="Benchmark"?"bench":MapOpen?"map":MenuOpen||score?"menu":Dead?"down":Driving?"drive":"foot";
        // Keep five horizontal samples of the most populated pulse in this
        // slice. They represent individual paths, never a filled area over cover.
        int[] HeatPaths()
        {
            var xy=new int[12];
            void Set(int i,V point){xy[i*2]=Q(point.X);xy[i*2+1]=Q(point.Y);}
            Set(0,reviewJet.Origin); Set(1,reviewJet.End(19)); Set(2,reviewJet.End(1));
            Set(3,reviewJet.End(0)); Set(4,reviewJet.End(4)); Set(5,reviewJet.End(28));
            return xy;
        }
        var row=new{
            t=Math.Round(Time-startReview,3),round=RoundNumber,team=Side,auto=autoEconomy,
            fps=frames>0?Q(frames/frameTotal):0,slow=Q(slowest*1000),late=lateFrames,frames,
            perf=new{view,ms=Math.Round(frameTotal*1000,3),
                ticks=frames<=intervalTicks.Length?intervalTicks.AsSpan(0,frames).ToArray():null,
                heap=Math.Round(GC.GetTotalMemory(false)/1048576d,1),
                trails=trails.Count+mossBolts.Count+streams.Count,effects=effects.Count+mossSplashes.Count,wrecks=Demolition?0:Wrecks(home)+Wrecks(rival),
                remnants=debris.Count(VisibleRemnant)},
            player=new[]{0,Side,Q(lastEye.X),Q(lastEye.Y),Q(lastEye.Z),Health,Kills,Deaths,Demolition?Money:xp,Driving?6:8,0,0,0,0,-1,0,0,(int)(Infiltrator?Specialty.Prism:Specialty.Commander)},
            bots=Bots.Select(Actor).ToArray(),active=CanFight,
            garage=Demolition?null:new{pilots=home.HQ.AutoCrew,engineers=home.HQ.Engineers,
                seat=awaitingSeat?.Unit??0,queue=home.HQ.Queue.Select(b=>new{b.Unit,delivery=b.Seat.ToString()}).ToArray()},
            projects=Demolition?null:Bots.Where(b=>b.Alive&&(b.Id==builder||b.Project!=null)).Select(b=>new{
                id=b.Id,side=b.IsCt?-1:1,site=b.Project?.Slot??-1,kind=b.Project?.Kind.ToString()??"Factory",
                source=b.Id==builder?(autoPlant?"hq":"player"):b.Project?.Directed==true?"player":"auto",
                level=b.Project?.Level??1,
                x=Q(JobTarget(b.Project?.Kind??Purchase.Transit,b.Project?.Slot??0,b.IsCt).X),
                y=Q(JobTarget(b.Project?.Kind??Purchase.Transit,b.Project?.Slot??0,b.IsCt).Y),
                progress=b.Id==builder?Q(building*20):Q(b.WorkTime*100/AssemblyTime)}).ToArray(),
            tasks=Bots.Where(b=>b.Tasks.Count>0&&!b.Enemy).Select(b=>new{i=b.Id,
                route=b.Tasks.Select(t=>new[]{Q(t.Point.X),Q(t.Point.Y),t.Hold?1:0}).ToArray()}).ToArray(),
            units=new[]{Unit(BaseFor(false),Side>0,Driving),Unit(BaseFor(true),Side<0,Driving)},
            other=Demolition?null:new[]{Others(BaseFor(false)),Others(BaseFor(true))},
            funds=Side>0?new[]{TeamCredits,enemyCredits}:new[]{enemyCredits,TeamCredits},
            sites=Demolition?Array.Empty<int[]>():sectors.Select(s=>new[]{Q(s.Center.X),Q(s.Center.Y),s.Owner,s.Hull,s.Contested?1:0}).ToArray(),
            nodes=Demolition?Array.Empty<int[]>():grid.Select(x=>new[]{Q(x.Point.X),Q(x.Point.Y),x.Owner,x.Tier}).ToArray(),
            orders=Demolition?Bots.Where(b=>b.Alive).Select(b=>new{b.Id,job=b.Duty.ToString(),site=b.AssignedSite,
                changed=Math.Round(b.LastOrder-startReview,3),quick=b.RunningBlade,armor=b.Vest,kit=b.WeaponId}).ToArray():null,
            intel=Demolition?new{matchSeed,alertSite,report=armed>=0?"Planted":reportState.ToString(),carrier=armed>=0?-1:carrier,placed=armed}:null,
            heat=heatSamples==0?null:new{samples=heatSamples,hits=heatHits,groups=heatGroups,peak=heatPeak,loss=heatLoss,shields=heatShields,
                paths=HeatPaths(),contacts=reviewJet.Contacts.Select(p=>new[]{Q(p.X),Q(p.Y)}).ToArray()},
            moss=mossLog.Count==0?null:mossLog.Select(m=>new{
                id=m.Shot,src=m.Source,side=m.Side,at=Math.Round(m.Time-startReview,5),ms=Q(m.Flight*1000),
                x=Math.Round(m.Point.X,3),y=Math.Round(m.Point.Y,3),z=Math.Round(m.Point.Z,3),
                kind=m.Kind.ToString(),target=m.Target,hp=(int)Math.Ceiling(m.Before),left=(int)Math.Ceiling(m.After),guard=m.GuardBefore,rest=m.GuardAfter
            }).ToArray(),
            aidLog=aidLog.Count==0?null:aidLog.ToArray(),care=AidMarkers(),joins=recruits.Count==0?null:recruits.ToArray(),
            objective=Demolition?armed:-1,items=drops.Count,events=reportEvents.ToArray(),result=RoundResult
        };
        journal.Push(row);recruits.Clear();aidLog.Clear();ClearHeatSample();mossLog.Clear();reportEvents.Clear();frames=lateFrames=0;frameTotal=slowest=0;
    }
}
