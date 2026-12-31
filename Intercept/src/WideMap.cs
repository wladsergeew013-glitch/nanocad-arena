namespace CadDustLab;

internal static partial class CommandScreen
{
    private static int MarginY(int site)=>208-site*69;
    internal static int MarginFlag(TacticalView view,V p)
    {
        if(!view.Expanded||view.Level!=0||p.X<612||p.X>772)return -1;
        for(int i=0;i<Sector.Count;i++)if(Math.Abs(p.Y-MarginY(i))<=28)return i;
        return -1;
    }

    // Only the label moves. A leader keeps the exact position of the player
    // visible if the revive timer would be painted over a site letter.
    private static V AidMarker(CombatSnapshot game,List<ScreenPolygon> list,V pixel)
    {
        var view=game.Field.View;
        if(!view.Inside(pixel))return pixel;
        foreach(var site in game.Sectors)
        {
            var flag=view.Plot(site.Center);
            if(Math.Abs(flag.Y-pixel.Y)>32||pixel.X<flag.X-56||pixel.X>flag.X+33)continue;
            double direction=pixel.Y<flag.Y?-1:1;
            double y=flag.Y+direction*38;
            if(y<view.YMin+15||y>view.YMax-15)y=flag.Y-direction*38;
            V label=new(Math.Clamp(pixel.X,view.XMin+16,view.XMax-39),y,0);
            DraftGeometry.AddLine(list,pixel,label,soft,1.5);
            return label;
        }
        return pixel;
    }

    // At overview zoom the whole combat zone fits vertically. Show unobtrusive
    // coordinate ticks in the margins, never fake terrain a player can click.
    private static void MapMargins(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var view=g.Field.View;
        if(view.Level>0)return;
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string text,int size,int c)=>labels.Add(new(new V(x,y,90),text,size,c));
        string L(string a,string b)=>g.Language.Pick(a,b);
        for(int dir=-1;dir<=1;dir+=2)
        {
            double at=dir*view.XMax;
            R(at-1,view.YMin,2,704,0x325162);
            for(int i=1;i<32;i++)
            {
                double y=view.YMin+i*22,w=i%4==0?13:5;
                R(at+(dir>0?4:-4-w),y,w,1.5,0x456272);
                if(i%4==0)T(at+(dir>0?24:-44),y-6,(8-i/4).ToString("00"),14,0x6C8A9B);
            }
        }
        T(-768,262,L("СИЛЫ","FORCES"),16,soft);
        for(int i=0;i<2;i++)
        {
            int color=Banner.Color(i!=0),y=224-i*38;
            R(-768,y,11,15,color);
            T(-744,y,g.Language.Faction(i!=0),18,color);
        }
        T(-768,115,L("ОБОЗНАЧЕНИЯ","SYMBOLS"),16,soft);
        MapIcons.Infantry(shapes,new(-756,74,0),9,ink);
        T(-730,66,L("Пехота","Infantry"),17,ink);
        MapIcons.Vehicle(shapes,new(-756,28,0),12,2,ink);
        T(-730,20,L("Техника","Ground"),17,ink);
        MapIcons.Vehicle(shapes,new(-756,-18,0),12,3,ink);
        T(-730,-26,L("Авиация","Air"),17,ink);
        MapIcons.Care(shapes,new(-756,-64,0),10,g.Economy.Home.East,cold);
        T(-730,-72,L("Помощь","Aid"),17,ink);
        R(-768,-112,20,4,gold);
        T(-730,-118,L("Без пилота","Vacant"),17,ink);
        double length=20*36*view.Scale;
        R(-766,-380,length,2,soft);R(-766,-380,2,7,soft);R(-768+length,-380,2,7,soft);
        T(-688,-386,L("20 м","20 m"),17,soft);
        T(616,262,L("КОНТРОЛЬ","CONTROL"),16,soft);
        foreach(var site in g.Sectors)
        {
            int y=MarginY(site.Id);
            bool hover=MarginFlag(view,g.Front.Pointer)==site.Id||
                view.Inside(g.Front.Pointer)&&(view.Plot(site.Center)-g.Front.Pointer).Length<=17;
            bool focused=g.Field.Focus==site.Id;
            if(hover||focused)
            {
                R(612,y-28,160,56,hover?0x2A4A61:raised);
                R(612,y-28,3,56,hover?ink:cold);
            }
            int color=PlanDrawing.SectorColor(site,g.Economy.Home.East);
            SitePin(shapes,labels,site,638,y,16,color);
            string state=SiteState(site,g.Economy.Home.East,g.Language);
            T(671,y-7,state,(int)Math.Min(17,158d/state.Length),color);
        }
        T(616,-386,g.MatchClock(),22,ink);
    }

    private static void MapOrderMarks(CombatSnapshot g,List<ScreenPolygon> shapes)
    {
        var f=g.Field;
        if(!f.Direct)return;
        foreach(var unit in f.Squad)
        {
            if(!f.Chosen(unit.Id)||!unit.Alive&&!unit.Pilot)continue;
            var at=f.UnitIcon(unit.Id,unit.Eye);
            if(unit.Pilot)
            {
                var h=g.Economy.Home;
                if(h.PilotId!=unit.Id)h=Array.Find(g.OtherVehicles,b=>b.East==g.Economy.Home.East&&b.PilotId==unit.Id);
                if(h.Unit==0)continue;
                at=f.View.Vehicle(h,g.Sectors);
            }
            if(f.Targeting.Action is 'E' or 'B'&&f.View.Inside(g.Front.Pointer))
            {
                var start=f.Targeting.Queue&&unit.Route.Length>0?f.View.Plot(unit.Route[^1].Point):at;
                Dash(shapes,start,g.Front.Pointer,TargetTint(f.Targeting));
            }
            if(unit.Route.Length==0)
            {
                var target=f.View.Plot(unit.Target);
                Dash(shapes,at,target,cold);Bracket(shapes,target,9,cold);
            }
            foreach(var step in unit.Route)
            {
                var target=f.View.Plot(step.Point);
                int tone=step.Hold?blue:gold;
                Dash(shapes,at,target,tone);Bracket(shapes,target,10,tone);at=target;
            }
        }
    }

    private static string ExpandedHint(CombatSnapshot g)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var f=g.Field;
        if(f.Targeting.Active)return !string.IsNullOrEmpty(f.Targeting.Issue)?f.Targeting.Issue:
            L("ЛКМ   Подтвердить      ПКМ / Esc   Отмена","LMB   Confirm      RMB / Esc   Cancel");
        if(f.Direct||!g.Dead)
            return L("ЛКМ   Выделить     ПКМ   Приказ     B   Оборона     Shift   В очередь","LMB   Select     RMB   Order     B   Defend     Shift   Queue");
        var v=g.Front;
        if(g.BoardingUnit>0)return L("Забронировано   ","Reserved   ")+Combat.ChassisName(g.BoardingUnit,g.Economy.Home.East,g.Language);
        string extra=v.Issue.Length>0?v.Issue:v.Selected==5&&!g.Economy.Home.East?
            L("ЛКМ   Метка     ПКМ   Снять","LMB   Pin     RMB   Unpin"):L("Enter   Высадиться","Enter   Deploy");
        return L("Высадка   ","Deployment   ")+ExitLabel(g,v.Selected)+"    /    "+extra;
    }
}
