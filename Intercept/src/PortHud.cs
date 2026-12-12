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
            Text(-702,-27,L("После закладки у защиты 30 секунд.","Defenders have 30 seconds after the plant."),21,Muted);
        }
        else
        {
        if(game.Network.Length>0)Text(336,356,game.Network,20,Mint);
#if STANDALONE
        Text(-704,-270,L("F4  Закладка     F8  Сетевой матч","F4  Demolition    F8  Co-op"),16,Mint);
#else
        Text(-704,-270,L("ICBOMB  Закладка    ICLAN  Сетевой матч","ICBOMB  Demolition    ICLAN  Co-op"),16,Mint);
#endif
        Text(-599,216,L("ПОРТ 17    /    ЗАВОЕВАНИЕ","PORT 17    /    CONQUEST"),20,Mint);
        Text(-708,110,L("ПЕРЕХВАТ","INTERCEPT"),72);
        Text(-702,54,L("Разрушь базу врага. Точки дают влияние.","Destroy their base. Flags earn influence."),24);
        Text(-702,14,L("C  Штаб    C / 5  Технологии    6–9  Набор","C  HQ    C / 5  Research    6–9  Tools"),21,Muted);
        Text(-702,-27,L("E  Строй у флага или помоги союзнику","Hold E at a flag or near a downed ally"),21,Muted);
        }
        if(game.Bomb.Enabled)
        {
#if STANDALONE
            Text(-704,-270,L("F4  Завоевание","F4  Conquest"),16,Mint);
#else
            Text(-704,-270,L("ICPLAY  Завоевание","ICPLAY  Conquest"),16,Mint);
#endif
        }
        Box(shapes,-701,-146,579,75,Mint);
        Text(-675,-119,game.Time < .01 ? L("F6    НАЧАТЬ МАТЧ","F6    START MATCH") :
            L("F6    ПРОДОЛЖИТЬ","F6    RESUME"),29,Panel);
        Text(-701,-194,L("H  Настройки    B  Магазин    M  Сторона","H  Settings    B  Shop    M  Team"),19,Muted);
#if STANDALONE
        Text(-701,-242,L("F1  Помощь   F2  Детали   F3  FPS   F11  Во весь экран","F1  Help   F2  Details   F3  FPS   F11  Full screen"),17,Muted);
#else
        Text(-701,-242,L("ICSTOP  Вернуться в чертёж","ICSTOP  Back to drawing"),17,Muted);
