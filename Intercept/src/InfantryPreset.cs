using System.IO;
using System.Text.Json;

namespace CadDustLab;

// These are shopping lists. A file cannot grant a weapon, a license, XP,
// ammunition, research or a paid upgrade. Nothing here travels in a network frame.
internal readonly record struct Fitting(string Id,Module Parts,int Finish)
{
    internal WeaponSpec Gun=>Combat.Kits[Id];
    internal bool Allowed(bool pistol)
    {
        if(Id==null||Finish is <0 or >3)return false;
        if(Id=="")return Parts==Module.None&&Finish==0;
        if(!Combat.Kits.TryGetValue(Id,out var gun)||gun.Category<1||(gun.Category==1)!=pistol)return false;
        Module left=Parts;
        for(Socket slot=Socket.Optic;slot<=Socket.Perks;slot++)
        {
            Module part=Parts&Mounts.Mask(slot);
            if(part==Module.None)continue;
            if(slot!=Socket.Perks&&Array.IndexOf(Mounts.Options(gun,slot),part)<0)return false;
            if(slot==Socket.Perks&&Mounts.Options(gun,slot).Length<=1)return false;
            left&=~part;
        }
        return left==Module.None;
    }
    internal int RequiredXP(ServiceBook? book)
    {
        int need=(book?.Score??default).WeaponNeed(Id);
        int mastery=book?.Mastery(Id)??0;
        // Visit the fitted flags themselves so a new socket option cannot skip its XP gate.
        for(int bits=(int)(Parts&(Mounts.Visible|Mounts.Perks));bits!=0;bits&=bits-1)
        {
            var part=(Module)(bits&-bits);
            int gate=Mounts.XP(part);
            if((part&Mounts.Perks)!=0||mastery<gate)need=Math.Max(need,gate);
        }
        return need;
    }
}

internal sealed record InfantryPreset(int Version,bool East,int Suit,int Blade,int KnifeFinish,int Start,Fitting[] Items)
{
    internal static int Key(int row)=>row switch{0=>1,1=>2,2=>0,3=>3,_=>4};
    internal bool Prism=>Suit==3;
    internal bool Jet=>East&&Suit==2;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Pods {get;init;}
    internal bool Valid(bool east)
    {
        if(Pods is <0 or >3||Pods!=0&&!Jet||Version!=1||East!=east||Suit is <0 or >3||Blade is <0 or >2||KnifeFinish is <0 or >3||
           Items is not {Length:4})return false;
        if(Prism)return east&&Start==4&&Items.All(t=>t==new Fitting("",0,0));
        if(Blade!=0||Start is <0 or >3||string.IsNullOrEmpty(Items[Start].Id))return false;
        var ids=new HashSet<string>();
        for(int i=0;i<4;i++)
        {
            var t=Items[i];
            if(!t.Allowed(i==3))return false;
            if(t.Id!=""&&(!ids.Add(t.Id)||!Combat.SupportsHeavy(east,Suit)&&t.Gun.Category==5))return false;
        }
        return true;
    }
    internal bool Same(InfantryPreset other)=>Suit==other.Suit&&Pods==other.Pods&&Blade==other.Blade&&Start==other.Start&&
        KnifeFinish==other.KnifeFinish&&East==other.East&&Items.SequenceEqual(other.Items);

    internal static string FileName(string folder,bool east,int page)=>
        Path.Combine(folder,(east?"collective-":"dominion-")+(page==0?"last":page==1?"a":"b")+".json");
    internal static InfantryPreset? Read(string folder,bool east,int page)
    {
        try
        {
            var file=new FileInfo(FileName(folder,east,page));
            if(!file.Exists||file.Length is <2 or >4096)return null;
            var data=JsonSerializer.Deserialize<InfantryPreset>(File.ReadAllText(file.FullName));
            return data?.Valid(east)==true?data:null;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or System.Security.SecurityException)
        {return null;}
    }
}

public sealed partial class Combat
{
    private string? infantryFolder;
    private readonly InfantryPreset?[,] infantryPages=new InfantryPreset?[2,3];
    private readonly bool[] infantryLoaded=new bool[2];
    private bool infantryDirty,infantrySaveFailed;
    private int FactionPage=>Side<0?1:0;
    internal void UseInfantryPresets(string? folder=null)
    {
        if(!Progression||IsGuest)return;
        infantryFolder=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Intercept","Armory");
        transferFolder=null;
        if(folder==null)
        {
            UseCareer(infantryFolder);
            var user=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if(Path.IsPathFullyQualified(user))transferFolder=Path.Combine(user,"Intercept","Profiles");
        }
        Array.Clear(infantryLoaded,0,2);
        if(RoundNumber>0)ReadInfantryPages();
    }

    private void ReadInfantryPages()
    {
        if(infantryFolder==null||!Progression||IsGuest||infantryLoaded[FactionPage])return;
        for(int page=0;page<3;page++)
            infantryPages[FactionPage,page]=InfantryPreset.Read(infantryFolder,Side<0,page);
        infantryLoaded[FactionPage]=true;
    }

    private InfantryPreset? IssuedPreset()
    {
        // Use the issue ledger, never the temporary gun on the ground or in hand.
        var items=new Fitting[4];
        int start=Infiltrator?4:-1;
        for(int i=0;i<4;i++)
        {
            string id=Infiltrator?"":i==3?issuedSidearm:issue[i];
            items[i]=id==""?new("",0,0):new(id,upgrades.GetValueOrDefault(id)&~disabledMods.GetValueOrDefault(id),finishes.GetValueOrDefault(id));
            if(id!=""&&(start<0||id==nextWeapon))start=i;
        }
        if(start<0)return null;
        var recipe=new InfantryPreset(1,Side<0,suit,Infiltrator?edgeKit:0,finishes.GetValueOrDefault("knife"),start,items){Pods=Interceptor?jetModules:0};
        return recipe.Valid(Side<0)?recipe:null;
    }

    private bool StoreInfantry(int page,InfantryPreset recipe)
    {
        if(infantryFolder==null||IsGuest||!Progression||!recipe.Valid(Side<0))return false;
        bool ok=LocalSettings.WriteJson(InfantryPreset.FileName(infantryFolder,Side<0,page),recipe);
        // Keep the previous match stable while the current match is in progress.
        if(page!=0&&ok)infantryPages[FactionPage,page]=recipe;
        return ok;
    }

    private void RememberInfantry()
    {
        if(infantryFolder==null||IsGuest||!Progression||IssuedPreset() is not {} recipe)return;
        infantrySaveFailed=!StoreInfantry(0,recipe);
        infantryDirty=infantrySaveFailed;
    }
    internal void FlushInfantry()
    {
        // Switching weapons in combat must never do file I/O.
        if(infantryDirty)RememberInfantry();
    }
}
