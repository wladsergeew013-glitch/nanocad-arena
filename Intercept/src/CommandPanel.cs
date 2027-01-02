namespace CadDustLab;
internal static partial class CommandScreen
{
    internal const int Region=100;
    internal static int PanelHit(V p,bool east)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(In(527,235,222,42))return 'J';
        for(int i=0;i<4;i++)
        {

            if(In(82+i%2*338,63-i/2*80,329,72))return '3'+i;
        }
        for(int i=0;i<Sector.Count;i++)
            if(In(82+i*96,176,90,52))return Region+i;
        if(In(82,-263,667,57))return '0';
        if(In(82,-184,667,112))return 'J';
        return 0;
    }
    private static void DrawCommandPanel(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string text,int size=17,int c=ink)=>labels.Add(new(new V(x,y,90),text,size,c));
        var h=g.Economy.Home;var field=g.Field;bool east=h.East;
        int hover=PanelHit(g.Front.Pointer,east);
        int Face(int n)=>hover==n?0x30506A:raised;
        const int muted=0x456582;
        bool open=Strongholds.Open(g.Sectors,!east);
        int next=Strongholds.Objective(g.Sectors,east);
        string attack=open?L("УНИЧТОЖЬТЕ ЯДРО","DESTROY CORE"):
            next==Sector.Control?L("ЦЕНТР E","CENTRAL E"):L("ШТУРМ ","ASSAULT ")+(east?"A":"D");
        T(84,250,attack,18,gold);
        R(527,235,222,42,hover=='J'?0x365876:0x224448);
        T(545,250,L("J   База и войска","J   Base and troops"),16,cold);
        for(int i=0;i<g.Sectors.Length;i++)
        {
            var f=g.Sectors[i];int tone=PlanDrawing.SectorColor(f,east);
            int x=82+i*96;
            R(x,176,90,52,Face(Region+i));
            SitePin(shapes,labels,f,x+20,202,13,tone);
            bool visible=g.Seen(f.Center)||f.Capturing==(east?-1:1);
            double fill=visible?Math.Abs(f.Lift):f.Owner!=0?1:0;
            string detail=visible&&f.West+f.East>0?f.Numbers:f.Contested?L("БОЙ","HOT"):
                f.Hull>0?"+"+f.Hull:fill>0?fill.ToString("0%"):i==Sector.Control?L("ЦЕЛЬ","GOAL"):"–";
            T(x+38,205,detail,14,f.Contested||i==next?gold:ink);
            bool mine=f.Owner==(east?-1:1);
            T(x+38,184,"+"+f.IncomeValue(mine||g.Seen(f.Center)),16,mine&&f.Secure?gold:soft);
            R(x,176,90,4,muted);
            if(fill>0)R(x,176,90*fill,4,f.Owner==0&&visible?Banner.Owner(f.Capturing):tone);
        }
        Resources.Icon(shapes,Resources.Cash,96,152,11);
        T(119,146,L("за 5 с удержания","per 5 s held"),16,gold);
        Resources.Icon(shapes,Resources.Science,340,153,11);
        T(361,146,L("+0,15/с с лаб.","+0.15/s with lab"),16,blue);
        T(560,146,L("−0,5 с до высадки","−0.5 s deploy"),16,cold);
        void Facility(int key,int icon,string name,int tone,int cash=0,int energy=0,int metal=0,string detail="")
        {
            int k=key-3,x=82+k%2*338,y=63-k/2*80;
            R(x,y,329,72,Face('0'+key));
            if(key==5)TabIcon(shapes,x+31,y+36,Desk.Research,tone);
            else TechIcon(shapes,new V(x-4,y-6,0),icon,tone);
            T(x+73,y+41,name,Math.Min(18,325/name.Length));
            T(x+299,y+42,key.ToString(),17,tone);
            if(detail.Length!=0)T(x+73,y+14,detail,15,soft);
            else Resources.Price(g,shapes,labels,x+73,y+14,cash,energy,metal);
        }
        var turret=WorkSpecs.Price(Purchase.Tower,h.Tower>0?2:1);
        Facility(3,Math.Clamp(h.TowerLevel,0,2),L("Башня базы","Base tower"),hot,
            turret.Cash,turret.Energy,WorkSpecs.Metal(Purchase.Tower),
            h.Rebuild>0?$"{h.Rebuild:0.0} s":h.TowerLevel>=3&&h.Tower>0?L("Уровень III","Level III"):"");
        Facility(4,12+Math.Clamp(h.Generator-1,0,2),L("Генератор","Generator")+"  "+h.Generator+"/"+g.Grid.Length,
            gold,WorkSpecs.Price(Purchase.Grid,1).Cash);
        Facility(5,6,L("Исследования","Tech tree"),blue,detail:h.Campus.Lab==0?
            L("Нужна лаборатория   J","Build a lab   J"):L("Открыть дерево","Browse tree"));
        Facility(6,18+Math.Clamp(h.Gear-1,0,2),L("Снабжение отряда","Squad gear")+"  "+h.Gear+"/3",cold,
            Combat.Prices[6],5,detail:h.Gear>=3?L("Уровень III","Level III"):"");
        // A map can direct the player to a structure. It cannot deliver a tank.
        T(84,-54,L("ПРОИЗВОДСТВО","PRODUCTION"),18);
        R(82,-184,667,112,Face('J'));
        R(82,-184,5,112,h.Campus.Works>0?cold:gold);
        bool preparing=h.Campus.Construction==Purchase.Works;
        TabIcon(shapes,113,-110,Desk.Garage,h.Campus.Works>0?cold:gold);
        T(146,-114,preparing?L("Инженер строит завод","Factory under construction"):
            h.Campus.Works>0?L("Завод   ","Factory   ")+h.Campus.Works:L("Поручить инженеру постройку завода","Ask an engineer to build the factory"),19);
        T(145,-157,h.Campus.Works>0?L("Заказ машин на месте. Подойдите к воротам и нажмите E.","Order on site. Walk to the factory door and press E."):
            preparing?L("Дождитесь окончания работ.","Wait for construction to finish."):
            L("В штабе выберите «Завод». Стартовая машина уже на базе.","Select Factory in HQ. Your starter is already on base."),16,soft);
        T(716,-111,"J",17,cold);
        bool marking=field.Targeting.Action=='0';
        int transitTone=field.Targeting.Issue?.Length>0?hot:marking?cold:ink;
        R(82,-263,667,57,marking?0x224448:Face('0'));
        R(82,-263,5,57,Banner.Color(east));
        Glyph(shapes,marking?DeskGlyph.Cancel:east?DeskGlyph.Plant:DeskGlyph.Pod,113,-235,transitTone,14);
        T(146,-240,marking?L("Отменить выбор","Cancel targeting"):east?L("Мини-завод","Assembly plant"):L("Капсула союзнику","Ally drop"),18,transitTone);
        if(east&&g.Support.Hull>0)T(520,-240,g.Support.Hull+" HP",17,cold);
        else if(east&&g.Front.Lockout>0)T(520,-240,$"{g.Front.Lockout:0} s",17,gold);
        else
        {
            var fee=WorkSpecs.Price(Purchase.Transit,1);
            Resources.Price(g,shapes,labels,484,-241,east?fee.Cash:Combat.Fare,east?fee.Energy:0,size:18);
        }
        T(715,-240,"0",17,soft);
        T(84,-304,L("ПКМ по карте    Отправить свободных бойцов","Right-click the map    Send available troops"),16,soft);
    }
}
