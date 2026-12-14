using System.Net.Http;

namespace CadDustLab;

internal enum UpdatePhase { Idle, Checking, Current, Available, Downloading, Building, Installed, Offline, Failed, Reset }

internal sealed record UpdateState(UpdatePhase Phase,Updates.Release? Release=null,long Bytes=0,long Total=0)
{
    internal bool Busy=>Phase is UpdatePhase.Checking or UpdatePhase.Downloading or UpdatePhase.Building;
    internal bool Installing=>Phase is UpdatePhase.Downloading or UpdatePhase.Building;
}

// The UI dispatches commands on the game thread. The worker publishes immutable snapshots.
internal sealed class UpdateFeed
{
    private readonly HttpClient client;
    private readonly string directory,modeFile,activeFile;
    private volatile UpdateState state=new(UpdatePhase.Idle);
    private CancellationTokenSource? cancellation;
    private bool finished;
    private readonly object sync=new();
    internal UpdateState State=>state;
    internal bool Automatic {get;private set;}
    internal bool Build {get;private set;}
    internal bool CanReset=>File.Exists(activeFile);
    internal Task Pending {get;private set;}=Task.CompletedTask;

    internal UpdateFeed(HttpClient http,string dir)
    {
        client=http;
        directory=dir;
        modeFile=Path.Combine(dir,"mode.txt");
        activeFile=Path.Combine(dir,"active.txt");
        string mode=Access.Read(modeFile);
        Automatic=mode is not ("off" or "manual-build");
        Build=mode is "build" or "manual-build";
    }

    internal void Match(bool complete)
    {
        if(complete&&!finished)Check();
        finished=complete;
    }

    internal void Configure(bool automatic,bool build)
    {
        if(state.Installing)return;
        try
        {
            Access.Save(modeFile,automatic?(build?"build":"notify"):(build?"manual-build":"off"));
            Automatic=automatic;
            Build=build;
            if(!automatic&&state.Phase==UpdatePhase.Checking)
            {
                lock(sync)
                {
                    cancellation?.Cancel();
                    state=new(UpdatePhase.Idle);
                }
            }
            if(automatic&&state.Phase==UpdatePhase.Idle)Check();
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){state=new(UpdatePhase.Failed);}
    }

    internal void Reset()
    {
        if(state.Busy)return;
        try
        {
            File.Delete(activeFile);
            Configure(false,Build);
            if(!Automatic)state=new(UpdatePhase.Reset);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){state=new(UpdatePhase.Failed);}
    }

    internal void Check(bool manual=false)
    {
        if((!Automatic&&!manual)||state.Busy||state.Phase is UpdatePhase.Installed or UpdatePhase.Reset)return;
        Run(null);
    }

    internal void Download()
    {
        if(state is {Phase:UpdatePhase.Available,Release:{} offer})Run(offer);
    }

    private void Run(Updates.Release? offer)
    {
        cancellation?.Dispose();
        cancellation=new CancellationTokenSource(TimeSpan.FromMinutes(8));
        var stop=cancellation.Token;
        bool build=Build;
        state=new(offer==null?UpdatePhase.Checking:UpdatePhase.Downloading,offer);
        Pending=Task.Run(async ()=>{
            UpdateState result;
            try
            {
                if(offer==null)
                {
                    var remote=await Updates.Probe(client,stop);
                    result=new(Updates.IsCurrent(remote)?UpdatePhase.Current:UpdatePhase.Available,remote);
                }
                else
                {
                    await Updates.Install(build,stop,client,directory,offer,(n,total)=>
                        state=new(n<0?UpdatePhase.Building:UpdatePhase.Downloading,offer,n,total));
                    result=new(UpdatePhase.Installed,offer);
                }
            }
            catch(Exception e)
            {
                result=new(e is HttpRequestException or OperationCanceledException?UpdatePhase.Offline:UpdatePhase.Failed);
                try { Access.Save(Path.Combine(directory,"status.txt"),e.Message); }
                catch(Exception logError) when(logError is IOException or UnauthorizedAccessException){}
            }
            lock(sync)
            {
                if(!stop.IsCancellationRequested||state.Installing)state=result;
            }
        });
    }
}
