namespace CadDustLab;
internal static class CommandScreen
{
    private const double Scale=.14;
    private const int bg=0x091521,card=0x132637,raised=0x1C3347,hot=0xFF8859,cold=0x5FF3D4,gold=0xFFDA76,ink=0xEFF7FF,soft=0xA7BECF,blue=0x58B7FF;
    internal static V MapPoint(V v)=>new(-370+(v.X-864)*Scale,-18+(v.Y-672)*Scale,0);
    internal static V VehiclePoint(BaseView b,Sector[] flags)=>MapPoint(b.Position)+MapIcons.Offset(b,flags);
    internal static V WorldPoint(V p)=>new(Math.Clamp(864+(p.X+370)/Scale,-1690,3418),Math.Clamp(672+(p.Y+18)/Scale,-922,2266),64.03);
    internal static bool OnMap(V p)=>Math.Abs(p.X+370)<=363&&Math.Abs(p.Y+18)<=229;
    private static V Node(int i)=>new(-720+501*(i%3),99-183*(i/3),0);
    internal static int NodeAt(V p)
    {
        for(int i=0;i<9;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<=444&&d.Y>=0&&d.Y<=142)return i;
        }
        return -1;
    }
    internal static Frame Render(PlanDrawing plan,CombatSnapshot g)
    {
        if(g.Field.Garage)return Hangar.Draw(g);
        var shapes=new List<ScreenPolygon>();var labels=new List<ScreenLabel>();var lines=new List<ScreenStroke>();
        var field=g.Field;var h=g.Economy.Home;var front=g.Front;
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=19,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        Box(-800,-450,1600,900,bg);
        Box(-771,312,1542,111,card);Box(-771,312,6,111,h.East?cold:hot);
        T(-738,365,field.Build>0?L("ПОСТРОЙКИ","BUILD"):field.Direct?L("ОТРЯД","SQUAD"):g.Dead?L("ВЫСАДКА","DEPLOY"):field.Tree?L("ИССЛЕДОВАНИЯ","RESEARCH"):L("КОМАНДОВАНИЕ","COMMAND"),31);
        T(-738,331,(g.Snow?L("КВАРТАЛ    /    ","QUARTER    /    "):L("ПОРТ 17    /    ","PORT 17    /    "))+g.Language.Side(h.East),18,h.East?cold:hot);
        T(-171,377,L("ВЛИЯНИЕ","INFLUENCE"),17,soft);T(-171,331,field.Budget.ToString(),30,gold);
        T(-63,336,"+"+Combat.Revenue(g.Sectors,h.East?-1:1)+L(" / 5 С"," / 5 S"),16,gold);
        T(163,377,L("ЭНЕРГИЯ","ENERGY"),17,soft);T(163,331,$"{h.Power} / 100",29,cold);
        T(433,377,L("ИССЛЕДОВАНИЯ","RESEARCH"),17,soft);T(433,331,h.Science+L(" ОИ"," RP"),29,blue);T(596,336,L("+1 / С","+1 / S"),16,blue);
        if(field.Tree)
        {
            string[] names={L("Пластины","Plating"),L("Бастионы","Bastions"),L("Цитадель","Citadel"),
                L("Логистика","Logistics"),"KITE 24","ORION 6",
                L("Батарея","Battery"),h.East?L("Сота","Hive"):L("Танк","Tank"),h.East?L("Свод","Vault"):L("Летун","Flyer")};
            string[] desc={L("+400 HP базы, башня II","+400 HP, tower II"),L("+400 HP базы, башня III","+400 HP, tower III"),L("+400 HP базы","+400 base HP"),
                L("+4 XP за 5 с, +1 боец","+4 XP / 5s, +1 unit"),L("Слот II, +1 боец","Slot II, +1 unit"),L("Слот III, +1 боец","Slot III, +1 unit"),
                L("+30 энергии сразу","+30 energy now"),L("Техника и генератор II","Vehicle and generator II"),L("Техника и генератор III","Vehicle and generator III")};
            for(int i=0;i<9;i++)
            {
                var p=Node(i);bool owned=Tech.Has(h.Mask,i),open=Tech.Eligible(h.Mask,i);
                int tone=owned?cold:!open?soft:h.Science>=Tech.Price(i)?gold:blue;
                if(i%3!=0){Box(p.X-57,p.Y+69,57,4,open?cold:raised);}
                Box(p.X,p.Y,444,142,NodeAt(front.Pointer)==i?0x28455B:open?raised:card);
                Box(p.X,p.Y,5,142,tone);
                T(p.X+22,p.Y+103,(i+1)+"   /   "+(i<3?L("ЗАЩИТА","DEFENSE"):i<6?L("СНАБЖЕНИЕ","SUPPLY"):L("ТЕХНИКА","VEHICLES")),16,tone);
                T(p.X+286,p.Y+103,owned?L("ГОТОВО","DONE"):open?Tech.Price(i)+L(" ОИ"," RP"):L("НУЖЕН ","NEED ")+i,16,tone);
                T(p.X+22,p.Y+61,names[i],25,open?ink:soft);T(p.X+22,p.Y+22,desc[i],18,soft);
            }
            T(-720,-324,L("1-9  Изучить     /     Каждый ряд открывается слева направо","1-9  Research     /     Unlock each row from left to right"),19);
        }
        else
        {
            Box(-774,-337,808,625,card);
            int start=shapes.Count;
            var tmp=new List<ScreenLabel>();var edges=new List<ScreenStroke>();
            plan.AddTo(shapes,tmp,edges);
            V Transform(V p)=>new(p.X*Scale/plan.Scale-370,(p.Y-65)*Scale/plan.Scale-18,p.Z);
            for(int i=start;i<shapes.Count;i++)shapes[i]=shapes[i] with{Points=shapes[i].Points.Select(Transform).ToArray()};
            foreach(var edge in edges)lines.Add(edge with{Points=edge.Points.Select(Transform).ToArray()});
            Recon.Shade(shapes,g.Sight,MapPoint,77);
            void Mark(V v,int color,int r){var p=MapPoint(v);Box(p.X-r,p.Y-r,2*r,2*r,color);}
            foreach(var b in new[]{h,g.Economy.Rival})
            {
                V v=Strongholds.Position(b.East),p=MapPoint(v);
                Mark(v,Banner.Color(b.East),13);
                if(b.East==h.East&&b.Alert)MapIcons.Signal(shapes,p,14,0xFF694C,g.Time);
                if(b.East==h.East)
                {
                    var port=MapPoint(Strongholds.Bay(b.East));
                    var station=MapPoint(Combat.Depot(b.East));
                    Box(port.X-11,port.Y-10,22,20,gold);T(port.X-5,port.Y-6,"V",15,bg);
                    Box(station.X-10,station.Y-3,20,6,0x76FFBD);Box(station.X-3,station.Y-10,6,20,0x76FFBD);
                }
                T(p.X+(b.East?-21:-23),p.Y+(b.East?53:-62),b.East?L("ЯДРО","CORE"):L("ШТАБ","HQ"),15);
            }
            foreach(var s in g.Sectors)
            {
                V p=MapPoint(s.Center);
                Mark(s.Center,PlanDrawing.SectorColor(s,h.East),15);
                MapIcons.Capture(shapes,p,s,g,15);
                T(p.X-6,p.Y-7,s.Name,18,bg);
                if((g.Shelters&(1<<s.Id))!=0)
                {
                    var pad=MapPoint(Combat.Pad(s.Id));
                    Box(pad.X-9,pad.Y-5,18,10,ink);
                    if((g.Improved&(1<<s.Id))!=0)Box(pad.X-3,pad.Y-3,6,6,gold);
                }
                if((g.Shelters&(1<<(s.Id+4)))!=0)Mark(Combat.Facility(s.Id,1),ink,4);
                if(s.Hull>0&&g.Seen(s.Center))Box(p.X-12,p.Y+19,24,4,gold);
            }
            foreach(var station in g.Grid)
            {
                var p=MapPoint(station.Point);
                bool known=station.Owner==(h.East?-1:1)||g.Seen(station.Point);
                int tone=!known||station.Owner==0?gold:Banner.Owner(station.Owner);
                Mark(station.Point,tone,10);Mark(station.Point,bg,7);
                T(p.X-5,p.Y-6,known&&station.Tier>0?station.Tier.ToString():"E",15,tone);
            }
            foreach(var a in g.Actors)
                if(a.Fall==0&&(a.IsCt==h.East||g.Seen(a.Eye)))
                    MapIcons.Infantry(shapes,MapPoint(a.Eye),6.6,Banner.Color(a.IsCt),field.Direct&&field.Selection==a.Id);
            foreach(var post in g.Calls.Pads??Array.Empty<Emplacement>())
            {
                if(post.East!=h.East&&!g.Seen(post.Eye))continue;
                var p=MapPoint(post.Eye)+new V(12,11,0);
                Box(p.X-8,p.Y-8,16,16,gold);
                T(p.X-4,p.Y-6,"T",14,bg);
            }
            string? vehicleInfo=null;
            void Fleet(BaseView b,bool ours)
            {
                if(b.Unit==0||!ours&&!g.Seen(b.Position))return;
                var p=VehiclePoint(b,g.Sectors);
                var center=MapPoint(b.Position);
                if((center-p).Length>1)Box(Math.Min(p.X,center.X),p.Y-1,Math.Abs(p.X-center.X),2,soft);
                bool hovered=(front.Pointer-p).Length<=18;
                MapIcons.Vehicle(shapes,p,14.4,b.Unit,Banner.Color(b.East),b.PilotId==0,
                    hovered||ours&&(g.Drive.Active||field.Direct&&b.PilotId>0&&field.Selection==b.PilotId));
                if(hovered)
                {
                    string pilot=b.PilotId==0?L("Без пилота","Empty"):b.PilotId<0?L("Вы","You"):L("Пилот #","Pilot #")+b.PilotId;
                    vehicleInfo=Combat.ChassisName(b.Unit,b.East,g.Language)+"   /   "+b.Hull+" HP   /   "+pilot+
                        (b.Unit==3?L("   /   Высота ","   /   Alt ")+Math.Max(0,Math.Round(b.Position.Z-64)):"");
                }
            }
            Fleet(g.Economy.Rival,false);Fleet(h,true);
            if(!g.Dead&&!g.Drive.Active)
            {
                var self=MapPoint(g.PlayerEye);
                var f=new V(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
                var r=new V(f.Y,-f.X,0);
                MapIcons.Infantry(shapes,self,9,ink);
                shapes.Add(new(new[]{self+f*17,self+f*9+r*5,self+f*9-r*5},ink));
            }
            if(field.Ping is {} ping){Mark(ping,gold,14);Mark(ping,hot,8);}
            if(field.Rally is {} mark)Mark(mark,gold,9);
            if(g.Support.Factory is {} plant&&(h.East||g.Seen(plant)))Mark(plant,cold,8);
            if(front.Site is {} site&&(h.East||g.Seen(site)))Mark(site,gold,6);
            foreach(var pod in g.Pods)if(!h.East||g.Seen(pod.Position))Mark(pod.Position,gold,7);
            foreach(var post in g.Posts)if(post.Hull>0&&(!h.East||g.Seen(post.Position)))Mark(post.Position,hot,8);
            // Keep the map marker only while the pointer is over the controls.
            if(!OnMap(front.Pointer))
            {
                var p=MapPoint(field.Cursor);
                Box(p.X-5,p.Y-5,10,10,gold);Box(p.X-3,p.Y-3,6,6,bg);
            }
            Box(-742,248,13,13,hot);T(-720,248,L("Люди","Humans"),16,hot);
            Box(-641,248,13,13,cold);T(-619,248,L("Машины","Machines"),16,cold);
            if(vehicleInfo!=null)T(-503,248,vehicleInfo,16,ink);
            else
            {
                MapIcons.Infantry(shapes,new V(-505,255,0),7,ink);
                T(-488,248,L("Пехота","Infantry"),16,soft);
                MapIcons.Vehicle(shapes,new V(-385,255,0),11,2,ink);
                T(-364,248,L("Техника","Ground"),16,soft);
                MapIcons.Vehicle(shapes,new V(-254,255,0),11,3,ink);
                T(-233,248,L("Авиация","Air"),16,soft);
                Box(-127,253,13,4,gold);
                T(-106,248,L("Без пилота","Empty"),16,soft);
            }
            if(!field.Direct&&field.Build==0&&!g.Seen(field.Cursor)&&OnMap(front.Pointer)&&vehicleInfo==null)
                T(-740,217,L("Туман войны","No vision"),15,soft);
            Box(-746,-290,485,39,g.Automatic?0x224448:raised);
            T(-731,-276,g.Automatic?L("T   АВТО","T   AUTO"):L("T   ВРУЧНУЮ","T   MANUAL"),16,g.Automatic?cold:gold);
            T(-555,-276,g.Expense.Length>0?g.Expense:L("Фонд и исследования","Funds and research"),15,soft);
            if(!field.Direct&&field.Build==0)
            {
                Box(-244,-290,240,39,gold);
                T(-228,-277,L("V    ЗАВОД ТЕХНИКИ","V    VEHICLE FACTORY"),16,bg);
            }
            if(!field.Direct&&!g.Dead&&field.Build==0)T(-742,-336,L("N   Строительство    /    R   Управление отрядом","N   Construction    /    R   Squad orders"),17,gold);
            if(field.Build>0)T(-742,-308,L("ЛКМ / Enter   Построить    M   Назад","LMB / Enter   Build    M   Back"),18,cold);
            else if(field.Direct)T(-742,-308,L("ЛКМ  Боец или приказ    /    R  Назад","LMB  Select or send     /    R  Back"),18,cold);
            else T(-742,-308,g.Dead?L("ЛКМ   Выбрать место   /   R   Приказы","Click to deploy here    /    R   Orders"):L("1  Автономно    2 / ЛКМ  К метке","1  Auto     2 / LMB  Rally here"),20,cold);
            Box(58,-337,716,625,card);
            if(field.Build>0)
            {
                string[] titles={L("Бункер","Bunker"),L("Укрытие","Cover"),L("Генератор","Generator"),h.East?L("Ремонтный узел","Repair relay"):L("Автобашня","Sentry")};
                string[] detail={L("У своего флага. Вход с тыла","Friendly flag. Rear entrance"),
                    L("Низкая стена у своего флага","Low wall near friendly flag"),
                    L("На узле E. Повторно для улучшения","On E. Repeat to upgrade"),
                    h.East?L("Бункер чинит ближайших союзников","Bunker repairs nearby allies"):L("Башня на крыше своего бункера","Upgrade an existing bunker")};
                T(94,247,L("ПРОЕКТ","BLUEPRINT"),20);T(557,247,L("ВЛ    /    Э","INF    /    E"),17,gold);
                for(int n=0;n<4;n++)
                {
                    int y=123-n*100;
                    int c=n+1==field.Build?cold:soft;
                    Box(82,y,667,90,n+1==field.Build?0x284E61:raised);Box(82,y,6,90,c);
                    T(103,y+53,(n+1).ToString(),19,c);T(154,y+53,titles[n],21,ink);
                    T(545,y+53,n==0?"700 / 10":n==1?"250 / 5":n==2?"600 / 0":"550 / 10",18,gold);
                    T(154,y+18,detail[n],17,soft);
                }
                var flag=g.Sectors.OrderBy(s=>(s.Center-field.Cursor).Length).First();
                var node=g.Grid.OrderBy(s=>(s.Point-field.Cursor).Length).First();
                bool ok=field.Build==3?(node.Point-field.Cursor).Length<=235&&g.Seen(node.Point)&&
                    node.Owner!=(h.East?1:-1)&&(node.Tier>0||h.Generator<3)&&h.Research>node.Tier:
                    flag.Owner==(h.East?-1:1)&&!flag.Contested&&(flag.Center-field.Cursor).Length<=235;
                if(field.Build==4)ok=ok&&(g.Shelters&(1<<flag.Id))!=0&&(g.Improved&(1<<flag.Id))==0;
                if(field.Build<=2)ok=ok&&(g.Shelters&(1<<(flag.Id+4*(field.Build-1))))==0;
                var focus=field.Build==3?node.Point:Combat.Facility(flag.Id,field.Build==2?1:0);
                if(ok){var p=MapPoint(focus);Box(p.X-17,p.Y-17,34,3,cold);Box(p.X-17,p.Y+14,34,3,cold);}
                T(94,-243,ok?L("Цель выбрана","Selected"):field.Build==3?L("Выберите видимый узел E","Select a visible node E"):L("Выберите свой безопасный флаг","Select a secure friendly flag"),19,ok?cold:gold);
                T(94,-300,L("Генераторы   ","Generators   ")+h.Generator+" / 3      "+L("На уровень   +2,5 Э/с","Per level   +2.5 E/s"),17,soft);
            }
            else if(field.Direct)
            {
                T(90,245,L("БОЕЦ","UNIT"),18,soft);T(355,245,L("ПРИКАЗ","ORDER"),18,soft);
                T(613,245,L("ЦЕЛЬ","GOAL"),18,soft);
                void Row(int index,int id,string name,string command,string goal,bool personal)
                {
                    int y=179-index*40;
                    bool chosen=field.Selection==id;
                    Box(82,y,667,35,chosen?0x285365:raised);
                    if(chosen)Box(82,y,5,35,cold);
                    T(99,y+10,index.ToString(),17,chosen?cold:soft);
                    T(150,y+10,name,17);T(355,y+10,command,17,personal?gold:soft);T(612,y+10,goal,17,cold);
                }
                string Place(V p)
                {
                    foreach(var s in g.Sectors)if((p-s.Center).Length<220)return s.Name;
                    if((p-Strongholds.Position(true)).Length<450)return L("Ядро","Core");
                    if((p-Strongholds.Position(false)).Length<450)return L("Штаб","HQ");
                    return L("Метка","Mark");
                }
                string Mode(bool hold)=>hold?L("Оборона","Defend"):L("Атака","Attack");
                Row(0,0,L("Весь отряд","Squad"),field.Rally==null?L("По ролям","By role"):Mode(field.Hold),field.Rally is {} r?Place(r):"—",false);
                int number=0;
                foreach(var unit in field.Squad)
                {
                    string name=unit.Job switch{1=>L("Страж","Guard"),2=>L("Разведчик","Scout"),3=>L("Механик","Mechanic"),_=>L("Штурмовик","Raider")};
                    if(unit.Template!=0)name=unit.Template switch{1=>L("Снайпер","Sniper"),2=>L("Поддержка","Support"),_=>L("Штурм","Assault")};
                    string action=g.Drive.Boarding==unit.Id?L("К машине","Boarding"):unit.Pilot?L("Пилот","Pilot"):!unit.Alive?L("Ожидание","Waiting"):Mode(unit.Hold);
                    Row(++number,unit.Id,name,action+(unit.Manual?"  *":""),Place(unit.Target),unit.Manual);
                    if(field.Selection==unit.Id)T(-742,214,unit.Gear+"   /   LV "+unit.Rank+"   /   "+unit.Budget+" XP",17,gold);
                    if(unit.Alive||unit.Pilot)
                    {
                        if(field.Selection==unit.Id&&(unit.Target-unit.Eye).Length>140)
                        {Mark(unit.Target,gold,8);Mark(unit.Target,bg,4);}
                        V badge=unit.Pilot?VehiclePoint(h,g.Sectors):MapPoint(unit.Eye);
                        T(badge.X+(unit.Pilot?14:7),badge.Y+(unit.Pilot?12:7),number.ToString(),14);
                    }
                }
                for(int n=0;n<3;n++)Box(82+n*224,-270,217,60,n==0?0x37536B:raised);
                T(100,-249,L("E   Атака","E   Attack"),19,ink);T(325,-249,L("B   Оборона","B   Defend"),19,ink);
                T(550,-249,L("X   Отмена","X   Clear"),19,ink);
                T(90,-309,L("G  Шаблон     V  Пилот     P  Сигнал","G  Kit policy     V  Pilot     P  Ping"),18,gold);
                T(-742,-335,L("*   Личный приказ важнее общего","*   Personal orders override squad orders"),16,gold);
            }
            else if(g.Dead)
            {
                T(90,244,L("МЕСТО ВЫХОДА","SELECT SPAWN"),21);
                T(539,245,g.Pilot.XP+" XP",20,gold);
                for(int i=0;i<=5;i++)
                {
                    if(h.East&&i is >=1 and <=4)continue;
                    bool available=(front.Available&(1<<i))!=0;
                    int y=184-i*37;
                    string item=i==0?L("База","Base"):i==5?h.East?L("Мини-завод","Assembly plant"):L("Капсула по метке   450 ВЛ","Drop at marker   450 INF"):L("Точка ","Point ")+(char)('A'+i-1);
                    Box(85,y-6,660,33,front.Selected==i?0x2F5167:raised);
                    T(101,y+4,i+"   "+item,18,front.Selected==i?gold:ink);
                    T(573,y+4,available?L("ДОСТУПНО","READY"):i is >=1 and <=4&&i<=g.Sectors.Length&&g.Sectors[i-1].Contested?L("СПОРНАЯ","CONTESTED"):L("ЗАКРЫТО","BLOCKED"),15,available?cold:soft);
                }
                if(!h.East)T(102,-55,field.Armored?L("X   С поддержкой   +600 ВЛ   15 Э","X   Guarded   +600 INF   15 E"):
                    L("X   Добавить поддержку   +600 ВЛ   15 Э","X   Add support   +600 INF   15 E"),17,field.Armored?gold:soft);
                if(h.East)T(103,104,L("Машины выходят на базе или у завода","Machines use HQ or assembly plant"),19,soft);
                for(int i=0;i<4;i++)
                {
                    int x=86+i*166;
                    Box(x,-161,158,73,i==front.ClassId?cold:raised);
                    T(x+11,-115,(i+6).ToString(),19,i==front.ClassId?bg:soft);
                    T(x+11,-143,Combat.ClassName(g.Language,i,h.East),17,i==front.ClassId?bg:ink);
                }
                bool ready=g.Support.Respawn<=0&&(front.Available&(1<<front.Selected))!=0;
                Box(85,-303,660,79,ready?cold:raised);
                T(111,-274,g.Support.Respawn>0?L("ВЫХОД ЧЕРЕЗ ","DEPLOY IN ")+Math.Ceiling(g.Support.Respawn)+L(" С"," S"):
                    ready?L("ENTER   /   ВОЗРОДИТЬСЯ","ENTER   /   DEPLOY"):L("ВЫБЕРИТЕ ДОСТУПНУЮ ТОЧКУ","PICK AN AVAILABLE SPAWN"),24,ready?bg:soft);
            }
            else
            {
                T(88,246,L("СТРОИТЕЛЬСТВО И ТЕХНИКА","BUILDINGS AND VEHICLES"),22);
                void Row(int n,string label,string state,int cost)
                {
                    int y=185-(n-3)*64;
                    Box(82,y-14,665,53,raised);Box(82,y-14,46,53,0x284859);
                    T(99,y+5,n.ToString(),21,cold);T(146,y+5,label,19);
                    T(396,y+6,state,16,soft);T(657,y+4,cost==0?">":cost.ToString(),20,cost<=field.Budget?gold:hot);
                }
                Row(3,L("Башня базы","Base tower"),h.Rebuild>0?$"{h.Rebuild:0.0} s":$"{h.Tower} HP   10 E",h.Tower>0?800:1200);
                Row(4,L("Энергоузел","Power node"),$"{h.Generator}/3   +{g.Grid.Where(m=>m.Owner==(h.East?-1:1)).Sum(m=>m.Tier)*2.5:0.#}/s",600);
                Row(5,L("Технологии","Tech tree"),h.Science+L(" ОИ   /   Открыть"," RP   /   Open"),0);
                Row(6,L("Оснащение ботов","Squad equipment"),$"LV {h.Gear} / 3   5 E",650);
                Row(7,h.East?L("Блик","Glint"):L("Багги","Buggy"),"LV 1   20 E",850);
                Row(8,h.East?L("Сота","Hive"):L("Танк","Tank"),"LV 2   45 E",1350);
                Row(9,h.East?L("Свод","Vault"):L("Летун","Flyer"),"LV 3   65 E",1750);
                string special=h.East?L("0   Мини-завод","0   Assembly plant"):L("0   Капсула союзнику","0   Ally drop");
                string cost=h.East?(g.Support.Hull>0?$"{g.Support.Hull} HP":front.Lockout>0?$"{front.Lockout:0} s":"1000 + 20 E"):L("450 ВЛ","450 INF");
                T(89,-269,special+"    /    "+cost,19,h.East?cold:hot);
                string seat=h.PilotId>0?"  #"+h.PilotId:h.PilotId<0?L("  ВЫ","  YOU"):g.Drive.Boarding>0?"  →"+g.Drive.Boarding:"";
                T(89,-308,h.Unit==0?L("V  Ангар","V  Fleet"):"V  "+Combat.ChassisName(h.Unit,h.East,g.Language)+seat+$"  {h.Hull} HP",17,cold);
                if(!h.East)T(401,-308,field.Airdrop?L("X   Сброс по метке","X   Airlift at marker"):L("X   Выезд с завода","X   Factory exit"),17,gold);
            }
        }
        if(!field.Tree&&!field.Direct&&field.Build==0)T(205,-395,L("R   Отряд","R   Squad"),19,cold);
        T(-742,-396,g.Notice,17,gold);T(483,-396,field.Tree?L("0 / Esc   Назад","0 / Esc   Back"):g.Dead?L("M   Высадка","M   Deploy"):L("M / Esc   Назад","M / Esc   Back"),19);
        if(g.Fps>0)T(645,427,g.Fps+" FPS",16,g.Fps<30?hot:cold);
        V tip=front.Pointer;
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=lines};
    }
}
