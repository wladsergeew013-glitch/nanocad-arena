namespace CadDustLab;
public sealed partial record CombatSnapshot
{
    public V ShopPointer {get;init;}
    public bool PrecisionMenu {get;init;}
    internal Fitting[] DisplayGuns {get;init;}=Array.Empty<Fitting>();
    internal Fitting DisplayGun(string id)
    {
        if(id==Weapon.Id)return new(id,Modules,Front.Paint);
        foreach(var fit in DisplayGuns)if(fit.Id==id)return fit;
        return new(id,Module.None,0);
    }
}
public sealed partial class Combat
{
    // One immutable list per open catalogue frame. Pointer motion can only
    // change the detail pane, never the build of a neighbouring gun.
    private Fitting[] ShopModels()
    {
        if(RingOpen)
        {
            var belt=BeltView();
            return Enumerable.Range(0,5).Select(belt.At).Where(id=>id.Length>0).Select(FitForPack).ToArray();
        }
        if(Menu is <0 or >5||modulesOpen||lockerOpen||suitOpen||grenadeShop)return Array.Empty<Fitting>();
        return Catalog.Where(w=>Menu==0||w.Category==Menu).Select(w=>FitForPack(w.Id)).ToArray();
    }
}
internal static partial class Shop
{
    internal const int Tab=9051;
    // Keep every original buy code, including B45/B46/B48, while the
    // two rifle families have separate, contiguous grids on screen.
    private static readonly int[] standard={1,2,3,4,7},marksman={5,6,8};
    internal static int PrecisionSlot(int index)=>Number(4,true,index);
    private static readonly int[] categories={1,2,3,4,6,5};
    private static int Family(WeaponSpec gun)=>gun.Shape=="sniper"?6:gun.Category;
    private static int Number(int menu,bool precision,int cell)
    {
        if(menu!=4)return cell;
        var list=precision?marksman:standard;
        return cell>=1&&cell<=list.Length?list[cell-1]:0;
    }
    internal static int At(V p,bool suit,bool root,int menu=-1,bool precision=false,bool recall=false,bool perks=false)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(In(-754,-423,181,80))return suit?'0':'B';
        if(In(-561,-423,181,80))return suit?'B':'0';
        if(suit)
        {
            if(In(267,-420,472,67))return '9';
            if(In(13,-73,703,56))return '8';
            if(In(-740,-304,1470,62))return '7';
            for(int i=0;i<3;i++)
            {
                if(In(-740+i*500,0,476,258))return '1'+i;
                if(In(-740+i*500,-226,476,128))return '4'+i;
            }
            return 0;
        }
        if(root&&recall&&In(-77,310,346,75))return 'R';
        if(In(332,-286,393,57))return 'E';
        if(menu>=0&&In(313,244,435,48))return 'G';
        if(menu==0)
        {
            if(In(-559,310,175,75))return '8';
            if(root&&In(-373,310,279,75))return 'I';
            if(!root&&In(-373,310,410,75))return '9';
            if(root&&perks&&In(-748,394,197,47))return '9';
            for(int i=0;i<categories.Length;i++)
                if(In(-748+i%3*349,4-i/3*304,335,288))return '0'+categories[i];
            return 0;
        }
        if(menu>0)for(int tab=0;tab<6;tab++)
            if(In(-748+tab*173,244,168,48))return Tab+tab;
        for(int i=0;i<9;i++)if(In(-748+i%3*349,65-i/3*183,335,167))
        {
            int slot=Number(menu,precision,i+1);
            return slot==0?0:'0'+slot;
        }
        return 0;
    }
    private static readonly Lazy<ScreenPolygon[]>[] BladeIcons=Enumerable.Range(0,3)
        .Select(index=>new Lazy<ScreenPolygon[]>(()=>WorldArt.EdgeCard(index))).ToArray();
    private static readonly Lazy<ScreenPolygon[]>[] Portraits=Enumerable.Range(0,3).Select(index=>new Lazy<ScreenPolygon[]>(()=>
    {
        var actor=new ActorView(1,new V(0,0,64),true,.115,0,false)
            {Kit="knife",Suit=3,EdgeKit=index,Heading=Math.PI-.34,Speed=80};
        var camera=new V(0,-158,47);
        V Project(V p)
        {
            double k=970/(p.Y-camera.Y);
            return new V(517+p.X*k,-13+(p.Z-36)*k,0);
        }
        return WorldArt.Soldier(actor,camera,null)
            .Select(face=>new ScreenPolygon(face.Points.Select(Project).ToArray(),face.Color)).ToArray();
    })).ToArray();
    internal static void Pointer(List<ScreenPolygon> list,V p)
    {
        list.Add(new(new[]{p,p+new V(0,-29,0),p+new V(8,-21,0),p+new V(25,-21,0)},0x040D1B));
        list.Add(new(new[]{p+new V(2,-4,0),p+new V(2,-24,0),p+new V(8,-18,0),p+new V(19,-18,0)},0xEFFFFC));
    }
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        if(game.Locker is {} drawer){Workbench.DrawLocker(shapes,labels,game,drawer);return;}
        if(game.ModulesOpen){Workbench.Draw(shapes,labels,game);return;}
        if(game.Pilot.Open){Suits.Draw(shapes,labels,game);Pointer(shapes,game.ShopPointer);return;}
        const int bg=0x091522,card=0x152B3D,shade=0x1B3549,soft=0xA6BFD1,mint=0x61EADB,orange=0xFF8559,gold=0xFFDA79,ink=0xEAF5FF;
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        void Box(int x,int y,int w,int h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(int x,int y,string text,int height=20,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        string[] groups={"",L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("Пистолеты-пулемёты","Submachine guns"),L("Штурмовые","Assault rifles"),L("Тяжёлое","Heavy weapons"),L("Снайперские","Sniper rifles")};
        bool east=Armory.Machine(game);
        var w=game.Weapon;int menu=game.Menu;
        void Loadouts()
        {
            if(!game.CanRecall||menu!=0)return;
            bool hot=At(game.ShopPointer,false,true,recall:true)=='R';
            Box(-77,310,346,75,hot?0x275360:0x173844);
            Box(-56,330,39,36,mint);T(-45,340,"R",18,bg);
            T(3,338,L("МОИ КОМПЛЕКТЫ","MY LOADOUTS"),19,ink);
        }
        if(game.Pilot.Suit==3)
        {
            Box(-800,-450,1600,900,bg);
            T(-744,320,L("ПРИЗМА    /    БЛИЖНИЙ БОЙ","PRISM    /    MELEE"),35,mint);
            T(-744,258,L("Дальнобойный комплект сохранён. Смените скафандр, чтобы вернуть его.","Your ranged loadout is stored. Switch suits to restore it."),19,soft);
            Loadouts();int key=At(game.ShopPointer,false,false);
            string[] traits={L("Быстрая серия","Rapid chain"),L("Дальний выпад","Long reach"),L("Удар по группе","Area sweep")};
            for(int i=0;i<3;i++)
            {
                int x=-748+i*349;
                Box(x,65,335,167,key=='1'+i?0x2F5166:card);Box(x,222,335,9,game.EdgeKit==i?mint:soft);
                T(x+19,183,(i+1)+"   "+Combat.EdgeName(i,game.Language),22);
                shapes.AddRange(BladeIcons[i].Value);
                T(x+17,80,traits[i],16,soft);
            }
            Box(323,-301,425,533,0x132A3D);
            for(int i=1;i<13;i++)Box(339,205-i*37,394,1,0x1B3549);
            int focus=key is >='1' and <='3'?key-'1':game.EdgeKit;
            shapes.AddRange(Portraits[focus].Value);
            Box(323,224,79,8,mint);Box(323,-301,425,49,card);
            T(344,-285,L("ИНФИЛЬТРАТОР   /   ЩИТ 50","INFILTRATOR   /   SHIELD 50"),18,mint);
            string[] info={L("Два лезвия. Самая частая атака.","Twin blades. Fastest attacks."),
                L("Дальний выпад. Одна цель.","Long lunge. Single target."),
                L("Медленный взмах по нескольким целям.","Slow sweep hitting multiple targets.")};
            Box(-748,-109,1033,156,0x102234);
            T(-725,-4,Combat.EdgeName(focus,game.Language),24,mint);
            var stats=Combat.EdgeStats(focus);
            T(-381,-4,L("Урон  ","Damage  ")+stats.Power,20,ink);
            T(-102,-4,L("Цикл  ","Cycle  ")+stats.Delay.ToString("F2")+L(" с"," s"),20,mint);
            T(-725,-55,info[focus],21,ink);
            T(-725,-89,L("Удар со спины обходит броню пехоты.","Rear strikes bypass infantry plating."),18,soft);
            Box(-748,-301,334,167,card);
            T(-725,-190,L("Z   МАСКИРОВКА","Z   CLOAK"),21,mint);
            T(-725,-236,L("6 с   /   Откат 18 с","6 s   /   Recharge 18 s"),17);
            T(-725,-268,L("Атака снимает эффект","Attack ends cloak"),16,soft);
            Box(-399,-301,335,167,key=='8'?shade:card);T(-380,-193,L("8   СКАФАНДРЫ","8   SUITS"),21,gold);
            T(-380,-236,L("Вернуть обычную броню","Restore normal suit"),17);
            T(-380,-268,L("и прежнее оружие","and previous loadout"),16,soft);
            Box(-748,-412,179,63,key=='B'?shade:card);
            T(-726,-388,L("B    Закрыть","B    Close"),18,ink);
            T(-528,-387,L("1–3   Смена модуля в бою","1–3   Switch module in combat"),18,soft);
            Pointer(shapes,game.ShopPointer);return;
        }
        if(game.ShopGrenade.HasValue){DrawGrenadeShop(shapes,labels,game);return;}
        int hover=At(game.ShopPointer,false,menu==0&&!game.Bomb.Enabled,menu,game.PrecisionMenu,game.CanRecall,game.Career.Enabled);
        var preview=menu==0?null:Combat.Catalog.FirstOrDefault(t=>t.Category==menu&&t.MenuSlot==hover-'0');
        if(preview!=null)w=preview;
        Box(-800,-450,1600,900,bg);
        if(menu==0)
        {
            void Page(int x,int width,int key,string title)
            {
                bool on=key==0;
                Box(x,310,width,75,on?mint:hover==key?0x304E65:card);
                T(x+16,337,title,20,on?bg:ink);
            }
            Page(-748,178,0,L("ОРУЖИЕ","WEAPONS"));
            Page(-559,175,'8',L("8  БРОНЯ","8  ARMOR"));
            if(!game.Bomb.Enabled)
            {
                Page(-373,279,'I',L("I   ИНВЕНТАРЬ","I   INVENTORY"));
                Loadouts();
                if(game.Career.Enabled)
                {
                    Box(-748,394,197,47,hover=='9'?0x304E65:card);
                    T(-730,409,L("9   ПЕРКИ","9   PERKS"),17,mint);
                }
                T(-530,409,L("При высадке полный боезапас","Full ammunition on deployment"),16,soft);
            }
            else Page(-373,410,'9',L("9   STRUT + БРОНЯ","9   STRUT + ARMOR")+"   "+Combat.KitPrice);
            for(int cell=0;cell<categories.Length;cell++)
            {
                int i=categories[cell],x=-748+cell%3*349,y=4-cell/3*304;
                bool hot=hover=='0'+i;
                var icon=Combat.Catalog.First(t=>Family(t)==i&&(i!=5||t.Shape=="rotor"));
                int count=Combat.Catalog.Count(t=>Family(t)==i&&(!game.Bomb.Enabled||t.Id!="salvo"));
                var kit=game.DisplayGun(icon.Id);
                Box(x,y,335,288,hot?0x26485E:card);
                Box(x,y+239,49,49,hot?ink:mint);
                T(x+17,y+252,i.ToString(),23,bg);
                T(x+201,y+255,count+L(" МОД."," ITEMS"),16,hot?ink:soft);
                KitArt.Model(shapes,icon,x+167,y+157,hot?1.42:1.32,kit.Finish,east,kit.Parts);
                T(x+18,y+47,groups[i],23,ink);
                string desc=i switch{
                    1=>L("Личное оружие","Sidearms"),
                    2=>L("Ближняя дистанция","Close range"),
                    3=>L("Стрельба на ходу","Run and gun"),
                    4=>L("Средняя дистанция","Mid range"),
                    6=>L("Дальний бой   /   Оптика","Long range   /   Scopes"),
                    _=>game.Bomb.Enabled?L("Огневая поддержка","Fire support"):
                        east?L("Тяжёлая броня","Heavy armor"):L("Средняя и тяжёлая броня","Medium and heavy armor")};
                T(x+18,y+18,desc,16,hot?mint:soft);
                if(hot)Box(x,y,335,4,mint);
            }
        }
        else
        {
            Box(-748,376,47,8,mint);Box(-692,376,16,8,orange);
            T(-748,307,groups[game.PrecisionMenu?6:menu].ToUpperInvariant(),39);
            string[] tabs={L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("ПП","SMGs"),L("Штурмовые","Assault"),L("Снайперские","Precision"),L("Тяжёлое","Heavy")};
            int selected=menu==4?game.PrecisionMenu?4:3:menu==5?5:menu-1;
            for(int i=0;i<6;i++)
            {
                int x=-748+173*i;
                Box(x,244,168,48,i==selected?mint:hover==Tab+i?0x304E65:card);
                T(x+14,260,tabs[i],17,i==selected?bg:hover==Tab+i?ink:soft);
            }
        }
        Box(313,244,435,48,hover=='G'?0x304E65:card);
        ToolHud.Icon(shapes,3,342,268,16,mint,card,east);
        T(372,260,L("G   Гранаты","G   Grenades"),18,mint);
        T(662,260,game.BeltGrenades.Count+" / "+Payloads.Limit,17,soft);
        if(menu==4)T(-182,320,L("9   СМЕНИТЬ ГРУППУ","9   SWITCH CLASS"),16,soft);
        T(331,348,game.Bomb.Enabled?L("ЛИЧНЫЙ СЧЁТ","PERSONAL WALLET"):L("ОПЫТ БОЙЦА","EXPERIENCE"),16,soft);
        if(!game.Bomb.Enabled)
        {
            Resources.Icon(shapes,Resources.Cash,571,311,15);
            T(601,299,game.Field.Budget.ToString(),23,gold);
        }
        T(329,293,game.Bomb.Enabled?game.Money+L(" КР"," CR"):game.Pilot.XP+" XP",36,gold);
        Box(313,-300,435,532,card);
        Box(313,226,435,6,mint);T(337,181,preview==null?L("В РУКАХ","EQUIPPED"):L("ОБЗОР","PREVIEW"),16,mint);
        T(335,129,Armory.Name(w,east),32);
        var focused=game.DisplayGun(w.Id);
        KitArt.Model(shapes,w,530,42,1.93,focused.Finish,east,focused.Parts);
        T(337,-54,(east?L("ЗАРЯД","CHARGE"):L("МАГАЗИН","CAPACITY"))+"   "+Mounts.Capacity(w,focused.Parts),18,soft);
        T(532,-54,w.Shape=="flare"?L("4–20 М","4–20 M"):L("ДО  ","MAX  ")+(Discharge.Reach(w)/36).ToString("0.#")+L(" М"," M"),17,mint);
        if(preview!=null)
        {
            string note=w.Shape switch{
                "shotgun"=>L("Веер дроби   /   "+w.Pellets+" следов","Spread   /   "+w.Pellets+" trails"),
                "acid"=>L("Кислота   /   Урон при контакте","Acid   /   Damage on contact"),
                "flare"=>L("Колесо   /   Дальше и уже","Wheel   /   Reach vs width"),
                "rocket"=>L("Прямой пуск   /   180 по технике","Direct fire   /   180 vs vehicle"),
                "pulse"=>L("Плазма против тяжёлой брони","Plasma against armor"),
                "vapor"=>L("Луч   /   Дезинтеграция","Beam   /   Disintegration"),
                "smg"=>L("Быстрые очереди   /   Лёгкие цели","Rapid bursts   /   Light targets"),
                "rotor" or "machinegun"=>L("Плотный огонь по пехоте","Sustained fire against infantry"),
                "sniper"=>L("Оптика   /   Дальняя дистанция","Optics   /   Long distance"),
                "pistol"=>game.Bomb.Enabled?L("Лёгкое   /   Слот 2","Light   /   Slot 2"):L("Лёгкое   /   Слот 3","Light   /   Slot 3"),
                _=>L("Винтовка   /   Средняя дистанция","Rifle   /   Medium distance")};
            if(east)
            {
                var cell=Armory.Collective(w.Id);
                note=L(cell.Ru,cell.En);
            }
            if(w.Shape=="sniper")note=w.Id switch{
                "scout"=>L("Разведка  /  быстрый повтор","Scout  /  quick follow-up"),
                "awp"=>L("Тяжёлая  /  пробитие в голову","Heavy  /  lethal headshot"),
                _=>L("Энергия  /  цифровая сетка","Energy  /  digital reticle")};
            T(337,-81,note,16,ink);
            T(337,-108,L("Урон  ","Damage  ")+(w.Pellets>1?w.Pellets+"×":"")+w.Damage+"    "+L("Пауза  ","Interval  ")+w.Interval+" s",16,soft);
            var (near,far,min)=Discharge.Decay(w);
            string M(double d)=>(d/36).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+L(" м"," m");
            string fall=min<1?L("Спад с ","Falloff from ")+M(near)+"  →  "+Math.Round(min*100)+"% "+L("с ","at ")+M(far):
                w.Shape=="flare"?L("Ширина 6–2 м","Width 6–2 m"):L("Без спада урона","No damage falloff");
            T(337,-136,fall,15,mint);
            int gate=Tech.Unlock(w.Id);
            var reason=!game.Bomb.Enabled&&w.Category==5&&!Combat.SupportsHeavy(east,game.Pilot.Suit)?!east?L("Средняя броня   B / 8 / 2","Medium suit   B / 8 / 2"):L("Тяжёлый костюм    B / 8 / 3","Heavy suit    B / 8 / 3"):
                !game.Bomb.Enabled&&gate>=0&&!Tech.Has(game.Economy.Home.Mask,gate)?L("Изучить    M / 5 / ","Research    M / 5 / ")+(gate+1):
                game.Owned.Contains(w.Id)?game.Bomb.Enabled?L("Уже в комплекте","Owned"):L("Выбрать   /   Уже в комплекте","Select   /   Already owned"):
                !game.Bomb.Enabled&&game.Pilot.XP<game.Career.Score.WeaponNeed(w.Id)?L("Нужно ","Requires ")+game.Career.Score.WeaponNeed(w.Id)+" XP":
                game.Bomb.Enabled&&game.Money<w.Price?L("Нужно ","Requires ")+w.Price+L(" КР"," CR"):"";
            int fee=game.Bomb.Enabled||game.Owned.Contains(w.Id)?0:Army.EquipmentCost(w.Id);
            if(reason==""&&fee>game.Field.Budget)reason=L("Не хватает влияния","Insufficient influence");
            T(337,-174,reason==""?L("ДОСТУПНО","AVAILABLE"):reason,17,reason==""?mint:orange);
            if(fee>0)
            {
                T(337,-211,L("Выдача из штаба","HQ issue"),16,soft);
                Resources.Price(game,shapes,labels,552,-211,fee,cursor:game.ShopPointer);
            }
        }
        else
        {
        T(337,-94,L("ПАТРОНЫ","AMMO")+"   "+game.Reserve+" / "+w.Rule.Ammo.Limit,18,soft);
        T(337,-143,L("УСТАНОВЛЕНО","FITTED")+"   "+System.Numerics.BitOperations.PopCount((uint)game.Modules),18);
        int zoom=Mounts.Zoom(w,game.Modules);
        if(zoom>0)T(337,-197,L("Оптика ×","Optics ×")+zoom,18,mint);
        int xIcon=zoom>0?489:358;
        for(int i=1;i<6;i++)if(((int)game.Modules&(1<<i))!=0){KitArt.Symbol(shapes,i,xIcon,-190,mint);xIcon+=49;}
        }
        Box(332,-286,393,57,hover=='E'?ink:mint);
        T(353,-266,L("E    НАСТРОИТЬ","E    CUSTOMIZE"),23,bg);
        if(menu!=0)for(int cell=1;cell<=9;cell++)
        {
            int i=Number(menu,game.PrecisionMenu,cell);
            if(i==0)continue;
            var model=Combat.Catalog.FirstOrDefault(t=>t.Category==menu&&t.MenuSlot==i);
            if(model==null||game.Bomb.Enabled&&model.Id=="salvo")continue;
            int x=-748+(cell-1)%3*349,y=65-(cell-1)/3*183;
            bool owned=game.Owned.Contains(model.Id);
            int unlock=Tech.Unlock(model.Id);
            bool locked=!owned&&!game.Bomb.Enabled&&unlock>=0&&!Tech.Has(game.Economy.Home.Mask,unlock);
            int price=game.Bomb.Enabled?model.Price:game.Career.Score.WeaponNeed(model.Id);
            bool needsSuit=!game.Bomb.Enabled&&!Combat.SupportsHeavy(east,game.Pilot.Suit)&&model.Category==5;
            int color=needsSuit?orange:locked?soft:owned||price==0?mint:price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)?orange:gold;
            bool over=hover=='0'+i;
            int fee=game.Bomb.Enabled||owned?0:Army.EquipmentCost(model.Id);
            bool unavailable=fee>game.Field.Budget||needsSuit||locked||price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)&&!owned;
            Box(x,y,335,167,over?0x28485D:unavailable?0x16232F:owned?shade:card);
            if(over)Box(x,y,335,4,mint);Box(x,y+128,41,39,color);
            T(x+13,y+139,(game.PrecisionMenu?cell:i).ToString(),20,bg);
            var fit=game.DisplayGun(model.Id);
            KitArt.Model(shapes,model,x+168,y+86,1.18,fit.Finish,east,fit.Parts);
            T(x+15,y+17,Armory.Name(model,east),19);
            string tag=locked?L("НАУКА ","TECH ")+(unlock+1):owned?L("ЕСТЬ","OWNED"):!game.Bomb.Enabled?(price>game.Pilot.XP?price+" XP":L("ОТКРЫТО","READY")):price+L(" КР"," CR");
            if(fee>0&&!locked&&price<=game.Pilot.XP)tag=fee+L(" ВЛ"," INF");
            if(needsSuit)tag=east?L("НУЖНА ТЯЖЁЛАЯ БРОНЯ","HEAVY ARMOR REQUIRED"):L("ОТ СРЕДНЕЙ БРОНИ","MEDIUM ARMOR OR UP");
            if(unavailable)
            {
                Box(x+41,y+128,294,39,0x402D2C);
                if(!needsSuit&&!locked)tag=L("НУЖНО ","NEED ")+tag;
            }
            T(x+(unavailable?58:204),y+139,tag,16,unavailable?orange:color);
            if(model?.Shape is "flare" or "acid" or "vapor")
                T(x+185,y+18,model.Shape=="flare"?L("ОГОНЬ","HEAT"):model.Shape=="acid"?L("КИСЛОТА","ACID"):L("РАСПАД","VAPOR"),15,model.Color);
            if(model?.Id=="cyclone")T(x+199,y+18,east?L("ДУГА","ARC"):L("МИНИГАН","ROTARY"),15,orange);
        }
        Box(-752,-412,175,63,hover=='B'?shade:card);Box(-563,-412,175,63,hover=='0'?shade:card);
        T(-731,-387,"B   "+L("ЗАКРЫТЬ","CLOSE")+"      0   "+L("НАЗАД","BACK"),18,soft);
        if(!game.Bomb.Enabled&&game.Pilot.Suit!=3&&Combat.Kits.TryGetValue(game.Belt.Next??"",out var deploy))
        {
            T(-367,-362,L("ПРИ ВЫСАДКЕ   ","ON RESPAWN   ")+Armory.Name(deploy,east),18,mint);
            T(-367,-392,game.Notice.Length>0?game.Notice:L("Выбери ствол клавишей слота, чтобы запомнить его","Use a slot key to remember your issued weapon"),14,game.Notice.Length>0?gold:soft);
        }
        else T(-367,-387,game.Notice,15,gold);
        if(!game.Bomb.Enabled)
        {
            var p=game.ShopPointer;
            string? hint=p.X is >=550 and <=740&&p.Y is >=290 and <=337?Resources.Detail(game,Resources.Cash):
                labels.Find(t=>t.Tooltip!=null)?.Tooltip;
            if(hint!=null)T(-725,-439,hint,16,mint);
        }
        Pointer(shapes,game.ShopPointer);
        if(game.Fps>0)T(641,386,game.Fps+" FPS",17,game.Fps<30?orange:mint);
    }
}
