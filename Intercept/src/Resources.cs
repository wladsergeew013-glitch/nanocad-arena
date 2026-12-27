namespace CadDustLab;

// One geometric alphabet for both renderers, including the CAD host, where
// font fallback for pictographic characters is not guaranteed.
internal static class Resources
{
    internal const int Cash=0,Power=1,Metal=2,Science=3;
    internal static int Color(int id)=>id switch{Cash=>0xFFDA76,Power=>0x5FF3D4,Metal=>0xF5AE7D,_=>0x71BFFF};
    internal static string Name(int id,UiLanguage lang)=>id switch
    {
        Cash=>lang.Pick("Влияние","Influence"),Power=>lang.Pick("Энергия","Energy"),
        Metal=>lang.Pick("Металл","Scrap"),_=>lang.Pick("Очки исследований","Research points")
    };
    internal static int Stock(CombatSnapshot g,int id)=>id switch
    {
        Cash=>g.Field.Budget,Power=>g.Economy.Home.Power,Metal=>g.Economy.Home.Metal,_=>g.Economy.Home.Science
    };
    internal static string Growth(CombatSnapshot g,int id)
    {
        var b=g.Economy.Home;
        int side=b.East?-1:1;
        double amount=id switch
        {
            Cash=>Math.Min(5000-g.Field.Budget,Combat.IncomeFor(g.Sectors,side,g.BotCount,b.Mask)),
            Power=>Combat.PowerRate(g.Grid,side,b.Mask),
            Metal=>Combat.MetalIncome(g.Yards,side),
            _=>b.Campus.Lab==0?0:Combat.ScienceRate(b.Mask,Combat.Held(g.Sectors,side))
        };
        return "+"+Math.Max(0,amount).ToString("0.##")+(id is Cash or Metal?"/5":"/1")+g.Language.Pick("с","s");
    }
    internal static string Detail(CombatSnapshot g,int id)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        string meaning=id switch
        {
            Cash=>L("Набор, техника, вооружение и стройка","Recruitment, vehicles, equipment and building"),
            Power=>L("Питание техники и укреплений. Источник — генераторы","Vehicles and fortifications. Supplied by generators"),
            Metal=>L("Укрытия и оборона. Лом из мастерских и с поля боя","Cover and defenses. Salvage yards and battlefield scrap"),
            _=>g.Economy.Home.Campus.Lab>0?L("Технологии. Захваченные точки ускоряют исследования","Technology. Held points accelerate research"):
                L("Для прироста нужна лаборатория. Заказать во вкладке «Штаб»","Order a laboratory under HQ to start production")
        };
        return Name(id,g.Language)+"   "+Stock(g,id)+"    "+Growth(g,id)+"     /     "+meaning;
    }
    internal static string CostDetail(CombatSnapshot g,int id,int price)
    {
        int now=Stock(g,id);
        return Name(id,g.Language)+"    "+g.Language.Pick("Цена ","Cost ")+price+
            g.Language.Pick("   В наличии ","   Available ")+now+(now<price?
            g.Language.Pick("   Не хватает ","   Short ")+(price-now):g.Language.Pick("   Останется ","   Remaining ")+(now-price));
    }
    // The icon and number form one hover region. Each shortage is independent
    // so the commander can see which of the three accounts needs funding.
    internal static void Price(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels,
        double x,double y,int cash,int power=0,int scrap=0,int size=16,V? cursor=null)
    {
        V p=cursor??g.Front.Pointer;
        void Value(int id,int amount)
        {
            if(amount<=0)return;
            string number=amount.ToString();
            double width=size*(1.9+.63*number.Length);
            bool over=p.X>=x-3&&p.X<x+width-3&&p.Y>=y-4&&p.Y<y+size+4;
            int color=Stock(g,id)<amount?0xFF9068:Color(id);
            if(over)PortHud.Box(shapes,x-3,y-3,width-2,size+6,0x345169);
            Icon(shapes,id,x+.5*size,y+.45*size,size*.58);
            labels.Add(new(new(x+1.32*size,y,90),number,size,over?0xF5FFFF:color)
                {Tooltip=over?CostDetail(g,id,amount):null});
            x+=width;
        }
        Value(Cash,cash);Value(Power,power);Value(Metal,scrap);
    }

    internal static void Icon(List<ScreenPolygon> list,int id,double x,double y,double size=13,int? tint=null)
    {
        int color=tint??Color(id);
        double k=size/14;
        void P(params (int X,int Y)[] points)
        {
            var poly=new V[points.Length];
            for(int i=0;i<points.Length;i++)poly[i]=new(x+k*points[i].X,y+k*points[i].Y,0);
            list.Add(new(poly,color));
        }
        switch(id)
        {
            case Cash:
                for(int d=-9;d<7;d+=8)
                {
                    P((-13,d),(0,d-6),(0,d),(-13,d+6));
                    P((0,d-6),(13,d),(13,d+6),(0,d));
                }
                break;
            case Power:
                P((1,15),(12,15),(0,-2),(-12,-2));
                P((-2,3),(12,3),(-7,-16));break;
            case Metal:
                P((-8,11),(10,11),(14,6),(-4,6));P((-12,2),(4,2),(8,-3),(-8,-3));
                P((-3,-6),(11,-6),(15,-11),(1,-11));P((-13,-6),(-7,-6),(-3,-11),(-9,-11));break;
            default:
                P((-7,14),(7,14),(7,10),(-7,10));P((-5,10),(-1,10),(-1,2),(-5,2));
                P((1,10),(5,10),(5,2),(1,2));
                P((-5,3),(-1,1),(-9,-10),(-13,-10));P((5,3),(1,1),(9,-10),(13,-10));
                P((-8,-5),(8,-5),(13,-11),(10,-14),(-10,-14),(-13,-11));break;
        }
    }
    internal static string Draw(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels,V pointer,int x,int y,int span)
    {
        string hint="";
        for(int id=0;id<4;id++,x+=span)
        {
            bool over=pointer.X>=x&&pointer.X<x+span-6&&pointer.Y>=y&&pointer.Y<y+44;
            if(over)hint=Detail(g,id);
            int c=Color(id);
            PortHud.Box(shapes,x,y,span-6,44,over?0x2F5167:0x132637);
            Icon(shapes,id,x+24,y+22,13);
            string amount=Stock(g,id).ToString(),rate=Growth(g,id);
            labels.Add(new(new(x+47,y+12,90),amount,Math.Min(23,112d/amount.Length),c));
            labels.Add(new(new(x+span-18-rate.Length*9.5,y+14,90),rate,15,over?0xEFF7FF:0xABBDD0));
        }
        return hint;
    }
}
