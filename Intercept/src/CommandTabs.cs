namespace CadDustLab;

internal enum Desk { Map,Orders,Garage,Research,Build,HQ,Deploy }

public sealed partial class Combat
{
    private int topic;
    private void OpenDesk(Desk desk)
    {
        DropTarget();
        if(desk!=Desk.Build)LeaveFieldBuild();
        if(desk==Desk.Deploy)
        {
            if(Dead)DeployKey(13);
            else CloseMenu();
            return;
        }
        Cue(Sound.Panel);
        // Switching sections is only navigation. Keep the viewport, explicit
        // orders, selected units, and the landing marker across all pages.
        bool assign=direct||Dead;
        bool building=buildMode>0&&buildMode!=OfficePage;
        if(Dead&&Side>0&&deployIndex==5&&!dropPin.HasValue)dropPin=cursor;
        noticeUntil=0;mapPanning=miniHeld=fundOpen=false;
        dragTask=null;dragOrigin=null;pressedMember=null;
        if(desk==Desk.Build&&!building)OpenBuild(assign);
        else if(desk!=Desk.Build)
        {
            buildMode=desk==Desk.HQ?OfficePage:0;
            delegateWork=false;namedEngineer=0;
        }
        direct=desk==Desk.Orders;treeOpen=desk==Desk.Research;
        garageOpen=desk==Desk.Garage;bench=0;
    }
    private bool TabClick(V point)
    {
        if(CommandScreen.TabAt(point) is {} next){OpenDesk(next);return true;}
        if(point.Y<318)return false;
        if(fundOpen)return false;
        if(point.X>=412&&point.X<=772&&point.Y<362)
        {
            DropTarget();
            if(Dead)CallMedic();
            else {fundOpen=true;fundPage=0;noticeUntil=0;}
        }
        else if(garageOpen&&bench>0&&point.X<=-597&&point.Y<364)WorkshopKey('V');
        return true;
    }
}

internal static partial class CommandScreen
{
    private static readonly int[] StartX={-772,-600,-400,-199,65,338,497,779};
    internal static Desk? TabAt(V p)
    {
        if(p.Y<374||p.Y>438)return null;
        for(int i=0;i<StartX.Length-1;i++)
            if(p.X>=StartX[i]&&p.X<StartX[i+1]-7)return (Desk)i;
        return null;
    }
    private static void TabIcon(List<ScreenPolygon> list,int x,int y,Desk id,int c)
    {
        void R(double a,double b,double w,double h)=>PortHud.Box(list,x+a,y+b,w,h,c);
        void P(params (double X,double Y)[] points)
        {
            var poly=new V[points.Length];
            for(int i=0;i<points.Length;i++)poly[i]=new V(x+points[i].X,y+points[i].Y,0);
            list.Add(new(poly,c));
        }
        switch(id)
        {
            case Desk.Map:
                P((-14,-10),(-6,-14),(-6,10),(-14,14));P((-3,-14),(4,-10),(4,14),(-3,10));
                P((7,-10),(14,-14),(14,10),(7,14));break;
            case Desk.Orders:
                for(int d=-8;d<6;d+=10)P((-13,d),(0,d+8),(13,d),(13,d-6),(0,d+2),(-13,d-6));break;
            case Desk.Garage:
                R(-17,-12,6,24);R(11,-12,6,24);R(-8,-11,16,19);R(-2,9,4,8);break;
            case Desk.Research:
                R(-2,-3,4,12);R(-11,-4,22,3);R(-13,-10,3,7);R(10,-10,3,7);
                R(-5,5,10,9);R(-16,-14,9,8);R(7,-14,9,8);break;
            case Desk.Build:
                P((-13,4),(-4,13),(13,-4),(5,-12));P((-13,-10),(-1,2),(3,-2),(-9,-14));break;
            case Desk.HQ:
                P((-14,3),(0,14),(14,3));R(-13,-12,6,12);R(-3,-12,6,12);R(7,-12,6,12);break;
            case Desk.Deploy:
                R(-14,-2,23,4);P((3,12),(15,0),(3,-12),(3,-6),(9,0),(3,6));break;
        }
    }

    private static Desk CurrentDesk(CombatSnapshot g)
    {
        var f=g.Field;
        return f.Tree?Desk.Research:f.Garage?Desk.Garage:f.Build==Combat.OfficePage?Desk.HQ:
            f.Build>0?Desk.Build:f.Direct?Desk.Orders:Desk.Map;
    }

