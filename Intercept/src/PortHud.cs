namespace CadDustLab;

internal static class PortHud
{
    private const int Ink = 0xF5F7F9, Muted = 0xB5C9D8, Coral = 0xFF885F, Mint = 0x64EACD;
    private const int Panel = 0x101C2B, Raised = 0x1C3043, Yellow = 0xFFE480;

    internal static void Box(List<ScreenPolygon> shapes, double x, double y, double w, double h, int color)
    {
        if (w <= 0 || h <= 0) return;
        var p=DisplayProjection.Outline(shapes,4);
        p[0]=new(x,y,0);p[1]=new(x+w,y,0);p[2]=new(x+w,y+h,0);p[3]=new(x,y+h,0);
        shapes.Add(new(p,color));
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
        Text(-702,14,L("M  Карта    E у завода  Техника    Держите 1  Колесо","M  Map    E at factory  Vehicles    Hold 1  Wheel"),21,Muted);
        Text(-702,-27,L("I  Инвентарь     E  Строить или лечить","I  Inventory     E  Build or heal"),21,Muted);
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
        var home=game.Economy.Home;
        bool duel=game.Bomb.Enabled;
        V objective=default;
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
        else objective=SectorHud.Draw(shapes,labels,game);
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
            int factor=Strongholds.Pressure(game.Remaining);
            if(factor>1&&game.RoundResult.Length==0&&!game.Tools.InHand&&!game.BeltGrenades.Active)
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
            if(!game.Tools.InHand&&!game.BeltGrenades.Active&&!game.Scoped && game.Calls.Gunport==null && game.RoundResult.Length==0)
            {
                V delta=(duel?site.Center:objective)-(!duel&&game.Drive.Active?home.Position:game.PlayerEye);
                double angle=Math.Atan2(delta.X,delta.Y)-game.PlayerYaw;
                double dx=Math.Sin(angle),dy=Math.Cos(angle);
                if(duel?!site.Contains(game.PlayerEye):delta.X*delta.X+delta.Y*delta.Y>36*36)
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
            PassScreen.Medal(shapes,labels,game);
            if(!game.Drive.Active)
            {
            FieldMeters.Defense(shapes,labels,game);
            if(game.BeltGrenades.Active)ThrowHud.Readout(shapes,labels,game);
            else if(!duel&&game.Tools.Available)ToolHud.Status(shapes,labels,game);
            if(!duel&&game.Rescue is {Restored:>0} link)
            {
                int y=game.Turbines.Fitted?-199:-259;
                Rect(-780,y,186,25,Panel);
                Text(-771,y+6,game.Language.BotName(game.PlayerTeam==Team.CT,link.Medic),13,Ink);
                Text(-664,y+6,"+"+link.Restored+" HP",14,Mint);
            }
            if(!game.Tools.InHand&&!game.BeltGrenades.Active&&!game.Calls.Seated&&!game.Calls.Single)
                FieldMeters.Supply(shapes,labels,game);
            if(!game.Scoped&&!game.BeltGrenades.Active&&!game.Calls.Open&&game.Projection==null&&game.Notice.Length>0&&game.RoundResult.Length==0&&!game.Calls.Seated&&!game.Calls.Single)
            {
                double width=Math.Clamp(game.Notice.Length*10+42,176,game.Tools.Available?684:770);
                Rect(-width*.5,-391,width,39,Panel);
                Text(-width*.5+16,-378,game.Notice,Math.Min(17,(width-32)*1.6/game.Notice.Length));
            }
            }
        }
        if(!game.Dead&&!game.Drive.Active)
        {
        if(game.AtBase&&!game.Network.StartsWith("P2"))
        {
            int y=game.Turbines.Fitted?-236:duel?-320:-296;
            Rect(-780,y,186,32,Panel);Rect(-780,y,3,32,Yellow);
            Text(-771,y+9,duel?game.Money+L(" КР"," CR"):game.Pilot.XP+" XP",15,Yellow);
            Text(-670,y+9,duel?L("B Купить","B  Shop"):L("B Набор","B  Gear"),14,Ink);
        }
        if(!game.Tools.InHand&&!game.BeltGrenades.Active&&!game.Hidden&&!game.Calls.Seated&&!game.Calls.Single&&game.Weapon.Shape=="flare")
        {
            int reach=Nozzle.Clamp(game.FlameMetres);
            double width=Nozzle.Width(reach);
            string unit=L(" м"," m");
            int y=FieldMeters.SupportRow(game)-45;
            Rect(579,y,201,41,Panel);
            Rect(588,y+13,7,9,Yellow);
            double r=width*1.93,end=601+reach*2.35;
            shapes.Add(new(new V[]{new(596,y+16,0),new(end,y+18-r,0),new(end,y+18+r,0),new(596,y+20,0)},Coral));
            Rect(end,y+18-r,2,r*2,Yellow);
            string diameter=width.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture);
            Text(665,y+14,reach+unit+" × "+(game.Language==UiLanguage.Russian?diameter.Replace('.',','):diameter)+unit,14,Ink);
            double step=193d/(Nozzle.Max-Nozzle.Min+1);
            for(int i=0;i<=Nozzle.Max-Nozzle.Min;i++)Rect(583+i*step,y+1,step-1,3,i==reach-Nozzle.Min?Yellow:Raised);
        }
        else if(!game.Tools.InHand&&!game.BeltGrenades.Active&&!game.Calls.Seated&&!game.Calls.Single&&(game.Modules&Module.Arc)!=0)
        {
            bool active=game.ArcMode;
            int y=FieldMeters.SupportRow(game)-(active?48:30);
            Rect(579,y,201,active?44:26,Panel);
            Text(592,active?y+26:y+6,active?L("СКМ  ГРАНАТОМЁТ","MMB  LAUNCHER"):L("СКМ   ПОДСТВОЛЬНИК","MMB   LAUNCHER"),14,active?Yellow:Mint);
            if(active)Text(592,y+8,game.ArcWait>0?L("ЗАРЯДКА   ","CYCLING   ")+game.ArcWait.ToString("0.0")+L(" с"," s"):
                 L("ГОТОВ   /   20 м","READY   /   20 m"),14,game.ArcWait>0?Muted:Mint);
            Rect(579,y,201*(1-game.ArcWait/Combat.ArcDelay),3,game.ArcWait>0?Yellow:Mint);
        }
        bool available=!game.Calls.Seated&&!game.Calls.Single;
        bool inYard=available&&game.YardNumber>0&&game.YardNumber<=game.Yards.Length;
        bool action=!game.Tools.InHand&&!game.BeltGrenades.Active&&available&&(!game.Scoped||game.Front.Hold>0)&&!string.IsNullOrEmpty(game.Front.Hint);
        if(inYard)FieldMeters.Yard(shapes,labels,game);
        if(action)
        {
            int y=inYard?-300:-245;
            Rect(-330,y,660,inYard?39:54,Panel);Text(-307,y+(inYard?13:21),game.Front.Hint,18,Yellow);
            Rect(-330,y,660*game.Front.Hold,5,Mint);
        }
        if(!duel&&game.Front.Site!=null&&home.East)
        {
            int y=inYard&&action?-347:-305;
            Rect(-230,y,460,43,Panel);
            Text(-210,y+16,L("СБОРКА ЗАВОДА   ","ASSEMBLY   ")+game.Front.Assembly.ToString("0%"),17,Mint);
            Rect(-230,y,460*game.Front.Assembly,4,Mint);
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
