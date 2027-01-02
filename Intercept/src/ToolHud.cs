namespace CadDustLab;

// Vector icons work on the CAD surface as well as both desktop renderers.
// The small ready indicator and the selector deliberately share the artwork.
internal static class ToolHud
{
    private const int Ink=0xF5FAFC,Soft=0xB5CBDA,Panel=0x0B1927,Rail=0x294153,
        Mint=0x68F0D8,Gold=0xFFD375,Red=0xFF886B;

    internal static string Name(int slot,UiLanguage lang,bool east)=>slot switch
    {
        0=>east?lang.Pick("БЛОК ПИТАНИЯ","POWER CELLS"):lang.Pick("БОЕЗАПАС","AMMO"),
        1=>lang.Pick(east?"РЕМКОМПЛЕКТ":"АПТЕЧКА",east?"REPAIR KIT":"MEDKIT"),
        2=>east?lang.Pick("СБОРЩИК","ASSEMBLER"):lang.Pick("МОНТАЖ","BUILDER"),
        _=>lang.Pick("МИНА","MINE")
    };
    private static void Center(List<ScreenLabel> labels,double x,double y,string caption,double height,int c=Ink)
    {
        labels.Add(new(new V(x-caption.Length*height*.3,y-height*.39,90),caption,height,c));
    }
    internal static void Icon(List<ScreenPolygon> list,int slot,double x,double y,double size,int c,int baseColor,bool east)
    {
        double k=size/24;
        void R(double a,double b,double w,double h,int color)=>PortHud.Box(list,x+a*k,y+b*k,w*k,h*k,color);
        void P(int color,params double[] xy)
        {
            var v=new V[xy.Length/2];
            for(int i=0;i<v.Length;i++)v[i]=new V(x+xy[2*i]*k,y+xy[2*i+1]*k,0);
            list.Add(new(v,color));
        }
        switch(slot)
        {
            case 0:
                for(int i=-15;i<=15;i+=15)
                {
                    P(c,i-5,10,i-5,15,i,24,i+5,15,i+5,10);
                    R(i-5,-14,10,21,c);R(i-6,-20,12,4,c);
                    R(i-2,-12,2,17,baseColor);
                }
                break;
            case 1:
                P(c,-24,-13,-24,8,-20,12,20,12,24,8,24,-13,20,-17,-20,-17);
                R(-11,12,5,8,c);R(6,12,5,8,c);R(-11,17,22,4,c);
                R(-23,-4,46,3,baseColor);
                R(-11,-15,22,25,c);
                if(east)
                {
                    P(baseColor,-9,0,-5,6,5,6,9,0,5,-10,-5,-10);
                    P(c,-4,-1,-2,2,2,2,4,-1,2,-6,-2,-6);
                }
                else {R(-3,-12,6,19,baseColor);R(-9,-5,18,6,baseColor);}
                break;
            case 2:
                P(c,-21,9,-12,18,1,18,17,2,9,-6,-6,9);
                P(c,21,0,24,-3,13,-14,10,-11);
                P(c,-22,-17,-4,1,2,-5,-16,-23);
                P(c,3,-12,9,-18,14,-18,14,-22,5,-22,0,-17);
                break;
            case 4:
                R(-21,-10,42,12,c);R(-15,3,30,7,c);R(-6,11,12,6,c);
                R(-17,-15,8,4,c);R(9,-15,8,4,c);R(-5,-6,10,5,baseColor);
                break;
            case 3:
                P(c,-17,5,-11,11,7,11,13,5,13,-14,7,-20,-11,-20,-17,-14);
                R(-8,11,12,6,c);R(-10,18,23,4,c);
                P(c,9,19,13,22,23,4,19,2);
                R(-17,0,30,3,baseColor);R(-17,-10,30,3,baseColor);
                R(-9,-20,3,31,baseColor);R(2,-20,3,31,baseColor);
                break;
        }
    }

    private static void Cost(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game,double x,double y)
    {
        Resources.Icon(list,Resources.Cash,x-54,y,11);
        Center(labels,x-22,y,Combat.CachePrice.ToString(),19,Resources.Stock(game,0)<Combat.CachePrice?Red:Ink);
        Resources.Icon(list,Resources.Power,x+22,y,11);
        Center(labels,x+46,y,Combat.CacheEnergy.ToString(),19,Resources.Stock(game,1)<Combat.CacheEnergy?Red:Ink);
    }

