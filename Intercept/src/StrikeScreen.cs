namespace CadDustLab;

internal static class StrikeScreen
{
    private const int night=0x07121C,panel=0x102333,blue=0x203D52,ink=0xEAF5FF,muted=0xAAC0D0,
        mint=0x6DEBCF,gold=0xFFCE73,red=0xFF795B;

    private static void Segment(List<ScreenPolygon> shapes,V a,V b,int color,double w=2)
    {
        if((a-b).Length>.01)DraftGeometry.AddLine(shapes,a,b,color,w);
    }
    private static void Arc(List<ScreenPolygon> shapes,V p,double r,int c,double a=0,double width=Math.Tau,bool dash=false)
    {
        int count=width>=Math.Tau?32:16;
        V Tip(int i)=>p+new V(Math.Cos(a+width*i/count),Math.Sin(a+width*i/count),0)*r;
        for(int i=0;i<count;i+=dash?2:1)Segment(shapes,Tip(i),Tip(i+1),c,1.8);
    }

    private static void Arrow(List<ScreenPolygon> list,V a,V b,int color)
    {
        if((b-a).Length<3)return;
        var d=(b-a).Unit;
        var n=new V(-d.Y,d.X,0);
        double size=Math.Min(9,(b-a).Length*.4);
        Segment(list,a,b-d*(size*.4),color,2.1);
        list.Add(new(new[]{b,b-d*size+n*(size*.58),b-d*size-n*(size*.58)},color));
    }

    internal static void Symbol(List<ScreenPolygon> list,V p,bool line,int c)
    {
        if(line)
        {
            for(int i=-1;i<=1;i++)
            {
                V q=p+new V(7,-7,0)*i;
                Arrow(list,q-new V(14,14,0),q+new V(14,14,0),c);
            }
        }
        else
        {
            Arc(list,p,17,c);Arc(list,p,6,c);
            for(int i=0;i<4;i++)
            {
                var d=new V(Math.Cos(i*Math.PI/2),Math.Sin(i*Math.PI/2),0);
                Segment(list,p+d*11,p+d*24,c);
            }
        }
    }

    private static void Outline(List<ScreenPolygon> list,V a,V b,double r,int color,bool dash)
    {
        if((a-b).Length<.1)
        {
            Arc(list,a,r,color,dash:dash);
            for(int i=0;i<4;i++)
            {
                double angle=i*Math.PI/2;
                V d=new(Math.Cos(angle),Math.Sin(angle),0);
                Segment(list,a+d*(r*.69),a+d*(r+4),color);
            }
        }
        else
        {
            V d=(b-a).Unit;
            double angle=Math.Atan2(d.Y,d.X);
            var n=new V(-d.Y,d.X,0)*r;
            Arc(list,a,r,color,angle+Math.PI*.5,Math.PI,dash);
            Arc(list,b,r,color,angle-Math.PI*.5,Math.PI,dash);
            Segment(list,a+n,b+n,color);Segment(list,a-n,b-n,color);
            Arrow(list,a,b,color);
        }
        PortHud.Box(list,a.X-2,a.Y-2,4,4,color);
    }

    private static void DrawLeg(List<ScreenPolygon> list,TacticalView view,CruiserLeg leg,double time,int color)
    {
        if(time>=leg.Arrival)return;
        double start=Math.Max(time,leg.Start),span=leg.Arrival-start;
        var prev=view.Plot(leg.Fly(start).Point);
        for(int i=1;i<=16;i++)
        {
            var next=view.Plot(leg.Fly(start+span*i/16).Point);
            if(i==16)Arrow(list,prev,next,color);
            else Segment(list,prev,next,color,1.65);
            prev=next;
        }
    }

    internal static void Incoming(List<ScreenPolygon> list,CombatSnapshot game,TacticalView view)
    {
        if(game.Cruiser is {} ship)
        {
            int color=ship.Side==(game.PlayerTeam==Team.T?1:-1)?mint:red;
            V center=view.Plot(ship.Patrol);
            if(ship.Hull>0)
            {
                if(ship.Course is {} leg)DrawLeg(list,view,leg,game.Time,color);
                Arc(list,center,view.Scale*CruiserView.Radius,color,dash:true);
                if(ship.Mark is {} pin)Arc(list,view.Plot(pin),view.Scale*CruiserView.Blast,color);
            }
            MapIcons.Cruiser(list,view.Plot(ship.Pose(game.Time).Center),13,ship.Side<0,color);
        }
        foreach(var wave in game.Incoming)
        {
            int c=wave.Side==(game.PlayerTeam==Team.T?1:-1)?gold:red;
            Outline(list,view.Plot(wave.From),view.Plot(wave.To),view.Scale*wave.Radius,c,false);
            var dot=view.Plot(wave.Impacts[Math.Min(wave.Done,wave.Impacts.Length-1)]);
            Arc(list,dot,4+Math.Abs(Math.Sin(game.Time*5))*4,c);
        }
    }

