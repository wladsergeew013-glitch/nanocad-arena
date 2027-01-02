namespace CadDustLab;

internal static partial class PackScreen
{
    internal const int Slot=0x5000,Pick=0x5010;
    private const int Ink=0xEDF6FF,Quiet=0xA0B9CB,Accent=0x64EED2,Gold=0xFFD072,
        Bg=0x091521,Panel=0x132637,Well=0x0C1E2C,Selected=0x204648,Hover=0x28455B;
    private static readonly int[] Rows={PackView.Suit,0,1,2,3,PackView.Blade,PackView.Utility,PackView.Grenades};
    internal static int RowY(int i)=>161-i*65;
    internal static int OptionY(int i,bool tools)=>tools?125-i*105:154-i*75;
    internal static bool OnPreview(V p)=>p.X is >=-366 and <234&&p.Y is >=-63 and <223;
    internal static int Hit(V p,PackView view)
    {
        bool In(double x,double y,double w,double h)=>p.X>=x&&p.X<x+w&&p.Y>=y&&p.Y<y+h;
        if(In(-584,238,172,49))return 'P';
        if(In(-772,-395,235,74))return 'R';
        if(In(279,-395,493,74))return 13;
        for(int i=0;i<Rows.Length;i++)if(In(-762,RowY(i),361,61))return Slot+Rows[i];
        if(view.Pages>1)
        {
            if(view.Page>0&&In(607,241,47,45))return KeyActions.PreviousWeapon;
            if(view.Page+1<view.Pages&&In(711,241,47,45))return KeyActions.NextWeapon;
        }
        bool tools=view.Row is PackView.Utility or PackView.Grenades;
        if(view.Row==PackView.Grenades&&!view.Loadout.Prism)
        {
            if(In(285,-229,65,58))return Shop.Less;
            if(In(474,-229,65,58))return Shop.More;
        }
        for(int i=0;i<PackView.PageSize&&i+view.Page*PackView.PageSize<view.Options.Length;i++)
            if(In(273,OptionY(i,tools),488,tools?98:69))return Pick+i;
        if(view.Row<4&&view.Loadout.Items[view.Row].Id!="")
        {
            if(In(-352,-280,330,56))return 'F';
            if(view.Row is 1 or 2&&In(-10,-280,230,56))return 8;
        }
        return 0;
    }
    private static string SlotTitle(int row,UiLanguage lang)=>row switch
    {
        0=>lang.Pick("Основное","Primary"),1=>lang.Pick("Второе","Secondary"),
        2=>lang.Pick("Запасное","Reserve"),3=>lang.Pick("Пистолет","Sidearm"),
        PackView.Suit=>lang.Pick("Броня","Armor"),PackView.Blade=>lang.Pick("Ближний бой","Melee"),
        PackView.Grenades=>lang.Pick("Гранаты","Grenades"),
        _=>lang.Pick("Снаряжение","Equipment")
    };
    private static string SlotItem(PackView view,int row,UiLanguage lang,int capacity)
    {
        var set=view.Loadout;
        return row switch
        {
            PackView.Suit=>set.Jet?lang.Pick("Перехватчик","Interceptor"):PackView.ArmorName(set.Suit,lang),
            PackView.Grenades=>set.Prism?lang.Pick("Недоступно","Unavailable"):Payloads.Name(view.Grenade,set.East,lang)+" × "+view.Units,
            PackView.Utility=>PackView.ToolName(view.Tool,set.East,lang),
            PackView.Blade=>set.Jet?JumpPack.Name(set.Pods,lang):set.Prism?Combat.EdgeName(set.Blade,lang):set.East?lang.Pick("Парные клинки","Twin blades"):lang.Pick("Боевой нож","Combat knife"),
            _ when set.Prism=>lang.Pick("Недоступно","Unavailable"),
            1 or 2 when row>=capacity=>lang.Pick("Нужно исследование","Research needed"),
            _=>set.Items[row].Id==""?lang.Pick("Свободно","Empty"):Armory.Name(set.Items[row].Gun,set.East)
        };
    }

