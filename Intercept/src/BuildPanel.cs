namespace CadDustLab;

internal static class BuildPanel
{
    internal const int Direct=500,Crew=501;
    private const int Ink=0xEBF6FF,Gold=0xFFDC76,Mint=0x5FF3D4,Panel=0x1C3347,
        Muted=0xA7BECF,Blue=0x59BDFE,Bg=0x091521;
    private static int X(int i)=>82+338*(i%2);
    private static int Y(int i)=>86-79*(i/2);
    internal static int Hit(V p)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(In(82,169,329,49))return Direct;
        if(In(420,169,329,49))return Crew;
        if(In(82,-317,667,57))return 13;
        if(In(82,-245,329,45))return 'F';
        if(In(-244,-290,240,39))return 'N';
        if(In(420,-245,329,45))return 'X';
        for(int i=0;i<6;i++)if(In(X(i),Y(i),329,71))return '1'+i;
        return 0;
    }
    private static void Glyph(List<ScreenPolygon> list,V spot,int i,int tone)
    {
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,spot.X+x,spot.Y+y,w,h,c);
        void Line(double x,double y,double a,double b,double width=4)=>
            DraftGeometry.AddLine(list,spot+new V(x,y,0),spot+new V(a,b,0),tone,width);
        if(i==2)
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
                string text="#"+job.Worker+"  "+(job.Paused?g.Language.Pick("Пауза","Pause"):job.Progress>0?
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
        T(492,249,L("ГЕНЕРАТОРЫ  ","GENERATORS  ")+h.Generator+" / 3",17,Gold);
        for(int k=0;k<2;k++)
        {
            bool selected=(k==1)==state.Delegated;
            int x=X(k),color=selected?Mint:Muted;
            R(x,169,329,49,selected?0x205261:hover==Direct+k?0x325877:Panel);
            R(x,169,329,3,color);
            T(x+15,187,k==0?L("Штаб   /   Сразу","HQ   /   Instant"):L("Инженер","Engineer")+
                (state.Engineer>0?"   #"+state.Engineer:""),18,g.Dead&&k==0?0x70869A:color);
            T(x+288,187,"R",15,Muted);
        }
        string[] titles={L("Бункер","Bunker"),L("Укрытие","Cover"),L("Генератор","Generator"),
            h.East?L("Ремонтный узел","Repair relay"):L("Автобашня","Sentry"),L("Редут флага","Flag post"),L("Башня базы","HQ tower")};
        for(int i=0;i<6;i++)
        {
            bool selected=i+1==g.Field.Build;
            int x=X(i),y=Y(i);
            int color=i is 2 or 5?Gold:i is 0 or 1?Blue:Mint;
            int lvl=i==5?h.TowerLevel+1:1;
            var (cash,energy)=WorkSpecs.Price(WorkSpecs.Items[i],lvl);
            R(x,y,329,71,selected?0x2A5065:hover=='1'+i?0x29465F:Panel);
            R(x,y,4,71,selected?Mint:0x35526A);
            R(x+12,y+9,54,54,0x102336);
            Glyph(shapes,new V(x+39,y+36,0),i,color);
            T(x+78,y+42,titles[i],18,selected?Mint:Ink);
            T(x+297,y+42,(i+1).ToString(),16,Muted);
            T(x+78,y+14,cash+L(" ВЛ"," INF")+(energy>0?"  "+energy+L(" Э"," E"):""),15,Gold);
            if(i>=4)T(x+257,y+14,L("ИНЖ","ENG"),14,Mint);
        }
        int tone=state.CanCancel?Gold:state.Ready?Mint:Muted;
        R(82,-182,667,99,Bg);R(82,-182,5,99,tone);
        if(active)
        {
            T(101,-116,"#"+job.Worker+"   /   "+job.Title(g.Language),18,Mint);
            T(509,-116,job.State(g.Language),16,Gold);
            string price=job.Cash+L(" ВЛ"," INF")+(job.Energy>0?"  "+job.Energy+L(" Э"," E"):"");
            T(101,-150,job.Kind==Purchase.Transit?L("Завод   /   ","Plant   /   ")+price:job.Directed?L("Отложено   ","Reserved   ")+price:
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
            L("Построить    /    ","Build    /    ")+state.Location;
        T(104,-295,go,state.Ready||state.CanCancel?19:16,state.Ready?Bg:state.CanCancel?Gold:Ink);
        if(state.Ready)T(667,-295,"ENTER",16,Bg);
    }
}
