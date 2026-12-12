namespace CadDustLab;
internal static class CommandScreen
{
    private const double Scale=.14;
    private const int bg=0x091521,card=0x132637,raised=0x1C3347,hot=0xFF8859,cold=0x5FF3D4,gold=0xFFDA76,ink=0xEFF7FF,soft=0xA7BECF,blue=0x58B7FF;
    internal static V MapPoint(V v)=>new(-370+(v.X-864)*Scale,-18+(v.Y-672)*Scale,0);
    internal static V WorldPoint(V p)=>new(Math.Clamp(864+(p.X+370)/Scale,-1690,3418),Math.Clamp(672+(p.Y+18)/Scale,-922,2266),64.03);
    internal static bool OnMap(V p)=>Math.Abs(p.X+370)<=363&&Math.Abs(p.Y+18)<=229;
    private static V Node(int i)=>new(-720+501*(i%3),99-183*(i/3),0);
    internal static int NodeAt(V p)
    {
        for(int i=0;i<9;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<=444&&d.Y>=0&&d.Y<=142)return i;
        }
        return -1;
    }
    internal static Frame Render(PlanDrawing plan,CombatSnapshot g)
    {
        if(g.Field.Garage)return Hangar.Draw(g);
        var shapes=new List<ScreenPolygon>();var labels=new List<ScreenLabel>();var lines=new List<ScreenStroke>();
        var field=g.Field;var h=g.Economy.Home;var front=g.Front;
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=19,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        Box(-800,-450,1600,900,bg);
        Box(-771,312,1542,111,card);Box(-771,312,6,111,h.East?cold:hot);
        T(-738,365,g.Dead?L("ВЫСАДКА","DEPLOY"):field.Tree?L("ИССЛЕДОВАНИЯ","RESEARCH"):L("КОМАНДОВАНИЕ","COMMAND"),31);
        T(-738,331,L("ПОРТ 17    /    ","PORT 17    /    ")+g.Language.Side(h.East),18,h.East?cold:hot);
        T(-171,377,L("ВЛИЯНИЕ","INFLUENCE"),17,soft);T(-171,331,field.Budget.ToString(),30,gold);
        T(-63,336,"+"+(240+120*g.Sectors.Count(s=>s.Owner==(h.East?-1:1)))+L(" / 5 С"," / 5 S"),16,gold);
        T(163,377,L("ЭНЕРГИЯ","ENERGY"),17,soft);T(163,331,$"{h.Power} / 100",29,cold);
        T(433,377,L("ИССЛЕДОВАНИЯ","RESEARCH"),17,soft);T(433,331,h.Science+L(" ОИ"," RP"),29,blue);T(596,336,L("+1 / С","+1 / S"),16,blue);
        if(field.Tree)
        {
            string[] names={L("Пластины","Plating"),L("Бастионы","Bastions"),L("Цитадель","Citadel"),
                L("Логистика","Logistics"),"KITE 24","ORION 6",
                L("Батарея","Battery"),h.East?L("Сота","Cell"):L("Танк","Tank"),h.East?L("Свод","Vault"):L("Летун","Flyer")};
            string[] desc={L("+400 HP базы, башня II","+400 HP, tower II"),L("+400 HP базы, башня III","+400 HP, tower III"),L("+400 HP базы","+400 base HP"),
                L("+120 КР каждые 5 с","+120 CR every 5 s"),L("В магазин, оснащение II","Unlock, gear II"),L("В магазин, оснащение III","Unlock, gear III"),
                L("+30 энергии сразу","+30 energy now"),L("Техника и генератор II","Vehicle and generator II"),L("Техника и генератор III","Vehicle and generator III")};
            for(int i=0;i<9;i++)
            {
                var p=Node(i);bool owned=Tech.Has(h.Mask,i),open=Tech.Eligible(h.Mask,i);
                int tone=owned?cold:!open?soft:h.Science>=Tech.Price(i)?gold:blue;
                if(i%3!=0){Box(p.X-57,p.Y+69,57,4,open?cold:raised);}
                Box(p.X,p.Y,444,142,NodeAt(front.Pointer)==i?0x28455B:open?raised:card);
                Box(p.X,p.Y,5,142,tone);
                T(p.X+22,p.Y+103,(i+1)+"   /   "+(i<3?L("ЗАЩИТА","DEFENSE"):i<6?L("СНАБЖЕНИЕ","SUPPLY"):L("ТЕХНИКА","VEHICLES")),16,tone);
                T(p.X+286,p.Y+103,owned?L("ГОТОВО","DONE"):open?Tech.Price(i)+L(" ОИ"," RP"):L("НУЖЕН ","NEED ")+i,16,tone);
                T(p.X+22,p.Y+61,names[i],25,open?ink:soft);T(p.X+22,p.Y+22,desc[i],18,soft);
            }
            T(-720,-324,L("1-9  Изучить     /     Каждый ряд открывается слева направо","1-9  Research     /     Unlock each row from left to right"),19);
        }
        else
        {
            Box(-774,-337,808,625,card);
            int start=shapes.Count;
            var tmp=new List<ScreenLabel>();var edges=new List<ScreenStroke>();
            plan.AddTo(shapes,tmp,edges);
            V Transform(V p)=>new(p.X*Scale/plan.Scale-370,(p.Y-65)*Scale/plan.Scale-18,p.Z);
            for(int i=start;i<shapes.Count;i++)shapes[i]=shapes[i] with{Points=shapes[i].Points.Select(Transform).ToArray()};
            foreach(var edge in edges)lines.Add(edge with{Points=edge.Points.Select(Transform).ToArray()});
            Recon.Shade(shapes,g.Sight,MapPoint,77);
            void Mark(V v,int color,int r){var p=MapPoint(v);Box(p.X-r,p.Y-r,2*r,2*r,color);}
            foreach(var a in g.Actors)if(a.Fall==0&&a.IsCt==h.East)Mark(a.Eye,blue,4);
            foreach(var a in g.Actors)if(a.Fall==0&&a.IsCt!=h.East&&g.Seen(a.Eye))Mark(a.Eye,hot,4);
            foreach(var b in new[]{h,g.Economy.Rival})
            {
                V v=Strongholds.Position(b.East),p=MapPoint(v);
                Mark(v,b.East==h.East?blue:hot,13);
                T(p.X-25,p.Y+24,b.East?L("ЯДРО","CORE"):L("ШТАБ","HQ"),15);
                if(b.Unit!=0&&(b.East==h.East||g.Seen(b.Position))){Mark(b.Position,b.East==h.East?blue:hot,8);Mark(b.Position,ink,3);}
            }
            foreach(var s in g.Sectors)
            {
                V p=MapPoint(s.Center);
                Mark(s.Center,PlanDrawing.SectorColor(s,h.East),15);
                T(p.X-6,p.Y-7,s.Name,18,bg);
                if(s.Hull>0&&g.Seen(s.Center))Box(p.X-12,p.Y+19,24,4,gold);
            }
            if(!g.Dead)Mark(g.PlayerEye,ink,7);
            if(field.Rally is {} mark)Mark(mark,gold,9);
            if(g.Support.Factory is {} plant&&(h.East||g.Seen(plant)))Mark(plant,h.East?cold:hot,8);
            if(front.Site is {} site&&(h.East||g.Seen(site)))Mark(site,gold,6);
            foreach(var pod in g.Pods)if(!h.East||g.Seen(pod.Position))Mark(pod.Position,gold,7);
            foreach(var post in g.Posts)if(post.Hull>0&&(!h.East||g.Seen(post.Position)))Mark(post.Position,h.East?hot:blue,8);
            T(-742,-277,g.Seen(field.Cursor)?L("ОБЗОР ЕСТЬ","IN SIGHT"):L("ТУМАН ВОЙНЫ   /   СБРОС ЗАКРЫТ","FOG OF WAR   /   NO DROP"),17,g.Seen(field.Cursor)?cold:hot);
            var cursor=MapPoint(field.Cursor);
            Box(cursor.X-16,cursor.Y-1,32,2,gold);Box(cursor.X-1,cursor.Y-16,2,32,gold);
            T(-742,253,L("МЫШЬ / WASD     МЕТКА     •     A-D  +120 ВЛ / 5 С","MOUSE / WASD     MARK     •     A-D  +120 INF / 5 S"),17,soft);
            T(-742,-308,g.Dead?L("ЛКМ  Выбрать место    /    C  Наблюдать","Click to select    /    C  Spectate"):L("1  Автономно    2 / ЛКМ  К метке","1  Auto     2 / LMB  Rally here"),20,cold);
            Box(58,-337,716,625,card);
            if(g.Dead)
            {
                T(90,244,L("МЕСТО ВЫХОДА","SELECT SPAWN"),21);
                T(539,245,g.Money+L(" КР"," CR"),20,gold);
                for(int i=0;i<=5;i++)
                {
                    if(h.East&&i is >=1 and <=4)continue;
                    bool available=(front.Available&(1<<i))!=0;
                    int y=184-i*37;
                    string item=i==0?L("База","Base"):i==5?h.East?L("Мини-завод","Assembly plant"):L("Капсула по метке   450 КР","Drop at marker   450 CR"):L("Точка ","Point ")+(char)('A'+i-1);
                    Box(85,y-6,660,33,front.Selected==i?0x2F5167:raised);
                    T(101,y+4,i+"   "+item,18,front.Selected==i?gold:ink);
                    T(573,y+4,available?L("ДОСТУПНО","READY"):i is >=1 and <=4&&i<=g.Sectors.Length&&g.Sectors[i-1].Contested?L("СПОРНАЯ","CONTESTED"):L("ЗАКРЫТО","BLOCKED"),15,available?cold:soft);
                }
                if(!h.East)T(102,-55,field.Armored?L("X   С поддержкой   +600 ВЛ   15 Э","X   Guarded   +600 INF   15 E"):
                    L("X   Добавить поддержку   +600 ВЛ   15 Э","X   Add support   +600 INF   15 E"),17,field.Armored?gold:soft);
                if(h.East)T(103,104,L("Машины выходят на базе или у завода","Machines use HQ or assembly plant"),19,soft);
                for(int i=0;i<4;i++)
                {
                    int x=86+i*166;
                    Box(x,-161,158,73,i==front.ClassId?cold:raised);
                    T(x+11,-115,(i+6).ToString(),19,i==front.ClassId?bg:soft);
                    T(x+11,-143,Combat.ClassName(g.Language,i,h.East),17,i==front.ClassId?bg:ink);
                }
                bool ready=g.Support.Respawn<=0&&(front.Available&(1<<front.Selected))!=0;
                Box(85,-303,660,79,ready?cold:raised);
                T(111,-274,g.Support.Respawn>0?L("ВЫХОД ЧЕРЕЗ ","DEPLOY IN ")+Math.Ceiling(g.Support.Respawn)+L(" С"," S"):
                    ready?L("ENTER   /   ВОЗРОДИТЬСЯ","ENTER   /   DEPLOY"):L("ВЫБЕРИТЕ ДОСТУПНУЮ ТОЧКУ","PICK AN AVAILABLE SPAWN"),24,ready?bg:soft);
            }
            else
            {
                T(88,246,L("СТРОИТЕЛЬСТВО И ТЕХНИКА","BUILDINGS AND VEHICLES"),22);
                void Row(int n,string label,string state,int cost)
                {
                    int y=185-(n-3)*64;
                    Box(82,y-14,665,53,raised);Box(82,y-14,46,53,0x284859);
                    T(99,y+5,n.ToString(),21,cold);T(146,y+5,label,19);
                    T(396,y+6,state,16,soft);T(657,y+4,cost==0?">":cost.ToString(),20,cost<=field.Budget?gold:hot);
                }
                Row(3,L("Башня базы","Base tower"),h.Rebuild>0?$"{h.Rebuild:0.0} s":$"{h.Tower} HP   10 E",h.Tower>0?800:1200);
                Row(4,L("Генератор","Generator"),$"LV {h.Generator}   +{h.Generator*2.5:0.#}/s",600);
                Row(5,L("Технологии","Tech tree"),h.Science+L(" ОИ   /   Открыть"," RP   /   Open"),0);
                Row(6,L("Оснащение ботов","Squad equipment"),$"LV {h.Gear} / 3   5 E",650);
                Row(7,h.East?L("Блик","Glint"):L("Багги","Buggy"),"LV 1   20 E",850);
                Row(8,h.East?L("Сота","Cell"):L("Танк","Tank"),"LV 2   45 E",1350);
                Row(9,h.East?L("Свод","Vault"):L("Летун","Flyer"),"LV 3   65 E",1750);
                string special=h.East?L("0   Мини-завод","0   Assembly plant"):L("0   Капсула союзнику","0   Ally drop");
                string cost=h.East?(g.Support.Hull>0?$"{g.Support.Hull} HP":front.Lockout>0?$"{front.Lockout:0} s":"1000 + 20 E"):L("450 КР","450 CR");
                T(89,-269,special+"    /    "+cost,19,h.East?cold:hot);
                T(89,-308,L("V  Ангар","V  Fleet")+(h.Unit==0?"":$"   {h.Hull} HP"),17,cold);
                if(!h.East)T(401,-308,field.Airdrop?L("X   Сброс по метке","X   Airlift at marker"):L("X   Выезд с завода","X   Factory exit"),17,gold);
            }
        }
        T(-742,-396,g.Notice,17,gold);T(483,-396,field.Tree?L("0 / Esc   Назад","0 / Esc   Back"):L("C / Esc   Назад","C / Esc   Back"),19);
        if(g.Fps>0)T(645,427,g.Fps+" FPS",16,g.Fps<30?hot:cold);
        V tip=front.Pointer;
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=lines};
    }
}
