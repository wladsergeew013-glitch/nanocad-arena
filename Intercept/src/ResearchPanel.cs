namespace CadDustLab;

internal static partial class CommandScreen
{
    // The reserve branches off Battery. It has a full-width row under the
    // vehicle line, so its controls fit alongside the cost in either language.
    private const int NodeHeight=67;
    private static int NodeWidth(int i)=>i==Tech.FactoryReserve?1020:314;
    private static V Node(int i)
    {
        int row=i==Tech.FactoryReserve?3:i/3+(i>=9?1:0);
        return new(-770+353*(i%3),213-72*row,0);
    }
    internal static int NodeAt(V p)
    {
        for(int i=0;i<Tech.Count;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<NodeWidth(i)&&d.Y>=0&&d.Y<NodeHeight)return i;
        }
        return -1;
    }
    internal static bool ConfirmStudy(V p)=>p.X>=316&&p.X<741&&p.Y>=-331&&p.Y< -264;
    internal static bool LabButton(V p)=>p.X>=316&&p.X<741&&p.Y>=-231&&p.Y< -179;
    private static void DrawResearch(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels,string[] desc)
    {
        var h=g.Economy.Home;
        var ptr=g.Front.Pointer;
        int hover=NodeAt(ptr);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double ht,int c)=>PortHud.Box(shapes,x,y,w,ht,c);
        void T(double x,double y,string text,double size,int c)=>labels.Add(new(new(x,y,90),text,size,c));
        string Topic(int id)=>Tech.Topic(id,h.East,g.Language);
        string[] branches={L("Защита","Defense"),L("Снабжение","Supply"),L("Техника","Vehicles"),L("Редуты","Outposts"),
            L("Энергия","Energy"),L("Ремонт","Recovery"),L("Резерв","Personnel"),L("Автономность","Autonomy")};
        string Branch(int i)=>i==Tech.FactoryReserve?branches[2]:Tech.IsInfluence(i)?L("Экономика","Economy"):branches[i/3];
        bool Known(int i)=>Tech.Has(h.Mask,i)||i==Tech.Autopilot&&h.East;
        bool Lab(int i)=>h.Campus.Lab>=Tech.LabTier(i);
        bool Open(int i)=>Lab(i)&&Tech.Eligible(h.Mask,i);
        int Tone(int i)=>Known(i)?cold:!Open(i)?soft:h.Science<Tech.Price(i)?blue:gold;
        int active=Math.Clamp(g.Field.Topic,0,Tech.Count-1);
        for(int i=0;i<Tech.Count;i++)
        {
            var p=Node(i);bool known=Known(i);
            int color=Tone(i);
            int w=NodeWidth(i),height=NodeHeight;
            if(i%3!=0&&Tech.Previous(i)==i-1)
            {
                int signal=Known(i-1)?cold:0x37536B;
                R(p.X-39,p.Y+33,26,3,signal);
                shapes.Add(new(new[]{p+new V(-16,42,0),p+new V(-5,34,0),p+new V(-16,26,0)},signal));
            }
            if(i==active)R(p.X-3,p.Y-3,w+6,height+6,ink);
            R(p.X,p.Y,w,height,i==active?0x204158:i==hover?0x2F5167:known?0x143439:Open(i)?raised:card);
            R(p.X,p.Y,4,height,color);
            if(i==Tech.FactoryReserve)
            {
                double x=p.X+40,y=p.Y+34;
                R(x-24,y-25,48,50,bg);
                R(x-18,y-15,36,19,color);R(x-17,y+4,7,15,color);
                R(x-6,y+4,9,6,color);R(x+8,y+4,9,6,color);
                for(int j=0;j<3;j++)R(x-14+j*11,y-6,6,6,bg);
                R(x-7,y-15,14,5,bg);
                R(p.X+298,p.Y+17,35,34,color);
                T(p.X+309,p.Y+24,"R",18,bg);
                T(p.X+358,p.Y+38,L("По одной бесплатной машине на завод","One free vehicle per factory"),19,ink);
                T(p.X+358,p.Y+11,L("Выбор модели    M → V → U / O    ·    Заводы I и II",
                    "Choose model    M → V → U / O    ·    Factories I and II"),16,color);
            }
            else if(i==Tech.Autopilot)
            {
                double x=p.X+40,y=p.Y+40;
                R(x-13,y-12,26,24,color);R(x-9,y-8,18,16,card);R(x-5,y-4,10,8,color);
                for(int j=-1;j<=1;j++){R(x-20,y-2+7*j,6,4,color);R(x+14,y-2+7*j,6,4,color);}
            }
            else if(Tech.IsInfluence(i))
            {
                Resources.Icon(shapes,Resources.Cash,p.X+40,p.Y+44,18,color);
                for(int j=0;j<2;j++)R(p.X+23+j*19,p.Y+14,15,4,j==0||i==Tech.InfluenceII?color:raised);
            }
            else TechIcon(shapes,p-new V(0,6,0),i,known||Open(i)?color:0x708698);
            T(p.X+78,p.Y+38,Topic(i),21,known||Open(i)?ink:soft);
            string note=i switch
            {
                1 or 2=>L("Броня ","Armor ")+Rig.Roman(i+1),
                7 or 8=>L("Оружие ","Weapons ")+Rig.Roman(i-5),
                _=>Branch(i)
            };
            string branch=Tech.IsInfluence(i)?$"+{Tech.IncomeStep} "+L("ВЛ / 5 с","INF / 5 s"):(i+1).ToString("00")+"  "+note;
            T(p.X+78,p.Y+10,branch,15,color);
            if(known)
            {
                Glyph(shapes,DeskGlyph.Ready,p.X+w-28,p.Y+34,cold,11);
                if(h.East&&i==Tech.Autopilot)T(p.X+w-99,p.Y+14,L("Всегда","Native"),15,cold);
            }
            else
            {
                Resources.Icon(shapes,Resources.Science,p.X+w-64,p.Y+22,9,color);
                bool priceHover=g.Front.Pointer.X>=p.X+w-84&&g.Front.Pointer.X<p.X+w&&
                    g.Front.Pointer.Y>=p.Y+9&&g.Front.Pointer.Y<p.Y+36;
                labels.Add(new(new(p.X+w-46,p.Y+14,90),Tech.Price(i).ToString(),16,priceHover?ink:color)
                    {Tooltip=priceHover?Resources.CostDetail(g,Resources.Science,Tech.Price(i)):null});
                if(!Open(i))Glyph(shapes,DeskGlyph.Locked,p.X+w-27,p.Y+51,soft,9);
            }
        }
        int fee=Tech.Price(active),tone=Tone(active);
        bool owned=Known(active),enabled=!owned&&Open(active)&&h.Science>=fee;
        int parent=Tech.Previous(active);
        string effect=active==Tech.FactoryReserve?
            L("Бесплатная машина через 90 с","One free vehicle after 90 s"):Tech.IsInfluence(active)?
            L($"Штаб даёт ещё {Tech.IncomeStep} ВЛ каждые 5 с",$"HQ gains {Tech.IncomeStep} extra INF per 5 s"):active==Tech.Autopilot?
            (h.East?L("Машины автономны изначально","Vehicles are autonomous by default"):
            L("Пилоты вернутся в отряд","Pilots return to the squad")):desc[active];
        if(active is 7 or 8)
            effect+=L("   ·   Урон +","   ·   Damage +")+(active==7?20:40)+"%";
        R(285,-363,487,659,card);
        R(285,290,487,6,tone);
        T(316,247,Branch(active).ToUpperInvariant()+"    /    "+(active+1).ToString("00"),18,tone);
        T(316,190,Topic(active),32,ink);
        T(316,147,effect,Math.Min(19,670d/effect.Length),ink);
        T(316,107,owned?L("ИЗУЧЕНО","RESEARCHED"):enabled?L("ДОСТУПНО","AVAILABLE"):
            Open(active)?L("НЕ ХВАТАЕТ ОЧКОВ","NOT ENOUGH POINTS"):L("НУЖНЫ УСЛОВИЯ","LOCKED"),18,tone);
        R(316,79,425,2,raised);
        string tier=L("Лаборатория  ","Laboratory  ")+Tech.LabTier(active);
        T(316,38,tier,19,ink);
        T(568,38,L("Уровень  ","Level  ")+h.Campus.Lab,17,Lab(active)||owned?cold:hot);
        T(316,-4,parent<0?L("Начальный узел","Starting node"):L("Нужен узел    ","Requires    ")+Topic(parent),
            18,Tech.Eligible(h.Mask,active)||owned?soft:gold);
        Resources.Icon(shapes,Resources.Science,330,-62);
        T(359,-70,L("Запас  ","Stored  ")+h.Science,19,blue);
        T(558,-70,L("Цена  ","Cost  ")+(owned?0:fee),19,ink);
        T(316,-117,owned?L("Улучшение действует","Upgrade active"):
            h.Science<fee?L("Не хватает  ","Missing  ")+(fee-h.Science)+L(" ОИ"," RP"):
            L("Останется  ","Remaining  ")+(h.Science-fee)+L(" ОИ"," RP"),18,h.Science>=fee||owned?cold:gold);
        if(active==Tech.FactoryReserve)
            T(316,-158,L("Ещё 90 с после потери машины","Replacement 90 s after destruction"),18,cold);
        else if(Tech.IsInfluence(active))
        {
            int amount=Combat.HeadquartersIncome(g.BotCount,h.Mask);
            string gain=owned?"":$"  →  {amount+Tech.IncomeStep}";
            Resources.Icon(shapes,Resources.Cash,330,-149,11,gold);
            T(359,-158,L("Штаб  ","HQ  ")+amount+gain+L(" ВЛ / 5 с"," INF / 5 s"),18,gold);
        }
        else if(active is 1 or 2 or 7 or 8 or 18)
        {
            string bonus=active switch
            {
                1 or 2=>L("Броня всех машин ","All vehicle armor ")+Rig.Roman(active+1),
                7=>L("6 мест наземной техники","6 ground vehicle slots"),
                8=>L("10 мест на земле, 4 в воздухе","10 ground slots, 4 air slots"),
                _=>L("+2 места на земле и +2 в воздухе","+2 ground and +2 air slots")
            };
            T(316,-158,bonus,18,cold);
        }
        R(316,-231,425,52,LabButton(ptr)?0x2F5167:raised);
        TabIcon(shapes,345,-205,Desk.HQ,cold);
        T(375,-213,L("Лаборатория в штабе","Laboratory at HQ"),18,ink);
        T(701,-213,"J",18,cold);
        R(316,-331,425,67,enabled?(ConfirmStudy(ptr)?ink:cold):raised);
        Glyph(shapes,owned?DeskGlyph.Ready:enabled?DeskGlyph.Gear:DeskGlyph.Locked,346,-298,enabled?bg:owned?cold:soft);
        T(376,-305,owned?L("Изучено","Researched"):L("Изучить","Research"),22,enabled?bg:soft);
        if(!owned)T(640,-304,"ENTER",18,enabled?bg:soft);
        if(g.Notice.Length==0)
            T(-742,-435,L("ЛКМ    Подробнее      1–9    Выбор      R    Заводской резерв      Enter    Изучить",
                "LMB    Inspect      1–9    Select      R    Factory reserve      Enter    Research"),16,soft);
    }
}
