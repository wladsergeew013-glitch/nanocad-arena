namespace CadDustLab;

internal static partial class Workbench
{
    private static int LockerRow(int i)=>113-96*i;
    internal static int LockerAt(V p,LockerView v)
    {
        if(In(p,-120,332,222,62))return 'C';
        if(In(p,-750,-412,158,66))return '0';
        if(In(p,-581,-412,185,66))return 'B';
        if(v.Page is 0 or 3)
        {
            if(v.Selected!=null&&In(p,-384,-412,266,66))return 'X';
            if(v.Selected!=null&&In(p,-106,-412,266,66))return 'Y';
        }
        else if(In(p,-384,-412,544,66))return 'X';
        if(v.Selected!=null&&In(p,182,-412,568,66))return 13;
        if(v.Selected is {Prism:false}&&In(p,182,-265,568,69))return 'E';
        for(int i=0;i<4;i++)if(In(p,-750+378*i,230,366,75))return '1'+i;
        if(v.Preview is not {} set)return 0;
        if(In(p,-750,-175,910,384))return Drag;
        if(!set.Prism)for(int i=0;i<4;i++)
            if(set.Items[i].Id!=""&&In(p,182,LockerRow(i),568,96))return Option+i;
        return 0;
    }

    private readonly record struct ArmoryPose(Fitting Gun,bool East,int Blade,double Turn,double Tilt,bool Enlarged);
    [ThreadStatic] private static (ArmoryPose Pose,ScreenPolygon[]? Shapes)[]? lockerArt;
    private static void DisplayFit(Surface s,InfantryPreset set,int row,double turn,double tilt,int x,int y,bool large,int pane=-1,bool enlarged=false)
    {
        var item=set.Prism?new Fitting("knife",0,set.KnifeFinish):set.Items[row];
        var key=new ArmoryPose(item,set.East,set.Prism?set.Blade:-1,turn,tilt,enlarged);
        lockerArt??=new (ArmoryPose,ScreenPolygon[]?)[7];
        ref var cache=ref lockerArt[pane>=0?5+pane:large?4:row];
        if(cache.Shapes==null||cache.Pose!=key)
        {
            V sight=new V(-Math.Cos(turn)*Math.Cos(tilt),-Math.Sin(turn)*Math.Cos(tilt),Math.Sin(tilt));
            var mesh=set.Prism?WorldArt.DisplayEdge(set.Blade,sight):
                WorldArt.DisplayWeapon(item.Gun,sight*218,0,set.East,item.Finish,item.Parts);
            int width=enlarged?694:pane>=0?(item.Gun.Category==1?355:606):large?(item.Gun.Category==1?527:784):116;
            var art=KitArt.Profile(mesh,sight,width,enlarged?430:pane>=0?174:large?211:54);
            V anchor=new(x,y,0);
            foreach(var shape in art)
                for(int j=0;j<shape.Points.Length;j++)shape.Points[j]+=anchor;
            cache=(key,art);
        }
        s.Faces.AddRange(cache.Shapes);
    }
    private static string SuitName(int n,UiLanguage lang)=>n switch
    {
        0=>lang.Pick("Лёгкая","Light"),1=>lang.Pick("Средняя","Medium"),
        2=>lang.Pick("Тяжёлая","Heavy"),_=>lang.Pick("Призма","Prism")
    };
    private static string StartName(InfantryPreset set,UiLanguage lang)=>set.Prism?
        Combat.EdgeName(set.Blade,lang):Armory.Name(set.Items[set.Start].Gun,set.East);
    private static void Ward(Surface s,int x,int y,int c)
    {
        void Shield(int h,int color)=>s.Faces.Add(new(new V[]{new(x-h,y+h*.68,0),new(x,y+h,0),
            new(x+h,y+h*.68,0),new(x+h*.72,y-h*.47,0),new(x,y-h,0),new(x-h*.72,y-h*.47,0)},color));
        Shield(17,c);Shield(12,Panel);
        s.Box(x-2,y-6,4,13,c);s.Box(x-6,y-1,12,4,c);
    }

