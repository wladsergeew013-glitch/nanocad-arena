using System.Diagnostics;
using System.Net.Http;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;

namespace CadDustLab;

internal static class Updates
{
    internal sealed record Release(long Number,string Commit,string Windows,string Linux,string Source,string Token)
    {
        internal string Digest=>OperatingSystem.IsWindows()?Windows:Linux;
    }
    private const string Channel="https://github.com/"+Access.Repo+"/releases/download/desktop-current/";
    private static readonly string Exe=OperatingSystem.IsWindows()?"InterceptDemo.exe":"Intercept";
    private static readonly string Dir=Path.Combine(Access.Root,"updates",OperatingSystem.IsWindows()?"win-x64":"linux-x64");
    private static readonly string Active=Path.Combine(Dir,"active.txt");
    private static readonly string Status=Path.Combine(Dir,"status.txt");
    internal static readonly long Current=long.Parse(Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x=>x.Key=="DesktopBuild").Value!);
    internal static readonly string Version=Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    private static readonly string? Revision=Assembly.GetExecutingAssembly()
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+').Last();
    internal static bool IsCurrent(Release release)=>release.Number<=Current||release.Commit==Revision;
    internal static readonly UpdateFeed Feed=new(Access.Http,Dir);
    internal static bool OpenAtStartup {get;private set;}
    private static string Binary(Release r)=>Path.Combine(Dir,r.Digest,Exe);
    private static bool Hex(string value,int length)=>value.Length==length&&value.All(char.IsAsciiHexDigit);

    internal static Release? Parse(string token)
    {
        var p=token.Split('.');
        if(p.Length!=7||p[0]!="ICU1"||!long.TryParse(p[1],out var number)||number<=0||
            !Hex(p[2],40)||!Hex(p[3],64)||!Hex(p[4],64)||!Hex(p[5],64)||
            !Access.Verify("update",token[..token.LastIndexOf('.')],p[6]))return null;
        return new(number,p[2],p[3],p[4],p[5],token);
    }

    internal static bool Matches(string path,string hash)
    {
        if(!File.Exists(path))return false;
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).Equals(hash,StringComparison.OrdinalIgnoreCase);
    }

    private static void Log(string text)
    {
        try{Access.Save(Status,DateTime.Now.ToString("g")+" • "+text);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){Console.Error.WriteLine(e.Message);}
    }

    internal static bool Start(bool showPanel)
    {
        // The original executable stays usable even if an update is interrupted.
        var installed=Parse(Access.Read(Active));
        try
        {
            if(installed!=null&&!IsCurrent(installed))
            {
                string path=Binary(installed);
                if(Matches(path,installed.Digest))
                {
                    var start=new ProcessStartInfo(path){UseShellExecute=false};
                    if(showPanel)start.ArgumentList.Add("--settings");
                    using var child=Process.Start(start);
                    if(child!=null)return true;
                }
                Log("Установленное обновление повреждено. Запущена исходная версия.");
            }
        }
        catch(Exception e){Log("Ошибка запуска обновления. "+e.Message);}
        OpenAtStartup=showPanel;
        Feed.Check();
        return false;
    }

    internal static string CheckNow(bool build)
    {
        if(!build)
        {
            var remote=Task.Run(()=>Probe(Access.Http,CancellationToken.None)).GetAwaiter().GetResult();
            return IsCurrent(remote)?"Версия актуальна":$"Доступна сборка {remote.Number}";
        }
        using var limit=new CancellationTokenSource(TimeSpan.FromMinutes(8));
        return Task.Run(()=>Install(true,limit.Token,Access.Http,Dir)).GetAwaiter().GetResult();
    }

    // GitHub switches the stable release aliases one at a time. A transient
    // missing alias or broken connection is retryable. Invalid data never is.
    private static async Task<T> ReadChannel<T>(Func<Task<T>> read,CancellationToken stop)
    {
        for(int attempt=0;;attempt++)
        {
            stop.ThrowIfCancellationRequested();
            try{return await read();}
            catch(HttpRequestException ex) when(attempt<2&&
                (ex.StatusCode==null||(int)ex.StatusCode is 404 or 408 or 500 or 502 or 503 or 504)){}
            catch(HttpIOException) when(attempt<2){}
            catch(OperationCanceledException) when(attempt<2&&!stop.IsCancellationRequested){}
            await Task.Delay(attempt==0?600:1800,stop);
        }
    }

    internal static async Task<Release> Probe(HttpClient client,CancellationToken stop)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        string text=await ReadChannel(()=>client.GetStringAsync(Channel+"desktop.txt",deadline.Token),deadline.Token);
        return Parse(text.Trim())??throw new InvalidDataException("Неверная подпись выпуска.");
    }

    private static async Task Fetch(HttpClient client,string name,string path,string hash,CancellationToken stop,Action<long,long>? progress)
    {
        // Only the private staging file is writable. A retry restarts at zero,
        // never appends to a truncated download or touches the running version.
        await using(var target=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            byte[] buf=new byte[81920];
            await ReadChannel(async ()=>
            {
                target.SetLength(0);target.Position=0;
                progress?.Invoke(0,0);
                using var response=await client.GetAsync(Channel+name+"?sha256="+hash,
                    HttpCompletionOption.ResponseHeadersRead,stop);
                response.EnsureSuccessStatusCode();
                long? total=response.Content.Headers.ContentLength;
                await using var source=await response.Content.ReadAsStreamAsync(stop);
                for(int n;(n=await source.ReadAsync(buf,stop))>0;)
                {
                    if(target.Length+n>150_000_000)throw new InvalidDataException("Слишком большой файл.");
                    await target.WriteAsync(buf.AsMemory(0,n),stop);
                    progress?.Invoke(target.Length,total??0);
                }
                if(total!=null&&target.Length<total)
                    throw new HttpRequestException("Загрузка прервалась.");
                return target.Length;
            },stop);
        }
        if(!Matches(path,hash))throw new InvalidDataException("Не совпадает SHA-256. Повторите проверку позже.");
    }

    private static async Task Build(HttpClient client,Release release,string temp,string target,CancellationToken stop,Action<long,long>? progress)
    {
        string archive=Path.Combine(temp,"source.zip");
        await Fetch(client,"source.zip",archive,release.Source,stop,progress);
        progress?.Invoke(-1,0);
        string src=Path.Combine(temp,"src");
        ZipFile.ExtractToDirectory(archive,src);
        File.WriteAllText(Path.Combine(src,"global.json"),"""{"sdk":{"version":"10.0.203","rollForward":"disable"}}""");
        string project=OperatingSystem.IsWindows()?"InterceptDemo":"InterceptLinux";
        var cmd=new ProcessStartInfo("dotnet"){WorkingDirectory=src,UseShellExecute=false,
            RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
        foreach(string arg in new[]{"publish",project+"/"+project+".csproj","-c","Release","-o",Path.Combine(temp,"out"),
            "-p:DesktopBuild="+release.Number,"-p:EnableWindowsTargeting=true","-p:UseSharedCompilation=false","-p:EnableSourceControlManagerQueries=false","-p:IncludeSourceRevisionInInformationalVersion=false"})
            cmd.ArgumentList.Add(arg);
        using var process=Process.Start(cmd)!;
        var stdout=process.StandardOutput.ReadToEndAsync();
        var stderr=process.StandardError.ReadToEndAsync();
        using var reg=stop.Register(()=>{try{process.Kill(entireProcessTree:true);}catch(InvalidOperationException){}});
        await process.WaitForExitAsync();
        string log=await stdout+"\n"+await stderr;
        stop.ThrowIfCancellationRequested();
        Access.Save(Path.Combine(Dir,"build.log"),log);
        if(process.ExitCode!=0)throw new InvalidOperationException("Ошибка сборки. См. build.log.");
        string binary=Path.Combine(temp,"out",Exe);
        if(!Matches(binary,release.Digest))throw new InvalidDataException("Результат сборки отличается от выпуска.");
        File.Move(binary,target);
    }

    internal static async Task<string> Install(bool build,CancellationToken stop,HttpClient client,string dir,Release? offer=null,Action<long,long>? progress=null)
    {
        string active=Path.Combine(dir,"active.txt");
        string PathFor(Release r)=>Path.Combine(dir,r.Digest,Exe);
        Directory.CreateDirectory(dir);
        using var gate=new FileStream(Path.Combine(dir,"update.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var release=await Probe(client,stop);
        if(offer!=null&&release!=offer)throw new InvalidDataException("Состав выпуска изменился.");
        var installed=Parse(Access.Read(active));
        if(IsCurrent(release)||installed!=null&&(installed.Number>release.Number||
            installed.Number==release.Number&&Matches(PathFor(installed),installed.Digest)))return "Установлена актуальная версия.";
        string temp=Directory.CreateTempSubdirectory("Intercept-").FullName;
        string folder=Path.GetDirectoryName(PathFor(release))!;
        Directory.CreateDirectory(folder);
        string stage=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
        string result="Готовая версия";
        try
        {
            if(build)
            {
                try{await Build(client,release,temp,stage,stop,progress);result="Локальная сборка";}
                catch(Exception ex) when(ex is not OperationCanceledException)
                {
                    stop.ThrowIfCancellationRequested();
                    result="Готовая версия вместо сборки ("+ex.Message+")";
                    File.Delete(stage);
                }
            }
            if(!File.Exists(stage))await Fetch(client,Exe,stage,release.Digest,stop,progress);
            stop.ThrowIfCancellationRequested();
            if(!OperatingSystem.IsWindows())File.SetUnixFileMode(stage,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
            File.Move(stage,PathFor(release),true);
            Access.Save(active,release.Token);
            return $"Готово к перезапуску • {release.Number} • {result}";
        }
        finally
        {
            File.Delete(stage);
            try{Directory.Delete(temp,true);}catch(IOException){}
        }
    }
}
