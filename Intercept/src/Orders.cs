namespace CadDustLab;

public readonly record struct Orders(bool Open,V Cursor,V? Rally,int Budget,bool Tree)
{
    public bool Garage {get;init;}=default;
    public bool Airdrop {get;init;}=default;
    public bool Armored {get;init;}=default;
    public static Orders Empty=>default;
    public const int Price=1200, MaxHealth=320;
}

public sealed partial class Combat
{
    public int TeamCredits {get;private set;}
    private int enemyCredits;
    private double incomeAt;
    private V cursor;
    private V? rally;
    private bool treeOpen,garageOpen,airdrop,armored;
    public bool MapOpen {get;private set;}
    private int Side=>PlayerTeam==Team.CT?-1:1;
    private Orders Field=>new(MapOpen,cursor,rally,TeamCredits,treeOpen){Garage=garageOpen,Airdrop=airdrop,Armored=armored};
    private void ResetOrders(bool manual)
    {
        ResetSectors();ResetSupport();
        StartIndustry(manual||RoundNumber==0);
        TeamCredits=enemyCredits=2400;
        garageOpen=airdrop=armored=MapOpen=treeOpen=false;rally=null;
        cursor=Strongholds.Approach(Side<0)+new V(Side*138,0,0);incomeAt=Time+WarmupDuration+5;
    }
    private void Command(int key)
    {
        if(Dead&&!treeOpen){DeployKey(key);return;}
        if(garageOpen)
        {
            if(key=='C'){CloseMenu();return;}
            if(key is 'V' or '0' or 27){garageOpen=false;return;}
            if(key is >= '7' and <= '9')Invest(key-'0',true);
            if(key=='X'&&Side>0)airdrop=!airdrop;
            return;
        }
        if(treeOpen)
        {
            if(key=='C'){MapOpen=treeOpen=false;return;}
            if(key=='0'||key==27){treeOpen=false;return;}
            if(key>='1'&&key<='9')Study(home,key-'1',true);
            return;
        }
        if(key==27||key=='C'){MapOpen=false;return;}
        if(key=='V'){garageOpen=true;return;}
        if(key=='X'&&Side>0){airdrop=!airdrop;return;}
        if(key=='5'){treeOpen=true;return;}
        if(key=='0'){Deploy(Side<0,cursor,true);return;}
        if(key>='4'&&key<='9'){Invest(key-'0',true);return;}
        if(key=='3'){BuildDefense(true);return;}
        if(key!='1'&&key!='2')return;
        rally=key=='2'?scene.Navigation.Nearest(cursor).Closest(cursor):null;
        foreach(var b in Bots.Where(b=>!b.Enemy))
        {
            b.Path.Clear();b.RepathAt=0;b.Avoid.Clear();AssignTask(b);
        }
        MapOpen=false;Cue(Sound.Order);
        if(rally!=null)Show("Отряд идёт к метке","Squad moving to waypoint");
        else Show("Отряд действует самостоятельно","Squad on autonomous orders");
    }
}
