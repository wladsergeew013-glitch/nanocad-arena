namespace CadDustLab;
internal static class Hangar
{
    // Geometry is shared by hit tests and pointer hover, in 1600x900 canvas units.
    internal static int Model(int i,bool east)=>i switch{0=>1,1=>east?2:4,2=>east?4:2,_=>3};
    internal static int Column(int index)=>(index-2)*300;
    private static int Shortcut(int model)=>model==4?6:6+model;
    internal const int FirstLine=1100;
    internal static int RowY(int row)=>-298-row*91;
    internal static int ChipX(int column)=>-432+column*222;
    internal static int Action(V p,bool east=false,bool management=false)
    {
        if(p.Y>=276&&p.Y<342&&p.X>=139&&p.X<425)return 'L';
        if(p.Y>=276&&p.Y<342&&p.X>=440&&p.X<742)return 'K';
        if(p.Y>=-153&&p.Y<258)
            for(int i=0;i<5;i++)if(Math.Abs(p.X-Column(i))<=142)return i==4?'L':'0'+Shortcut(Model(i,east));
        if(!management)
        {
            for(int i=0;i<2;i++)
            {
                if(p.Y<RowY(i)+10||p.Y>=RowY(i)+70)continue;
                for(int j=0;j<4;j++)if(p.X>=ChipX(j)&&p.X<ChipX(j)+211)return FirstLine+i*5+j;
                if(p.X>=473&&p.X<726)return FirstLine+i*5+4;
            }
            return 0;
        }
        if(p.Y>=-317&&p.Y< -245&&p.X>=-738&&p.X<334)return 'I';
        if(p.Y>=-317&&p.Y< -245&&p.X>=340&&p.X<738&&!east)return 'X';
        if(p.Y>=-226&&p.Y<=-173&&p.X>=-738&&p.X<738)return p.X< -382?'R':p.X< -28?'F':p.X<340?'I':'T';
        if(p.Y>=-391&&p.Y<=-339)
        {
            if(p.X>=-580&&p.X< -395)return 'Z';
            if(p.X>=-386&&p.X< -180)return 'Q';
            if(p.X>=-171&&p.X< 23)return 'G';
            if(p.X>=54&&p.X<374)return 'P';
            if(p.X>=386&&p.X<740)return 'N';
        }
        return 0;
    }
    // One cached projected model per tile. The hovered card rotates at a
    // limited rate. Changing the fitted modules or paint invalidates it.
    private sealed record DisplayModel(int Unit,bool East,Rig Rig,bool Badge,ArmyPaint.Rack Scheme,double Stamp,ScreenPolygon[] Art);
    [ThreadStatic] private static DisplayModel?[]? pictures;
    private static ScreenPolygon[] Picture(int k,bool east,int tier,double time,bool badge,Rig rig)
    {
        var cache=pictures??=new DisplayModel?[5];
        var scheme=ArmyPaint.Active;
        if(cache[k] is {} old&&old.Unit==tier&&old.East==east&&old.Rig==rig&&old.Badge==badge&&
            old.Scheme==scheme&&old.Stamp==time)return old.Art;
        var art=new List<ScreenPolygon>();
        double x=Column(k);
        double angle=(east&&k==2?1.14:.72)+Math.Sin(time*.45)*.25,tilt=east?.43:.34;
        V eye=new(Math.Sin(angle)*Math.Cos(tilt),-Math.Cos(angle)*Math.Cos(tilt),Math.Sin(tilt));
        V side=new(Math.Cos(angle),Math.Sin(angle),0),up=eye.Cross(side);
        double scale=tier==3?1.7:tier is 2 or 4?1.84:2.26;
        // Keep the hull silhouette clear of the deployed/queued badge.
        var mesh=WorldArt.Vehicle(eye*450,east,tier,default,0,time*23,time,equipment:rig);
        double low=double.MaxValue,high=double.MinValue,left=double.MaxValue,right=double.MinValue;
        foreach(var face in mesh)foreach(var point in face.Points)
        {
            double y=point.Dot(up);
            low=Math.Min(low,y);high=Math.Max(high,y);
            left=Math.Min(left,point.Dot(side));right=Math.Max(right,point.Dot(side));
        }
        double top=badge?151:193;
        scale=Math.Min(scale,264/Math.Max(1,right-left));
        scale=Math.Min(scale,(top-22)/Math.Max(1,high-low));
        double center=(top+22-(high+low)*scale)*.5;
        V Project(V p)=>new(x+(p.Dot(side)-(left+right)*.5)*scale,center+p.Dot(up)*scale,0);
        V Ring(int t,double r)=>new(x+Math.Cos(t*Math.Tau/32)*r,57+Math.Sin(t*Math.Tau/32)*r*.19,0);
        art.Add(new(Enumerable.Range(0,32).Select(j=>Ring(j,113)).ToArray(),0x0C1C2A));
        for(int j=0;j<32;j+=2)art.Add(new(new[]{Ring(j,120),Ring(j+1,120),Ring(j+1,123),Ring(j,123)},0x365568));
        foreach(var p in mesh)
            art.Add(new(p.Points.Select(Project).ToArray(),p.Color));
        cache[k]=new(tier,east,rig,badge,scheme,time,art.ToArray());
        return cache[k]!.Art;
    }

