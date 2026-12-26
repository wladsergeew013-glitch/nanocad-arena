namespace CadDustLab;
internal static class FundScreen
{
    private const int bg=0x091521,card=0x132637,raised=0x1C3347,hot=0xFF8859,cold=0x5FF3D4,gold=0xFFDA76,ink=0xEFF7FF,soft=0xA7BECF,blue=0x78BAFF;
    private static int X(int index)=>-768+520*index;
    private static int Y(int row)=>-2-56*row;
    private static int Key(int i)=>"890"[i];
    internal static int Action(V p)
    {
        bool Rect(int x,int y,int w,int h)=>p.X>=x&&p.X<x+w&&p.Y>=y&&p.Y<y+h;
        if(Rect(320,335,233,62))return 'T';
        if(Rect(570,335,198,62))return 'Y';
        for(int i=0;i<3;i++)
        {
            if(Rect(X(i)+343,213,57,51))return -Key(i);
            if(Rect(X(i)+412,213,57,51))return Key(i);
        }
        for(int i=0;i<7;i++)if(Rect(-748,Y(i),532,49))return '1'+i;
        if(Rect(-750,-421,205,49))return 'R';
        if(Rect(583,52,66,50))return 0xBC;
        if(Rect(666,52,66,50))return 0xBE;
        return 0;
    }
    internal static Frame Draw(CombatSnapshot g,FundView f)
    {
        var shapes=new List<ScreenPolygon>();var labels=new List<ScreenLabel>();
        var h=g.Economy.Home;var tip=g.Front.Pointer;int hover=Action(tip);
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=17,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        void Button(int x,int y,int w,int height,int key,string text,int color=ink,int size=18)
        {
            Box(x,y,w,height,key==hover?color:raised);
            T(x+(w-text.Length*size*.61)/2,y+(height-size)/2+1,text,size,key==hover?bg:color);
        }
        Box(-800,-450,1600,900,bg);
        Box(-768,319,7,93,h.East?cold:hot);
        T(-738,365,L("БЮДЖЕТ ШТАБА","HQ BUDGET"),32);
        T(-738,331,g.Language.Side(h.East),17,h.East?cold:hot);
        T(-334,370,L("РЕЗЕРВ КОМАНДИРА","COMMANDER RESERVE"),19,gold);
        T(-334,336,L("Только вы можете тратить резерв","Only you can spend the reserve"),17,soft);
        Button(320,335,233,62,'T',g.Automatic?L("T   АВТО","T   AUTO"):L("T   ВРУЧНУЮ","T   MANUAL"),g.Automatic?cold:gold);
        Button(570,335,198,62,'Y',L("Y   НАЗАД","Y   BACK"));
        void Reserve(int i,string title,int stock,int reserve,int increment,int tone)
        {
            int x=X(i),free=Math.Max(0,stock-reserve);
            Box(x,140,496,153,card);
            // The symbols are screen geometry, so the same indicators scale in both hosts.
            if(i==0)
            {
                for(int level=0;level<2;level++)
                {
                    int y=247+level*10;
                    shapes.Add(new(new V[]{new(x+20,y+6,0),new(x+31,y+1,0),new(x+42,y+6,0),
                        new(x+42,y+12,0),new(x+31,y+7,0),new(x+20,y+12,0)},tone));
                }
            }
            else if(i==1)
                shapes.Add(new(new V[]{new(x+33,274,0),new(x+21,258,0),new(x+30,258,0),
                    new(x+26,245,0),new(x+43,263,0),new(x+34,263,0),new(x+40,274,0)},tone));
            else
            {
                Box(x+28,247,6,25,tone);Box(x+19,257,24,5,tone);
                Box(x+25,253,12,13,card);Box(x+28,256,6,7,tone);
            }
            T(x+57,252,title,17,tone);T(x+22,211,reserve.ToString(),30);
            T(x+122,214,L("В фонде  ","Total  ")+stock,18,soft);
            int k=Key(i);
            Button(x+343,213,57,51,-k,"−",tone,25);
            Button(x+412,213,57,51,k,"+",tone,25);
            int total=Math.Max(1,Math.Max(stock,reserve));
            Box(x+23,190,446,6,bg);
            if(stock>0)Box(x+23,190,446d*stock/total,6,tone);
            if(reserve>0)Box(x+23,190,446d*Math.Min(stock,reserve)/total,6,soft);
            T(x+22,157,reserve>stock?L("Не хватает  ","Short  ")+(reserve-stock):
                L("Штабу   ","HQ   ")+(g.Automatic||g.EngineerOrders?free:0),16,reserve>stock?hot:tone);
            T(x+246,157,L("Клавиша ","Key ")+(char)k+"    +"+increment,16,soft);
        }
        Reserve(0,L("ВЛИЯНИЕ","INFLUENCE"),g.Field.Budget,f.Cash,250,gold);
        Reserve(1,L("ЭНЕРГИЯ","ENERGY"),h.Power,f.Energy,5,cold);
        Reserve(2,L("ИССЛЕДОВАНИЯ","RESEARCH"),h.Science,f.Research,5,blue);

        Box(-768,-355,572,471,card);
        T(-742,76,L("РАЗРЕШЕНИЯ","PERMISSIONS"),21);
        T(-457,77,L("РАСХОДЫ ШТАБА","HQ SPENDING"),15,soft);
        string[] names={L("Генераторы","Generators"),L("Исследования","Research"),
            L("Выпуск техники","Vehicle production"),L("Покупка модулей","Module purchases"),
            L("Защита базы","Base defense"),L("Войска и оснащение","Troops and gear"),
            h.East?L("Мини-завод","Assembly plant"):L("Капсулы бойцов","Squad drops")};
        for(int i=0;i<7;i++)
        {
            int y=Y(i);
            bool on=(f.Blocked&(1<<i))==0;
            Box(-748,y,532,49,hover=='1'+i?0x315977:raised);
            T(-732,y+16,(i+1).ToString(),17,soft);
            T(-682,y+16,names[i],18,on?ink:soft);
            T(-372,y+16,on?L("Да","On"):L("Нет","Off"),17,on?cold:soft);
            Box(-297,y+12,57,25,on?0x26685F:bg);
            Box(on?-268:-293,y+16,23,17,on?cold:soft);
        }

        Box(-173,-355,941,471,card);
        T(-148,72,L("РАСХОДЫ","PAYMENTS"),22);
        T(51,74,L("Последние операции","Recent transactions"),16,soft);
        T(426,74,$"{f.Page+1}  /  {f.Pages}",17,cold);
        Button(583,52,66,50,0xBC,"<",f.Page==0?soft:cold);
        Button(666,52,66,50,0xBE,">",f.Page+1==f.Pages?soft:cold);
        T(-145,17,L("БОЙ","TIME"),15,soft);T(-54,17,L("КТО","WHO"),15,soft);
        T(64,17,L("ЗАКАЗ","ORDER"),15,soft);T(429,17,L("ВЛ","INF"),15,gold);
        T(508,17,L("ЭН.","EN."),15,cold);T(588,17,L("МЕТАЛЛ","METAL"),15,0xF5C38C);T(693,17,L("ОИ","RP"),15,blue);
        if(f.Total==0)
        {
            T(63,-136,L("Расходов пока нет","No purchases yet"),22);
            T(-13,-182,L("Здесь появятся ваши покупки и заказы штаба","Your purchases and HQ orders will appear here"),17,soft);
        }
        for(int i=0;i<f.Entries.Length;i++)
        {
            var line=f.Entries[i];int y=-42-i*43;
            if(i%2==0)Box(-154,y,901,41,raised);
            T(-145,y+12,$"{line.Second/60:00}:{line.Second%60:00}",17,soft);
            T(-54,y+12,line.Worker>0?L("Инж. #","Eng. #")+line.Worker:line.Staff?L("Штаб","HQ"):L("Вы","You"),17,line.Staff?soft:ink);
            T(64,y+12,line.Title(g.Language,h.East),17);
            void Value(int x,double cost,int tint)
            {
                if(cost==0)T(x,y+12,"·",17,soft);
                else T(x,y+12,(-cost).ToString("+0.#;-0.#;0"),17,tint);
            }
            Value(428,line.Influence,gold);Value(508,line.Energy,cold);Value(588,line.Metal,0xF5C38C);Value(693,line.Research,blue);
        }
        Button(-750,-421,205,49,'R',L("R   СБРОС","R   RESET"),soft);
        if(g.Notice.Length>0)T(-503,-402,g.Notice,17,gold);
        else T(-503,-402,g.Automatic?
            L("8 / 9 / 0   Увеличить резерв     Shift   Уменьшить      Лимиты действуют и на очередь завода",
              "8 / 9 / 0   Increase reserve     Shift   Decrease      Limits also apply to queued production"):
            g.EngineerOrders?L("Штаб на паузе. Инженеры строят в пределах лимитов. Настройка в ангаре по N.",
                               "HQ is paused. Engineers respect these limits. Toggle them in the garage with N."):
            L("Штаб на паузе. Разрешения вступят в силу при включении автоматики.",
              "HQ is paused. Permissions take effect when automation is enabled."),16,g.Automatic?soft:gold);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=new()};
    }
}
