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
    mock.Files["Intercept"]="damaged"u8.ToArray();
    string active=Path.Combine(test.FullName,"active.txt");
    try{await Updates.Install(false,default,client,test.FullName);throw new Exception("accepted corrupt file");}
    catch(InvalidDataException){}
    Require(!File.Exists(active),"failed update was activated");
    mock.Files["Intercept"]=bytes;
    await Updates.Install(false,default,client,test.FullName);
    Require(Access.Read(active)==token,"installed");
    Require(Updates.Matches(Path.Combine(test.FullName,sha,"Intercept"),sha),"installed digest");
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
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)
        =>Task.FromResult(new HttpResponseMessage{Content=new ByteArrayContent(Files[req.RequestUri!.Segments.Last()])});
}