    internal static void Warning(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot g)
    {
        if(!g.Drive.Active)foreach(var pod in g.Pods)
        {
            if(!CapsuleHull.Under(pod.Position,g.PlayerEye,false))continue;
            double remaining=Math.Max(0,pod.Arrival-g.Time);
            PortHud.Box(list,-226,199,452,46,night);
            PortHud.Box(list,-226,199,5,46,red);
            PortHud.Box(list,-221,199,447*Math.Clamp(remaining/DropPod.Duration,0,1),3,red);
            labels.Add(new(new(-204,215,90),g.Language.Pick("КАПСУЛА   /   ОТОЙДИТЕ","DROP POD   /   GET CLEAR"),18,red));
            labels.Add(new(new(135,215,90),remaining.ToString("0.0")+g.Language.Pick(" с"," s"),18,ink));
            return;
        }
        if(g.Cruiser is {Mark:V pin} c&&c.Side!=(g.PlayerTeam==Team.T?1:-1)&&
            AirPass.Span(pin,g.PlayerEye)<CruiserView.Blast+66&&(!g.Drive.Active||g.Economy.Home.Unit!=3))
        {
            double left=Math.Max(0,c.Fires-g.Time);
            PortHud.Box(list,-226,199,452,46,night);
            PortHud.Box(list,-226,199,5,46,red);
            PortHud.Box(list,-221,199,447*Math.Clamp(left/CruiserView.Lead,0,1),3,red);
            labels.Add(new(new(-204,215,90),g.Language.Pick("КРЕЙСЕР   /   ОТОЙДИТЕ","CRUISER   /   GET CLEAR"),18,red));
            labels.Add(new(new(135,215,90),left.ToString("0.0")+g.Language.Pick(" с"," s"),18,ink));
            return;
        }
        bool friendly=true;
        AirPass? nearest=null;
        double distance=double.MaxValue;
        foreach(var wave in g.Incoming)
        {
            var d=wave.Distance(g.PlayerEye)-wave.Radius;
            bool ally=wave.Side==(g.PlayerTeam==Team.T?1:-1);
            if(d>340||nearest!=null&&(friendly==ally?d>=distance:ally))continue;
            nearest=wave;friendly=ally;distance=d;
        }
        if(nearest is not {} path)return;
        string L(string a,string b)=>g.Language.Pick(a,b);
        int color=friendly?gold:red;
        double seconds=path.At-g.Time;
        string note=seconds>0?seconds.ToString("0.0")+L(" с"," s"):L("УДАР","IMPACT");
        string call=friendly?L("СОЮЗНАЯ АВИАЦИЯ","FRIENDLY AIR SUPPORT"):distance<0?
            L("НАЛЁТ   /   ПОКИНЬТЕ ЗОНУ","AIR RAID   /   GET CLEAR"):L("РЯДОМ АВИАУДАР","AIR STRIKE NEARBY");
        PortHud.Box(list,-226,199,452,46,night);
        PortHud.Box(list,-226,199,5,46,color);
        PortHud.Box(list,-221,199,447*Math.Clamp(seconds/AirPass.Warning,0,1),3,color);
        labels.Add(new(new(-204,215,90),call,18,color));
        labels.Add(new(new(135,215,90),note,18,ink));
        V delta=path.Nearest(g.PlayerEye)-g.PlayerEye;
        if(!friendly&&Math.Abs(delta.X)+Math.Abs(delta.Y)>2)
        {
            double angle=Math.Atan2(delta.X,delta.Y)-g.PlayerYaw;
            var away=new V(-Math.Sin(angle),-Math.Cos(angle),0);
            var p=new V(0,0,0);
            Arrow(list,p+away*61,p+away*87,mint);
        }
    }

