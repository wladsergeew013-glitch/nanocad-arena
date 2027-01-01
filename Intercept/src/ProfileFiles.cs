using System.IO;
using System.Text;
using System.Text.Json;

namespace CadDustLab;

// Only known local records can be imported. Paths and file names are always
// derived here, never read from the incoming JSON.
internal sealed class ProfileFiles
{
    private readonly string armory,garage,folder;
    private string CareerPath=>Path.Combine(armory,"career-v1.json");
    internal ProfileFiles(string infantry,string vehicles,string transfer)
    {armory=infantry;garage=vehicles;folder=transfer;}

    internal static bool Recoverable(Exception e)=>e is IOException or InvalidDataException or UnauthorizedAccessException
        or JsonException or DecoderFallbackException or System.Security.SecurityException;

    private static T Read<T>(string file,int max) where T:class
    {
        if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(stream.Length<2||stream.Length>max)throw new InvalidDataException();
        using var reader=new StreamReader(stream,new UTF8Encoding(false,true));
        return JsonSerializer.Deserialize<T>(reader.ReadToEnd())??throw new InvalidDataException();
    }

    // Serialize the entire batch before making any recipe visible. In
    // particular, a read-only garage must not leave a half-imported armory.
    private sealed class Batch:IDisposable
    {
        private readonly List<(string Temp,string Destination,bool Replace)> staged=new();
        internal void Stage<T>(string file,T record,bool replace=false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            if(Directory.Exists(file)||!replace&&File.Exists(file))throw new IOException("Reserved profile destination");
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            using var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            staged.Add((temp,file,replace));
            JsonSerializer.Serialize(output,record);
        }
        internal void Commit()
        {
            foreach(var entry in staged)File.Move(entry.Temp,entry.Destination,entry.Replace);
        }
        public void Dispose()
        {
            foreach(var entry in staged)
                try{File.Delete(entry.Temp);}catch(Exception e) when(Recoverable(e)){}
        }
    }

    private static bool ValidName(string name)=>name.Length<=60&&name.StartsWith("Intercept-",StringComparison.Ordinal)
        &&name.EndsWith(".json",StringComparison.Ordinal)&&name.All(c=>c is >= 'a' and <= 'z' or >= 'A' and <= 'Z'
            or >= '0' and <= '9' or '-' or '_' or '.' or ' ' or '(' or ')');

    internal string[] List()
    {
        Directory.CreateDirectory(folder);
        return new DirectoryInfo(folder).EnumerateFiles("Intercept-*.json")
            .Where(f=>ValidName(f.Name)&&(f.Attributes&FileAttributes.ReparsePoint)==0)
            .OrderByDescending(f=>f.LastWriteTimeUtc).ThenBy(f=>f.Name,StringComparer.Ordinal)
            .Select(f=>f.Name).ToArray();
    }

    internal PortableProfile Load(string name)
    {
        if(!ValidName(name))throw new InvalidDataException();
        var profile=Read<PortableProfile>(Path.Combine(folder,name),131072);
        if(!profile.Valid()||profile.Empty)throw new InvalidDataException();
        return profile;
    }

    internal PortableProfile Capture()
    {
        var career=File.Exists(CareerPath)?Read<ServiceFile>(CareerPath,65536):PortableProfile.NewCareer();
        var outfits=new List<PortableLoadout>();
        var units=new List<VehiclePreset>();
        foreach(bool east in new[]{false,true})
        {
            for(int page=0;page<=2;page++)
            {
                string name=InfantryPreset.FileName(armory,east,page);
                if(!File.Exists(name))continue;
                var kit=Read<InfantryPreset>(name,4096);
                if(!kit.Valid(east))throw new InvalidDataException();
                outfits.Add(new(page,kit));
            }
            for(int unit=1;unit<=4;unit++)
            {
                string name=VehiclePreset.FileName(garage,unit,east);
                if(!File.Exists(name))continue;
                var preset=Read<VehiclePreset>(name,1024);
                if(preset.Build(unit,east)==null)throw new InvalidDataException();
                units.Add(preset);
            }
        }
        var result=new PortableProfile(PortableProfile.Kind,1,career,outfits.ToArray(),units.ToArray());
        if(!result.Valid())throw new InvalidDataException();
        return result;
    }

    internal string Export()
    {
        var data=Capture();
        if(data.Empty)throw new InvalidDataException();
        string file="Intercept-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",System.Globalization.CultureInfo.InvariantCulture)
            +"-"+Guid.NewGuid().ToString("N")[..6]+".json";
        using var batch=new Batch();
        batch.Stage(Path.Combine(folder,file),data);
        batch.Commit();
        return file;
    }

    private static bool Same(PortableProfile a,PortableProfile b)=>
        JsonSerializer.Serialize(a)==JsonSerializer.Serialize(b);

    // Re-check the preview under the same short lease used by ServiceBook.
    // Recipes only fill missing slots. A stopped import can be repeated safely.
    internal bool Import(string name,ProfileMerge preview)
    {
        Directory.CreateDirectory(armory);
        using var lease=new FileStream(CareerPath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var local=Capture();
        var source=Load(name);
        if(!Same(local,preview.Local)||!Same(source,preview.Incoming))return false;
        var plan=ProfileMerge.Plan(local,source);
        using var batch=new Batch();
        foreach(var entry in plan.Outfits)
            batch.Stage(InfantryPreset.FileName(armory,entry.Kit.East,entry.Page),entry.Kit);
        foreach(var entry in plan.Vehicles)
            batch.Stage(VehiclePreset.FileName(garage,entry.Unit,entry.East),entry);
        if(plan.CareerChanged)batch.Stage(CareerPath,plan.Career,File.Exists(CareerPath));
        if(!Same(Capture(),local)||!Same(Load(name),source))return false;
        batch.Commit();
        return true;
    }
}
