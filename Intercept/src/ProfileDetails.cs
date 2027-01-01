namespace CadDustLab;

internal readonly record struct ProfileDetail(string Title,string Current,string Incoming,string Result,bool Added,bool Conflict)
{
    internal static ProfileDetail[] Rows(ProfileMerge? plan,UiLanguage lang)
    {
        if(plan==null)return Array.Empty<ProfileDetail>();
        var local=plan.Local;
        var source=plan.Incoming;
        var rows=new List<ProfileDetail>();
        string L(string a,string b)=>lang.Pick(a,b);
        string Slot(int page)=>page==0?L("История","History"):L("Избранное ","Favorite ")+(page==1?"A":"B");
        string Gear(InfantryPreset? set)=>set==null?"—":set.Prism?Combat.EdgeName(set.Blade,lang):
            Armory.Name(set.Items[set.Start].Gun,set.East);
        foreach(var entry in source.Loadouts.OrderBy(f=>f.Kit.East).ThenBy(f=>f.Page))
        {
            var set=entry.Kit;
            var here=local.Loadouts.FirstOrDefault(e=>e.Page==entry.Page&&e.Kit.East==set.East)?.Kit;
            rows.Add(new(lang.Faction(set.East)+"   /   "+Slot(entry.Page),Gear(here),Gear(set),Gear(here??set),
                here==null,here!=null&&!here.Same(set)));
        }
        foreach(var unit in source.Vehicles.OrderBy(f=>f.East).ThenBy(f=>f.Unit))
        {
            string label=lang.Faction(unit.East)+"   /   "+Combat.ChassisName(unit.Unit,unit.East,lang);
            var here=local.Vehicles.FirstOrDefault(e=>e.Unit==unit.Unit&&e.East==unit.East);
            bool differs=here!=null&&!here.Kinds.SequenceEqual(unit.Kinds);
            rows.Add(new(label,here==null?"—":L("Есть","Saved"),differs?L("Другая схема","Different"):L("Есть","Saved"),
                here==null?L("Добавить","Add"):differs?L("Местная","Keep local"):L("Та же","Same"),here==null,differs));
        }
        foreach(var item in source.Career.Weapons.OrderBy(p=>p.Key,StringComparer.Ordinal))
        {
            int before=local.Career.Weapons.GetValueOrDefault(item.Key);
            var gun=Combat.Kits[item.Key];
            string label=Armory.Name(gun,false)+"   /   "+Armory.Name(gun,true);
            rows.Add(new(label,before+" XP",item.Value+" XP",Math.Max(before,item.Value)+" XP",before<item.Value,false));
        }
        return rows.ToArray();
    }
}
