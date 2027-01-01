namespace CadDustLab;

internal sealed partial class ModelMenu
{
    private const int Ink=0xEDF6FA,Dim=0xA7BECF,Sea=0x65F4D6,Sky=0x88DAFF,Heat=0xFFA06E,Dark=0x08121E;

    private sealed class Plate
    {
        internal readonly Frame Frame=new(new(),default,0,0);
        internal int Left,Top;
        internal void Box(double x,double y,double w,double h,int c)=>
            PortHud.Box(Frame.Polygons,Left+x-800,450-Top-y-h,w,h,c);
        internal void Text(int x,int y,string text,int size,int c=Ink)=>
            Frame.Labels.Add(new(new(Left+x-800,450-Top-y,90),text,size,c));
        internal void Poly(int c,params int[] pts)
        {
            var poly=new V[pts.Length/2];
            for(int i=0;i<poly.Length;i++)poly[i]=new(Left+pts[2*i]-800,450-Top-pts[2*i+1],0);
            Frame.Polygons.Add(new(poly,c));
        }
        internal void Line(double x,double y,double a,double b,double width,int c)
        {
            double len=Math.Sqrt((a-x)*(a-x)+(b-y)*(b-y));
            if(len<.01)return;
            double u=(b-y)*width*.5/len,v=(x-a)*width*.5/len;
            V Point(double i,double j)=>new(Left+i-800,450-Top-j,0);
            Frame.Polygons.Add(new(new[]{Point(x+u,y+v),Point(a+u,b+v),Point(a-u,b-v),Point(x-u,y-v)},c));
        }
        internal void Rim(Rect r,int c,int w)
        {
            Box(r.X,r.Y,r.Width,w,c);Box(r.X,r.Y+r.Height-w,r.Width,w,c);
            Box(r.X,r.Y,w,r.Height,c);Box(r.X+r.Width-w,r.Y,w,r.Height,c);
        }
        internal void Disc(int x,int y,int r,int c)
        {
            var pts=new V[28];
            for(int i=0;i<pts.Length;i++)
            {
                double a=i*Math.Tau/pts.Length;
                pts[i]=new(Left+x-800+Math.Cos(a)*r,450-Top-y+Math.Sin(a)*r,0);
            }
            Frame.Polygons.Add(new(pts,c));
        }
    }

