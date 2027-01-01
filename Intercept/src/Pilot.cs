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
    internal static Plating Chassis(int unit)=>Titan.Is(unit)||unit is 2 or 4?Plating.Tank:unit==3?Plating.Flyer:Plating.Scout;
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
    internal static bool SupportsHeavy(bool east,int armor)=>armor==2||!east&&armor==1;
    private double Mobility=>Demolition?1:Infiltrator?1.32:Stride*((skills&1)!=0?1.09:1);
    // Powered armour has one rated speed, independent of either arm's mass.
    internal const int InterceptorLife=80;
    internal const double InterceptorStride=.88,FrameStride=.82;
    private int LifeLimit=>Interceptor?InterceptorLife:100;
    private double Stride=>Interceptor?InterceptorStride:Progression&&Side>0&&suit==2?FrameStride:
        Progression&&Side>0&&suit==1&&Weapon.Category==5?.66:suit==2?.45:suit==1?.9:1;
    private double WalkSpeed=>Interceptor?240:Progression&&Side>0&&(suit==2||suit==1&&Weapon.Category==5)?240:
        Scoped&&Weapon.Rule.ZoomSpeed>0?Weapon.Rule.ZoomSpeed:Weapon.Rule.Speed;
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
        if(key=='8'&&Interceptor)
        {
            if(!CanBuy||Dead){Show("Модули меняются на базе","Fit modules at base");return;}
            jetModules=(jetModules+1)&3;boosterAt=Time+5;
            RememberInfantry();Cue(Sound.Shift);
            string line=JumpPack.Ability(jetModules,Language);
            Show(line,line);return;
        }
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
        if(Progression&&!SupportsHeavy(Side<0,n)&&HeavyEquipped)
        {Show("Сначала снимите тяжёлое снаряжение   /   Backspace","Remove heavy gear first   /   Backspace");return;}
        if(!Attained(SuitXP(n)))return;
        bool restore=Infiltrator,changed=suit!=n;
        FitSuit(n);
        if(restore&&!Interceptor)Equip(Kits[primary!=""?primary:secondary!=""?secondary:"knife"],false);
        if(changed)RememberInfantry();
        Show("Костюм выбран. Заряд при выходе в бой","Suit selected. Recharges on deployment");
    }
    private int SuitXP(int n)=>(licenses&(1<<n))!=0?0:n switch{2=>100,3=>70,_=>0};
    private void FitSuit(int n)
    {
        if((licenses&(1<<n))==0)Armor=SuitArmor(n);
        else if(suit!=n)Armor=Math.Min(Armor,SuitArmor(n));
        licenses|=1<<n;
        if(suit!=n){HideLeft();exoHand=PortHand.Pair;Scoped=false;}
        if(suit!=n){paidBurn=0;highWater=double.NegativeInfinity;holdLift=0;thrusting=false;boosterAt=Time+5;}
        int limit=LifeLimit;
        veilEnd=0;suit=n;
        // Switching suits must not be a free heal. Preserve a full bar or
        // the injured fraction, rounding down to prevent repeated increases.
        if(Health>0&&limit!=LifeLimit)Health=Math.Max(1,Math.Min(Health,limit)*LifeLimit/limit);
        if(!Dead&&Interceptor&&Weapon.Shape=="knife")Equip(Kits[RangedKit()],false);
    }
    private void ResetPilot()
    {
        ResetArms();jetModules=0;waveReady=0;waveTime=-100;ResetTurbines(true);veilEnd=veilReady=0;suit=points=skills=xp=0;licenses=1;stored.Clear();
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
        if(Infiltrator&&model.Shape!="knife"||Interceptor&&model.Shape=="knife")return false;
        if(model.Id=="salvo"&&!Progression)
        {
            if(warn)Show("Доступна в «Завоевании»","Conquest only");
            return false;
        }
        if(!Progression||model.Category!=5||SupportsHeavy(Side<0,suit))return true;
        if(warn)
        {
            if(Side>0)Show("Средняя или тяжёлая броня    B / 8","Medium or heavy suit    B / 8");
            else Show("Нужен тяжёлый костюм    B / 8 / 3","Heavy suit required    B / 8 / 3");
        }
        return false;
    }
    private double BotPace(Bot bot)
    {
        double stun=bot.DisruptedUntil>Time?.55:1;
        if(Scout(bot))return 1.32*stun;
        if(!Progression)return 1;
        var plate=BotArmor(bot);
        if(plate==Plating.Heavy)return (bot.IsCt?InterceptorStride:FrameStride)*stun;
        return (!bot.IsCt&&plate==Plating.Medium&&Kits.TryGetValue(bot.WeaponId,out var gun)&&gun.Category==5?.66:1)*stun;
    }
    private Plating BotArmor(Bot b)
    {
        if(Scout(b)||Progression&&b!=seat&&(b.Pilot||b.CrewKit))return Plating.Light;
        if(Progression&&b!=seat)
        {
            switch(Deployed(b))
            {
                case Troop.Engineer:case Troop.Medic:return Plating.Light;
                case Troop.Line:return Plating.Medium;
                case Troop.Heavy:return Plating.Heavy;
            }
        }
        if(Progression&&b==seat&&Kits.TryGetValue(b.WeaponId,out var w)&&w.Category==5)return Plating.Heavy;
        var gear=Math.Max(BaseFor(b.IsCt).Gear,b.Rank);
        return gear>=3&&b.Role==0&&(!Progression||b==seat)?Plating.Heavy:gear>=2?Plating.Medium:Plating.Light;
    }
}
