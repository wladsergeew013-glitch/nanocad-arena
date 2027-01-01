namespace CadDustLab;

internal static partial class CommandScreen
{
    private static readonly string[] RadioNames={"Alpha","Bravo","Charlie","Delta","Echo","Foxtrot","Golf"};
    private static string PlaceName(CombatSnapshot g,int id)=>g.Language.Pick(Adviser.Callsigns[id],RadioNames[id]);
    internal static string ExitLabel(CombatSnapshot g,int selection)=>selection switch
    {
        0=>g.Language.Pick("Штаб","HQ"),
        5=>g.Economy.Home.East?g.Language.Pick("Мини-завод","Assembly plant"):g.Language.Pick("Капсула","Drop pod"),
        _=>g.Sectors[Sector.SpawnSite(selection)].Name+"  "+PlaceName(g,Sector.SpawnSite(selection))
    };
    private static string SiteState(Sector s,bool east,UiLanguage lang)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        return s.Contested?L("Идёт бой","Contested"):s.Owner==0?L("Свободна","Neutral"):
            s.Owner==(east?-1:1)?L("Наша","Allied"):L("У врага","Enemy");
    }
    // A clipped flag badge is shared by the terrain, overview and spawn list.
    // Key numbers are accelerators only. The site letter never changes.
    private static void SitePin(List<ScreenPolygon> list,List<ScreenLabel> labels,Sector site,double x,double y,double size,int tone)
    {
        void Shield(double r,int color)=>list.Add(new(new V[]{
            new(x-r,y+r*.65,0),new(x-r*.65,y+r,0),new(x+r*.65,y+r,0),new(x+r,y+r*.65,0),
            new(x+r,y-r*.61,0),new(x,y-r*1.14,0),new(x-r,y-r*.61,0)},color));
        Shield(size+2,bg);
        Shield(size,tone);
        if(site.Owner==0&&!site.Contested)Shield(size-2.25,0x1C3345);
        labels.Add(new(new V(x-size*.36,y-size*.47,90),site.Name,size*1.2,site.Owner==0&&!site.Contested?ink:bg));
    }
    internal static (int X,int Y,int Span,int Height) SpawnButton(int i)=>i switch
    {
        0=>(85,57,326,72),5=>(419,57,326,72),_=>(85+(i-1)*167,-38,159,85)
    };
    internal static int SpawnHit(V p,bool east)
    {
        for(int i=0;i<6;i++)
        {
            var (x,y,w,ht)=SpawnButton(i);
            if(p.X>=x&&p.X<x+w&&p.Y>=y&&p.Y<y+ht)return i;
        }
        return -1;
    }
    internal static bool OverSupport(V p)=>p.X>=85&&p.X<745&&p.Y>=-131&&p.Y< -59;
    internal static bool LaunchAt(V p,bool waiting)=>p.X>=85&&p.X<(waiting?375:745)&&p.Y>=-303&&p.Y< -224;
    internal static bool RescueAt(V p)=>p.X>=386&&p.X<737&&p.Y>=-296&&p.Y< -231;
    private static void DrawDeployment(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double ht,int c)=>PortHud.Box(shapes,x,y,w,ht,c);
        void T(double x,double y,string text,double size=17,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        var h=g.Economy.Home;var front=g.Front;var p=front.Pointer;
        T(91,256,g.MatchClock(),20,ink);
        T(301,256,L("ТОЧКИ","SITES"),16,soft);
        T(442,256,L("В СТРОЮ","ACTIVE"),16,soft);
        T(617,256,L("ПОТЕРИ","LOSSES"),16,soft);
        for(int i=0;i<2;i++)
        {
            bool east=i!=0;
            int y=225-i*30;
            var team=g.Strength(east);
            int color=Banner.Color(east);
            R(91,y-1,5,21,color);
            T(110,y,g.Language.Faction(east),19,color);
            T(312,y,g.Sectors.Count(s=>s.Owner==(east?-1:1))+" / "+Sector.Count,18);
            T(464,y,(team.Foot+team.Pilots)+" / "+team.Count,18);
            T(638,y,g.Scores.Where(row=>row.IsCt==east).Sum(row=>row.Deaths).ToString(),18);
        }
        R(85,178,660,2,raised);
        T(87,144,L("МЕСТО ВЫСАДКИ","DEPLOYMENT"),17,soft);
        bool pod=front.Selected==5&&!h.East,queued=g.BoardingUnit>0;
        bool legal=(front.Available&(1<<front.Selected))!=0;
        int hit=SpawnHit(p,h.East);
        if(g.Field.View.Inside(p))
        {
            foreach(var s in g.Sectors)
                if((g.Field.View.Plot(s.Center)-p).Length<=17)hit=Sector.SpawnKey(s.Id);
        }
        if(pod)
        {
            T(526,144,L("Итого","Total"),16,soft);
            Resources.Price(g,shapes,labels,591,144,Combat.Fare+(g.Field.Armored?Combat.GuardFee:0),g.Field.Armored?Combat.GuardPower:0,size:17);
        }
        else T(634,144,L("Бесплатно","Free"),16,cold);
        for(int i=0;i<6;i++)
        {
            var (x,y,w,ht)=SpawnButton(i);
            bool ok=(front.Available&(1<<i))!=0,on=front.Selected==i;
            int face=on?0x224849:i==hit?0x2A4A61:raised;
            R(x,y,w,ht,face);
            if(on)
            {
                int edge=ok?gold:0xFF695E;
                R(x,y,w,3,edge);R(x,y,3,ht,edge);R(x+w-3,y,3,ht,edge);R(x,y+ht-3,w,3,edge);
            }
            if(i==0||i==5)
            {
                int tone=on?cold:ok?ink:soft;
                if(i==0)TabIcon(shapes,x+33,y+36,Desk.HQ,tone);
                else Glyph(shapes,h.East?DeskGlyph.Plant:DeskGlyph.Pod,x+33,y+36,tone,16);
                T(x+63,y+40,ExitLabel(g,i),20,on?cold:ink);
                if(i==0)T(x+63,y+14,L("В тылу базы","Behind HQ"),16,soft);
                else if(h.East)T(x+63,y+14,ok?L("Выход свободен","Exit clear"):g.Support.Factory==null?L("Не построен","Not built"):L("Выход закрыт","Exit blocked"),16,soft);
                else
                {
                    Resources.Price(g,shapes,labels,x+63,y+14,Combat.Fare);
                    T(x+145,y+14,DropPod.Duration+L(" с в полёте"," s flight"),16,soft);
                }
                if(on||!ok)Glyph(shapes,on&&ok?DeskGlyph.Ready:DeskGlyph.Locked,x+w-23,y+49,ok?cold:soft,10);
                continue;
            }
            var flag=g.Sectors[Sector.SpawnSite(i)];
            int tint=PlanDrawing.SectorColor(flag,h.East);
            SitePin(shapes,labels,flag,x+30,y+54,17,tint);
            T(x+58,y+48,PlaceName(g,flag.Id),17,ink);
            string state=SiteState(flag,h.East,g.Language);
            if(!ok&&!h.East&&flag.Owner==1&&!flag.Contested)state=L("Опасно","Unsafe");
            T(x+15,y+13,state,16,tint);
            if(!h.East)Glyph(shapes,ok?DeskGlyph.Ready:DeskGlyph.Locked,x+w-21,y+21,ok?cold:soft,8);
            else if(g.Field.Focus==flag.Id)Glyph(shapes,DeskGlyph.Focus,x+w-21,y+21,gold,9);
        }
        if(pod)
        {
            bool guard=g.Field.Armored;
            int tint=guard?cold:soft;
            R(85,-131,660,72,OverSupport(p)?0x28455B:0x0C1E2D);
            R(104,-105,39,20,guard?cold:0x465F72);
            R(guard?126:107,-102,14,14,guard?bg:ink);
            T(160,-89,L("Автотурель на капсуле","Pod turret"),19,guard?cold:ink);
            T(160,-116,L("Прикрывает место высадки до уничтожения капсулы","Guards the landing site until the pod is destroyed"),16,soft);
            T(490,-89,"+",18,tint);
            Resources.Price(g,shapes,labels,511,-89,Combat.GuardFee,Combat.GuardPower,size:17);
            T(715,-89,"X",16,soft);
        }
        else
        {
            // Orders and inspected flags have a separate focus. The deployment
            // panel always describes the same destination Enter will use.
            int selected=front.Selected;
            int accent=queued?soft:legal?gold:0xFF695E;
            R(85,-131,660,72,0x0C1E2D);R(85,-131,4,72,accent);
            if(selected is >=1 and <=4)
            {
                var spawn=g.Sectors[Sector.SpawnSite(selected)];
                SitePin(shapes,labels,spawn,123,-94,19,PlanDrawing.SectorColor(spawn,h.East));
            }
            else if(selected==0)TabIcon(shapes,124,-94,Desk.HQ,accent);
            else Glyph(shapes,DeskGlyph.Focus,124,-94,accent,16);
            T(158,-87,queued?L("Ожидание техники","Reserved vehicle"):ExitLabel(g,selected),21,ink);
            T(158,-115,queued?Combat.ChassisName(g.BoardingUnit,h.East,g.Language):legal?
                L("Выбрано для высадки","Selected for deployment"):L("Высадка закрыта","Deployment unavailable"),16,accent);
            if(!queued&&front.Target is {} exit)
            {
                var delta=exit-g.PlayerEye;
                int distance=(int)Math.Round(Math.Sqrt(delta.X*delta.X+delta.Y*delta.Y)/36);
                T(535,-87,distance+L(" м"," m"),19,ink);
                T(535,-115,L("от места падения","from last position"),15,soft);
            }
        }
        R(85,-150,660,2,raised);
        string info=queued?L("Бронь    ","Reserved    ")+Combat.ChassisName(g.BoardingUnit,h.East,g.Language):
            front.Issue.Length>0?front.Issue:pod?(front.Pinned?L("Метка закреплена. ПКМ на карте снимает её.","Pinned. Right-click on the map to unpin."):
            L("ЛКМ на карте закрепляет метку.","Left-click the map to pin your drop.")):
            h.East?L("Доступны штаб и свой мини-завод.","Deploy at HQ or your assembly plant."):
            L("Можно высадиться на своей точке без противников.","You can deploy at an allied site when it is safe.");
        T(91,-189,info,Math.Min(17,968d/Math.Max(1,info.Length)),queued||!legal?gold:soft);
        bool showAid=g.Support.Respawn>0;
        bool ready=!queued&&!showAid&&legal;
        R(85,-303,showAid?290:660,79,ready?(LaunchAt(p,false)?0x90FFE2:cold):raised);
        if(showAid)
        {
            R(85,-303,290*Math.Clamp(1-g.Support.Respawn/10,0,1),5,cold);
            AidHud.Card(shapes,labels,g,true);
        }
        Glyph(shapes,showAid?DeskGlyph.Timer:ready?DeskGlyph.Ready:DeskGlyph.Locked,112,-264,ready?bg:soft);
        T(141,-271,showAid?L("Высадка через ","Deploy in ")+Math.Ceiling(g.Support.Respawn)+L(" с"," s"):
            queued?L("Место зарезервировано","Seat reserved"):ready?L("ENTER    Высадиться   ·   ","ENTER    Deploy   ·   ")+ExitLabel(g,front.Selected):L("Выберите доступную точку","Select an available site"),20,ready?bg:soft);
    }
}
