namespace CadDustLab;

internal static class BuildPanel
{
    internal const int Direct=500,Crew=501;
    private const int Ink=0xEBF6FF,Gold=0xFFDC76,Mint=0x5FF3D4,Panel=0x1C3347,
        Muted=0xA7BECF,Blue=0x59BDFE,Bg=0x091521;
    private static int X(int i)=>82+338*(i%2);
    private const int CardHeight=55;
    private static int Y(int i)=>103-60*(i/2);
    internal static int Hit(V p)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(In(82,169,329,49))return Direct;
        if(In(420,169,329,49))return Crew;
        if(In(82,-317,667,57))return 13;
        if(In(82,-245,329,45))return 'F';
        if(In(-244,-290,240,39))return 'N';
        if(In(420,-245,329,45))return 'X';
        if(In(420,225,329,46))return '9';
        for(int i=0;i<8;i++)if(In(X(i),Y(i),329,CardHeight))return '1'+i;
        return 0;
    }
    private static void Glyph(List<ScreenPolygon> list,V spot,int i,int tone)
    {
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,spot.X+x,spot.Y+y,w,h,c);
        void Line(double x,double y,double a,double b,double width=4)=>
            DraftGeometry.AddLine(list,spot+new V(x,y,0),spot+new V(a,b,0),tone,width);
        if(i==6)
        {
            R(-18,-5,20,7,tone);R(-11,-12,7,21,tone);
            for(int j=0;j<2;j++)
            {
                int x=7+8*j;
                R(x,-12,5,16,Gold);R(x+1,5,3,4,Gold);
            }
            R(-18,-18,38,3,Muted);
        }
        else if(i==7)
        {
            R(-20,-14,40,9,Muted);R(-20,-4,9,14,Muted);R(11,-4,9,14,Muted);
            R(-8,-4,16,11,tone);Line(0,4,12,16,5);R(-5,-1,6,3,Bg);
        }
        else if(i==2)
        {
            Line(7,19,-6,0,9);Line(-6,0,8,0,6);Line(8,0,-6,-19,8);
        }
        else if(i==1)
        {
            for(int j=-1;j<2;j++)
            {R(j*13-5,-12,10,22,tone);R(j*13-5,6,10,2,Bg);}
            R(-21,-16,42,3,tone);
        }
        else if(i is 0 or 3)
        {
            R(-20,-14,40,18,tone);R(-23,4,46,5,tone);
            R(-14,-4,28,5,Bg);R(-5,-14,10,7,Bg);
            if(i==3){R(-2,9,4,14,tone);R(-7,13,14,5,tone);}
        }
        else if(i==4)
        {
            R(-2,-16,4,34,tone);R(-16,-17,32,5,tone);R(-15,-9,30,6,tone);
            R(1,5,16,12,tone);R(-8,1,6,4,tone);
        }
        else
        {
            R(-20,-16,40,6,tone);R(-11,-9,22,17,tone);R(-15,8,30,6,tone);
            R(-3,-8,6,11,Bg);R(-21,4,5,15,tone);R(16,4,5,15,tone);
        }
    }
    internal static void Routes(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var v=g.Field.View;
        foreach(var job in g.Projects)
        {
            if(job.East!=g.Economy.Home.East)continue;
            var target=v.Plot(job.Target);var p=v.Plot(job.Feet);
            int color=job.Paused?0xFF7750:job.Directed?Gold:Mint;
            if((p-target).Length>12)CommandScreen.Dash(shapes,p,target,color);
            CommandScreen.Bracket(shapes,target,22,color);
            if((g.Field.Build>0||v.Level>0)&&TacticalView.Contains(target))
            {
                double x=Math.Clamp(target.X-48,-730,-121),y=target.Y>145?target.Y-58:target.Y+32;
                PortHud.Box(shapes,x,y,107,22,Bg);
                PortHud.Box(shapes,x,y,4,22,color);
                string text=job.Worker<0?g.Language.Pick("Пауза ","Paused ")+job.Progress+"%":(job.Worker==0?g.Language.Pick("Вы","You"):"#"+job.Worker)+"  "+(job.Paused?g.Language.Pick("Пауза","Pause"):job.Progress>0?
                    job.Progress+"%":g.Language.Pick("В пути","En route"));
                labels.Add(new(new V(x+9,y+6,90),text,14,color));
            }
        }
        if(g.Field.Build>0&&g.Blueprint.Target is {} site&&!g.Blueprint.CanCancel)
        {
            var p=v.Plot(site);
            CommandScreen.Bracket(shapes,p,23,g.Blueprint.Ready?Gold:0xFA7C55);
        }
    }
    internal static void Footer(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        bool over=Hit(g.Front.Pointer)=='N';
        PortHud.Box(shapes,-244,-290,240,39,over?Mint:Panel);
        labels.Add(new(new V(-226,-276,90),L("N   К карте","N   Back to map"),16,over?Bg:Mint));
        labels.Add(new(new V(-742,-324,90),g.Blueprint.CanCancel?L("F   К стройке    X   Отозвать    R   Сменить исполнителя","F   Locate    X   Cancel    R   Switch builder"):L("ЛКМ   Подтвердить    R   Исполнитель    M   Назад","LMB   Confirm     R   Builder     M   Back"),17,Ink));
    }
    internal static void Draw(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var state=g.Blueprint;var h=g.Economy.Home;
        var job=g.Projects.FirstOrDefault(b=>b.East==h.East&&b.Worker==state.Engineer);
        bool active=state.Delegated&&job.Worker>0;
        int hover=Hit(g.Front.Pointer);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int paint)=>PortHud.Box(shapes,x,y,w,h,paint);
        void T(double x,double y,string text,int height=16,int c=Ink)=>labels.Add(new(new V(x,y,90),text,height,c));
        T(84,248,L("СТРОИТЕЛЬСТВО","CONSTRUCTION"),21);
        T(85,226,L("Генераторы  ","Generators  ")+h.Generator+" / "+g.Grid.Length,15,Gold);
        R(420,225,329,46,g.Field.Build==9?0x503E23:hover=='9'?0x394552:Panel);
        R(420,225,4,46,Gold);
        T(441,242,L("9    Металл   /   Разбор","9    Metal   /   Salvage"),18,Gold);
        for(int k=0;k<2;k++)
        {
            bool selected=(k==1)==state.Delegated;
            int x=X(k),color=selected?Mint:Muted;
            R(x,169,329,49,selected?0x205261:hover==Direct+k?0x325877:Panel);
            R(x,169,329,3,color);
            T(x+15,187,k==0?L("Своими руками","Field tool"):L("Инженер","Engineer")+
                (state.Engineer>0?"   #"+state.Engineer:""),18,g.Dead&&k==0?0x70869A:color);
            T(x+288,187,"R",15,Muted);
        }
        string[] titles={L("Бункер","Bunker"),L("Укрытие","Cover"),L("Генератор","Generator"),
            h.East?L("Ремонтный узел","Repair relay"):L("Автобашня","Sentry"),L("Редут флага","Flag post"),L("Башня базы","HQ tower"),
            L("Бот снабжения","Supply bot"),L("Огневая ячейка","Gunport")};
        for(int i=0;i<titles.Length;i++)
        {
            bool selected=i+1==g.Field.Build;
            int x=X(i),y=Y(i);
            int color=i is 2 or 5?Gold:i is 0 or 1?Blue:Mint;
            int lvl=i==5?h.TowerLevel+1:1;
            var (cash,energy)=WorkSpecs.Price(WorkSpecs.Items[i],lvl);
            R(x,y,329,CardHeight,selected?0x2A5065:hover=='1'+i?0x29465F:Panel);
            R(x,y,4,CardHeight,selected?Mint:0x35526A);
            R(x+12,y+4,50,47,0x102336);
            Glyph(shapes,new V(x+37,y+27,0),i,color);
            T(x+74,y+30,titles[i],17,selected?Mint:Ink);
            T(x+297,y+30,(i+1).ToString(),16,Muted);
            Resources.Price(g,shapes,labels,x+74,y+8,cash,energy,WorkSpecs.Metal(WorkSpecs.Items[i]),15);
            if(i>=4)T(x+282,y+8,L("ИНЖ","ENG"),13,Mint);
        }
        int tone=state.CanCancel?Gold:state.Ready?Mint:Muted;
        R(82,-182,667,99,Bg);R(82,-182,5,99,tone);
        if(active)
        {
            T(101,-116,(job.Worker==0?L("Вы","You"):"#"+job.Worker)+"   /   "+job.Title(g.Language),18,Mint);
            T(509,-116,job.State(g.Language),16,Gold);
            string price=WorkSpecs.Cost(job.Kind,job.Cash,job.Energy,g.Language);
            T(101,-150,job.Kind==Purchase.Reclaim?L("Инженер на задании","Field assignment"):
                job.Kind==Purchase.Transit?L("Завод   /   ","Plant   /   ")+price:job.Directed?L("Отложено   ","Reserved   ")+price:
                L("Авторежим   /   ","Auto   /   ")+price,16);
            T(508,-150,Math.Ceiling(((job.Feet-job.Target) with{Z=0}).Length/36)+L(" м до цели"," m to site"),15,Muted);
            R(100,-171,627,6,Panel);R(100,-171,6.27*job.Progress,6,Gold);
        }
        else
        {
            T(102,-118,state.Location.Length>0?state.Location:L("Место строительства","Construction site"),19,Ink);
            string use=g.Field.Build switch
            {
                1=>L("Укреплённая позиция рядом с флагом","Fortified position near the flag"),
                2=>L("Барьер на подходе к сектору","Barrier on the approach to a sector"),
                3=>L("На энергоузле E. До трёх уровней выработки","Power node E. Up to three production levels"),
                4=>h.East?L("Ремонтный модуль для бункера","Install a repair relay on a bunker"):
                    L("Автоматическая оборона бункера","Automatic bunker defense"),
                5=>L("Блокирует захват до разрушения","Prevents capture until destroyed"),
                7=>L("Патроны и +7 HP/с после 3 с без попаданий","Ammo and +7 HP/s after 3 s without damage"),
                9=>L("М1–М3 дают +9 М за 5 с. Остовы и чужие стены — разовый сбор.","M1–M3 give +9 M / 5 s. Recycle enemy walls or wrecks once."),
                8=>h.East?L("Для укрытия. Ворота и турель   /   6 урона за 0,75 с","Cover upgrade. Gate + gun   /   6 damage every 0.75 s"):
                    L("Для укрытия. Ворота и турель   /   12 урона за 0,5 с","Cover upgrade. Gate + gun   /   12 damage every 0.5 s"),
                _=>L("Оборона штаба. Модернизация до уровня 3","Defend headquarters. Upgrade to level 3")
            };
            T(102,-153,use,16,Muted);
        }
        R(82,-245,329,45,hover=='F'?0x335B75:Panel);
        T(103,-228,active?L("F    К стройке","F    Locate job"):L("F    К инженеру","F    Find engineer"),17,state.Engineer>0?Mint:Muted);
        R(420,-245,329,45,state.CanCancel?(hover=='X'?0x7B4544:0x492F37):Panel);
        T(440,-228,L("X    Отозвать заказ","X    Cancel job"),17,state.CanCancel?0xFFA377:0x7991A4);
        R(82,-317,667,57,state.Ready?(hover==13?0x94FCE8:Mint):0x243B50);
        string go=state.CanCancel?L("Заказ в работе","Order active"):
            !state.Ready?state.State:state.Delegated?L("Назначить    /    ","Assign    /    ")+state.Location:
            L("Отметить    /    ","Mark    /    ")+state.Location;
        T(104,-295,go,state.Ready||state.CanCancel?19:16,state.Ready?Bg:state.CanCancel?Gold:Ink);
        if(state.Ready)T(667,-295,"ENTER",16,Bg);
    }
}
