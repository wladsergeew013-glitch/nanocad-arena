namespace CadDustLab;

internal static class SquadBoard
{
    private const int Ink=0xEEF6FF,Canvas=0x08131E,Panel=0x102233,Bar=0x233E51,
        Muted=0xADC3D1,Gold=0xFFCE65,Blue=0x80C6FF;
    internal static Frame Draw(CombatSnapshot g,ArenaDefinition arena)
    {
        var shapes=new List<ScreenPolygon>(240);
        var labels=new List<ScreenLabel>(174);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string text,double size=17,int color=Ink)=>
            labels.Add(new(new V(x,y,90),text,size,color));
        R(-800,-450,1600,900,Canvas);
        for(int i=0;i<3;i++)
        {
            double x=-764+i*16;
            shapes.Add(new(new[]{new V(x,358,0),new V(x+16,400,0),new V(x+28,400,0),new V(x+12,358,0)},i==2?Banner.Human:Banner.Machine));
        }
        T(-679,364,L("СОСТАВ КОМАНД","TEAM ROSTERS"),32);
        T(-323,367,arena.Title(g.Language),22,Muted);
        T(328,369,g.Freeze>0?L("ПОДГОТОВКА","WARMUP"):L("ВРЕМЯ МАТЧА","MATCH TIME"),17,Muted);
        T(491,364,g.Freeze>0?Math.Ceiling(g.Freeze)+L(" С"," S"):g.MatchClock(),29,g.Freeze>0?Gold:Ink);
        bool ours=g.Economy.Home.East;
        DrawTeam(false,-768);DrawTeam(true,12);
        var strength=g.Strength(ours);
        T(-746,-399,L("TAB    Закрыть","TAB    Close"),18,Muted);
        int pages=(Math.Max(g.Strength(false).Count,g.Strength(true).Count)+9)/10;
        if(pages>1)T(-472,-399,L("Колесо или Z / Q   ","Wheel or Z / Q   ")+(g.ScorePage+1)+" / "+pages,18,Gold);
        else T(-472,-399,L("В составе учтены игроки и боты","Team size includes players and bots"),18);
        T(60,-399,Next(g,strength),18,strength.Next<0?Muted:Gold);
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=new()};

        void DrawTeam(bool east,int x)
        {
            const int width=756;
            int accent=Banner.Color(east);
            bool local=east==ours;
            var team=g.Strength(east);
            R(x,-345,width,665,Panel);
            R(x,202,width,118,east?0x103036:0x32252A);
            R(x,315,width,5,accent);
            T(x+22,267,g.TeamTitle(east),28,accent);
            T(x+281,270,local?L("ВАШ ОТРЯД","YOUR SQUAD"):L("ПРОТИВНИК","OPPONENT"),16,Muted);
            T(x+506,270,L("СОСТАВ","ROSTER"),16,Muted);
            T(x+612,267,team.Count+" / "+team.Limit,25,accent);
            if(local)
            {
                T(x+22,218,L("Пешком  ","On foot  ")+team.Foot,17);
                T(x+197,218,L("Пилоты  ","Pilots  ")+team.Pilots,17,Blue);
                T(x+363,218,(east?L("Ремонт  ","Repair  "):L("Ранены  ","Wounded  "))+team.Wounded,17,Gold);
                T(x+552,218,L("Высадка  ","Deploy  ")+team.Returning,17,Muted);
            }
            else
            {
                T(x+22,218,L("В строю  ","Active  ")+(team.Foot+team.Pilots),17);
                T(x+197,218,L("Вне строя  ","Out  ")+(team.Returning+team.Wounded),17,Muted);
                if(g.OpponentBonus>0)
                    T(x+380,218,L("Добыча ИИ с точек  +","AI production bonus  +")+g.OpponentBonus+"%",17,Gold);
            }
            R(x,154,width,48,Bar);
            T(x+17,171,L("КТО","ID"),15,Muted);T(x+113,171,L("КЛАСС","CLASS"),15,Muted);
            T(x+249,171,L("МОДЕЛЬ","MODEL"),15,Muted);T(x+423,171,L("СТАТУС","STATUS"),15,Muted);
            T(x+595,171,"XP",15,Gold);T(x+672,171,L("У / С","K / D"),15,Muted);
            int i=0;
            double stride=Math.Min(49,488d/Math.Clamp(team.Count,1,10));
            foreach(var row in g.Scores.Where(r=>r.IsCt==east).OrderByDescending(r=>r.Kills).ThenBy(r=>r.Id).Skip(g.ScorePage*10).Take(10))
            {
                double y=153-(++i)*stride,baseY=y+stride*.5-7;
                bool me=row.Id==g.Viewer;
                R(x+3,y,width-6,stride-2,me?(east?0x174348:0x422D2D):i%2==0?0x142A3D:Panel);
                if(me||row.Joining)R(x+3,y,4,stride-2,me?accent:Gold);
                string id=me?L("Вы","You"):row.Id==0?"P1":row.Class==Specialty.Partner?"P2":"#"+row.Id.ToString("00");
                T(x+17,baseY,id,18,me?accent:row.Dead?Muted:Ink);
                MapIcons.Badge(shapes,new V(x+91,baseY+7,0),11,row.Class);
                T(x+113,baseY,MapIcons.Title(row.Class,g.Language),17,row.Dead?Muted:Ink);
                T(x+249,baseY,row.Kit,Math.Min(16,246d/Math.Max(1,row.Kit.Length)),Muted);
                string status=State(g,row,local,out int color);
                T(x+423,baseY,status,Math.Min(17,250d/Math.Max(1,status.Length)),color);
                T(x+595,baseY,row.Credits.ToString(),16,Gold);
                T(x+672,baseY,row.Kills+"/"+row.Deaths,17);
            }
            if(team.Count<=8)
            {
                double y=145-team.Count*stride;
                for(int seat=team.Count;seat<team.Limit;seat++)
                {
                    int topic=seat==team.Count?team.Next:18;
                    R(x+17,y-36,4,32,Bar);
                    T(x+38,y-28,local?
                        "+1     "+Tech.Topic(topic,east,g.Language)+"   /   "+Tech.Price(topic)+L(" ОИ"," RP"):
                        L("+1     Место для пополнения","+1     Reinforcement slot"),16,Muted);
                    y-=44;
                }
            }
        }
    }

    internal static string Next(CombatSnapshot g,TeamStrength team)
    {
        var lang=g.Language;
        if(g.OpenPositions>0)return lang.Pick("Вакансии   ","Vacancies   ")+g.OpenPositions+lang.Pick("   /   M → J   от 80 ВЛ","   /   M → J   from 80 INF");
        if(team.Next<0)return g.BotCount<3?lang.Pick("Тренировка без пополнений","Practice without reinforcements"):
            lang.Pick("Отряд полностью укомплектован","Squad at full strength");
        int gain=Tech.Places(1<<team.Next,g.MaxBots<=BattleSize.Network);
        return lang.Pick("Места   +","Slots   +")+Math.Min(gain,BattleSize.TeamLimit-team.Limit)+"   /   "+
            Tech.Topic(team.Next,g.Economy.Home.East,lang)+"   "+Tech.Price(team.Next)+lang.Pick(" ОИ"," RP");
    }

    internal static string State(CombatSnapshot g,ScoreRow row,bool friendly,out int color)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        color=Muted;
        if(!friendly&&row.Dead)return L("Вне строя","Out");
        if(row.Status==DutyStatus.Landing)return L("В капсуле","In pod");
        if(row.Status==DutyStatus.Returning)return row.Seconds>0?L("Высадка  ","Deploy  ")+row.Seconds+L(" с"," s"):L("Ожидание","Waiting");
        if(row.Status==DutyStatus.Pilot){color=Blue;return L("Пилот","Pilot");}
        color=Gold;
        if(row.Status==DutyStatus.Wounded)return (row.IsCt?L("Ремонт  ","Repair  "):L("Помощь  ","Help  "))+row.Seconds+L(" с"," s");
        if(friendly&&row.ProjectPercent>=0)return row.ProjectPercent>0?L("Монтаж ","Build ")+row.ProjectPercent+"%":L("К стройке","To site");
        if(friendly&&row.Responding)return row.Job;
        if(friendly&&row.Joining)return L("Пополнение","Reinforcement");
        color=Ink;
        if(friendly&&row.Assignment.Task!=SectorTask.None)
            return row.Assignment.Action(g.Language)+" "+row.Assignment.Label;
        return L("В строю","Active");
    }
}
