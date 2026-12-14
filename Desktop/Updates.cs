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
    private static readonly string Mode=Path.Combine(Dir,"mode.txt");
    private static readonly string Status=Path.Combine(Dir,"status.txt");
    internal static readonly long Current=long.Parse(Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x=>x.Key=="DesktopBuild").Value!);
    private static Task? checking;
    private static CancellationTokenSource? cancel;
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

    internal static bool Start()
    {
        // The original executable stays usable even if an update is interrupted.
        var installed=Parse(Access.Read(Active));
        try
        {
            if(installed!=null&&installed.Number>Current)
            {
                string path=Binary(installed);
                if(Matches(path,installed.Digest))
                {
                    using var child=Process.Start(new ProcessStartInfo(path){UseShellExecute=false});
                    if(child!=null)return true;
                }
                Log("Установленное обновление повреждено. Запущена исходная версия.");
            }
        }
        catch(Exception e){Log("Ошибка запуска обновления. "+e.Message);}
        string mode=Access.Read(Mode);
        if(mode is "auto" or "build")Begin(mode);
        return false;
    }

    private static void Begin(string mode)
    {
        if(checking is {IsCompleted:false})return;
        cancel?.Dispose();
        cancel=new CancellationTokenSource(TimeSpan.FromMinutes(8));
        var token=cancel.Token;
        checking=Task.Run(async ()=>{
            try { Log("Проверяю GitHub…"); Log(await Install(mode=="build",token,Access.Http,Dir)); }
            catch(OperationCanceledException){Log("Проверка отменена или истекло время ожидания.");}
            catch(Exception e){Log("Обновление не применено. "+e.Message);}
        });
    }

    internal static string CheckNow(bool build)
    {
        using var limit=new CancellationTokenSource(TimeSpan.FromMinutes(8));
        return Task.Run(()=>Install(build,limit.Token,Access.Http,Dir)).GetAwaiter().GetResult();
    }

    internal static void Settings()
    {
        while(true)
        {
            string mode=Access.Read(Mode);
            string label=mode switch{"auto"=>"готовая сборка","build"=>"пересборка",_=>"выключены"};
            var status=Access.Read(Status);
            if(status.Length>120)status=status[..120]+"…";
            int choice=Dialog.Pick("Перехват • Обновления",
                $"Лицензия активна. Сборка {Current}. Обновления: {label}.\n"+
                "Проверка идёт в фоне через GitHub. Новая версия запустится при следующем открытии.\n"+status,
                "Проверить сейчас","Автоматически • готовая версия","Автоматически • собрать через .NET SDK 10",
                "Отключить проверку","Вернуться к исходной версии","Закрыть");
            if(choice<0||choice==5)return;
            if(choice==0){Begin(mode);return;}
            if(choice==1||choice==2)
            {
                string setting=choice==1?"auto":"build";
                Access.Save(Mode,setting);
                Begin(setting);
                return;
            }
            cancel?.Cancel();
            Access.Save(Mode,"off");
            if(choice==4)
            {
                if(checking is {IsCompleted:false})checking.Wait();
                File.Delete(Active);
                Log("При следующем открытии запустится исходная версия.");
            }
            return;
        }
    }

    private static async Task Fetch(HttpClient client,string name,string path,string hash,CancellationToken stop)
    {
        using var response=await client.GetAsync(Channel+name,System.Net.Http.HttpCompletionOption.ResponseHeadersRead,stop);
        response.EnsureSuccessStatusCode();
        await using var source=await response.Content.ReadAsStreamAsync(stop);
        await using(var target=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            byte[] buf=new byte[81920];
            int n;
            while((n=await source.ReadAsync(buf,stop))>0)
            {
                if(target.Length+n>150_000_000)throw new InvalidDataException("Слишком большой файл.");
                await target.WriteAsync(buf.AsMemory(0,n),stop);
            }
        }
        if(!Matches(path,hash))throw new InvalidDataException("Не совпадает SHA-256. Повторите проверку позже.");
    }

    private static async Task Build(HttpClient client,Release release,string temp,string target,CancellationToken stop)
    {
        string archive=Path.Combine(temp,"source.zip");
        await Fetch(client,"source.zip",archive,release.Source,stop);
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

    internal static async Task<string> Install(bool build,CancellationToken stop,HttpClient client,string dir)
    {
        string active=Path.Combine(dir,"active.txt");
        string PathFor(Release r)=>Path.Combine(dir,r.Digest,Exe);
        Directory.CreateDirectory(dir);
        using var gate=new FileStream(Path.Combine(dir,"update.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        string text=await client.GetStringAsync(Channel+"desktop.txt",deadline.Token);
        var release=Parse(text.Trim())??throw new InvalidDataException("Неверная подпись выпуска.");
        var installed=Parse(Access.Read(active));
        if(release.Number<=Current||installed!=null&&(installed.Number>release.Number||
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
                Log("Собираю исходники…");
                try{await Build(client,release,temp,stage,stop);result="Локальная сборка";}
                catch(Exception ex) when(ex is not OperationCanceledException)
                {
                    stop.ThrowIfCancellationRequested();
                    result="Готовая версия вместо сборки ("+ex.Message+")";
                    File.Delete(stage);
                }
            }
            if(!File.Exists(stage))await Fetch(client,Exe,stage,release.Digest,stop);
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