#endif
    }

    public static void Play(List<ScreenPolygon> shapes, List<ScreenLabel> labels, CombatSnapshot game)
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
        Rect(-288,341,576,77,Panel);
        Rect(-288,341,195,5,Raised);
        Rect(93,341,195,5,Raised);
        var home=game.Economy.Home;var other=game.Economy.Rival;
        bool exposed=Strongholds.Open(game.Sectors,!home.East);
        bool warning=home.Alert||Strongholds.Open(game.Sectors,home.East);
        var west=home.East?other:home;var east=home.East?home:other;
        double Ratio(BaseView b)=>b.Integrity/(double)Math.Max(1,b.MaxIntegrity);
        bool duel=game.Bomb.Enabled;
        if(!duel)
        {
            Rect(-288,341,195*Ratio(west),5,Coral);
            Rect(93,341,195*Ratio(east),5,Mint);
        }
        Text(-265,381,game.TeamTitle(false),21,Coral);
        Text(-157,378,duel?game.TWins.ToString():Ratio(west).ToString("0%"),duel?29:19,Coral);
        Text(-50,373,$"{seconds/60:00}:{seconds%60:00}",27);
        Text(82,378,duel?game.CtWins.ToString():Ratio(east).ToString("0%"),duel?29:19,Mint);
        Text(158,381,game.TeamTitle(true),21,Mint);
        for (int i=0;i<left;i++) Rect(-264+18*i,357,13,6,Coral);
        for (int i=0;i<right;i++) Rect(153+15*i,357,11,6,Mint);
        Rect(-234,287,468,49,Panel);
        var bomb=game.Bomb;
        if(bomb.Enabled)
        {
            bool defense=game.PlayerTeam==Team.CT;
            bool live=bomb.Site>=0;
            bool interact=defense?live&&bomb.Nearby==bomb.Site:!live&&bomb.Nearby>=0;
            string goal=interact?(live?L("E  ОБЕЗВРЕДИТЬ","E  DEFUSE"):L("E  ЗАЛОЖИТЬ","E  PLANT")):
                live?L("БОМБА АКТИВНА","PLANTED"):defense?L("ЗАЩИТИТЕ A / B","DEFEND A / B"):L("ЗАЙМИТЕ A / B","REACH A / B");
            Rect(-234,287,68,49,live?Coral:Yellow);
            Text(-226,301,BombSite.Key(live?bomb.Site:bomb.Nearby),21,Panel);
            Text(-145,303,goal,21);
        }
        else
        {
            var nearest=game.Sectors.OrderBy(s=>(s.Center-game.PlayerEye).Length).FirstOrDefault();
            if(game.Sectors.Length>0&&(nearest.Center-game.PlayerEye).Length<330)
            {
                int col=PlanDrawing.SectorColor(nearest,home.East);
                Rect(-234,287,49,49,col);
                Text(-218,301,nearest.Name,25,Panel);
                string status=nearest.Contested?L("СПОРНАЯ","CONTESTED"):nearest.Owner==0?
                    (nearest.Lift==0?L("СВОБОДНА","OPEN"):L("ЗАХВАТ","CAPTURING")):game.TeamTitle(nearest.Owner<0);
                Text(-167,303,status,19);
                Text(48,303,nearest.Hull>0?$"{nearest.Hull} HP":Math.Abs(nearest.Lift).ToString("0%"),19,col);
                Rect(-234,282,468*Math.Abs(nearest.Lift),5,col);
            }
            else
            {
                Text(-215,304,home.Alert?L("БАЗА ПОД АТАКОЙ","BASE UNDER ATTACK"):
                    warning?L("ВЕРНИТЕ ","RETAKE ")+(home.East?"D":"A"):
                    !exposed?L("ЗАХВАТИТЕ ","CAPTURE ")+(home.East?"A":"D"):home.East?L("РАЗРУШЬТЕ ШТАБ","DESTROY HQ"):L("РАЗРУШЬТЕ ЯДРО","DESTROY CORE"),18,warning?Coral:Ink);
                Text(87,304,warning||exposed?$"{(warning?home:other).Integrity} HP":L("ЩИТ","SHIELD"),17,Yellow);
            }
        }
        if (!game.Dead)
        {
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
                    exposed?Strongholds.Beacon(!home.East):Sector.Location(Strongholds.Gate(!home.East)))-game.PlayerEye;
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
            Dashboard.Draw(shapes,labels,game);
            if(!game.Drive.Active)
            {
            Rect(-766,-391,304,76,Panel);
            Rect(-748,-364,10,31,Mint);
            Rect(-758,-354,30,10,Mint);
            Text(-706,-362,game.Health.ToString(),32,game.Health<30?Coral:Ink);
            Text(-603,-359,L("ЩИТ","ARM"),17,Muted);
            Text(-545,-362,game.Armor.ToString(),25);
            Rect(-750,-381,271,6,Raised);
            Rect(-750,-381,271*Math.Min(100,game.Health)/100.0,6,game.Health<30?Coral:Mint);
            Rect(488,-391,278,76,Panel);
            Text(502,-347,game.Hidden?L("УБРАНО","HIDDEN"):game.Weapon.Name,17,Muted);
            Text(502,-374,game.HasOrb?L("4  ГРАНАТА","4  GRENADE"):L("4  ПУСТО","4  EMPTY"),16,game.HasOrb?Mint:Muted);
            Text(626,-363,game.Weapon.Shape=="knife"?"—":game.Ammo.ToString("00"),30,game.Ammo<6?Coral:Ink);
            Text(695,-359,$"/ {game.Reserve}",16,Muted);
            if(game.Reload>0)Rect(488,-391,278*game.Reload,5,Yellow);
            if(game.Notice.Length>0&&game.RoundResult.Length==0)
            {
                Rect(-385,-381,770,44,Panel);
                Text(-365,-367,game.Notice,17);
            }
            }
        }
        if(!game.Dead&&!game.Drive.Active)
        {
        Rect(-766,-305,304,58,Panel);Rect(-766,-305,6,58,Yellow);
        Text(-741,-288,game.Network.StartsWith("P2")?L("БОЕЦ 02","PLAYER 02"):$"{game.Money} "+L("КР","CR"),29,Yellow);
        if(game.Change!=0)Text(-553,-285,game.Change.ToString("+0;-0"),18,game.Change>0?Mint:Coral);
        Rect(-766,-237,304,42,Panel);
        if(bomb.Enabled)Text(-744,-224,game.TeamTitle(game.PlayerTeam==Team.CT)+"   /   "+L("ЛИТЕЙНАЯ","FOUNDRY"),17,Mint);
        else Text(-744,-224,(game.Network.StartsWith("P2")?L("ОТРЯД","SQUAD"):L("C  ШТАБ","C  HQ"))+$"   {game.Field.Budget} "+L("ВЛ","INF")+$"   {home.Power} E",16,Mint);
        if(!duel&&!game.Network.StartsWith("P2"))
        {
            var f=game.Front;
            Rect(-766,-188,304,65,Panel);
            Text(-744,-149,"6-9   "+Combat.ClassName(game.Language,f.ClassId,home.East).ToUpperInvariant(),17);
            string skill=f.ClassId switch{1=>L("Медпакет","Medkit"),2 when home.East=>L("Мини-завод","Assembly"),3=>L("Граната","Grenade"),_=>L("Снабжение","Ammo crate")};
            Text(-744,-174,"5   "+skill+(f.Ability>0?$"    {f.Ability:0.0} s":""),16,Muted);
        }
        if(!duel&&home.Module==3&&home.Unit>0)
        {
            Rect(-766,-115,304,42,Panel);
            Text(-744,-101,L("ПВО    ","AA    ")+(home.Seeker!=null?L("ПРЕСЛЕДОВАНИЕ","TRACKING"):home.Lock.ToString("0%")),17,Mint);
        }
        if(!duel&&game.Pilot.Capacity>1&&!game.Dead)
        {
            Rect(488,-254,278,36,Panel);
            Text(502,-242,L("1  СМЕНА   /   ","1  SWAP   /   ")+(game.Pilot.Stored.Length+1)+" / "+game.Pilot.Capacity,16,Mint);
        }
        if((game.Modules&Module.Arc)!=0)
        {
            Rect(488,-305,278,41,game.ArcMode?Mint:Panel);
            Text(502,-291,game.ArcMode?"X   "+L("ГРАНАТОМЁТ","LAUNCHER")+(game.ArcWait>0?$"  {game.ArcWait:0.0}":""):L("X   ВКЛ. ДУГУ","X   ENABLE ARC"),17,game.ArcMode?Panel:Mint);
        }
        if(!string.IsNullOrEmpty(game.Front.Hint))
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
        for(int i=0;i<game.Events.Length;i++)
        {
            var e=game.Events[game.Events.Length-1-i];
            int y=365-i*44;
            string Name(int id,bool east)=>id==0?L("ВЫ","YOU"):id<0?L("СИСТЕМА","SYSTEM"):game.Bomb.Enabled?(east?"CT ":"T ")+id.ToString("00"):game.Language.BotName(east,id);
            Rect(329,y,437,39,e.Source==0||e.Victim==0?Raised:Panel);
            Rect(329,y,5,39,e.SourceEast?Mint:Coral);
            Text(345,y+13,Name(e.Source,e.SourceEast),17,e.SourceEast?Mint:Coral);
            Text(487,y+13,e.Item,15,Muted);
            Text(625,y+13,Name(e.Victim,!e.SourceEast),17,e.SourceEast?Coral:Mint);
        }
        if(!bomb.Enabled&&game.RoundResult.Length==0&&!game.Network.StartsWith("P2")&&(game.Dead||game.Support.Patient!=0))
        {
            var s=game.Support;
            string title=game.Dead?L($"C   ВЫХОД   {s.Respawn:0.0} С",$"C   DEPLOY   {s.Respawn:0.0} S"):
                game.PlayerTeam==Team.CT?L("E   РЕМОНТ","E   REPAIR"):L("E   ПОМОЩЬ","E   REVIVE");
            Rect(-160,147,320,49,Panel);Text(-139,165,title,20,Mint);
            if(s.Progress>0)Rect(-160,147,320*s.Progress,6,Mint);
        }
        if(!bomb.Enabled&&game.Support.Capsule!=null)
        {
            Rect(-766,-118,304,39,Panel);
            Text(-744,-105,L("КАПСУЛА","POD")+$"   {game.Support.Landing:0.0}",18,Yellow);
        }
        if(game.Freeze>0&&!game.Drive.Active)
        {
            Rect(-298,-221,596,90,Panel);
            if(bomb.Enabled)Text(-274,-165,game.TeamTitle(game.PlayerTeam==Team.CT)+$"   /   A + B   /   {game.Freeze:0.0}",23,Yellow);
            else Text(-274,-165,L($"ЗАВОЕВАНИЕ    /    {game.Freeze:0.0} С",$"CONQUEST    /    {game.Freeze:0.0} S"),24,Yellow);
            Text(-274,-198,game.Network.StartsWith("P2")?L("P2   Снаряжение отряда","P2   Squad gear"):L("B  Магазин     B + 9  Комплект     H  Настройки","B  Shop     B + 9  Field kit     H  Settings"),18);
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
