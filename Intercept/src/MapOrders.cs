namespace CadDustLab;

internal static partial class CommandScreen
{
    // A solid line with moving chevrons is the actual pilot route. Dashes
    // connect queued objectives, which may change before the pilot gets there.
    private static void DrawCourse(CombatSnapshot g,List<ScreenPolygon> shapes)
    {
        var h=g.Economy.Home;
        if(h.PilotId<=0||g.Field.Build!=0||g.Drive.CourseLine is not {Length:>0} course||
            g.Field.Direct&&!g.Field.Chosen(h.PilotId))return;
        int tone=g.Drive.Progress switch{TravelState.Wait or TravelState.Detour=>gold,TravelState.Returning=>blue,_=>Banner.Color(h.East)};
        var a=VehiclePoint(h,g.Sectors);
        double tick=(g.Time*29)%44;
        foreach(var point in course)
        {
            var b=MapPoint(point);
            V d=b-a,u=d.Unit,v=new(-u.Y,u.X,0);
            if(d.Length>.2)
            {
                V n=v*3;
                shapes.Add(new(new[]{a-n,a+n,b+n,b-n},bg));
                n=v*1.35;
                shapes.Add(new(new[]{a-n,a+n,b+n,b-n},tone));
                PortHud.Box(shapes,b.X-2.2,b.Y-2.2,4.4,4.4,tone);
                for(;tick<d.Length;tick+=44)
                {
                    if(tick<5||tick>d.Length-5)continue;
                    V mid=a+u*tick;
                    shapes.Add(new(new[]{mid+u*5,mid-u*4-v*5,mid-u,mid-u*4+v*5},tone));
                }
                tick-=d.Length;
            }
            a=b;
        }
        Bracket(shapes,a,12,tone);
    }

