namespace CadDustLab;

internal static partial class CommandScreen
{
    private static V Node(int i)=>i==Tech.Autopilot?new(-770,-363,0):new(-770+353*(i%3),218-86*(i/3),0);
    internal static int NodeAt(V p)
    {
        for(int i=0;i<Tech.Count;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<(i==Tech.Autopilot?1020:314)&&d.Y>=0&&d.Y<(i==Tech.Autopilot?56:78))return i;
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
        bool Known(int i)=>Tech.Has(h.Mask,i)||i==Tech.Autopilot&&h.East;
        bool Lab(int i)=>h.Campus.Lab>=Tech.LabTier(i);
        bool Open(int i)=>Lab(i)&&Tech.Eligible(h.Mask,i);
        int Tone(int i)=>Known(i)?cold:!Open(i)?soft:h.Science<Tech.Price(i)?blue:gold;
        int active=Math.Clamp(g.Field.Topic,0,Tech.Autopilot);
        for(int i=0;i<Tech.Count;i++)
        {
            var p=Node(i);bool known=Known(i),wide=i==Tech.Autopilot;
            int color=Tone(i);
            int w=wide?1020:314,height=wide?56:78;
            if(!wide&&i%3!=0)
            {
                int signal=Known(i-1)?cold:0x37536B;
                R(p.X-39,p.Y+38,26,3,signal);
                shapes.Add(new(new[]{p+new V(-16,47,0),p+new V(-5,39,0),p+new V(-16,31,0)},signal));
            }
            if(i==active)R(p.X-3,p.Y-3,w+6,height+6,ink);
            R(p.X,p.Y,w,height,i==active?0x204158:i==hover?0x2F5167:known?0x143439:Open(i)?raised:card);
            R(p.X,p.Y,4,height,color);
            if(!wide)TechIcon(shapes,p,i,known||Open(i)?color:0x708698);
            else
            {
                R(-745,-346,24,24,color);R(-741,-342,16,16,card);R(-737,-338,8,8,color);
                for(int j=0;j<3;j++){R(-750,-344+7*j,5,3,color);R(-721,-344+7*j,5,3,color);}
            }
            double x=p.X+78;
            T(x,p.Y+(wide?19:44),Topic(i),21,known||Open(i)?ink:soft);
            string branch=(i+1).ToString("00")+"  "+branches[i/3];
            T(wide?x+225:x,p.Y+(wide?20:14),branch,15,color);
            if(known)
                T(p.X+w-77,p.Y+(wide?20:14),h.East&&wide?L("Всегда","Native"):L("Готово","Done"),15,cold);
            else
            {
                Resources.Icon(shapes,Resources.Science,p.X+w-64,p.Y+(wide?29:22),9,color);
                bool priceHover=g.Front.Pointer.X>=p.X+w-84&&g.Front.Pointer.X<p.X+w&&
                    g.Front.Pointer.Y>=p.Y+(wide?16:9)&&g.Front.Pointer.Y<p.Y+(wide?42:36);
                labels.Add(new(new(p.X+w-46,p.Y+(wide?20:14),90),Tech.Price(i).ToString(),16,priceHover?ink:color)
                    {Tooltip=priceHover?Resources.CostDetail(g,Resources.Science,Tech.Price(i)):null});
                if(!Open(i))
                {
                    R(p.X+w-(wide?113:34),p.Y+(wide?20:46),15,10,soft);
                    R(p.X+w-(wide?110:31),p.Y+(wide?30:56),9,7,soft);
                    R(p.X+w-(wide?108:29),p.Y+(wide?30:56),5,5,card);
                }
            }
        }
        int fee=Tech.Price(active),tone=Tone(active);
        bool owned=Known(active),enabled=!owned&&Open(active)&&h.Science>=fee;
        int parent=Tech.Previous(active);
        string effect=active==Tech.Autopilot?
            (h.East?L("Машины автономны изначально","Vehicles are autonomous by default"):
            L("Пилоты вернутся в отряд","Pilots return to the squad")):desc[active];
        R(285,-363,487,659,card);
        R(285,290,487,6,tone);
        T(316,247,branches[active/3].ToUpperInvariant()+"    /    "+(active+1).ToString("00"),18,tone);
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
        R(316,-231,425,52,LabButton(ptr)?0x2F5167:raised);
        T(334,-213,L("Лаборатория в штабе","Laboratory at HQ"),18,ink);
        T(701,-213,"J",18,cold);
        R(316,-331,425,67,enabled?(ConfirmStudy(ptr)?ink:cold):raised);
        T(341,-305,owned?L("Изучено","Researched"):L("Изучить","Research"),22,enabled?bg:soft);
        if(!owned)T(640,-304,"ENTER",18,enabled?bg:soft);
        if(g.Notice.Length==0)
            T(-742,-435,L("ЛКМ    Подробнее      1–9    Выбор      Enter    Изучить","LMB    Inspect      1–9    Select      Enter    Research"),16,soft);
    }
}
