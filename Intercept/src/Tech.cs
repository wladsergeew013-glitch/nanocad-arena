namespace CadDustLab;

internal static class Tech
{
    internal const int Autopilot=21,InfluenceI=22,InfluenceII=23,FactoryReserve=24,Guidance=25,ContactFuse=26,Count=ContactFuse+1;
    internal const int IncomeStep=240;
    internal static bool IsInfluence(int index)=>index is InfluenceI or InfluenceII;
    internal static int ModuleGrade(int mask,bool armor)=>Has(mask,armor?2:8)?3:Has(mask,armor?1:7)?2:1;
    internal static int NextModuleTech(int grade,bool armor)=>grade>=3?-1:(armor?0:6)+grade;
    internal static bool Uncrewed(bool east,int mask)=>east||Has(mask,Autopilot);
    internal static double ReloadScale(int mask)=>Has(mask,20)?.75:Has(mask,19)?.85:1;
    internal static int Recruits(int mask)=>!Has(mask,3)?0:Has(mask,18)?2:1;
    // Capacities, never free units. The small shared-folder protocol keeps its
    // two extra slots per team. The solo tree opens 5 -> 8 -> 16 -> 32 -> 64.
    internal static int Places(int mask,bool network)=>network?Recruits(mask):
        !Has(mask,3)?0:!Has(mask,18)?3:!Has(mask,19)?11:!Has(mask,20)?27:59;
    internal static int NextManpower(int mask,bool network)=>!Has(mask,3)?3:!Has(mask,18)?18:
        network?-1:!Has(mask,19)?19:!Has(mask,20)?20:-1;
    internal static string RosterSize(int bots,bool rounds)
    {
        int small=(bots+1)/2,big=bots+1-small;
        var start=small==big?small.ToString():small+"/"+big;
        int gain=BattleSize.Extra(bots);
        return rounds||bots<3||gain==0?small+" × "+big:start+" → "+(small==big?(small+gain).ToString():(small+gain)+"/"+(big+gain));
    }
    internal static string Topic(int index,bool east,UiLanguage lang)
    {
        string L(string ru,string en)=>lang.Pick(ru,en);
        return index switch
        {
            0=>L("Пластины","Plating"),1=>L("Бастионы","Bastions"),2=>L("Цитадель","Citadel"),
            3=>L("Логистика","Logistics"),4=>Armory.Name(Combat.Kits["kite"],east),5=>Armory.Name(Combat.Kits["orion"],east),6=>L("Батарея","Battery"),
            7=>east?L("Сота","Hive"):L("Танк","Tank"),8=>east?L("Свод","Vault"):L("Летун","Flyer"),
            9=>L("Дозор","Sentry"),10=>L("Воздушный щит","Air shield"),11=>L("Перехват","Interception"),
            12=>L("Инвертор","Inverter"),13=>L("Институт","Institute"),14=>L("Энергосеть","Grid"),
            15=>east?L("Наниты","Nanites"):L("Медпункт","First aid"),16=>L("Рембригада","Service team"),
            17=>L("Реконструкция","Restoration"),
            18=>L("Резерв","Reserves"),19=>L("Синхронизация","Sync"),
            20=>L("Автоматика","Automation"),Autopilot=>L("Автопилот","Autopilot"),
            InfluenceI=>L("Влияние I","Influence I"),InfluenceII=>L("Влияние II","Influence II"),
            FactoryReserve=>L("Заводской резерв","Factory reserve"),
            Guidance=>L("Захват цели","Target lock"),ContactFuse=>L("Контактный подрыв","Contact fuse"),_=>"?"
        };
    }
    internal static int Price(int index)=>index switch
    {
        18=>22,19=>34,20=>64,Autopilot=>48,InfluenceI=>16,InfluenceII=>28,FactoryReserve=>36,Guidance=>18,ContactFuse=>24,
        _=>(index%3==0?12:index%3==1?24:38)+(index>=9?10:0)
    };
    internal static int LabTier(int index)=>index switch{Autopilot or ContactFuse=>3,InfluenceI or Guidance=>1,InfluenceII or FactoryReserve=>2,_=>1+index%3};
    internal static int Level(int mask,int row)=>System.Numerics.BitOperations.PopCount((uint)(mask>>(row*3))&7u);
    internal static bool Has(int mask,int index)=>(mask&(1<<index))!=0;
    internal static int Previous(int index)=>index switch{18=>3,Autopilot=>7,InfluenceI=>-1,InfluenceII=>InfluenceI,FactoryReserve=>6,Guidance or ContactFuse=>-1,_=>index%3==0?-1:index-1};
    internal static bool Eligible(int mask,int index)=>Previous(index)<0||Has(mask,Previous(index));
    internal static int Unlock(string id)=>id switch{"kite"=>4,"orion"=>5,_=>-1};
}
public sealed partial class Combat
{
    private void Study(Base b,int index,bool local)
    {
        void Note(string ru,string en){if(local)Show(ru,en);}
        void Block(string ru,string en){if(local)Cue(Sound.Locked);Note(ru,en);}
        if(index<0||index>=Tech.Count)return;
        if(index==Tech.Autopilot&&b.HQ==BaseFor(true).HQ){Block("Встроен в технику Коллектива","Built into Collective vehicles");return;}
        if(Tech.Has(b.Mask,index)){Block("Уже изучено","Already researched");return;}
        if(b.HQ.Lab<Tech.LabTier(index))
        {Block($"Нужна лаборатория {Tech.LabTier(index)}   /   M → J",$"Requires laboratory {Tech.LabTier(index)}   /   M → J");return;}
        if(index==18&&!Tech.Has(b.Mask,3)){Block("Сначала изучите логистику","Research Logistics first");return;}
        if(!Tech.Eligible(b.Mask,index)){Block("Сначала откройте предыдущий узел","Requires previous node");return;}
        int cost=Tech.Price(index);
        if(b.Science<cost){Block("Не хватает очков исследований","Need more research points");return;}
        if(!Pay(b,Purchase.Study,0,research:cost,item:index))return;
        b.Mask|=1<<index;
        if(index is 1 or 2 or 7 or 8)
        {
            // Improve each fitted part in place. Duplicate machines may have
            // different guns, crews, targets and cooldowns.
            bool east=b.HQ==BaseFor(true).HQ;
            for(int unit=1;unit<b.HQ.Equipment.Length;unit++)
            {
                var equipment=b.HQ.Equipment[unit];
                equipment.Spec=equipment.Spec.WithTech(unit,east,b.Mask);
            }
            foreach(var chassis in b.Vehicles)
                if(chassis.Unit>0)chassis.GearSet=chassis.GearSet.WithTech(chassis.Unit,east,b.Mask);
        }
        if(index<3){b.MaxIntegrity+=400;b.Integrity+=400;}
        int joined=index is 3 or 18 or 19 or 20?Recruit(local,index):0;
        if(index==6){b.Power+=30;b.HQ.GridAccount.Battery+=30;}
        if(local)
        {
            Cue(Sound.Buy);
            if(index==Tech.ContactFuse)Note("Осколочные гранаты взрываются при попадании во врага","Frag grenades explode on enemy contact");
            else if(index==Tech.Guidance)Note("Захват цели   /   Удерживайте технику в прицеле 0,68 с","Target lock   /   Keep a vehicle in the sight for 0.68 s");
            else if(index==Tech.FactoryReserve)Note("Заводской резерв   /   Выбор модели   M → V → U / O","Factory reserve   /   Select model   M → V → U / O");
            else if(index==Tech.Autopilot)Note("Автопилот готов   /   Пилоты возвращаются в отряд","Autopilot ready   /   Pilots return to the squad");
            else if(joined>0)Note($"В отряде новый боец  #{joined:00}",$"New squad member  #{joined:00}");
            else Note("Исследование завершено","Research complete");
        }
    }
    private static readonly int[] Development={3,18,6,Tech.InfluenceI,19,0,7,Tech.FactoryReserve,Tech.InfluenceII,4,1,20,9,Tech.Guidance,15,8,5,12,Tech.ContactFuse,Tech.Autopilot,2,10,13,16,11,14,17};
    private string KitFor(Bot b,int mask)
    {
        if(Progression)return Army.Kit(Deployed(b),mask,b.Rank);
        string id=b.Template switch{
            1=>b.Rank>=2?"orion":"scout",
            2=>b.Rank>=1?"cyclone":"m249",
            3=>b.Rank>=2?"comet":"aug",
            _=>b.Rank==0?SquadKits[(b.Id-1)%SquadKits.Length]:
                b.Role==1?"m249":b.Role==2?"vesper":b.Id%3==0?"kite":b.Rank>=2?"comet":"aug"};
        if(Progression&&Kits[id].Category==5&&Math.Max(BaseFor(b.IsCt).Gear,b.Rank)<2)
            return id=="m249"?"ump45":id=="cyclone"?"mp5":"aug";
        int gate=Tech.Unlock(id);
        return gate<0||Tech.Has(mask,gate)?id:id=="kite"?"galil":"scout";
    }
}