    internal static void DrawLocker(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game,LockerView v)
    {
        var s=new Surface(shapes,labels);
        if(v.Comparison is {} pair)
        {
            DrawComparison(s,pair,game);
            Shop.Pointer(shapes,game.ShopPointer);
            return;
        }
        var lang=game.Language;
        string L(string a,string b)=>lang.Pick(a,b);
        string Price(int fee)=>fee==0?L("Без затрат","No cost"):fee+L(" ВЛ"," INF");
        bool east=Armory.Machine(game);
        int hit=LockerAt(game.ShopPointer,v);
        s.Box(-800,-450,1600,900,Bg);
        s.Box(-750,340,7,55,Mint);s.Box(-737,340,5,55,Hot);
        s.T(-706,343,L("КОМПЛЕКТЫ","LOADOUTS"),38);
        s.T(-392,353,"/    "+lang.Faction(east).ToUpperInvariant(),17,east?Mint:Hot);
        s.Box(-120,332,222,62,hit=='C'?0x255369:0x183448);
        s.T(-101,354,"C",18,Mint);
        s.T(-64,354,L("Сравнить","Compare"),19);
        s.T(138,369,L("ОПЫТ","EXPERIENCE"),15,Muted);
        s.T(138,332,game.Pilot.XP+" XP",24);
        s.Box(376,332,2,63,Line);
        s.T(415,369,L("СВОБОДНОЕ ВЛИЯНИЕ","AVAILABLE INFLUENCE"),15,Muted);
        Resources.Icon(shapes,Resources.Cash,430,344,14);
        s.T(460,332,v.Available.ToString(),24,Gold);

        for(int i=0;i<4;i++)
        {
            int x=-750+378*i;
            var slot=i==3?v.Live:v.Saved[i];
            bool selected=i==v.Page;
            int c=selected?Mint:hit=='1'+i?Ink:Muted;
            s.Box(x,230,366,75,selected?0x183E48:hit=='1'+i?0x1B3546:Panel);
            if(selected)s.Box(x,230,366,4,Mint);
            if(i==0)
            {
                V center=new(x+38,269,0);
                s.Ring(center,16,c,selected?0x183E48:Panel);
                s.Stroke(center,center+new V(0,10,0),c,3);s.Stroke(center,center+new V(8,-4,0),c,3);
            }
            else if(i==3)Ward(s,x+38,269,c);
            else
            {
                s.Faces.Add(new(new V[]{new(x+26,284,0),new(x+50,284,0),new(x+50,252,0),
                    new(x+38,260,0),new(x+26,252,0)},c));
                s.T(x+33,266,i==1?"A":"B",14,Bg);
            }
            s.T(x+67,273,i==0?L("ПРОШЛЫЙ МАТЧ","LAST MATCH"):i==3?L("ВЫДАНО","ISSUED"):L("ИЗБРАННОЕ ","FAVORITE ")+(i==1?"A":"B"),17,c);
            s.T(x+67,244,slot is {} saved?StartName(saved,lang)+"  /  "+SuitName(saved.Suit,lang):
                i==0?L("История пуста","No history"):L("Свободно","Empty"),16,slot==null?Muted:Ink);
            s.Box(x+318,268,30,27,selected?Mint:Line);s.T(x+328,275,(i+1).ToString(),15,selected?Bg:Ink);
        }
        if(v.Preview is {} recipe)
        {
            DrawLockerModel(s,v,lang,recipe,hit);
            DrawLockerRows(s,v,lang,recipe,hit);
            s.Box(-750,-265,910,69,Panel);
            Ward(s,-713,-230,Mint);
            s.T(-677,-223,L("БРОНЯ","ARMOR"),15,Muted);
            s.T(-677,-252,SuitName(recipe.Suit,lang),21);
            s.Box(-403,-251,2,42,Line);
            s.T(-371,-223,L("ПРИ ВЫСАДКЕ","ON DEPLOYMENT"),15,Muted);
            s.T(-371,-252,StartName(recipe,lang),21,Mint);
        }
        else
        {
            s.Box(-750,-265,1500,474,Panel);
            s.T(-330,4,L("Сначала выберите оружие в арсенале","Select a weapon at the armory first"),25);
        }

        void Button(int id,int x,int w,string key,string title,bool primary=false,bool enabled=true,int y=-412)
        {
            bool confirm=v.Confirm==id;
            int c=!enabled?0x142431:confirm?Gold:primary?hit==id?Ink:Mint:hit==id?0x265068:0x183448;
            int t=!enabled?Muted:confirm||primary?Bg:Ink;
            s.Box(x,y,w,y==-412?66:69,c);
            s.T(x+18,y+25,key,17,!enabled||primary||confirm?t:Mint);
            s.T(x+(id==13?103:54),y+23,title,w<=185?16:19,t);
        }
        Button('0',-750,158,"0",L("Назад","Back"));
        Button('B',-581,185,"B",L("В бой","Close"));
        if(v.Page is 1 or 2)Button('X',-384,544,"X",v.Confirm=='X'?L("ПОДТВЕРДИТЬ ЗАМЕНУ","CONFIRM OVERWRITE"):
            L("СОХРАНИТЬ ТЕКУЩИЙ  /  ","SAVE CURRENT TO ")+(v.Page==1?"A":"B"),v.Selected==null,v.Live!=null);
        else if(v.Selected!=null)
        {
            Button('X',-384,266,"X",v.Confirm=='X'?L("ЗАМЕНИТЬ A","REPLACE A"):L("СОХРАНИТЬ  /  A","SAVE TO A"));
            Button('Y',-106,266,"Y",v.Confirm=='Y'?L("ЗАМЕНИТЬ B","REPLACE B"):L("СОХРАНИТЬ  /  B","SAVE TO B"));
        }
        string note=v.Selected==null?v.Page==0?L("Показано ваше снаряжение. Смените оружие, чтобы запомнить его.","Showing your issued gear. Equip a different weapon to remember it."):
            L("Показан выданный комплект. Нажмите X, чтобы сохранить его.","Showing your issued loadout. Press X to save it."):"";
        if(v.OnSoldier&&v.Live is {} live)
        {
            note=L("Показано выданное оружие. Временные находки сюда не попадают.","Issued gear only. Field pickups stay out of this list.");
            if(!live.Prism)
            {
                if(live.Items.Count(i=>i.Id!=""&&i.Gun.Category>1)>1)
                    note=L("Перетащите основное оружие на другой занятый слот для обмена.","Drag a primary onto another occupied primary slot to swap.");
                Button('E',182,568,"E",L("НАСТРОИТЬ ОРУЖИЕ","CUSTOMIZE WEAPON"),false,true,-265);
                Button(13,182,568,"ENTER",L("ВЫБРАТЬ ДЛЯ ВЫСАДКИ","DEPLOY WITH THIS GUN"),true);
                s.T(182,-314,v.Row==live.Start?L("Уже выбрано для высадки","Selected for deployment"):
                    L("Сменить оружие на ","Switch to ")+Armory.Name(live.Items[v.Row].Gun,east),17,Mint);
            }
            else s.T(202,-222,L("Сменить клинок   /   B и 1–3 в бою","Switch blade   /   B then 1–3 in combat"),17,Mint);
        }
        else if(v.Order is {} order)
        {
            var whole=order.Whole;
            if(!order.Recipe.Prism)
            {
                Button('E',182,568,"E",v.Confirm=='E'?L("ПОДТВЕРДИТЬ ВЫДАЧУ","CONFIRM ISSUE"):
                    L("ВЗЯТЬ ОРУЖИЕ","TAKE GUN"),false,order.Single.Ready,-265);
                string one=order.Single.Ready?Price(order.Single.Fee):order.Single.Reason;
                s.T(477,-239,one,one.Length>22?14:16,v.Confirm=='E'?Bg:order.Single.Ready?Mint:Hot);
                if(order.Exchange!=""&&order.Single.Ready)
                    note=L("Одно оружие заменит ","Single issue replaces ")+Armory.Name(Combat.Kits[order.Exchange],east);
                else note=L("Колесо   /   Выбрать оружие    •    E   /   С текущей бронёй","Wheel   /   Select gun    •    E   /   Keep current armor");
            }
            else
            {
                s.Box(182,-265,568,69,Panel);
                s.T(216,-239,L("Только ближний бой   /   Z   Маскировка","Melee only   /   Z   Cloak"),18,Mint);
                note=L("Стрелковое оружие останется в резерве.","Your ranged weapons stay in reserve.");
            }
            Button(13,182,568,"ENTER",v.Confirm==13?L("ПОДТВЕРДИТЬ","CONFIRM"):
                L("ВЕСЬ КОМПЛЕКТ","FULL LOADOUT"),true,whole.Ready);
            s.T(575,-387,Price(whole.Fee),17,whole.Ready?Bg:Muted);
            s.T(182,-314,whole.Ready?L("Останется ","Balance ")+(order.Available-whole.Fee)+L(" ВЛ"," INF"):whole.Reason,
                17,whole.Ready?Mint:Hot);
            if(v.Confirm==13)note=L("Сдать без возврата влияния","Return without refund")+"   /   "+string.Join(", ",order.Returns);
            if(v.Confirm=='E'&&Combat.Kits.TryGetValue(order.Exchange,out var old))note=L("Заменить ","Replace ")+Armory.Name(old,east)+"?";
        }
        else
        {
            s.T(209,-238,L("Просмотр текущего снаряжения","Current equipment preview"),18,Mint);
            s.T(208,-386,L("Подобранное оружие не сохраняется","Field pickups are excluded"),17,Muted);
        }
        if(v.Confirm is 'X' or 'Y'&&(v.Page==0?v.Selected:v.Live) is {} source)
            note=L("Заменить сохранённый комплект на ","Overwrite this loadout with ")+StartName(source,lang)+"?";
        s.T(-748,-314,v.Notice!=""?v.Notice:note,17,v.Confirm!=0||v.Notice!=""?Gold:Muted);
        Shop.Pointer(shapes,game.ShopPointer);
    }