    internal static Frame Draw(CombatSnapshot g,PackView v)
    {
        var set=v.Loadout;var lang=g.Language;var p=g.Front.Pointer;
        int hit=Hit(p,v);int row=v.Row;bool ordnance=row==PackView.Grenades,tools=row==PackView.Utility||ordnance;
        var list=new List<ScreenPolygon>(2400);var text=new List<ScreenLabel>(90);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string value,double size=17,int color=Ink,double max=900)
        {
            if(value.Length!=0)text.Add(new(new V(x,y,90),value,Math.Min(size,max*1.52/value.Length),color));
        }
        string L(string a,string b)=>lang.Pick(a,b);
        string Name(int index)=>SlotItem(v,index,lang,g.Pilot.Capacity);
        R(-800,-450,1600,900,Bg);
        R(-772,-306,381,606,Panel);R(-378,-306,624,606,Panel);R(262,-306,510,606,Panel);
        T(-746,252,L("МОЙ НАБОР","MY LOADOUT"),20);
        if(g.Career.Enabled&&!g.Dead)
        {
            R(-584,238,172,49,hit=='P'?Hover:Selected);
            T(-555,254,L("P  ПЕРКИ","P  PERKS"),17,Accent);
        }
        for(int i=0;i<Rows.Length;i++)
        {
            int k=Rows[i],y=RowY(i);
            bool on=k==row,hot=hit==Slot+k,locked=k==PackView.Grenades&&set.Prism||k<4&&(set.Prism||k is 1 or 2&&k>=g.Pilot.Capacity);
            int face=on?Selected:hot?Hover:Well,tone=on?Accent:locked?Quiet:Ink;
            R(-762,y,361,61,face);
            if(on||hot)R(-762,y,4,61,Accent);
            if(k==PackView.Suit)CommandScreen.Glyph(list,DeskGlyph.Defend,-704,y+31,Banner.Color(set.East),19);
            else if(k==PackView.Utility)ToolHud.Icon(list,v.Tool==3?4:v.Tool,-704,y+31,20,Accent,face,set.East);
            else if(locked)CommandScreen.Glyph(list,DeskGlyph.Locked,-704,y+31,Quiet,14);
            else if(k==PackView.Grenades)ToolHud.Icon(list,3,-704,y+31,19,Payloads.Color(v.Grenade,set.East),face,set.East);
            else if(k==PackView.Blade&&set.Jet)CommandScreen.Glyph(list,DeskGlyph.Pilot,-704,y+31,Accent,20);
            else if(k==PackView.Blade)KitArt.Model(list,Combat.Kits["knife"],-704,y+31,.47,set.KnifeFinish,set.East);
            else if(set.Items[k].Id!="")
            {
                var fit=set.Items[k];KitArt.Model(list,fit.Gun,-704,y+31,.47,fit.Finish,set.East,fit.Parts);
            }
            else R(-716,y+34,24,2,Quiet);
            T(-645,y+37,k==PackView.Blade&&set.Jet?L("Реактивный ранец","Jet pack"):SlotTitle(k,lang),15,on?Accent:Quiet);
            T(-645,y+10,Name(k),18,tone,201);
            if(k!=PackView.Suit)
            {
                string key=k==PackView.Grenades?"G":k==PackView.Utility?"5":InfantryPreset.Key(k).ToString();
                T(-429,y+36,key,16,Quiet);
                if(k==set.Start)CommandScreen.Glyph(list,DeskGlyph.Ready,-424,y+20,Accent,9);
            }
        }

        string title=ordnance?L("ТИП ГРАНАТЫ","GRENADE TYPE"):tools?L("ПОЛЕВОЙ КОМПЛЕКТ","FIELD KIT"):row==PackView.Suit?L("БРОНЯ","ARMOR"):
            row==PackView.Blade&&set.Jet?L("МОДУЛИ РАНЦА","PACK MODULES"):row==PackView.Blade?L("БЛИЖНИЙ БОЙ","MELEE"):L("ОРУЖИЕ","WEAPONS");
        T(289,252,title,20);
        if(v.Pages>1)
        {
            R(607,241,47,45,hit==KeyActions.PreviousWeapon?Hover:Well);
            R(711,241,47,45,hit==KeyActions.NextWeapon?Hover:Well);
            T(622,253,"‹",24,v.Page>0?Accent:Quiet);T(727,253,"›",24,v.Page+1<v.Pages?Accent:Quiet);
            T(665,254,(v.Page+1)+"/"+v.Pages,17);
        }
        int count=Math.Min(PackView.PageSize,v.Options.Length-v.Page*PackView.PageSize);
        for(int i=0;i<count;i++)
        {
            var o=v.Options[v.Page*PackView.PageSize+i];
            int y=OptionY(i,tools),ht=tools?98:69;
            int face=o.On?Selected:hit==Pick+i?Hover:Well;
            bool locked=o.Block.Length>0;
            R(273,y,488,ht,face);
            if(o.On)R(273,y,4,ht,Accent);
            int x=tools?367:297;
            if(tools)
            {
                FieldThumbnail(list,ordnance?4+i:i,set.East);
                if(!ordnance)T(690,y+40,(6+i).ToString(),17,Quiet);
            }
            T(x,y+(tools?55:39),o.Name,tools?21:19,o.On?Accent:locked?Quiet:Ink,305);
            T(x,y+(tools?23:12),locked?o.Block:o.Detail,16,locked?Gold:Quiet,tools?310:402);
            if(o.Fee>0)Resources.Price(g,list,text,627,y+39,o.Fee,size:15);
            if(o.On||locked)CommandScreen.Glyph(list,o.On?DeskGlyph.Ready:DeskGlyph.Locked,732,y+ht*.5,o.On?Accent:Quiet,10);
        }

