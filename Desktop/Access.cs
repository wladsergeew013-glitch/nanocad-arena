using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CadDustLab;

internal static class Access
{
    internal const string Repo="wladsergeew013-glitch/nanocad-arena";
    internal static readonly string Root=Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolderOption.Create),"Intercept","Desktop");
    internal static readonly HttpClient Http=Client();
    private static HttpClient Client()
    {
        var client=new HttpClient { Timeout=TimeSpan.FromMinutes(3), MaxResponseContentBufferSize=2_000_000 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Intercept-Desktop/1");
        return client;
    }
    internal static string Read(string path)
    {
        try { return new FileInfo(path) is {Exists:true,Length:<8192}?File.ReadAllText(path).Trim():""; }
        catch(IOException){return "";}
        catch(UnauthorizedAccessException){return "";}
    }

    internal static void Save(string path,string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp=path+"."+Guid.NewGuid().ToString("N");
        try { File.WriteAllText(tmp,text);File.Move(tmp,path,true); }
        finally { File.Delete(tmp); }
    }

    internal static string Device()
    {
        string raw=OperatingSystem.IsWindows()
            ? Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography","MachineGuid",null) as string??""
            : Read("/etc/machine-id");
        if(raw.Length<16)throw new InvalidOperationException("Не удалось получить идентификатор системы.");
        var digest=HMACSHA256.HashData(Encoding.UTF8.GetBytes(raw.Trim()),"Intercept/Desktop/device/v1"u8);
        return Convert.ToHexString(digest.AsSpan(0,16));
    }

    internal static bool Verify(string purpose,string payload,string signature)
    {
        try
        {
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream($"Desktop.{purpose}.pub")!;
            using var reader=new StreamReader(stream);
            using var key=ECDsa.Create();
            key.ImportFromPem(reader.ReadToEnd());
            return key.VerifyData(Encoding.UTF8.GetBytes(payload),Convert.FromBase64String(signature),
                HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence);
        }
        catch(Exception ex) when(ex is FormatException or CryptographicException or ArgumentException){return false;}
    }

    internal static bool Valid(string token,string id)
    {
        string prefix="IC1."+id;
        return token.Length<200&&token.StartsWith(prefix+".",StringComparison.Ordinal)
            &&Verify("license",prefix,token[(prefix.Length+1)..]);
    }

    internal static string RequestUrl(string id)
    {
        string title="[Intercept] "+id;
        string body="Прошу разрешение на личный запуск настольной версии «Перехват».\n\nКод устройства: "+id+
            "\n\nДля владельца: одобрение отдельным комментарием `/approve "+id+"`.";
        return $"https://github.com/{Repo}/issues/new?title={Uri.EscapeDataString(title)}&body={Uri.EscapeDataString(body)}";
    }

    internal static async Task<string> FromIssue(int number,string id,HttpClient client)
    {
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(12));
        string json=await client.GetStringAsync($"https://api.github.com/repos/{Repo}/issues/{number}/comments?per_page=100",limit.Token).ConfigureAwait(false);
        using var list=JsonDocument.Parse(json);
        foreach(var comment in list.RootElement.EnumerateArray())
        {
            string body=comment.GetProperty("body").GetString()??"";
            foreach(Match m in Regex.Matches(body,@"IC1\.[A-F0-9]{32}\.[A-Za-z0-9+/=]{80,110}"))
                if(Valid(m.Value,id))return m.Value;
        }
        throw new InvalidDataException("В заявке пока нет подписанной лицензии для этого компьютера.");
    }

    internal static bool Activate()
    {
        string id=Device(),file=Path.Combine(Root,"license.txt");
        if(Valid(Read(file),id))return true;
        string sidecar=Read(Path.Combine(AppContext.BaseDirectory,"Intercept.license"));
        if(Valid(sidecar,id)){Save(file,sidecar);return true;}
        while(true)
        {
            var choice=Dialog.Pick("Активация • Перехват",
                $"Код этого устройства\n{id}\n\nЗаявка на GitHub публичная. В браузере вы сможете проверить и отправить её. "+
                "Для активации без сети передайте код владельцу и вставьте полученную лицензию. После активации интернет не требуется.",
                "Открыть заявку на GitHub","Проверить номер заявки","Вставить лицензию","Скопировать код устройства","Выйти");
            try
            {
                string token;
                switch(choice)
                {
                    case 0:
                        Process.Start(new ProcessStartInfo(RequestUrl(id)){UseShellExecute=true});
                        continue;
                    case 1:
                        string? input=Dialog.Ask("Номер вашей заявки GitHub");
                        if(input==null)continue;
                        if(!int.TryParse(input,out int n)||n<=0)throw new InvalidDataException("Введите положительный номер заявки.");
                        token=FromIssue(n,id,Http).GetAwaiter().GetResult();
                        break;
                    case 2:
                        var pasted=Dialog.Ask("Вставьте лицензию IC1…");
                        if(pasted==null)continue;
                        token=pasted.Trim();
                        break;
                    case 3: Dialog.Copy(id);continue;
                    default:return false;
                }
                if(!Valid(token,id))throw new InvalidDataException("Подпись или код устройства не совпадают.");
                Save(file,token);
                return true;
            }
            catch(Exception e){Dialog.Info("Не удалось активировать игру. "+e.Message);}
        }
    }

    internal static bool Launch(string[] args)
    {
        if(args is ["--device-code"]){Console.WriteLine(Device());return false;}
        if(!Activate())return false;
        if(args is ["--activation-check"]){Console.WriteLine("OK");return false;}
        if(args is ["--check-update"] or ["--rebuild-update"])
        {
            Console.WriteLine(Updates.CheckNow(args[0]=="--rebuild-update"));
            return false;
        }
        if(args is ["--settings"]){Updates.Settings();return false;}
        return !Updates.Start();
    }
}
