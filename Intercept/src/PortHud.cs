namespace CadDustLab;

internal static class PortHud
{
    private const int Ink = 0xF5F7F9, Muted = 0xB5C9D8, Coral = 0xFF885F, Mint = 0x64EACD;
    private const int Panel = 0x101C2B, Raised = 0x1C3043, Yellow = 0xFFE480;

    private static void Box(List<ScreenPolygon> shapes, double x, double y, double w, double h, int color)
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
        Text(-599,216,L("ПОРТ 17    /    КОНТРОЛЬ","PORT 17    /    CONTROL"),20,Mint);
        Text(-708,110,L("ПЕРЕХВАТ","INTERCEPT"),72);
        Text(-702,54,L("Удерживай терминал 12 секунд.","Hold the terminal for 12 seconds."),24);
        Text(-702,14,L("Соперник в зоне останавливает отсчёт.","A rival in the zone stops the clock."),21,Muted);
        Text(-702,-27,L("Или выведи из игры всю команду соперника.","Or eliminate the opposing squad."),21,Muted);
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
        Rect(-288,341,195*site.West/TerminalState.Target,5,Coral);
        Rect(93,341,195*site.East/TerminalState.Target,5,Mint);
        Text(-265,381,game.Language.Side(false),21,Coral);
        Text(-135,372,game.TWins.ToString(),33,Coral);
        Text(-50,373,$"{seconds/60:00}:{seconds%60:00}",27);
        Text(107,372,game.CtWins.ToString(),33,Mint);
        Text(158,381,game.Language.Side(true),21,Mint);
        for (int i=0;i<left;i++) Rect(-264+18*i,357,13,6,Coral);
        for (int i=0;i<right;i++) Rect(160+18*i,357,13,6,Mint);
        Rect(-234,287,468,49,Panel);
        string status=site.Occupancy switch
        {
            Occupancy.Contested => L("СПОРНАЯ ЗОНА","CONTESTED"),
            Occupancy.West => L("ИСКРА","SPARK"),
            Occupancy.East => L("ПРИЛИВ","TIDE"),
            _ => L("СВОБОДЕН","OPEN")
        };
        Rect(-234,287,49,49,Yellow);
        Text(-218,301,site.Key,25,Panel);
        Text(-170,304,status,19);
        Text(59,304,$"{site.West:0.0}",18,Coral);
        Text(124,304,"/",18,Muted);
        Text(148,304,$"{site.East:0.0}",18,Mint);
        if (!game.Dead)
        {
            if(game.DamagePulse>0)
            {
                double thickness=game.DamagePulse*18;
                Rect(-800,-450,thickness,900,0xF35D48);
                Rect(800-thickness,-450,thickness,900,0xF35D48);
            }
            if(!game.Scoped && game.RoundResult.Length==0)
            {
                V delta=site.Center-game.PlayerEye;
                double angle=Math.Atan2(delta.X,delta.Y)-game.PlayerYaw;
                double dx=Math.Sin(angle),dy=Math.Cos(angle);
                if(!site.Contains(game.PlayerEye))
                {
                    V tip=new(dx*116,dy*116,0);
                    V tail=new(dx*99,dy*99,0);
                    V wing=new(dy*9,-dx*9,0);
                    shapes.Add(new(new[] {tip,tail+wing,tail-wing},Yellow));
                }
                else
                {
                    Rect(-101,243,202,37,Panel);
                    Text(-83,255,L("ВЫ В ЗОНЕ ","IN ZONE ")+site.Key,18,Yellow);
                }
            }
            Rect(-766,-391,304,76,Panel);
            Rect(-748,-364,10,31,Mint);
            Rect(-758,-354,30,10,Mint);
            Text(-706,-362,game.Health.ToString(),32,game.Health<30?Coral:Ink);
            Text(-603,-359,L("ЩИТ","ARM"),17,Muted);
            Text(-545,-362,game.Armor.ToString(),25);
            Rect(-750,-381,271,6,Raised);
            Rect(-750,-381,271*game.Health/100.0,6,game.Health<30?Coral:Mint);
            Rect(488,-391,278,76,Panel);
            Text(502,-347,game.Weapon.Name,17,Muted);
            Text(502,-374,$"{game.Money} "+L("КР","CR"),16,Yellow);
            Text(633,-363,game.Weapon.Shape=="knife"?"—":game.Ammo.ToString("00"),30,game.Ammo<6?Coral:Ink);
            Text(695,-359,$"/ {game.Reserve}",16,Muted);
            if(game.Reload>0)Rect(488,-391,278*game.Reload,5,Yellow);
            if(game.Notice.Length>0&&game.Freeze<=0&&game.RoundResult.Length==0)
            {
                Rect(-385,-381,770,44,Panel);
                Text(-365,-367,game.Notice,17);
            }
        }
        for(int i=0;i<game.Feed.Length;i++)
        {
            Rect(402,381-i*37,364,33,Panel);
            Text(416,392-i*37,game.Feed[i],16,Muted);
        }
        if(game.Freeze>0)
        {
            Rect(-298,-221,596,90,Panel);
            Text(-274,-165,L($"ТЕРМИНАЛ {site.Key}    /    {game.Freeze:0.0} С",$"TERMINAL {site.Key}    /    {game.Freeze:0.0} S"),24,Yellow);
            Text(-274,-198,L("B  Магазин     B + 9  Комплект     H  Настройки","B  Shop     B + 9  Field kit     H  Settings"),18);
            Rect(-298,-221,596*game.Freeze/Combat.WarmupDuration,4,Mint);
        }
        if(game.RoundResult.Length>0)
        {
            Rect(-312,127,624,113,Panel);
            Rect(-312,127,6,113,Yellow);
            Text(-282,190,game.RoundResult,29);
            string reason=site.Complete?L("Терминал захвачен","Terminal secured"):
                left==0||right==0?L("Команда выбыла","Squad eliminated"):L("Время вышло","Time limit");
            Text(-282,150,game.MatchComplete?L("F5   Новый матч","F5   New match"):reason,20,Muted);
        }
    }
}
