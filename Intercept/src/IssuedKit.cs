namespace CadDustLab;

// The shop equips and issues. A field pickup is usable in this life, but
// does not buy permanent access to a high-tier weapon for future deployments.
public readonly record struct WeaponBelt(string One,string Two,string Spare,string Pistol,string Next)
{
    public bool NoBlade {get;init;}=default;
    internal string At(int slot)=>slot switch{1=>One,2=>Two,3=>Pistol,4 when !NoBlade=>"knife",0=>Spare,_=>""};
    internal int Index(string id)=>id.Length==0?-1:id==One?1:id==Two?2:id==Spare?0:id==Pistol?3:id=="knife"&&!NoBlade?4:-1;
}

public sealed partial record CombatSnapshot
{
    public WeaponBelt Belt {get;init;}=default;
}
public sealed partial class Combat
{
    private readonly string[] issue={"","",""};
    private string issuedSidearm="",nextWeapon="";
    private void StartKit()
    {
        issue[0]=primary;issue[1]=issue[2]="";
        issuedSidearm=secondary;nextWeapon=primary;
    }
    private void RecordIssue(WeaponSpec item)
    {
        if(!Progression)return;
        if(item.Category==1)issuedSidearm=item.Id;
        else if(item.Category>1&&!issue.Contains(item.Id))
        {
            // If we replaced the weapon in hand its hard key stays with
            // this slot, even after cycling to a different gun.
            int k=Array.FindIndex(issue,id=>id!=""&&!Owns(id));
            if(k<0)k=Array.IndexOf(issue,"");
            if(k<0||k>=Capacity)k=0;
            issue[k]=item.Id;
        }
        nextWeapon=item.Id;
    }
    private void Unissue(string id)
    {
        if(!Progression)return;
        int n=Array.IndexOf(issue,id);
        if(n>=0)issue[n]="";
        bool sidearm=id==issuedSidearm;
        if(sidearm)issuedSidearm="";
        if(id==nextWeapon)nextWeapon="";
        if(n>=0||sidearm)infantryDirty=true;
    }
    private bool EligibleIssue(string id)
    {
        if(string.IsNullOrEmpty(id)||!Kits.TryGetValue(id,out var spec))return false;
        int gate=Tech.Unlock(id);
        return (spec.Category!=5||SupportsHeavy(Side<0,suit))&&(gate<0||Tech.Has(home.Mask,gate));
    }
    private void SupplyKit()
    {
        if(!Progression)return;
        primary="";stored.Clear();
        secondary=EligibleIssue(issuedSidearm)?issuedSidearm:Side>0?"glock":"usp";
        foreach(string id in issue)
        {
            if(!EligibleIssue(id)||Owns(id))continue;
            if(primary=="")primary=id;
            else if(stored.Count+1<Capacity)stored.Add(id);
        }
        if(primary.Length==0)primary="galil";
        ActivatePrimary(nextWeapon);
    }
    private void ActivatePrimary(string id)
    {
        if(!stored.Remove(id))return;
        if(primary.Length>0)stored.Add(primary);
        primary=id;
    }
    // A soldier revived beside a looted crate can have fewer weapons than the
    // loadout on file. Keep the unclaimed slot empty until a full deployment.
    private WeaponBelt BeltView()
    {
        if(!Progression)return new(primary,"","",secondary,"");
        string one=Owns(issue[0])?issue[0]:"";
        string two=Owns(issue[1])?issue[1]:"";
        string third=Owns(issue[2])?issue[2]:"";
        void Carried(string id)
        {
            if(id==""||id==one||id==two||id==third)return;
            if(one=="")one=id;else if(two=="")two=id;else if(third=="")third=id;
        }
        Carried(primary);
        foreach(var id in stored)Carried(id);
        string next=nextWeapon;
        if(!EligibleIssue(next))
        {
            next="galil";
            foreach(var id in issue)if(EligibleIssue(id)){next=id;break;}
        }
        return new(one,two,third,secondary,next){NoBlade=Interceptor};
    }

    private void DrawFromBelt(int slot)
    {
        if(Infiltrator)return;
        if(slot==4&&Interceptor){DescribeJets();return;}
        string id=BeltView().At(slot);
        if(id.Length==0)
        {
            if(slot==2&&Capacity<2)Show("Второй слот   ·   Изучите логистику и KITE / HELIOS","Second slot   ·   Research logistics and KITE / HELIOS");
            else if(slot==0&&Capacity<3)Show("Третий слот   ·   Изучите ORION / PULSAR","Third slot   ·   Research ORION / PULSAR");
            else Show($"{slot}   ·   Пусто   /   B   Арсенал",$"{slot}   ·   Empty   /   B   Armory");
            return;
        }
        ActivatePrimary(id);
        if(Weapon.Id!=id)Equip(Kits[id],false);
        if(id!=nextWeapon&&(id==issuedSidearm||issue.Contains(id)))
        {nextWeapon=id;infantryDirty=true;}
        string name=Armory.Name(Kits[id],Side<0);
        Show($"{slot}   ·   {name}",$"{slot}   ·   {name}");
    }
}
