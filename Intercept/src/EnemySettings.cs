namespace CadDustLab;

public sealed partial record CombatSnapshot
{
    public bool NetworkMatch {get;init;}
    public int EnemyHealth {get;init;}=100;
    public int EnemyDamage {get;init;}=100;
    public int? EnemyIncome {get;init;}
}

public sealed partial class Combat
{
    private int enemyHealth=100,enemyDamage=100;
    private int? enemyIncome;
    internal bool LocalChallenge=>link==null;
    private int HealthScale=>LocalChallenge?enemyHealth:100;
    private int DamageScale=>LocalChallenge?enemyDamage:100;
    private int RatedHealth(Bot b,int amount=100)
    {
        if(Progression&&b.IsCt&&BotArmor(b)==Plating.Heavy)
            amount=amount<=100?(amount*InterceptorLife+50)/100:InterceptorLife+amount-100;
        return !b.Enemy?amount:(amount*HealthScale+50)/100;
    }
    private int MaxLife(Bot b)=>RatedHealth(b,100+BaseFor(b.IsCt).Gear*10);
    private double FirePower(double raw,Bot? shooter)=>shooter is {Enemy:true}&&DamageScale!=100?raw*DamageScale/100:raw;

    // Keep the wounded fraction across live changes, including a change
    // of side. In particular a setting must never revive a dead unit.
    private static void ConvertHealth(Bot unit,int oldPercent,int nextPercent)
    {
        if(unit.Health>0&&oldPercent!=nextPercent)unit.Health=unit.Health*nextPercent/oldPercent;
    }
    private void ConvertRoster(int before,int after)
    {
        if(before!=after)foreach(var b in Bots)if(b.Enemy)ConvertHealth(b,before,after);
    }

    private bool TuneEnemy(int key)
    {
        if((key<'5'||key>'9')&&key!='X'&&key!='R')return false;
        if(!LocalChallenge)return true;
        int hp=enemyHealth,fire=enemyDamage;
        int? income=enemyIncome;
        switch(key)
        {
            case '5':case '6':hp=Challenge.Step(hp,key=='5'?-1:1);break;
            case '7':case '8':fire=Challenge.Step(fire,key=='7'?-1:1);break;
            case '9':case 'X':
                if(!Progression||BotCount<3)return true;
                income=Challenge.StepBonus(income,key=='9'?-1:1);break;
            case 'R':hp=fire=100;income=null;break;
            default:return false;
        }
        if(hp==enemyHealth&&fire==enemyDamage&&income==enemyIncome)return true;
        ConvertRoster(enemyHealth,hp);
        enemyHealth=hp;enemyDamage=fire;enemyIncome=income;
        JournalEvent($"Сложность   /   HP {hp}%   /   Урон {fire}%   /   Доход +{OpponentBonus}%");
        ControlsChanged?.Invoke();
        return true;
    }
}
