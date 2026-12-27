namespace CadDustLab;
internal static partial class CommandScreen
{
    private const int bg=0x091521,card=0x132637,raised=0x1C3347,hot=0xFF8859,cold=0x5FF3D4,gold=0xFFDA76,ink=0xEFF7FF,soft=0xA7BECF,blue=0x58B7FF;
    internal static V MapPoint(V v)=>default(TacticalView).Plot(v);
    internal static V VehiclePoint(BaseView b,Sector[] flags)=>default(TacticalView).Vehicle(b,flags);
    internal static V WorldPoint(V p)=>default(TacticalView).At(p);
    internal static bool OverSupport(V p)=>p.X>=85&&p.X<=745&&p.Y>=-67&&p.Y<=-33;
    internal static bool OnMap(V p)=>TacticalView.Contains(p);
    private static V Node(int i)=>new(-720+501*(i%3),208-86*(i/3),0);
    internal static int NodeAt(V p)
    {
        for(int i=0;i<Tech.Autopilot;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<=444&&d.Y>=0&&d.Y<=78)return i;
        }
        if(p.X>=-720&&p.X<=222&&p.Y>=-362&&p.Y<=-317)return Tech.Autopilot;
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
        T(-738,365,field.Build==Combat.OfficePage?L("БАЗА И ВОЙСКА","BASE AND TROOPS"):field.Build>0?L("ПОСТРОЙКИ","BUILD"):field.Direct?L("ОТРЯД","SQUAD"):g.Dead?L("ВЫСАДКА","DEPLOY"):field.Tree?L("ИССЛЕДОВАНИЯ","RESEARCH"):L("КОМАНДОВАНИЕ","COMMAND"),31);
        T(-738,331,(g.Snow?L("КВАРТАЛ    /    ","QUARTER    /    "):L("ПОРТ 17    /    ","PORT 17    /    "))+g.Language.Side(h.East),18,h.East?cold:hot);
        T(-171,377,L("ВЛИЯНИЕ","INFLUENCE"),17,soft);T(-171,331,field.Budget.ToString(),30,gold);
        T(-63,336,"+"+(Combat.IncomeFor(g.Sectors,h.East?-1:1,g.BotCount))+L(" / 5 С"," / 5 S"),16,gold);
        T(119,377,L("ЭНЕРГИЯ","ENERGY"),17,soft);T(119,331,h.Power.ToString(),29,cold);
        T(245,377,L("МЕТАЛЛ","METAL"),17,soft);T(245,331,h.Metal.ToString(),29,0xF5C38C);
        T(329,336,"+"+Combat.MetalIncome(g.Yards,h.East?-1:1)+L(" / 5 С"," / 5 S"),15,0xF5C38C);
        T(433,377,L("ИССЛЕДОВАНИЯ","RESEARCH"),17,soft);T(433,331,h.Science+L(" ОИ"," RP"),29,blue);T(574,336,h.Campus.Lab==0?L("J  Лаборатория","J  Laboratory"):"+"+Combat.ScienceRate(h.Mask,Combat.Held(g.Sectors,h.East?-1:1)).ToString("0.##")+L(" / С"," / S"),16,blue);
        if(field.Tree)
        {
            string[] desc={L("+400 HP базы, башня II","+400 HP, tower II"),L("+400 HP базы, башня III","+400 HP, tower III"),L("+400 HP базы","+400 base HP"),
                L("+4 XP за 5 с, +1 боец","+4 XP / 5s, +1 unit"),L("Слот II, доступ KITE","Slot II and KITE"),L("Слот III, доступ ORION","Slot III and ORION"),
                L("+30 энергии сразу","+30 energy now"),L("Техника и генератор II","Vehicle and generator II"),L("Техника и генератор III","Vehicle and generator III"),
                L("Радиус против пехоты +26%","Outpost range +26%"),L("Редуты атакуют авиацию","Posts target aircraft"),L("Редуты стреляют чаще","Faster outpost cycle"),
                L("Генерация +25%","Power production +25%"),L("Исследования +50%","Research +50%"),L($"База даёт {Combat.ReactorRate:0.#} Э/с",$"HQ produces {Combat.ReactorRate:0.#} power/s"),
                L("Лечение у флага +3 HP/с","Heal 3 HP/s at flags"),L("Ремонт техники +5 HP/с","Vehicle repair 5 HP/s"),L("До 33% базы, +8 HP/с","Up to 33% HQ, +8 HP/s"),
                L("+1 боец в отряд","+1 unit on the field"),L("Время перезарядки -15%","Reload time -15%"),L("Перезарядка -25% суммарно","Reload time -25% total")};
            if(g.BotCount<3){
                desc[3]=L("+4 XP за 5 с, тренировка","+4 XP / 5s, training");
                desc[18]=L("Без набора в тренировке","No recruits in practice");
            }
            if(g.BotCount>=3)
            {
                bool network=g.MaxBots<=BattleSize.Network;
                int room=BattleSize.Extra(g.BotCount,network);
                desc[3]=room==0?L("+4 XP за 5 с, +2 лимита","+4 XP / 5s, +2 capacity"):
                    L("+4 XP за 5 с, +1 место","+4 XP / 5s, +1 slot");
                desc[18]=room<=1?L("+2 лимита пехоты","+2 infantry capacity"):
                    L("+1 место, +2 лимита","+1 slot, +2 capacity");
                if(!network&&room>0)
                {
                    string Slots(int count,string ru,string en)=>L(ru,en)+(count>0?L("   Места +","   Slots +")+count:"");
                    desc[3]=Slots(Math.Min(3,room),"+4 XP за 5 с","+4 XP / 5s");
                    desc[18]=Slots(Math.Clamp(room-3,0,8),"Набор за ВЛ","Recruit for INF");
                    desc[19]=Slots(Math.Clamp(room-11,0,16),"Перезарядка −15%","Reload −15%");
                    desc[20]=Slots(Math.Clamp(room-27,0,32),"Перезарядка −25%","Reload −25%");
                }
            }
            string[] branches={L("ЗАЩИТА","DEFENSE"),L("СНАБЖЕНИЕ","SUPPLY"),L("ТЕХНИКА","VEHICLES"),L("РЕДУТЫ","OUTPOSTS"),L("ЭНЕРГИЯ","ENERGY"),L("РЕМОНТ","RECOVERY"),L("РЕЗЕРВ","PERSONNEL")};
            for(int i=0;i<Tech.Autopilot;i++)
            {
                var p=Node(i);bool owned=Tech.Has(h.Mask,i),open=owned||Tech.Eligible(h.Mask,i)&&h.Campus.Lab>=Tech.LabTier(i);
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
                T(p.X+318,p.Y+55,owned?L("ГОТОВО","DONE"):open?Tech.Price(i)+L(" ОИ"," RP"):
                    h.Campus.Lab<Tech.LabTier(i)?L("J  ЛАБ. ","J  LAB ")+Tech.LabTier(i):L("НУЖЕН ","NEED ")+(i==18?4:i),14,tone);
                T(p.X+78,p.Y+29,Tech.Topic(i,h.East,g.Language),21,open?ink:soft);
                T(p.X+78,p.Y+7,desc[i],16,hovered?ink:soft);
            }
            bool builtIn=h.East,enabled=Tech.Uncrewed(h.East,h.Mask);
            bool ready=h.Campus.Lab>=3&&Tech.Eligible(h.Mask,Tech.Autopilot);
            int price=Tech.Price(Tech.Autopilot);
            int signal=enabled?cold:!ready?soft:h.Science>=price?gold:blue;
            Box(-720,-362,942,45,NodeAt(front.Pointer)==Tech.Autopilot?0x28455B:raised);
            Box(-720,-362,4,45,signal);
            Box(-695,-351,24,24,signal);Box(-691,-347,16,16,card);Box(-687,-343,8,8,signal);
            for(int j=0;j<3;j++){Box(-700,-348+7*j,5,3,signal);Box(-671,-348+7*j,5,3,signal);}
            T(-648,-346,L("22   АВТОПИЛОТ","22   AUTOPILOT"),19,signal);
            T(-443,-346,builtIn?L("Техника Коллектива действует без пилота","Collective vehicles operate without pilots"):
                L("Машины воюют сами, пилоты вернутся в отряд","Vehicles fight on their own, pilots rejoin squad"),16,ink);
            T(12,-346,builtIn?L("ВСТРОЕН","BUILT IN"):enabled?L("ГОТОВО","DONE"):
                h.Campus.Lab<3?L("J   ЛАБ. III","J   LAB III"):!ready?L("НУЖЕН 08   /   ТАНК","NEED 08   /   TANK"):
                L("ИЗУЧИТЬ   /   ","RESEARCH   /   ")+price+L(" ОИ"," RP"),16,signal);
            T(247,-337,L("ЛКМ   Изучить     1–9   Быстрый выбор","Click to study     1–9   Shortcuts"),15,soft);
            T(247,-359,SquadBoard.Next(g,g.Strength(h.East)),15,cold);
        }
        else
        {
            Box(-774,-337,808,625,card);
            var view=field.View;
            V Project(V world)=>view.Plot(world);
            DrawNavigator(g,shapes,labels);
            int start=shapes.Count,firstText=labels.Count;
            plan.Terrain.Paint(shapes,g);
            plan.Terrain.Labels(labels,g);
            DrawCourse(g,shapes);
            BuildPanel.Routes(g,shapes,labels);
            if(field.Pins!=null)foreach(var pin in field.Pins)
            {
                if(pin.Id==0)continue;
                bool selected=field.Direct&&field.Chosen(pin.Id);
                DraftGeometry.AddLine(shapes,pin.Anchor,pin.Point,selected?gold:0x7295A7,selected?2:1.35);
                Box(pin.Anchor.X-2,pin.Anchor.Y-2,4,4,selected?gold:Banner.Color(h.East));
            }
            void Mark(V v,int color,int r){var p=Project(v);Box(p.X-r,p.Y-r,2*r,2*r,color);}
            foreach(var b in new[]{h,g.Economy.Rival})
            {
                if(field.Build!=Combat.OfficePage)CampusOnMap(g,shapes,labels,b);
                V v=Strongholds.Position(b.East),p=Project(v);
                var name=L("ШТАБ","HQ");
                MapIcons.Stronghold(shapes,labels,view,b.East,name,front.Pointer);
                if(b.East==h.East&&b.Alert)MapIcons.Signal(shapes,Project(Strongholds.Core(b.East)),14,0xFF694C,g.Time);
                if(b.East==h.East)
                {
                    var port=Project(Strongholds.Bay(b.East));
                    var station=Project(Combat.Depot(b.East));
                    Box(port.X-11,port.Y-10,22,20,gold);T(port.X-5,port.Y-6,"V",15,bg);
                    Box(station.X-10,station.Y-3,20,6,0x76FFBD);Box(station.X-3,station.Y-10,6,20,0x76FFBD);
                }
            }
            for(int i=0;i<g.Yards.Length;i++)
            {
                var yard=g.Yards[i];V p=Project(yard.Point);
                int tone=yard.Owner==0?0xFFCA87:Banner.Owner(yard.Owner);
                Box(p.X-15,p.Y-12,30,24,bg);
                Box(p.X-15,p.Y-12,30,3,tone);
                T(p.X-10,p.Y-5,"M"+(i+1),15,tone);
                if(yard.Disputed)MapIcons.Signal(shapes,p,14,0xFF8259,g.Time);
                if(Math.Abs(yard.Lift) is >.001 and <.999)
                    Box(p.X-15,p.Y+10,30*Math.Abs(yard.Lift),3,Banner.Owner(Math.Sign(yard.Lift)));
            }
            foreach(var hull in g.Wrecks)
            {
                if(hull.Value==0||!g.Seen(hull.Point))continue;
                var p=Project(hull.Point);int tone=hull.Age<Combat.CoolHull?hot:0xFFCEA0;
                Box(p.X-8,p.Y-6,16,12,bg);
                for(int k=-1;k<=1;k++)Box(p.X+4*k-1.6,p.Y-4,3.2,8,tone);
                if(field.Build==9||view.Level>=2)T(p.X-14,p.Y+10,"+"+hull.Value,14,tone);
            }
            foreach(var s in g.Sectors)
            {
                V p=Project(s.Center);
                Mark(s.Center,PlanDrawing.SectorColor(s,h.East),15);
                MapIcons.Capture(shapes,p,s,g,15);
                T(p.X-6,p.Y-7,s.Name,18,bg);
                if(g.Seen(s.Center)&&(g.Shelters&(1<<s.Id))!=0)
                {
                    var pad=Project(Combat.Pad(s.Id));
                    Box(pad.X-9,pad.Y-5,18,10,Array.Find(g.Walls,w=>w.Slot==s.Id).Side==s.Owner?ink:0xFCA777);
                    if((g.Improved&(1<<s.Id))!=0)Box(pad.X-3,pad.Y-3,6,6,gold);
                }
                int wallBit=1<<(s.Id+Sector.Count);
                if(g.Seen(s.Center)&&(g.Shelters&wallBit)!=0)
                    Mark(Combat.Facility(s.Id,1),Array.Find(g.Walls,w=>w.Slot==s.Id+Sector.Count).Side!=s.Owner?0xFCA777:(g.Improved&wallBit)!=0?gold:ink,6);
                int slot=Sector.StationStart+s.Id;
                if(g.Seen(s.Center)&&(g.Shelters&(1<<slot))!=0)
                {
                    var q=Project(Combat.Facility(s.Id,2));
                    int side=Array.Find(g.Walls,w=>w.Slot==slot).Side;
                    int color=s.Contested||s.Owner!=side?0x819199:side==(h.East?-1:1)?0x76FFBD:0xFF795C;
                    Box(q.X-8,q.Y-8,16,16,bg);
                    Box(q.X-6,q.Y-2,12,4,color);Box(q.X-2,q.Y-6,4,12,color);
                }
                if(s.Hull>0&&g.Seen(s.Center))Box(p.X-12,p.Y+19,24,4,gold);
            }
            foreach(var station in g.Grid)
            {
                var p=Project(station.Point);
                bool known=station.Owner==(h.East?-1:1)||g.Seen(station.Point);
                int tone=!known||station.Owner==0?gold:Banner.Owner(station.Owner);
                Mark(station.Point,tone,10);Mark(station.Point,bg,7);
                T(p.X-5,p.Y-6,known&&station.Tier>0?station.Tier.ToString():"+",15,tone);
            }
            foreach(var a in g.Actors)
                if(a.Fall==0&&(a.IsCt==h.East||a.Veil<.6&&g.Seen(a.Eye)))
                {
                    var icon=field.UnitIcon(a.Id,a.Eye);
                    bool crowded=g.Scores.Length>BattleSize.Network+1&&view.Level<2;
                    int ix=crowded&&field.Direct?Array.FindIndex(field.Squad,u=>u.Id==a.Id):-1;
                    bool highlight=field.Direct&&(field.Chosen(a.Id)||ix>=0&&ix/9==field.Page);
                    if(crowded&&!highlight)Box(icon.X-2.5,icon.Y-2.5,5,5,Banner.Color(a.IsCt));
                    else if(a.IsCt==h.East&&a.Class!=Specialty.None)
                    {
                        MapIcons.Badge(shapes,icon,view.Level==0?9:11,a.Class,field.Direct&&field.Chosen(a.Id));
                    }
                    else MapIcons.Infantry(shapes,icon,6.6,Banner.Color(a.IsCt));
                    if(a.ProjectPercent>=0&&a.IsCt==h.East)
                    {
                        Box(icon.X-15,icon.Y-16,30,6,bg);
                        Box(icon.X-14,icon.Y-15,Math.Max(2,28*a.ProjectPercent/100.0),4,gold);
                        if(!field.Direct&&field.Build==0&&view.Level==0)T(icon.X+10,icon.Y+8,L("ИНЖ","ENG"),13,gold);
                    }
                }
            foreach(var crate in g.Front.Crates??Array.Empty<CacheBox>())
                if(crate.East==h.East)
                {
                    var supplyPos=MapIcons.StockPosition(shapes,crate.Ground,crate.Health,g.Sectors,Project,false);
                    MapIcons.Stock(shapes,supplyPos,crate,g.Time,8.5);
                    Box(supplyPos.X-12,supplyPos.Y-17,24,5,bg);
                    Box(supplyPos.X-11,supplyPos.Y-16,5.5*crate.Uses,3,crate.Health?0xFF7667:gold);
                }
            foreach(var post in g.Calls.Pads??Array.Empty<Emplacement>())
            {
                if(post.Fold>0||post.East!=h.East&&!g.Seen(post.Eye))continue;
                var p=Project(post.Eye)+new V(12,11,0);
                Box(p.X-8,p.Y-8,16,16,gold);
                T(p.X-4,p.Y-6,post.East?"A":"T",14,bg);
            }
            string? vehicleInfo=null;
            void Fleet(BaseView b,bool ours)
            {
                if(b.Unit==0||!ours&&!g.Seen(b.Position))return;
                var p=view.Vehicle(b,g.Sectors);
                var center=Project(b.Position);
                if((center-p).Length>1)Box(Math.Min(p.X,center.X),p.Y-1,Math.Abs(p.X-center.X),2,soft);
                bool hovered=OnMap(front.Pointer)&&OnMap(p)&&(front.Pointer-p).Length<=18;
                MapIcons.Vehicle(shapes,p,14.4,b.Unit,Banner.Color(b.East),b.Vacant,
                    hovered||ours&&(b.Unit==h.Unit&&g.Drive.Active||field.Direct&&b.PilotId>0&&field.Chosen(b.PilotId)));
                if(hovered)
                {
                    string pilot=b.Autonomous?b.Recalled?L("Отозвана","Recalled"):L("Автопилот","Autopilot"):ours&&g.BoardingUnit==b.Unit?L("Ваше место","Your seat"):b.BoardingId!=0?L("Идёт #","On way #")+b.BoardingId:b.PilotId==0?L("Без пилота","Empty"):b.PilotId<0?L("Вы","You"):L("Пилот #","Pilot #")+b.PilotId;
                    var order=ours&&b.Progress is TravelState.Support or TravelState.FallBack or TravelState.Repair
                        ?"  /  "+DriverView.Status(b.Progress,g.Language):"";
                    vehicleInfo=Combat.ChassisName(b.Unit,b.East,g.Language)+"  /  "+b.Hull+" HP  /  "+pilot+order+
                        (b.Unit==3?L("  /  Высота ","  /  Alt ")+Math.Max(0,Math.Round(b.Position.Z-64)):"");
                }
            }
            foreach(var unit in g.OtherVehicles)Fleet(unit,unit.East==h.East);
            Fleet(g.Economy.Rival,false);Fleet(h,true);
            if(!g.Dead&&!g.Drive.Active)
            {
                var self=Project(g.PlayerEye);
                var f=new V(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
                var r=new V(f.Y,-f.X,0);
                MapIcons.Infantry(shapes,self,9,ink);
                shapes.Add(new(new[]{self+f*17,self+f*9+r*5,self+f*9-r*5},ink));
            }
            if(field.Ping is {} ping)Waypoint.Draw(shapes,Project(ping),g,13);
            if(field.Rally is {} mark)Mark(mark,gold,9);
            if(g.Support.Factory is {} plant&&(h.East||g.Seen(plant)))Mark(plant,cold,8);
            if(front.Site is {} site&&(h.East||g.Seen(site)))Mark(site,gold,6);
            foreach(var pod in g.Pods)if(!h.East||g.Seen(pod.Position))Mark(pod.Position,gold,7);
            foreach(var post in g.Posts)if(post.Hull>0&&(!h.East||g.Seen(post.Position)))Mark(post.Position,hot,8);
            bool deployment=g.Dead&&!field.Direct&&field.Build==0;
            if(deployment&&front.Target is {} destination)
            {
                var point=Project(destination);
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
                var p=Project(field.Cursor);
                Box(p.X-5,p.Y-5,10,10,gold);Box(p.X-3,p.Y-3,6,6,bg);
            }
            foreach(var actor in g.Actors)
                if(actor.Aid.Open&&actor.IsCt==h.East)AidHud.OnMap(shapes,labels,actor,Project(actor.Eye),false);
            if(field.Build==Combat.OfficePage)
            {
                CampusOnMap(g,shapes,labels,h);
                CampusOnMap(g,shapes,labels,g.Economy.Rival);
            }
            MapCrop.Apply(shapes,start,labels,firstText);
            Box(-742,248,13,13,hot);T(-720,248,L("Доминион","Dominion"),15,hot);
            Box(-641,248,13,13,cold);T(-619,248,L("Коллектив","Collective"),15,cold);
            string status=Inspect(plan.Terrain,g,out int statusColor);
            if(vehicleInfo!=null)T(-503,248,vehicleInfo,Math.Min(15,740d/vehicleInfo.Length),ink);
            else if(status.Length>0)T(-503,248,status,15,statusColor);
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
            if(!field.Direct)
            {
                string hint=field.Build==Combat.OfficePage?L("Л   Лаборатория     З   Завод","L   Laboratory     F   Factory"):
                    field.Build==9?L("Укажите М, остов или постройку","Pick a yard, wreck or wall"):
                    field.Build>0?g.Blueprint.CanCancel?L("Заказ принят. Пунктир ведёт к стройке","Ordered. Dashes mark the work site"):
                    field.Build==6?L("Башня на своей базе","Tower at allied base"):
                    field.Build==3?L("Выберите энергоузел E","Select an E node"):L("Выберите свой флаг","Select an allied flag"):deployment?
                    L("Место высадки","Deployment area"):L("ЛКМ  Выбор    /    ПКМ  Приказ","LMB  Select    /    RMB  Order");
                T(-740,218,hint,15,cold);
                T(-353,218,view.Level==0?L("Колесо  Приблизить","Wheel  Zoom in"):L("Пробел + ЛКМ  Сдвиг","Space + LMB  Pan"),15,soft);
            }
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
                        L("ЛКМ   Закрепить    ПКМ   Снять метку","LMB   Pin    RMB   Unpin"):L("ЛКМ   Выбрать место","LMB   Choose spawn"):L("1  Автономно    2  К метке и закрыть","1  Auto     2  Rally and close"),17,cold);
                    T(-742,-335,L("R   Отряд   /   Выделите рамкой ЛКМ","R   Squad   /   Drag with LMB"),16,gold);
                    T(-352,-335,g.Dead?L("N   Инженер","N   Engineer"):L("N   Строительство","N   Construction"),16,gold);
                }
                else if(field.Build==Combat.OfficePage)OfficeFooter(g,shapes,labels);
                else BuildPanel.Footer(g,shapes,labels);
            }
            Box(58,-337,716,625,card);
            if(field.Build==Combat.OfficePage)DrawOffice(g,shapes,labels);
            else if(field.Build>0)BuildPanel.Draw(g,shapes,labels);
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
                    string item=i==0?L("Тыл базы","Rear camp"):i==5?h.East?L("Мини-завод","Assembly plant"):L("Капсула по метке   450 ВЛ","Drop at marker   450 INF"):L("Точка ","Point ")+(char)('A'+Sector.SpawnSite(i));
                    Box(85,y-6,660,33,front.Selected==i?0x2F5167:raised);
                    T(101,y+4,i+"   "+item,18,front.Selected==i?gold:ink);
                    T(573,y+4,available?L("ДОСТУПНО","READY"):i is >=1 and <=4&&Sector.SpawnSite(i)<g.Sectors.Length&&g.Sectors[Sector.SpawnSite(i)].Contested?L("СПОРНАЯ","CONTESTED"):L("ЗАКРЫТО","BLOCKED"),15,available?cold:soft);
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
                bool ready=g.BoardingUnit==0&&g.Support.Respawn<=0&&selected;
                string detail=front.Issue.Length>0?front.Issue:pod?
                    (front.Pinned?L("Метка закреплена","Site pinned"):L("По курсору","At pointer"))+
                    (field.Armored?L("   /   1 050 ВЛ   15 Э","   /   1 050 INF   15 E"):L("   /   450 ВЛ","   /   450 INF"))+L("   /   3 с","   /   3 s"):
                    front.Selected==0?L("База   /   Без затрат","HQ   /   Free"):front.Selected==5?
                    L("Сборка у завода","Plant assembly"):L("Телепорт на точку ","Teleport to ")+(char)('A'+front.Selected-1);
                if(g.BoardingUnit>0)
                    T(91,-199,L("Посадка в машину   /   ","Boarding   /   ")+Combat.ChassisName(g.BoardingUnit,h.East,g.Language)+L("   /   V   Изменить","   /   V   Change"),18,gold);
                else T(91,-199,detail,18,selected?pod?gold:soft:hot);
                if(!h.East&&OverSupport(front.Pointer))Box(85,-67,3,34,gold);
                Box(85,-303,660,79,ready?cold:raised);
                if(g.Support.Respawn>0)Box(85,-303,660*Math.Clamp(1-g.Support.Respawn/10,0,1),5,cold);
                if(g.Support.Respawn>0)AidHud.Card(shapes,labels,g,true);
                T(111,-274,g.Support.Respawn>0?L("ВЫХОД ЧЕРЕЗ ","DEPLOY IN ")+Math.Ceiling(g.Support.Respawn)+L(" С"," S"):
                    g.BoardingUnit>0?L("МЕСТО ЗА ВАМИ","SEAT RESERVED"):
                    ready?pod?L("ENTER   /   ВЫЗВАТЬ КАПСУЛУ","ENTER   /   LAUNCH POD"):L("ENTER   /   ВОЗРОДИТЬСЯ","ENTER   /   DEPLOY"):L("ВЫБЕРИТЕ ДОСТУПНУЮ ТОЧКУ","PICK AN AVAILABLE SPAWN"),24,ready?bg:soft);
            }
            else DrawCommandPanel(g,shapes,labels);
        }
        var size=g.Strength(h.East);
        int band=field.Tree?-398:-380;
        Box(-772,band-11,1544,39,card);Box(-772,band-11,5,39,Banner.Color(h.East));
        T(-749,band,L("МАТЧ  ","MATCH  ")+g.MatchClock(),18,ink);
        T(-567,band,L("ОТРЯД  ","TEAM  ")+size.Count+" / "+size.Limit,18,cold);
        T(-350,band,L("Пешком  ","On foot  ")+size.Foot,17);
        T(-186,band,L("Пилоты  ","Pilots  ")+size.Pilots,17,blue);
        T(-36,band,(h.East?L("Ремонт  ","Repair  "):L("Ранены  ","Wounded  "))+size.Wounded,17,gold);
        T(128,band,L("Высадка  ","Deploy  ")+size.Returning,17,soft);
        T(355,band,L("TAB   Состав","TAB   Roster"),17,cold);
        if(!field.Tree&&!field.Direct&&field.Build==0)T(590,band,L("R   Отряд","R   Squad"),17,cold);
        T(-742,-435,g.Notice,17,gold);
        T(483,-435,field.Tree?L("0 / Esc   Назад","0 / Esc   Back"):g.Dead?field.Direct||field.Build!=0?L("M   Высадка","M   Deploy"):L("M   Место падения","M   Back to field"):L("M / Esc   Назад","M / Esc   Back"),17);
        if(g.Fps>0)T(645,427,g.Fps+" FPS",16,g.Fps<30?hot:cold);
        V tip=front.Pointer;
        if(field.BoxStart is {} startPoint)SelectionBox(shapes,startPoint,tip);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=lines};
    }
}