        T(-351,249,Name(row),24,Ink,tools?327:536);
        if(tools)
        {
            bool over=v.Rotating||OnPreview(p);
            int tint=over?Accent:Quiet;
            CommandScreen.Glyph(list,DeskGlyph.Orbit,19,259,tint);
            T(43,252,over&&(v.Orbit!=0||v.Tilt!=0)?L("ПКМ   Сброс вида","RMB   Reset view"):
                L("ЛКМ   Вращать","LMB   Rotate"),16,tint,183);
        }
        R(-366,-63,600,286,Well);
        for(int j=1;j<=14;j++)R(-366+j*40,-63,1,286,0x112A3A);
        for(int j=1;j<=6;j++)R(-366,-60+j*40,600,1,0x112A3A);
        Model(list,v);
        if(ordnance)
        {
            var type=v.Grenade;
            T(-350,-107,Payloads.Detail(type,lang),19,Ink,558);
            T(-350,-151,Payloads.Tag(type,lang),18,Payloads.Color(type,set.East));
            T(-14,-151,L("Радиус  ","Radius  ")+(Payloads.Radius(type)/36).ToString("0.#")+L(" м"," m"),17,Quiet);
            R(-350,-183,568,2,Hover);
            T(-350,-222,L("G   Достать    ЛКМ   Удержать и отпустить","G   Equip    LMB   Hold, then release"),18,Accent,558);
            T(-350,-267,type==Payload.Fragment?L("После снятия чеки взорвётся даже в руке.","Once armed, it can explode in your hand."):
                type==Payload.Impact?L("Без отскока. Сработает и при ударе о стену.","No bounce. Even a wall triggers it."):
                L("В руке таймер не идёт. Учитывайте отскоки.","Timer starts on release. Watch the bounces."),17,Quiet,558);
            T(288,-127,L("ВЗЯТЬ С СОБОЙ","CARRY"),17,Quiet);
            if(set.Prism)T(288,-203,L("Недоступно для «Призмы»","Unavailable to Prism"),18,Gold);
            else
            {
                R(285,-229,65,58,hit==Shop.Less?Hover:Well);
                R(474,-229,65,58,hit==Shop.More?Hover:Well);
                T(307,-212,"−",29,v.Units>v.Issued?Accent:Quiet);
                T(496,-212,"+",29,v.Units<Payloads.Limit?Accent:Quiet);
                T(374,-211,v.Units+" / "+Payloads.Limit,25,Ink);
                T(574,-187,L("Ещё одна","One more"),16,Quiet);
                Resources.Price(g,list,text,577,-220,Payloads.FieldPrice,size:17);
                T(288,-273,L("X у ящика    +1 за заряд","X at ammo crate    +1 per charge"),17,Quiet,450);
            }
        }
        else if(tools)
        {
            string effect=v.Tool switch
            {
                0=>L("E   Патроны    X   +1 граната за один заряд","E   Ammunition    X   +1 grenade per charge"),
                1=>L("E    Восстановить 50 здоровья, максимум 100.","E    Restore 50 health, up to 100."),
                2=>set.East?L("Ставит мини-завод для высадки союзников.","Builds a forward spawn plant for allies."):
                    L("Открывает строительство рядом с бойцом.","Opens construction near your position."),
                _=>L("Мина реагирует на врага. Своих пропускает.","Enemy proximity trigger. Allies pass safely.")
            };
            string detail=v.Tool switch
            {
                0 or 1=>L("4 заряда. Установка","4 charges. Placement cost"),
                2=>set.East?L("Стойте рядом 8 с. Цена за завод","Stay for 8 s. Plant cost"):
                    L("Цена зависит от выбранной постройки.","Cost depends on the selected structure."),
                _=>L("8 металла. Взведение через 1,5 с.","8 metal. Arms after 1.5 s.")
            };
            T(-350,-110,effect,19,Ink,568);
            T(-350,-151,detail,17,Quiet,v.Tool<2||v.Tool==2&&set.East?407:563);
            if(v.Tool<2)Resources.Price(g,list,text,70,-151,Combat.CachePrice,Combat.CacheEnergy,size:17);
            else if(v.Tool==2&&set.East)Resources.Price(g,list,text,70,-151,Combat.FactoryCost,20,size:17);
            R(-350,-196,568,2,Hover);
            T(-349,-240,"5",21,Accent);
            T(-305,-239,v.Tool switch
            {
                0 or 1=>L("Поставить перед собой","Deploy in front of you"),
                2=>set.East?L("Развернуть мини-завод","Deploy a forward plant"):L("Выбрать постройку","Select a structure"),
                _=>L("Разместить мину","Position a mine")
            },18);
            T(-349,-272,v.Tool switch
            {
                1 when g.Career.Enabled=>L("Зажмите E рядом с раненым, чтобы перевязать.","Hold E near a wounded ally to treat them."),
                2 when g.Career.Enabled=>L("Удерживайте E у своей техники для ремонта.","Hold E by a friendly vehicle to repair it."),
                0 or 1=>L("Удерживайте 5, чтобы выбрать место установки.","Hold 5 to preview placement on the ground."),
                2=>L("Удерживайте 5 для выбора чертежа. Строить — E.","Hold 5 for blueprints. Hold E to build."),
                _=>L("ЛКМ   Установить     ПКМ   Отменить","LMB   Place     RMB   Cancel")
            },16,Quiet,560);
        }
        else if(row==PackView.Suit)
        {
            T(-350,-116,L("Заряд щита    ","Shield charge    ")+Combat.SuitArmor(set.Suit),21);
            string mode=set.Suit switch
            {
                0=>L("Максимальная скорость без щита","Maximum speed, no shield"),
                1=>set.East?L("Подвижность и защита","Mobility and protection"):L("Тяжёлое оружие в обеих руках. Скорость 66%.","Two-handed heavy guns. Speed 66%."),
                2=>!set.East?L("Кулак или второе тяжёлое оружие. Скорость 82%.","Fist or second heavy gun. Speed 82%."):L("Удерживайте пробел для полёта. 4   Модули ранца","Hold Space to fly. 4   Pack modules"),
                _=>L("Маскировка и клинки. Без огнестрельного оружия.","Cloak and blades. No ranged weapons.")
            };
            T(-350,-166,mode,18,Quiet,564);
            T(-350,-249,L("Полный заряд при высадке","Full recharge on deployment"),17,Accent);
        }
        else if(row==PackView.Blade&&set.Jet)
        {
            T(-350,-104,JumpPack.Ability(set.Pods,lang),18,Ink,558);
            T(-350,-145,L("Тяга    ","Boost    ")+JumpPack.Capacity(set.Pods).ToString("0.##")+L(" с    /    Заряд на земле за 4,2 с"," s    /    Recharges in 4.2 s on landing"),18,Accent,558);
            T(-350,-201,L("Пробел   Полёт при удержании","Space   Hold for thrust"),18,Ink);
            T(-350,-237,L("Посадка с высоты замедляет врагов рядом.","A high landing slows nearby enemies."),17,Quiet,558);
            T(-350,-272,L("Две стрелковые руки. Клинков нет.","Two ranged arms. No blades."),16,Quiet,558);
        }
        else if(row==PackView.Blade)
        {
            T(-350,-122,L("Атака в ближнем бою","Melee attack"),19);
            T(-350,-176,set.Prism?L("Единственное оружие платформы «Призма».","The only weapon of the Prism chassis."):
                L("Всегда доступно на клавише 4.","Always available on key 4."),17,Quiet);
        }
        else if(set.Items[row].Id!="")
        {
            var gun=set.Items[row].Gun;
            T(-350,-108,L("Урон","Damage"),16,Quiet);T(-158,-108,L("Магазин","Magazine"),16,Quiet);T(34,-108,L("Перезарядка","Reload"),16,Quiet);
            T(-350,-150,gun.Damage.ToString("0.#")+(gun.Pellets>1?" × "+gun.Pellets:""),23);
            var parts=set.Items[row].Parts;
            double seconds=gun.Reload*Mounts.Reload(parts)*Tech.ReloadScale(g.Economy.Home.Mask)/g.Career.Rate(CareerRole.Assault);
            T(-158,-150,Mounts.Capacity(gun,parts).ToString(),23);T(34,-150,seconds.ToString("0.##")+L(" с"," s"),23);
            T(-350,-195,L("Клавиша   ","Key   ")+InfantryPreset.Key(row),16,Quiet);
            R(-352,-280,330,56,hit=='F'?Hover:Well);
            T(-333,-260,set.Start==row?L("В руках при высадке","Equipped at deployment"):L("F   В руки при высадке","F   Equip at deployment"),18,Accent);
            if(row is 1 or 2)
            {
                R(-10,-280,230,56,hit==8?Hover:Well);
                T(9,-260,L("Освободить слот","Clear slot"),17);
            }
        }
        else T(-350,-131,v.Options.FirstOrDefault().Block is {Length:>0} reason?reason:L("Выберите оружие справа","Choose a weapon on the right"),18,Quiet,564);

