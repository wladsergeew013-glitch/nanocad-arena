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
        T(84,-54,L("ТЕХНИКА","VEHICLES"),18);
        T(288,-54,h.Campus.Works==0?L("Постройте завод   /   J","Build a factory   /   J"):
            L("Земля  ","Ground  ")+g.Limits.Ground+"/"+g.Limits.GroundMax+L("     Авиация  ","     Air  ")+g.Limits.Air+"/"+g.Limits.AirMax,16,soft);
        for(int i=0;i<4;i++)
        {
            int x=82+i*169,model=Hangar.Model(i,east),id=Equipment+model;
            var slot=h.Unit==model?h:g.OtherVehicles.FirstOrDefault(b=>b.Unit==model&&b.East==east);
            int level=Combat.MinimumTech(model),price=Combat.Prices[model+6],energy=Combat.Energy[model+6];
            string block=Combat.ProductionBlock(h.Campus,g.Limits,model,g.Language);
            bool built=slot.Unit!=0,ready=block.Length==0&&h.Generator>0&&h.Research>=level&&
                h.Power>=energy&&field.Budget>=price&&g.CanExchange;
            int color=built?cold:ready?gold:soft;
            R(x,-188,160,112,Face(id));R(x,-78,160,3,color);
            MapIcons.Vehicle(shapes,new V(x+26,-102,0),16,model,color,built&&slot.Vacant);
            T(x+49,-108,Combat.ChassisName(model,east,g.Language),16,color);
            int copies=(h.Unit==model?1:0)+g.OtherVehicles.Count(b=>b.Unit==model&&b.East==east);
            string state=copies>1?L("На поле   ","Deployed   ")+copies:built?slot.Hull+" HP":
                h.Campus.Works==0?L("Нужен завод","Factory needed"):model==3&&h.Campus.Works<2?L("Завод II","Factory II"):
                block.Length!=0?L("Лимит","At capacity"):h.Generator==0?L("Нужен узел","Generator"):
                h.Research<level?L("Нужен ур. ","Needs LV ")+level:h.Power<energy?L("Мало энергии","Low power"):
                field.Budget<price?L("Нужны ВЛ","Need INF"):!g.CanExchange?L("Выйдите","Exit first"):L("Готово","Ready");
            T(x+13,-141,state,16,built||ready?ink:soft);
            if(!built)Resources.Price(g,shapes,labels,x+13,-170,price,energy,size:15);
            else T(x+13,-170,slot.Autonomous?slot.Recalled?L("Отозвана","Recalled"):L("Автопилот","Autopilot"):g.BoardingVehicle>0&&g.BoardingVehicle==slot.VehicleId?L("Ваше место","Your seat"):slot.PilotId<0?L("Вы","You"):slot.PilotId>0?L("Пилот #","Pilot #")+slot.PilotId:
                slot.BoardingId!=0?L("Идёт #","On way #")+slot.BoardingId:Tech.Uncrewed(east,h.Mask)?L("Ожидание","On hold"):L("Без пилота","Idle"),15,color);
        }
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
        R(82,-322,318,46,Face('V'));
        TabIcon(shapes,110,-299,Desk.Garage,cold);
        T(140,-305,L("Ангар и экипажи","Fleet and crews"),17,cold);
        T(368,-305,"V",16,soft);
        if(!east)
        {
            R(412,-322,337,46,Face('X'));
            Glyph(shapes,field.Airdrop?DeskGlyph.Pod:DeskGlyph.Plant,440,-299,gold);
            T(468,-305,field.Airdrop?L("Сброс по метке","Airlift at marker"):L("Выезд с завода","Factory exit"),17,gold);
            T(715,-305,"X",16,soft);
        }
    }
}
