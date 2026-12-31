namespace CadDustLab;

internal static partial class CommandScreen
{
    internal static bool AutoZone(V p)=>p.X>=-746&&p.X< -592&&p.Y>=-290&&p.Y< -251;
    internal static bool LocateZone(V p)=>p.X>=-588&&p.X< -261&&p.Y>=-290&&p.Y< -251;
    internal static bool SquadZone(V p)=>p.X>=-746&&p.X< -357&&p.Y>=-334&&p.Y< -295;
    internal static bool EngineerZone(V p)=>p.X>=-352&&p.X< -4&&p.Y>=-334&&p.Y< -295;

    private static int InfoRow(bool tree)=>tree?-398:-380;
    internal static bool RosterAt(V p,bool tree)=>p.X>=494&&p.X<772&&p.Y>=InfoRow(tree)-11&&p.Y<InfoRow(tree)+28;
    private static void StrengthBar(CombatSnapshot g,List<ScreenPolygon> list,List<ScreenLabel> labels)
    {
        bool east=g.Economy.Home.East;var size=g.Strength(east);
        int y=InfoRow(g.Field.Tree);
        bool hot=RosterAt(g.Front.Pointer,g.Field.Tree);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void Stat(int x,string name,int n,int tint,DeskGlyph? glyph)
        {
            if(glyph.HasValue)Glyph(list,glyph.Value,x,y+8,tint,10);
            else MapIcons.Care(list,new V(x,y+8,0),10,east,tint);
            labels.Add(new(new V(x+26,y,90),name,16,soft));
            labels.Add(new(new V(x+118,y,90),n.ToString(),18,tint));
        }
        PortHud.Box(list,-772,y-11,1544,39,card);PortHud.Box(list,-772,y-11,5,39,Banner.Color(east));
        Glyph(list,DeskGlyph.Timer,-735,y+8,soft,10);
        labels.Add(new(new V(-708,y,90),g.MatchClock(),18,ink));
        Glyph(list,DeskGlyph.Team,-572,y+8,cold,10);
        labels.Add(new(new V(-545,y,90),L("Отряд  ","Team  ")+size.Count+" / "+size.Limit,18,cold));
        Stat(-318,L("Пешком","On foot"),size.Foot,ink,DeskGlyph.Infantry);
        Stat(-118,L("Пилоты","Pilots"),size.Pilots,blue,DeskGlyph.Pilot);
        Stat(82,east?L("Ремонт","Repair"):L("Ранены","Wounded"),size.Wounded,gold,null);
        Stat(282,L("Высадка","Deploy"),size.Returning,soft,DeskGlyph.Pod);
        PortHud.Box(list,494,y-11,278,39,hot?0x30506A:raised);
        Glyph(list,DeskGlyph.Roster,518,y+9,cold,10);
        labels.Add(new(new V(542,y,90),L("Состав","Roster"),17,cold));
        labels.Add(new(new V(718,y,90),"TAB",16,soft));
    }