        bool ready=!v.Changed||v.Quote.Ready;
        R(-772,-395,235,74,hit=='R'?Hover:Panel);
        T(-751,-367,v.Pending?L("R   Снять заказ","R   Clear order"):L("R   Сбросить","R   Reset"),19);
        string info=v.Notice.Length!=0?v.Notice:!ready?v.Quote.Reason:
            v.Cancelling?L("Вернуть прежний набор к высадке","Restore original gear for deployment"):
            v.Pending&&!v.Changed?L("Набор заказан к высадке","Loadout queued for deployment"):
            v.Changed?L("Изменения не применены","Unapplied changes"):L("Текущий набор","Current loadout");
        if(g.Notice.Length>0&&v.Notice.Length==0)info=g.Notice;
        T(-502,-348,info,18,!ready||v.Notice.Length>0?Gold:Ink,719);
        string sub=v.Pending&&!v.Changed?(v.Quote.Ready?
            L("Оплата при высадке. Если вас поднимут, списания не будет.","Pay on deployment. No charge if revived."):
            L("Сейчас заказ недоступен. При высадке проверим ещё раз.","Unavailable now. We'll check again at deployment.")):
            v.Returns.Length>0?L("На склад   ","Return to HQ   ")+string.Join(", ",v.Returns):
            v.Quote.Fee>0?(g.Dead?L("Оплата при высадке. Если вас поднимут, списания не будет.","Pay on deployment. No charge if revived."):
                L("Оплата при подтверждении.","Charged on confirmation.")):
            ordnance?L("Смена типа бесплатна. Доплата за количество.","Changing type is free. Extra grenades cost influence."):L("Выбор полевого комплекта бесплатный.","Selecting a field kit is free.");
        T(-502,-380,sub,16,Quiet,728);
        int faceColor=!ready?Hover:hit==13?0x96FFE5:v.Confirming?Gold:Accent;
        R(279,-395,493,74,faceColor);
        string button=!ready?L("Недоступно","Unavailable"):v.Confirming?L("Подтвердить","Confirm"):
            v.Cancelling?L("Отменить заказ","Cancel order"):
            !v.Changed?L("Вернуться к карте","Back to map"):g.Dead?L("К высадке","Apply for deployment"):L("Применить","Apply");
        T(307,-368,button,22,ready?Bg:Quiet,319);
        if(v.Changed&&v.Quote.Fee>0)
        {
            R(632,-376,111,39,Bg);
            Resources.Price(g,list,text,650,-365,v.Quote.Fee,size:17);
        }
        else T(681,-366,"ENTER",17,ready?Bg:Quiet);
        T(-756,-437,L("ЛКМ   Выбрать     6–9   Комплект     G   Гранаты     Enter   Применить     Esc   Назад без изменений",
            "LMB   Choose     6–9   Field kit     G   Grenades     Enter   Apply     Esc   Back without changes"),17,Quiet);
        CommandScreen.Header(g,list,text);
        list.Add(new(new[]{p,p+new V(7,-24,0),p+new V(12,-13,0),p+new V(23,-11,0)},Ink));
        return new(list,g.PlayerEye,0,0){Labels=text,Strokes=new(),CaptionPage=(Desk.Inventory,g.Language)};
    }
}
