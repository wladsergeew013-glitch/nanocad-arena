namespace CadDustLab;
internal static class PassScreen
{
    private const int Ink=0xE8F3FF,Muted=0xA1BBCE,Mint=0x62F1D2,Gold=0xFFD577,Night=0x0A1623,Dim=0x122639;
    internal static int Action(V p)
    {
        if(p.Y>=244&&p.Y<302&&p.X>=-767&&p.X< -506)return 'L';
        if(p.X>=-766&&p.X< -310&&p.Y<=211)
        {
            int row=(int)((211-p.Y)/109);
            if(row>=0&&row<5&&211-row*109-p.Y<99)return '1'+row;
        }
        if(p.Y>=-353&&p.Y< -264&&p.X>=-281&&p.X<765)
            return p.X<231?13:p.X>245?'B':0;
        return 0;
    }
    internal static Frame Draw(CombatSnapshot g,OrderPass state)
    {
        int kind=state.Model;
        var home=g.Economy.Home;
        bool east=home.East,super=Titan.Is(kind);
        var lang=g.Language;
        string L(string a,string b)=>lang.Pick(a,b);
        int color=Banner.Color(east);
        var frame=new Frame(new(),g.PlayerEye,0,0);
        var shapes=frame.Polygons;var labels=frame.Labels;
        V tip=g.Front.Pointer;int hit=Action(tip);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(int x,int y,string text,int size=18,int c=Ink)=>labels.Add(new(new(x,y,90),text,size,c));
        R(-800,-450,1600,900,Night);
        R(-766,244,260,58,hit=='L'?0x2B4B5F:Dim);T(-744,264,L("L    К ангару","L    Hangar"),20,Mint);
        T(-466,260,L("ОСОБЫЕ ЗАКАЗЫ","SPECIAL ORDERS"),32);
        T(249,265,L("ЛИЧНЫЙ БАЛАНС","PERSONAL BALANCE"),17,Muted);
        T(511,260,state.Balance+L(" ОЗ"," OP"),30,Gold);
        for(int i=0;i<5;i++)
        {
            int model=OrderPass.Index(i,east),price=OrderPass.Price(model),y=112-i*109;
            bool selected=kind==model;
            R(-766,y,456,99,selected?0x204356:hit=='1'+i?0x20384C:Dim);
            if(selected)R(-766,y,6,99,Mint);
            T(-743,y+53,"0"+(i+1),18,selected?Mint:Muted);
            T(-685,y+52,Combat.ChassisName(model,east,lang),21);
            T(-685,y+20,Titan.Is(model)?L("Сверхтяжёлая","Superheavy"):model==3?L("Авиация","Aircraft"):
                L("Шасси ","Chassis ")+Combat.MinimumTech(model),16,selected?Mint:Muted);
            T(-449,y+51,price+L(" ОЗ"," OP"),18,state.Balance>=price?Gold:Muted);
            R(-450,y+25,118,4,0x334F61);
            if(state.Balance>0)R(-450,y+25,118*Math.Min(1,state.Balance/(double)price),4,Gold);
        }
        R(-281,-242,1046,453,Dim);
        R(-281,206,1046,5,color);
        R(-281,-242,605,448,0x132A3D);
        double yaw=.63+.29*Math.Sin(g.Time*.65),tilt=east&&kind==Titan.Colossus?.24:.39;
        V eye=new(Math.Sin(yaw)*Math.Cos(tilt),-Math.Cos(yaw)*Math.Cos(tilt),Math.Sin(tilt));
        V side=new(Math.Cos(yaw),Math.Sin(yaw),0),up=eye.Cross(side);
        var mesh=WorldArt.Vehicle(eye*450,east,kind,default,0,0,g.Time,equipment:state.Layout).ToArray();
        double l=1e6,r=-1e6,b=1e6,a=-1e6;
        foreach(var face in mesh)foreach(var v in face.Points)
        {
            double u=v.Dot(side),w=v.Dot(up);l=Math.Min(l,u);r=Math.Max(r,u);b=Math.Min(b,w);a=Math.Max(a,w);
        }
        double scale=Math.Min(547/Math.Max(1,r-l),382/Math.Max(1,a-b));
        V Project(V p)=>new(19+(p.Dot(side)-(l+r)*.5)*scale,-15+(p.Dot(up)-(a+b)*.5)*scale,0);
        shapes.Add(new(Enumerable.Range(0,40).Select(i=>new V(19+211*Math.Cos(i*Math.Tau/40),
            -20-(a-b)*scale*.44+23*Math.Sin(i*Math.Tau/40),0)).ToArray(),0x0C2030));
        foreach(var face in mesh)shapes.Add(new(face.Points.Select(Project).ToArray(),face.Color));
        T(351,157,Combat.ChassisName(kind,east,lang),30,color);
        string weapon=super?Titan.Primary(east,lang):Rig.Bastion(kind,east)?
            Rig.Name(1,state.Layout.Left.Kind,4,lang):Rig.Name(0,state.Layout.Main.Kind,kind,lang,east);
        T(351,112,weapon,20);T(351,80,super?east?L("2 тепловых луча","Twin thermal beams"):
            L("2 бортовые автопушки","Twin side autocannons"):L("Текущая комплектация","Current loadout"),18,Muted);
        R(351,52,378,2,0x2B475B);
        void Spec(int y,string key,string text){T(351,y,key,17,Muted);T(589,y,text,18);}
        Spec(12,L("Прочность","Hull"),Combat.HullCapacity(kind)+" HP");
        Spec(-24,L("Слоты техники","Vehicle slots"),Combat.Seats(kind,east).ToString());
        Spec(-60,L("Завод","Factory"),kind==3||super?"II":"I");
        Spec(-96,L("Технология","Research"),L("Шасси ","Chassis ")+Combat.MinimumTech(kind));
        if(super)Spec(-132,L("Радиус взрыва","Blast radius"),(state.Layout.Radius(kind)/36).ToString("0.#")+L(" м"," m"));
        T(351,-200,L("Посадка в кабину после выпуска","Board on delivery"),17,Mint);
        bool ready=state.Denied.Length==0;
        R(-281,-353,512,89,ready?hit==13?0x8FFFF1:Mint:0x1B3648);
        T(-258,-302,"ENTER    "+L("Заказать за ","Order for ")+OrderPass.Price(kind)+L(" ОЗ"," OP"),21,ready?Night:Ink);
        T(-258,-333,ready?L("Без расходов штаба","No HQ cost"):state.Denied,16,ready?0x103631:Gold);
        if(super)
        {
            bool team=state.Funds.Length==0;
            R(246,-353,519,89,team&&hit=='B'?0x544C3B:0x233141);
            T(268,-302,"B    "+L("За счёт штаба","HQ order")+"   "+Combat.Prices[6+kind]+L(" ВЛ   "," INF   ")+Combat.Energy[6+kind]+L(" Э"," E"),19,Gold);
            T(268,-333,team?L("Спишет влияние и энергию","Costs influence and energy"):state.Funds,16,team?Ink:Muted);
        }
        else
        {
            T(269,-304,L("Техника за ресурсы команды","Regular factory orders"),19,Muted);
            T(269,-334,L("L   Вернуться в ангар","L   Return to hangar"),17,Mint);
        }
        T(-764,-406,g.Notice.Length!=0?g.Notice:
            L("Убийство   +100 ОЗ     /     Техника   +200 ОЗ     /     Бонус за серию. Баланс действует до конца матча.",
              "Kill   +100 OP     /     Vehicle   +200 OP     /     Streak bonus. Your balance lasts until the end of the match."),17,g.Notice.Length!=0?Gold:Muted);
        CommandScreen.Header(g,shapes,labels);
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},Ink));
        return frame;
    }
    internal static void Medal(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot g)
    {
        var entry=g.Badge;double age=g.Time-entry.At;
        if(entry.Kind==Citation.None||age<0||age>=2.7||g.Dead||g.Score||g.Menu>=0||g.Paused||g.Calls.Open)return;
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        double appear=Math.Min(Math.Min(age/.14,1),(2.7-age)/.19);
        int y=(g.Drive.Active?-210:-331)-(int)(21*Math.Pow(1-appear,2));
        bool vehicle=entry.Kind is Citation.Vehicle or Citation.Superheavy;
        int accent=vehicle||entry.Kind==Citation.Streak?Gold:Mint;
        int x=-188;
        void Box(int dx,int dy,int w,int h,int c)=>PortHud.Box(shapes,x+dx,y+dy,w,h,c);
        void Text(int dx,int dy,string text,int size,int c)=>labels.Add(new(new(x+dx,y+dy,90),text,size,c));
        void Badge(int c,params int[] pts)
        {
            V[] p=new V[pts.Length/2];
            for(int i=0;i<p.Length;i++)p[i]=new(x+pts[i*2],y+pts[i*2+1],0);
            shapes.Add(new(p,c));
        }
        Badge(Night,-43,26,-18,45,436,45,450,31,450,-26,-18,-26,-43,-8);
        Box(42,43,(int)(391*(1-age/2.7)),2,accent);
        Badge(accent,-19,10,-16,-35,0,-24,16,-35,19,10);
        void Crest(int r,int c)=>shapes.Add(new(Enumerable.Range(0,8).Select(i=>new V(x+r*Math.Cos(i*Math.PI/4),
            y+14+r*Math.Sin(i*Math.PI/4),0)).ToArray(),c));
        Crest(32,accent);Crest(28,Dim);
        if(vehicle)
        {
            Badge(accent,-17,13,-12,18,11,18,17,13,13,6,-13,6);
            Box(-7,19,14,5,accent);Box(4,22,14,3,accent);Box(-11,9,22,3,Night);
        }
        else
        {
            for(int i=0;i<2;i++){int u=i*11+6;Badge(accent,-15,u,-15,u+7,0,u+14,15,u+7,15,u,0,u+7);}
        }
        string title=entry.Kind switch{
            Citation.Double=>L("ДВОЙНОЕ УБИЙСТВО","DOUBLE KILL"),Citation.Triple=>L("МУЛЬТИУБИЙСТВО","MULTI KILL"),
            Citation.Streak=>L("БЕЗ ПОТЕРЬ","UNBROKEN"),Citation.Superheavy=>L("ИСТРЕБИТЕЛЬ ГИГАНТОВ","GIANT SLAYER"),
            Citation.Vehicle=>L("ТЕХНИКА УНИЧТОЖЕНА","VEHICLE DESTROYED"),_=>L("ПРОТИВНИК УБИТ","ENEMY DOWN")};
        Text(48,12,title,18,Ink);
        if(entry.Count>0)Text(48,-14,L("Серия   ","Streak   ")+entry.Count,15,accent);
        else Text(48,-14,L("Личный заказ","Personal order"),15,accent);
        Text(206,-14,"+"+entry.Points+L(" ОЗ"," OP"),15,Gold);
        if(entry.Bonus>0)Text(323,9,"+"+entry.Bonus+" XP",17,accent);
    }
}
