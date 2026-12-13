namespace CadDustLab;
internal static partial class CommandScreen
{
    private const double Scale=.14;
    private const int bg=0x091521,card=0x132637,raised=0x1C3347,hot=0xFF8859,cold=0x5FF3D4,gold=0xFFDA76,ink=0xEFF7FF,soft=0xA7BECF,blue=0x58B7FF;
    internal static V MapPoint(V v)=>new(-370+(v.X-864)*Scale,-18+(v.Y-672)*Scale,0);
    internal static V VehiclePoint(BaseView b,Sector[] flags)=>MapPoint(b.Position)+MapIcons.Offset(b,flags);
    internal static V WorldPoint(V p)=>new(Math.Clamp(864+(p.X+370)/Scale,-1690,3418),Math.Clamp(672+(p.Y+18)/Scale,-922,2266),64.03);
    internal static bool OverSupport(V p)=>p.X>=85&&p.X<=745&&p.Y>=-67&&p.Y<=-33;
    internal static bool OnMap(V p)=>Math.Abs(p.X+370)<=363&&Math.Abs(p.Y+18)<=229;
    private static V Node(int i)=>new(-720+501*(i%3),208-86*(i/3),0);
    internal static int NodeAt(V p)
    {
        for(int i=0;i<Tech.Count;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<=444&&d.Y>=0&&d.Y<=78)return i;
        }
        return -1;
    }
    internal static Frame Render(PlanDrawing plan,CombatSnapshot g)
    {
        if(g.Fund is {} fund)return FundScreen.Draw(g,fund);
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
        T(163,377,L("ЭНЕРГИЯ","ENERGY"),17,soft);T(163,331,h.Power.ToString(),29,cold);
        T(433,377,L("ИССЛЕДОВАНИЯ","RESEARCH"),17,soft);T(433,331,h.Science+L(" ОИ"," RP"),29,blue);T(596,336,"+"+Combat.ScienceRate(h.Mask,Combat.Held(g.Sectors,h.East?-1:1)).ToString("0.##")+L(" / С"," / S"),16,blue);
        if(field.Tree)
        {
            string[] desc={L("+400 HP базы, башня II","+400 HP, tower II"),L("+400 HP базы, башня III","+400 HP, tower III"),L("+400 HP базы","+400 base HP"),
                L("+4 XP за 5 с, +1 боец","+4 XP / 5s, +1 unit"),L("Слот II, доступ KITE","Slot II and KITE"),L("Слот III, доступ ORION","Slot III and ORION"),
                L("+30 энергии сразу","+30 energy now"),L("Техника и генератор II","Vehicle and generator II"),L("Техника и генератор III","Vehicle and generator III"),
                L("Радиус против пехоты +26%","Outpost range +26%"),L("Редуты атакуют авиацию","Posts target aircraft"),L("Редуты стреляют чаще","Faster outpost cycle"),
                L("Генерация +25%","Power production +25%"),L("Исследования +50%","Research +50%"),L("База даёт 3 Э в секунду","HQ produces 3 power/s"),
                L("Лечение у флага +3 HP/с","Heal 3 HP/s at flags"),L("Ремонт техники +5 HP/с","Vehicle repair 5 HP/s"),L("До 33% базы, +8 HP/с","Up to 33% HQ, +8 HP/s"),
                L("+1 боец в отряд","+1 unit on the field"),L("Время перезарядки -15%","Reload time -15%"),L("Перезарядка -25% суммарно","Reload time -25% total")};
            if(g.BotCount<3){
                desc[3]=L("+4 XP за 5 с, тренировка","+4 XP / 5s, training");
                desc[18]=L("Без набора в тренировке","No recruits in practice");
            }
            string[] branches={L("ЗАЩИТА","DEFENSE"),L("СНАБЖЕНИЕ","SUPPLY"),L("ТЕХНИКА","VEHICLES"),L("РЕДУТЫ","OUTPOSTS"),L("ЭНЕРГИЯ","ENERGY"),L("РЕМОНТ","RECOVERY"),L("РЕЗЕРВ","PERSONNEL")};
            for(int i=0;i<Tech.Count;i++)
            {
                var p=Node(i);bool owned=Tech.Has(h.Mask,i),open=Tech.Eligible(h.Mask,i);
                int tone=owned?cold:!open?soft:h.Science>=Tech.Price(i)?gold:blue;
                if(i%3!=0)
                {
                    int line=open?cold:0x33536A;
                    Box(p.X-57,p.Y+38,42,3,line);
                    shapes.Add(new(new V[]{new(p.X-24,p.Y+48,0),new(p.X-8,p.Y+39,0),new(p.X-24,p.Y+30,0)},line));
                }
                bool hovered=NodeAt(front.Pointer)==i;
                Box(p.X,p.Y,444,78,hovered?0x28455B:open?raised:card);
                Box(p.X,p.Y,4,78,tone);
                TechIcon(shapes,p,i,open?tone:0x618096);
                T(p.X+78,p.Y+55,(i+1)+"   /   "+branches[i/3],14,tone);
                T(p.X+318,p.Y+55,owned?L("ГОТОВО","DONE"):open?Tech.Price(i)+L(" ОИ"," RP"):L("НУЖЕН ","NEED ")+i,14,tone);
                T(p.X+78,p.Y+29,Tech.Topic(i,h.East,g.Language),21,open?ink:soft);
                T(p.X+78,p.Y+7,desc[i],16,hovered?ink:soft);
            }
            T(-720,-349,L("ЛКМ   Изучить       1–9   Быстрый выбор       Следуйте по стрелкам","Click to study      1–9   Quick select       Follow the arrows"),17);
            T(212,-349,L("СОСТАВ      ","TEAM SIZE     ")+Tech.RosterSize(g.BotCount,false).Replace("→",">"),18,cold);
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
            DrawCourse(g,shapes);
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
                if(a.Fall==0&&(a.IsCt==h.East||a.Veil<.6&&g.Seen(a.Eye)))
                {
                    var icon=MapPoint(a.Eye);
                    MapIcons.Infantry(shapes,icon,6.6,Banner.Color(a.IsCt),field.Direct&&field.Chosen(a.Id));
                    if(a.ProjectPercent>=0&&a.IsCt==h.East)
                    {
                        Box(icon.X-15,icon.Y-16,30,6,bg);
                        Box(icon.X-14,icon.Y-15,Math.Max(2,28*a.ProjectPercent/100.0),4,gold);
                        if(!field.Direct)T(icon.X+10,icon.Y+8,L("ИНЖ","ENG"),13,gold);
                    }
                }
            foreach(var crate in g.Front.Crates??Array.Empty<CacheBox>())
                if(crate.East==h.East)
                {
                    var supplyPos=MapPoint(crate.Ground);
                    MapIcons.Stock(shapes,supplyPos,crate,g.Time,8.5);
                    Box(supplyPos.X-12,supplyPos.Y-17,24,5,bg);
                    Box(supplyPos.X-11,supplyPos.Y-16,5.5*crate.Uses,3,crate.Health?0xFF7667:gold);
                }
            foreach(var post in g.Calls.Pads??Array.Empty<Emplacement>())
            {
                if(post.Fold>0||post.East!=h.East&&!g.Seen(post.Eye))continue;
                var p=MapPoint(post.Eye)+new V(12,11,0);
                Box(p.X-8,p.Y-8,16,16,gold);
                T(p.X-4,p.Y-6,post.East?"A":"T",14,bg);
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
                    hovered||ours&&(b.Unit==h.Unit&&g.Drive.Active||field.Direct&&b.PilotId>0&&field.Chosen(b.PilotId)));
                if(hovered)
                {
                    string pilot=b.BoardingId!=0?L("Идёт #","On way #")+b.BoardingId:b.PilotId==0?L("Без пилота","Empty"):b.PilotId<0?L("Вы","You"):L("Пилот #","Pilot #")+b.PilotId;
                    vehicleInfo=Combat.ChassisName(b.Unit,b.East,g.Language)+"   /   "+b.Hull+" HP   /   "+pilot+
                        (b.Unit==3?L("   /   Высота ","   /   Alt ")+Math.Max(0,Math.Round(b.Position.Z-64)):"");
                }
            }
            foreach(var unit in g.OtherVehicles)Fleet(unit,unit.East==h.East);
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
            bool deployment=g.Dead&&!field.Direct&&field.Build==0;
            if(deployment&&front.Target is {} destination)
            {
                var point=MapPoint(destination);
                int paint=(front.Available&(1<<front.Selected))==0?hot:gold;
                double r=17+1.6*Math.Cos(g.Time*4);
                for(int i=0;i<4;i++)
                {
                    int dx=i%2==0?1:-1,dy=i<2?1:-1;
                    double x=point.X+r*dx,y=point.Y+r*dy;
                    Box(x-(dx>0?10:2),y-1,12,3,paint);
                    Box(x-1,y-(dy>0?10:2),3,12,paint);
                }
                if(front.Selected==5&&!h.East)
                {
                    Box(point.X-6,point.Y-6,12,12,bg);
                    Box(point.X-4,point.Y-4,8,8,paint);
                }
            }
            if(!deployment&&!OnMap(front.Pointer))
            {
                var p=MapPoint(field.Cursor);
                Box(p.X-5,p.Y-5,10,10,gold);Box(p.X-3,p.Y-3,6,6,bg);
            }
            Box(-742,248,13,13,hot);T(-720,248,L("Доминион","Dominion"),15,hot);
            Box(-641,248,13,13,cold);T(-619,248,L("Коллектив","Collective"),15,cold);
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
            if(!deployment&&!field.Direct&&field.Build==0&&!g.Seen(field.Cursor)&&OnMap(front.Pointer)&&vehicleInfo==null)
                T(-740,217,L("Туман войны","No vision"),15,soft);
            if(!field.Direct)
            {
                Box(-746,-290,154,39,g.Automatic?0x224448:raised);
                T(-731,-276,g.Automatic?L("T   АВТО","T   AUTO"):L("T   ВРУЧНУЮ","T   MANUAL"),16,g.Automatic?cold:gold);
                bool hovered=front.Pointer.X>=-588&&front.Pointer.X<=-261&&front.Pointer.Y>=-290&&front.Pointer.Y<=-251;
                Box(-588,-290,327,39,hovered?0x315977:raised);
                T(-573,-276,L("Y  БЮДЖЕТ","Y  BUDGET"),16,cold);
                T(-465,-276,L("Резерв и расходы","Limits and log"),15,soft);
                if(field.Build==0)
                {
                    Box(-244,-290,240,39,gold);
                    T(-228,-277,L("V    ЗАВОД ТЕХНИКИ","V    VEHICLE FACTORY"),16,bg);
                    T(-742,-308,g.Dead?!h.East&&front.Selected==5?
                        L("ЛКМ   Закрепить    ПКМ   Снять метку","LMB   Pin    RMB   Unpin"):L("ЛКМ   Выбрать место","LMB   Choose spawn"):L("1  Автономно    2 / ЛКМ  К метке","1  Auto     2 / LMB  Rally here"),17,cold);
                    T(-742,-335,L("R   Отряд   /   Выделите рамкой ЛКМ","R   Squad   /   Drag with LMB"),16,gold);
                    if(!g.Dead)T(-352,-335,L("N   Строительство","N   Construction"),16,gold);
                }
                else T(-742,-308,L("ЛКМ / Enter   Построить    M   Назад","LMB / Enter   Build    M   Back"),18,cold);
            }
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
            else if(field.Direct)DrawSquad(g,shapes,labels);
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
                if(h.East)T(103,104,L("Возврат на базе или у мини-завода","Spawn at HQ or assembly plant"),19,soft);
                for(int i=0;i<4;i++)
                {
                    int x=86+i*166;
                    Box(x,-161,158,73,i==front.ClassId?cold:raised);
                    T(x+11,-115,(i+6).ToString(),19,i==front.ClassId?bg:soft);
                    T(x+11,-143,Combat.ClassName(g.Language,i,h.East),17,i==front.ClassId?bg:ink);
                }
                bool pod=front.Selected==5&&!h.East;
                bool selected=(front.Available&(1<<front.Selected))!=0;
                bool ready=g.Support.Respawn<=0&&selected;
                string detail=front.Issue.Length>0?front.Issue:pod?
                    (front.Pinned?L("Метка закреплена","Site pinned"):L("По курсору","At pointer"))+
                    (field.Armored?L("   /   1 050 ВЛ   15 Э","   /   1 050 INF   15 E"):L("   /   450 ВЛ","   /   450 INF"))+L("   /   3 с","   /   3 s"):
                    front.Selected==0?L("База   /   Без затрат","HQ   /   Free"):front.Selected==5?
                    L("Сборка у завода","Plant assembly"):L("Телепорт на точку ","Teleport to ")+(char)('A'+front.Selected-1);
                T(91,-199,detail,18,selected?pod?gold:soft:hot);
                if(!h.East&&OverSupport(front.Pointer))Box(85,-67,3,34,gold);
                Box(85,-303,660,79,ready?cold:raised);
                if(g.Support.Respawn>0)Box(85,-303,660*Math.Clamp(1-g.Support.Respawn/10,0,1),5,cold);
                if(g.Support.Patient!=0&&g.Support.Respawn>0)
                {
                    Box(398,-292,338,59,0x224448);
                    T(413,-256,h.East?L("E   ПОЗВАТЬ МЕХАНИКА","E   CALL A MECHANIC"):L("E   ПОЗВАТЬ СОЮЗНИКА","E   CALL AN ALLY"),17,cold);
                    T(413,-279,L("Удерживайте 2 секунды","Hold for 2 seconds"),15,ink);
                    if(g.Support.Progress>0)Box(398,-292,338*g.Support.Progress,5,gold);
                }
                T(111,-274,g.Support.Respawn>0?L("ВЫХОД ЧЕРЕЗ ","DEPLOY IN ")+Math.Ceiling(g.Support.Respawn)+L(" С"," S"):
                    ready?pod?L("ENTER   /   ВЫЗВАТЬ КАПСУЛУ","ENTER   /   LAUNCH POD"):L("ENTER   /   ВОЗРОДИТЬСЯ","ENTER   /   DEPLOY"):L("ВЫБЕРИТЕ ДОСТУПНУЮ ТОЧКУ","PICK AN AVAILABLE SPAWN"),24,ready?bg:soft);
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
                Row(3,L("Башня базы","Base tower"),h.Rebuild>0?$"{h.Rebuild:0.0} s":$"{h.Tower} HP   10 E   50%",h.Tower>0?800:1200);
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
                if(h.PilotId>0)seat+="    "+g.Drive.Status(g.Language);
                T(89,-308,h.Unit==0?L("V  Ангар","V  Fleet"):"V  "+Combat.ChassisName(h.Unit,h.East,g.Language)+seat+$"  {h.Hull} HP",17,cold);
                if(!h.East)T(401,-308,field.Airdrop?L("X   Сброс по метке","X   Airlift at marker"):L("X   Выезд с завода","X   Factory exit"),17,gold);
            }
        }
        if(!field.Tree&&!field.Direct&&field.Build==0)T(205,-395,L("R   Отряд","R   Squad"),19,cold);
        T(-742,-396,g.Notice,17,gold);T(483,-396,field.Tree?L("0 / Esc   Назад","0 / Esc   Back"):g.Dead?L("M   Высадка","M   Deploy"):L("M / Esc   Назад","M / Esc   Back"),19);
        if(g.Fps>0)T(645,427,g.Fps+" FPS",16,g.Fps<30?hot:cold);
        V tip=front.Pointer;
        if(field.BoxStart is {} startPoint)SelectionBox(shapes,startPoint,tip);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=lines};
    }
}