    internal static void Status(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var tools=game.Tools;
        int id=game.Front.ClassId;
        bool east=game.Economy.Home.East;
        double wait=game.Front.Ability;
        bool ready=wait<=0&&(id!=3||!tools.Blocked);
        int color=ready?Banner.Color(east):Soft;
        PortHud.Box(list,-687,-332,93,32,Panel);
        PortHud.Box(list,-681,-326,20,20,ready?color:Rail);
        Center(labels,-671,-316,"5",15,ready?Panel:Ink);
        Icon(list,id==3?4:id,-641,-315,10,color,Panel,east);
        if(wait>0)Center(labels,-612,-316,Math.Ceiling(wait).ToString(),14,Gold);
        else for(int i=0;i<4;i++)PortHud.Box(list,-622+i*6,-318,4,5,i==id?color:Rail);
        string L(string a,string b)=>game.Language.Pick(a,b);
        if(tools.Care is {} act)
        {
            int colorAction=id==1?Mint:Gold;
            PortHud.Box(list,-228,211,456,79,Panel);
            Icon(list,id,-194,253,17,colorAction,Panel,east);
            Center(labels,-48,266,id==1?L("Перевязка","Treatment"):L("Ремонт техники","Hull repair"),19);
            Center(labels,-48,239,L("Удерживайте E","Hold E"),16,Soft);
            Center(labels,141,253,act.Current+" / "+act.Maximum,18,colorAction);
            PortHud.Box(list,-228,211,456,5,Rail);
            PortHud.Box(list,-228,211,456*act.Progress,5,colorAction);
            return;
        }
        if(tools.Construction is double progress)
        {
            string title=L("Монтаж","Assembly");
            foreach(var job in game.Projects)
                if(job.Worker==0&&job.East==east){title=job.Title(game.Language);break;}
            int pct=(int)(progress*100);
            int neon=Banner.Color(east);
            PortHud.Box(list,-214,211,428,79,Panel);
            Icon(list,2,-180,254,19,neon,Panel,east);
            Center(labels,-11,267,title,Math.Min(20,422d/Math.Max(1,title.Length)));
            Center(labels,-11,239,L("Удерживайте E","Hold E"),16,Soft);
            Center(labels,156,254,pct+"%",23,neon);
            PortHud.Box(list,-214,211,428,5,Rail);
            PortHud.Box(list,-214,211,428*progress,5,neon);
            return;
        }
        if(tools.Equipped)
        {
            int paint=id==1?Mint:Gold;
            PortHud.Box(list,-257,207,514,70,Panel);
            PortHud.Box(list,-257,207,4,70,paint);
            Icon(list,id,-222,242,19,paint,Panel,east);
            Center(labels,22,255,id==1?L("Удерживайте E   Лечить или поднять","Hold E   Heal or revive"):L("Удерживайте E   Строить или чинить","Hold E   Build or repair"),17,Ink);
            Center(labels,22,228,id==1?L("ЛКМ   Разместить аптечку     ПКМ   Убрать","LMB   Deploy medkit     RMB   Holster"):L("ЛКМ   Выбрать постройку     ПКМ   Убрать","LMB   Building plans     RMB   Holster"),16,paint);
            return;
        }
        if(!tools.Placing)return;
        bool valid=tools.Issue.Length==0;
        int c=valid?Mint:Red;
        PortHud.Box(list,-214,211,428,79,Panel);
        PortHud.Box(list,-214,211,4,79,c);
        Icon(list,id==3?4:id,-177,264,16,c,Panel,east);
        Center(labels,-60,264,Name(id,game.Language,east),20);
        if(id==3)Center(labels,116,264,L("8 металла","8 metal"),17,Gold);
        else Cost(list,labels,game,116,264);
        string hint=valid?L("ЛКМ  Поставить     ПКМ  Отмена","LMB  Place     RMB  Cancel"):
            tools.Issue+L("   /   ПКМ  Отмена","   /   RMB  Cancel");
        Center(labels,0,230,hint,Math.Min(17,650d/Math.Max(1,hint.Length)),c);
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int Tool,bool East,bool Dim),ScreenPolygon[]> WheelItems=new();
    private static void WheelModel(List<ScreenPolygon> list,int tool,bool east,bool dim)
    {
        list.AddRange(WheelItems.GetOrAdd((tool,east,dim),static key=>
        {
            var card=WorldArt.FieldGearProfile(key.Tool,key.East,83,56,1);
            V anchor=Combat.KitDirection(key.Tool)*193+new V(0,20,0);
            for(int i=0;i<card.Length;i++)
            {
                var poly=card[i];
                for(int j=0;j<poly.Points.Length;j++)poly.Points[j]+=anchor;
                if(key.Dim)card[i]=poly with{Color=((poly.Color&0xFEFEFE)>>1)+0x0B1520};
            }
            return card;
        }));
    }
    private readonly struct Rim
    {
        private readonly List<ScreenPolygon> list;
        internal Rim(List<ScreenPolygon> shapes){list=shapes;}
        private static V At(double angle,double r)=>new(Math.Cos(angle)*r,Math.Sin(angle)*r,0);
        internal void Disc(double r,int c)
        {
            var points=new V[64];
            for(int i=0;i<points.Length;i++)points[i]=At(Math.Tau*i/points.Length,r);
            list.Add(new(points,c));
        }
        internal void Arc(double start,double end,double a,double b,int c)
        {
            int n=(int)Math.Ceiling((end-start)*14);
            V lo=At(start,a),hi=At(start,b);
            for(int i=1;i<=n;i++)
            {
                double angle=start+(end-start)*i/n;
                V next=At(angle,a),edge=At(angle,b);
                list.Add(new(new[]{lo,hi,edge,next},c));
                lo=next;hi=edge;
            }
        }
    }

