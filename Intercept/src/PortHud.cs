namespace CadDustLab;

internal static class PortHud
{
    private const int Ink = 0xF5F7F9, Muted = 0xB5C9D8, Coral = 0xFF885F, Mint = 0x64EACD;
    private const int Panel = 0x101C2B, Raised = 0x1C3043, Yellow = 0xFFE480;

    internal static void Box(List<ScreenPolygon> shapes, double x, double y, double w, double h, int color)
    {
        if (w <= 0 || h <= 0) return;
        shapes.Add(new(new V[] { new(x,y,0), new(x+w,y,0), new(x+w,y+h,0), new(x,y+h,0) }, color));
    }

    public static void Pause(List<ScreenPolygon> shapes, List<ScreenLabel> labels, CombatSnapshot game)
    {
        string L(string ru,string en) => game.Language.Pick(ru,en);
        void Text(int x,int y,string text,int size,int color=Ink) => labels.Add(new(new(x,y,90),text,size,color));
        Box(shapes,-749,-284,677,568,Panel);
        Box(shapes,-749,276,677,8,Mint);
        for (int i=0; i<3; i++)
        {
            int x=-706+i*25;
            shapes.Add(new(new V[] { new(x,207,0),new(x+15,207,0),new(x+37,243,0),new(x+22,243,0) },i==2?Coral:Mint));
        }
        if(game.Bomb.Enabled)
        {
            Text(-599,216,L("ЛИТЕЙНАЯ   /   ЗАКЛАДКА","FOUNDRY   /   DEMOLITION"),20,Yellow);
            Text(-708,110,L("ПЕРЕХВАТ","INTERCEPT"),72);
            Text(-702,54,L("Атака   Удерживай E на A или B","Attack   Hold E at A or B"),24);
            Text(-702,14,L("Защита   Удерживай E на занятой точке","Defense   Hold E on the planted site"),21,Muted);
            Text(-702,-27,L("После закладки у защиты 40 секунд.","Defenders have 40 seconds after the plant."),21,Muted);
        }
        else
        {
        if(game.Network.Length>0)Text(336,356,game.Network,20,Mint);
#if LINUX
        Text(-704,-270,L("F4  Новый матч и настройки","F4  New match and options"),16,Mint);
#elif STANDALONE
        Text(-704,-270,L("F4  Новый матч и настройки      F8  Сеть","F4  New match and options    F8  Co-op"),16,Mint);
#else
        Text(-704,-270,L("ICMENU  Новый матч    ICLAN  Сеть","ICMENU  New match    ICLAN  Co-op"),16,Mint);
#endif
        Text(-599,216,game.Snow?L("БЕЛЫЙ КВАРТАЛ   /   ЗАВОЕВАНИЕ","WHITE QUARTER   /   CONQUEST"):L("ПОРТ 17    /    ЗАВОЕВАНИЕ","PORT 17    /    CONQUEST"),20,Mint);
        Text(-708,110,L("ПЕРЕХВАТ","INTERCEPT"),72);
        Text(-702,54,L("Разрушь базу врага. Точки дают влияние.","Destroy their base. Flags earn influence."),24);
        Text(-702,14,L("M  Карта    V на карте  Техника    6–9  Набор","M  Map    V on map  Factory    6–9  Tools"),21,Muted);
        Text(-702,-27,L("E  Строй у флага или помоги союзнику","Hold E at a flag or near a downed ally"),21,Muted);
        }
        if(game.Bomb.Enabled)
        {
#if STANDALONE || LINUX
            Text(-704,-270,L("F4  Новый матч и настройки","F4  New match and options"),16,Mint);
#else
            Text(-704,-270,L("ICMENU  Новый матч и настройки","ICMENU  New match and options"),16,Mint);
#endif
        }
        Box(shapes,-701,-146,579,75,Mint);
        Text(-675,-119,game.Time < .01 ? L("F6    НАЧАТЬ МАТЧ","F6    START MATCH") :
            L("F6    ПРОДОЛЖИТЬ","F6    RESUME"),29,Panel);
        if(game.AutoPaused)
        {
            Box(shapes,-304,-131,164,45,Panel);
            Box(shapes,-292,-117,4,18,Mint);Box(shapes,-284,-117,4,18,Mint);
            Text(-264,-115,L("АВТОПАУЗА","AUTO PAUSE"),17,Mint);
        }
        Text(-701,-194,L("H   Настройки    H / 8   Команда    B   Магазин","H   Settings    H / 8   Team    B   Shop"),19,Muted);
#if STANDALONE || LINUX
        Text(-701,-242,L("F1  Помощь   F2  Детали   F3  FPS   F11  Во весь экран","F1  Help   F2  Details   F3  FPS   F11  Full screen"),17,Muted);
#else
        Text(-701,-242,L("ICSTOP  Вернуться в чертёж","ICSTOP  Back to drawing"),17,Muted);
#endif
    }