    internal static void Header(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var f=g.Field;var h=g.Economy.Home;var front=g.Front;var p=front.Pointer;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string value,double size,int c)=>labels.Add(new(new(x,y,90),value,size,c));
        var active=CurrentDesk(g);
        var over=TabAt(p);
        bool inQueue=g.BoardingUnit>0;
        bool available=(front.Available&(1<<front.Selected))!=0;
        bool ready=!g.Dead||!inQueue&&available&&g.Support.Respawn<=0;
        string hint="";
        for(int i=0;i<StartX.Length-1;i++)
        {
            var page=(Desk)i;
            bool go=page==Desk.Deploy;
            int x=StartX[i],width=StartX[i+1]-x-7;
            bool on=page==active&&g.Fund==null,hovered=over==page;
            int accent=go&&g.Dead?gold:cold;
            int face=on||go&&ready&&hovered?accent:hovered?0x2F5167:go&&ready?0x214542:card;
            int c=on||go&&ready&&hovered?bg:go?ready?accent:soft:hovered?cold:ink;
            R(x,374,width,64,face);
            if(!on&&(hovered||go&&ready))R(x,374,width,3,accent);
            TabIcon(shapes,x+32,406,page,on?bg:go?c:over==page?cold:soft);
            string label=page switch
            {
                Desk.Map=>L("Карта","Map"),Desk.Orders=>L("Приказы","Orders"),Desk.Garage=>L("Техника","Vehicles"),
                Desk.Research=>L("Исследования","Research"),Desk.Build=>L("Строительство","Construction"),
                Desk.HQ=>L("Штаб","HQ"),_=>!g.Dead?L("В бой","Resume"):inQueue?L("Бронь места","Reserved"):
                    g.Support.Respawn>0?L("Высадка  ","Deploy  ")+Math.Ceiling(g.Support.Respawn)+L(" с"," s"):
                    !available?L("Нет выхода","Blocked"):L("Высадиться","Deploy")
            };
            T(x+61,396,label,22,c);
            if(hovered)hint=page switch
            {
                Desk.Map=>L("M     Обстановка и место высадки","M     Situation and deployment"),
                Desk.Orders=>L("R     Выберите бойцов рамкой. ПКМ отправляет их к цели.","R     Drag to select. Right-click a destination."),
                Desk.Garage=>L("V     Машины, модули и очередь производства","V     Vehicles, loadouts and production"),
                Desk.Research=>L("Выберите технологию для просмотра. Enter подтверждает изучение.","Inspect any technology. Enter confirms research."),
                Desk.Build=>L("N     Закажите постройку или назначьте инженера.","N     Order a building or assign an engineer."),
                Desk.HQ=>L("J     Лаборатория, завод и набор пехоты","J     Laboratory, factory and recruitment"),
                _=>!g.Dead?L("Закрыть карту и вернуться в бой","Close map and resume"):
                inQueue?L("Вы сядете в машину после сборки и окончания отсчёта","You will board when production and the countdown end"):
                !available?front.Issue:g.Support.Respawn>0?L("Дождитесь окончания отсчёта","Wait for the next wave"):
                L("Высадка    /    ","Deploy    /    ")+ExitLabel(g,front.Selected)
            };
        }
        if(g.Fund==null)
        {
            if(f.Tree)
            {
                R(-772,310,279,52,card);
                T(-752,327,L("Лаборатория   ","Laboratory   ")+h.Campus.Lab+" / 3",19,h.Campus.Lab>0?cold:gold);
            }
            else if(f.Garage&&g.Workshop==null)
            {
                R(-772,318,279,44,card);
                T(-752,331,L("ЗАВОД    /    ","FACTORY    /    ")+h.Campus.Works+" / 2",18,h.Campus.Works>0?cold:gold);
            }
            string stock=Resources.Draw(g,shapes,labels,p,-480,318,220);
            if(stock.Length!=0)hint=stock;
            bool hotCall=p.X>=412&&p.X<=772&&p.Y>=318&&p.Y<362;
            bool ask=g.Dead&&g.Support.Self.Open;
            R(412,318,360,44,hotCall&&(!g.Dead||ask)?0x2F5167:card);
            if(ask)
            {
                MapIcons.Care(shapes,new(443,340,0),13,h.East,cold);
                T(472,331,g.Rescue.Called?g.Rescue.Medic>0?L("Иду к тебе","On my way"):L("Ищем союзника","Searching"):
                    h.East?L("Позвать механика","Call mechanic"):L("Позвать медика","Call medic"),19,cold);
            }
            else
            {
                Glyph(shapes,g.Dead?DeskGlyph.Ping:DeskGlyph.Budget,443,340,g.Dead?soft:cold);
                T(472,331,g.Dead?ExitLabel(g,front.Selected):L("Бюджет штаба","HQ budget"),18,g.Dead?soft:cold);
                if(!g.Dead)T(739,331,"Y",16,soft);
            }
            if(hotCall)hint=ask?(g.Rescue.Called?AidHud.Hint(g):L("Позвать ближайшего свободного союзника для помощи","Request the nearest free responder")):
                g.Dead?front.Issue.Length>0?front.Issue:ExitLabel(g,front.Selected):L("Y     Резерв, автоматические расходы и история покупок","Y     Reserve, automated spending and transaction history");
        }
        if(hint.Length==0)hint=labels.Find(t=>t.Tooltip!=null)?.Tooltip??"";
        if(hint.Length==0)hint=DeskHelp(g);
        if(hint.Length>0)
        {
            labels.RemoveAll(t=>t.Position.Y< -411);
            R(-772,-446,1544,30,bg);
            T(-756,-437,hint,Math.Min(17,2310d/hint.Length),cold);
        }
    }
}