    private static void ActionRow(CombatSnapshot g,List<ScreenPolygon> list,List<ScreenLabel> labels)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var f=g.Field;var p=g.Front.Pointer;
        void Button(int x,int y,int w,bool hover,DeskGlyph icon,string title,string key,int color,bool active=false)
        {
            PortHud.Box(list,x,y,w,39,hover?0x30506A:active?0x224448:raised);
            Glyph(list,icon,x+22,y+20,color,10);
            labels.Add(new(new V(x+45,y+13,90),title,16,color));
            labels.Add(new(new V(x+w-24,y+13,90),key,16,soft));
        }
        Button(-746,-290,154,AutoZone(p),g.Automatic?DeskGlyph.Auto:DeskGlyph.Hand,
            g.Automatic?L("Авто","Auto"):L("Вручную","Manual"),"T",g.Automatic?cold:gold,g.Automatic);
        string locate=f.Build!=0?L("Найти инженера","Find engineer"):g.Dead?L("К месту высадки","Locate spawn"):
            g.Drive.Active?L("Найти свою машину","Locate my vehicle"):L("Найти себя","Locate me");
        Button(-588,-290,327,LocateZone(p),DeskGlyph.Focus,locate,"F",cold);
        if(f.Build==Combat.OfficePage)
        {
            Button(-244,-290,240,OfficeHit(p)=='J',DeskGlyph.Back,L("К карте","Back to map"),"J",cold);
            Button(-746,-334,742,OfficeHit(p)=='N',DeskGlyph.Gear,L("Укрепления и сбор металла","Fieldworks and salvage"),"N",ink);
        }
        else if(f.Build!=0)
        {
            Button(-244,-290,240,BuildPanel.Hit(p)=='N',DeskGlyph.Back,L("К карте","Back to map"),"N",cold);
            string hint=g.Blueprint.CanCancel?L("F   К стройке    X   Отозвать    R   Сменить исполнителя","F   Locate    X   Cancel    R   Switch builder"):
                L("ЛКМ   Подтвердить    R   Исполнитель    M   Назад","LMB   Confirm     R   Builder     M   Back");
            labels.Add(new(new V(-742,-324,90),hint,17,ink));
        }
        else
        {
            PriorityAction(g,list,labels);
            Button(-746,-334,389,SquadZone(p),DeskGlyph.Team,L("Управление отрядом","Squad orders"),"R",ink);
            Button(-352,-334,348,EngineerZone(p),DeskGlyph.Gear,L("Инженер","Engineer"),"N",ink);
        }
    }

    private static string PanelHelp(CombatSnapshot g)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var h=g.Economy.Home;var f=g.Field;
        int key=PanelHit(g.Front.Pointer,h.East);
        if(key>Equipment)
        {
            int type=key-Equipment;
            string name=Combat.ChassisName(type,h.East,g.Language);
            if(h.Unit==type||g.OtherVehicles.Any(v=>v.East==h.East&&v.Unit==type))
                return name+L("    /    Посмотреть оснащение и экипажи на поле.","    /    Inspect the deployed vehicle and crew.");
            var issue=Hangar.Requirement(g,type);
            return name+"    /    "+(issue.Length>0?issue:L("Открыть ангар и выбрать модули.","Open hangar and select equipment."));
        }
        if(key>=Region)
        {
            var site=g.Sectors[key-Region];
            return L("Приблизить точку ","Zoom to point ")+site.Name+L(". За удержание   +",". Income   +")+
                site.IncomeValue(site.Owner==(h.East?-1:1)||g.Seen(site.Center))+L(" влияния за 5 с."," influence per 5 s.");
        }
        if(key=='0'&&f.Targeting.Action=='0')return L("0  /  Esc    Отменить выбор места. Ресурсы сохранятся.","0  /  Esc    Cancel placement without spending resources.");
        return key switch
        {
            '0'=>"0    "+(f.Targeting.Issue is {Length:>0} block?block:
                h.East?L("Выбрать площадку для мини-завода. Нужен инженер.","Choose an assembly plant site. Engineer required."):
                L("Указать место для капсулы с пополнением.","Select an allied reinforcement drop site.")),
            '3'=>h.TowerLevel>=3&&h.Tower>0?L("3    Башня максимального уровня.","3    Maximum tower tier."):
                h.Rebuild>0?L("3    Дождитесь восстановления башни.","3    Wait for the tower to recover."):
                L("3    Назначить инженера на строительство или улучшение башни.","3    Assign an engineer to build or upgrade the tower."),
            '4'=>L("4    Занять ближайший свободный энергоузел в зоне видимости.","4    Claim the nearest visible unoccupied power node."),
            '5'=>L("5    Открыть дерево. Для изучения нужна лаборатория в штабе.","5    Browse research. Build a lab at HQ to study technologies."),
            '6'=>h.Gear>=3?L("6    Снаряжение максимального уровня.","6    Maximum gear level."):
                h.Gear>0&&h.Gear>=Tech.Level(h.Mask,1)?L("6    Изучите следующий уровень снабжения.","6    Research the next supply tier first."):
                L("6    Улучшить снаряжение отряда на один уровень.","6    Upgrade squad gear by one tier."),
            'J'=>L("J    Постройки базы, состав подкреплений и очередь штаба.","J    Base facilities, reinforcements and HQ queue."),
            'V'=>L("V    Проверить заказы техники и подобрать модули.","V    Review vehicle orders and configure equipment."),
            'X'=>L("X    Переключить доставку новой машины между заводом и сбросом.","X    Switch vehicle delivery between the factory and an airdrop."),
            _=>""
        };
    }

    private static string DropHelp(CombatSnapshot g)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var h=g.Economy.Home;var v=g.Front;var p=v.Pointer;
        int place=SpawnHit(p,h.East);
        if(place>=0)
        {
            if(h.East&&place is >=1 and <=4)return L("Выбрать цель для атаки. Коллектив высаживается у штаба и мини-завода.","Focus this site. The Collective deploys at HQ or at an assembly plant.");
            string key=ExitLabel(g,place)+L("    /    Клавиша ","    /    Key ")+place+"    /    ";
            if((v.Available&(1<<place))!=0)return key+L("Выбрать место. Подтвердите высадку отдельно.","Select a location. Confirm deployment separately.");
            if(place==v.Selected&&v.Issue.Length>0)return key+v.Issue;
            if(place==5)return key+(h.East?L("Нужен безопасный мини-завод со свободным выходом.","Requires a safe assembly plant and a free exit."):
                L("Нужны влияние и свободная метка на видимой части карты.","Requires influence and a clear, visible landing site."));
            return key+(g.Sectors[Sector.SpawnSite(place)].Owner!=1?L("Нужна своя точка.","Capture this point first."):
                L("Точка под атакой или выход занят.","Site under attack or exit occupied."));
        }
        if(!h.East&&v.Selected==5&&OverSupport(p))return L("X    Автотурель прикрывает место высадки, пока у капсулы есть прочность.","X    An automatic turret guards the landing site until the pod is destroyed.");
        if(LaunchAt(p,g.Support.Respawn>0))return g.BoardingUnit>0?L("Вы уже забронировали машину.","Your vehicle is already reserved."):
            g.Support.Respawn>0?L("Дождитесь окончания отсчёта.","Wait for the countdown."):
            v.Issue.Length>0?v.Issue:L("Enter    Высадиться у выбранной метки.","Enter    Deploy at the selected site.");
        if(RescueAt(p)&&g.Support.Respawn>0)return AidHud.Hint(g);
        return "";
    }
}
