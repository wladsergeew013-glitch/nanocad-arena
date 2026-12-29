namespace CadDustLab;
internal static partial class CommandScreen
{
    internal const int Region=100,Equipment=110;
    internal static int PanelHit(V p,bool east)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(In(527,235,222,42))return 'J';
        for(int i=0;i<4;i++)
        {

            if(In(82+i%2*338,63-i/2*80,329,72))return '3'+i;
            if(In(82+i*169,-188,160,112))return Equipment+Hangar.Model(i,east);
        }
        for(int i=0;i<Sector.Count;i++)
            if(In(82+i*96,176,90,52))return Region+i;
        if(In(82,-263,667,57))return '0';
        if(In(82,-322,318,46))return 'V';
        if(!east&&In(412,-322,337,46))return 'X';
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
            var f=g.Sectors[i];int tone=SectorColor(f,g);
            int x=82+i*96;
            R(x,176,90,52,Face(Region+i));
            R(x+6,186,30,32,tone);
            T(x+14,194,f.Name,20,bg);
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
        void Facility(int key,int icon,string name,string detail,int tone)
        {
            int k=key-3,x=82+k%2*338,y=63-k/2*80;
            R(x,y,329,72,Face('0'+key));
            TechIcon(shapes,new V(x-4,y-6,0),icon,tone);
            T(x+73,y+41,name,18);
            T(x+73,y+14,detail,15,soft);
            T(x+299,y+42,key.ToString(),17,tone);
        }
        Facility(3,Math.Clamp(h.TowerLevel,0,2),L("Башня базы","Base tower"),
            h.Rebuild>0?$"{h.Rebuild:0.0} s":WorkSpecs.Cost(Purchase.Tower,h.Tower>0?800:1200,10,g.Language),hot);
        Facility(4,12+Math.Clamp(h.Generator-1,0,2),L("Генератор","Generator"),h.Generator+" / "+g.Grid.Length+L("    •    600 ВЛ","    •    600 INF"),gold);
        Facility(5,6+Math.Clamp(h.Research-1,0,2),L("Исследования","Tech tree"),h.Campus.Lab==0?
            L("Нужна лаборатория   J","Build a lab   J"):h.Science+L(" ОИ    /   Открыть"," RP    /    Open"),blue);
        Facility(6,18+Math.Clamp(h.Gear-1,0,2),L("Снаряжение","Squad gear"),"LV "+h.Gear+L(" / 3   •   650 ВЛ  5 Э"," / 3   •   650 INF  5 E"),cold);
        T(84,-54,L("ТЕХНИКА","VEHICLES"),18);
        T(288,-54,h.Campus.Works==0?L("Постройте завод   /   J","Build a factory   /   J"):
            L("Земля  ","Ground  ")+g.Limits.Ground+"/"+g.Limits.GroundMax+L("     Авиация  ","     Air  ")+g.Limits.Air+"/"+g.Limits.AirMax,16,soft);
        for(int i=0;i<4;i++)
        {
            int x=82+i*169,model=Hangar.Model(i,east),id=Equipment+model;
            var slot=h.Unit==model?h:g.OtherVehicles.FirstOrDefault(b=>b.Unit==model&&b.East==east);
            int level=Combat.MinimumTech(model),price=Combat.Prices[model+6],energy=Combat.Energy[model+6];
            bool built=slot.Unit!=0,ready=Combat.ProductionBlock(h.Campus,g.Limits,model,g.Language)==""&&h.Generator>0&&h.Research>=level&&h.Power>=energy&&field.Budget>=price;
            int color=built?cold:ready?gold:soft;
            R(x,-188,160,112,Face(id));R(x,-78,160,3,color);
            MapIcons.Vehicle(shapes,new V(x+26,-102,0),16,model,color,built&&slot.Vacant);
            T(x+49,-108,Combat.ChassisName(model,east,g.Language),16,color);
            int copies=(h.Unit==model?1:0)+g.OtherVehicles.Count(b=>b.Unit==model&&b.East==east);
            string state=copies>1?L("На поле   ","Deployed   ")+copies:built?slot.Hull+" HP":h.Generator==0?L("Нужен узел","Generator"):
                h.Research<level?L("Нужен ур. ","Needs LV ")+level:h.Power<energy?L("Мало энергии","Low power"):
                field.Budget<price?L("Нужны ВЛ","Need INF"):L("Готово","Ready");
            T(x+13,-141,state,16,built||ready?ink:soft);
            T(x+13,-170,built?slot.Autonomous?slot.Recalled?L("Отозвана","Recalled"):L("Автопилот","Autopilot"):g.BoardingVehicle>0&&g.BoardingVehicle==slot.VehicleId?L("Ваше место","Your seat"):slot.PilotId<0?L("Вы","You"):slot.PilotId>0?L("Пилот #","Pilot #")+slot.PilotId:
                slot.BoardingId!=0?L("Идёт #","On way #")+slot.BoardingId:Tech.Uncrewed(east,h.Mask)?L("Ожидание","On hold"):L("Без пилота","Idle"):
                price+L(" ВЛ "," INF ")+energy+L(" Э"," E"),15,built?color:gold);
        }
        R(82,-263,667,57,Face('0'));
        R(82,-263,5,57,Banner.Color(east));
        T(103,-240,east?L("0    Мини-завод","0    Assembly plant"):L("0    Капсула союзнику","0    Ally drop"),18);
        T(520,-240,east?(g.Support.Hull>0?$"{g.Support.Hull} HP":g.Front.Lockout>0?$"{g.Front.Lockout:0} s":L("1000 ВЛ  20 Э","1000 INF  20 E")):L("450 ВЛ","450 INF"),17,gold);
        R(82,-322,318,46,Face('V'));
        T(101,-305,L("V    Ангар и экипажи","V    Fleet and crews"),17,cold);
        if(!east)
        {
            R(412,-322,337,46,Face('X'));
            T(431,-305,field.Airdrop?L("X   Сброс по метке","X   Airlift at marker"):L("X   Выезд с завода","X   Factory exit"),17,gold);
        }
    }
}
