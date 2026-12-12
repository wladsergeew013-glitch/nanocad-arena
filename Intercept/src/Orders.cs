namespace CadDustLab;

public readonly record struct Orders(bool Open,V Cursor,V? Rally,int Budget,int Owner,double Lift,int Tower,double Heading,double Rebuild)
{
    public static Orders Empty=>default;
    public const int Price=1200, MaxHealth=320;
}

public sealed partial class Combat
{
    public int TeamCredits {get;private set;}
    private int enemyCredits,owner,tower;
    private double lift,turn,nextZap,incomeAt,buildAt;
    private V cursor;
    private V? rally;
    public bool MapOpen {get;private set;}
    private int Side=>PlayerTeam==Team.CT?-1:1;
    private V TowerCenter=>Terminal.Center-new V(0,0,19);
    private Orders Field=>new(MapOpen,cursor,rally,TeamCredits,owner,lift,tower,turn,Math.Max(0,buildAt-Time));
    private void ResetOrders(bool manual)
    {
        StartIndustry(manual||RoundNumber==0);
        if(manual||RoundNumber==0)TeamCredits=enemyCredits=2400;
        else {TeamCredits=Math.Min(5000,TeamCredits+1100);enemyCredits=Math.Min(5000,enemyCredits+1100);}
        MapOpen=false;rally=null;owner=tower=0;lift=nextZap=turn=buildAt=0;
        cursor=new V(864,672,64.03);incomeAt=Time+WarmupDuration+5;
    }
    private void Command(int key)
    {
        if(key==27||key==0x43){MapOpen=false;return;}
        if(key>='4'&&key<='9'){Invest(key-'0',true);return;}
        if(key=='3'){
            if(owner==Side&&tower>0){
                if(towerTier>=home.Research||TeamCredits<800){Show("Нужны исследование и 800 очков","Research and 800 credits required");return;}
                towerTier++;tower+=120;TeamCredits-=800;Cue(Sound.Order);return;
            }
            Build(Side);return;
        }
        if(key!='1'&&key!='2')return;
        rally=key=='2'?scene.Navigation.Nearest(cursor).Center:null;
        foreach(var b in Bots.Where(b=>!b.Enemy)){b.Path.Clear();b.RepathAt=0;b.Avoid.Clear();}
        MapOpen=false;Cue(Sound.Order);
        if(rally!=null)Show("Отряд идёт к метке","Squad moving to waypoint");
        else Show("Отряд атакует точку","Squad attacking flag");
    }
    private bool AtGoal(Bot b)=>!b.Enemy&&rally is {} p?(p-b.Eye).Length<84:Terminal.Contains(b.Eye);
    private void Build(int side)
    {
        bool local=side==Side;
        if(owner!=side||tower>0||Time<buildAt||!CanFight||(local?TeamCredits:enemyCredits)<Orders.Price)
        {
            if(local)Show("Нужны свой флаг, свободная площадка и 1200 очков","Own the flag, a free pad and 1200 credits required");
            return;
        }
        if(local){TeamCredits-=Orders.Price;MapOpen=false;}
        else enemyCredits-=Orders.Price;
        towerTier=1;tower=Orders.MaxHealth;nextZap=Time+.5;Cue(Sound.Order);
        Show(local?"Башня отряда активна":"У врага башня! Сначала уничтожьте её",local?"Tower online":"Enemy tower online! Destroy it first");
    }
    private void DamageTower(double amount,bool personal)
    {
        if(tower<=0)return;
        tower=Math.Max(0,tower-(int)Math.Ceiling(amount));
        if(personal){Confirm(amount,tower==0);if(tower==0)Award(800);}
        if(tower!=0)return;
        buildAt=Time+8;Cue(Sound.Pulse);
        Show("Башня разрушена. Флаг доступен","Tower destroyed. Flag unlocked");
    }
    private bool AttackTower(Bot bot)
    {
        if(tower==0||owner==(bot.IsCt?-1:1)||(bot.Eye-TowerCenter).Length>600||
           scene.Trace(bot.Eye,TowerCenter)<.999)return false;
        var d=TowerCenter-bot.Eye;
        bot.Heading=Math.Atan2(d.X,d.Y);
        if(Time>=bot.NextShot)
        {
            bot.NextShot=Time+.44;
            TraceLight(bot.Eye-new V(0,0,12),TowerCenter,0xF9B868,true);
            DamageTower(12,false);
        }
        return true;
    }
    private void TowerTick(Player player)
    {
        if(Time>=incomeAt)
        {
            TeamCredits=Math.Min(5000,TeamCredits+(owner==Side?360:170));
            enemyCredits=Math.Min(5000,enemyCredits+(owner==-Side?360:170));incomeAt=Time+5;
        }
        if(owner==-Side&&tower==0&&Time>=buildAt)Build(-Side);
        if(tower<=0||Time<nextZap)return;
        V origin=TowerCenter+new V(0,0,10);
        nextZap=Time+.12;
        bool Visible(V eye)=>(eye-origin).Length<470&&scene.Trace(origin,eye)>.999;
        Bot? target=null;
        double nearest=double.MaxValue;
        foreach(var b in Bots)
        {
            if(!b.Alive||owner==(b.IsCt?-1:1)||!Visible(b.Eye))continue;
            double distance=(b.Eye-origin).Length;
            if(distance<nearest){target=b;nearest=distance;}
        }
        bool you=owner!=Side&&!Dead&&Visible(player.Eye)&&(player.Eye-origin).Length<nearest;
        if(!you&&target==null)return;
        V to=you?player.Eye:target!.Eye;
        turn=Math.Atan2(to.X-origin.X,to.Y-origin.Y);
        TraceLight(origin,to-new V(0,0,6),owner==1?0xFF8A61:0x5EFFE6,true);
        nextZap=Time+.32;
        if(you){HurtPlayer(8+3*towerTier,player,origin);if(Dead)Record(-1,0,owner<0,"NODE");}
        else Damage(target!,8+3*towerTier,false,to,item:"NODE");
    }

    private void CaptureFlag(bool west,bool east,double dt)
    {
        int arriving=west==east?0:west?1:-1;
        if(arriving!=0&&arriving!=owner&&tower==0)
        {
            lift=Compat.Clamp(lift+arriving*dt/4,-1,1);
            if(lift*arriving>=0 && owner!=arriving)owner=0;
            if(lift*arriving>=.99999)
            {
                owner=arriving;lift=owner;buildAt=Math.Max(buildAt,Time+(owner==Side?0:1.2));
                Cue(Sound.Zone);
                if(owner==Side){Award(700);Show("Флаг наш! C → 3  Построить башню","Flag secured! C → 3  Build tower");}
                else Show("Враг поднял флаг","Enemy flag raised");
            }
        }
        else if(arriving==owner&&owner!=0)lift=owner;
        var tick=Terminal.Tick(west,east,arriving==owner&&owner!=0?dt:0);
        Terminal=tick;
    }
}
