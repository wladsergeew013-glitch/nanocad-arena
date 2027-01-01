namespace CadDustLab;
public enum DamageType { Standard, Rapid, Plasma, Siege, Air, Heat, Acid, Collision, Blade, Ambush, RocketContact }
public enum Plating { Light, Medium, Heavy, Scout, Tank, Flyer }
public readonly record struct Pilot(int Suit,int Licenses,int Points,int Skills,int XP,int Capacity,string[] Stored,bool Open);
public sealed partial record CombatSnapshot { public Pilot Pilot {get;init;} }
public static class Balance
{
    // Dimensionless multipliers for fictional classes. Rows follow DamageType.
    private static readonly double[,] impact={
        {1,.50,.32,.16,0,0},
        {1.24,.53,.24,.12,0,0},
        {.79,.85,.96,.96,.72,.92},
        {.62,.69,.79,1.33,1.54,.56},
        {0,0,0,0,0,1.72},
        {1.31,.68,.30,0,0,0},
        {.79,.90,1.12,0,0,0},
        {1,.62,.32,0,0,0},
        {1,.76,.52,0,0,0},
        {1,1,1,0,0,0},
        // Nose of a single-use rocket striking an operator. Near misses
        // and anti-vehicle damage still use the Siege row.
        {1.15,1.10,.79,1.33,1.54,.56}
    };
    public static double Factor(DamageType type,Plating armor)=>impact[(int)type,(int)armor];
    internal static DamageType Impact(WeaponSpec model)=>model.Shape switch{
        "rocket"=>DamageType.Siege,"rotor" or "machinegun" or "smg"=>DamageType.Rapid,
        "flare"=>DamageType.Heat,"acid"=>DamageType.Acid,"pulse" or "vapor"=>DamageType.Plasma,_=>model.Id=="kite"?DamageType.Plasma:DamageType.Standard};
    // Weapon identity matters. A KITE rifle is plasma against shields,
    // but does not have the heavy emitter used by PHASE or COMET.
    internal static double AgainstHull(WeaponSpec model,Plating target)=>
        model.Shape is "rocket" or "vapor" or "pulse" ? Factor(Impact(model),target):
        target!=Plating.Scout||model.Shape=="knife" ? 0:
        Factor(model.Id=="kite"?DamageType.Standard:Impact(model),target);
    internal static int GuardLoss(DamageType type,int value)=>type switch
    {
        DamageType.Heat=>(value+3)/4,DamageType.Acid=>value+(value+3)/4,
        DamageType.Plasma=>value,_=>value/2
    };
    // Armour remains effective even after the shield has discharged.
    // Shield overflow is proportional, so a last point cannot stop a heavy hit.
    internal static int InfantryHit(double raw,DamageType kind,Plating suit,ref int shield)
    {
        if(raw<=0||Factor(kind,suit)==0)return 0;
        if(kind is DamageType.Ambush or DamageType.Blade or DamageType.Collision)
            return Math.Max(1,(int)Math.Round(raw*Factor(kind,suit),MidpointRounding.AwayFromZero));
        int drain=Math.Max(1,GuardLoss(kind,(int)Math.Ceiling(raw)));
        int spent=Math.Min(shield,drain);
        shield-=spent;
        double intercept=kind switch{DamageType.Plasma=>.40,DamageType.Acid=>.15,DamageType.RocketContact=>.18,_=>.28};
        double hit=raw*Factor(kind,suit)*(1-intercept*spent/drain);
        return hit<=0?0:Math.Max(1,(int)Math.Round(hit,MidpointRounding.AwayFromZero));
    }
    internal static Plating Chassis(int unit)=>unit is 2 or 4?Plating.Tank:unit==3?Plating.Flyer:Plating.Scout;
}
public sealed partial class Combat
{
    private bool suitOpen;
    private bool Progression=>Rounds&&!Demolition;
    internal static int UnlockXP(string id)=>id switch
    {
        "deagle" or "tmp" or "xm1014"=>35,
        "vesper" or "scout" or "m249" or "arc"=>60,
        "awp" or "comet" or "aurora"=>100,
        "kite" or "cyclone" or "moss"=>150,
        "orion" or "phase"=>210,"salvo"=>250,
        _=>0
    };
    internal static int ModuleXP(int slot)=>slot switch{2=>35,3=>70,4=>70,_=>0};
    private bool Attained(int amount)
    {
        if(xp>=amount)return true;
        Show($"Для открытия нужно {amount} XP   /   Ещё {amount-xp} XP",$"Unlock at {amount} XP   /   {amount-xp} more XP");
        return false;
    }
    private int suit,licenses=1,points,skills,xp;
    private readonly List<string> stored=new(2);
    private int Capacity=>Demolition?1:Tech.Has(home.Mask,5)?3:Tech.Has(home.Mask,4)?2:1;
    private Pilot PilotView()=>new(suit,licenses,points,skills,xp,Capacity,stored.ToArray(),suitOpen);
    internal static int SuitArmor(int level)=>level==2?160:level==1?100:level==3?50:0;
    private double Mobility=>Demolition?1:Infiltrator?1.32:(suit==2?.45:suit==1?.9:1)*((skills&1)!=0?1.09:1);
    private void Train(int amount)
    {
        if(!Progression)return;
        int previous=xp/100;xp+=amount;
        if(xp/100<=previous||previous>=3)return;
        points++;Cue(Sound.Order);
        Show("Новый навык   /   B   8","New skill   /   B   8");
    }
    private void SuitAction(int key)
    {
        if(careerOpen){CareerRoleKey(key);return;}
        if(key=='9'&&CareerBook is {} service)
        {
            careerOpen=true;focusAlternative=service.Alternative;focusRole=service.Active==CareerRole.None?CareerRole.Assault:service.Active;
            Cue(Sound.Panel);return;
        }
        if(key is '0' or 27){suitOpen=false;return;}
        if(key=='7'&&Progression&&PlayerTeam==Team.CT)
        {
            if(AtGun||singleReady||projecting||Driving){Show("Сначала выйдите из режима поддержки","Exit support first");return;}
            if(HeavyEquipped){Show("Сначала снимите тяжёлый комплект","Remove heavy equipment first");return;}
            if(!Attained(70))return;
            FitSuit(3);Equip(Kits["knife"],false);suitOpen=false;RememberInfantry();
            Show("Призма    /    Z    Маскировка на 6 с","Prism    /    Z    Cloak for 6 s");return;
        }
        int n=key-'1';
        if(n<0||n>5)return;
        if(n>=3)
        {
            int bit=1<<(n-3);
            if((skills&bit)!=0||points==0){Show("Нужен свободный навык","Need a skill point");return;}
            points--;skills|=bit;Cue(Sound.Buy);return;
        }
        if(Progression&&n!=2&&HeavyEquipped)
        {Show("Сначала снимите тяжёлое снаряжение   /   Backspace","Remove heavy gear first   /   Backspace");return;}
        if(!Attained(SuitXP(n)))return;
        bool restore=Infiltrator,changed=suit!=n;
        FitSuit(n);
        if(restore)Equip(Kits[primary!=""?primary:secondary!=""?secondary:"knife"],false);
        if(changed)RememberInfantry();
        Show("Костюм выбран. Заряд при выходе в бой","Suit selected. Recharges on deployment");
    }
    private int SuitXP(int n)=>(licenses&(1<<n))!=0?0:n switch{2=>100,3=>70,_=>0};
    private void FitSuit(int n)
    {
        if((licenses&(1<<n))==0)Armor=SuitArmor(n);
        else if(suit!=n)Armor=Math.Min(Armor,SuitArmor(n));
        licenses|=1<<n;
        veilEnd=0;suit=n;
    }
    private void ResetPilot()
    {
        veilEnd=veilReady=0;suit=points=skills=xp=0;licenses=1;stored.Clear();
    }
    private void StowOrDrop(WeaponSpec next)
    {
        string previous=next.Category==1?secondary:primary;
        if(previous.Length==0)return;
        if(next.Category>1&&stored.Count+1<Capacity){stored.Add(previous);primary="";}
        else DropOwned(previous,lastEye,lastYaw,0);
    }
    private bool HeavyEquipped=>(primary!=""&&Kits[primary].Category==5)||stored.Any(id=>id!=""&&Kits[id].Category==5);
    private bool Fits(WeaponSpec model,bool warn)
    {
        if(Infiltrator&&model.Shape!="knife")return false;
        if(model.Id=="salvo"&&!Progression)
        {
            if(warn)Show("Доступна в «Завоевании»","Conquest only");
            return false;
        }
        if(!Progression||model.Category!=5||suit==2)return true;
        if(warn)Show("Нужен тяжёлый костюм    B / 8 / 3","Heavy suit required    B / 8 / 3");
        return false;
    }
    private double BotPace(Bot bot)=>Scout(bot)?1.32:Progression&&BotArmor(bot)==Plating.Heavy?.45:1;
    private Plating BotArmor(Bot b)
    {
        if(Scout(b))return Plating.Light;
        if(Progression&&b!=seat&&Deployed(b)==Troop.Heavy)return Plating.Heavy;
        if(Progression&&b==seat&&Kits.TryGetValue(b.WeaponId,out var w)&&w.Category==5)return Plating.Heavy;
        var gear=Math.Max(BaseFor(b.IsCt).Gear,b.Rank);
        return gear>=3&&b.Role==0&&(!Progression||b==seat)?Plating.Heavy:gear>=2?Plating.Medium:Plating.Light;
    }
}
