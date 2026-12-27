namespace CadDustLab;
public sealed partial record CombatSnapshot { public V ShopPointer {get;init;} public bool PrecisionMenu {get;init;} }
internal static class Shop
{
    internal const int Tab=9051;
    // Keep every original buy code, including B45/B46/B48, while the
    // two rifle families have separate, contiguous grids on screen.
    private static readonly int[] standard={1,2,3,4,7},marksman={5,6,8};
    private static int Number(int menu,bool precision,int cell)
    {
        if(menu!=4)return cell;
        var list=precision?marksman:standard;
        return cell>=1&&cell<=list.Length?list[cell-1]:0;
    }
    internal static int At(V p,bool mods,bool suit,bool root,int menu=-1,bool precision=false)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
        if(In(-754,-423,181,80))return suit?'0':'B';
        if(In(-561,-423,181,80))return suit?'B':'0';
        if(suit)
        {
            if(In(-740,-304,1470,62))return '7';
            for(int i=0;i<3;i++)
            {
                if(In(-740+i*500,0,476,258))return '1'+i;
                if(In(-740+i*500,-226,476,128))return '4'+i;
            }
            return 0;
        }
        if(In(332,-286,393,57))return 'E';
        if(mods)
        {
            for(int i=0;i<6;i++)if(In(-748+i%2*522,101-i/2*144,507,131))return i==5?'X':'1'+i;
            for(int i=0;i<4;i++)if(In(-468+i*192,-285,176,68))return '6'+i;
        }
        else
        {
            if(root&&In(313,-422,435,71))return 'V';
            if(menu>=0)for(int tab=0;tab<6;tab++)
                if(In(-748+tab*173,244,168,48))return Tab+tab;
            for(int i=0;i<9;i++)if(In(-748+i%3*349,65-i/3*183,335,167))
            {
                int slot=Number(menu,precision,i+1);
                return slot==0?0:'0'+slot;
            }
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
        if(game.Pilot.Open){Suits.Draw(shapes,labels,game);Pointer(shapes,game.ShopPointer);return;}
        const int bg=0x091522,card=0x152B3D,shade=0x1B3549,soft=0xA6BFD1,mint=0x61EADB,orange=0xFF8559,gold=0xFFDA79,ink=0xEAF5FF;
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        void Box(int x,int y,int w,int h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(int x,int y,string text,int height=20,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        string[] groups={"",L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("Пистолеты-пулемёты","Submachine guns"),L("Винтовки","Rifles"),L("Тяжёлое","Heavy"),L("Основной запас","Primary ammo"),L("Второй запас","Sidearm ammo"),game.Bomb.Enabled?L("Броня","Armor"):L("Костюм и навыки","Suit and skills"),L("Полевой набор","Field kit")};
        bool east=Armory.Machine(game);
        if(east)
        {
            for(int i=1;i<=5;i++)groups[i]=Armory.Family(i==5?5:i-1,game.Language);
            groups[6]=L("Основной заряд","Primary charge");
            groups[7]=L("Второй заряд","Backup charge");
        }
        var w=game.Weapon;bool mods=game.ModulesOpen;int menu=game.Menu;
        if(game.Pilot.Suit==3)
        {
            Box(-800,-450,1600,900,bg);
            T(-744,320,L("ПРИЗМА    /    БЛИЖНИЙ БОЙ","PRISM    /    MELEE"),35,mint);
            T(-744,258,L("Дальнобойный комплект сохранён. Смените скафандр, чтобы вернуть его.","Your ranged loadout is stored. Switch suits to restore it."),19,soft);
            int key=At(game.ShopPointer,false,false,false);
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
        int hover=At(game.ShopPointer,mods,false,menu==0&&!game.Bomb.Enabled,menu,game.PrecisionMenu);
        var preview=mods||menu==0?null:Combat.Catalog.FirstOrDefault(t=>t.Category==menu&&t.MenuSlot==hover-'0');
        if(preview!=null)w=preview;
        Box(-800,-450,1600,900,bg);
        Box(-748,376,47,8,mint);Box(-692,376,16,8,orange);
        T(-748,307,mods?L("МОДУЛИ","MODULES"):menu==0?L("АРСЕНАЛ","ARSENAL"):game.PrecisionMenu?L("СНАЙПЕРСКИЕ","PRECISION"):groups[menu].ToUpperInvariant(),39);
        if(mods)T(-746,259,L("КЛАВИША   /   СНЯТЬ ИЛИ УСТАНОВИТЬ","KEY   /   REMOVE OR FIT"),18,soft);
        else
        {
            string[] tabs={L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("ПП","SMGs"),L("Штурмовые","Assault"),L("Снайперские","Precision"),L("Тяжёлое","Heavy")};
            int selected=menu==0?-1:menu==4?game.PrecisionMenu?4:3:menu==5?5:menu-1;
            for(int i=0;i<6;i++)
            {
                int x=-748+173*i;
                Box(x,244,168,48,i==selected?mint:hover==Tab+i?0x304E65:card);
                T(x+14,260,tabs[i],17,i==selected?bg:hover==Tab+i?ink:soft);
            }
            if(menu==4)T(-182,320,L("9   СМЕНИТЬ ГРУППУ","9   SWITCH CLASS"),16,soft);
        }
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
        KitArt.Model(shapes,w,530,42,1.93,w.Id==game.Weapon.Id?game.Front.Paint:0,east);
        T(337,-54,(east?L("ЗАРЯД","CHARGE"):L("МАГАЗИН","CAPACITY"))+"   "+w.Magazine,18,soft);
        T(532,-54,w.Shape=="flare"?L("4–20 М","4–20 M"):L("ДО  ","MAX  ")+(w.Range/36).ToString("0.#")+L(" М"," M"),17,mint);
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
                "pistol"=>L("Лёгкое   /   Второй слот","Light   /   Secondary"),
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
            var reason=!game.Bomb.Enabled&&w.Category==5&&game.Pilot.Suit!=2?L("Тяжёлый костюм    B / 8 / 3","Heavy suit    B / 8 / 3"):
                !game.Bomb.Enabled&&gate>=0&&!Tech.Has(game.Economy.Home.Mask,gate)?L("Изучить    M / 5 / ","Research    M / 5 / ")+(gate+1):
                game.Owned.Contains(w.Id)?L("Уже в комплекте","Owned"):
                !game.Bomb.Enabled&&game.Pilot.XP<Combat.UnlockXP(w.Id)?L("Нужно ","Requires ")+Combat.UnlockXP(w.Id)+" XP":
                game.Bomb.Enabled&&game.Money<w.Price?L("Нужно ","Requires ")+w.Price+L(" КР"," CR"):"";
            int fee=game.Bomb.Enabled?0:Army.EquipmentCost(w.Id);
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
        T(337,-94,L("ЗАПАС","RESERVE")+"   "+game.Reserve,18,soft);
        T(337,-143,L("УСТАНОВЛЕНО","FITTED")+"   "+System.Numerics.BitOperations.PopCount((uint)game.Modules),18);
        for(int i=0;i<6;i++)if(((int)game.Modules&(1<<i))!=0)KitArt.Symbol(shapes,i,360+62*i,-190,mint);
        }
        Box(332,-286,393,57,hover=='E'?ink:mint);
        T(353,-266,mods?L("E    КАТАЛОГ","E    CATALOG"):L("E    НАСТРОИТЬ","E    CUSTOMIZE"),23,bg);
        if(mods)
        {
            string[] names={L("Фокус","Focus"),L("Темп","Tempo"),L("Контракт","Bounty"),L("Регенерация","Recovery"),L("Сборщик","Salvage"),L("Дуга","Arc")};
            string[] desc={L("Коллиматор и увеличение","Sight and extra zoom"),L("Перезарядка быстрее на 26%","Reload time reduced by 26%"),game.Bomb.Enabled?L("+350 кр. за устранение","+350 CR per elimination"):L("+15 XP за устранение","+15 XP per elimination"),L("+15 HP за устранение","+15 HP per elimination"),L("+1 магазин за устранение","+1 magazine per elimination"),L("СКМ   Подствольник   /   8 с","MMB   Launcher   /   8 s")};
            for(int i=0;i<6;i++)
            {
                int x=-748+i%2*522,y=101-i/2*144;
                bool fits=Combat.Fits(w,i+1),on=((int)game.Modules&(1<<i))!=0,paid=((int)game.Paid&(1<<i))!=0;
                int price=game.Bomb.Enabled?Combat.Costs[i]:Combat.ModuleXP(i),color=!fits?soft:on?mint:paid?ink:price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)?orange:gold;
                Box(x,y,507,131,hover==(i==5?'X':'1'+i)?0x26485C:on?shade:card);Box(x,y,5,131,color);
                KitArt.Symbol(shapes,i,x+50,y+66,color);
                T(x+90,y+81,(i==5?"X":(i+1).ToString())+"   "+names[i],21);
                T(x+90,y+42,desc[i],17,soft);
                T(x+335,y+84,!fits?L("НЕЛЬЗЯ","N/A"):on?L("АКТИВЕН","FITTED"):paid?L("СНЯТ","OFF"):game.Bomb.Enabled?price.ToString():price>game.Pilot.XP?price+" XP":L("ДОСТУПЕН","READY"),16,color);
            }
            T(-746,-260,L("ЦВЕТ КОРПУСА","FINISH"),22);
            for(int i=0;i<4;i++)
            {
                int x=-468+i*192;
                Box(x,-285,176,68,game.Front.Paint==i?ink:shade);
                Box(x+52,-275,112,48,KitArt.Color(w,i));
                T(x+17,-261,(i+6).ToString(),21,game.Front.Paint==i?bg:ink);
            }
        }
        else for(int cell=1;cell<=9;cell++)
        {
            int i=Number(menu,game.PrecisionMenu,cell);
            if(i==0)continue;
            bool root=menu==0;
            var model=root?(i<=5?Combat.Catalog.First(t=>t.Category==i&&(i!=5||t.Shape=="rotor")):null):Combat.Catalog.FirstOrDefault(t=>t.Category==menu&&t.MenuSlot==i);
            if(!root&&(model==null||game.Bomb.Enabled&&model.Id=="salvo"))continue;
            int x=-748+(cell-1)%3*349,y=65-(cell-1)/3*183;
            bool owned=!root&&game.Owned.Contains(model!.Id);
            int unlock=root?-1:Tech.Unlock(model!.Id);
            bool locked=!game.Bomb.Enabled&&unlock>=0&&!Tech.Has(game.Economy.Home.Mask,unlock);
            int price=!game.Bomb.Enabled?root?0:Combat.UnlockXP(model!.Id):root?i==8&&game.Bomb.Enabled?Combat.VestPrice:i==9?Combat.KitPrice:0:model!.Price;
            bool needsSuit=!game.Bomb.Enabled&&game.Pilot.Suit!=2&&(root?i==5:model!.Category==5);
            int color=needsSuit?orange:locked?soft:owned||price==0?mint:price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)?orange:gold;
            bool over=hover=='0'+i;
            int fee=root||game.Bomb.Enabled||owned?0:Army.EquipmentCost(model!.Id);
            bool unavailable=fee>game.Field.Budget||needsSuit||locked||!root&&price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)&&!owned;
            Box(x,y,335,167,over?0x28485D:unavailable?0x16232F:owned?shade:card);
            if(over)Box(x,y,335,4,mint);Box(x,y+128,41,39,color);
            T(x+13,y+139,i.ToString(),20,bg);
            if(model!=null)KitArt.Model(shapes,model,x+168,y+86,1.18,game.Weapon.Id==model.Id?game.Front.Paint:0,east);
            else KitArt.Symbol(shapes,i,x+168,y+84,color);
            T(x+15,y+17,root?groups[i]:Armory.Name(model!,east),19);
            string tag=locked?L("НАУКА ","TECH ")+(unlock+1):owned?L("ЕСТЬ","OWNED"):!root&&!game.Bomb.Enabled?(price>game.Pilot.XP?price+" XP":L("ОТКРЫТО","READY")):price>0?price+L(" КР"," CR"):root&&i<=5?Combat.Catalog.Count(t=>t.Category==i)+L(" МОД."," ITEMS"):"";
            if(fee>0&&!locked&&price<=game.Pilot.XP)tag=fee+L(" ВЛ"," INF");
            if(needsSuit)tag=L("НУЖЕН ТЯЖЁЛЫЙ КОСТЮМ","HEAVY SUIT REQUIRED");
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
        if(!game.Bomb.Enabled&&!mods&&menu==0){Box(313,-422,435,71,gold);T(335,-396,L("V    ЗАВОД ТЕХНИКИ","V    VEHICLE FACTORY"),22,bg);}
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
