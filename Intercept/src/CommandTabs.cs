namespace CadDustLab;

internal enum Desk { Map,Orders,Research,Build,HQ,Inventory,Deploy,Garage }

public sealed partial class Combat
{
    private int topic;
    private void OpenDesk(Desk desk)
    {
        if(factoryVisit)return;
        if(desk==Desk.Garage&&(!AtGarage||Dead||Driving))return;
        DropTarget();
        if(desk!=Desk.Build)LeaveFieldBuild();
        if(desk==Desk.Deploy)
        {
            if(inventoryOpen&&PackChanged)
            {
                Show("Примените набор или вернитесь к карте","Apply the loadout or return to the map");
                return;
            }
            if(Dead)DeployKey(13);
            else CloseMenu();
            return;
        }
        if(desk==Desk.Inventory)
        {
            if(!inventoryOpen)BeginInventory();
        }
        else ClearInventory();
        Cue(Sound.Panel);
        // Switching sections is only navigation. Keep the viewport, explicit
        // orders, selected units, and the landing marker across all pages.
        bool assign=direct||Dead;
        bool building=buildMode>0&&buildMode!=OfficePage;
        if(Dead&&Side>0&&deployIndex==5&&!dropPin.HasValue)dropPin=cursor;
        noticeUntil=0;mapPanning=fundOpen=false;
        dragTask=null;dragOrigin=null;pressedMember=null;
        if(desk==Desk.Build&&!building)OpenBuild(assign);
        else if(desk!=Desk.Build)
        {
            buildMode=desk==Desk.HQ?OfficePage:0;
            delegateWork=false;namedEngineer=0;
        }
        direct=desk==Desk.Orders;treeOpen=desk==Desk.Research;
        manageFleet=false;garageOpen=desk==Desk.Garage;specialOrder=bench=0;
    }
    private bool TabClick(V point)
    {
        if(garageOpen)
        {
            if(CommandScreen.LeaveFactory(point)){CloseMenu();return true;}
            return point.Y>=369;
        }
        if(CommandScreen.TabAt(point) is {} next){OpenDesk(next);return true;}
        if(point.Y<318)return false;
        if(fundOpen)return false;
        if(MapCanvas&&buildMode==0&&CommandScreen.PanelToggle(point))
        {
            mapExpanded=!mapExpanded;Cue(Sound.Panel);
            return true;
        }
        if(point.X>=412&&point.X<=772&&point.Y<362)
        {
            DropTarget();
            fundOpen=true;fundPage=0;noticeUntil=0;
        }

        return true;
    }
}