    internal static void DrawWeapons(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        string L(string a,string b)=>game.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string s,double h,int c=Ink)=>Center(labels,x,y,s,h,c);
        var wheel=game.Wheel;
        bool east=Armory.Machine(game);
        int accent=Banner.Color(east);
        var rim=new Rim(list);
        list.Add(new(new V[]{new(-800,-450,0),new(800,-450,0),new(800,450,0),new(-800,450,0)},0x040B14){Opacity=135});
        double bloom=1-Math.Pow(1-Math.Clamp(wheel.Age/.11,0,1),3);
        rim.Disc(302,0x08131E);
        for(int i=0;i<WeaponRing.Count;i++)
        {
            int key=WeaponRing.Key(i);
            bool tube=key==WeaponRing.Tube;
            bool tool=key is '7' or '8';
            var id=tube?WeaponMesh.Icebreaker.Id:tool?"":game.Belt.At(key-'0');
            bool available=tool||(tube?game.Calls.Carried:id.Length>0);
            bool active=tool?game.Tools.Equipped&&key=='6'+game.Tools.Choice:tube?game.Calls.Single:!game.Tools.Equipped&&!game.Calls.Single&&game.Weapon.Id==id;
            bool selected=i==wheel.Hover;
            int edge=selected?(available?accent:Gold):active?accent:available?Soft:0x829CAA;
            double angle=WeaponRing.Angle(i),half=Math.PI/WeaponRing.Count-.013,a=angle-half,b=angle+half;
            rim.Arc(a,b,116,290,selected?(available?east?0x154A48:0x51332E:0x303A3C):available?0x152B3D:0x101F2C);
            rim.Arc(a,b,290,selected?294+5*bloom:294,selected?edge:Rail);
            if(active)rim.Arc(angle-.16,angle+.16,283,288,accent);
            var point=WeaponRing.Direction(i)*210;
            double x=point.X,y=point.Y;
            string slot=key switch{
                '1'=>L("Основное","Primary"),'2'=>L("Второе","Second"),
                '0'=>L("Запасное","Reserve"),'3'=>L("Пистолет","Sidearm"),
                '7'=>L("Медицина","Medical"),'8'=>L("Инженерия","Engineering"),
                '4'=>L("Ближний бой","Melee"),_=>L("Поддержка","Support")};
            string name=slot;
            if(tool)
            {
                name=key=='7'?L("Аптечка","Medkit"):L("Инструмент","Tools");
                Icon(list,key-'6',x,y+13,26,key=='7'?Mint:Gold,Panel,east);
            }
            else if(available)
            {
                var fit=game.DisplayGun(id);
                var w=WeaponMesh.Resolve(id);
                name=tube?(east?"RIFT":L("Ледокол","Icebreaker")):Armory.Name(w,east);
                KitArt.Model(list,w,x,y+11,selected?.66:.61,fit.Finish,east,fit.Parts);
            }
            else
            {
                R(x-19,y+8,38,3,Rail);
                if(!tube)R(x-1,y-9,3,37,Rail);
            }
            R(x-62,y-40,21,21,available||selected?edge:Rail);
            T(x-51,y-29,((char)key).ToString(),16,available||selected?Panel:Ink);
            T(x+11,y-29,name,Math.Min(16,162d/Math.Max(1,name.Length)),available?Ink:edge);
            if(!selected)continue;
            var d=wheel.Pointer.Unit;V n=new(-d.Y,d.X,0);
            list.Add(new(new[]{d*(123+6*bloom),d*103+n*9,d*103-n*9},edge));
            T(0,47,slot,17,Soft);
            T(0,8,available?name:L("Слот пуст","Empty slot"),Math.Min(22,270d/name.Length),Ink);
            if(tool){T(0,-38,key=='7'?L("E  Лечить","E  Heal"):L("E  Строить","E  Build"),16,edge);continue;}
            T(0,-38,available?(active?L("В руках","In hand"):L("Взять","Equip")):
                tube?L("Q 1  Капсула","Q 1  Drop"):key=='4'&&game.Belt.NoBlade?L("Без клинка","No blade"):L("B  Арсенал","B  Arsenal"),17,edge);
        }
        rim.Disc(103,Panel);
        if(wheel.Hover<0)
        {
            T(0,40,L("ОРУЖИЕ","WEAPONS"),20,accent);
            T(0,0,L("Мышь  /  колесо","Mouse  /  wheel"),16);
            T(0,-33,L("или клавиша","or hotkey"),15,Soft);
        }
        R(-266,-372,532,46,Panel);
        R(-266,-372,4,46,accent);
        T(-85,-349,L("Отпустите 1 или нажмите ЛКМ","Release 1 or click LMB"),17);
        R(77,-360,2,22,Rail);
        T(172,-349,L("ПКМ  Отмена","RMB  Cancel"),17,Soft);
        Shop.Pointer(list,wheel.Pointer);
    }

    internal static void DrawWheel(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var tool=game.Tools;
        var lang=game.Language;
        bool east=game.Economy.Home.East;
        int hover=tool.Choice,accent=Banner.Color(east);
        int hot=tool.Issue.Length>0?Red:accent;
        string L(string a,string b)=>lang.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string s,double h,int c=Ink)=>Center(labels,x,y,s,h,c);
        var rim=new Rim(list);
        list.Add(new(new V[]{new(-800,-450,0),new(800,-450,0),new(800,450,0),new(-800,450,0)},0x040B14){Opacity=119});
        double bloom=1-Math.Pow(1-Math.Clamp(tool.OpenTime/.115,0,1),3);
        rim.Disc(280,0x08131E);
        for(int i=0;i<4;i++)
        {
            var d=Combat.KitDirection(i);
            bool selected=i==hover;
            double wait=tool.Wait![i];
            bool blocked=i==3&&tool.Blocked||i!=2&&wait>0;
            int edge=selected?hot:blocked?0x7C91A0:i==game.Front.ClassId?accent:Soft;
            int fill=!selected?0x152B3D:tool.Issue.Length>0?0x482733:east?0x164945:0x49332C;
            double angle=i*Math.PI*.5,start=angle-.765,end=angle+.765;
            rim.Arc(start,end,119,269,fill);
            rim.Arc(start,end,269,selected?273+5*bloom:273,selected?hot:Rail);
            if(i==game.Front.ClassId)rim.Arc(angle-.137,angle+.137,263,267,accent);
            var p=d*193;
            WheelModel(list,i,east,blocked&&!selected);
            string caption=Name(i,lang,east);
            double size=caption.Length>9?15:17;
            T(p.X,p.Y-27,caption,size,selected?Ink:edge);
            if(wait>0&&i!=2)T(p.X,p.Y-51,Math.Ceiling(wait)+L(" с"," s"),16,Gold);
            else
            {
                R(p.X-13,p.Y-60,26,19,selected?hot:Rail);
                T(p.X,p.Y-50,(i+6).ToString(),15,selected?Panel:Ink);
            }
        }
        rim.Disc(113,0x233E51);
        rim.Disc(111,Panel);
        if(hover<0)
        {
            T(0,51,L("ПОЛЕВОЙ НАБОР","FIELD KIT"),18,accent);
            Icon(list,game.Front.ClassId,0,6,21,Ink,Panel,east);
            T(0,-36,L("Выберите сектор","Choose a sector"),16);
            T(0,-61,L("мышью или колесом","mouse or wheel"),14,Soft);
        }
        else
        {
            var d=tool.Pointer.Unit;
            V n=new(-d.Y,d.X,0);
            list.Add(new(new[]{d*(123+6*bloom),d*112+n*9,d*112-n*9},hot));
            T(0,48,Name(hover,lang,east),hover==1&&east?20:22);
            string detail=hover switch
            {
                0=>L("Патроны / гранаты","Ammo / grenades"),
                1=>L("4 × 50 ОЗ","4 × 50 HP"),
                2=>L("Чертёж на карте","Map blueprint"),
                _=>L("8 металла","8 metal")
            };
            T(0,13,detail,17,Soft);
            string action=hover switch
            {
                0 or 1=>L("Размещение","Place on ground"),
                2=>L("Строительство","Construction"),
                _=>L("Установить","Place")
            };
            if(hover<2)Cost(list,labels,game,0,-24);
            else R(-39,-26,78,2,Rail);
            if(tool.Issue.Length!=0)action=tool.Issue;
            T(0,-59,action,Math.Min(17,265d/action.Length),hot);
        }
        R(-266,-357,532,46,Panel);
        R(-266,-357,4,46,accent);
        T(-85,-334,L("Отпустите 5 или нажмите ЛКМ","Release 5 or click LMB"),17);
        R(77,-345,2,22,Rail);
        T(172,-334,L("ПКМ  Отмена","RMB  Cancel"),17,Soft);
    }
}