    public static void Play(List<ScreenPolygon> shapes, List<ScreenLabel> labels, CombatSnapshot game,CameraPose? view=null)
    {
        string L(string ru,string en) => game.Language.Pick(ru,en);
        var site = game.Terminal;
        double scale = Combat.InterfaceScale(game.InterfaceSize);
        void Text(double x,double y,string text,double size,int color=Ink) =>
            labels.Add(new(new(x,y,90),text,size*scale,color));
        void Rect(double x,double y,double w,double h,int color) => Box(shapes,x,y,w,h,color);
        int seconds=(int)Math.Ceiling(game.Remaining);
        int left=game.Scores.Count(row=>!row.IsCt&&!row.Dead);
        int right=game.Scores.Count(row=>row.IsCt&&!row.Dead);
        if(game.Bomb.Enabled)
        {
        Rect(-288,341,576,77,Panel);
        Rect(-288,341,195,5,Raised);
        Rect(93,341,195,5,Raised);
        }
        var home=game.Economy.Home;var other=game.Economy.Rival;
        bool exposed=Strongholds.Open(game.Sectors,!home.East);
        bool warning=home.Alert||Strongholds.Open(game.Sectors,home.East);
        var west=home.East?other:home;var east=home.East?home:other;
        bool duel=game.Bomb.Enabled;
        double Ratio(BaseView b)=>b.Integrity/(double)Math.Max(1,b.MaxIntegrity);
        if(game.Bomb.Enabled)
        {
            Text(-265,381,game.TeamTitle(false),21,Coral);
            Text(-157,378,game.TWins.ToString(),29,Coral);
            Text(-50,373,$"{seconds/60:00}:{seconds%60:00}",27);
            Text(82,378,game.CtWins.ToString(),29,Mint);
            Text(158,381,game.TeamTitle(true),21,Mint);
            for (int i=0;i<left;i++) Rect(-264+18*i,357,13,6,Coral);
            for (int i=0;i<right;i++) Rect(153+15*i,357,11,6,Mint);
            Rect(-234,287,468,49,Panel);
        }
        else
        {
            Rect(-263,384,526,48,Panel);
            Rect(-263,384,205*Ratio(west),4,Coral);
            Rect(58+205*(1-Ratio(east)),384,205*Ratio(east),4,Mint);
            Text(-249,401,game.TeamTitle(false),16,Coral);
            Text(-125,400,Ratio(west).ToString("0%"),17,Coral);
            Text(-33,398,game.MatchClock(),20);
            Text(70,400,Ratio(east).ToString("0%"),17,Mint);
            Text(132,401,game.TeamTitle(true),16,Mint);
            Rect(-194,346,388,34,Panel);
        }
        var bomb=game.Bomb;
        if(bomb.Enabled)
        {
            bool defense=game.PlayerTeam==Team.CT;
            bool live=bomb.Site>=0;
            bool interact=defense?live&&bomb.Nearby==bomb.Site:!live&&bomb.Carrier==0&&bomb.Nearby>=0;
            string goal=interact?(live?L("E  ОБЕЗВРЕДИТЬ","E  DEFUSE"):L("E  ЗАЛОЖИТЬ","E  PLANT")):
                live?L("БОМБА АКТИВНА","PLANTED"):defense?L("ЗАЩИЩАЙТЕ A И B","DEFEND A AND B"):bomb.Carrier<0?L("ПОДБЕРИТЕ БОМБУ","RECOVER CHARGE"):bomb.Carrier>0?L("ПРИКРОЙТЕ НОСИТЕЛЯ","ESCORT CARRIER"):L("ЗАЛОЖИТЕ БОМБУ","PLANT THE BOMB");
            Rect(-234,287,68,49,live?Coral:Yellow);
            Text(-226,301,defense&&!live?"A+B":BombSite.Key(live?bomb.Site:bomb.Nearby),21,Panel);
            Text(-145,303,goal,20);
            string status=!defense&&!live?(bomb.Carrier==0?L("БОМБА У ВАС","YOU CARRY"):bomb.Carrier<0?L("НА ЗЕМЛЕ","DROPPED"):L("НОСИТЕЛЬ   Т ","CARRIER   T ")+bomb.Carrier.ToString("00")):"";
            Rect(-234,254,468,32,0x132C3F);
            Text(-221,265,L("РАУНД  ","ROUND  ")+game.Round+" / "+bomb.Limit,15);
            if(defense&&!live&&bomb.Marker.HasValue)status=bomb.Report(game.Language);
            Text(-4,265,status,15,bomb.State==ChargeState.LastSeen?Muted:Yellow);
            if(bomb.Progress>0)Rect(-234,250,468*bomb.Progress,5,Mint);
        }
        else
        {
            var nearest=game.Sectors.OrderBy(s=>(s.Center-game.PlayerEye).Length).FirstOrDefault();
            if(game.Sectors.Length>0&&(nearest.Center-game.PlayerEye).Length<330)
            {
                int col=PlanDrawing.SectorColor(nearest,home.East);
                Rect(-194,346,34,34,col);
                Text(-183,355,nearest.Name,18,Panel);
                string status=nearest.Contested?L("СПОРНАЯ","CONTESTED"):
                    nearest.Capturing!=0?(nearest.Capturing==(home.East?-1:1)?L("ЗАХВАТ  →","CAPTURE  →"):L("←  АТАКА","←  ATTACK")):
                    nearest.Owner==0?L("СВОБОДНА","OPEN"):game.TeamTitle(nearest.Owner<0);
                if(game.Drive.Active&&nearest.Owner!=(home.East?-1:1)&&nearest.Capturing==0&&!nearest.Contested)
                    status=L("НУЖНА ПЕХОТА","NEED INFANTRY");
                Text(-144,356,status,16);
                Text(-10,356,nearest.Numbers,16);
                Text(93,356,Math.Abs(nearest.Lift).ToString("0%"),16,col);
                double size=194*Math.Abs(nearest.Lift);
                Rect(nearest.Lift>0?-size:0,342,size,5,Banner.Owner(Math.Sign(nearest.Lift)));
                Rect(-1,339,2,10,Ink);
            }
            else
            {
                Text(-177,356,home.Alert?L("БАЗА ПОД АТАКОЙ","BASE UNDER ATTACK"):
                    warning?L("ВЕРНИТЕ ","RETAKE ")+(home.East?"D":"A"):
                    Strongholds.Objective(game.Sectors,home.East)==Sector.Control?L("ЗАХВАТИТЕ ЦЕНТР E","CAPTURE CENTRAL E"):
                    !exposed?L("ЗАХВАТИТЕ ","CAPTURE ")+(home.East?"A":"D"):L("РАЗРУШЬТЕ ЯДРО","DESTROY CORE"),16,warning?Coral:Ink);
                Text(85,356,warning||exposed?$"{(warning?home:other).Integrity} HP":L("ЩИТ","SHIELD"),17,Yellow);
            }
            int factor=Strongholds.Pressure(game.Remaining);
            if(factor>1&&game.RoundResult.Length==0)
            {
                Rect(-158,223,316,32,Panel);
                Rect(-158,223,4,32,Yellow);
                Text(-141,232,L("УРОН ПО ОТКРЫТОЙ БАЗЕ ×","EXPOSED BASE DAMAGE ×")+factor,16,Yellow);
            }
        }
        if (!game.Dead)
        {
            if(game.Pilot.Suit==3&&!game.Drive.Active)
            {
                Rect(-756,-237,291,38,Panel);
                Text(-742,-224,"Z   "+L("ПРИЗМА   ","PRISM   ")+(game.VeilSeconds>0?game.VeilSeconds.ToString("0.0"):game.VeilWait>0?Math.Ceiling(game.VeilWait).ToString():L("ГОТОВО","READY")),16,Mint);
                Rect(-756,-237,291*(game.VeilSeconds>0?game.VeilSeconds/6:Math.Clamp(1-game.VeilWait/18,0,1)),4,Mint);
            }
            if(game.DamagePulse>0)
            {
                double a=game.DamageFrom is {} from?Math.Atan2(from.X-game.PlayerEye.X,from.Y-game.PlayerEye.Y)-game.PlayerYaw:0;
                V Dir(double theta,double radius)=>new(Math.Sin(theta)*radius,Math.Cos(theta)*radius,0);
                double outer=91+18*game.DamagePulse;
                for(int j=-4;j<4;j++)
                {
                    double l=a+j*.12,r=l+.12;
                    shapes.Add(new(new[]{Dir(l,85),Dir(r,85),Dir(r,outer),Dir(l,outer)},Math.Abs(j)<2?0xFF6346:0xC83240));
                }
                Rect(-53,-161,106,38,0x842939);
                Text(-35,-149,"−"+game.Lost+" HP",19);
            }
            if(game.DamagePulse>0)
            {
                double thickness=game.DamagePulse*22;
                Rect(-800,450-thickness,1600,thickness,0xF35D48);
                Rect(-800,-450,1600,thickness,0xF35D48);
                Rect(-800,-450,thickness,900,0xF35D48);
                Rect(800-thickness,-450,thickness,900,0xF35D48);
            }
            if(!game.Scoped && game.RoundResult.Length==0)
            {
                V delta=(duel?site.Center:warning?Sector.Location(Strongholds.Gate(home.East)):
                    exposed?Strongholds.Beacon(!home.East):Sector.Location(Strongholds.Objective(game.Sectors,home.East)))-game.PlayerEye;
                double angle=Math.Atan2(delta.X,delta.Y)-game.PlayerYaw;
                double dx=Math.Sin(angle),dy=Math.Cos(angle);
                if(!duel||!site.Contains(game.PlayerEye))
                {
                    V tip=new(dx*116,dy*116,0);
                    V tail=new(dx*99,dy*99,0);
                    V wing=new(dy*9,-dx*9,0);
                    shapes.Add(new(new[] {tip,tail+wing,tail-wing},Yellow));
                }
                else
                {
                    Rect(-101,194,202,37,Panel);
                    Text(-83,206,L("ВЫ В ЗОНЕ ","IN ZONE ")+site.Key,18,Yellow);
                }
            }
            Dashboard.Draw(shapes,labels,game,view);
            if(!game.Drive.Active)
            {
            Rect(-766,-391,304,76,Panel);
            Rect(-748,-364,10,31,Mint);
            Rect(-758,-354,30,10,Mint);
            Text(-706,-362,game.Health.ToString(),32,game.Health<30?Coral:Ink);
            Text(-609,-359,duel?L("БРОНЯ","ARM"):game.Pilot.Suit switch{
                2=>L("ТЯЖ.","HVY"),1=>L("СРЕД.","MED"),_=>L("ЛЁГК.","LGT")},16,game.Pilot.Suit==2?Yellow:Muted);
            Text(-545,-362,game.Armor.ToString(),25);
            Rect(-750,-381,271,6,Raised);
            Rect(-750,-381,271*Math.Min(100,game.Health)/100.0,6,game.Health<30?Coral:Mint);
            if(!duel&&!game.Dead&&game.Rescue is {Restored:>0} link)
            {
                Rect(-766,-434,304,37,Panel);
                Rect(-766,-434,4,37,Mint);
                Text(-751,-422,game.Language.BotName(game.PlayerTeam==Team.CT,link.Medic),16,Ink);
                Text(-576,-423,"+"+link.Restored+" HP",19,Mint);
            }
            if(!game.Calls.Seated&&!game.Calls.Single)
            {
            bool knife=game.Weapon.Shape=="knife"&&game.Pilot.Suit!=3&&!game.Hidden;
            if(knife)
            {
                Rect(488,-396,278,38,Panel);
                Rect(488,-396,4,38,game.PlayerTeam==Team.T?Coral:Mint);
                Text(502,-383,Armory.Machine(game)?L("КЛИНКИ","BLADES"):L("НОЖ","KNIFE"),16,Ink);
                Text(623,-383,game.HasOrb?L("4  ГРАНАТА","4  GRENADE"):L("4  ПУСТО","4  EMPTY"),16,game.HasOrb?Mint:Muted);
            }
            else Rect(488,-391,278,76,Panel);
            if(game.Pilot.Suit==3)
            {
                Text(502,-347,Combat.EdgeName(game.EdgeKit,game.Language),18,Mint);
                Text(502,-374,L("1-3   Сменить модуль","1-3   Change kit"),16,Ink);
            }
            else if(!knife)
            {
                Text(502,-347,game.Hidden?L("УБРАНО","HIDDEN"):Armory.Name(game.Weapon,Armory.Machine(game)),17,Muted);
            Text(502,-374,game.Weapon.Shape=="flare"&&!game.Hidden?L("КОЛЕСО  ±","WHEEL  ±"):game.HasOrb?L("4  ГРАНАТА","4  GRENADE"):L("4  ПУСТО","4  EMPTY"),16,game.HasOrb?Mint:Muted);
            Text(626,-363,game.Ammo.ToString("00"),30,game.Ammo<6?Coral:Ink);
            Text(695,-359,$"/ {game.Reserve}",16,Muted);
            }
            if(game.Reload>0)Rect(488,-391,278*game.Reload,5,Yellow);
            }
            if(!game.Calls.Open&&game.Projection==null&&game.Notice.Length>0&&game.RoundResult.Length==0&&!game.Calls.Seated&&!game.Calls.Single)
            {
                double width=Math.Clamp(game.Notice.Length*10+42,176,770);
                Rect(-width*.5,-391,width,39,Panel);
                Text(-width*.5+16,-378,game.Notice,17);
            }
            }
        }
        if(!game.Dead&&!game.Drive.Active)
        {
        if(game.AtBase&&!game.Network.StartsWith("P2"))
        {
            Rect(-766,-305,304,56,Panel);Rect(-766,-305,5,56,Yellow);
            Text(-743,-286,duel?game.Money+L(" КР"," CR"):game.Pilot.XP+" XP",23,Yellow);
            Text(-594,-284,duel?L("B  Купить","B  Shop"):L("B  Набор","B  Gear"),17,Ink);
        }
        if(!duel&&game.Weapon.Shape!="knife"&&game.Pilot.Capacity>1&&!game.Dead&&!game.Calls.Seated&&!game.Calls.Single)
        {
            Rect(488,-254,278,36,Panel);
            Text(502,-242,L("1  СМЕНА   /   ","1  SWAP   /   ")+(game.Pilot.Stored.Length+1)+" / "+game.Pilot.Capacity,16,Mint);
        }
        if(!game.Hidden&&!game.Calls.Seated&&!game.Calls.Single&&game.Weapon.Shape=="flare")
        {
            int reach=Nozzle.Clamp(game.FlameMetres);
            double width=Nozzle.Width(reach);
            string unit=L(" м"," m");
            Rect(488,-308,278,48,Panel);
            Rect(500,-290,9,10,Yellow);
            double r=width*2.35,end=522+reach*2.25;
            shapes.Add(new(new V[]{new(511,-287,0),new(end,-285-r,0),new(end,-285+r,0),new(511,-283,0)},Coral));
            Rect(end,-285-r,2,r*2,Yellow);
            string diameter=width.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
            Text(580,-277,L("ДЛИНА","REACH"),13,Muted);
            Text(677,-277,L("ШИРИНА","WIDTH"),13,Muted);
            Text(580,-299,reach+unit,18,Ink);
            Text(677,-299,(game.Language==UiLanguage.Russian?diameter.Replace('.',','):diameter)+unit,18,Ink);
            for(int i=0;i<=Nozzle.Max-Nozzle.Min;i++)Rect(489+i*16.3,-309,14,3,i==reach-Nozzle.Min?Yellow:Raised);
        }
        else if(!game.Calls.Seated&&!game.Calls.Single&&(game.Modules&Module.Arc)!=0)
        {
            bool active=game.ArcMode;
            Rect(488,-309,278,active?61:41,Panel);
            Rect(488,-309,4,active?61:41,active?Yellow:Mint);
            Text(503,active?-273:-294,active?L("СКМ  ГРАНАТОМЁТ","MMB  LAUNCHER"):L("СКМ   ПОДСТВОЛЬНИК","MMB   LAUNCHER"),16,active?Yellow:Mint);
            if(active)Text(503,-296,game.ArcWait>0?L("ЗАРЯДКА   ","CYCLING   ")+game.ArcWait.ToString("0.0")+L(" с"," s"):
                 L("ГОТОВ   /   20 м","READY   /   20 m"),15,game.ArcWait>0?Muted:Mint);
            Rect(494,-309,272*(1-game.ArcWait/Combat.ArcDelay),3,game.ArcWait>0?Yellow:Mint);
        }
        if(!game.Calls.Seated&&!game.Calls.Single&&!string.IsNullOrEmpty(game.Front.Hint))
        {
            Rect(-330,-245,660,54,Panel);Text(-307,-224,game.Front.Hint,18,Yellow);
            Rect(-330,-245,660*game.Front.Hold,5,Mint);
        }
        if(!duel&&game.Front.Site!=null&&home.East)
        {
            Rect(-230,-305,460,43,Panel);
            Text(-210,-289,L("СБОРКА ЗАВОДА   ","ASSEMBLY   ")+game.Front.Assembly.ToString("0%"),17,Mint);
            Rect(-230,-305,460*game.Front.Assembly,4,Mint);
        }
        foreach(var w in game.Arrivals)if(w.Local)
        {
            double u=(game.Time-w.Start)/.84;
            for(int j=0;j<18;j++)
            {
                double x=-765+j*88;
                double y=-441+((u+j*.273)%1)*810;
                Rect(x,y,3,68*(1-u),w.East?Mint:0x9FE5FF);
            }
            Rect(-800,-449+890*u,1600,4,Mint);
        }
        }
        if(game.Network.Length>0)Text(338,421,game.Network,16,Mint);
        if(game.Fps>0)Text(664,420,$"{game.Fps} FPS",18,game.Fps<30?Coral:Mint);
        if(bomb.Enabled)Rect(-234,278,468*bomb.Progress,6,bomb.Defusing?Mint:Coral);
        for(int i=0;!game.Calls.Open&&i<game.Events.Length;i++)
        {
            var e=game.Events[game.Events.Length-1-i];
            int y=365-i*44;
            string Name(int id,bool east)=>id==0?L("ВЫ","YOU"):id<0?L("СИСТЕМА","SYSTEM"):game.Bomb.Enabled?(east?"CT ":"T ")+id.ToString("00"):game.Language.BotName(east,id);
            Rect(329,y,437,39,e.Source==0||e.Victim==0?Raised:Panel);
            Rect(329,y,5,39,e.SourceEast?Mint:Coral);
            Text(345,y+13,Name(e.Source,e.SourceEast),17,e.SourceEast?Mint:Coral);
            Text(487,y+13,e.Item=="DROP"?L("КАПСУЛА","POD IMPACT"):e.Item,15,Muted);
            Text(625,y+13,Name(e.Victim,!e.SourceEast),17,e.SourceEast?Coral:Mint);
        }
        if(!bomb.Enabled&&game.RoundResult.Length==0&&!game.Network.StartsWith("P2")&&(game.Dead||game.Support.Patient!=0))
        {
            var s=game.Support;
            if(game.Dead)AidHud.Card(shapes,labels,game,false);
            else
            {
                string title=game.PlayerTeam==Team.CT?L("E   РЕМОНТ","E   REPAIR"):L("E   ПОМОЩЬ","E   REVIVE");
                title+="    #"+s.Patient.ToString("00");
                Rect(-160,147,320,49,Panel);Text(-139,165,title,20,Mint);
                if(s.Progress>0)Rect(-160,147,320*s.Progress,6,Mint);
            }
        }
        if(!bomb.Enabled&&game.Dead&&game.Support.Capsule!=null)
        {
            Rect(-766,-118,304,39,Panel);
            Text(-744,-105,L("КАПСУЛА","POD")+$"   {game.Support.Landing:0.0}",18,Yellow);
        }
        if(game.Freeze>0&&!game.Drive.Active)
        {
            Rect(-298,-221,596,90,Panel);
            if(bomb.Enabled)Text(-274,-165,game.TeamTitle(game.PlayerTeam==Team.CT)+(game.PlayerTeam==Team.CT?L("   /   A и B","   /   A and B"):L("   /   A или B","   /   A or B"))+$"   /   {game.Freeze:0.0}",23,Yellow);
            else Text(-274,-165,L($"ЗАВОЕВАНИЕ    /    {game.Freeze:0.0} С",$"CONQUEST    /    {game.Freeze:0.0} S"),24,Yellow);
            Text(-274,-198,game.Network.StartsWith("P2")?L("P2   Снаряжение отряда","P2   Squad gear"):L("B   Снаряжение    M   Карта    H   Настройки","B   Gear    M   Map    H   Settings"),18);
            Rect(-298,-221,596*game.Freeze/Combat.WarmupDuration,4,Mint);
        }
        if(game.RoundResult.Length>0)
        {
            Rect(-312,127,624,113,Panel);
            Rect(-312,127,6,113,Yellow);
            Text(-282,190,game.RoundResult,29);
            string reason=bomb.Enabled&&bomb.Site>=0?(game.Remaining<=0?L("Таймер истек","Timer expired"):right==0?L("Защита выбыла","Defense eliminated"):L("Обезврежено","Defused")):!duel?L("База разрушена","Base destroyed"):
                bomb.Enabled&&(left==0||right==0)?L("Команда выбыла","Squad eliminated"):L("Время вышло","Time limit");
            Text(-282,150,game.MatchComplete?L("F5   Новый матч","F5   New match"):reason,20,Muted);
        }
    }
}
