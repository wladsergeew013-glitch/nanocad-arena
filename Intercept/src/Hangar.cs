namespace CadDustLab;
internal static class Hangar
{
    // Geometry is shared by hit tests and pointer hover, in 1600x900 canvas units.
    internal static int Model(int i,bool east)=>i switch{0=>1,1=>east?2:4,2=>east?4:2,_=>3};
    private static int Shortcut(int model)=>model==4?6:6+model;
    internal static int Action(V p,bool east=false)
    {
        if(p.Y>=-153&&p.Y<258)
            for(int i=0;i<4;i++)if(Math.Abs(p.X+562.5-375*i)<=179)return '0'+Shortcut(Model(i,east));
        if(p.Y>=-314&&p.Y< -282&&p.X>=-483&&p.X<725)return p.X<121?'U':'O';
        if(p.Y>=-317&&p.Y<=-245&&p.X>=-740&&p.X<740)return 'I';
        if(p.Y>=-226&&p.Y<=-173&&p.X>=-738&&p.X<738)return p.X< -382?'R':p.X< -28?'F':p.X<340?'5':'T';
        if(p.Y>=-391&&p.Y<=-339)
        {
            if(p.X>=-580&&p.X< -395)return 'Z';
            if(p.X>=-386&&p.X< -180)return 'Q';
            if(p.X>=-171&&p.X< 23)return 'G';
            if(p.X>=54&&p.X<374)return 'P';
            if(p.X>=386&&p.X<740)return 'N';
        }
        if(p.Y>=280&&p.Y<318&&p.X>=275&&p.X<738)return 'X';
        return 0;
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
        const int bg=0x091522,card=0x142A3D,soft=0xA9BDCF,mint=0x5EF3CC,gold=0xFFDD87,ink=0xE6F5FF;
        var shapes=new List<ScreenPolygon>();var text=new List<ScreenLabel>();
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string s,double k=18,int c=ink)=>text.Add(new(new(x,y,90),s,k,c));
        V tip=g.Front.Pointer;int hover=Action(tip,g.Economy.Home.East);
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
        string active=b.Unit==0?L("ПЛОЩАДКА СВОБОДНА","BAY AVAILABLE"):Combat.ChassisName(b.Unit,east,g.Language)+"   /   "+b.Hull+" HP   /   "+pilot;
        T(-740,295,active,19,accent);
        if(b.PilotId>0||b.Autonomous)T(-196,294,g.Drive.Status(g.Language).ToUpperInvariant(),19,
            g.Drive.Progress is TravelState.Detour or TravelState.Wait or TravelState.Blocked?gold:mint);
        T(328,295,east?L("КОЛЛЕКТИВ    /    АНГАР","COLLECTIVE    /    BAY"):g.Field.Airdrop?L("X   СБРОС ПО МЕТКЕ","X   AIRDROP"):L("X   ВЫЕЗД С ЗАВОДА","X   FACTORY EXIT"),18,east?accent:hover=='X'?gold:soft);
        for(int k=0;k<4;k++)
        {
            int tier=Model(k,east),key=Shortcut(tier),price=Combat.Prices[tier+6],energy=Combat.Energy[tier+6],level=Combat.MinimumTech(tier);
            int index=plan==null?-1:Array.FindIndex(plan.Queue,t=>t.Unit==tier);
            bool current=b.Unit==tier,queued=index>=0,booked=plan?.Seat==tier;
            var slot=current?b:g.OtherVehicles.FirstOrDefault(v=>v.East==east&&v.Unit==tier);
            bool built=slot.Unit!=0;
            int copies=(current?1:0)+g.OtherVehicles.Count(v=>v.East==east&&v.Unit==tier);
            int queuedCount=plan?.Queue.Count(t=>t.Unit==tier)??0;
            double x=-562.5+k*375;
            int color=queued||booked?gold:current?accent:built?mint:soft;
            R(x-179,-153,358,411,hover=='0'+key?0x213F56:card);R(x-179,252,358,6,color);
            T(x-160,205,key+"    "+Combat.ChassisName(tier,east,g.Language),26);
            T(x+87,210,"LV 0"+level,17,color);
            double angle=(east&&k==2?1.14:.72)+Math.Sin(g.Time*.45)*.25,tilt=east?.43:.34;
            V eye=new(Math.Sin(angle)*Math.Cos(tilt),-Math.Cos(angle)*Math.Cos(tilt),Math.Sin(tilt));
            V side=new(Math.Cos(angle),Math.Sin(angle),0),up=eye.Cross(side);
            double scale=tier==3?1.7:tier is 2 or 4?1.84:2.26;
            // Keep the hull silhouette clear of the deployed/queued badge.
            var mesh=WorldArt.Vehicle(eye*450,east,tier,default,0,g.Time*23,g.Time,equipment:built?slot.Fitted:plan?.Models[tier]??default);
            double low=double.MaxValue,high=double.MinValue;
            foreach(var face in mesh)foreach(var point in face.Points)
            {
                double y=point.Dot(up);
                low=Math.Min(low,y);high=Math.Max(high,y);
            }
            double top=built||queued?151:193;
            scale=Math.Min(scale,(top-22)/Math.Max(1,high-low));
            double center=(top+22-(high+low)*scale)*.5;
            V Project(V p)=>new(x+p.Dot(side)*scale,center+p.Dot(up)*scale,0);
            V Ring(int t,double r)=>new(x+Math.Cos(t*Math.Tau/32)*r,57+Math.Sin(t*Math.Tau/32)*r*.19,0);
            shapes.Add(new(Enumerable.Range(0,32).Select(j=>Ring(j,138)).ToArray(),0x0C1C2A));
            for(int j=0;j<32;j+=2)shapes.Add(new(new[]{Ring(j,147),Ring(j+1,147),Ring(j+1,150),Ring(j,150)},0x365568));
            foreach(var p in mesh)
                shapes.Add(new(p.Points.Select(Project).ToArray(),p.Color));
            if(built)
            {
                double integrity=slot.Hull/(double)Combat.HullCapacity(tier);
                int signal=integrity<.28?0xFF7055:integrity<.57?gold:mint;
                R(x-158,7,318,5,0x345269);
                R(x-158,7,318*Math.Clamp(integrity,0,1),5,signal);
                T(x-158,-22,"#"+slot.VehicleId+"    "+Crew(slot),16,!slot.Vacant?mint:gold);
                T(x+70,-22,slot.Hull+" HP",18,signal);
                T(x-158,-54,Rig.Bastion(tier,slot.East)?Rig.Name(1,slot.Fitted.Left.Kind,4,g.Language)+"  /  "+Rig.Name(2,slot.Fitted.Right.Kind,4,g.Language):Rig.Name(0,slot.Module,tier,g.Language,slot.East),17,soft);
            }
            else
            {
                Resources.Price(g,shapes,text,x-159,-15,price,energy,size:18);
                T(x+27,-15,Combat.Seats(tier,east)+L(" мест."," slots"),16,soft);
            }
            string missing=Requirement(g,tier);
            if(!built)T(x-159,-55,missing.Length==0?L("Готово к производству","Ready to build"):missing,17,missing.Length>0?soft:mint);
            bool ready=built||missing.Length==0||g.Automatic&&!g.Field.Airdrop;
            int fill=queued||booked?gold:current?0x274159:ready?accent:0x26394C;
            R(x-162,-132,324,55,fill);
            if(built||queued)
            {
                string count=L("Поле  ","Field  ")+copies+(queuedCount>0?L("     Заказ  ","     Queue  ")+queuedCount:"");
                R(x-163,158,Math.Min(323,23+count.Length*9.5),30,0x0C1C2A);
                T(x-152,168,count,15,queuedCount>0?gold:ink);
            }
            string action=booked?L("ВАШЕ МЕСТО   /   ","YOUR SEAT   /   ")+plan!.Wait+L(" С"," S"):
                queued?"#"+(index+1)+"  "+Combat.Recipient(plan!.Queue[index].Seat,g.Language,auto).ToUpperInvariant()+L("   •   ЗАКАЗ","   •   ORDER"):
                built?L("ПАРК   /   ЕЩЁ ОДНА","FLEET   /   BUILD ANOTHER"):L("НАСТРОИТЬ И ЗАКАЗАТЬ","CONFIGURE AND ORDER");
            T(x-151,-112,action,16,!booked&&!queued&&(current||!ready)?ink:bg);
        }
        void Button(int x,int w,char key,string caption)
        {
            R(x,-226,w,53,hover==key?0x325269:card);T(x+15,-207,key+"    "+caption,17,hover==key?gold:ink);
        }
        Button(-738,344,'R',auto?b.Recalled||waiting?L("В бой","Resume"):L("На завод","Recall"):b.PilotId>0||g.Drive.Boarding>0?L("Освободить пилота","Release pilot"):L("Назначить бота","Assign bot"));
        Button(-381,342,'F',plan?.SeatId>0&&plan.SeatId==b.VehicleId?L("Отменить посадку","Cancel boarding"):g.Drive.Wait>0?L("Снять резерв","Release hold"):L("Ждать меня","Reserve for me"));
        Button(-27,354,'5',L("Исследования","Research"));
        Button(340,398,'T',g.Automatic?L("Штаб   /   Авто","HQ   /   Auto"):L("Штаб   /   Вручную","HQ   /   Manual"));
        R(-740,-317,1480,72,hover=='I'?0x234866:0x102435);
        R(-740,-317,5,72,mint);
        T(-719,-272,L("Мастерская","Workshop"),20,mint);
        T(-471,-271,L("Выберите карточку.   N   новый корпус      I   сменить машину      F   снять заказ","Select a card.   N   new hull      I   cycle vehicles      F   cancel one order"),16);
        T(-719,-304,L("Бесплатно · вне лимита","Free · extra slots"),16,mint);
        void Factory(int i,char key)
        {
            var line=plan?.Factories.ElementAtOrDefault(i)??default;
            string job=WorkshopScreen.FactoryJob(line,east,g.Language);
            string status=key+L("    Завод ","    Factory ")+(i==0?"I":"II")+"    ";
            if(job.Length>0)status+=job+"   ";
            status+=line.State??"M → 5";
            if(line.ActiveUnit>0&&line.Unit>0&&line.Unit!=line.ActiveUnit)
                status+="   →   "+Combat.ChassisName(line.Unit,east,g.Language);
            bool over=hover==key;
            R(-483+i*604,-314,598,32,over?0x30516B:0x183246);
            T(-471+i*604,-304,status,Math.Min(16,844d/status.Length),over?gold:line.ActiveUnit>0?mint:line.Seconds>0?gold:soft);
        }
        Factory(0,'U');Factory(1,'O');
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
            T(-738,-371,L("БЫСТРО 6–9","QUICK 6–9"),15,soft);
            Policy(-580,185,'Z',auto?L("Автопилот","Autopilot"):L("Пилот-бот","Bot pilot"),plan.Next==Delivery.Crew);
            Policy(-386,206,'Q',L("Сесть самому","Board myself"),plan.Next==Delivery.Player);
            Policy(-171,194,'G',L("Резерв 30 с","Hold 30 s"),plan.Next==Delivery.Reserve);
            Policy(54,320,'P',auto?L("Автовыезд","Auto deploy"):L("Автоподбор пилотов","Auto dispatch"),plan.Pilots,true);
            Policy(386,354,'N',L("Стройка инженеров","Engineer projects"),plan.Engineers,true);
        }
        string note=hover switch{
            'U' or 'O'=>L("Откройте машину завода. Для нового заказа выберите карточку и нажмите U или O.","Open the factory vehicle. For a new order select a card and press U or O."),
            'Z' when auto=>L("Машина отправится в бой сама. В любой момент можно сесть за руль клавишей F.","Vehicles deploy independently. Press F nearby to take over."),
            'R' when auto&&waiting=>L("Готовая машина выйдет с завода на автопилоте.","Dispatch the ready vehicle on autopilot."),
            'R' when auto=>L("Машина вернётся на завод и дождётся вас. Повторное нажатие вернёт её в бой.","Recall the vehicle to the factory. Press again to send it into battle."),
            'P' when auto=>L("Включает отправку свободной техники. Заказы с посадкой и резерв сохраняются.","Send free vehicles to battle. Personal orders and holds are protected."),
            'Z'=>L("Для нового заказа штаб подберёт свободного бойца, даже при выключенном автоподборе.","The next order calls a free bot, even with auto dispatch off."),
            'Q'=>L("Новый заказ перенесёт вас в кабину. После гибели придётся дождаться своей волны.","Board on delivery. Fallen players must wait for their next deployment wave."),
            'G'=>L("Место свободно 30 секунд. Подойдите к машине и нажмите F.","The seat is held for 30 seconds. Approach the vehicle and press F."),
            'P'=>L("Штаб ищет пилотов для свободной техники. R назначает бойца на выбранную машину.","HQ finds pilots for vacant vehicles. Press R to assign a pilot to the selection."),
            'N'=>L("Инженеры строят за счёт команды. Лимиты и расходы видны в бюджете Y.","Engineers use team funds. Open Y to review limits and spending."),
            _=>g.Notice.Length>0?g.Notice:g.ProductionGoal>0&&!g.CanExchange?
                L("Очередь ждёт выхода из кабины    F","Leave your vehicle for the queue to continue    F"):
                L("Клавиши 6–9 добавляют по машине. Получатель выбирается слева.","Keys 6–9 add one vehicle each. Choose quick delivery on the left.")};
        T(-739,-425,note,16,hover!=0||g.Notice.Length>0?gold:soft);
        T(467,-425,L("M   Карта      Y   Бюджет","M   Map      Y   Budget"),16,soft);
        CommandScreen.Header(g,shapes,text);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
