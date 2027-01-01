namespace CadDustLab;

// The file is a shopping list and local single-player progress. Nothing here
// represents a licence, a match, account credentials, currency or ownership.
internal sealed record PortableLoadout(int Page,InfantryPreset Kit);

internal sealed record PortableProfile(string Game,int Version,ServiceFile Career,PortableLoadout[] Loadouts,VehiclePreset[] Vehicles)
{
    internal const string Kind="Intercept.Player";
    internal static ServiceFile NewCareer()=>new(1,CareerRole.None,default,new());
    internal bool Empty=>Career.Active==CareerRole.None&&Career.Score.Total==0&&Career.Weapons.Count==0&&
        Loadouts.Length==0&&Vehicles.Length==0;
    internal bool Valid()
    {
        if(Game!=Kind||Version!=1||Career?.Valid!=true||Loadouts is not {Length:<=6}||Vehicles is not {Length:<=8})return false;
        int outfits=0,chassis=0;
        foreach(var entry in Loadouts)
        {
            if(entry==null||entry.Page is <0 or >2||entry.Kit==null||!entry.Kit.Valid(entry.Kit.East))return false;
            int bit=1<<(entry.Page+(entry.Kit.East?3:0));
            if((outfits&bit)!=0)return false;
            outfits|=bit;
        }
        foreach(var entry in Vehicles)
        {
            if(entry==null||entry.Build(entry.Unit,entry.East)==null)return false;
            int bit=1<<(entry.Unit-1+(entry.East?4:0));
            if((chassis&bit)!=0)return false;
            chassis|=bit;
        }
        return true;
    }
}

// Replaying a file or moving back and forth must never accumulate extra XP.
// An occupied local slot always wins, even for the previous-match loadout.
internal sealed record ProfileMerge(PortableProfile Local,PortableProfile Incoming,ServiceFile Career,
    PortableLoadout[] Outfits,VehiclePreset[] Vehicles,int Conflicts,bool CareerChanged)
{
    internal bool HasChanges=>CareerChanged||Outfits.Length!=0||Vehicles.Length!=0;

    internal static ProfileMerge Plan(PortableProfile local,PortableProfile incoming)
    {
        var before=local.Career;
        var source=incoming.Career;
        var a=before.Score;
        var b=source.Score;
        var score=new ServiceXP(Math.Max(a.Assault,b.Assault),Math.Max(a.Medic,b.Medic),
            Math.Max(a.Engineer,b.Engineer),Math.Max(a.Pilot,b.Pilot));
        var weapons=new Dictionary<string,int>(before.Weapons);
        bool adopt=before.Active==CareerRole.None&&source.Active!=CareerRole.None;
        bool changed=score!=a||adopt;
        foreach(var item in source.Weapons)
        {
            if(weapons.GetValueOrDefault(item.Key)>=item.Value)continue;
            weapons[item.Key]=item.Value;changed=true;
        }
        var career=(adopt?source:before) with{Score=score,Weapons=weapons};
        var outfits=new List<PortableLoadout>();
        var units=new List<VehiclePreset>();
        int conflicts=0;
        foreach(var next in incoming.Loadouts)
        {
            var current=local.Loadouts.FirstOrDefault(c=>c.Kit.East==next.Kit.East&&c.Page==next.Page);
            if(current==null)outfits.Add(next);
            else if(!current.Kit.Same(next.Kit))conflicts++;
        }
        foreach(var next in incoming.Vehicles)
        {
            var current=local.Vehicles.FirstOrDefault(c=>c.East==next.East&&c.Unit==next.Unit);
            if(current==null)units.Add(next);
            else if(!current.Kinds.SequenceEqual(next.Kinds))conflicts++;
        }
        return new(local,incoming,career,outfits.ToArray(),units.ToArray(),conflicts,changed);
    }
}
