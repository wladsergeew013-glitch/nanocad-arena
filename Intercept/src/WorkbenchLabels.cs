namespace CadDustLab;
internal static partial class Workbench
{
    private static string SlotName(Socket slot,UiLanguage lang)=>slot switch
    {
        Socket.Optic=>lang.Pick("Оптика","Optics"),
        Socket.Feed=>lang.Pick("Магазин","Magazine"),
        Socket.Muzzle=>lang.Pick("Ствол","Muzzle"),
        Socket.Lower=>lang.Pick("Цевьё","Underbarrel"),
        Socket.Perks=>lang.Pick("Бонусы","Perks"),
        _=>lang.Pick("Окраска","Finish")
    };
    private static string Name(WeaponSpec gun,Socket slot,Module m,int i,bool east,UiLanguage lang)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        if(slot==Socket.Finish)return i switch{0=>L("Заводская","Factory"),1=>L("Магма","Magma"),2=>L("Лагуна","Lagoon"),_=>L("Ирис","Iris")};
        if(slot==Socket.Optic&&gun.Id=="aug")return east?L("Линза ×3","Lens ×3"):L("Призма ×3","Prism ×3");
        if(slot==Socket.Optic&&gun.Shape=="sniper")return L("Штатная оптика","Factory scope");
        if(Mounts.Count(gun,slot)==1)return L("Нет крепления","No mount");
        return m switch
        {
            Module.Focus=>L("Коллиматор ×1","Reflex ×1"),
            Module.Scope2=>L("Компакт ×2","Compact ×2"),
            Module.Scope3=>L("Призма ×3","Prism ×3"),
            Module.Scope4=>L("Дозор ×4","Sentry ×4"),
            Module.Brake=>east?L("Стабилизатор","Stabilizer"):L("Компенсатор","Brake"),
            Module.Precision=>east?L("Концентратор","Concentrator"):L("Насадка","Tight bore"),
            Module.Extended=>east?L("Усиленная ячейка","High-capacity cell"):L("Увеличенный","Extended"),
            Module.Drum=>east?L("Плазменный ротор","Plasma rotor"):L("Барабан","Drum"),
            Module.Tempo=>east?L("Быстрая ячейка","Rapid cell"):L("Быстрый съём","Fast mag"),
            Module.VerticalGrip=>east?L("Сервопривод","Servo damper"):L("Вертикальная рукоять","Vertical grip"),
            Module.SupportGrip=>east?L("Опора","Brace"):L("Упор","Angled grip"),
            Module.Arc=>east?L("Ионная дуга","Ion launcher"):L("Гранатомёт","Launcher"),
            Module.Bounty=>L("Контракт","Bounty"),
            Module.Medic=>L("Регенерация","Recovery"),
            Module.Recycle=>L("Сборщик","Salvage"),
            _=>slot switch
            {
                Socket.Optic=>east?L("Сенсор","Sensor"):L("Механический","Iron sights"),
                Socket.Feed=>east?L("Базовая ячейка","Stock cell"):L("Штатный","Standard"),
                Socket.Muzzle=>L("Без насадки","Bare muzzle"),
                _=>L("Без модуля","No module")
            }
        };
    }

    private static string Description(CombatSnapshot g,Module m)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var w=g.Weapon;var slot=g.Tuning.Slot;
        if(slot==Socket.Finish)return L("Меняет только цвет корпуса","Only affects the body colour");
        if(slot==Socket.Optic&&w.Id=="aug")return L("Заводской прицел, замена исключена","Factory optic permanently integrated");
        if(slot==Socket.Optic&&w.Shape=="sniper")return L("Два увеличения по нажатию ПКМ","RMB cycles between two zoom levels");
        if(Mounts.Count(w,slot)==1)return L("Для этой модели нет сменных деталей","No removable part in this slot");
        return m switch
        {
            Module.Focus=>L("Точка без увеличения, широкий обзор","Red dot with a wide field of view"),
            Module.Scope2=>L("Широкая сетка для коротких очередей","Open reticle for short bursts"),
            Module.Scope3=>L("Центральная марка и шкала поправок","Centre dot and holdover marks"),
            Module.Scope4=>L("Для дальней стрельбы, узкий обзор","Long range, narrow field of view"),
            Module.Brake=>L("На 25% меньше отдача каждого выстрела","25% less kick with each shot"),
            Module.Precision=>L("На 18% меньше разброс","18% tighter spread"),
            Module.Tempo=>L("Время перезарядки −26%","Reload time −26%"),
            Module.Extended=>L("Перезарядка на 15% дольше штатной","15% longer reload than standard"),
            Module.Drum=>L("Перезарядка на 32% дольше штатной","32% longer reload than standard"),
            Module.VerticalGrip=>L("Снижает отдачу каждого выстрела на 20%","20% less kick per shot"),
            Module.SupportGrip=>L("На 12% меньше разброс","12% tighter spread"),
            Module.Arc=>L("СКМ меняет режим. Перезарядка 8 с","MMB switches fire modes. 8 s cooldown"),
            Module.Bounty=>g.Bomb.Enabled?L("900 кредитов за устранение","900 CR per elimination"):L("+15 XP за устранение","+15 XP per elimination"),
            Module.Medic=>L("+15 здоровья за устранение","+15 HP per elimination"),
            Module.Recycle=>L("Магазин в запас за устранение","One spare magazine per elimination"),
            _=>L("Стандартная комплектация","Standard configuration")
        };
    }

    private static void PartIcon(Surface s,Socket slot,Module m,int i,int tone,int y,CombatSnapshot g)
    {
        const int x=309;
        if(slot==Socket.Finish)
        {
            s.Box(x-18,y-12,36,24,KitArt.Color(g.Weapon,i));return;
        }
        if(slot==Socket.Optic)
        {
            if(m==Module.None&&g.Weapon.Id!="aug"&&g.Weapon.Shape!="sniper")
            {
                s.Box(x-13,y-8,26,3,tone);s.Box(x-14,y-7,3,14,tone);s.Box(x+11,y-7,3,14,tone);s.Box(x-2,y-6,4,10,tone);return;
            }
            s.Ring(new(x,y,0),16,tone,Bg);
            s.Disk(new(x,y,0),2.6,Hot);
            if(m!=Module.Focus)
            {
                for(int sign=-1;sign<=1;sign+=2)
                    s.Box(x+(sign>0?6:-18),y-1,12,2,tone);
                s.Box(x-1,y-18,2,11,tone);
            }
            return;
        }
        if(slot==Socket.Feed)
        {
            if(m==Module.Drum)
            {
                s.Box(x-7,y+6,14,12,tone);
                s.Ring(new(x,y-2,0),14,tone,Bg);
                s.Disk(new(x,y-2,0),5,tone);
                return;
            }
            int h=m==Module.Extended?31:22;
            s.Box(x-9,y+13-h,18,h,tone);
            s.Box(x-11,y+10-h,22,4,tone);
            s.Box(x-5,y+16-h,3,h-6,Bg);
            s.Box(x+2,y+16-h,3,h-6,Bg);
            if(m==Module.Tempo)s.Box(x-13,y-17,26,4,tone);
            return;
        }
        if(m==Module.None){s.Box(x-13,y-1,26,2,tone);return;}
        if(slot==Socket.Muzzle)
        {
            s.Box(x-17,y-5,34,10,tone);s.Box(x-17,y-10,5,20,tone);
            if(m==Module.Brake)for(int j=0;j<3;j++)s.Box(x-6+j*7,y-1,4,7,Bg);
            else s.Box(x+11,y-7,3,14,tone);
        }
        else if(m==Module.VerticalGrip)
        {
            s.Box(x-15,y+9,30,5,tone);
            s.Box(x-6,y-12,12,22,tone);
            for(int j=0;j<3;j++)s.Box(x-6,y+3-5*j,9,2,Bg);
            s.Box(x-9,y-15,18,4,tone);
        }
        else if(m==Module.Arc)
        {
            s.Box(x-14,y+7,23,4,tone);
            s.Box(x-17,y-8,31,13,tone);
            for(int j=0;j<3;j++)s.Box(x-14+5*j,y-6,2,9,Bg);
            s.Box(x+13,y-10,5,17,tone);
        }
        else if(m==Module.SupportGrip)
        {
            s.Box(x-16,y+7,32,5,tone);
            s.Stroke(new(x-10,y+8,0),new(x-14,y-12,0),tone,7);
            s.Stroke(new(x-14,y-10,0),new(x+12,y+8,0),tone,4);
        }
        else KitArt.Symbol(s.Faces,m switch{Module.Tempo=>1,Module.Bounty=>2,Module.Medic=>3,Module.Recycle=>4,_=>5},x,y,tone);
    }
}
