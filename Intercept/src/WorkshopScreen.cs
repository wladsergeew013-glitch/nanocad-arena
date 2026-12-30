namespace CadDustLab;
internal static partial class WorkshopScreen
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
        for(int i=0;i<Rig.Count(slot);i++)if(At(145,164-80*i,607,73))return 100+i;
        if(At(145,-413,607,70))return 13;
        if(At(-749,-413,840,70))return pending?0:'B';
        if(pending||built)return At(-178,-288,269,49)?pending?'F':'R':0;
        if(At(-749,-288,251,49))return 'Q';
        if(At(-487,-288,298,49))return 'Z';
        if(At(-178,-288,269,49))return 'G';
        return 0;
    }
    // Pilot at full damage, direct contact against an unmodified target.
    // The target may be a flyer hit by a shell, even without an AA lock.
    internal readonly record struct GunProfile(double Range,double Delay,double Power,int Infantry,double Armor,double Air);
    internal static GunProfile Profile(Rig rig,int unit,int slot,bool east)
    {
        bool arm=Rig.Bastion(unit,east)&&slot is 1 or 2;
        var part=rig.At(slot);int k=part.Kind;
        if(slot==4||slot!=0&&!arm&&k==0)return default;
        double power=arm?Rig.ArmDamage(part):slot==0?rig.Impact(unit):Rig.Pulse(part);
        double delay=arm?Rig.ArmCycle(part):slot==0?rig.Cycle(unit):Rig.Interval(part,unit);
        double reach=arm?k==1?FlightRules.WeaponRange:Rig.ArmRange(k):
            slot!=0?k==1?FlightRules.WeaponRange:Combat.PodReach(k,unit):
            k==3?FlightRules.AntiAir(unit):rig.Cannon(unit,east)?rig.Reach:FlightRules.Primary(unit);
        int shield=0;
        var type=Rig.Effect(k);
        double body=power,armor,air;
        if(arm&&k==0){armor=Rig.FistHull(power);air=0;}
        else if(arm&&k==2||slot==0&&rig.Cannon(unit,east))
        {
            var shell=arm?rig with{Main=part}:rig;
            body=Math.Max(power,shell.Splash(unit));type=DamageType.Standard;
            armor=air=shell.ShellHull(power);
        }
        else if(slot==0){armor=power*rig.MainFactor(unit,Plating.Tank);air=power*rig.MainFactor(unit,Plating.Flyer);}
        else
        {
            armor=power*Balance.Factor(type,Plating.Tank);
            air=k==2?0:power*Balance.Factor(type,Plating.Flyer);
            if(k!=1)body=0;
        }
        return new(reach/36,delay,power,Balance.InfantryHit(body,type,Plating.Light,ref shield),armor,air);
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
        int hover=Action(tip,w,built,east);
        var next=w.Shown;
        int selected=Array.IndexOf(slots,slot);
        int changes=slots.Count(w.Dirty);
        bool hasDraft=changes>0;
        string title=Combat.ChassisName(unit,east,lang).ToUpperInvariant();
        R(-800,-450,1600,900,bg);
        R(-772,318,158,44,hover=='V'?0x2F516C:card);
        T(-754,331,L("<   Парк   V","<   Fleet  V"),18,mint);
        T(-595,332,title,Math.Min(18,156d/title.Length),accent);
        DrawGarage(shapes,text,w,east,lang,hover);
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
        string undo=assigned?L("F   Отменить посадку","F   Cancel seat"):ordered>0?
            L("В очереди  ","Queued  ")+ordered+L("    F   Снять 1","    F   Undo 1"):capacity;
        FleetButton(-215,297,'F',undo,assigned||ordered>0,assigned||ordered>0,gold);
        int strip=InfoBottom(w.Expanded);
        R(-742,strip,825,33,0x0C2030);
        T(-729,strip+10,L("КОРПУС   ","HULL   ")+(built?deployed.Hull:Combat.HullCapacity(unit))+" HP",15,soft);
        string Num(double n,int decimals=1)=>Math.Round(n,decimals).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)
            .Replace('.',lang==UiLanguage.Russian?',':'.');
        T(-104,strip+10,L("ХОД  ","SPEED  ")+Num(Combat.MaxVelocity(unit)*next.Speed/36)+L(" м/с"," m/s"),15,
            w.Current.Speed==next.Speed?soft:w.Current.Speed<next.Speed?mint:red);
        R(-548,strip,166,33,hover=='X'?0x296052:0x173743);
        T(-537,strip+10,w.Expanded?L("X   Свернуть","X   Compact"):L("X   Развернуть","X   Expand"),16,mint);
        T(-365,strip+10,L("Тянуть   /   Колесо ±","Drag   /   Wheel ±"),15,blue);
        if(hover=='X')text[^1]=text[^1] with{Tooltip=L("Меняйте модули в крупном виде. Потяните модель для поворота, колёсиком меняйте масштаб.","Fit modules in close-up. Drag the model to rotate and use the wheel to zoom.")};
        bool unlocked=Tech.Has(head.Mask,Tech.FactoryReserve);
        void Factory(int index,char key)
        {
            var line=plan.Factories.ElementAtOrDefault(index);
            bool live=line.ActiveUnit>0,claim=line.ActiveUnit==unit,chosen=line.Unit==unit;
            bool select=claim&&line.VehicleId!=deployed.VehicleId;
            int x=FactoryX(index);
            bool over=hover==key;
            string job=FactoryJob(line,east,lang);
            string state=line.State??L("Выбор","Select");
            string label=L("ЗАВОД ","FACTORY ")+(index==0?"I":"II")+(job.Length>0?"   "+job:"");
            string action=select?L("Выбрать   →   B  сесть","Select   →   B  board"):
                claim||chosen?L("Обновить заказ","Update order"):
                L("Резерв   /   ","Reserve   /   ")+title;
            if(live&&line.Unit>0&&line.Unit!=line.ActiveUnit)
                action+=L("   ·   Далее ","   ·   Next ")+Combat.ChassisName(line.Unit,east,lang);
            int c=over?gold:claim?mint:chosen?gold:blue;
            R(x,FactoryY,FactoryW,FactoryH,over?0x2F516C:claim?0x184147:card);
            R(x+6,FactoryY+6,36,36,c);
            T(x+16,FactoryY+16,key.ToString(),20,bg);
            T(x+55,FactoryY+27,label,Math.Min(15,286d/label.Length),ink);
            T(x+267,FactoryY+27,state,Math.Min(15,188d/Math.Max(1,state.Length)),live?mint:gold);
            T(x+55,FactoryY+6,action,Math.Min(15,505d/action.Length),c);
            if(over)
            {
                string hint=select?L("Выберите машину и нажмите B для посадки. Следующий заказ сохранится.","Select the vehicle and press B to board. The next order stays in place."):
                    live?L("Завод применит выбранную модель и оснащение после потери текущей машины.","The factory will use this model and loadout after the current vehicle is lost."):
                    L("Завод бесплатно выпустит эту модель с выбранными модулями.","The factory will build this model with the fitted modules for free.");
                hint+=L("   У каждого завода отдельное место сверх лимита.","   Each factory has its own slot outside the fleet limit.");
                text[^1]=text[^1] with{Tooltip=hint};
            }
        }
        if(!w.Expanded)
        {
            if(unlocked){Factory(0,'U');Factory(1,'O');}
            else
            {
                bool over=hover is 'U' or 'O';
                R(-742,FactoryY,825,48,over&&!hasDraft?0x224158:card);
                R(-722,-96,22,17,soft);R(-719,-80,16,10,soft);R(-716,-79,10,6,card);
                R(-712,-92,3,8,card);
                T(-686,-88,L("ЗАВОДСКОЙ РЕЗЕРВ","FACTORY RESERVE"),16,ink);
                T(-490,-88,L("По одной машине на завод","One vehicle per factory"),16,soft);
                T(-217,-88,hasDraft?L("Исследования   /   узел 25","Research   /   node 25"):
                    L("Открыть узел 25","View node 25")+"     "+Tech.Price(Tech.FactoryReserve)+L(" ОИ   →"," RP   →"),16,hasDraft?soft:mint);
                if(over)text[^1]=text[^1] with{Tooltip=hasDraft?
                    L("Примените или отмените примерку перед переходом к исследованиям.","Apply or revert your loadout before opening research."):
                    L("Показать технологию. Каждый завод даёт одну бесплатную машину сверх лимита.","View research. Each factory supplies one free vehicle beyond the fleet limit.")};
            }
            double step=847d/slots.Length;
            for(int i=0;i<slots.Length;i++)
            {
                int s=slots[i];bool on=slot==s,over=hover=='1'+i;
                var part=next.At(s);
                double x=-749+step*i;
                int edge=w.Dirty(s)?gold:on?mint:over?ink:soft;
                R(x,-222,step-8,84,over?0x253F57:on?0x153844:card);
                R(x,-141,step-8,on||over||w.Dirty(s)?4:1,on||over||w.Dirty(s)?edge:0x30465A);
                R(x+10,-179,26,26,on||over||w.Dirty(s)?edge:0x263F51);
                T(x+18,-173,(i+1).ToString(),16,on||over||w.Dirty(s)?bg:ink);
                T(x+44,-173,Rig.Socket(s,unit,east,lang),16,edge);
                string label=Rig.Name(s,part.Kind,unit,lang,east);
                if(part.Grade>1)label+=" "+Rig.Roman(part.Grade);
                double size=Math.Min(16,(step-26)/(.64*label.Length));
                T(x+11,-207,label,size,w.Dirty(s)?gold:on||over?ink:soft);
            }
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
        bool fitsOnOrder=hasDraft&&!blocked&&!pending;
        if(fitsOnOrder)why=L("Будет установлен комплект с экрана","Includes the loadout shown")+
            "   /   "+changes+L(" изм."," edits")+(queued?"   ·   "+why:"");
        T(-747,-322,why,Math.Min(16,1230d/Math.Max(1,why.Length)),blocked?red:queued||fitsOnOrder?gold:soft);
        string bottom=pending?built?L("Посадка назначена","Boarding scheduled"):L("Оплата при выпуске","Pay on production"):
            blocked?built?L("Посадка недоступна","Cannot board"):L("Выпуск недоступен","Cannot build"):
            built?offer.Detail:queued?plan.Next==Delivery.Player?L("В очередь с посадкой","Queue and board"):
                plan.Next==Delivery.Crew?auto?L("В очередь с автопилотом","Queue with autopilot"):L("В очередь для бота","Queue for bot"):L("В очередь в резерв","Queue for reserve"):
            plan.Next==Delivery.Player?L("Создать и сесть","Build and board"):
                plan.Next==Delivery.Crew?auto?L("Создать с автопилотом","Build with autopilot"):L("Создать для бота","Build for bot"):L("Создать в резерв","Build for reserve");
        if(fitsOnOrder&&built)bottom=L("Применить и сесть","Fit and board");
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
        bool combined=unit==2||unit==4&&east;
        string trigger=slot==4?L("ЗАЩИТА","ARMOR"):
            arms?slot==1?L("ПКМ   /   СКМ обе","RMB   /   MMB both"):L("ЛКМ   /   СКМ обе","LMB   /   MMB both"):
            slot==0?L("ЛКМ","LMB"):combined?slot==3?L("4   +   СКМ","4   +   MMB"):
            L("ПКМ   /   оба борта","RMB   /   both sides"):slot==1?L("СКМ","MMB"):L("ПКМ","RMB");
        T(717-trigger.Length*9.5,280,trigger,16,ink);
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
            int y=164-i*80;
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
                hint=(rig.Reach/36)+L(" м   ·   радиус "," m   ·   radius ")+Num(rig.Radius(unit)/36)+
                    L(" м   ·   взрыв "," m   ·   blast ")+(int)Math.Round(rig.Splash(unit));
            }
            else if(sample>=0)hint=GalleryMesh.Name(sample)+"   /   "+hint;
            T(255,y+15,hint,Math.Min(15,766d/Math.Max(1,hint.Length)),soft);
            if(installed)
            {
                Line(new(602,y+47,0),new(608,y+41,0),3,mint);
                Line(new(608,y+41,0),new(619,y+54,0),3,mint);
                T(623,y+39,L("Сейчас","Fitted"),16,mint);
            }
            else if(on)T(613,y+39,L("Примерка","Preview"),16,gold);
            else if(hover==100+i)T(614,y+39,L("Выбрать","Select"),16,ink);
        }
        if(slot==4)
        {
            string tag=Balance.Chassis(unit) switch{Plating.Tank=>L("Тяжёлое шасси","Heavy chassis"),
                Plating.Flyer=>L("Воздушное шасси","Flight chassis"),_=>L("Лёгкое шасси","Light chassis")};
            T(160,-36,tag,17,blue);
            T(425,-36,L("Модификатор входящего урона","Incoming damage modifier"),15,soft);
        }
        R(145,-286,607,210,0x0C2030);
        T(163,-104,slot==4?L("ХАРАКТЕРИСТИКИ","PERFORMANCE"):L("БЕЗ ЩИТА И ОБВЕСА","BASE TARGETS"),15,soft);
        T(436,-104,L("СЕЙЧАС","NOW"),15,soft);
        T(602,-104,L("ПОСЛЕ","PREVIEW"),15,mint);
        void Stat(int i,string title,double a,double b,bool lower=false,string unitLabel="",int digits=0)
        {
            double y=slot==4?-144-i*38:-134-i*27;
            string Value(double n)=>n==0&&slot!=4? "—":Num(n,digits)+unitLabel;
            bool same=Math.Abs(a-b)<.00001||lower&&slot!=4&&(a==0||b==0);
            T(163,y,title,16,ink);T(436,y,Value(a),17,soft);T(603,y,Value(b),17,same?ink:b>a!=lower?mint:red);
            if(!same){T(554,y,">",17,soft);R(733,y,4,14,b>a!=lower?mint:red);}
        }
        var prior=w.Current;
        if(slot==4)
        {
            Stat(0,L("Поглощение урона","Absorption"),prior.Guard*100,next.Guard*100,false,"%");
            Stat(1,L("Скорость без ускорения","Top speed"),Combat.MaxVelocity(unit)*prior.Speed/36,Combat.MaxVelocity(unit)*next.Speed/36,false,L(" м/с"," m/s"),1);
            Stat(2,L("Урон из 100","Damage per 100"),100*(1-prior.Guard),100*(1-next.Guard),true);
            Stat(3,L("Запас прочности","Effective hull"),Combat.HullCapacity(unit)/(1-prior.Guard),Combat.HullCapacity(unit)/(1-next.Guard));
        }
        else
        {
            var a=Profile(prior,unit,slot,east);var b=Profile(next,unit,slot,east);
            Stat(0,L("Дальность","Max range"),a.Range,b.Range,false,L(" м"," m"),1);
            Stat(1,L("Интервал","Cycle"),a.Delay,b.Delay,true,L(" с"," s"),3);
            Stat(2,L("Урон за выстрел","Shot power"),a.Power,b.Power,false,"",1);
            Stat(3,L("По лёгкой пехоте","Light infantry"),a.Infantry,b.Infantry);
            Stat(4,L("По тяжёлой технике","Heavy armor"),a.Armor,b.Armor,false,"",1);
            Stat(5,L("По авиации","Aircraft"),a.Air,b.Air,false,"",1);
            if(tip.X>=145&&tip.X<752&&tip.Y>=-286&&tip.Y< -76)
            {
                bool drop=slot==0?unit==1&&w.Choice!=3:w.Choice==1;
                string hint=tip.Y>=-144&&drop?
                    L("Полный урон до ","Full damage to ")+Discharge.MountedFullMetres+
                    L(" м. Урон плавно снижается до "," m. Damage falls to ")+
                    Num(Discharge.MountedMinimum*100)+L("% на ","% at ")+Discharge.MountedFloorMetres+
                    L(" м и дальше. Дальность полёта указана отдельно."," m and beyond. Travel limit shown separately."):
                    L("Прямое попадание вблизи, без щита и навесной брони. Прочерк означает отсутствие урона по цели.",
                      "Direct hit up close against a target without shields or extra plates. A dash means no damage to this target.");
                text[^1]=text[^1] with{Tooltip=hint};
            }
        }
        bool remove=changes==1&&w.Dirty(slot)&&w.Choice==0&&slot is >=1 and <=3&&!arms;
        string caption=w.Locked?L("Комплект установлен","Loadout fitted"):
            remove?L("Снять модуль","Remove module"):
            changes==1&&w.Dirty(4)&&next.Armor.Kind==0?L("Вернуть штатную","Restore standard"):
            changes>1?L("Применить комплект","Apply loadout"):L("Установить","Fit module");
        int grade=Tech.ModuleGrade(head.Mask,slot==4);
        int research=Tech.NextModuleTech(grade,slot==4);
        string category=slot==4?L("Броня","Armor"):L("Вооружение","Weapons");
        string feedback=g.Notice.Length>0?g.Notice:category+" "+Rig.Roman(grade)+(research<0?
            L("   ·   Высший уровень","   ·   Top tier"):
            "   →   "+Rig.Roman(grade+1)+L("   ·   Исследуйте «","   ·   Research “")+Tech.Topic(research,east,lang)+L("»","”"));
        bool warning=w.LocalSaveFailed;
        if(warning)feedback=L("Не удалось сохранить комплект на диск","Could not save this loadout to disk");
        else if(hasDraft&&g.Notice.Length==0)feedback=L("Примерка   /   Изменений  ","Preview   /   Changes  ")+changes+
            L("     ·     Модули бесплатно","     ·     No fitting cost");
        T(145,-321,feedback,Math.Min(16,933d/Math.Max(1,feedback.Length)),warning?red:hasDraft||g.Notice.Length>0?gold:soft);
        if(w.Locked)
        {
            R(145,-413,607,70,card);
            T(164,-385,caption,20,soft);
            T(498,-384,L("Модули бесплатно","Free modules"),16,mint);
        }
        else
        {
            R(145,-413,419,70,hover==13?0xA1FFED:mint);
            T(164,-385,caption,20,bg);
            T(484,-384,"ENTER",15,bg);
            R(575,-413,177,70,hover==Revert?0x473743:card);
            T(591,-385,L("Отменить","Revert"),17,hover==Revert?red:ink);
            T(701,-384,L("ПКМ","RMB"),15,soft);
        }
        if(hover==13&&!w.Locked)
            text[^1]=text[^1] with{Tooltip=built?
                L("Применить к этой машине и запомнить для новых корпусов. Остальные машины и очередь сохранят свои комплекты.",
                  "Fit this vehicle and remember the loadout for new hulls. Other vehicles and existing orders keep their loadouts."):
                L("Запомнить комплект для новых корпусов. Для заказа нажмите B.","Remember this loadout for new hulls. Press B to order.")};
        CommandScreen.Header(g,shapes,text);
        Poly(bg,tip+new V(-2,3,0),tip+new V(7,-28,0),tip+new V(14,-15,0),tip+new V(28,-11,0));
        Poly(ink,tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0));
        return new(shapes,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