    private static void Contact(List<ScreenPolygon> list,V p,double r,int c)
    {
        var up=new V(0,r,0);var right=new V(r,0,0);
        list.Add(new(new[]{p+up*1.3,p+right*1.3,p-up*1.3,p-right*1.3},night));
        list.Add(new(new[]{p+up,p+right,p-up,p-right},c));
    }
    internal static bool Plotted(CombatSnapshot g,ActorView actor)=>actor.Fall==0&&
        (actor.IsCt==(g.PlayerTeam==Team.CT)||actor.Veil<.6&&g.Seen(actor.Eye));
    internal static Frame Render(PlanDrawing plan,CombatSnapshot g)
    {
        var list=new List<ScreenPolygon>(768);
        var labels=new List<ScreenLabel>(36);
        var pointer=g.Calls.Pointer;
        var target=g.Calls.Strike;
        var view=target.View;
        V Plot(V p)=>view.Plot(p);
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string text,double height=19,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        R(-800,-450,1600,900,night);
        R(-762,-318,954,602,blue);
        R(215,-318,545,602,panel);
        bool line=target.Slot==6,ship=target.Slot==7,ready=target.Ready;
        bool redirect=target.Redirect>0;
        var vessel=g.Cruiser.GetValueOrDefault();
        int valid=target.Problem.Length>0?red:ready&&!target.Blind?mint:gold;
        T(-757,370,L("ПОЛЕВАЯ ПОДДЕРЖКА","FIELD SUPPORT"),18,mint);
        T(-759,307,redirect?L("Курс крейсера","Cruiser course"):ship?L("Боевой крейсер","Battlecruiser"):line?L("Проход по линии","Strafing run"):L("Удар по площади","Area strike"),39);
        T(242,366,redirect?L("ПРИКАЗ   /   ПАТРУЛЬ","ORDER   /   PATROL"):L("ВЫЗОВ    /    ","REQUEST    /    ")+"0"+target.Slot,17,muted);
        T(242,311,redirect?vessel.Hull+" HP   /   "+Math.Ceiling(vessel.Remaining(g.Time))+L(" с"," s"):
            L("Серия    ","Streak    ")+g.Calls.Run,27);
        if(ship)WorldArt.CargoCard(list,7,g.PlayerTeam==Team.CT,676,335,1.05);
        else Symbol(list,new V(696,340,0),line,gold);
        bool east=g.PlayerTeam==Team.CT;
        // Preserve the faction palette on HQs, flags, troops and vehicles.
        // Shape, not another red/green convention, distinguishes allegiance.
        MapIcons.Infantry(list,new V(-237,323,0),8,Banner.Color(east));
        T(-218,316,L("Свои","Allies"),17,Banner.Color(east));
        Contact(list,new V(-126,323,0),9,Banner.Color(!east));
        T(-108,316,L("Враг","Enemy"),17,Banner.Color(!east));
        Arrow(list,new(-9,316,0),new(2,331,0),ink);T(16,316,L("Вы","You"),17);
        int first=list.Count,firstText=labels.Count;
        var picture=g with{Field=g.Field with{View=view}};
        plan.Terrain.Paint(list,picture);
        foreach(bool side in new[]{false,true})
        {
            V h=Plot(Strongholds.Position(side));
            Arc(list,h,342*view.Scale,0x966659,dash:true);
            R(h.X-8,h.Y-8,16,16,Banner.Color(side));
            T(h.X+12,h.Y-4,L("ШТАБ","HQ"),11,muted);
        }
        foreach(var s in g.Sectors)
        {
            V q=Plot(s.Center);
            int c=s.Owner==0?ink:Banner.Owner(s.Owner);
            R(q.X-10,q.Y-10,20,20,night);R(q.X-10,q.Y+8,20,2,c);
            T(q.X-4,q.Y-6,s.Name,13,c);
        }
        foreach(var a in g.Actors)
        {
            if(!Plotted(g,a))continue;
            V p=Plot(a.Eye);
            if(a.IsCt==east)MapIcons.Infantry(list,p,5,Banner.Color(east));
            else Contact(list,p,6.6,Banner.Color(!east));
        }
        void Unit(BaseView unit)
        {
            if(unit.Unit==0||unit.East!=east&&!g.Seen(unit.Position))return;
            var at=Plot(unit.Position);
            int c=Banner.Color(unit.East);
            if(unit.East!=east)Contact(list,at,15,c);
            MapIcons.Vehicle(list,at,9,unit.Unit,c);
        }
        Unit(g.Economy.Home);Unit(g.Economy.Rival);
        foreach(var unit in g.OtherVehicles)Unit(unit);
        var you=Plot(g.PlayerEye);
        var forward=new V(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
        Arc(list,you,13,night);Arc(list,you,11,ink);
        Arrow(list,you-forward*5,you+forward*14,ink);
        Incoming(list,g,view);
        if((target.From??target.Hover) is {} firstMark)
        {
            if(target.Course is {} route)DrawLeg(list,view,route,g.Time,valid);
            var a=Plot(firstMark);
            V b=line&&target.From!=null?Plot(target.To??target.Hover??firstMark):a;
            Outline(list,a,b,(ship?CruiserView.Radius:line?AirPass.HalfWidth:AirPass.AreaRadius)*view.Scale,valid,!ready);
        }
        MapCrop.Apply(list,first,labels,firstText);
        for(int i=first;i<list.Count;i++)
            list[i]=list[i] with{Points=Array.ConvertAll(list[i].Points,StrikeSelection.FromChart)};
        for(int i=firstText;i<labels.Count;i++)
            labels[i]=labels[i] with{Position=StrikeSelection.FromChart(labels[i].Position) with{Z=90},Height=labels[i].Height*1.3};

        R(215,279,545,5,valid);
        T(243,229,L("НАВЕДЕНИЕ","TARGETING"),18,muted);
        int step=target.From==null?1:line&&target.To==null?2:3;
        string title=redirect?(step==3?L("Подтвердите курс","Confirm new course"):L("Куда лететь?","Choose a destination")):step==3?L("Проверить и вызвать","Review and confirm"):step==2?
            L("Укажите конец","Choose an end point"):line?L("Укажите начало","Choose a start point"):L("Укажите центр","Choose a center");
        T(242,177,title,28);
        T(243,135,redirect?L("Приоритет целей в радиусе 25 м","Priority within a 25 m radius"):
            ship?L("Приоритет 25 м    ·    патруль 36 с","25 m priority    ·    36 s patrol"):line?L("Длина 8–36 м    ·    ширина 7 м","Length 8–36 m    ·    Width 7 m"):L("Радиус 7 м    ·    7 зарядов","7 m radius    ·    7 charges"),19);
        T(243,100,redirect?(target.Course is {} flight?L("До нового района    ","Flight time    ")+flight.Duration.ToString("0.0")+L(" с"," s"):
            L("Выберите район на карте","Pick a sector on the map")):ship?L("Подлёт 4 с    ·    броня ","Inbound in 4 s    ·    hull ")+CruiserView.Armor:L("До первого взрыва    3,6 с","First impact after 3.6 s"),18,muted);
        R(242,74,490,1,blue);
        T(243,32,ship?L("Вне круга бьёт по данным разведки.","Beyond the circle, uses allied sight."):L("Можно бить вслепую. Штабы защищены.","Blind strikes allowed. HQ zones protected."),17,muted);
        T(243,0,redirect?L("Приказ не продлевает патруль.","Orders do not extend patrol time."):ship?L("Один крейсер на обе команды.","One active cruiser across both teams."):L("Союзники не получают урон.","Friendly forces take no damage."),17,muted);
        if(ship)T(243,-49,L("Уязвим для авиации, ПВО и тяжёлых ракет.","Vulnerable to aircraft, AA and heavy rockets."),17,gold);
        if(ready&&line)T(243,-49,L("Выбранная длина    ","Route length    ")+(AirPass.Span(target.From!.Value,target.To!.Value)/36).ToString("0.0")+L(" м"," m"),19,gold);
        T(243,-109,target.Problem.Length>0?target.Problem:ready&&target.Blind?ship?L("Патруль без разведки","Unscouted sector"):L("Удар вслепую","Blind strike"):ready?L("Цель подтверждена разведкой","Target in sight"):L("ЛКМ    Выбрать на карте","Click the map to select"),19,valid);
        R(242,-219,490,71,ready?StrikeSelection.Submit(pointer)?ink:mint:blue);
        T(264,-193,redirect?L("Сменить курс","Set course"):ship?L("Вызвать крейсер","Call cruiser"):L("Вызвать удар","Confirm strike"),23,ready?night:muted);
        T(641,-192,"ENTER",18,ready?night:muted);
        R(242,-287,490,57,StrikeSelection.Cancel(pointer)?blue:night);
        T(264,-266,g.Field.Open?L("Назад к карте","Back to map"):L("Назад к наградам","Back to support"),19);
        T(645,-266,L("ПКМ","RMB"),18,muted);
        T(-757,-376,L("КОЛЕСО    Масштаб   ","WHEEL    Zoom   ")+view.Zoom.ToString("0.##")+"×",18,mint);
        T(-401,-376,L("Тёмные области вне разведки","Dark areas are out of sight"),17,muted);
        T(241,-376,redirect?L("ESC    Оставить прежний курс","ESC    Keep current course"):L("ESC    Отмена без потери награды","ESC    Cancel and keep the reward"),17,muted);
        Shop.Pointer(list,pointer);
        return new(list,g.PlayerEye,0,0){Labels=labels};
    }
}
