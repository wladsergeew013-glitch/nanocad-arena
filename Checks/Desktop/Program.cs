using CadDustLab;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

static void Require(bool ok,string name)
{
    if(!ok)throw new Exception(name);
}
static string Sign(string name,string text)
{
    using var key=ECDsa.Create();
    key.ImportFromPem(File.ReadAllText(Path.GetFullPath($"../../../obj/test-{name}.pem",AppContext.BaseDirectory)));
    return text+"."+Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(text),HashAlgorithmName.SHA256,
        DSASignatureFormat.Rfc3279DerSequence));
}

string id=new('A',32),other=new('B',32);
var license=Sign("license","IC1."+id);
Require(Access.Valid(license,id),"license");
Require(!Access.Valid(license,other),"wrong device");
Require(!Access.Valid(license.Replace(id,other),other),"altered device");
Require(!Access.Valid(Sign("update","IC1."+id),id),"key separation");
Require(!Access.Valid("IC1."+id+".!",id),"bad signature");
Require(Access.RequestUrl(id).Contains("issues/new?title="),"request URL");
var test=Directory.CreateTempSubdirectory("desktop-tests-");
try
{
    string binary=OperatingSystem.IsWindows()?"InterceptDemo.exe":"Intercept";
    var bytes=Encoding.UTF8.GetBytes("mock binary, never executed");
    string sha=Convert.ToHexString(SHA256.HashData(bytes));
    string row=$"ICU1.42.{new string('a',40)}.{sha}.{sha}.{sha}";
    string token=Sign("update",row);
    Require(Updates.Parse(token)?.Number==42,"manifest");
    Require(Updates.Parse(token.Replace(".42.",".43."))==null,"tampering");
    Require(Updates.Parse(Sign("license",row))==null,"wrong key");
    var mock=new FakeHandler();
    using var client=new HttpClient(mock);
    mock.Files["comments"]=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new[]{new{body="Approved: `"+license+"`"}}));
    Require(await Access.FromIssue(23,id,client)==license,"license response");
    mock.Files["desktop.txt"]=Encoding.UTF8.GetBytes(token);
    var panelDir=Path.Combine(test.FullName,"profile");
    var feed=new UpdateFeed(client,panelDir);
    var panel=new UpdatePanel(feed);
    mock.Files[binary]=bytes;
    mock.Requests.Clear();
    feed.Check();
    await feed.Pending;
    Require(feed.State.Phase==UpdatePhase.Available&&mock.Requests.SequenceEqual(["desktop.txt"]),"check only metadata at startup");
    panel.Match(false);
    panel.Match(true);
    await feed.Pending;
    panel.Match(true);
    await feed.Pending;
    Require(mock.Requests.SequenceEqual(["desktop.txt","desktop.txt"]),"one check per match");
    panel.Toggle();
    panel.Click(1140,669);
    panel.Click(920,351);
    Require(feed.Build,"source build switch");
    panel.Click(920,351);
    panel.Key(27);
    Require(panel.Open&&!feed.Build,"Escape returns from options");
    panel.Click(390,668);
    Require(!feed.Automatic,"switch off");
    panel.Match(false);panel.Match(true);
    await feed.Pending;
    Require(mock.Requests.Count==2&&!new UpdateFeed(client,panelDir).Automatic,"respect saved offline mode");
    panel.Click(785,555);
    await feed.Pending;
    Require(mock.Requests.Count(x=>x==binary)==1&&feed.State.Phase==UpdatePhase.Installed,"one click install");
    Require(Access.Read(Path.Combine(panelDir,"active.txt"))==token,"signed version selected");
    panel.Match(false);panel.Match(true);
    Require(feed.State.Phase==UpdatePhase.Installed,"pending restart survives a match");
    panel.Click(1229,217);
    Require(!panel.Open,"close panel");
    panel.Toggle();panel.Click(1150,660);panel.Click(700,430);panel.Key(13);
    Require(!File.Exists(Path.Combine(panelDir,"active.txt"))&&feed.State.Phase==UpdatePhase.Reset,"reset installed release");
    var manual=new UpdateFeed(client,panelDir);
    var manualPanel=new UpdatePanel(manual);
    manualPanel.Toggle();
    mock.Offline=true;
    manualPanel.Key(13);
    await manual.Pending;
    Require(manual.State.Phase==UpdatePhase.Offline,"offline status");
    mock.Offline=false;
    manualPanel.Key(13);
    await manual.Pending;
    Require(manual.State.Phase==UpdatePhase.Available,"manual retry");
    mock.Files["desktop.txt"]=Encoding.UTF8.GetBytes(Sign("update",row.Replace(".42.",".43.")));
    int fetched=mock.Requests.Count(x=>x==binary);
    manualPanel.Key(13);
    await manual.Pending;
    Require(manual.State.Phase==UpdatePhase.Failed&&mock.Requests.Count(x=>x==binary)==fetched,"release changed before confirmation");
    mock.Files["desktop.txt"]=Encoding.UTF8.GetBytes(token);
    mock.Files[binary]="damaged"u8.ToArray();
    string active=Path.Combine(test.FullName,"active.txt");
    try{await Updates.Install(false,default,client,test.FullName);throw new Exception("accepted corrupt file");}
    catch(InvalidDataException){}
    Require(!File.Exists(active),"failed update was activated");
    mock.Files[binary]=bytes;
    await Updates.Install(false,default,client,test.FullName);
    Require(Access.Read(active)==token,"installed");
    Require(Updates.Matches(Path.Combine(test.FullName,sha,binary),sha),"installed digest");
    mock.Files["desktop.txt"]=Encoding.UTF8.GetBytes(Sign("update",row.Replace(".42.",".40.")));
    await Updates.Install(false,default,client,test.FullName);
    Require(Access.Read(active)==token,"downgrade");
    mock.Files["desktop.txt"]="tampered"u8.ToArray();
    try{await Updates.Install(false,default,client,test.FullName);throw new Exception("accepted corrupt metadata");}
    catch(InvalidDataException){}
    Require(Access.Read(active)==token,"damaged manifest replaced active version");
    Console.WriteLine("PASS offline license, device binding, GitHub reply, signed update, corruption and downgrade checks");
}
finally{test.Delete(true);}

sealed class FakeHandler:HttpMessageHandler
{
    internal readonly Dictionary<string,byte[]> Files=new();
    internal readonly List<string> Requests=new();
    internal bool Offline;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)
    {
        if(Offline)throw new HttpRequestException("offline");
        string file=req.RequestUri!.Segments.Last();
        Requests.Add(file);
        return Task.FromResult(new HttpResponseMessage{Content=new ByteArrayContent(Files[file])});
    }
}
