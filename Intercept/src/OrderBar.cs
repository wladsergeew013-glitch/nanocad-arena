namespace CadDustLab;

internal static partial class CommandScreen
{
    private static void DrawOrderBar(CombatSnapshot g,List<ScreenPolygon> list,List<ScreenLabel> labels,int selected)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var f=g.Field;var t=f.Targeting;
        int hover=OrderButton(g.Front.Pointer);
        for(int i=0;i<OrderKeys.Length;i++)
        {
            int key=OrderKeys[i];
            var (x,y,w,h)=OrderRect(i);
            bool on=t.Action==key||key=='+'&&t.Queue;
            bool stop=key=='X'&&t.Active;
            string name=key switch
            {
                'E'=>L("Атака","Attack"),'B'=>L("Оборона","Defend"),
                'X'=>stop?L("Отмена","Cancel"):L("Снять","Clear"),
                'G'=>L("Шаблон","Kit"),'V'=>L("Пилот","Pilot"),'P'=>L("Сигнал","Ping"),
                _=>L("В очередь","Queue")
            };
            var glyph=key switch
            {
                'E'=>DeskGlyph.Attack,'B'=>DeskGlyph.Defend,'X'=>DeskGlyph.Cancel,
                'G'=>DeskGlyph.Kit,'V'=>DeskGlyph.Pilot,'P'=>DeskGlyph.Ping,_=>DeskGlyph.Queue
            };
            bool unavailable=key switch
            {
                'G'=>selected==0,'V'=>selected!=1||t.PilotIssue?.Length>0,'+'=>!on&&(t.Full||t.Ready==0),
                'B' or 'E'=>t.Ready==0||t.Queue&&t.Full,_=>false
            };
            int tint=unavailable?soft:key switch{'E'=>gold,'B'=>blue,'X'=>stop?hot:soft,_=>cold};
            int face=on?tint:hover==key?0x30506A:unavailable?0x112230:raised;
            PortHud.Box(list,x,y,w,h,face);
            if(!on&&hover==key)PortHud.Box(list,x,y,w,3,tint);
            Glyph(list,glyph,x+(i<3?26:21),y+h/2,on?bg:tint,i<3?13:10);
            labels.Add(new(new V(x+(i<3?50:40),y+(i<3?22:18),90),name,i<3?19:16,
                on?bg:unavailable?soft:ink));
            if(key!='+')
            {
                PortHud.Box(list,x+w-35,y+h/2-13,25,26,on?bg:card);
                labels.Add(new(new V(x+w-28,y+h/2-7,90),((char)key).ToString(),16,tint));
            }
        }
    }

    private static string OrderHelp(CombatSnapshot g)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var f=g.Field;var t=f.Targeting;var p=g.Front.Pointer;
        int action=OrderButton(p),group=GroupAt(p),row=RowAt(p),step=TaskAt(p);
        if(action is 'E' or 'B' or '+')
        {
            if(action==t.Action||action=='+'&&t.Queue)return L("Нажмите ещё раз, чтобы отменить выбор. Маршрут сохранится.","Click again to cancel. The existing route stays intact.");
            if(t.Ready==0)return L("Нет доступных бойцов. Выберите другой отряд.","No available units. Select another squad.");
            if(t.Full&&(t.Queue||action=='+'))return L("В очереди уже 5 задач. Удалите одну правой кнопкой мыши.","Queue full. Right-click a task to remove it.");
        }
        if(action is 'V' or 'G'&&f.Members==0)return L("Сначала выберите бойца в списке или на карте.","Select a unit on the map or in the roster first.");
        if(action=='V'&&f.Squad.Count(s=>f.Chosen(s.Id))!=1)return L("Для управления пилотом выберите одного бойца.","Select exactly one unit for pilot controls.");
        if(action=='V'&&t.PilotIssue is {Length:>0} pilot)return "V    "+pilot;
        if(action!=0)return action switch
        {
            'E'=>L("E    Выберите цель атаки на карте. ПКМ на карте сразу отдаёт приказ.","E    Pick an attack target. Right-click the map for a quick order."),
            'B'=>L("B    Укажите позицию для обороны. Бойцы займут её и прикроют подходы.","B    Mark a defensive position. Units will cover its approaches."),
            'X'=>t.Active?L("X  /  Esc    Отменить выбор цели. Текущие приказы останутся.","X  /  Esc    Cancel targeting and keep current orders."):
                f.Members==0?L("X    Снять общую метку. Личные маршруты останутся.","X    Clear the rally point and keep individual orders."):
                L("X    Снять все приказы у выбранных бойцов.","X    Clear all orders for the selected units."),
            'P'=>L("P    Отметить место на 7 с. Сигнал не меняет приказы.","P    Ping a location for 7 s without changing orders."),
            'G'=>L("G    Сменить шаблон снаряжения при следующей высадке.","G    Cycle the selected loadout for the next deployment."),
            'V'=>L("V    Назначить пилота или вернуть бойца в пехоту.","V    Assign a pilot or return the unit to infantry."),
            _=>L("Shift    Добавить следующий приказ в конец маршрута. До 5 задач.","Shift    Append the next order instead of replacing the route. Up to 5 tasks.")
        };
        if(group>=0)return StoreAt(p,group)?L("Записать выбранных бойцов в группу ","Save selected units to group ")+(group+1):
            L("Shift + ","Shift + ")+(group+1)+L("    Выбрать группу. ПКМ очищает группу.","    Select group. Right-click to clear it.");
        if(step>=0&&f.Squad.FirstOrDefault(b=>f.Chosen(b.Id)).Route is {} path&&step<path.Length)
            return L("Перетащите задачу в очереди или на карту. ПКМ удаляет задачу.","Drag to reorder or retarget on the map. Right-click to remove.");
        if(row==0)return L("0    Свободные бойцы выполнят общий приказ. Личные приказы сохранятся.","0    Give unassigned units a rally order. Personal routes stay intact.");
        if(row>0&&row+f.Page*9<=f.Squad.Length)return row+L("    Выбрать бойца. Ctrl добавит или уберёт его из группы.","    Select unit. Ctrl adds or removes it from the selection.");
        return "";
    }

    private static int TargetTint(OrderPick t)=>t.Issue?.Length>0?hot:t.Action=='B'?blue:t.Action=='E'?gold:cold;

    private static string AimPlace(CombatSnapshot g)
    {
        V mark=g.Field.Cursor;
        foreach(var site in g.Sectors)if(site.Contains(mark))return g.Language.Pick("Точка ","Point ")+site.Name;
        for(int i=0;i<g.Grid.Length;i++)if((mark-g.Grid[i].Point).Length<106)return "E"+(i+1);
        for(int i=0;i<g.Yards.Length;i++)if(((mark-g.Yards[i].Point) with{Z=0}).Length<Combat.YardRadius)return "M"+(i+1);
        return g.Language.Pick("Метка","Mark");
    }

    private static void TargetStrip(CombatSnapshot g,List<ScreenPolygon> list,List<ScreenLabel> labels)
    {
        var t=g.Field.Targeting;
        string L(string a,string b)=>g.Language.Pick(a,b);
        int color=TargetTint(t);
        bool over=g.Field.View.Inside(g.Front.Pointer);
        string title=t.Action switch
        {
            'E'=>L("АТАКА","ATTACK"),'B'=>L("ОБОРОНА","DEFEND"),'P'=>L("СИГНАЛ","PING"),
            '0'=>g.Economy.Home.East?L("МИНИ-ЗАВОД","ASSEMBLY PLANT"):L("КАПСУЛА","POD"),
            _=>L("В ОЧЕРЕДЬ","QUEUE")
        };
        var icon=t.Action switch
        {
            'E'=>DeskGlyph.Attack,'B'=>DeskGlyph.Defend,'P'=>DeskGlyph.Ping,
            '0'=>g.Economy.Home.East?DeskGlyph.Plant:DeskGlyph.Pod,_=>DeskGlyph.Queue
        };
        if(t.Action is 'E' or 'B')title+="   /   "+(g.Field.Members==0?L("Свободны ","Free "):L("В строю ","Active "))+t.Ready+(t.Queue?L("   + очередь","   + queue"):"");
        string right=over&&t.Action!=0?AimPlace(g):t.Action==0?L("Выберите приказ","Choose an order"):L("Укажите место","Pick a target");
        string help=t.Issue?.Length>0?t.Issue:t.Action==0?L("Атака, оборона или ПКМ на карте    /    Esc   Отмена","Attack, defend or right-click map    /    Esc   Cancel"):
            L("ЛКМ    Подтвердить       ПКМ / Esc    Отмена","LMB    Confirm       RMB / Esc    Cancel");
        PortHud.Box(list,-746,-334,742,79,0x0B1C2A);
        PortHud.Box(list,-746,-334,4,79,color);
        Glyph(list,icon,-718,-277,color);
        labels.Add(new(new V(-691,-284,90),title,18,color));
        labels.Add(new(new V(-223,-284,90),right,18,ink));
        labels.Add(new(new V(-727,-320,90),help,Math.Min(17,1070d/Math.Max(1,help.Length)),t.Issue?.Length>0?hot:soft));
    }

    private static void TargetCross(CombatSnapshot g,List<ScreenPolygon> shapes)
    {
        var p=g.Front.Pointer;int tint=TargetTint(g.Field.Targeting);
        int start=shapes.Count;
        Bracket(shapes,p,20,bg);
        Bracket(shapes,p,18,tint);
        PortHud.Box(shapes,p.X-5,p.Y-5,10,10,bg);
        PortHud.Box(shapes,p.X-3,p.Y-3,6,6,tint);
        MapCrop.Apply(shapes,start,new(),0,g.Field.View);
    }
}
