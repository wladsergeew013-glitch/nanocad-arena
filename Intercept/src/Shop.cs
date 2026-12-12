namespace CadDustLab;
internal static class Shop
{
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        if(game.Pilot.Open){Suits.Draw(shapes,labels,game);return;}
        const int bg=0x091522,card=0x152B3D,shade=0x1B3549,soft=0xA6BFD1,mint=0x61EADB,orange=0xFF8559,gold=0xFFDA79,ink=0xEAF5FF;
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        void Box(int x,int y,int w,int h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(int x,int y,string text,int height=20,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        string[] groups={"",L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("Пистолеты-пулемёты","Submachine guns"),L("Винтовки","Rifles"),L("Тяжёлое","Heavy"),L("Основной запас","Primary ammo"),L("Второй запас","Sidearm ammo"),game.Bomb.Enabled?L("Броня","Armor"):L("Костюм и навыки","Suit and skills"),L("Полевой набор","Field kit")};
        var w=game.Weapon;bool mods=game.ModulesOpen;int menu=game.Menu;
        Box(-800,-450,1600,900,bg);
        Box(-748,376,47,8,mint);Box(-692,376,16,8,orange);
        T(-748,307,mods?L("МОДУЛИ","MODULES"):menu==0?L("АРСЕНАЛ","ARSENAL"):groups[menu].ToUpperInvariant(),39);
        T(-746,259,mods?L("КЛАВИША   /   СНЯТЬ ИЛИ УСТАНОВИТЬ","KEY   /   REMOVE OR FIT"):L("КЛАВИШИ 1-9    /    ДОСТУПНО В ЛЮБОЙ ТОЧКЕ","KEYS 1-9    /    AVAILABLE ANYWHERE"),18,soft);
        T(331,348,game.Bomb.Enabled?L("ЛИЧНЫЙ СЧЁТ","PERSONAL WALLET"):L("ОПЫТ БОЙЦА","EXPERIENCE"),16,soft);
        T(329,293,game.Bomb.Enabled?game.Money+L(" КР"," CR"):game.Pilot.XP+" XP",36,gold);
        Box(313,-300,435,532,card);
        Box(313,226,435,6,mint);T(337,181,L("В РУКАХ","EQUIPPED"),16,mint);
        T(335,129,w.Name,32);
        KitArt.Model(shapes,w,530,42,1.93,game.Front.Paint);
        T(337,-54,L("МАГАЗИН","CAPACITY")+"   "+w.Magazine,18,soft);
        if(!game.Bomb.Enabled)T(518,-54,L("СЛОТЫ ","SLOTS ")+game.Pilot.Capacity,17,mint);
        T(337,-94,L("ЗАПАС","RESERVE")+"   "+game.Reserve,18,soft);
        T(337,-143,L("УСТАНОВЛЕНО","FITTED")+"   "+System.Numerics.BitOperations.PopCount((uint)game.Modules),18);
        for(int i=0;i<6;i++)if(((int)game.Modules&(1<<i))!=0)KitArt.Symbol(shapes,i,360+62*i,-190,mint);
        Box(332,-286,393,57,mint);
        T(353,-266,mods?L("E    КАТАЛОГ","E    CATALOG"):L("E    НАСТРОИТЬ","E    CUSTOMIZE"),23,bg);
        if(mods)
        {
            string[] names={L("Фокус","Focus"),L("Темп","Tempo"),L("Контракт","Bounty"),L("Регенерация","Recovery"),L("Сборщик","Salvage"),L("Дуга","Arc")};
            string[] desc={L("Коллиматор и увеличение","Sight and extra zoom"),L("Перезарядка быстрее на 26%","Reload time reduced by 26%"),game.Bomb.Enabled?L("+350 кр. за устранение","+350 CR per elimination"):L("+15 XP за устранение","+15 XP per elimination"),L("+15 HP за устранение","+15 HP per elimination"),L("+1 магазин за устранение","+1 magazine per elimination"),L("X   Гранатомёт   /   8 с","X   Launcher   /   8 s")};
            for(int i=0;i<6;i++)
            {
                int x=-748+i%2*522,y=101-i/2*144;
                bool fits=Combat.Fits(w,i+1),on=((int)game.Modules&(1<<i))!=0,paid=((int)game.Paid&(1<<i))!=0;
                int price=game.Bomb.Enabled?Combat.Costs[i]:Combat.ModuleXP(i),color=!fits?soft:on?mint:paid?ink:price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)?orange:gold;
                Box(x,y,507,131,on?shade:card);Box(x,y,5,131,color);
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
        else for(int i=1;i<=9;i++)
        {
            bool root=menu==0;
            var model=root?(i<=5?Combat.Catalog.First(t=>t.Category==i&&(i!=5||t.Shape=="rotor")):null):Combat.Catalog.FirstOrDefault(t=>t.Category==menu&&t.MenuSlot==i);
            if(!root&&model==null)continue;
            int x=-748+(i-1)%3*349,y=65-(i-1)/3*183;
            bool owned=!root&&game.Owned.Contains(model!.Id);
            int unlock=root?-1:Tech.Unlock(model!.Id);
            bool locked=!game.Bomb.Enabled&&unlock>=0&&!Tech.Has(game.Economy.Home.Mask,unlock);
            int price=!game.Bomb.Enabled?root?0:Combat.UnlockXP(model!.Id):root?i==8&&game.Bomb.Enabled?650:i==9?Combat.KitPrice:0:model!.Price;
            bool needsSuit=!game.Bomb.Enabled&&game.Pilot.Suit!=2&&(root?i==5:model!.Category==5);
            int color=needsSuit?orange:locked?soft:owned||price==0?mint:price>(game.Bomb.Enabled?game.Money:game.Pilot.XP)?orange:gold;
            Box(x,y,335,167,owned?shade:card);Box(x,y+128,41,39,color);
            T(x+13,y+139,i.ToString(),20,bg);
            if(model!=null)KitArt.Model(shapes,model,x+168,y+86,1.21,owned?game.Front.Paint:0);
            else KitArt.Symbol(shapes,i,x+168,y+84,color);
            T(x+15,y+17,root?groups[i]:model!.Name,19);
            string tag=locked?L("НАУКА ","TECH ")+(unlock+1):owned?L("ЕСТЬ","OWNED"):!root&&!game.Bomb.Enabled?(price>game.Pilot.XP?price+" XP":L("ОТКРЫТО","READY")):price>0?price+L(" КР"," CR"):root&&i<=5?Combat.Catalog.Count(t=>t.Category==i)+L(" МОД."," ITEMS"):"";
            if(needsSuit)tag=L("КОСТЮМ 3","SUIT 3");
            T(x+204,y+139,tag,16,color);
            if(model?.Shape is "flare" or "acid" or "vapor")
                T(x+185,y+18,model.Shape=="flare"?L("ОГОНЬ","HEAT"):model.Shape=="acid"?L("КИСЛОТА","ACID"):L("РАСПАД","VAPOR"),15,model.Color);
            if(model?.Id=="cyclone")T(x+199,y+18,L("МИНИГАН","ROTARY"),15,orange);
        }
        T(-746,-387,"B   "+L("ЗАКРЫТЬ","CLOSE")+"      0   "+L("НАЗАД","BACK"),18,soft);
        T(-305,-387,game.Notice,16,gold);
        if(!game.Bomb.Enabled&&!mods&&menu==0){Box(313,-422,435,71,gold);T(335,-396,L("V    ЗАВОД ТЕХНИКИ","V    VEHICLE FACTORY"),22,bg);}
        if(game.Fps>0)T(641,386,game.Fps+" FPS",17,game.Fps<30?orange:mint);
    }
}