    internal static string Requirement(CombatSnapshot g,int tier)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var b=g.Economy.Home;
        int price=Combat.Prices[tier+6],energy=Combat.Energy[tier+6],level=Combat.MinimumTech(tier);
        int next=Tech.Has(b.Mask,6)?Tech.Has(b.Mask,7)?8:7:6;
            return Combat.ProductionBlock(b.Campus,g.Limits,tier,g.Language) is {Length:>0} block?block:
                b.Generator==0?L("Генератор    M • 4","Generator    M • 4"):
                b.Research<level?L("Наука   M • 5 • ","Tech   M • 5 • ")+(next+1)+"    /    "+Tech.Price(next)+L(" ОИ"," RP"):
                g.Field.Budget<price?L("Нужно ещё ","Need ")+(price-g.Field.Budget)+L(" ВЛ"," INF"):
                b.Power<energy?L("Заряд   ","Charging   ")+b.Power+" / "+energy:
                !g.CanExchange?L("Выйдите из кабины","Leave the vehicle"):"";
    }
    internal static Frame Draw(CombatSnapshot g)
    {
        if(g.Workshop is {} workshop)return WorkshopScreen.Draw(g,workshop);
        if(g.FactoryPass.Active)return PassScreen.Draw(g,g.FactoryPass);
        const int bg=0x091522,card=0x142A3D,soft=0xA9BDCF,mint=0x5EF3CC,gold=0xFFDD87,ink=0xE6F5FF;
        var shapes=new List<ScreenPolygon>();var text=new List<ScreenLabel>();
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string s,double k=18,int c=ink)=>text.Add(new(new(x,y,90),s,k,c));
        bool management=g.Plan?.Management==true;
        V tip=g.Front.Pointer;int hover=Action(tip,g.Economy.Home.East,management);
        var b=g.Economy.Home;
        bool east=b.East,auto=Tech.Uncrewed(east,b.Mask);
        var plan=g.Plan;
        int accent=Banner.Color(east);
        R(-800,-450,1600,900,bg);
        string Crew(BaseView u)=>u.AirTime>0?L("СБРОС","INBOUND") :
            u.PilotId<0?L("ВЫ","YOU"):u.PilotId>0?L("ПИЛОТ #","PILOT #")+u.PilotId:
            plan!=null&&u.VehicleId>0&&u.VehicleId<plan.Status.Length&&plan.Status[u.VehicleId] is {Length:>0} label?label:
            u.BoardingId>0?L("ИДЁТ #","ON WAY #")+u.BoardingId:
            u.Reserve>0?L("РЕЗЕРВ ","HELD ")+(int)Math.Ceiling(u.Reserve)+L(" С"," S"):L("СВОБОДНА","IDLE");
        bool waiting=plan?.Factories.Any(f=>f.VehicleId==b.VehicleId&&f.Waiting)==true;
        string pilot=Crew(b);
        string activeLabel=b.Unit==0?L("ПЛОЩАДКА СВОБОДНА","BAY AVAILABLE"):Combat.ChassisName(b.Unit,east,g.Language)+"   /   "+b.Hull+" HP   /   "+pilot;

        T(-742,313,L("Выберите машину","Choose a vehicle"),28,ink);
        T(-742,278,L("Оснащение и оплата откроются после выбора.","Select a vehicle to configure and confirm."),17,soft);
        R(139,276,286,66,hover=='L'?0x335365:0x193849);
        T(158,302,L("L    За личные очки","L    Use order points"),18,gold);
        R(440,276,302,66,management?mint:hover=='K'?0x335365:card);
        T(459,302,management?L("K    К выпуску машин","K    Free production"):L("K    Выдача и экипаж","K    Pickup and crew"),18,management?bg:ink);
        for(int k=0;k<5;k++)
        {
            bool heavy=k==4;
            int tier=OrderPass.Index(k,east),key=heavy?'L':'0'+Shortcut(tier),price=Combat.Prices[tier+6],energy=Combat.Energy[tier+6],level=Combat.MinimumTech(tier);
            int index=plan==null?-1:Array.FindIndex(plan.Queue,t=>t.Unit==tier);
            bool current=b.Unit==tier,queued=index>=0,booked=plan?.Seat==tier;
            var slot=current?b:g.OtherVehicles.FirstOrDefault(v=>v.East==east&&v.Unit==tier);
            bool built=slot.Unit!=0;
            int copies=(current?1:0)+g.OtherVehicles.Count(v=>v.East==east&&v.Unit==tier);
            int queuedCount=plan?.Queue.Count(t=>t.Unit==tier)??0;
            double x=Column(k);
            int color=queued||booked?gold:current?accent:built?mint:soft;
            R(x-142,-153,284,411,hover==key?0x213F56:heavy?0x1D3648:card);R(x-142,252,284,6,heavy?gold:color);
            T(x-128,207,Combat.ChassisName(tier,east,g.Language),22,heavy?gold:ink);
            T(x+67,210,L("ур. ","lv. ")+level,15,color);
            shapes.AddRange(Picture(k,east,tier,hover==key?Math.Floor(g.Time*12)/12:0,
                built||queued||heavy,built?slot.Fitted:heavy?Titan.Outfitting:plan?.Models[tier]??default));
            if(built)
            {
                double integrity=slot.Hull/(double)Combat.HullCapacity(tier);
                int signal=integrity<.28?0xFF7055:integrity<.57?gold:mint;
                R(x-127,7,254,5,0x345269);
                R(x-127,7,254*Math.Clamp(integrity,0,1),5,signal);
                T(x-127,-22,"#"+slot.VehicleId+"    "+Crew(slot),15,!slot.Vacant?mint:gold);
                T(x+51,-22,slot.Hull+" HP",16,signal);
                string fit=heavy?Titan.Primary(east,g.Language):Rig.Bastion(tier,slot.East)?Rig.Name(1,slot.Fitted.Left.Kind,4,g.Language)+"  /  "+Rig.Name(2,slot.Fitted.Right.Kind,4,g.Language):Rig.Name(0,slot.Module,tier,g.Language,slot.East);
                T(x-127,-54,fit,Math.Min(16,392d/Math.Max(1,fit.Length)),soft);
            }
            else
            {
                Resources.Price(g,shapes,text,x-126,-15,price,energy,size:16);
                T(x+43,-15,Combat.Seats(tier,east)+L(" мест."," slots"),16,soft);
            }
            string missing=Requirement(g,tier);
            if(!built)
            {
                string hint=missing.Length==0?L("Готово к производству","Ready to build"):missing;
                if(heavy&&b.Campus.Works>=2&&b.Research>=level&&b.Generator!=0&&g.Limits.Fits(tier)&&g.CanExchange)
                    hint=L("Штаб или 1800 очк.","HQ or 1800 OP");
                T(x-127,-55,hint,Math.Min(16,389d/Math.Max(1,hint.Length)),missing.Length>0?soft:mint);
                if(heavy)T(x-127,172,L("СВЕРХТЯЖЁЛАЯ","SUPERHEAVY"),16,gold);
            }
            bool ready=built||missing.Length==0;
            int fill=queued||booked?gold:hover==key||ready?accent:0x26394C;
            R(x-127,-132,254,55,heavy?hover==key?gold:0xF5C475:fill);
            if(built||queued)
            {
                string count=L("Поле  ","Field  ")+copies+(queuedCount>0?L("     Заказ  ","     Queue  ")+queuedCount:"");
                R(x-127,158,Math.Min(254,23+count.Length*9.5),30,0x0C1C2A);
                T(x-120,168,count,Math.Min(15,370d/count.Length),queuedCount>0?gold:ink);
            }
            string action=booked?L("ВАШЕ МЕСТО   /   ","YOUR SEAT   /   ")+plan!.Wait+L(" С"," S"):
                queued?"#"+(index+1)+"  "+Combat.Recipient(plan!.Queue[index].Seat,g.Language,auto).ToUpperInvariant()+L("   •   ЗАКАЗ","   •   ORDER"):
                ((char)key)+"    "+(ready?L("ВЫБРАТЬ","SELECT"):L("ОСМОТРЕТЬ","INSPECT"));
            if(heavy)action=built?L("L    В СТРОЮ","L    DEPLOYED"):L("ВЫБРАТЬ ОПЛАТУ","CHOOSE PAYMENT");
            T(x-116,-112,action,Math.Min(16,368d/Math.Max(1,action.Length)),!heavy&&!booked&&!queued&&hover!=key&&!ready?ink:bg);
        }
        bool unlocked=Tech.Has(b.Mask,Tech.FactoryReserve);
        if(!management&&!unlocked)
        {
            // Before the technology is researched there is no second set of
            // model controls to operate. Keep a single explanation in its place.
            R(-742,-364,1484,162,0x102536);
            R(-742,-364,5,162,0x335365);
            T(-710,-250,L("Заводской резерв","Factory reserve"),24,ink);
            T(-709,-293,L("После исследования здесь можно собрать бесплатную машину за 90 с.",
                           "Research this technology to assemble a free vehicle here in 90 s."),18,soft);
            T(-709,-335,L("Лаборатория II   /   Батарея   /   36 очков исследований",
                           "Laboratory II   /   Battery   /   36 research points"),17,soft);
            T(453,-289,L("После выхода","After leaving"),17,soft);
            T(451,-329,"M  →  5  →  R",22,gold);
            if(g.Notice.Length>0)T(-741,-427,g.Notice,Math.Min(18,2250d/g.Notice.Length),gold);
        }
        else if(!management)
        {
            T(-742,-198,L("БЕСПЛАТНЫЙ ВЫПУСК","FREE PRODUCTION"),21,mint);
            T(-428,-197,L("По одной машине на линию. Смена модели сохраняет таймер.","One vehicle per line. Changing models keeps the timer."),17,soft);
            T(548,-197,L("Сборка   90 с","Build   90 s"),17,ink);
            for(int i=0;i<2;i++)
            {
                var job=plan?.Factories.ElementAtOrDefault(i)??default;
                double y=RowY(i);
                bool present=i<b.Campus.Works;
                bool active=job.ActiveUnit>0,ready=job.Waiting;
                bool open=unlocked&&present;
                int next=job.Unit;
                int tone=ready?mint:!open?gold:next!=0?accent:soft;
                int live=job.ActiveUnit;
                string unit=live==0?"":Combat.ChassisName(live,east,g.Language);
                string first=L("Завод ","Factory ")+(i+1);
                string state=active?unit+"   ·   "+(ready?L("готова","ready"):L("на поле","deployed")):
                    !present?L("Не построен","Not built"):!unlocked?L("Нужна технология","Research needed"):
                    next==0?L("Выберите модель","Choose model"):
                    Combat.ChassisName(next,east,g.Language)+"   ·   "+job.State;
                R(-742,y,1484,80,0x102536);
                R(-742,y,5,80,tone);
                T(-719,y+47,first,19,ink);
                T(-719,y+15,state,Math.Min(16,426d/state.Length),tone);
                if(open)
                {
                    if(next!=0&&!active)
                    {
                        R(-719,y+5,257,4,0x314B5F);
                        R(-719,y+5,Math.Clamp(1-job.Seconds/(double)Combat.ReserveSeconds,0,1)*257,4,tone);
                    }
                    for(int j=0;j<4;j++)
                    {
                        double left=ChipX(j);
                        int model=Model(j,east);
                        bool chosen=next==model,look=hover==FirstLine+i*5+j;
                        bool needsWorks=model==3&&b.Campus.Works<2;
                        bool need=b.Research<Combat.MinimumTech(model);
                        bool lockIt=need||needsWorks;
                        int color=chosen?mint:look?ink:lockIt?soft:ink;
                        R(left,y+10,211,60,chosen?0x1C494C:look?0x30516B:0x1B3549);
                        if(chosen)R(left,y+10,211,4,mint);
                        string name=Combat.ChassisName(model,east,g.Language);
                        var sub=needsWorks?L("Нужен завод 2","Needs factory 2"):need?L("Открыть в науке","Unlock in tech"):
                            chosen?active?L("После потери","Replacement"):L("В сборке","Selected"):
                            active?L("На замену","Set replacement"):L("Выпустить","Build free");
                        T(left+15,y+42,name,17,color);
                        T(left+15,y+18,sub,14,lockIt?gold:chosen?mint:look?ink:soft);
                    }
                }
                else
                {
                    string why=!present?L("Постройте завод в штабе, чтобы здесь выпустить машину.","Build this factory at HQ to produce a vehicle here."):
                        L("Изучите «Заводской резерв». Выпуск машины не тратит ресурсы.","Research Factory reserve for a vehicle without using team resources.");
                    T(-411,y+33,why,17,soft);
                }
                if(active||!open||next!=0)
                {
                    int key=FirstLine+i*5+4;
                    bool highlight=hover==key||!open&&hover>=FirstLine+i*5&&hover<key;
                    string button=ready?L("Сесть в машину","Board vehicle"):active?L("К машине","View vehicle"):
                        !present?L("Нужен завод II","Factory II needed"):!unlocked?L("Нужна технология","Research needed"):L("Оснащение","Equipment");
                    R(473,y+10,253,60,ready?mint:highlight?0x355D76:0x263F54);
                    T(493,y+32,button,18,ready?bg:highlight?ink:open?ink:gold);
                }
                else T(495,y+31,L("←   Выбор модели","←   Choose model"),17,soft);
            }
            string help=g.Notice.Length>0?g.Notice:
                L("Выберите машину вверху, чтобы настроить её и сесть. Внизу — заводской резерв.","Choose a vehicle above to configure and board. Factory reserves are below.");
            if(hover>=FirstLine&&g.Notice.Length==0)
            {
                int row=(hover-FirstLine)/5;
                var job=plan?.Factories.ElementAtOrDefault(row)??default;
                help=job.ActiveUnit>0?L("Можно выбрать замену заранее. Следующая сборка начнётся после потери текущей машины.","Choose your replacement now. Production starts when the current vehicle is lost."):
                    L("Готовая машина останется на заводе до посадки. Для неё не нужны влияние, энергия или свободные места.","Your vehicle waits at the factory. It uses no influence, energy or army slots.");
            }
            T(-741,-429,help,Math.Min(16,2250d/Math.Max(1,help.Length)),g.Notice.Length>0?gold:soft);
        }

        else
        {
            void Button(int x,int w,char key,string caption)
            {
                R(x,-226,w,53,hover==key?0x325269:card);T(x+15,-207,key+"    "+caption,Math.Min(17,(w-32)*1.5/(caption.Length+5)),hover==key?gold:ink);
            }
            Button(-738,344,'R',auto?b.Recalled||waiting?L("В бой","Resume"):L("На завод","Recall"):b.PilotId>0||g.Drive.Boarding>0?L("Высадить пилота","Release pilot"):L("Назначить бота","Assign bot"));
            Button(-381,342,'F',plan?.SeatId>0&&plan.SeatId==b.VehicleId?L("Отменить посадку","Cancel boarding"):g.Drive.Wait>0?L("Снять резерв","Release hold"):L("Занять место на 25 с","Reserve for me"));
            Button(-27,354,'I',L("Оснащение","Equipment"));
            Button(340,398,'T',g.Automatic?L("Автозаказ включён","HQ   /   Auto"):L("Автозаказ выключен","HQ   /   Manual"));
            R(-738,-317,1072,72,hover=='I'?0x27445A:0x102536);
            T(-716,-275,activeLabel,18,accent);
            T(-716,-303,L("I    Оснащение выбранной машины и очередь заказов","I    Current vehicle, equipment and order queue"),16,soft);
            if(!east)
            {
                R(340,-317,398,72,hover=='X'?0x31536B:card);
                T(357,-270,L("X    Доставка заказов","X    Delivery method"),16,soft);
                T(357,-301,g.Field.Airdrop?L("Сброс по метке","Drop at marker"):L("С завода","Factory exit"),19,ink);
            }
            else T(363,-283,g.Drive.Status(g.Language),16,soft);
            if(plan!=null)
            {
                void Policy(int x,int w,char key,string caption,bool selected,bool toggle=false)
                {
                    bool over=hover==key;
                    int fill=selected?toggle?0x16483F:mint:over?0x325269:card;
                    R(x,-391,w,52,fill);
                    if(over)R(x,-391,w,3,gold);
                    T(x+14,-372,key+"   "+caption,17,selected?toggle?mint:bg:over?gold:ink);
                    if(toggle)
                    {
                        R(x+w-56,-374,39,19,selected?mint:0x435769);
                        R(x+w-(selected?36:54),-372,15,15,selected?bg:soft);
                    }
                }
                T(-738,-371,L("ПОЛУЧАТЕЛЬ","RECIPIENT"),15,soft);
                Policy(-580,185,'Z',auto?L("Автопилот","Autopilot"):L("Пилот-бот","Bot pilot"),plan.Next==Delivery.Crew);
                Policy(-386,206,'Q',L("Сесть самому","Board myself"),plan.Next==Delivery.Player);
                Policy(-171,194,'G',L("Резерв 30 с","Hold 30 s"),plan.Next==Delivery.Reserve);
                Policy(54,320,'P',auto?L("Автовыезд","Auto deploy"):L("Автоподбор пилотов","Auto dispatch"),plan.Pilots,true);
                Policy(386,354,'N',L("Стройка инженеров","Engineer projects"),plan.Engineers,true);
            }
            string note=hover switch{
                'Z' when auto=>L("Машина отправится в бой сама. В любой момент можно сесть за руль клавишей F.","Vehicles deploy independently. Press F nearby to take over."),
                'R' when auto&&waiting=>L("Готовая машина выйдет с завода на автопилоте.","Dispatch the ready vehicle on autopilot."),
                'R' when auto=>L("Машина вернётся на завод и дождётся вас. Повторное нажатие вернёт её в бой.","Recall the vehicle to the factory. Press again to send it into battle."),
                'P' when auto=>L("Включает отправку свободной техники. Заказы с посадкой и резерв сохраняются.","Send free vehicles to battle. Personal orders and holds are protected."),
                'Z'=>L("Для нового заказа штаб подберёт свободного бойца, даже при выключенном автоподборе.","The next order calls a free bot, even with auto dispatch off."),
                'Q'=>L("Новый заказ перенесёт вас в кабину. После гибели придётся дождаться своей волны.","Board on delivery. Fallen players must wait for their next deployment wave."),
                'G'=>L("Место свободно 30 секунд. Подойдите к машине и нажмите F.","The seat is held for 30 seconds. Approach the vehicle and press F."),
                'P'=>L("Штаб ищет пилотов для свободной техники. R назначает бойца на выбранную машину.","HQ finds pilots for vacant vehicles. Press R to assign a pilot to the selection."),
                'N'=>L("Инженеры строят за счёт команды. M → Y открывает бюджет.","Engineers use team funds. Open M → Y to review limits."),
                _=>g.Notice.Length>0?g.Notice:g.ProductionGoal>0&&!g.CanExchange?
                    L("Очередь ждёт выхода из кабины    F","Leave your vehicle for the queue to continue    F"):
                    L("6–9    Выбор машины     •     Подтвердите заказ на экране оснащения","6–9    Select a vehicle. Confirm your order on the equipment screen.")};
            T(-739,-425,note,Math.Min(16,2170d/Math.Max(1,note.Length)),hover!=0||g.Notice.Length>0?gold:soft);
        }
        CommandScreen.Header(g,shapes,text);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