    internal Frame Draw(bool active)
    {
        visible=active;
        if(gallery!=null&&active){Dirty=false;return gallery.Draw(pointer:mouse?new V(x,y,0):null);}
        var g=new Plate();
        var p=Draft.TeamSettings;
        string L(string ru,string en)=>p.Language.Pick(ru,en);
        int over=active?(mouse?Hit():focus):-1;
        g.Box(0,0,1600,900,Dark);
        for(int i=0;i<3;i++)
        {
            int u=62+i*22;
            g.Poly(i==2?Heat:Sea,u,82,u+15,82,u+36,33,u+21,33);
        }
        g.Text(161,82,L("ПЕРЕХВАТ","INTERCEPT"),52);
        g.Box(469,29,216,58,0x1C3344);
        g.Text(482,67,L("C  Расцветка","C  Colors"),21,Sea);
#if NANOCAD26
        bool hotMode=mouse&&DisplayMode.Has(x,y);
        g.Box(DisplayMode.X,DisplayMode.Y,DisplayMode.Width,DisplayMode.Height,hotMode?0x285069:0x1C3344);
        g.Text(703,67,InWindow?L("O   В окне","O   Window"):L("O   В модели","O   Model"),21,InWindow?Heat:Sea);
        if(hotMode)g.Rim(DisplayMode,Sea,2);
#endif
        if(Draft.Map.Demolition)
        {
            for(int id=14;id<=15;id++)
            {
                var cell=Cards[id];
                g.Box(cell.X,cell.Y,cell.Width,cell.Height,over==id?0x234656:0x122437);
                g.Text(cell.X+17,68,id==14?L("6   Раунды  ","6   Rounds  ")+Draft.RoundLimit:
                    L("7   Смена сторон  ","7   Swap sides  ")+Yes(Draft.SwitchSides),20,Sea);
            }
        }
        else
        {
#if LINUX
            g.Text(975,70,"LINUX x64",21,Sea);
#else
            var net=Cards[Network];
            g.Box(net.X,net.Y,net.Width,net.Height,over==Network?0x234656:0x122437);
            if(over==Network)g.Rim(net,Sea,2);
            g.Text(net.X+17,68,L("Сетевая игра","Co-op"),21,Sea);
            g.Box(1248,38,2,45,0x263B50);
            g.Text(1285,70,"nanoCAD    /    26",21,Ink);
#endif
        }
        g.Box(60,106,1480,2,0x284058);

        g.Text(61,140,L("01   КАРТА И РЕЖИМ","01   MAP AND MODE"),20,Dim);
        g.Text(61,653,L("02   СТОРОНА","02   SIDE"),20,Dim);
        g.Text(981,140,L("03   НАСТРОЙКИ","03   SETTINGS"),20,Dim);
        string[] copy={L("Пляж, сухая бухта и руины порта.","Beach, dry bay and port ruins."),
            L("Обойдите канал через руины.","Flank through the canal ruins."),
            L("До "+(Draft.RoundLimit/2+1)+" побед. Два узла.","Two sites. First to "+(Draft.RoundLimit/2+1)+".")};
        for(int i=0;i<3;i++)
        {
            var r=Cards[i];var map=Arenas[i];
            int tint=i==0?Sea:i==1?Sky:Heat;
            int panel=over==i?0x1B3546:0x102032;
            g.Box(r.X,r.Y,r.Width,r.Height,panel);
            g.Left=r.X+392;g.Top=r.Y;
            if(i==0)Port(g);else if(i==1)Snow(g);else Foundry(g);
            g.Poly(panel,0,0,123,0,50,142,0,142);
            g.Poly(0x243D50,129,0,132,0,59,142,56,142);
            g.Left=g.Top=0;
            g.Text(r.X+28,r.Y+36,"0"+(i+1)+"   /   "+(map.Demolition?L("ЗАКЛАДКА","DEMOLITION"):L("ЗАВОЕВАНИЕ","CONQUEST")),18,tint);
            g.Text(r.X+26,r.Y+83,map.Name(p.Language),38);
            g.Text(r.X+28,r.Y+118,copy[i],19,Dim);
            if(map==Draft.Map)
            {
                g.Rim(r,tint,4);
                g.Box(r.X+813,r.Y+14,36,36,tint);
                g.Line(r.X+821,r.Y+31,r.X+829,r.Y+39,5,Dark);
                g.Line(r.X+827,r.Y+39,r.X+842,r.Y+24,5,Dark);
            }
            else if(over==i)g.Rim(r,Ink,2);
        }
        for(int i=0;i<2;i++)
        {
            bool east=i==1;
            var r=Cards[3+i];
            int tint=east?Sea:Heat;
            g.Box(r.X,r.Y,r.Width,r.Height,over==i+3?0x21394A:0x132537);
            g.Left=r.X;g.Top=r.Y;
            if(Draft.Map.Demolition)Badge(g,east);
            else g.Frame.Polygons.AddRange(Portraits.Value[i]);
            string side=Draft.Map.Demolition?(east?L("Защита","Defense"):L("Атака","Attack")):
                (east?L("Коллектив","Collective"):L("Доминион","Dominion"));
            g.Text(141,53,(4+i)+"  "+side,30);
            g.Text(142,84,Draft.Map.Demolition?(east?L("Защищать A и B","Defend A and B"):L("Заложить на A или B","Plant at A or B")):
                (east?L("Адъютант XV 08","Adjutant XV 08"):L("Мира","Mira")),20,tint);
            g.Left=g.Top=0;
            if((p.Side==Team.CT)==east)g.Rim(r,tint,4);
            else if(over==i+3)g.Rim(r,Ink,2);
        }

        string Yes(bool on)=>on?L("Вкл","On"):L("Выкл","Off");
        string[] fields={L("Сложность","Difficulty"),Draft.Map.Demolition||p.BotCount<3?L("Составы","Teams"):p.BotCount>BattleSize.Network?L("Старт · тест","Test · start"):L("Старт / предел","Start / limit"),L("Чувствительность","Sensitivity"),
            L("Громкость","Volume"),L("Язык","Language"),L("Графика","Graphics"),L("Счётчик FPS","FPS counter")};
        var skill=Combat.BotSkills[p.Difficulty];
        string[] values={L(skill.Name,skill.EnglishName),Tech.RosterSize(p.BotCount,Draft.Map.Demolition).Replace("→","/").Replace("×","x"),p.MouseSensitivity.ToString(),
            (Draft.Sound?Draft.Levels.Master:0)+"%",L("Русский","English"),Draft.Detail?L("Контуры","Detail"):L("Заливка","Fast"),Yes(Draft.Fps)};
        for(int i=0;difficultyEditor==null&&i<fields.Length;i++)
        {
            var r=Cards[i+5];
            bool hover=over==i+5;
            g.Box(r.X,r.Y,r.Width,r.Height,hover?0x203D52:0x122437);
            if(hover)g.Box(r.X,r.Y,4,r.Height,Sea);
            int k=r.Y+30;
            if(i==2)
            {
                int fill=MatchPlan.SensitivityFill(p.MouseSensitivity,164);
                g.Text(1002,k+8,L("Чувств. мыши","Mouse sens."),21,Dim);
                g.Text(1181,k+8,values[i],22,Ink);
                g.Box(1304,k-3,164,6,0x365466);
                if(fill>0)g.Box(1304,k-3,fill,6,Sea);
                g.Box(1300+fill,k-10,8,20,Sea);
            }
            else if(i==0)
            {
                g.Box(r.X,r.Y,4,r.Height,Sea);
                g.Text(r.X+22,r.Y+25,"H   "+fields[i]+"   ›",20,Ink);
                g.Text(r.X+22,r.Y+49,L("Реакция  ","Reaction  ")+Challenge.Response(p.Difficulty,p.Language),16,Dim);
                for(int j=0;j<4;j++)g.Box(1310+j*39,r.Y+47,34,5,j<=p.Difficulty?Sea:0x33536A);
            }
            else g.Text(r.X+22,r.Y+40,fields[i],22,hover?Ink:Dim);
            for(int j=-1;j<=1;j+=2)
            {
                int a=1386+j*116,c=hover&&mouse&&(x<1288)==(j<0)?Ink:Sea;
                g.Line(a,k,a-j*9,k-10,4,c);g.Line(a,k,a-j*9,k+10,4,c);
            }
            if(i!=2)g.Text(1386-values[i].Length*6,k+(i==0?0:10),values[i],i==0?20:23,i==0?Sea:Ink);
        }
        difficultyEditor?.Draw(980,154,mouse?difficultyEditor.Hit(x-980,y-154):-1,
            (a,b,w,h,c)=>g.Box(a,b,w,h,c),(a,b,t,z,c)=>g.Text(a,b+z/2,t,z,c));
        g.Box(Hands.X,Hands.Y,Hands.Width,Hands.Height,mouse&&Hands.Has(x,y)?0x203D52:0x122437);
        g.Text(1002,644,L("9   Оружие","9   Weapon"),22,Dim);
        for(int j=0;j<2;j++)
        {
            bool selected=p.LeftHanded==(j==0);
            int start=1240+j*150;
            if(selected){g.Box(start,611,148,50,0x194643);g.Box(start,658,148,3,Sea);}
            g.Text(start+35,644,j==0?L("Слева","Left"):L("Справа","Right"),22,selected?Sea:Dim);
        }
        g.Box(980,669,560,112,over==Start?0xB0FFEB:Sea);
        g.Text(1008,740,active?(started?L("Начать заново","Restart match"):L("Начать матч","Start match")):L("Выбрать карту","Choose a map"),34,Dark);
        g.Text(1396,734,active?"ENTER":"F6",23,0x1A4D4B);
        g.Line(1474,725,1510,725,4,Dark);g.Line(1495,709,1510,725,4,Dark);g.Line(1495,741,1510,725,4,Dark);
        if(active&&lastChoice!=null)
        {
            bool hover=mouse&&Restore.Has(x,y);
            g.Text(62,850,L("1-3 Карта  4-5 Сторона","1-3 Map  4-5 Team"),20,Dim);
            g.Box(Restore.X,Restore.Y,Restore.Width,Restore.Height,hover?0x234656:0x163346);
            g.Text(Restore.X+20,852,L("R   Прошлый выбор","R   Last setup"),22,hover?Ink:Sea);
        }
        else g.Text(62,850,active?L("1-3  Карта     4-5  Сторона     J  Камера","1-3  Map     4-5  Team     J  Camera"):
            L("F6   Включить управление          ICSTOP   Закрыть","F6   Enable controls          ICSTOP   Close"),21,active?Dim:Sea);
#if LINUX
        if(!started)g.Text(991,850,L("Esc   Выйти","Esc   Exit"),21,over==Back?Ink:Dim);
        else
#endif
        g.Text(991,850,active?L("Esc   Вернуться без изменений","Esc   Back without changes"):L("ICGO   Включить управление","ICGO   Enable controls"),21,over==Back?Ink:Dim);
        if(active)
        {
            g.Box(675,812,276,63,0x163346);
            g.Text(700,852,L("G    Галерея","G    Gallery"),23,Sea);
        }
        if(active&&over==Back)g.Box(990,862,415,2,Ink);
        if(active&&mouse&&!OperatingSystem.IsLinux())
        {
            int a=(int)x,b=(int)y;
            g.Poly(Dark,a-2,b-3,a+23,b+19,a+11,b+19,a,b+29);
            g.Poly(Ink,a,b+1,a+18,b+17,a+10,b+17,a+1,b+24);
        }
        Dirty=false;
        return g.Frame;
    }
}