internal static partial class CommandScreen
{
    private static readonly int[] StartX={-772,-614,-420,-162,97,246,472,779};
    internal static int TabCenter(Desk desk)=>desk==Desk.Garage?throw new ArgumentOutOfRangeException(nameof(desk)):(StartX[(int)desk]+StartX[(int)desk+1]-7)/2;
    internal static bool LeaveFactory(V p)=>p.X>=460&&p.X<742&&p.Y>=380&&p.Y<430;
    internal static bool PanelToggle(V p)=>p.X>=-772&&p.X< -493&&p.Y>=318&&p.Y<362;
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
            case Desk.Inventory:
                R(-7,9,14,4);R(-7,6,3,4);R(4,6,3,4);
                P((-12,-12),(12,-12),(12,4),(8,8),(-8,8),(-12,4));R(-16,-9,3,12);R(13,-9,3,12);
                PortHud.Box(list,x-8,y-4,16,3,c==bg?cold:bg);break;
            case Desk.Deploy:
                R(-14,-2,23,4);P((3,12),(15,0),(3,-12),(3,-6),(9,0),(3,6));break;
        }
    }

    private static Desk CurrentDesk(CombatSnapshot g)
    {
        var f=g.Field;
        return f.Inventory!=null?Desk.Inventory:f.Tree?Desk.Research:f.Garage?Desk.Garage:f.Build==Combat.OfficePage?Desk.HQ:
            f.Build>0?Desk.Build:f.Direct?Desk.Orders:Desk.Map;
    }

    internal static void Header(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var f=g.Field;var h=g.Economy.Home;var front=g.Front;var p=front.Pointer;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string value,double size,int c)=>labels.Add(new(new(x,y,90),value,size,c));
        void Explain(string info)
        {
            if(info.Length==0)return;
            labels.RemoveAll(t=>t.Position.Y< -411);
            R(-772,-446,1544,30,bg);
            T(-756,-437,info,Math.Min(17,2310d/info.Length),cold);
        }
        if(f.Garage)
        {
            // The factory is a world interaction. It has no map tabs or budget links.
            bool exit=LeaveFactory(p);
            R(-742,371,1484,1,0x345268);
            TabIcon(shapes,-720,405,Desk.Garage,cold);
            T(-686,395,L("ЗАВОД","FACTORY")+(h.Campus.Works>1?"  II":"  I"),25,ink);
            for(int id=0;id<2;id++)
            {
                int x=-409+222*id;
                Resources.Icon(shapes,id,x,405,12);
                T(x+25,397,Resources.Name(id,g.Language),16,soft);
                T(x+130,395,Resources.Stock(g,id).ToString(),21,Resources.Color(id));
            }
            T(65,397,L("Личные очки","Order points"),16,soft);
            T(211,395,g.FactoryPass.Balance.ToString(),21,gold);
            R(460,380,282,50,exit?cold:0x1C3547);
            T(481,397,L("M    Выйти с завода","M    Leave factory"),18,exit?bg:ink);
            Explain(labels.Find(t=>t.Tooltip!=null)?.Tooltip??"");
            return;
        }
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
            int face=go&&ready&&hovered?accent:hovered?0x2B475D:on?0x183F48:go&&ready?0x214542:0x102234;
            int c=go&&ready&&hovered?bg:go?ready?accent:soft:on||hovered?cold:ink;
            R(x,374,width,58,face);
            if(on||hovered)R(x,374,width,on?5:3,accent);
            TabIcon(shapes,x+24,403,page,go||on||hovered?c:soft);
            string label=page switch
            {
                Desk.Map=>L("Карта","Map"),Desk.Orders=>L("Приказы","Orders"),
                Desk.Research=>L("Исследования","Research"),Desk.Build=>L("Строительство","Construction"),
                Desk.HQ=>L("Штаб","HQ"),Desk.Inventory=>L("Инвентарь","Inventory"),_=>!g.Dead?L("В бой","Resume"):inQueue?L("Бронь места","Reserved"):
                    g.Support.Respawn>0?L("Высадка  ","Deploy  ")+Math.Ceiling(g.Support.Respawn)+L(" с"," s"):
                    !available?L("Нет выхода","Blocked"):L("Высадиться","Deploy")
            };
            T(x+47,393,label,Math.Min(20,(width-54)*1.52/label.Length),c);
            if(hovered)hint=page switch
            {
                Desk.Map=>L("M     Обстановка и место высадки","M     Situation and deployment"),
                Desk.Orders=>L("R     Выберите бойцов рамкой. ПКМ отправляет их к цели.","R     Drag to select. Right-click a destination."),
                Desk.Research=>L("Выберите технологию для просмотра. Enter подтверждает изучение.","Inspect any technology. Enter confirms research."),
                Desk.Build=>L("N     Закажите постройку или назначьте инженера.","N     Order a building or assign an engineer."),
                Desk.Inventory=>L("I    Выберите оружие, броню и полевой комплект. Примените набор перед высадкой.","I    Choose armor, weapons and field kit. Apply the loadout before deploying."),
                Desk.HQ=>L("J     Лаборатория, завод и набор пехоты","J     Laboratory, factory and recruitment"),
                _=>!g.Dead?L("Закрыть карту и вернуться в бой","Close map and resume"):
                inQueue?L("Вы сядете в машину после сборки и окончания отсчёта","You will board when production and the countdown end"):
                !available?front.Issue:g.Support.Respawn>0?L("Дождитесь окончания отсчёта","Wait for the next wave"):
                L("Высадка    /    ","Deploy    /    ")+ExitLabel(g,front.Selected)
            };
        }
        if(g.Fund==null)
        {
            if(f.Inventory!=null)
            {
                R(-772,318,279,44,card);
                Glyph(shapes,DeskGlyph.Kit,-745,340,cold);
                T(-717,331,L("Снаряжение","Loadout")+"   "+g.Pilot.XP+" XP",18,ink);
            }
            else if(f.Tree)
            {
                R(-772,310,279,52,card);
                T(-752,327,L("Лаборатория   ","Laboratory   ")+h.Campus.Lab+" / 3",19,h.Campus.Lab>0?cold:gold);
            }
            string stock=Resources.Draw(g,shapes,labels,p,-480,318,220);
            if(stock.Length!=0)hint=stock;
            bool budget=p.X>=412&&p.X<=772&&p.Y>=318&&p.Y<362;
            R(412,318,360,44,budget?0x2F5167:card);
            Glyph(shapes,DeskGlyph.Budget,443,340,cold);
            T(472,331,L("Бюджет штаба","HQ budget"),18,budget?cold:ink);
            T(739,331,"Y",16,soft);
            if(budget)hint=L("Y     Резерв, автоматические расходы и история покупок","Y     Reserve, automated spending and transaction history");
            if(f.Inventory==null&&!f.Tree&&!f.Garage&&f.Build==0)
            {
                bool full=f.View.Expanded,overToggle=PanelToggle(p);
                int tone=overToggle?cold:ink;
                R(-772,318,279,44,overToggle?0x2F5167:card);
                for(int i=0;i<4;i++)
                {
                    int dx=i%2==0?1:-1,dy=i<2?1:-1;
                    int x=-745+(full?4:12)*dx,y=340+(full?3:10)*dy;
                    R(x+(full==(dx>0)?0:-8),y-1,10,3,tone);
                    R(x-1,y+(full==(dy>0)?0:-7),3,9,tone);
                }
                T(-717,331,full?L("Показать панель","Show panel"):L("Развернуть карту","Expand map"),18,tone);
                if(overToggle)hint=full?L("Вернуть боковую панель. Приказы и метка сохранятся.","Restore the side panel without losing the selection or orders."):
                    L("Скрыть панель и увеличить карту. Место высадки сохранится.","Hide the panel and enlarge the map. Your deployment marker stays put.");
            }
        }
        if(hint.Length==0)hint=labels.Find(t=>t.Tooltip!=null)?.Tooltip??"";
        if(hint.Length==0)hint=DeskHelp(g);
        Explain(hint);
    }
}
