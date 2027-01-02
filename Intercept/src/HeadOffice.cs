namespace CadDustLab;
public sealed partial class Combat
{
    internal static Troop OfficeOption(int index,bool east)=>index switch
    {
        1=>Troop.Engineer,2=>Troop.Medic,3=>Troop.Marksman,4=>Troop.Heavy,
        5=>east?Troop.Prism:Troop.Guard,_=>Troop.Line
    };
    private void OfficeCommand(int key)
    {
        switch(key)
        {
            case 'C':CloseMenu();return;
            case 27:case '0':OpenCommand();return;
            case 'P':ToggleDispatch();return;
            case 'N':OpenBuild(false);return;
            case '1':OrderCampus(home,Purchase.Lab,false);return;
            case '2':OrderCampus(home,Purchase.Works,false);return;
            case '3':PauseRecruitment(home.HQ);Cue(Sound.Order);return;
            case 'X':
                if(home.HQ.Training.Count>0)home.HQ.Training.RemoveAt(home.HQ.Training.Count-1);
                Cue(Sound.Order);return;
            case >='4' and <='9':Enlist(OfficeOption(key-'4',Side<0));return;
        }
    }

    private V? RaidIndustry(Bot b)
    {
        // Only a flanking infantryman with local or squad reconnaissance may
        // raid a workshop. Never peel everyone away from the flags.
        if(!Progression||b.Role!=0||Scout(b)||b.Health<RatedHealth(b,56)||b.Lane!=2||b.Id==builder||
           Strongholds.Open(sectors,!b.IsCt)||Strongholds.Open(sectors,b.IsCt))return null;
        for(int i=0;i<2;i++)
        {
            int k=CampusSlot(!b.IsCt,i==0);
            if(endurance[k]==0)continue;
            var target=CampusPad(k)+SocketHeight;
            if(Across(target,b.Eye)>1100||!Intel(target,b.IsCt))continue;
            var dir=(b.Eye-target) with{Z=0};
            if(dir.Length<1)continue;
            var edge=target+dir.Unit*228;
            if(scene.TryGroundAt(edge,out V aim))return aim;
        }
        return null;
    }
}
internal static partial class CommandScreen
{
    internal static int OfficeHit(V p)
    {
        bool Inside(int x,int y,int w,int h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(Inside(-244,-290,240,39))return 'J';
        if(Inside(-329,-334,325,39))return 'P';
        if(Inside(-746,-334,409,39))return 'N';
        if(Inside(82,94,328,113))return '1';
        if(Inside(420,94,328,113))return '2';
        if(Inside(498,38,250,42))return '3';
        if(Inside(606,-238,142,36))return 'X';
        for(int i=0;i<6;i++)if(Inside(82+338*(i%2),-38-74*(i/2),328,67))return '4'+i;
        return 0;
    }
    private static void CampusOnMap(CombatSnapshot g,List<ScreenPolygon> list,List<ScreenLabel> labels,BaseView b)
    {
        bool focus=g.Field.Build==Combat.OfficePage;
        for(int i=0;i<2;i++)
        {
            bool lab=i==0,own=b.East==g.Economy.Home.East;
            int k=Combat.CampusSlot(b.East,lab),tier=lab?b.Campus.Lab:b.Campus.Works;
            bool building=b.Campus.Construction==(lab?Purchase.Lab:Purchase.Works);
            var position=Combat.CampusPad(k);
            if(!own&&(!g.Seen(position)||tier==0&&!building)||!focus&&tier==0&&!building)continue;
            var p=g.Field.View.Plot(position);
            int tint=!own?hot:building?gold:tier==0?soft:lab?blue:cold;
            if(focus&&g.Field.View.Level<2&&TacticalView.Contains(p))
            {
                // A short leader keeps the label off the starting squad and its garage.
                double offset=(b.East?-1:1)*(lab?-35:54);
                double y=Math.Clamp(p.Y+offset,TacticalView.Bottom+13,TacticalView.Top-13);
                PortHud.Box(list,p.X-1,Math.Min(y,p.Y),2,Math.Abs(y-p.Y),tint);
                PortHud.Box(list,p.X-3,p.Y-3,6,6,tint);
                p=p with{Y=y};
            }
            if(!focus&&own&&!lab&&tier>0)
            {
                PortHud.Box(list,p.X-11,p.Y-10,22,20,gold);
                labels.Add(new(new V(p.X-5,p.Y-6,90),"E",15,bg));
                continue;
            }
            PortHud.Box(list,p.X-10,p.Y-10,20,20,bg);
            PortHud.Box(list,p.X-10,p.Y-10,20,3,tint);
            if(focus||g.Field.View.Level>=2)
                labels.Add(new(new V(p.X-5,p.Y-5,90),lab?g.Language.Pick("Л","L"):g.Language.Pick("З","F"),14,tint));
            else PortHud.Box(list,p.X-4,p.Y-4,8,8,tint);
        }
    }
    private static void DrawOffice(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var h=g.Economy.Home;var c=h.Campus;var s=g.Limits;
        int hover=OfficeHit(g.Front.Pointer);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double ht,int col)=>PortHud.Box(shapes,x,y,w,ht,col);
        void T(double x,double y,string text,int size=16,int col=ink)=>labels.Add(new(new V(x,y,90),text,size,col));
        int Face(int key)=>hover==key?0x30506A:raised;
        const int low=0x456582;
        void Stat(int x,string name,int current,int max,int tone)
        {
            T(x,260,name,14,soft);T(x+120,259,current+" / "+max,16,ink);
            R(x,233,200,7,low);R(x,233,200.0*Math.Min(current,max)/Math.Max(1,max),7,tone);
        }
        Stat(82,L("ПЕХОТА","TROOPS"),s.Men,s.MenMax,blue);
        Stat(309,L("ТЕХНИКА","GROUND"),s.Ground,s.GroundMax,gold);
        Stat(536,L("АВИАЦИЯ","AIR"),s.Air,s.AirMax,cold);
        for(int i=0;i<2;i++)
        {
            int x=82+i*338;
            bool lab=i==0;
            var kind=lab?Purchase.Lab:Purchase.Works;
            int tier=lab?c.Lab:c.Works,cap=lab?3:2;
            var price=WorkSpecs.Price(kind,tier+1);
            bool active=c.Construction==kind;
            int tone=active?gold:lab?blue:cold;
            R(x,94,328,113,Face('1'+i));R(x,94,4,113,tone);
            R(x+13,143,50,53,bg);
            if(lab)Resources.Icon(shapes,Resources.Science,x+38,169,18,tone);
            else Glyph(shapes,DeskGlyph.Plant,x+38,169,tone,17);
            for(int j=0;j<cap;j++)R(x+13+j*18,139,14,3,j<tier?tone:low);
            T(x+76,176,lab?L("Лаборатория","Laboratory"):tier==0?L("Завод I","Factory I"):tier==1?L("Завод II","Factory II"):L("Завод II","Factory II"),19);
            T(x+76,152,tier==0?L("Нет здания","No building"):(lab?L("Уровень ","Level "):L("Уровень ","Level "))+tier+" / "+cap,15,tone);
            T(x+302,178,(i+1).ToString(),15,soft);
            int slot=Combat.CampusSlot(h.East,lab);
            if(tier>0&&g.FacilityHealth.Length>slot)T(x+225,152,g.FacilityHealth[slot]+" HP",14,soft);
            if(active)
            {
                T(x+19,114,c.Worker==0?L("Ожидает инженера   ·   8 + E","Awaiting engineer   ·   8 + E"):c.Progress>=1?L("Освободите площадку","Clear the pad"):L("Инженер #","Engineer #")+c.Worker+"   /   "+(int)(100*c.Progress)+"%",16,gold);
                R(x+6,95,320*c.Progress,5,gold);
            }
            else if(tier>=cap)T(x+19,114,lab?L("Полностью улучшено","Fully upgraded"):
                Tech.Has(h.Mask,Tech.FactoryReserve)?L("Резерв   у завода   E","Reserve   at factory   E"):L("Резерв   M → 5 → R","Reserve   M → 5 → R"),16,cold);
            else
            {
                T(x+17,114,tier==0||!lab?L("Строить","Build"):L("Улучшить","Upgrade"),15,soft);
                Resources.Price(g,shapes,labels,x+108,114,price.Cash,price.Energy,WorkSpecs.Metal(kind),16);
            }
        }
        T(84,51,L("ПОПОЛНЕНИЕ","REINFORCEMENTS"),17);
        T(298,52,L("Вакансии  ","Vacancies  ")+g.OpenPositions,15,soft);
        R(498,38,250,42,hover=='3'?0x365876:g.ReplaceLosses?0x224448:raised);
        Glyph(shapes,g.ReplaceLosses?DeskGlyph.Auto:DeskGlyph.Hand,521,59,g.ReplaceLosses?cold:gold,10);
        T(545,53,g.ReplaceLosses?L("Автонабор вкл.","Auto-fill on"):L("Автонабор выкл.","Auto-fill off"),16,g.ReplaceLosses?cold:gold);
        T(722,53,"3",16,soft);
        for(int i=0;i<6;i++)
        {
            int x=82+i%2*338,y=-38-74*(i/2);
            var kind=Combat.OfficeOption(i,h.East);
            bool unlocked=Army.Open(kind,h.East,h.Mask);
            R(x,y,328,67,Face('4'+i));
            var role=kind switch{Troop.Medic=>h.East?Specialty.Mechanic:Specialty.Medic,
                Troop.Engineer=>Specialty.Engineer,Troop.Marksman=>Specialty.Sniper,Troop.Heavy=>Specialty.Heavy,
                Troop.Prism=>Specialty.Prism,Troop.Guard=>Specialty.Guard,_=>Specialty.Assault};
            MapIcons.Badge(shapes,new V(x+29,y+33,0),15,role);
            T(x+57,y+37,Army.Name(kind,h.East,g.Language),18,unlocked?ink:soft);
            T(x+301,y+38,(i+4).ToString(),15,soft);
            int points=Army.Weight(kind);
            if(unlocked)
            {
                Resources.Price(g,shapes,labels,x+57,y+12,Army.Cost(kind,h.Mask));
                if(Army.Charges(kind,h.Mask)>0||kind==Troop.Engineer)
                {
                    bool mine=kind==Troop.Engineer;
                    ToolHud.Icon(shapes,mine?4:3,x+253,y+18,10,cold,raised,h.East);
                    T(x+270,y+12,mine?"1":Army.Charges(kind,h.Mask).ToString(),15,cold);
                }
                T(x+146,y+12,points+(points==1?L(" место"," slot"):L(" места"," slots")),15,soft);
            }
            else
            {
                Glyph(shapes,DeskGlyph.Locked,x+65,y+18,hot,8);
                T(x+84,y+12,Tech.Topic(Army.Requires(kind),h.East,g.Language),15,hot);
            }
        }
        T(83,-225,L("Очередь","Queue"),16,soft);
        R(606,-238,142,36,Face('X'));
        Glyph(shapes,DeskGlyph.Cancel,623,-220,g.OrdersForHQ.Length==0?soft:hot,8);
        T(642,-225,L("Отмена  X","Undo  X"),15,g.OrdersForHQ.Length==0?soft:ink);
        for(int i=0;i<3;i++)
        {
            int x=185+i*138;
            R(x,-238,133,36,bg);
            if(i<g.OrdersForHQ.Length)T(x+7,-225,Army.Name(g.OrdersForHQ[i],h.East,g.Language),14,cold);
            else T(x+56,-225,"—",15,low);
        }
        string next=L("При потере бойца штаб сначала выполнит заказы по очереди.","HQ fills vacancies from this queue first.");
        int status=ink;
        if(g.OrdersForHQ.Length>0)
        {
            var first=g.OrdersForHQ[0];
            int need=Army.Weight(first),cost=Army.Cost(first,h.Mask);
            if(g.OpenPositions==0)next=L("Все в строю. Заказ ждёт свободного места в составе.","Full roster. Orders wait for an opening.");
            else if(s.Men+need>s.MenMax)
            {next=L("Лимит пехоты. Освободи ещё ","Infantry limit. Free another ")+(s.Men+need-s.MenMax)+L(" или сними заказ."," or cancel the order.");status=gold;}
            else if(g.Field.Budget<cost)
            {next=L("До первого заказа не хватает ","First order needs another ")+(cost-g.Field.Budget)+L(" ВЛ"," INF");status=gold;}
            else next=L("Следующий боец   /   ","Next unit   /   ")+Army.Name(first,h.East,g.Language)+"   ·   "+cost+L(" ВЛ"," INF");
        }
        T(82,-274,next,16,status);
        T(82,-305,L("Влияние списывается при выходе. Подъём медиком бесплатный.","Influence is charged on deployment. Revivals are free."),15,soft);
    }
}
