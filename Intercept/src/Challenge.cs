namespace CadDustLab;
internal static class Challenge
{
    internal static bool Valid(int? value)=>!value.HasValue||value is >=50 and <=200&&value%10==0;
    internal static bool ValidBonus(int? n)=>!n.HasValue||n is >=0 and <=50&&n%5==0;
    internal static int Step(int percent,int sign)=>Math.Clamp(percent+sign*10,50,200);
    internal static int? StepBonus(int? bonus,int sign)
    {
        int next=(bonus??-5)+5*sign;
        return next< -5?50:next<0||next>50?null:next;
    }
    internal static int Adjustment(int n)=>-122-55*n;
    internal static int Row(int i)=>135-i*54;
    internal static int Hit(int menu,V p)
    {
        if(p.X< -500||p.X>500)return 0;
        if(menu==Combat.DifficultyMenu)
        {
            for(int i=0;i<Combat.BotSkills.Length;i++)if(p.Y>=Row(i)&&p.Y<Row(i)+48)return '1'+i;
            for(int i=0;i<3;i++)
            {
                if(p.Y<Adjustment(i)||p.Y>=Adjustment(i)+46)continue;
                if(p.X>=145&&p.X<222)return '5'+i*2;
                if(p.X>=410&&p.X<495)return i==2?'X':'6'+i*2;
            }
            return p.Y>=-292&&p.Y< -248&&p.X>=180?'R':0;
        }
        if(menu!=Combat.SettingsMenu)return 0;
        if(p.Y>=190&&p.Y<236)return '1';
        if(p.X>=43)return p.Y switch{>=15 and <=60=>'V',>=-30 and <15=>'9',>=-79 and < -30=>'8',_=>0};
        return p.Y switch{>=148 and <190=>'2',>=104 and <148=>'3',>=60 and <104=>'4',
            >=15 and <60=>'5',>=-30 and <15=>'6',>=-79 and < -30=>'7',_=>0};
    }
    internal static string Response(int i,UiLanguage lang)
    {
        double seconds=Combat.BotSkills[i].Reaction;
        string label=$"{seconds:0.00}–{seconds*1.65:0.00}";
        return lang==UiLanguage.Russian?label.Replace('.',',')+" с":label.Replace(',','.')+" s";
    }
    internal static int Bonus(int i,int count,bool localField)=>Combat.ProductionBonus(i,localField,count,false);
}
