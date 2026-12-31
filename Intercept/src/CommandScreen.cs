namespace CadDustLab;
internal static partial class CommandScreen
{
    private const int bg=0x091521,card=0x132637,raised=0x1C3347,hot=0xFF8859,cold=0x5FF3D4,gold=0xFFDA76,ink=0xEFF7FF,soft=0xA7BECF,blue=0x58B7FF;
    internal static V MapPoint(V v)=>default(TacticalView).Plot(v);
    internal static V VehiclePoint(BaseView b,Sector[] flags)=>default(TacticalView).Vehicle(b,flags);
    internal static V WorldPoint(V p)=>default(TacticalView).At(p);
    internal static bool OnMap(V p)=>TacticalView.Contains(p);
    internal static bool CruiserButton(V p)=>p.X>=-268&&p.X<=-4&&p.Y>=238&&p.Y<274;
    internal static Frame Render(PlanDrawing plan,CombatSnapshot g,DisplayProjection? display=null)
    {
        if(g.Fund is {} fund)return FundScreen.Draw(g,fund);
        if(g.Field.Garage)return Hangar.Draw(g);
        if(g.Field.Inventory is {} pack)return PackScreen.Draw(g,pack);
        var field=g.Field;var h=g.Economy.Home;var front=g.Front;
        // The coastal plan draws more geometry before cropping. Size for a
        // typical frame without sharing mutable lists between render workers.
        var shapes=display?.Faces??new List<ScreenPolygon>(field.Tree?1152:plan.Terrain.Coast==null?1728:2304);
        var labels=new List<ScreenLabel>(144);var lines=new List<ScreenStroke>();
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=19,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        Box(-800,-450,1600,900,bg);
        string detail=field.Tree?"":OutputHint(g);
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
            DrawResearch(g,shapes,labels,desc);
        }
        else
        {
            var view=field.View;
            if(view.Expanded)MapMargins(g,shapes,labels);
            else
            {
                Box(-774,-337,808,625,card);
                DistanceScale(g,shapes,labels);
            }
            V Project(V world)=>view.Plot(world);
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
                if(yard.Hull>0)
                {
                    bool known=yard.Owner==(h.East?-1:1)||g.Seen(yard.Point);
                    double fraction=known?(double)yard.Hull/Combat.ExtractorHull:1;
                    Box(p.X-15,p.Y-12,30,3,raised);
                    Box(p.X-15,p.Y-12,30*fraction,3,fraction<.46?hot:tone);
                }
                else if(yard.Wrecked)
                {
                    Box(p.X-15,p.Y-12,10,3,hot);
                    Box(p.X+5,p.Y-12,10,3,hot);
                }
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
                    var supplyPos=MapIcons.StockPosition(shapes,crate.Ground,crate.Health,g.Sectors,Project,false,view);
                    MapIcons.Stock(shapes,supplyPos,crate,g.Time,8.5);
                    Box(supplyPos.X-12,supplyPos.Y-17,24,5,bg);
                    Box(supplyPos.X-11,supplyPos.Y-16,crate.Launcher?22:5.5*crate.Uses,3,crate.Launcher?0x7CE3FF:crate.Health?0xFF7667:gold);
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
                if((center-p).Length>1)DraftGeometry.AddLine(shapes,center,p,soft,2);
                bool hovered=view.Inside(front.Pointer)&&view.Inside(p)&&(front.Pointer-p).Length<=18;
                MapIcons.Vehicle(shapes,p,14.4,b.Unit,Banner.Color(b.East),b.Vacant,
                    hovered||ours&&(b.VehicleId==h.VehicleId&&g.Drive.Active||field.Direct&&b.PilotId>0&&field.Chosen(b.PilotId)));
                if(hovered)
                {
                    string pilot=b.Autonomous?b.Recalled?L("Отозвана","Recalled"):L("Автопилот","Autopilot"):ours&&g.BoardingVehicle>0&&g.BoardingVehicle==b.VehicleId?L("Ваше место","Your seat"):b.BoardingId!=0?L("Идёт #","On way #")+b.BoardingId:b.PilotId==0?L("Без пилота","Empty"):b.PilotId<0?L("Вы","You"):L("Пилот #","Pilot #")+b.PilotId;
                    var order=ours&&b.Progress is TravelState.Support or TravelState.FallBack or TravelState.Repair
                        ?"  /  "+DriverView.Status(b.Progress,g.Language):"";
                    vehicleInfo=Combat.ChassisName(b.Unit,b.East,g.Language)+(ours?" #"+b.VehicleId:"")+"  /  "+b.Hull+" HP  /  "+pilot+order+
                        (b.Unit==3?L("  /  Высота ","  /  Alt ")+Math.Max(0,Math.Round((b.Position.Z-64)/36))+L(" м"," m"):"");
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
            if(!deployment&&!view.Inside(front.Pointer))
            {
                var p=Project(field.Cursor);
                Box(p.X-5,p.Y-5,10,10,gold);Box(p.X-3,p.Y-3,6,6,bg);
            }
            foreach(var actor in g.Actors)
                if(actor.Aid.Open&&actor.IsCt==h.East)AidHud.OnMap(shapes,labels,actor,AidMarker(g,shapes,Project(actor.Eye)),false);
            if(field.Build==Combat.OfficePage)
            {
                CampusOnMap(g,shapes,labels,h);
                CampusOnMap(g,shapes,labels,g.Economy.Rival);
            }
            if(g.Rescue is {Medic:>0} link&&g.Dead)
            {
                foreach(var bot in g.Actors)if(bot.Id==link.Medic)
                {
                    var p=field.UnitIcon(bot.Id,bot.Eye);
                    MapIcons.Signal(shapes,p,19,cold,g.Time);
                    MapIcons.Care(shapes,p,11,h.East,cold);
                    break;
                }
            }
            // The site badge stays above small icons, but below the selection,
            // order and deployment brackets.
            foreach(var siteMark in g.Sectors)
            {
                var at=Project(siteMark.Center);
                SitePin(shapes,labels,siteMark,at.X,at.Y,15,PlanDrawing.SectorColor(siteMark,h.East));
                MapIcons.Capture(shapes,at,siteMark,g,15);
            }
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
            if(view.Expanded)
            {
                MapOrderMarks(g,shapes);
                int hover=MarginFlag(view,front.Pointer);
                if(hover>=0)Bracket(shapes,Project(g.Sectors[hover].Center),22,ink);
            }
            else if(deployment&&SpawnHit(front.Pointer,h.East) is >=1 and <=4 and var overPoint)
                Bracket(shapes,Project(g.Sectors[Sector.SpawnSite(overPoint)].Center),22,ink);
            MarkPriority(g,shapes);
            StrikeScreen.Incoming(shapes,g,view);
            MapCrop.Apply(shapes,start,labels,firstText,view);
            if(view.Expanded)
            {
                string hover=vehicleInfo??Inspect(plan.Terrain,g,out _);
                if(detail.Length==0&&g.Notice.Length==0)detail=hover.Length>0?hover:ExpandedHint(g);
            }
            else
            {
                Box(-742,248,13,13,hot);T(-720,248,L("Доминион","Dominion"),15,hot);
                Box(-641,248,13,13,cold);T(-619,248,L("Коллектив","Collective"),15,cold);
                string status=Inspect(plan.Terrain,g,out int statusColor);
                if(field.Build==0&&g.Cruiser is {} ship&&ship.Commandable(h.East?-1:1,g.Time))
                {
                    string legend=vehicleInfo??status;
                    if(legend.Length is >0 and <=27)T(-503,248,legend,14,vehicleInfo==null?statusColor:ink);
                    else T(-503,248,ship.Hull+" HP   /   "+Math.Ceiling(ship.Remaining(g.Time))+L(" с"," s"),16,cold);
                    Box(-268,238,264,36,CruiserButton(front.Pointer)?0x33716B:0x1B474D);
                    MapIcons.Cruiser(shapes,new(-247,256,0),11,h.East,cold);
                    T(-226,248,L("K    Курс крейсера","K    Set cruiser course"),16,cold);
                }
                else if(vehicleInfo!=null)T(-503,248,vehicleInfo,Math.Min(15,740d/vehicleInfo.Length),ink);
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
                    string hint=field.Targeting.Action=='0'?L("ЛКМ  Подтвердить    ПКМ  Отмена","LMB  Confirm    RMB  Cancel"):
                        field.Build==Combat.OfficePage?L("Л   Лаборатория     З   Завод","L   Laboratory     F   Factory"):
                        field.Build==9?L("Укажите М, остов или постройку","Pick a yard, wreck or wall"):
                        field.Build>0?g.Blueprint.CanCancel?L("Заказ принят. Пунктир ведёт к стройке","Ordered. Dashes mark the work site"):
                        field.Build==6?L("Башня на своей базе","Tower at allied base"):
                        field.Build==3?L("Выберите энергоузел E","Select an E node"):L("Выберите свой флаг","Select an allied flag"):deployment?
                        !h.East&&front.Selected==5?L("ЛКМ  Метка   ПКМ  Снять","LMB  Pin   RMB  Unpin"):L("Место высадки","Deployment area"):L("ЛКМ  Выбор    /    ПКМ  Приказ","LMB  Select    /    RMB  Order");
                    T(-740,218,hint,15,cold);
                    if(view.Level>0)T(-353,218,L("Пробел + ЛКМ  Сдвиг","Space + LMB  Pan"),15,soft);
                }
                if(!field.Direct&&field.Targeting.Action=='0')TargetStrip(g,shapes,labels);
                else if(!field.Direct)ActionRow(g,shapes,labels);
                Box(58,-337,716,625,card);
                if(field.Build==Combat.OfficePage)DrawOffice(g,shapes,labels);
                else if(field.Build>0)BuildPanel.Draw(g,shapes,labels);
                else if(field.Direct)DrawSquad(g,shapes,labels);
                else if(g.Dead)
                {
                    DrawDeployment(g,shapes,labels);
                }
                else DrawCommandPanel(g,shapes,labels);
            }
        }
        if(!field.View.Expanded)StrengthBar(g,shapes,labels);
        string note=detail.Length>0?detail:g.Notice;
        if(note.Length>0)T(-742,-435,note,Math.Min(17,1820d/note.Length),gold);
        T(483,-435,field.Targeting.Active?L("Esc   Отмена","Esc   Cancel"):field.Tree?L("0 / Esc   Назад","0 / Esc   Back"):g.Dead?field.Direct||field.Build!=0?L("M   Высадка","M   Deploy"):L("M   Место падения","M   Back to field"):L("M / Esc   Назад","M / Esc   Back"),17);
        Header(g,shapes,labels);
        V tip=front.Pointer;
        if(field.BoxStart is {} startPoint)SelectionBox(shapes,startPoint,tip,field.View);
        if(field.Targeting.Action!=0&&field.View.Inside(tip))TargetCross(g,shapes);
        else shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=lines,CaptionPage=(CurrentDesk(g),g.Language)};
    }
}
