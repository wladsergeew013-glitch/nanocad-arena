namespace CadDustLab;
internal static class Shop
{
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        const int baseColor=0x0C1928,panel=0x1B3041,mute=0xAFC6D6,mint=0x68EECB,coral=0xFF8860,gold=0xFFE088;
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        double s=.77+.23*Combat.InterfaceScale(game.InterfaceSize);
        void Box(int x,int y,int w,int h,int c)=>PortHud.Box(shapes,x*s,y*s,w*s,h*s,c);
        void Text(int x,int y,string text,int height=20,int c=0xF5FAFF)=>labels.Add(new(new(x*s,y*s,90),text,height*s,c));
        Box(-710,-381,1420,762,baseColor);
        Box(-710,373,1420,8,mint);
        Text(-666,302,game.ModulesOpen?L("МОДУЛИ","MODULES"):L("СНАБЖЕНИЕ","SUPPLY"),38);
        Text(-272,309,L("ЗАКУПКА","SHOP")+"   "+Math.Ceiling(game.BuyTime)+L(" С"," S"),19,mute);
        Text(391,303,$"{game.Money} "+L("КР","CR"),34,gold);
        string[] names={L("Каталог","Catalog"),L("Пистолеты","Pistols"),L("Дробовики","Shotguns"),L("Пистолеты-пулемёты","Submachine guns"),L("Винтовки","Rifles"),L("Пулемёты","Heavy")};
        Text(-666,244,game.ModulesOpen?game.Weapon.Name:names[game.Menu].ToUpperInvariant(),22,mint);
        Text(-51,245,L("ЦЕНА","COST"),17,mute);
        void Row(int index,string name,string note,int price,bool owned=false,bool disabled=false)
        {
            int y=187-(index-1)*51;
            int accent=disabled?mute:owned?mint:price>game.Money?coral:gold;
            Box(-671,y-12,819,46,panel);
            Box(-671,y-12,52,46,0x2A4458);
            Text(-652,y+3,index.ToString(),21,mint);
            Text(-600,y+4,name,20,disabled?mute:0xFFFFFF);
            Text(-316,y+5,note,16,mute);
            Text(-50,y+4,disabled?"—":owned?L("ЕСТЬ","OWNED"):price==0?"›":price.ToString(),20,accent);
        }
        if(game.ModulesOpen)
        {
            var mods=new[]{L("Фокус","Focus"),L("Темп","Tempo"),L("Контракт","Bounty")};
            var effect=new[]{L("Усиленное приближение","Extra zoom"),L("Перезарядка −26%","Reload −26%"),L("+350 за выбывание","+350 per elimination")};
            for(int i=0;i<3;i++)Row(i+1,mods[i],effect[i],Combat.Costs[i],((int)game.Modules&(1<<i))!=0,!Combat.Fits(game.Weapon,i+1));
            Text(-656,-3,L("Модули закрепляются за выбранной моделью до конца матча.","Upgrades stay with this model until the end of the match."),18,mute);
        }
        else if(game.Menu==0)
        {
            for(int i=1;i<=5;i++)
            {
                var picks=Combat.Catalog.Where(w=>w.Category==i);
                Row(i,names[i],L("от ","from ")+picks.Min(w=>w.Price),0);
            }
            for(int i=0;i<2;i++)
            {
                var gear=Combat.Catalog.FirstOrDefault(w=>w.Id==game.Owned[i]);
                Row(i+6,i==0?L("Боезапас","Primary ammo"):L("Патроны пистолета","Pistol ammo"),gear?.Name??"—",gear?.Rule.Ammo.Price??0,false,gear==null);
            }
            Row(8,L("Броня","Armor"),"100",650,game.Armor>=100);
            Row(9,L("Быстрый комплект","Field kit"),L("STRUT + броня","STRUT + armor"),Combat.KitPrice,false,game.Owned[0]!="");
        }
        else foreach(var w in Combat.Catalog.Where(w=>w.Category==game.Menu))
            Row(w.MenuSlot,w.Name,$"{w.Magazine}   /   {w.Reload:0.0} s",w.Price,game.Owned.Contains(w.Id));
        Box(192,-237,477,501,panel);
        Text(220,214,L("В РУКАХ","EQUIPPED"),17,mute);
        Text(220,159,game.Weapon.Name,31);
        Box(221,132,410,4,game.Weapon.Color);
        Text(220,76,L("Боезапас","Ammo")+$"     {game.Ammo} / {game.Reserve}",21);
        Text(220,30,L("Броня","Armor")+$"        {game.Armor}",21);
        Text(220,-33,L("МОДУЛИ   ","MODULES   ")+System.Numerics.BitOperations.PopCount((uint)game.Modules)+" / 3",17,mute);
        Box(218,-126,422,56,mint);
        Text(240,-107,game.ModulesOpen?L("E   КАТАЛОГ","E   CATALOG"):L("E   КУПИТЬ МОДУЛИ","E   BUY MODULES"),21,baseColor);
        Text(220,-188,L("4   Импульсная граната","4   Pulse grenade"),18,mute);
        Text(-665,-289,game.Notice,18,gold);
        Text(-665,-346,L("1–9   Выбрать     0   Назад     B / Esc   Закрыть","1–9   Select     0   Back     B / Esc   Close"),18,mute);
    }
}
