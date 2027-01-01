namespace CadDustLab;

internal readonly record struct CombatPreferences(int BotCount,int Difficulty,int InterfaceSize,
    int MouseSensitivity,Team Side,UiLanguage Language,bool TeamColorOutlines)
{
#if INTERCEPT
    public bool LeftHanded {get;init;}=false;
    public int? EnemyHealth {get;init;}=null;
    public int? EnemyDamage {get;init;}=null;
    public int? EnemyIncome {get;init;}=null;
    public int? Impact {get;init;}=null;
#endif
}

public sealed partial class Combat
{
    public const int SettingsMenu=6,DifficultyMenu=9,BotCountMenu=10,InterfaceMenu=11,SensitivityMenu=12;
    public int BotCount {get;private set;}=9;
    public int PendingBotCount {get;private set;}=9;
    public const int MaximumInterfaceSize=4;
    public int InterfaceSize {get;private set;}=MaximumInterfaceSize;
    public const int DefaultSensitivity=10,MaximumSensitivity=100;
    public int MouseSensitivity {get;private set;}=DefaultSensitivity;
    public string SensitivityEntry {get;private set;}="";
    public bool SensitivityError {get;private set;}
    public bool LanguageFromSettings {get;private set;}
#if INTERCEPT
    public int MaxBots=>Progression&&link==null?BattleSize.Max:
        Math.Min(BattleSize.Network,Math.Min(scene.CounterSpawns.Length,scene.TerroristSpawns.Length)*2-1);
#else
    private const int BotLimit=9;
    public int MaxBots=>Math.Min(BotLimit,Math.Min(scene.CounterSpawns.Length,scene.TerroristSpawns.Length)*2-1);
#endif
    internal CombatPreferences Preferences=>new(BotCount,Difficulty,InterfaceSize,MouseSensitivity,PlayerTeam,Language,TeamColorOutlines)
#if INTERCEPT
        {LeftHanded=LeftHanded,EnemyHealth=enemyHealth==100?null:enemyHealth,
         EnemyDamage=enemyDamage==100?null:enemyDamage,EnemyIncome=enemyIncome,Impact=ShakePercent==StandardShake?null:ShakePercent}
#endif
        ;
    private int? requestedBotCount;
    public static double InterfaceScale(int size)=>Compat.Clamp(size,1,MaximumInterfaceSize) switch{1=>.55,2=>.7,3=>.85,_=>1};
    private void OpenLanguageMenu(bool fromSettings)
    {LanguageFromSettings=fromSettings;Menu=LanguageMenu;Scoped=false;}
    private void FinishLanguageMenu()
    {int destination=LanguageFromSettings?SettingsMenu:-1;CloseMenu();Menu=destination;}
    private bool HandleSettings(int key)
    {
        if(key==0x48){Menu=Menu==SettingsMenu||Menu>=DifficultyMenu?-1:SettingsMenu;Scoped=false;return true;}
        // Consume numeric editing before the ordinary "0 = back" menu shortcut.
        if(Menu==SensitivityMenu)
        {
            if(key==27){Menu=SettingsMenu;SensitivityEntry="";SensitivityError=false;}
            else if(key==8){if(SensitivityEntry.Length>0)SensitivityEntry=SensitivityEntry.Substring(0,SensitivityEntry.Length-1);SensitivityError=false;}
            else if(key==13)
            {
                if(int.TryParse(SensitivityEntry,out int value)&&value>=1&&value<=MaximumSensitivity)
                {
#if INTERCEPT
                    SetSensitivity(value);
#else
                    MouseSensitivity=value;
#endif
                    Menu=SettingsMenu;SensitivityError=false;
                }
                else SensitivityError=true;
            }
            else if(key>=0x30&&key<=0x39&&SensitivityEntry.Length<3)
            {SensitivityEntry+=(char)key;SensitivityError=false;}
            return true;
        }
        if(Menu!=SettingsMenu&&Menu<DifficultyMenu)return false;
        if(key==27||key==0x30){Menu=Menu==SettingsMenu?-1:SettingsMenu;return true;}
        if(Menu==SettingsMenu)
        {
            switch(key)
            {
                case 0x31:Menu=DifficultyMenu;break;
                case 0x32:PendingBotCount=BotCount;Menu=BotCountMenu;break;
                case 0x33:TeamColorOutlines=!TeamColorOutlines;break;
                case 0x34:Menu=InterfaceMenu;break;
                case 0x35:OpenLanguageMenu(true);break;
                case 0x36:SensitivityEntry="";SensitivityError=false;Menu=SensitivityMenu;break;
            }
        }
        else if(Menu==DifficultyMenu&&key>=0x31&&key<=0x34){SetDifficulty(key-0x31);Menu=SettingsMenu;}
        else if(Menu==InterfaceMenu&&key>=0x31&&key<=0x30+MaximumInterfaceSize)InterfaceSize=key-0x30;
        else if(Menu==BotCountMenu)
        {
#if INTERCEPT
            if(key is 0x31 or 0x32)PendingBotCount=BattleSize.Change(PendingBotCount,key==0x31?-1:1,Demolition,MaxBots,false);
#else
            if(key==0x31)PendingBotCount=Math.Max(1,PendingBotCount-1);
            if(key==0x32)PendingBotCount=Math.Min(MaxBots,PendingBotCount+1);
#endif
            if(key==0x33)requestedBotCount=PendingBotCount;
        }
        return true;
    }
    public void SetBotCount(int count,Player player)
    {
        int next=Compat.Clamp(count,1,MaxBots);
        if(next==BotCount){Menu=SettingsMenu;return;}
        BotCount=PendingBotCount=next;
        BalanceBots();RestartRound(player,true);
    }
    private void BalanceBots()
    {
        while(Bots.Count>BotCount)Bots.RemoveAt(Bots.Count-1);
        while(Bots.Count<BotCount)Bots.Add(new Bot{Id=Bots.Count+1});
        int total=BotCount+1;
        int ct=total/2+((total%2!=0&&random.Next(2)==0)?1:0);
        int ctBots=ct-(PlayerTeam==Team.CT?1:0);
        int ctIndex=0,tIndex=0;
        foreach(var bot in Bots)
        {
            bot.IsCt=bot.Id<=ctBots;bot.Enemy=bot.IsCt!=(PlayerTeam==Team.CT);
#if INTERCEPT
            var spawns=OpeningPositions(bot.IsCt);
#else
            var spawns=bot.IsCt?scene.CounterSpawns:scene.TerroristSpawns;
#endif
            int index=bot.IsCt?ctIndex++:tIndex++;
            // Reserve the actual player's spawn (slot 4) on their side.
            if(!bot.Enemy&&index>=Math.Min(4,spawns.Length-1))index++;
            bot.Home=scene.GroundNear(spawns[Math.Min(index,spawns.Length-1)]);
            bot.Eye=bot.Home;bot.WeaponId=bot.IsCt?"m4a1":"ak47";
            bot.Heading=random.NextDouble()*Math.PI*2;bot.NextShot=3+bot.Id*.15;
        }
    }
}
