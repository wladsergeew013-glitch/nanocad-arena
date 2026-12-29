namespace CadDustLab;
internal static class WorkshopScreen
{
    private const int bg=0x08131F,card=0x112637,ink=0xF2F9FF,soft=0xA6BBD0,mint=0x62F1D4,gold=0xFFCE76,red=0xFF8869,blue=0x86C8FF;
    private const int FactoryY=-111,FactoryW=408,FactoryH=48;
    private static int FactoryX(int line)=>-742+417*line;
    internal static string FactoryJob(FactoryLineView line,bool east,UiLanguage lang)
    {
        if(line.ActiveUnit>0)return Combat.ChassisName(line.ActiveUnit,east,lang)+" #"+line.VehicleId;
        return line.Unit>0?Combat.ChassisName(line.Unit,east,lang):"";
    }
    internal static int Hit(V p,int unit,int slot,bool built,bool pending,bool east=false)
    {
        bool At(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(At(-772,318,158,44))return 'V';
        if(At(-742,263,240,44))return 'N';
        if(At(-496,263,274,44))return 'I';
        if(At(-215,263,297,44))return 'F';
        if(At(FactoryX(0),FactoryY,FactoryW,FactoryH))return 'U';
        if(At(FactoryX(1),FactoryY,FactoryW,FactoryH))return 'O';
        if(At(-749,44,55,80))return 37;
        if(At(37,44,54,80))return 39;
        var slots=Rig.Sockets(unit,east);
        double w=847.0/slots.Length;
        for(int i=0;i<slots.Length;i++)if(At(-749+i*w,-222,w-8,84))return '1'+i;
        for(int i=0;i<Rig.Count(slot);i++)if(At(145,164-84*i,607,73))return 100+i;
        if(At(145,-413,607,70))return 13;
        if(At(-749,-413,840,70))return pending?0:'B';
        if(pending||built)return At(-178,-288,269,49)?pending?'F':'R':0;
        if(At(-749,-288,251,49))return 'Q';
        if(At(-487,-288,298,49))return 'Z';
        if(At(-178,-288,269,49))return 'G';
        return 0;
    }
    internal static Frame Draw(CombatSnapshot g,WorkshopView w)
    {
        var shapes=new List<ScreenPolygon>(768);
        var text=new List<ScreenLabel>(62);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double width,double height,int c)=>PortHud.Box(shapes,x,y,width,height,c);
        void T(double x,double y,string value,double size=17,int color=ink)=>text.Add(new(new(x,y,90),value,size,color));
        void Poly(int c,params V[] points)=>shapes.Add(new(points,c));
        void Line(V a,V b,double width,int c)
        {
            V d=b-a;if(d.Length<.001)return;
            V h=new V(-d.Y,d.X,0).Unit*(width*.5);
            Poly(c,a+h,b+h,b-h,a-h);
        }
        void FrameCorner(double x,double y,double off,double h,int c)
        {
            Line(new(x,y,0),new(x+off,y,0),2,c);
            Line(new(x,y,0),new(x,y+h,0),2,c);
        }
        var plan=g.Plan!;
        var head=g.Economy.Home;
        var lang=g.Language;
        bool east=head.East,auto=Tech.Uncrewed(east,head.Mask);
        int unit=w.Unit,slot=w.Slot,accent=Banner.Color(east);
        bool arms=Rig.Bastion(unit,east);
        int copies=(head.Unit==unit?1:0)+g.OtherVehicles.Count(b=>b.Unit==unit&&b.East==east);
        int ordered=plan.Queue.Count(t=>t.Unit==unit);
        var deployed=plan.EditedId==0?default:head.VehicleId==plan.EditedId?head:
            g.OtherVehicles.FirstOrDefault(b=>b.VehicleId==plan.EditedId&&b.East==east);
        bool built=deployed.Unit!=0;
        bool waiting=built&&plan.Factories.Any(f=>f.VehicleId==deployed.VehicleId&&f.Waiting);
        var slots=Rig.Sockets(unit,east);
        var tip=g.Front.Pointer;
        var offer=w.Offer;
        bool pending=offer.Action==WorkshopAction.Pending;
        int hover=Hit(tip,unit,slot,built,pending,east);
        var next=w.Current.With(slot,w.Preview);
        int selected=Array.IndexOf(slots,slot);
        string title=Combat.ChassisName(unit,east,lang).ToUpperInvariant();
        R(-800,-450,1600,900,bg);
        R(-772,318,158,44,hover=='V'?0x2F516C:card);
        T(-754,331,L("<   Парк   V","<   Fleet  V"),18,mint);
        T(-595,332,title,Math.Min(18,156d/title.Length),accent);
        // A live projected vehicle with model-space callouts. The selected
        // socket is turned towards the viewer before applying manual rotation.
        R(-749,-118,840,435,0x0C2030);
        for(int j=0;j<4;j++)
        {
            double spread=144+60*j;
            V Ring(int i)=>new(-330+spread*Math.Cos(i*Math.Tau/64),-2+spread*.139*Math.Sin(i*Math.Tau/64),0);
            for(int i=0;i<64;i++)
                if(j<3||i%4!=3)Line(Ring(i),Ring(i+1),j==2?2:1,j==2?0x305368:0x1C394C);
        }
        for(int j=-7;j<=7;j++)R(-327+40*j,292,2,j%3==0?11:5,0x31546B);
        FrameCorner(-747,315,28,-24,accent);FrameCorner(89,315,-28,-24,accent);
        FrameCorner(-747,-116,28,24,0x49708A);FrameCorner(89,-116,-28,24,0x49708A);
        double angle=(slot==1?2.54:.60)+w.Angle;
        double tilt=unit==3&&slot is 0 or 1 or 2?-.37:slot==3?.56:unit==4&&!east?.24:.35;
        V eye=new(Math.Sin(angle)*Math.Cos(tilt),-Math.Cos(angle)*Math.Cos(tilt),Math.Sin(tilt));
        V side=new(Math.Cos(angle),Math.Sin(angle),0),up=eye.Cross(side);
        var mesh=WorldArt.Vehicle(eye*450,east,unit,default,0,0,0,equipment:next);
        double minX=double.MaxValue,maxX=double.MinValue,minY=double.MaxValue,maxY=double.MinValue;
        foreach(var face in mesh)foreach(var p in face.Points)
        {
            double x=p.Dot(side),y=p.Dot(up);
            minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
        }
        double scale=Math.Min(644/Math.Max(1,maxX-minX),277/Math.Max(1,maxY-minY));
        V Project(V p)=>new(-329+(p.Dot(side)-(minX+maxX)*.5)*scale,116+(p.Dot(up)-(minY+maxY)*.5)*scale,0);
        foreach(var face in mesh)shapes.Add(new(face.Points.Select(Project).ToArray(),face.Color));
        V marker=Project(Hardpoint.Center(unit,east,slot,next.Main.Kind));
        bool pointLeft=marker.X<=-337;
        double pin=pointLeft?-669:9;
        V joint=new(pin,Math.Clamp(marker.Y+54,85,231),0);
        Line(marker,joint,2,mint);
        R(joint.X-19,joint.Y-16,38,32,mint);
        T(joint.X-11,joint.Y-7,"0"+(selected+1),17,bg);
        for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2)FrameCorner(marker.X+15*k,marker.Y+15*j,-8*k,-8*j,mint);
        R(marker.X-3,marker.Y-3,6,6,mint);
        void Turn(double x,int sign,int key)
        {
            int c=hover==key?gold:soft;
            R(x,44,54,80,hover==key?0x28455D:card);
            Line(new(x+27+sign*7,98,0),new(x+27-sign*7,84,0),3,c);
            Line(new(x+27-sign*7,84,0),new(x+27+sign*7,70,0),3,c);
        }
        Turn(-749,1,37);Turn(37,-1,39);
        void FleetButton(int x,int width,char code,string caption,bool selectedNow,bool enabled,int color)
        {
            bool over=hover==code&&enabled;
            R(x,263,width,44,over?0x30516B:selectedNow?0x1B4248:card);
            if(selectedNow)R(x,263,width,3,color);
            T(x+11,279,caption,16,over?gold:selectedNow?color:enabled?ink:soft);
        }
        FleetButton(-742,240,'N',L("N   Новый корпус","N   New hull"),!built,true,mint);
        string live=L("На поле  ","Active  ")+copies;
        FleetButton(-496,274,'I',copies==0?live:"I   "+live+(built?"    #"+deployed.VehicleId:""),built,copies>0,mint);
        bool assigned=built&&plan.SeatId==deployed.VehicleId;
        string capacity=unit==3?L("Авиация   ","Air   ")+g.Limits.Air+" / "+g.Limits.AirMax:
            L("Земля   ","Ground   ")+g.Limits.Ground+" / "+g.Limits.GroundMax;
        string undo=assigned?L("F   Снять бронь","F   Cancel seat"):ordered>0?
            L("В очереди  ","Queued  ")+ordered+L("    F   Снять 1","    F   Undo 1"):capacity;
        FleetButton(-215,297,'F',undo,assigned||ordered>0,assigned||ordered>0,gold);
        R(-742,-59,825,33,0x0C2030);
        T(-729,-49,L("КОРПУС   ","HULL   ")+(built?deployed.Hull:Combat.HullCapacity(unit))+" HP",15,soft);
        T(-111,-49,L("СКОРОСТЬ  ","SPEED  ")+Math.Round(Combat.MaxVelocity(unit)*w.Current.Speed),15,soft);
        T(-514,-49,L("БЕСПЛАТНЫЙ ВЫПУСК   ·   ВНЕ ЛИМИТА","FREE PRODUCTION   ·   EXTRA SLOT"),15,mint);
        bool unlocked=Tech.Has(head.Mask,Tech.FactoryReserve);
        void Factory(int index,char key)
        {
            var line=plan.Factories.ElementAtOrDefault(index);
            bool live=line.ActiveUnit>0,claim=line.ActiveUnit==unit,chosen=line.Unit==unit;
            bool select=claim&&line.VehicleId!=deployed.VehicleId;
            int x=FactoryX(index);
            bool over=hover==key;
            string job=FactoryJob(line,east,lang);
            string state=line.State??(unlocked?L("Выбор","Select"):"M → 5");
            string label=L("ЗАВОД ","FACTORY ")+(index==0?"I":"II")+(job.Length>0?"   "+job:"");
            string action=!unlocked?L("Исследуйте «Заводской резерв»","Research Factory Reserve"):
                select?L("Выбрать   →   B  сесть","Select   →   B  board"):
                claim||chosen?L("Обновить заказ","Update order"):
                L("Назначить ","Assign ")+title;
            if(live&&line.Unit>0&&line.Unit!=line.ActiveUnit)
                action+=L("   ·   Далее ","   ·   Next ")+Combat.ChassisName(line.Unit,east,lang);
            int c=over?gold:claim?mint:!unlocked?soft:chosen?gold:blue;
            R(x,FactoryY,FactoryW,FactoryH,over?0x2F516C:claim?0x184147:card);
            R(x+6,FactoryY+6,36,36,c);
            T(x+16,FactoryY+16,key.ToString(),20,bg);
            T(x+55,FactoryY+27,label,Math.Min(15,286d/label.Length),ink);
            T(x+267,FactoryY+27,state,Math.Min(15,188d/Math.Max(1,state.Length)),live?mint:gold);
            T(x+55,FactoryY+6,action,Math.Min(15,505d/action.Length),c);
            if(over)
            {
                string hint=!unlocked?L("M → 5   Исследуйте «Заводской резерв» за ","M → 5   Research Factory Reserve for ")+
                    Tech.Price(Tech.FactoryReserve)+L(" ОИ. Каждый завод даёт одну бесплатную машину."," RP. Each factory supplies one free vehicle."):
                    select?L("Выберите машину и нажмите B для посадки. Следующий заказ сохранится.","Select the vehicle and press B to board. The next order stays in place."):
                    live?L("Завод применит выбранную модель и оснащение после потери текущей машины.","The factory will use this model and loadout after the current vehicle is lost."):
                    L("Завод бесплатно выпустит эту модель с выбранными модулями.","The factory will build this model with the fitted modules for free.");
                if(unlocked)hint+=L("   У каждого завода отдельное место сверх лимита.","   Each factory has its own slot outside the fleet limit.");
                text[^1]=text[^1] with{Tooltip=hint};
            }
        }
        Factory(0,'U');Factory(1,'O');
        double step=847d/slots.Length;
        for(int i=0;i<slots.Length;i++)
        {
            int s=slots[i];bool on=slot==s;
            var part=w.Current.At(s);
            double x=-749+step*i;
            R(x,-222,step-8,84,on?0x234855:hover=='1'+i?0x243E56:card);
            if(on)R(x,-141,step-8,4,mint);
            T(x+11,-173,(i+1)+"  "+Rig.Socket(s,unit,east,lang),16,on?mint:ink);
            string label=Rig.Name(s,part.Kind,unit,lang,east);
            if(part.Grade>1)label+=" "+Rig.Roman(part.Grade);
            double size=Math.Min(14,(step-26)/(.68*label.Length));
            T(x+11,-205,label,size,soft);
        }
        bool blocked=offer.Action==WorkshopAction.Blocked;
        bool queued=offer.Action==WorkshopAction.Queue;
        if(pending||built)
        {
            string crew=pending?offer.Detail:waiting?L("Заводской резерв   /   Готова к посадке","Factory reserve   /   Ready to board"):deployed.Autonomous?deployed.Recalled?L("Отозвана на завод","Recalled to factory"):L("Автопилот   /   без экипажа","Autopilot   /   unmanned"):deployed.PilotId<0?L("Вы в кабине","You're driving"):
                deployed.PilotId>0?L("Пилот #","Pilot #")+deployed.PilotId:
                deployed.BoardingId>0?L("Идёт боец #","Boarding #")+deployed.BoardingId:
                deployed.Reserve>0?L("Резерв  ","Hold  ")+Math.Ceiling(deployed.Reserve)+L(" с"," s"):L("Свободное место","Empty seat");
            R(-749,-288,560,49,card);
            T(-732,-271,crew,17,pending?gold:mint);
            if(pending||head.VehicleId==deployed.VehicleId&&deployed.PilotId>=0)
            {
                bool release=deployed.PilotId>0||deployed.BoardingId>0;
                R(-178,-288,269,49,hover is 'F' or 'R'?0x394659:card);
                T(-160,-271,pending?L("F   Отменить","F   Cancel"):auto?deployed.Recalled||waiting?L("R   В бой","R   Resume"):L("R   На завод","R   Recall"):release?L("R   Снять пилота","R   Release pilot"):L("R   Назначить бота","R   Call pilot"),17,pending?red:soft);
            }
        }
        else
        {
            void Seat(int x,int width,char key,string caption,Delivery d)
            {
                bool on=plan.Next==d;
                R(x,-288,width,49,on?0x1B494A:hover==key?0x29495F:card);
                if(on)R(x,-288,width,3,mint);
                T(x+16,-271,key+"   "+caption,17,on?mint:soft);
            }
            Seat(-749,251,'Q',L("Мне","Me"),Delivery.Player);
            Seat(-487,298,'Z',auto?L("Автопилот","Autopilot"):L("Пилот-бот","Bot pilot"),Delivery.Crew);
            Seat(-178,269,'G',L("Резерв 30 с","Hold 30 s"),Delivery.Reserve);
        }
        string why=pending?built?L("Отмена освободит место. Машина останется на поле","Cancellation releases the seat and keeps the vehicle"):
                offer.QueueHint:
            built&&!blocked?L("На заводе   /   Без повторной оплаты","At the factory   /   No extra charge"):
            offer.Detail.Length>0?offer.Detail:g.Field.Airdrop?L("Сброс по метке   /   3 с","Drop at marker   /   3 s"):
            L("Завод готов   /   Установленные модули включены","Factory ready   /   Includes fitted modules");
        T(-747,-322,why,16,blocked?red:queued?gold:soft);
        string bottom=pending?built?L("Посадка назначена","Boarding scheduled"):L("Оплата при выпуске","Pay on production"):
            blocked?built?L("Посадка недоступна","Cannot board"):L("Выпуск недоступен","Cannot build"):
            built?offer.Detail:queued?plan.Next==Delivery.Player?L("В очередь с посадкой","Queue and board"):
                plan.Next==Delivery.Crew?auto?L("В очередь с автопилотом","Queue with autopilot"):L("В очередь для бота","Queue for bot"):L("В очередь в резерв","Queue for reserve"):
            plan.Next==Delivery.Player?L("Создать и сесть","Build and board"):
                plan.Next==Delivery.Crew?auto?L("Создать с автопилотом","Build with autopilot"):L("Создать для бота","Build for bot"):L("Создать в резерв","Build for reserve");
        int paint=pending?gold:blocked?soft:bg;
        R(-749,-413,840,70,pending||blocked?card:hover=='B'?0xA1FFED:queued?gold:mint);
        T(-729,-386,(pending||blocked?"":"B   ")+bottom,21,paint);
        if(!built)
        {
            R(-232,-397,184,42,card);
            Resources.Price(g,shapes,text,-214,-384,Combat.Prices[unit+6],Combat.Energy[unit+6],size:18);
        }
        // A preview never changes the fitted chassis. The hull is paid separately.
        R(145,260,607,57,0x183246);
        T(163,280,"0"+(selected+1)+"   /   "+Rig.Socket(slot,unit,east,lang).ToUpperInvariant(),20,mint);
        T(541,280,arms&&slot!=4?slot==1?L("1   /   ПКМ","1   /   RMB"):L("2   /   ЛКМ","2   /   LMB"):slot switch{
            0=>L("1   /   ЛКМ","1   /   LMB"),1=>L("2   /   СКМ","2   /   MMB"),
            2=>L("3   /   ПКМ","3   /   RMB"),3=>L("4   /   X + ЛКМ","4   /   X + LMB"),
            _=>L("ЗАЩИТА","DEFENSE")},15,soft);
        void Icon(int kind,double x,double y,int c)
        {
            void B(int a,int b,int ww,int hh,int color)=>R(x+a,y+b,ww,hh,color);
            if(slot==4)
            {
                for(int k=0;k<(kind==2?3:1);k++)
                {
                    double dx=k*8;
                    Poly(k==0?c:0x507684,new(x-20+dx,y+20,0),new(x+10+dx,y+20,0),
                        new(x+4+dx,y-4,0),new(x-17+dx,y-21,0),new(x-27+dx,y-6,0));
                }
                if(kind==1){B(-12,-6,16,4,bg);B(-9,3,16,4,bg);}
                return;
            }
            if(arms&&slot!=4&&kind==0)
            {
                for(int j=0;j<4;j++)B(-19+j*10,1,8,j==0?13:16,c);
                B(-19,-11,38,10,c);B(-12,-19,25,6,c);B(-24,-8,6,13,c);return;
            }
            if(slot!=0&&kind==0){B(-17,-2,34,4,soft);B(-2,-17,4,34,soft);return;}
            B(-23,-14,22,28,0x4C657C);B(-13,-12,18,24,c);B(-19,-20,26,6,soft);
            if(kind==1){B(-24,-4,52,9,c);B(13,-9,10,19,ink);B(-26,-13,15,27,soft);}
            else if(kind==2){B(-10,-2,47,4,c);B(0,4,30,5,ink);B(0,-9,30,5,ink);}
            else if(kind==3){B(-22,-9,46,22,c);B(23,-7,4,16,soft);B(-10,14,23,4,ink);B(-6,9,4,5,ink);}
            else{B(-3,4,31,5,ink);B(-3,-8,31,5,ink);}
        }
        for(int i=0;i<w.Prices.Length;i++)
        {
            bool on=i==w.Choice,installed=w.Current.At(slot).Kind==i;
            int y=164-i*84;
            int c=slot==4?i==1?mint:i==2?gold:blue:i==1?gold:i==2?0xC4A3FF:i==3?blue:mint;
            R(145,y,607,73,on?0x1C414F:hover==100+i?0x213E54:card);
            if(on)R(145,y,5,76,mint);
            R(159,y+7,80,62,bg);
            Icon(i,198,y+38,c);
            bool empty=i==0&&slot!=0&&(!arms||slot==4);
            T(255,y+44,Rig.Name(slot,i,unit,lang,east)+(empty?"":"  "+Rig.Roman(w.Grades[i])),20,on?mint:ink);
            string hint=slot==4?i switch{1=>L("Манёвренность ценой защиты","Faster, less protection"),2=>L("Поглощение урона","Damage absorption"),_=>L("Штатная скорость","Base speed")}:
                i switch{1=>L("Против пехоты","Light targets"),2=>L("Против техники","Armor"),3=>L("Только воздушные цели","Air targets only"),
                    _=>slot==0?L("Универсальный","General purpose"):L("Отключить установку","Remove module")};
            if(arms&&slot!=4)hint=i switch{
                0=>L("Ближний бой   ·   удар по дуге","Melee   ·   close sweep"),
                1=>L("Пехота и лёгкая техника","Infantry and light vehicles"),
                2=>L("Разрывной снаряд   ·   70 м","Explosive shell   ·   70 m"),_=>hint};
            int sample=slot==0?GalleryMesh.Sample(unit,east,i):-1;
            if(slot==0&&(unit==2||unit==4&&east)&&i!=3)
        {
            var rig=w.Current.With(0,new(i,w.Grades[i]));
            hint=(rig.Reach/36)+L(" м   ·   радиус "," m   ·   radius ")+(rig.Radius(unit)/36).ToString("0.#")+
                        L(" м   ·   урон "," m   ·   damage ")+(int)Math.Round(rig.Splash(unit));
        }
        else if(sample>=0)hint=GalleryMesh.Name(sample)+"   /   "+hint;
            T(255,y+15,hint,15,soft);
            T(586,y+30,installed?L("УСТАНОВЛЕНО","FITTED"):L("БЕСПЛАТНО","FREE"),16,installed?mint:soft);
        }
        if(slot==4)
        {
            string tag=Balance.Chassis(unit) switch{Plating.Tank=>L("Тяжёлое шасси","Heavy chassis"),
                Plating.Flyer=>L("Воздушное шасси","Flight chassis"),_=>L("Лёгкое шасси","Light chassis")};
            T(160,-36,tag,17,blue);
            T(425,-36,L("Модификатор входящего урона","Incoming damage modifier"),15,soft);
        }
        R(145,-286,607,210,0x0C2030);
        T(163,-104,L("ХАРАКТЕРИСТИКИ","PERFORMANCE"),15,soft);
        T(436,-104,L("СЕЙЧАС","NOW"),15,soft);
        T(602,-104,L("ПОСЛЕ","PREVIEW"),15,mint);
        void Stat(int i,string title,double a,double b,bool lower=false,string unitLabel="",int digits=0)
        {
            double y=-144-i*38;
            string Value(double n)=>Math.Round(n,digits).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+unitLabel;
            bool same=Math.Abs(a-b)<.00001;
            T(163,y,title,16,ink);T(436,y,Value(a),17,soft);T(603,y,Value(b),17,same?ink:b>a!=lower?mint:red);
            if(!same){T(554,y,">",17,soft);R(733,y,4,14,b>a!=lower?mint:red);}
        }
        var prior=w.Current;
        if(slot==4)
        {
            Stat(0,L("Поглощение урона","Absorption"),prior.Guard*100,next.Guard*100,false,"%");
            Stat(1,L("Скорость без ускорения","Top speed"),Combat.MaxVelocity(unit)*prior.Speed,Combat.MaxVelocity(unit)*next.Speed);
            Stat(2,L("Урон из 100","Damage per 100"),100*(1-prior.Guard),100*(1-next.Guard),true);
            Stat(3,L("Запас прочности","Effective hull"),Combat.HullCapacity(unit)/(1-prior.Guard),Combat.HullCapacity(unit)/(1-next.Guard));
        }
        else
        {
            double Power(Rig r)=>arms?Rig.ArmDamage(r.At(slot)):slot==0?r.Impact(unit):Rig.Pulse(r.At(slot));
            double Cycle(Rig r)=>arms?Rig.ArmCycle(r.At(slot)):slot==0?r.Cycle(unit):Rig.Interval(r.At(slot),unit);
            double Value(Rig r,Plating target)
            {
                int k=r.At(slot).Kind;
                if(arms&&k==0)return target==Plating.Flyer?0:Power(r)*(target==Plating.Tank?.77:1);
                if(slot==0&&r.Cannon(unit,east)||arms&&k==2)
                    return target==Plating.Tank?Power(r)*(k==2?1.35:k==1?.56:1):Math.Max(Power(r),r.Splash(unit))*Balance.Factor(DamageType.Standard,target);
                if(slot!=0&&(k==2&&target!=Plating.Tank))return 0;
                return Power(r)*(slot==0?r.MainFactor(unit,target):Balance.Factor(Rig.Effect(k),target));
            }
            Stat(0,slot==0?L("Урон игрока за выстрел","Pilot damage"):L("Урон за выстрел","Pulse damage"),Power(prior),Power(next),false,"",1);
            Stat(1,L("Интервал","Cycle"),Cycle(prior),Cycle(next),true,L(" с"," s"),2);
            Stat(2,L("По лёгкой пехоте","Light infantry"),Value(prior,Plating.Light),Value(next,Plating.Light),false,"",1);
            bool air=unit==3&&slot==0||prior.At(slot).Kind==3||next.At(slot).Kind==3;
            Plating test=air?Plating.Flyer:Plating.Tank;
            Stat(3,air?L("По авиации","Aircraft"):L("По тяжёлой технике","Heavy armor"),Value(prior,test),Value(next,test),false,"",1);
        }
        string caption=w.Locked?L("Установлено","Installed"):L("Установить бесплатно","Fit for free");
        int grade=Tech.ModuleGrade(head.Mask,slot==4);
        int research=Tech.NextModuleTech(grade,slot==4);
        string category=slot==4?L("Броня","Armor"):L("Вооружение","Weapons");
        string feedback=g.Notice.Length>0?g.Notice:category+" "+Rig.Roman(grade)+(research<0?
            L("   ·   Высший уровень","   ·   Top tier"):
            "   →   "+Rig.Roman(grade+1)+L("   ·   Исследуйте «","   ·   Research “")+Tech.Topic(research,east,lang)+L("»","”"));
        if(feedback.Length>55)feedback=feedback[..52]+"...";
        T(145,-321,feedback,15,g.Notice.Length>0?gold:soft);
        int start=w.Locked?card:hover==13?0x466579:0x203D51;
        int color=w.Locked?soft:ink;
        R(145,-413,607,70,start);
        T(164,-385,caption,20,color);
        if(!w.Locked)T(660,-384,"ENTER",15,color);
        CommandScreen.Header(g,shapes,text);
        Poly(bg,tip+new V(-2,3,0),tip+new V(7,-28,0),tip+new V(14,-15,0),tip+new V(28,-11,0));
        Poly(ink,tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0));
        return new(shapes,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