    private static void DrawLockerModel(Surface s,LockerView v,UiLanguage lang,InfantryPreset set,int hit)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        s.Box(-750,-175,910,384,0x0C1C29);
        for(int i=0;i<9;i++)
            s.Faces.Add(new(Array.ConvertAll(rim,q=>new V(-296+q.X*(431-i*34),22+q.Y*(136-i*11),0)),
                0x0E202F+i*0x010202));
        for(int x=-701;x<132;x+=49)
            for(int y=-75;y<146;y+=49)s.Box(x,y,2,2,0x36536A);
        for(int i=0;i<4;i++)
        {
            int x=i%2==0?-749:158,y=i<2?207:-175,c=v.Dragging||hit==Drag?Mint:0x42657B;
            s.Box(x-(i%2)*18,y,20,2,c);s.Box(x,y-(i<2?18:0),2,20,c);
        }
        var fit=set.Prism?new Fitting("knife",0,set.KnifeFinish):set.Items[v.Row];
        s.T(-721,158,set.Prism?Combat.EdgeName(set.Blade,lang):Armory.Name(fit.Gun,set.East),28);
        s.T(-152,165,L("ЛКМ   /   Повернуть","LMB   /   Rotate"),16,v.Dragging?Mint:Muted);
        DisplayFit(s,set,v.Row,v.Angle,v.Tilt,-295,24,true);
        if(set.Prism)
        {
            s.T(-720,-140,L("Энергетическое лезвие","Energy blade"),18,Mint);
            return;
        }
        string Detail(Socket slot)=>Name(fit.Gun,slot,fit.Parts&Mounts.Mask(slot),fit.Finish,set.East,lang);
        var installed=new List<string>();
        for(Socket slot=Socket.Optic;slot<=Socket.Lower;slot++)
            if((fit.Parts&Mounts.Mask(slot))!=0||slot==Socket.Optic&&(fit.Id=="aug"||fit.Gun.Shape=="sniper"))
                installed.Add(Detail(slot));
        s.T(-719,-123,installed.Count==0?L("Штатная сборка","Standard configuration"):string.Join("    /    ",installed),17,Mint);
        var extras=new List<string>{Detail(Socket.Finish)};
        foreach(var perk in Mounts.Options(fit.Gun,Socket.Perks))
            if((fit.Parts&perk)!=0)extras.Add(Name(fit.Gun,Socket.Perks,perk,0,set.East,lang));
        s.Box(-718,-157,12,12,KitArt.Color(fit.Gun,fit.Finish));s.T(-693,-159,string.Join("    •    ",extras),16,Muted);
    }

    private static void DrawLockerRows(Surface s,LockerView v,UiLanguage lang,InfantryPreset set,int hit)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        if(set.Prism)
        {
            s.Box(182,-175,568,384,Panel);
            s.T(214,154,L("ПРИЗМА   /   ИНФИЛЬТРАТОР","PRISM   /   INFILTRATOR"),21,Mint);
            var stats=Combat.EdgeStats(set.Blade);
            string[] names={L("Урон","Damage"),L("Дистанция","Reach"),L("Интервал","Interval"),L("Маскировка","Cloak")};
            string[] values={stats.Power.ToString(),(stats.Reach/36d).ToString("0.#")+L(" м"," m"),stats.Delay.ToString("0.00")+L(" с"," s"),L("6 с","6 s")};
            for(int i=0;i<4;i++)
            {
                int y=62-i*64;
                s.Box(214,y+41,504,1,Line);
                s.T(214,y,names[i],20,Muted);s.T(580,y,values[i],22);
            }
            return;
        }
        s.Box(182,-175,568,384,Panel);
        for(int i=0;i<4;i++)
        {
            var fit=set.Items[i];
            int y=LockerRow(i);
            bool empty=fit.Id=="",hot=hit==Option+i,selected=i==v.Row;
            if(v.Moving>=0&&i!=v.Moving&&i<3&&!empty)
            {
                s.Box(182,y+2,5,92,hot?Gold:Muted);
                if(hot)s.Box(182,y+1,568,3,Gold);
            }
            if(selected||hot)s.Box(182,y+1,568,94,selected?0x1C404B:0x20384C);
            if(i!=3)s.Box(197,y,534,1,Line);
            if(selected)s.Box(182,y+2,5,92,Mint);
            s.Box(202,y+29,37,37,selected?Mint:Line);
            s.T(214,y+40,InfantryPreset.Key(i).ToString(),18,selected?Bg:empty?Muted:Ink);
            if(empty)
            {
                s.T(266,y+40,i==3?L("Пистолет","Sidearm"):L("Дополнительное оружие","Additional primary"),17,Muted);
                s.T(602,y+40,L("Пусто","Empty"),16,Muted);
                continue;
            }
            DisplayFit(s,set,i,.28,.22,317,y+48,false);
            var quote=v.Order?.Rows[i]??new IssueQuote(0,"");
            s.T(397,y+55,Armory.Name(fit.Gun,set.East),19);
            string caption=!quote.Ready?quote.Reason:i==set.Start?L("При высадке","On deployment"):
                i==3?L("Пистолет","Sidearm"):i==2?L("Резерв","Reserve"):i==1?L("Второе основное","Second primary"):L("Основное","Primary");
            s.T(397,y+22,caption,16,!quote.Ready?Hot:i==set.Start?Mint:Muted);
            if(quote.Fee>0)
            {
                Resources.Icon(s.Faces,Resources.Cash,643,y+64,11);
                s.T(666,y+55,quote.Fee.ToString(),18,Gold);
            }
            else if(quote.Ready)s.Tick(703,y+64,Mint);
        }
    }
}
