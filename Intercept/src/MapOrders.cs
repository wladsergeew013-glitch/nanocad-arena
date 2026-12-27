namespace CadDustLab;

internal static partial class CommandScreen
{
    // A solid line with moving chevrons is the actual pilot route. Dashes
    // connect queued objectives, which may change before the pilot gets there.
    private static void DrawCourse(CombatSnapshot g,List<ScreenPolygon> shapes)
    {
        if(g.Field.Build!=0)return;
        DrawVehicleCourse(g,shapes,g.Economy.Home,g.Drive.Progress,g.Drive.CourseLine);
        if(!g.Field.Direct)return;
        foreach(var v in g.OtherVehicles)
            if(v.East==g.Economy.Home.East)DrawVehicleCourse(g,shapes,v,v.Progress,v.CourseLine);
    }
    private static void DrawVehicleCourse(CombatSnapshot g,List<ScreenPolygon> shapes,BaseView h,TravelState state,V[]? course)
    {
        if(h.PilotId<=0&&!h.Autonomous||course is not {Length:>0}||g.Field.Direct&&!g.Field.Chosen(h.PilotId))return;
        int tone=state switch{TravelState.Wait or TravelState.Detour or TravelState.FallBack=>gold,
            TravelState.Returning or TravelState.Repair=>blue,_=>Banner.Color(h.East)};
        var a=g.Field.View.Vehicle(h,g.Sectors);
        double tick=(g.Time*29)%44;
        foreach(var point in course)
        {
            var b=g.Field.View.Plot(point);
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
        var field=g.Field;
        var marks=new List<ScreenPolygon>();var names=new List<ScreenLabel>();
        BaseView ByPilot(int id)
        {
            var primary=g.Economy.Home;
            if(primary.PilotId==id||primary.BoardingId==id)
                return primary with{Progress=g.Drive.Progress,CourseLine=g.Drive.CourseLine};
            foreach(var v in g.OtherVehicles)
                if(v.East==primary.East&&(v.PilotId==id||v.BoardingId==id))return v;
            return default;
        }
        var chosen=field.Squad.Where(s=>field.Chosen(s.Id)).ToArray();
        var lead=chosen.FirstOrDefault();var h=ByPilot(lead.Id);
        var pointer=g.Front.Pointer;
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=17,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        string Place(V p)
        {
            foreach(var s in g.Sectors)if((p-s.Center).Length<220)return s.Name;
            for(int i=0;i<g.Grid.Length;i++)if((p-g.Grid[i].Point).Length<170)return "E"+(i+1);
            foreach(bool east in new[]{true,false})
            {
                if((p-Strongholds.Core(east)).Length<200)return L("Ядро","Core");
                if((p-Strongholds.Position(east)).Length<230)return L("Штаб","HQ");
            }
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
            head=Combat.ChassisName(h.Unit,h.East,g.Language)+"   /   "+h.Hull+" HP   /   "+DriverView.Status(h.Progress,g.Language);
            if(h.CourseLine is {Length:>0} course)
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
        T(95,245,"№",16,soft);T(132,245,L("БОЕЦ","UNIT"),16,soft);T(240,245,"ID",16,soft);
        int pages=Math.Max(1,(field.Squad.Length+8)/9);
        int page=Math.Min(field.Page,pages-1);
        T(350,245,L("ДЕЙСТВИЕ","TASK"),17,soft);
        if(pages>1)
        {
            Box(466,230,93,44,raised);Box(655,230,93,44,raised);
            T(483,246,"Z  <",17,cold);T(675,246,">  Q",17,cold);
            T(578,246,$"{page+1} / {pages}",17,ink);
        }
        else T(570,245,L("ЦЕЛЬ","GOAL"),17,soft);
        if(pages==1)T(682,245,L("ЕЩЁ","NEXT"),17,soft);
        void Row(int index,int id,string name,string command,string goal,bool personal,int more,int hp)
        {
            int y=RowTop(index)-30;
            bool pick=field.Chosen(id);
            bool hover=RowAt(pointer)==index;
            Box(82,y,667,30,pick?0x215263:hover?0x274358:raised);
            if(pick)Box(82,y,5,30,cold);
            T(99,y+10,index.ToString(),17,pick?cold:soft);
            if(id!=0&&Array.Find(g.Scores,r=>r.Id==id) is {} person)
            {
                MapIcons.Badge(shapes,new V(129,y+15,0),10,person.Class);
                if(person.Assignment.Task!=SectorTask.None)
                {
                    command=person.Assignment.Action(g.Language);
                    goal=person.Assignment.Label;
                }
                if(person.Responding){name=MapIcons.Title(person.Class,g.Language);goal="";command=person.Job;}
                if(person.Status is DutyStatus.Wounded or DutyStatus.Returning or DutyStatus.Landing)
                {
                    goal="";command=SquadBoard.State(g,person,true,out _);
                }
            }
            T(id==0?132:146,y+9,name,Math.Min(16,148d/Math.Max(1,name.Length)),hp==0?soft:ink);
            if(id!=0)
            {
                T(240,y+9,"#"+id,15,soft);
                for(int slot=0;slot<3;slot++)
                    if(field.GroupMask(slot).Contains(id))Box(83+slot*5,y+3,4,23,slot==0?blue:slot==1?gold:hot);
                Box(293,y+14,31,5,bg);
                if(hp>0)Box(293,y+14,Math.Min(100,hp)*.31,5,hp<30?hot:cold);
            }
            T(350,y+9,command,16,personal?gold:soft);T(570,y+9,goal,16,cold);
            if(more>0){Box(681,y+2,44,26,0x102234);T(691,y+10,"+"+more,16,gold);}
        }
        Row(0,0,L("Свободные","Unassigned"),field.Rally==null?L("По ролям","By role"):Mode(field.Hold),field.Rally is {} r?Place(r):"—",false,0,100);
        int n=0;
        foreach(var unit in field.Squad)
        {
            string name=unit.TaskName;
            if(unit.ProjectPercent<0&&unit.Template!=0)name="→ "+(unit.Template switch{1=>L("Снайпер","Sniper"),2=>L("Тяжёлый","Heavy"),_=>L("Стрелок","Rifle")});
            var route=unit.Route;
            var ride=ByPilot(unit.Id);
            if(unit.Pilot)name=Combat.ChassisName(ride.Unit,ride.East,g.Language);
            string action=ride.BoardingId==unit.Id?L("К машине","Boarding"):unit.Pilot?DriverView.Status(ride.Progress,g.Language):
                !unit.Alive?L("Ожидание","Waiting"):unit.OnWatch?L("Дозор","Watch"):
                route.Length>0&&route[0].Node>=0?L("Энергоузел","Power node"):Mode(unit.Hold);
            if(unit.ProjectPercent>=0)action=unit.ProjectPercent==0?L("В пути","En route"):L("Монтаж ","Build ")+unit.ProjectPercent+"%";
            string where=unit.OnWatch?L("Окно","Bay"):route.Length>0?Goal(route[0]):Place(unit.Target);
            if(unit.ProjectPercent>=0)
            {
                foreach(var job in g.Projects)
                    if(job.Worker==unit.Id&&job.East==g.Economy.Home.East)
                    {
                        action=job.State(g.Language);
                        where=job.Kind==Purchase.Grid?"E"+(job.Slot+1):job.Kind==Purchase.Tower?L("База","HQ"):
                            job.Kind==Purchase.Reclaim?job.Slot<0?"M"+(-job.Slot):job.Slot>=Sector.Facilities?
                                L("Остов","Wreck"):((char)('A'+Combat.FacilityId(job.Slot))).ToString():
                            job.Kind==Purchase.Transit?Place(job.Target):((char)('A'+job.Slot)).ToString();
                        break;
                    }
            }
            int rowIndex=++n-page*9;
            if(rowIndex is >=1 and <=9)Row(rowIndex,unit.Id,name,action+(unit.Manual?"  *":""),where,unit.Manual,route.Length-1,unit.Health);
            if(!unit.Alive&&!unit.Pilot)continue;
            V badge=unit.Pilot?field.View.Vehicle(ride,g.Sectors):field.UnitIcon(unit.Id,unit.Eye);
            if(field.Chosen(unit.Id))
            {
                var point=field.View.Plot(route.Length>0?route[0].Point:unit.Target);
                if(!unit.Pilot)Dash(marks,badge,point,cold);
                if(lead.Id!=unit.Id||route.Length==0)Bracket(marks,point,8,cold);
            }
            if(rowIndex is >=1 and <=9)names.Add(new(new V(badge.X+(unit.Pilot?14:7),badge.Y+(unit.Pilot?12:7),90),rowIndex.ToString(),14,ink));
        }
        if(chosen.Length>0&&lead.Route.Length>0)
        {
            int nLead=pages>1?lead.Id:Array.FindIndex(field.Squad,u=>u.Id==lead.Id)+1;
            T(-738,-277,L("ПУТЬ  ","PATH  ")+nLead,17,soft);
            V previous=default;
            for(int i=0;i<lead.Route.Length;i++)
            {
                var step=lead.Route[i];var target=field.View.Plot(step.Point);
                bool moving=i+1==field.Moving,over=TaskAt(pointer)==i;
                int tone=moving?cold:step.Hold?blue:gold;
                if(i!=0)Dash(marks,previous,target,tone);
                previous=target;
                double x=-630+i*122;
                Box(x,-290,114,37,moving?0x215263:over?0x315977:raised);
                if(over)Box(x,-290,114,3,cold); Box(x,-290,4,37,tone);
                T(x+11,-278,(i+1).ToString(),16,tone);T(x+36,-278,Goal(step),16);
                Bracket(marks,target,13,tone);
                if(!OnMap(target))continue;
                double l=Math.Clamp(target.X+11,-730,-25),b=Math.Clamp(target.Y+11,-243,181);
                PortHud.Box(marks,l,b,19,19,tone);names.Add(new(new V(l+5,b+4,90),(i+1).ToString(),13,bg));
            }
        }
        else T(-742,-277,L("Укажите флаг, окно или узел E. ПКМ отдаёт приказ.","Choose a flag, bay or E node. RMB assigns the task."),17,gold);
        if(field.Moving>0)
        {
            if(OnMap(pointer))Bracket(marks,pointer,18,cold);
            T(-742,-308,L("Перетащите на другую задачу или укажите новую цель на карте",
                "Drop on another task to reorder or on the map to retarget"),16,cold);
            T(-742,-334,L("ПКМ   Отменить перенос","RMB   Cancel drag"),16,soft);
        }
        else
        {
            T(-742,-308,L("ЛКМ  Рамка    Ctrl  Добавить    ПКМ  Приказ    Shift  В очередь",
                "LMB  Box    Ctrl  Add    RMB  Order    Shift  Queue"),16,cold);
            T(-742,-334,lead.Route is {Length:>0}?
                L("Задачу можно перетащить в очереди или на карту. ПКМ удаляет её.",
                  "Drag a task to reorder or retarget on the map. RMB removes it."):
                L("До 5 задач    /    Оборона в очереди длится 4 с","Up to 5 tasks    /    Queued defense lasts 4 s"),16,soft);
        }
        for(int i=0;i<3;i++)
        {
            int x=82+i*224,tone=i==0?blue:i==1?gold:hot;
            var mask=field.GroupMask(i);
            bool over=GroupAt(pointer)==i,active=field.Members==mask&&mask!=0;
            int count=field.Squad.Count(s=>mask.Contains(s.Id));
            Box(x,-195,217,51,over?0x315977:active?0x215263:raised);
            Box(x,-195,4,51,tone);
            if(active)Box(x,-195,217,2,tone);
            Box(x+171,-195,46,51,over&&StoreAt(pointer,i)?tone:0x102234);
            int plus=over&&StoreAt(pointer,i)?bg:tone;
            Box(x+185,-171,18,3,plus);Box(x+192.5,-178,3,17,plus);
            T(x+14,-176,L("Группа ","Group ")+(i+1),17,mask==0?soft:ink);
            if(mask!=0)
            {
                MapIcons.Infantry(shapes,new V(x+123,-169,0),7,tone);
                T(x+140,-176,count.ToString(),17,tone);
            }
        }
        MapCrop.Apply(marks,0,names,0);
        shapes.AddRange(marks);labels.AddRange(names);
        int groupHover=GroupAt(pointer);
        T(90,-334,groupHover>=0?
            L("ЛКМ  Выбрать     +  Записать состав     ПКМ  Очистить",
              "LMB  Select     +  Save selection     RMB  Clear"):
            L("+  Сохранить    Shift + 1–3  Выбрать группу",
              "+  Save     Shift + 1–3  Recall group"),16,soft);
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
    internal static void Dash(List<ScreenPolygon> p,V a,V b,int color)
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
    internal static void Bracket(List<ScreenPolygon> p,V center,int r,int color)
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
