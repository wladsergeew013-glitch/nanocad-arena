namespace CadDustLab;
internal static partial class Suits
{
    internal static void Draw(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        const int bg=0x091522,card=0x152B3D,soft=0x9BB5CB,mint=0x5CFFDB,gold=0xFFD66F,ink=0xEFF8FF;
        if(game.Career.Open){DrawCareer(list,labels,game);return;}
        var p=game.Pilot;
        string L(string a,string b)=>game.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string text,int height=19,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        R(-800,-450,1600,900,bg);
        T(-738,344,game.PlayerTeam==Team.CT?L("ПЛАТФОРМЫ","CHASSIS"):L("СКАФАНДР","SUIT"),39);
        T(450,347,game.Pilot.XP+" XP",32,gold);
        T(-737,294,L("Выбранная броня и навыки сохраняются до конца матча","Armour and skills last for the match"),19,soft);
        string[] names={L("ЛЁГКИЙ","LIGHT"),L("СРЕДНИЙ","MEDIUM"),L("ТЯЖЁЛЫЙ","HEAVY")};
        string[] notes={L("Скорость 100%","Speed 100%"),game.PlayerTeam==Team.T?L("90% • с тяжёлым 66%","90% • heavy gun 66%"):L("Скорость 90%","Speed 90%"),game.PlayerTeam==Team.T?L("82% • экзопривод","82% • powered"):L("88% • ранец","88% • jet pack")};
        string[] skills={L("Приводы","Boost"),L("Регенерация","Recovery"),L("Батарея","Battery")};
        string[] effects={L("+9% к скорости","+9% speed"),L("+10 HP за устранение","+10 HP per elimination"),L("Способность на 30% чаще","Ability cooldown -30%")};
        for(int i=0;i<3;i++)
        {
            int x=-740+i*500;
            bool selected=p.Suit==i,paid=(p.Licenses&(1<<i))!=0,bought=(p.Skills&(1<<i))!=0;
            int color=selected?mint:paid?soft:gold;
            R(x,0,476,258,card);R(x,252,476,6,color);
            T(x+22,205,(i+1)+"   "+(game.PlayerTeam==Team.CT&&i==2?L("ПЕРЕХВАТЧИК","INTERCEPTOR"):names[i]),23);
            T(x+290,207,selected?L("ВЫБРАН","WORN"):paid?L("ОТКРЫТ","OWNED"):i==1||p.XP>=100?L("ОТКРЫТ","READY"):"100 XP",19,color);
            var torso=new ActorView(31,new V(0,0,64),game.PlayerTeam==Team.CT,0,0,false){Heading=-2.87,Carry=1,Kit="usp",Suit=i,PodMask=game.Turbines.Modules};
            double scale=2.15+i*.16;
            foreach(var part in WorldArt.Soldier(torso,new V(50,-180,58),null))
                list.Add(new(part.Points.Select(t=>new V(x+97+scale*(t.X+t.Y*.24),13+t.Z*scale,0)).ToArray(),part.Color){Finish=part.Finish});
            T(x+180,136,notes[i],20);
            T(x+180,91,(i==2&&game.PlayerTeam==Team.CT?Combat.InterceptorLife:100)+" HP   "+L("Щит ","Shield ")+Combat.SuitArmor(i),19,soft);
            T(x+180,42,L("Входящий  ","Incoming  ")+(i==0?"100%":i==1?"50%":"32%"),19,color);
            R(x,-226,476,128,card);
            KitArt.Symbol(list,i==0?1:i==1?3:4,x+50,-160,bought?mint:soft);
            T(x+98,-149,(i+4)+"   "+skills[i],21,bought?mint:ink);
            T(x+98,-194,effects[i],18,soft);
            if(bought)T(x+393,-149,"OK",19,mint);
        }
        T(-738,-59,L("НАВЫКИ    ","SKILLS    ")+p.Points,22,mint);
        T(-426,-58,p.XP>=300?"MAX":p.XP%100+" / 100 XP",19);
        R(-247,-55,183,7,card);R(-247,-55,(p.XP>=300?100:p.XP%100)*1.83,7,mint);
        T(13,-57,game.PlayerTeam==Team.T?L("2   Обе руки    3   ПКМ  Кулак или пушка    Z  Смена","2  Two hands    3  RMB  Fist or gun    Z  Cycle"):game.Turbines.Fitted?L("8   Ранец    ","8   Jet pack    ")+JumpPack.Name(game.Turbines.Modules,game.Language)+"    ·    "+JumpPack.Capacity(game.Turbines.Modules).ToString("0.##")+L(" с"," s"):L("3   Полёт на пробеле. Без ближнего боя.","3   Hold Space to fly. No melee."),18,gold);
        if(game.PlayerTeam==Team.CT)
        {
            R(-740,-304,1470,62,p.Suit==3?0x245E66:card);
            T(-720,-282,L("7    ПРИЗМА     /     Z   Стелс 6 с    /    Щит 50    /    Только ближний бой","7    PRISM     /     Z   Cloak 6 s     /     Shield 50    /    Cooldown 18 s"),19,mint);
            T(535,-282,p.Suit==3?L("ВЫБРАН","WORN"):p.XP>=70?L("ДОСТУПЕН","READY"):"70 XP",18,gold);
        }
        else T(-740,-275,L("Слоты   ","Slots   ")+p.Capacity+" / 3     "+L("Открыть в штабе   C / 5 / 5 и 6      Выбор   1","Unlock in HQ   C / 5 / 5 and 6      Switch   1"),18);
        T(-740,-331,game.Notice,17,gold);
        if(game.Career.Enabled)
        {
            R(267,-420,472,67,0x1C474D);
            T(288,-394,L("9    Специализации","9    Specializations"),21,mint);
            T(577,-394,game.Career.Score.Total+" XP",19,gold);
        }
        T(-740,-394,L("0  Назад      B  В бой","0  Back      B  Close"),19,soft);
    }
}
