namespace CadDustLab;

internal static partial class CommandScreen
{
    // One help line below the board. Resource amounts and prices take
    // precedence over the action whose button contains them.
    private static string DeskHelp(CombatSnapshot g)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var p=g.Front.Pointer;var f=g.Field;var h=g.Economy.Home;
        if(g.Fund!=null)return "";
        if(f.Inventory!=null)return "";
        if(f.View.Expanded)return "";
        if(!f.Garage&&RosterAt(p,f.Tree))return L("Удерживайте ЛКМ или Tab для просмотра состава. Колесо листает страницы.",
            "Hold LMB or Tab to view the roster. Scroll to turn pages.");
        if(f.Tree)return ResearchHelp(g);
        if(f.Garage)
        {
            if(g.Workshop!=null||g.FactoryPass.Active)return "";
            int key=Hangar.Action(p,h.East,g.Plan?.Management==true);
            return key switch
            {
                'L'=>L("L    Сверхтяжёлая машина и заказы за личные очки. Enter тратит ОЗ, B — ресурсы штаба.","L    Superheavy and personal orders. Enter spends OP, B uses HQ supplies."),
                >= '6' and <= '9'=>L("Открыть оснащение. Ресурсы списываются только при подтверждении заказа.","Inspect the vehicle. Payment is taken when you confirm your order."),
                'K'=>L("Экипаж, резерв машины, автоматическое производство и способ доставки.","Crew, reservations, automatic production and delivery options."),
                '5'=>L("5    Открыть дерево исследований.","5    Open the technology tree."),
                'T'=>EconomyHelp(g),
                'U' or 'O'=>((char)key)+L("    Проверить машину и заказ на линии завода.","    Inspect the vehicle and its production line."),
                _=>""
            };
        }
        if(f.Direct)return OrderHelp(g);
        if(AutoZone(p))return EconomyHelp(g);
        if(LocateZone(p))return f.Build!=0?L("F    Найти инженера или его стройку.","F    Locate the engineer or work site."):
            g.Dead?L("F    Показать выбранное место высадки на карте.","F    Find the selected spawn on the map."):
            L("F    Показать своё положение на карте.","F    Locate your position on the map.");
        if(f.Build==Combat.OfficePage)return OfficeHelp(g);
        if(f.Build>0)
        {
            var b=g.Blueprint;
            return BuildPanel.Hit(p) switch
            {
                'N'=>L("N    Вернуться на карту.","N    Return to map."),
                'X'=>b.CanCancel?L("X    Отозвать заказ инженера.","X    Withdraw the engineer's order."):L("X    Нет заказа для отмены.","X    No active order to withdraw."),
                'F'=>b.Engineer>0?L("F    Найти инженера или место стройки.","F    Locate the engineer or work site."):L("F    Нет доступного инженера.","F    No engineer available."),
                BuildPanel.Direct=>L("R    Строить самому. Часть проектов доступна только инженерам.","R    Build in person. Some projects require an engineer."),
                BuildPanel.Crew=>L("R    Поручить постройку инженеру отряда.","R    Assign construction to a squad engineer."),
                13=>b.Ready?L("Enter    Подтвердить постройку у выбранной метки.","Enter    Confirm the project at the selected marker."):"Enter    "+b.State,
                >='1' and <='9' and var id=>((char)id)+L("    Выбрать проект. Укажите место на карте для постройки.","    Select a project, then pick a construction site on the map."),
                _=>""
            };
        }
        if(PriorityButton(p))
        {
            int id=f.Focus>=0?f.Focus:f.Priority;
            return id<0?L("Сначала выберите флаг на карте.","Select a flag on the map first."):
                f.Priority==id?L("Снять приоритет атаки. Личные приказы сохранятся.","Clear attack priority. Personal orders will stay in place."):
                g.Sectors[id].Owner==(h.East?-1:1)?L("Точка уже наша. Выберите нейтральную или вражескую.","We already hold this site. Select a neutral or enemy site."):
                L("Отправить свободных бойцов в атаку. Личные приказы сохранятся.","Send unassigned units to attack. Personal orders stay in place.");
        }
        if(SquadZone(p))return L("R    Выбрать бойцов и составить маршрут.","R    Select units and plan their route.");
        if(EngineerZone(p))return L("N    Укрепления, генераторы и сбор металла.","N    Fortifications, generators and salvage.");
        return g.Dead?DropHelp(g):PanelHelp(g);
    }

    private static string EconomyHelp(CombatSnapshot g)=>g.Automatic?
        g.Language.Pick("T    Перейти на ручное управление. Штаб отменит очередь завода.","T    Take manual control. HQ will cancel the factory queue."):
        g.Language.Pick("T    Разрешить штабу тратить ресурсы в пределах бюджета.","T    Allow HQ to spend within the budget.");

    private static string ResearchHelp(CombatSnapshot g)
    {
        var p=g.Front.Pointer;var h=g.Economy.Home;
        string L(string a,string b)=>g.Language.Pick(a,b);
        if(LabButton(p))return L("J    Открыть штаб для строительства и улучшения лаборатории.","J    Visit HQ to build or upgrade your lab.");
        bool buy=ConfirmStudy(p);
        int i=buy?g.Field.Topic:NodeAt(p);
        if(i<0)i=StudyLink(g.Field.Topic,p,h.East);
        if(i<0||i>=Tech.Count)return "";
        string name=Tech.Topic(i,h.East,g.Language);
        string prefix=buy?"Enter    ":L("ЛКМ    Подробнее    /    ","LMB    Inspect    /    ");
        if(Tech.Has(h.Mask,i)||h.East&&i==Tech.Autopilot)return prefix+name+L("    /    Уже действует.","    /    Already active.");
        if(h.Campus.Lab<Tech.LabTier(i))return prefix+name+L("    /    Нужна лаборатория уровня ","    /    Requires lab tier ")+Tech.LabTier(i)+"    (J)";
        if(!Tech.Eligible(h.Mask,i))return prefix+name+L("    /    Требуется   ","    /    Research first    ")+Tech.Topic(Tech.Previous(i),h.East,g.Language);
        int price=Tech.Price(i);
        if(h.Science<price)return prefix+name+L("    /    Не хватает ","    /    Missing ")+(price-h.Science)+L(" ОИ"," RP");
        return buy?prefix+name+L("    /    Изучить за ","    /    Research for ")+price+L(" ОИ"," RP"):
            prefix+name+L("    /    Очки спишутся при подтверждении.","    /    Only confirmation spends points.");
    }

    private static string OfficeHelp(CombatSnapshot g)
    {
        var h=g.Economy.Home;
        string L(string a,string b)=>g.Language.Pick(a,b);
        int action=OfficeHit(g.Front.Pointer);
        if(action is >= '4' and <= '9')
        {
            var kind=Combat.OfficeOption(action-'4',h.East);
            string key=(char)action+"    "+Army.Name(kind,h.East,g.Language)+"    /    ";
            return key+(!Army.Open(kind,h.East,h.Mask)?L("Требуется   ","Research first    ")+Tech.Topic(Army.Requires(kind),h.East,g.Language):
                g.OrdersForHQ.Length>=3?L("Очередь заполнена. X снимает последний заказ.","Queue full. X removes the last order."):
                L("В очередь. Влияние спишется при высадке.","Queue this unit. Influence is spent on deployment."));
        }
        return action switch
        {
            'P'=>L("P    Отправлять пустые машины в бой автоматически. Вашу бронь штаб сохранит.","P    Automatically dispatch vacant vehicles. Your reservation is preserved."),
            '1'=>h.Campus.Lab>=3?L("1    Лаборатория максимального уровня.","1    Maximum laboratory tier."):L("1    Заказать лабораторию или повысить её уровень.","1    Build or upgrade a laboratory."),
            '2'=>h.Campus.Works>=2?L("2    Обе линии завода открыты.","2    Both factory lines are open."):L("2    Заказать линию завода для производства техники.","2    Order a production line for vehicles."),
            '3'=>L("3    Переключить автоматическое восполнение потерь.","3    Toggle automatic replacements."),
            'X'=>g.OrdersForHQ.Length==0?L("X    Очередь пополнений пуста.","X    Reinforcement queue empty."):L("X    Убрать последнее пополнение из очереди.","X    Remove the last reinforcement order."),
            'N'=>L("N    Открыть полевое строительство.","N    Open field construction."),
            'J'=>L("J    Вернуться на карту.","J    Return to the map."),_=>""
        };
    }
}
