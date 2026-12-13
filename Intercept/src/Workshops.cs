namespace CadDustLab;
public sealed partial class PlanDrawing
{
    internal Frame Workshops(CombatSnapshot g)
    {
        const int amber=0xFFBE6A,ice=0x89D7FF,white=0xF4FCFF,faint=0xA4BAD0,mint=0x60F6D4;
        var art=new List<ScreenPolygon>(144);
        var text=new List<ScreenLabel>(24);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void Box(double x,double y,double w,double h,int c)=>PortHud.Box(art,x,y,w,h,c);
        void T(double x,double y,string caption,double height,int c=white)=>text.Add(new(new V(x,y,90),caption,height,c));
        V Zoom(V p)=>new(p.X*1.35-198,(p.Y-65)*1.35-15,0);
        V At(V p)=>Zoom(Project(p));
        void Marker(V p,V d,int color,double r)
        {
            V side=new(-d.Y,d.X,0);
            art.Add(new(new[]{p+d*r,p-d*(r*.69)+side*r*.68,p-d*r*.39,p-d*(r*.69)-side*r*.68},color));
        }
        Box(-800,-450,1600,900,0x08131F);
        Box(-740,-375,1080,728,0x0F2031);
        foreach(var tile in shapes)art.Add(new(tile.Points.Select(Zoom).ToArray(),tile.Color));
        bool ct=g.PlayerTeam==Team.CT;
        var bomb=g.Bomb;
        int blue=ct?mint:amber;
        T(-738,380,L("ЛИТЕЙНАЯ","FOUNDRY"),34);
        T(-411,383,g.TeamTitle(ct),24,blue);
        T(368,383,L("РАУНД  ","ROUND  ")+g.Round+" / "+bomb.Limit,21,faint);
        T(-735,-426,L("M    ВЕРНУТЬСЯ В БОЙ","M    RETURN TO MATCH"),18);
        T(360,-425,L("МАТЧ ИДЁТ","MATCH IN PROGRESS"),17,amber);
        for(int i=0;i<2;i++)
        {
            var p=At(BombSite.Area(i).Center);
            int color=bomb.Site==i?0xFF7F70:i==0?amber:ice;
            var badge=p+new V(-76,i==0?-34:36,0);
            DraftGeometry.AddLine(art,badge,p,color,1.5);
            MapIcons.Signal(art,p,16,color,0);
            Square(art,badge,17,color);
            T(badge.X-7,badge.Y-10,BombSite.Key(i),21,0x08131F);
        }
        void Tag(double x,double y,string caption,int color,int height=15)
        {
            var at=At(new V(x,y,0));
            T(at.X-caption.Length*height*.3,at.Y-height*.47,caption,height,color);
        }
        Tag(1140,322,L("ТЕПЛООБМЕННИК","EXCHANGER"),faint);
        Tag(1400,1490,L("СОРТИРОВКА","SORTING"),faint,13);
        Tag(1536,-365,L("МОСТ","BRIDGE"),amber,13);
        Tag(3050,1080,L("БАЗА","BASE"),mint,13);
        Tag(-1350,1170,L("СТАРТ","START"),amber,13);
        Tag(1450,-1770,L("ЦЕХ    +1","HALL    +1"),amber);
        Tag(1536,3100,L("СКЛАД    0","DEPOT    0"),ice);
        foreach(int x in new[]{-144,2832})Marker(At(new V(x,-366,0)),new V(0,-1,0),white,13);
        foreach(var bot in g.Actors)
            if(bot.IsCt==ct&&bot.Fall<=0)
                Marker(At(bot.Eye),new V(Math.Sin(bot.Heading),Math.Cos(bot.Heading),0),blue,9);
        foreach(var sight in bomb.Sightings)MapIcons.Contact(art,At(sight.Position),sight,g.Time,10);
        if(!g.Dead)
        {
            var pos=At(g.PlayerEye);
            var heading=new V(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
            Marker(pos,heading,0x08131F,17);Marker(pos,heading,white,13);
        }
        if(bomb.Marker is {} charge)MapIcons.Charge(art,At(charge),bomb.State,g.Time,1.28);
        Box(360,-375,386,728,0x112234);
        Box(360,346,386,7,blue);
        T(388,293,L("ЗАДАЧА","OBJECTIVE"),18,blue);
        T(388,244,bomb.Site>=0?(ct?L("Обезвредить","Defuse"):L("Удержать","Hold"))+" "+BombSite.Key(bomb.Site):
            ct?L("Защитить A и B","Defend A and B"):L("Заложить на A или B","Plant at A or B"),24);
        T(388,199,bomb.Site>=0?L("Осталось ","Time left ")+((int)Math.Ceiling(g.Remaining)).ToString()+L(" с"," s"):
            ct?bomb.Report(g.Language):
            bomb.Carrier==0?L("Бомба у вас","You carry the bomb"):
            bomb.Carrier<0?L("Бомба на земле","Dropped bomb"):L("Носитель   Т ","Carrier   T ")+bomb.Carrier.ToString("00"),17,faint);
        Box(388,161,330,2,0x2F4558);
        T(388,102,L("A    ГОРЯЧИЙ ЦЕХ","A    CASTING HALL"),21,amber);
        T(388,66,L("Наверх по лестницам","Up the stairs"),17,faint);
        T(388,3,L("B    СКЛАД","B    DEPOT"),21,ice);
        T(388,-33,L("Нижний уровень","Lower level"),17,faint);
        T(388,-100,L("СМЕНА ПОЗИЦИИ","ROTATION"),19,mint);
        T(388,-140,L("Через базу или запад","Via base or west lane"),17,faint);
        Box(388,-182,330,2,0x2F4558);
        Marker(new V(398,-224,0),new V(0,1,0),white,10);T(429,-232,L("Вы","You"),18);
        Marker(new V(398,-269,0),new V(0,1,0),blue,9);T(429,-277,L("Союзники","Allies"),18);
        MapIcons.Contact(art,new V(398,-313,0),new(default,0,true),0,9);T(429,-321,L("Враг","Enemy"),18);
        MapIcons.Contact(art,new V(398,-351,0),new(default,0,false),0,9);T(429,-358,L("Был здесь","Last seen"),16,faint);
        MapIcons.Charge(art,new V(559,-232,0),ChargeState.Carried,g.Time,.82);T(601,-232,L("Бомба","Bomb"),17);
        MapIcons.Charge(art,new V(559,-277,0),ChargeState.Dropped,g.Time,.82);T(601,-277,L("На земле","Dropped"),16,mint);
        MapIcons.Charge(art,new V(559,-321,0),ChargeState.Planted,g.Time,.82);T(601,-321,L("Активна","Planted"),16,0xFF9276);
        MapIcons.Charge(art,new V(559,-358,0),ChargeState.LastSeen,g.Time,.82);T(601,-358,L("След","Trace"),16,faint);
        return new(art,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