    private static void DrawSquad(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var field=g.Field;var h=g.Economy.Home;
        var chosen=field.Squad.Where(s=>field.Chosen(s.Id)).ToArray();
        var lead=chosen.FirstOrDefault();
        var pointer=g.Front.Pointer;
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=17,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        string Place(V p)
        {
            foreach(var s in g.Sectors)if((p-s.Center).Length<220)return s.Name;
            for(int i=0;i<g.Grid.Length;i++)if((p-g.Grid[i].Point).Length<170)return "E"+(i+1);
            if((p-Strongholds.Position(true)).Length<450)return L("Ядро","Core");
            if((p-Strongholds.Position(false)).Length<450)return L("Штаб","HQ");
            return L("Метка","Mark");
        }
        string Goal(OrderStop t)=>t.Window>=0?L("Окно","Bay"):t.Node>=0?"E"+(t.Node+1):Place(t.Point);
        string Mode(bool hold)=>hold?L("Оборона","Defend"):L("Атака","Attack");
        string head=chosen.Length switch
        {
            0=>L("СВОБОДНЫЕ    /    Личные приказы сохранятся","FREE UNITS    /    Keeping personal orders"),
            1=>lead.Gear+"    /    LV "+lead.Rank+"    /    "+lead.Budget+" XP",
            _=>L("ВЫДЕЛЕНО   ","SELECTED   ")+chosen.Length+L("     /     Ctrl + ЛКМ   Изменить группу","     /     Ctrl + LMB   Toggle unit")
        };
        if(chosen.Length==1&&lead.Pilot)
        {
            head=Combat.ChassisName(h.Unit,h.East,g.Language)+"   /   "+h.Hull+" HP   /   "+g.Drive.Status(g.Language);
            if(g.Drive.CourseLine is {Length:>0} course)
            {
                double remaining=0;V at=h.Position;
                foreach(var waypoint in course)
                {
                    remaining+=((waypoint-at) with{Z=0}).Length;
                    at=waypoint;
                }
                head+="   /   "+Math.Ceiling(remaining/36)+L(" м"," m");
            }
        }
        T(-742,215,head,16,chosen.Length==1&&lead.Pilot?Banner.Color(h.East):cold);
        T(95,245,L("БОЕЦ","UNIT"),17,soft);
        T(350,245,L("ДЕЙСТВИЕ","TASK"),17,soft);T(570,245,L("ЦЕЛЬ","GOAL"),17,soft);
        T(682,245,L("ЕЩЁ","NEXT"),17,soft);
        void Row(int index,int id,string name,string command,string goal,bool personal,int more,int hp)
        {
            int y=179-index*40;
            bool pick=field.Chosen(id);
            bool hover=pointer.X>=82&&pointer.X<=749&&pointer.Y>=y&&pointer.Y<y+36;
            Box(82,y,667,35,pick?0x215263:hover?0x274358:raised);
            if(pick)Box(82,y,5,35,cold);
            T(99,y+10,index.ToString(),17,pick?cold:soft);
            T(143,y+10,name,17,hp==0?soft:ink);
            if(id!=0)
            {
                Box(293,y+16,31,5,bg);
                if(hp>0)Box(293,y+16,Math.Min(100,hp)*.31,5,hp<30?hot:cold);
            }
            T(350,y+10,command,17,personal?gold:soft);T(570,y+10,goal,17,cold);
            if(more>0){Box(681,y+4,44,27,0x102234);T(691,y+10,"+"+more,16,gold);}
        }
        Row(0,0,L("Свободные","Unassigned"),field.Rally==null?L("По ролям","By role"):Mode(field.Hold),field.Rally is {} r?Place(r):"—",false,0,100);
        int n=0;
        foreach(var unit in field.Squad)
        {
            string name=unit.Job switch{1=>L("Страж","Guard"),2=>L("Разведчик","Scout"),3=>L("Механик","Mechanic"),_=>L("Штурмовик","Raider")};
            if(unit.Template!=0)name=unit.Template switch{1=>L("Снайпер","Sniper"),2=>L("Поддержка","Support"),_=>L("Штурм","Assault")};
            var route=unit.Route;
            string action=g.Drive.Boarding==unit.Id?L("К машине","Boarding"):unit.Pilot?L("Пилот • ","Pilot • ")+g.Drive.Status(g.Language):
                !unit.Alive?L("Ожидание","Waiting"):unit.OnWatch?L("Дозор","Watch"):
                route.Length>0&&route[0].Node>=0?L("Энергоузел","Power node"):Mode(unit.Hold);
            string where=unit.OnWatch?L("Окно","Bay"):route.Length>0?Goal(route[0]):Place(unit.Target);
            Row(++n,unit.Id,name,action+(unit.Manual?"  *":""),where,unit.Manual,route.Length-1,unit.Health);
            if(!unit.Alive&&!unit.Pilot)continue;
            V badge=unit.Pilot?VehiclePoint(h,g.Sectors):MapPoint(unit.Eye);
            if(field.Chosen(unit.Id))
            {
                var point=MapPoint(route.Length>0?route[0].Point:unit.Target);
                if(!unit.Pilot)Dash(shapes,badge,point,cold);
                if(lead.Id!=unit.Id||route.Length==0)Bracket(shapes,point,8,cold);
            }
            T(badge.X+(unit.Pilot?14:7),badge.Y+(unit.Pilot?12:7),n.ToString(),14);
        }
        if(chosen.Length>0&&lead.Route.Length>0)
        {
            int nLead=Array.FindIndex(field.Squad,u=>u.Id==lead.Id)+1;
            T(-738,-277,L("ПУТЬ  ","PATH  ")+nLead,17,soft);
            V previous=default;
            for(int i=0;i<lead.Route.Length;i++)
            {
                var step=lead.Route[i];var target=MapPoint(step.Point);
                int tone=step.Hold?blue:gold;
                if(i!=0)Dash(shapes,previous,target,tone);
                previous=target;
                double x=-630+i*122;
                Box(x,-290,114,37,raised); Box(x,-290,4,37,tone);
                T(x+11,-278,(i+1).ToString(),16,tone);T(x+36,-278,Goal(step),16);
                Bracket(shapes,target,13,tone);
                double l=Math.Clamp(target.X+11,-730,-25),b=Math.Clamp(target.Y+11,-243,181);
                Box(l,b,19,19,tone);T(l+5,b+4,(i+1).ToString(),13,bg);
            }
        }
        else T(-742,-277,L("Укажите флаг, окно или узел E. ПКМ отдаёт приказ.","Choose a flag, bay or E node. RMB assigns the task."),17,gold);
        T(-742,-308,L("ЛКМ   Рамка     Ctrl   Группа     ПКМ   Приказ     Shift   В очередь","LMB   Box     Ctrl   Group     RMB   Order     Shift   Queue"),17,cold);
        T(-742,-334,L("До 5 задач     /     Оборона в очереди длится 4 с","Up to 5 tasks     /     Queued defense lasts 4 s"),16,soft);
        for(int i=0;i<3;i++)
        {
            int x=82+i*224;
            bool hover=pointer.X>=x&&pointer.X<=x+217&&pointer.Y>=-270&&pointer.Y<=-210;
            Box(x,-270,217,60,hover?0x315977:raised);
            Box(x,-270,4,60,i==0?gold:i==1?blue:soft);
        }
        T(100,-249,L("E   Атака","E   Attack"),19);T(325,-249,L("B   Оборона","B   Defend"),19);
        T(550,-249,L("X   Отмена","X   Clear"),19);
        T(90,-309,L("G   Шаблон     V   Пилот     P   Сигнал     R   Назад","G   Kit     V   Pilot     P   Ping     R   Back"),17,gold);
    }
    private static void Dash(List<ScreenPolygon> p,V a,V b,int color)
    {
        var d=b-a;int n=(int)(d.Length/13);
        if(n<2)return;
        var step=d*(1d/n);var w=new V(step.Y,-step.X,0).Unit*1.1;
        for(int i=1;i<n;i++)
        {
            var s=a+step*i;var t=s+step*.48;
            p.Add(new(new[]{s-w,s+w,t+w,t-w},color));
        }
    }
    private static void Bracket(List<ScreenPolygon> p,V center,int r,int color)
    {
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
        {
            var v=center+new V(r*x,r*y,0);
            PortHud.Box(p,v.X-(x==1?6:0),v.Y,6,2,color);
            PortHud.Box(p,v.X,v.Y-(y==1?6:0),2,7,color);
        }
    }
    private static void SelectionBox(List<ScreenPolygon> p,V a,V b)
    {
        b=new(Math.Clamp(b.X,-733,-7),Math.Clamp(b.Y,-247,211),0);
        double x=Math.Min(a.X,b.X),y=Math.Min(a.Y,b.Y),w=Math.Abs(a.X-b.X),h=Math.Abs(a.Y-b.Y);
        if(w+h<7)return;
        PortHud.Box(p,x,y,w,2,cold);PortHud.Box(p,x,y+h,w,2,cold);
        PortHud.Box(p,x,y,2,h,cold);PortHud.Box(p,x+w,y,2,h+2,cold);
    }
}
