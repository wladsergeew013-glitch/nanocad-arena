using System.IO;
using System.Text.Json;

namespace CadDustLab;

internal enum CareerRole { None,Assault,Medic,Engineer,Pilot }

// All XP here is personal and local. The match XP, squad funds, equipment
// purchases and team research keep their own ledgers.
internal readonly record struct ServiceXP(int Assault,int Medic,int Engineer,int Pilot)
{
    internal int Total=>Assault+Medic+Engineer+Pilot;
    internal int Get(CareerRole role)=>role switch{
        CareerRole.Assault=>Assault,CareerRole.Medic=>Medic,CareerRole.Engineer=>Engineer,CareerRole.Pilot=>Pilot,_=>0};
    internal const int Limit=10000000;
    internal bool Valid=>Assault is >=0 and <=Limit&&Medic is >=0 and <=Limit&&
        Engineer is >=0 and <=Limit&&Pilot is >=0 and <=Limit;
    internal ServiceXP Add(CareerRole role,int value)
    {
        int n=Math.Min(Limit,Get(role)+value);
        return role switch{CareerRole.Assault=>this with{Assault=n},CareerRole.Medic=>this with{Medic=n},
            CareerRole.Engineer=>this with{Engineer=n},CareerRole.Pilot=>this with{Pilot=n},_=>this};
    }
    internal static int Rank(int xp)=>xp>=500?3:xp>=250?2:xp>=100?1:0;
    internal static int Target(int rank)=>rank switch{0=>100,1=>250,_=>500};
    internal int Bonus(CareerRole role)=>5*Rank(Get(role));
    internal double Rate(CareerRole active,bool selected,CareerRole role,bool alternative)=>
        active==role&&selected==alternative?1+Bonus(role)*.01:1;
    internal int Access=>Total>=300?60:Total>=100?35:0;
    internal int WeaponNeed(string id)
    {
        int need=Combat.UnlockXP(id);
        return need<=Access?0:need;
    }
}

internal readonly record struct CareerView(bool Enabled,bool Open,bool SaveFailed,CareerRole Active,CareerRole Focus,
    ServiceXP Score,ServiceXP Gained,int Mastery,int GunGain,string? BestModel,int BestGain)
{
    internal bool Alternative {get;init;}=false;
    internal bool FocusAlternative {get;init;}=false;
    internal double Rate(CareerRole role,bool alternative=false)=>
        Enabled?Score.Rate(Active,Alternative,role,alternative):1;
}

public sealed partial record CombatSnapshot
{
    internal CareerView Career {get;init;}
}

internal sealed record ServiceFile(int Version,CareerRole Active,ServiceXP Score,Dictionary<string,int> Weapons)
{
    // Existing v1 profiles without a selection use the original skill.
    public bool Alternative {get;init;}
    internal bool Valid=>Version==1&&Score.Valid&&(uint)Active<=4&&Weapons!=null&&
        Weapons.All(p=>p.Value is >=0 and <=ServiceXP.Limit&&Combat.Kits.ContainsKey(p.Key));
}

