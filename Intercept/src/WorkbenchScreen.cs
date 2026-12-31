namespace CadDustLab;

internal static partial class Workbench
{
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot g)
    {
        var s=new Surface(shapes,labels);
        var b=g.Tuning;var w=g.Weapon;bool east=Armory.Machine(g);
        var slot=b.Slot;var part=b.Part(w);
        var preview=b.Proposed(w,g.Modules);
        int paint=b.Paint(g.Front.Paint);
        int hit=At(g.ShopPointer,w,east,b);
        string L(string a,string c)=>g.Language.Pick(a,c);
        s.Box(-800,-450,1600,900,Bg);
        for(int i=0;i<3;i++)s.Stroke(new(Back+7+16*i,362,0),new(Back+21+16*i,397,0),i==2?Hot:Mint,11);
        s.T(Back+74,366,L("МАСТЕРСКАЯ","WORKBENCH"),33);
        s.T(-428,370,"/",22,Muted);s.T(-384,365,Armory.Name(w,east),34,Mint);
        s.T(447,375,g.Bomb.Enabled?L("БАЛАНС","BALANCE"):L("БОЙ","MATCH"),16,Muted);
        s.T(576,369,g.Bomb.Enabled?g.Money+L(" КР"," CR"):g.Pilot.XP+" XP",25,Gold);
        if(g.Career.Enabled&&w.Category>0)
        {
            int mastery=g.Career.Mastery;
            s.T(50,378,L("ОПЫТ ОРУЖИЯ","WEAPON XP"),15,Muted);
            s.T(206,376,mastery+" XP",18,Mint);
            if(g.Career.GunGain>0)s.T(330,376,"+"+g.Career.GunGain,16,Gold);
            s.Box(50,355,310,6,Line);
            double fill=Math.Min(100,mastery)*3.1;
            if(fill>0)s.Box(50,355,fill,6,Mint);
            foreach(int step in new[]{35,70,100})s.Box(49+3.1*step,352,3,12,mastery>=step?Gold:Muted);
        }
        s.Box(Back,341,1507,1,Line);
        for(int i=0;i<6;i++)
        {
            int x=Back+168*i;
            bool selected=i==(int)slot;
            s.Box(x,266,164,54,selected?Mint:hit=='1'+i?0x2B465A:Panel);
            s.T(x+12,287,(i+1).ToString(),15,selected?0x176154:Mint);
            s.T(x+35,285,SlotName((Socket)i,g.Language),17,selected?Bg:Ink);
        }
        DrawModel(s,g,preview,paint,hit);
        Stats(s,g,preview);
        s.Box(Back,-417,177,57,hit=='0'?Line:Panel);
        s.T(Back+19,-397,L("0  Арсенал","0  Arsenal"),19);
        s.Box(-558,-417,153,57,hit=='B'?Line:Panel);
        s.T(-541,-397,L("B  В бой","B  Return"),19);
        s.T(-372,-382,L("Тяните мышью для поворота","Drag to rotate"),16,Muted);
        s.T(-372,-407,L("Колесо меняет масштаб","Wheel to zoom"),16,Muted);
        s.Box(87,-410,163,46,hit=='R'?Line:Panel);
        s.T(100,-393,L("R  Сброс вида","R  Reset view"),16);
        string unit=g.Bomb.Enabled?L(" КР"," CR"):" XP";
        int Price(Module m)=>g.Bomb.Enabled?Mounts.Cost(m):Mounts.XP(m);
        int available=g.Bomb.Enabled?g.Money:slot==Socket.Perks?g.Pilot.XP:Math.Max(g.Pilot.XP,g.Career.Mastery);
        int n=Mounts.Count(w,slot);
        bool fixedOptic=slot==Socket.Optic&&(w.Id=="aug"||w.Shape=="sniper");
        bool IsInstalled(int i,Module m)=>slot==Socket.Finish?i==g.Front.Paint:
            slot==Socket.Perks?(g.Modules&m)!=0:(g.Modules&Mounts.Mask(slot))==m;
        bool Owned(Module m)=>m==Module.None||(g.Paid&m)!=0;
        s.Box(Right,-329,481,649,0x0C1925);
        s.Box(Right,316,481,4,Mint);
        s.T(295,265,SlotName(slot,g.Language).ToUpperInvariant(),26);
        s.T(295,223,n==1?fixedOptic?L("Встроено в корпус","Integrated into body"):L("Недоступно","Unavailable"):
            slot==Socket.Perks?L("Можно включить несколько","Choose multiple perks"):L("Выберите вариант для примерки","Select a variant to preview"),16,Muted);
        if(n>1)s.T(667,267,(b.IndexFor(w)+1)+" / "+n,17,Mint);
        for(int i=0;i<n;i++)
        {
            int y=Row(i);
            var m=slot==Socket.Finish?Module.None:Mounts.Options(w,slot)[i];
            bool current=i==b.IndexFor(w),live=IsInstalled(i,m),paid=Owned(m);
            int tone=current?Mint:hit==Option+i?Ink:Muted;
            s.Box(Right,y,481,63,current?0x1B4248:hit==Option+i?0x20384B:Panel);
            if(current)s.Box(Right,y,4,63,Mint);
            PartIcon(s,slot,m,i,tone,y+31,g);
            s.T(346,y+(slot==Socket.Feed||slot==Socket.Lower&&n>1?33:23),Name(w,slot,m,i,east,g.Language),18,current?Mint:Ink);
            if(slot==Socket.Feed)
            {
                double time=ReloadSeconds(g,m);
                string unitName=east?L(" ед."," units"):L(" патр."," rounds");
                s.T(346,y+10,Mounts.Capacity(w,m)+unitName+"    /    "+time.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+L(" с"," s"),15,Muted);
            }
            if(slot==Socket.Lower&&n>1)
            {
                string detail=m switch
                {
                    Module.VerticalGrip=>L("Отдача  −20%","Kick  −20%"),
                    Module.SupportGrip=>L("Разброс  −12%","Spread  −12%"),
                    Module.Arc=>L("СКМ  /  граната каждые 8 с","MMB  /  grenade every 8 s"),
                    _=>L("Штатные характеристики","Base handling")
                };
                s.T(346,y+10,detail,15,Muted);
            }
            if(n==1&&!fixedOptic)continue;
            if(live)s.Tick(716,y+31,Mint);
            else if(g.Career.Enabled&&slot!=Socket.Perks&&Price(m)>0&&g.Career.Mastery>=Price(m))
                s.T(626,y+24,L("Освоено","Mastered"),16,Mint);
            else if(paid||!g.Bomb.Enabled&&Price(m)<=available)
                s.T(626,y+24,L("Доступно","Ready"),16,Muted);
            else s.T(624,y+24,Price(m)+unit,16,Price(m)>available?Hot:Gold);
        }
        bool enough=Owned(part)||Price(part)<=available;
        bool disabling=slot==Socket.Perks&&(g.Modules&part)!=0;
        bool changed=paint!=g.Front.Paint||preview!=g.Modules;
        string heading=n==1?fixedOptic?L("ШТАТНАЯ ОПТИКА","FACTORY OPTIC"):L("НЕСОВМЕСТИМО","INCOMPATIBLE"):
            !changed?L("УСТАНОВЛЕНО","FITTED"):disabling?L("СНЯТИЕ","REMOVAL"):L("ПРИМЕРКА","PREVIEW");
        s.Box(293,-169,438,1,Line);
        s.T(296,-205,heading,15,changed?Gold:Mint);
        s.T(296,-244,Description(g,part),16);
        if(n>1&&g.Career.Enabled&&!enough&&slot!=Socket.Perks)
            s.T(296,-296,L("Подойдёт опыт оружия или матча","Weapon XP or match XP"),16,Gold);
        else if(slot==Socket.Feed&&n>1)
        {
            int cap=Mounts.Capacity(w,preview);
            int overflow=Math.Max(0,g.Ammo-cap);
            bool full=overflow+g.Reserve>w.Rule.Ammo.Limit;
            string detail=full?L("Излишек сверх лимита будет потерян","Ammo over the reserve limit is lost"):
                overflow>0?L("В запас вернётся ","Returned to reserve    ")+overflow:
                g.Ammo<cap?L("R    Дозарядить из запаса в бою","R    Top up from reserve in battle"):
                L("Ёмкость   ","Capacity    ")+cap;
            s.T(296,-296,detail,16,full?Hot:Muted);
        }
        else if(n>1)
            s.T(296,-296,L("↑ ↓  Выбор      Enter  Применить","↑ ↓  Select      Enter  Apply"),16,Muted);
        else if(fixedOptic)
            s.T(296,-296,L("ПКМ   Смотреть в прицел","RMB   Aim down sights"),16,Mint);
        bool action=changed&&enough&&n>1;
        s.Box(Right,-408,481,65,action?hit==13?Ink:Mint:Panel);
        string command=n==1?fixedOptic?L("Встроено","Integrated"):L("Нет крепления","No mount"):
            !changed?L("Установлено","Fitted"):!enough?L("Нужно ещё ","Need ")+(Price(part)-available)+unit:
            !Owned(part)&&g.Bomb.Enabled?L("Купить за ","Buy for ")+Price(part)+unit:
            slot==Socket.Finish?L("Покрасить","Paint"):part==Module.None||disabling?L("Снять","Remove"):L("Установить","Fit");
        s.T(298,-385,command,23,action?Bg:!enough?Hot:Muted);
        if(action)s.T(661,-382,"ENTER",16,0x175045);
        else if(n==1&&fixedOptic||n>1&&!changed)s.Tick(715,-376,Mint);
        Shop.Pointer(shapes,g.ShopPointer);
    }

    private static double ReloadSeconds(CombatSnapshot g,Module parts)=>
        g.Weapon.Reload*Mounts.Reload(parts)*(g.Bomb.Enabled?1:Tech.ReloadScale(g.Economy.Home.Mask)/g.Career.Rate(CareerRole.Assault));

    private static void Stats(Surface s,CombatSnapshot g,Module preview)
    {
        var w=g.Weapon;var h=WeaponHandling.Profile(w);
        string L(string a,string c)=>g.Language.Pick(a,c);
        s.Box(Back,-335,1004,110,Panel);
        void Metric(int i,string title,double before,double after,string suffix,double max,bool gain=false)
        {
            int x=Back+20+250*i;
            if(i!=0)s.Box(x-21,-319,1,78,Line);
            s.T(x,-257,title,15,Muted);
            bool changed=Math.Abs(after-before)>.0001;
            int accent=changed?(after>before==gain?Mint:Hot):Ink;
            string Number(double n)=>n.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
            s.T(x,-299,Number(after)+suffix,23,accent);
            if(changed)s.T(x+126,-295,(after>before?"+":"")+Number(after-before),17,accent);
            double fill=Math.Clamp(after/max,0,1)*208;
            s.Box(x,-319,208,4,Line);
            s.Box(x,-319,fill,4,changed?accent:0x7096AD);
            if(changed)s.Box(x+Math.Clamp(before/max,0,1)*208,-322,2,10,Ink);
        }
        double Optic(Module parts)=>w.Shape=="sniper"?1/Math.Tan(Mounts.AimFov(w,parts,2)*Math.PI/360):Math.Max(1,Mounts.Zoom(w,parts));
        if(g.Tuning.Slot==Socket.Feed)
            Metric(0,L("Ёмкость","Capacity"),Mounts.Capacity(w,g.Modules),Mounts.Capacity(w,preview),"",
                Mounts.Options(w,Socket.Feed).Max(m=>Mounts.Capacity(w,m)),true);
        else Metric(0,w.Shape=="sniper"?L("Макс. кратность","Max zoom"):L("Оптика","Magnification"),Optic(g.Modules),Optic(preview),"×",w.Shape=="sniper"?7:4,true);
        Metric(1,L("Перезарядка","Reload"),ReloadSeconds(g,g.Modules),ReloadSeconds(g,preview),L(" с"," s"),Math.Max(4,w.Reload*1.32));
        Metric(2,L("Отдача","Kick"),h.Kick*Mounts.Impulse(g.Modules),h.Kick*Mounts.Impulse(preview),"°",2.6);
        Metric(3,L("Разброс","Base spread"),h.BaseSpread*1000*Mounts.Scatter(g.Modules),h.BaseSpread*1000*Mounts.Scatter(preview),L(" мрад"," mrad"),Math.Max(10,h.BaseSpread*1300));
    }
}
