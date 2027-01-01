namespace CadDustLab;

// The desktop and model-space lobbies share one editor, including the
// click targets. Only committing the editor changes the pending match.
internal sealed class DifficultyEditor
{
    internal CombatPreferences Settings {get;private set;}
    private readonly bool economy;
    private readonly UiLanguage language;
    private int selected;
    internal DifficultyEditor(MatchPlan initial,UiLanguage language)
    {
        Settings=initial.TeamSettings;
        this.language=language;
        economy=!initial.Map.Demolition&&Settings.BotCount>=3;
    }
    internal int Hit(double x,double y)
    {
        if(x<0||x>=560||y<0||y>=450)return -1;
        if(y>=390)return x<260?'R':13;
        for(int i=0;i<(economy?4:3);i++)
            if(y>=56+66*i&&y<116+66*i)return 1024+2*i+(x<398?0:1);
        return -1;
    }
    internal int Input(int code)
    {
        if(code==27)return -1;
        if(code is 13 or 'H')return 1;
        var p=Settings;
        int n=economy?4:3;
        if(code=='R')
        {
            Settings=p with{EnemyHealth=null,EnemyDamage=null,EnemyIncome=null};return 0;
        }
        if(code is 38 or 40 or 9){selected=(selected+(code==38?-1:1)+n)%n;return 0;}
        int sign=code switch{37 or KeyActions.NextWeapon=>-1,39 or KeyActions.PreviousWeapon or 32=>1,_=>0};
        if(code>=1024&&code<1024+2*n){selected=(code-1024)/2;sign=(code&1)==0?-1:1;}
        if(sign==0)return 0;
        int? Shift(int? current)
        {
            int value=Challenge.Step(current??100,sign);return value==100?null:value;
        }
        Settings=selected switch{
            0=>p with{Difficulty=(p.Difficulty+sign+4)%4},
            1=>p with{EnemyHealth=Shift(p.EnemyHealth)},
            2=>p with{EnemyDamage=Shift(p.EnemyDamage)},
            _=>p with{EnemyIncome=Challenge.StepBonus(p.EnemyIncome,sign)}
        };
        return 0;
    }
    internal void Draw(int x,int y,int hover,Action<int,int,int,int,int> box,Action<int,int,string,int,int> text)
    {
        const int mint=0x65F4D6,white=0xEDF6FA,dim=0xADCAD9,ink=0x0B1924;
        string L(string a,string b)=>language.Pick(a,b);
        var p=Settings;
        var skill=Combat.BotSkills[p.Difficulty];
        box(x,y,560,450,ink);
        text(x+16,y+28,L("СЛОЖНОСТЬ","DIFFICULTY"),23,mint);
        text(x+371,y+28,L("Esc  Отмена","Esc  Cancel"),17,dim);
        void Row(int index,string name,string note,string value)
        {
            int top=y+56+66*index,left=1024+index*2;
            bool focus=hover==left||hover==left+1||hover<0&&selected==index;
            box(x,top,560,60,focus?0x204255:0x142A3C);
            if(focus)box(x,top,4,60,mint);
            text(x+15,top+17,name,19,white);
            text(x+15,top+40,note,15,dim);
            for(int j=0;j<2;j++)
            {
                int a=x+269+j*236;
                box(a,top+5,50,50,hover==left+j?0x3B6981:0x223D51);
                text(a+17,top+28,j==0?"−":"+",23,mint);
            }
            text(x+412-value.Length*6,top+27,value,19,0xFFDC87);
        }
        Row(0,L("Реакция ботов","Bot reaction"),Challenge.Response(p.Difficulty,language),L(skill.Name,skill.EnglishName));
        Row(1,L("Здоровье врагов","Enemy health"),L("Пехота   /   50–200%","Infantry   /   50–200%"),(p.EnemyHealth??100)+"%");
        Row(2,L("Урон врагов","Enemy damage"),L("Пехота   /   50–200%","Infantry   /   50–200%"),(p.EnemyDamage??100)+"%");
        if(economy)Row(3,L("Доход врагов","Enemy income"),L("Влияние и металл","Influence and metal"),
            (p.EnemyIncome==null?L("Авто ","Auto "):"")+"+"+(p.EnemyIncome??Challenge.Bonus(p.Difficulty,p.BotCount,true))+"%");
        text(x+14,y+343,L("Множители действуют в одиночном матче.","Modifiers apply to solo matches."),17,dim);
        text(x+14,y+369,L("Стрелки   Выбор и настройка","Arrow keys   Select and adjust"),16,dim);
        box(x,y+390,255,60,hover=='R'?0x365F74:0x1D374B);
        text(x+18,y+418,L("R   Сбросить бонусы","R   Reset modifiers"),18,white);
        box(x+260,y+390,300,60,hover==13?0xADFFF0:mint);
        text(x+287,y+418,L("Enter   Применить","Enter   Apply"),20,ink);
    }
}