// Mutations are small deltas, applied to the latest file while holding a
// short inter-process lock. The regular JSON writer replaces atomically.
// Never overwrite a corrupt profile or one written by a future version.
internal sealed class ServiceBook
{
    private readonly string path;
    private readonly string gate;
    private ServiceFile data=new(1,CareerRole.None,default,new());
    private readonly List<(CareerRole Role,int Amount,string? Gun,bool Alternative)> pending=new();
    private ServiceXP earned;
    private readonly Dictionary<string,int> firearm=new();
    private string? best;
    internal CareerRole Active=>data.Active;
    internal bool Alternative=>data.Alternative;
    internal ServiceXP Score=>data.Score;
    internal int Mastery(string id)=>data.Weapons.GetValueOrDefault(id);
    internal bool Failed {get;private set;}
    internal ServiceBook(string folder)
    {
        path=Path.Combine(folder,"career-v1.json");
        gate=path+".lock";
        Sync();
    }
    internal void Begin()
    {
        earned=default;firearm.Clear();best=null;
        Sync();
    }
    internal CareerView View(bool open,CareerRole focus,string id,bool focusAlternative=false)=>new(true,open,Failed,Active,focus,
        Score,earned,Mastery(id),firearm.GetValueOrDefault(id),best,best==null?0:firearm[best])
        {Alternative=data.Alternative,FocusAlternative=focusAlternative};
    internal void Grant(CareerRole role,int value,string? gun=null)
    {
        earned=earned.Add(role,value);
        if(gun!=null)
        {
            firearm[gun]=firearm.GetValueOrDefault(gun)+35;
            if(best==null||firearm[gun]>firearm[best])best=gun;
        }
        Push(role,value,gun);
    }
    internal void Select(CareerRole role,bool alternative=false)=>Push(role,0,null,alternative);
    private void Push(CareerRole role,int value,string? gun,bool alternative=false)
    {
        pending.Add((role,value,gun,alternative));
        Apply(role,value,gun,alternative);
        Sync();
    }
    private void Apply(CareerRole role,int value,string? gun,bool alternative)
    {
        if(value==0){data=data with{Active=role,Alternative=alternative};return;}
        data=data with{Score=data.Score.Add(role,value)};
        if(gun!=null)data.Weapons[gun]=Math.Min(ServiceXP.Limit,Mastery(gun)+35);
    }
    internal bool Refresh(){Sync();return !Failed;}
    private void Sync()
    {
        Failed=true;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var lease=new FileStream(gate,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            var file=new FileInfo(path);
            ServiceFile? disk=new(1,CareerRole.None,default,new());
            if(file.Exists)
            {
                if(file.Length is <2 or >65536)return;
                disk=JsonSerializer.Deserialize<ServiceFile>(File.ReadAllText(path));
                if(disk?.Valid!=true)return;
            }
            data=disk;
            foreach(var p in pending)Apply(p.Role,p.Amount,p.Gun,p.Alternative);
            if(pending.Count>0&&!LocalSettings.WriteJson(path,data))return;
            pending.Clear();
            Failed=false;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or System.Security.SecurityException){}
    }
}

public sealed partial class Combat
{
    private ServiceBook? book;
    private bool careerOpen;
    private CareerRole focusRole;
    private bool focusAlternative;
    private ServiceBook? CareerBook=>Progression&&link==null?book:null;
    private void UseCareer(string folder)=>book=new ServiceBook(folder);
    private double RoleRate(CareerRole role,bool alternative=false)=>CareerBook is {} c?
        c.Score.Rate(c.Active,c.Alternative,role,alternative):1;
    private void CreditService(CareerRole role,int value,string? gun=null)
    {
        if(CanFight)CareerBook?.Grant(role,value,gun);
    }
    private void CreditDefeat(string? item,WeaponSpec? model)
    {
        if(item is "DRIVE" or "BASTION" or "SHELL" or "POD" or "ECHO"){CreditService(CareerRole.Pilot,35);return;}
        if(item==null&&model is {Category:>0}&&Kits.ContainsKey(model.Id))
            CreditService(CareerRole.Assault,25,model.Id);
        else if(item==null||item=="PULSE"||Infiltrator&&item==EdgeName(edgeKit,Language))
            CreditService(CareerRole.Assault,25);
    }
    private void CareerRoleKey(int key)
    {
        if(transfer!=null||key=='P'){TransferKey(key);return;}
        if(key is '0' or 27 or '9'||CareerBook==null)
        {
            careerOpen=false;
            if(perksFromInventory&&inventoryOpen)
            {
                suitOpen=perksFromInventory=false;
                pointer=shopPointer;Menu=-1;MapOpen=true;Cue(Sound.Panel);
            }
            return;
        }
        if(key is >= '1' and <= '8')
        {
            focusRole=(CareerRole)(1+(key-'1')%4);
            focusAlternative=key>='5';
        }
        else if(key is 37 or 39)focusRole=(CareerRole)(1+((int)focusRole+(key==37?2:0))%4);
        else if(key is 38 or 40)focusAlternative=key==40;
        else if(key==13&&CheckBuy())
        {
            if(CareerBook.Active==focusRole&&CareerBook.Alternative==focusAlternative)return;
            CareerBook.Select(focusRole,focusAlternative);Cue(Sound.Order);
        }
    }
}
