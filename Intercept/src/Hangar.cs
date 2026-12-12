namespace CadDustLab;
internal static class Hangar
{
    // Geometry is shared by hit tests and pointer hover, in 1600x900 canvas units.
    private static int Model(int i,bool east)=>i switch{0=>1,1=>east?2:4,2=>east?4:2,_=>3};
    private static int Shortcut(int model)=>model==4?6:6+model;
    internal static int Action(V p,bool east=false)
    {
        if(p.Y>=-153&&p.Y<258)
            for(int i=0;i<4;i++)if(Math.Abs(p.X+562.5-375*i)<=179)return '0'+Shortcut(Model(i,east));
        if(p.Y>=-320&&p.Y<=-251)
            for(int i=0;i<4;i++)if(Math.Abs(p.X+562-375*i)<178)return '1'+i;
        if(p.Y>=-226&&p.Y<=-173&&p.X>=-738&&p.X<738)return p.X< -382?'R':p.X< -28?'F':p.X<340?'5':'T';
        if(p.Y>=280&&p.Y<=326&&p.X>=275&&p.X<738)return 'X';
        return 0;
    }
    internal static Frame Draw(CombatSnapshot g)
    {
        const int bg=0x091522,card=0x142A3D,soft=0xA9BDCF,mint=0x5EF3CC,gold=0xFFDD87,ink=0xE6F5FF;
        var shapes=new List<ScreenPolygon>();var text=new List<ScreenLabel>();
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string s,double k=18,int c=ink)=>text.Add(new(new(x,y,90),s,k,c));
        V tip=g.Front.Pointer;int hover=Action(tip,g.Economy.Home.East);
        var b=g.Economy.Home;
        bool east=b.East;
        int accent=Banner.Color(east);
        R(-800,-450,1600,900,bg);
        R(-740,397,66,7,accent);
        T(-740,334,L("ЗАВОД ТЕХНИКИ","VEHICLE FACTORY"),34);
        T(-247,345,L("ВЛИЯНИЕ   ","INFLUENCE   ")+g.Field.Budget,21,gold);
        T(95,345,L("ЭНЕРГИЯ   ","ENERGY   ")+b.Power,21,mint);
        T(410,345,L("ИССЛЕДОВАНИЯ   ","RESEARCH   ")+b.Science,21,0x80C6FF);
        string pilot=b.PilotId<0?L("ВЫ","YOU"):b.PilotId!=0?L("ПИЛОТ #","PILOT #")+b.PilotId:g.Drive.Boarding>0?L("ИДЁТ #","EN ROUTE #")+g.Drive.Boarding:L("БЕЗ ПИЛОТА","NO PILOT");
        string active=b.Unit==0?L("ПЛОЩАДКА СВОБОДНА","BAY AVAILABLE"):Combat.ChassisName(b.Unit,east,g.Language)+"   /   "+b.Hull+" HP   /   "+pilot;
        T(-740,295,active,19,accent);
        if(b.PilotId>0)T(-196,294,g.Drive.Status(g.Language).ToUpperInvariant(),19,
            g.Drive.Progress is TravelState.Detour or TravelState.Wait or TravelState.Blocked?gold:mint);
        T(328,295,east?L("КОЛЛЕКТИВ    /    АНГАР","COLLECTIVE    /    BAY"):g.Field.Airdrop?L("X   СБРОС ПО МЕТКЕ","X   AIRDROP"):L("X   ВЫЕЗД С ЗАВОДА","X   FACTORY EXIT"),18,east?accent:hover=='X'?gold:soft);
        for(int k=0;k<4;k++)
        {
            int tier=Model(k,east),key=Shortcut(tier),price=Combat.Prices[tier+6],energy=Combat.Energy[tier+6],level=Combat.MinimumTech(tier);
            bool parked=g.ParkedUnits.Any(v=>v.East==east&&v.Unit==tier);
            bool current=b.Unit==tier,queued=g.ProductionGoal==tier;
            double x=-562.5+k*375;
            int color=queued?gold:current?accent:soft;
            R(x-179,-153,358,411,hover=='0'+key?0x213F56:card);R(x-179,252,358,6,color);
            T(x-160,205,key+"    "+Combat.ChassisName(tier,east,g.Language),26);
            T(x+87,210,"LV 0"+level,17,color);
            double angle=(east&&k==2?1.14:.72)+Math.Sin(g.Time*.45)*.25,tilt=east?.43:.34;
            V eye=new(Math.Sin(angle)*Math.Cos(tilt),-Math.Cos(angle)*Math.Cos(tilt),Math.Sin(tilt));
            V side=new(Math.Cos(angle),Math.Sin(angle),0),up=eye.Cross(side);
            double scale=tier==3?1.7:tier is 2 or 4?1.84:2.26;
            V Project(V p)=>new(x+p.Dot(side)*scale,108+p.Dot(up)*scale,0);
            V Ring(int t,double r)=>new(x+Math.Cos(t*Math.Tau/32)*r,57+Math.Sin(t*Math.Tau/32)*r*.19,0);
            shapes.Add(new(Enumerable.Range(0,32).Select(j=>Ring(j,138)).ToArray(),0x0C1C2A));
            for(int j=0;j<32;j+=2)shapes.Add(new(new[]{Ring(j,147),Ring(j+1,147),Ring(j+1,150),Ring(j,150)},0x365568));
            foreach(var p in WorldArt.Vehicle(eye*450,east,tier,default,0,g.Time*23,g.Time,b.Module))
                shapes.Add(new(p.Points.Select(Project).ToArray(),p.Color));
            T(x-159,-15,parked?L("В ПАРКЕ","PARKED"):price+L(" ВЛ"," INF")+"    /    "+energy+L(" Э"," E"),19,gold);
            int next=Tech.Has(b.Mask,6)?Tech.Has(b.Mask,7)?8:7:6;
            string missing=b.Generator==0?L("Генератор    M • 4","Generator    M • 4"):
                b.Research<level?L("Наука   M • 5 • ","Tech   M • 5 • ")+(next+1)+"    /    "+Tech.Price(next)+L(" ОИ"," RP"):
                g.Field.Budget<price?L("Нужно ещё ","Need ")+(price-g.Field.Budget)+L(" ВЛ"," INF"):
                b.Power<energy?L("Заряд   ","Charging   ")+b.Power+" / "+energy:
                b.Unit!=0&&!g.CanExchange?queued&&b.PilotId>0?L("Пилот возвращается","Pilot returning"):L("Верните технику на завод","Return vehicle to factory"):"";
            T(x-159,-55,parked?L("F   Сесть у машины","F   Board near vehicle"):current?pilot:missing.Length==0?L("Готово к производству","Ready to build"):missing,17,current?accent:missing.Length>0?soft:mint);
            bool ready=parked||missing.Length==0||g.Automatic&&!g.Field.Airdrop;
            int fill=queued?gold:current?0x274159:ready?accent:0x26394C;
            R(x-162,-132,324,55,fill);
            string action=parked?L("ВЫБРАТЬ","SELECT"):queued?L("В ОЧЕРЕДИ   •   СНЯТЬ","QUEUED   •   CANCEL"):current?L("НА ПОЛЕ","IN SERVICE"):
                !ready?L("НЕДОСТУПНО","LOCKED"):missing.Length>0?L("ЗАКАЗАТЬ ЧЕРЕЗ ШТАБ","QUEUE WITH HQ"):
                L("ПРОИЗВЕСТИ","BUILD");
            T(x-151,-112,key+"   "+action,16,current||!ready&&!queued?ink:bg);
        }
        void Button(int x,int w,char key,string caption)
        {
            R(x,-226,w,53,hover==key?0x325269:card);T(x+15,-207,key+"    "+caption,17,hover==key?gold:ink);
        }
        Button(-738,344,'R',b.PilotId>0||g.Drive.Boarding>0?L("Освободить пилота","Release pilot"):L("Назначить бота","Assign bot"));
        Button(-381,342,'F',g.Drive.Wait>0?L("Снять резерв","Release hold"):L("Ждать меня","Reserve for me"));
        Button(-27,354,'5',L("Исследования","Research"));
        Button(340,398,'T',g.Automatic?L("Штаб   /   Авто","HQ   /   Auto"):L("Штаб   /   Вручную","HQ   /   Manual"));
        for(int i=0;i<4;i++)
        {
            int x=-740+i*375;
            bool on=i==b.Module,owned=(b.Blueprints&(1<<i))!=0;
            R(x,-320,356,69,on?mint:hover=='1'+i?0x325269:card);
            T(x+14,-296,(i+1)+"   "+Combat.Loadout(i,b.Unit,g.Language),17,on?bg:ink);
            T(x+272,-296,on?"ON":owned?"OK":Combat.VehicleFees[i].ToString(),17,on?bg:gold);
        }
        T(-740,-370,g.Notice.Length>0?g.Notice:g.ProductionGoal>0&&b.Unit>0&&!g.CanExchange?
            b.PilotId<0?L("Вернитесь на завод и выйдите из кабины   /   F","Return to the factory and exit   /   F"):b.PilotId>0?
            L("Пилот возвращает технику для замены","Pilot returning to the factory"):L("Ожидаем пилота для возврата    /    R   Назначить","Waiting for a pilot to return the vehicle    /    R   Assign"):b.Unit==3?L("2   Пулемёт против пехоты     3   Тяжёлый импульс     4   Ракеты против авиации","2   Anti-infantry guns     3   Heavy pulse     4   Guided air missiles"):g.Automatic?L("Штаб откроет технологии по заказу. Бот вернёт старую машину на завод для замены.","HQ researches queued vehicles. The pilot returns the old vehicle for exchange."):
            L("Ручной режим. Постройте генератор и изучите выделенные технологии.","Manual mode. Build a generator and research the requested technologies."),17,gold);
        T(-740,-418,L("M  Карта     Y  Бюджет     1–4  Модули     F  Сесть рядом с техникой","M  Map     Y  Budget     1–4  Modules     F  Board beside a vehicle"),18,soft);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
