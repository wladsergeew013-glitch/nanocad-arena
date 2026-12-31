namespace CadDustLab;

internal static class AidHud
{
    private const int Ink=0x0A1825,Quiet=0xA6BFD1,White=0xF5FAFF,Mint=0x63E8CF,Amber=0xFFCE73,Red=0xFF8668;
    private static int Color(AidView a)=>a.Stage switch
    {
        CareStage.Treating=>Mint,CareStage.Coming=>0x87D7FF,CareStage.Deploy=>Quiet,
        _=>a.Seconds<3?Red:Amber
    };
    private static string Status(AidView a,bool east,UiLanguage lang)
    {
        string L(string ru,string en)=>lang.Pick(ru,en);
        string who=a.Helper>0?"  #"+a.Helper.ToString("00"):"";
        return a.Stage switch
        {
            CareStage.Coming=>(east?L("МЕХАНИК В ПУТИ","MECHANIC EN ROUTE"):L("МЕДИК В ПУТИ","MEDIC EN ROUTE"))+who,
            CareStage.Treating=>(east?L("ИДЁТ РЕМОНТ","REBOOTING"):L("ОКАЗЫВАЮТ ПОМОЩЬ","RECEIVING AID"))+who,
            CareStage.Waiting=>east?L("ВОЗМОЖЕН РЕМОНТ","REPAIR POSSIBLE"):L("МОЖНО ПОДНЯТЬ","AWAITING AID"),
            _=>L("ТОЛЬКО ВЫСАДКА","DEPLOY ONLY")
        };
    }
    internal static string Hint(CombatSnapshot g)
    {
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        var a=g.Support.Self;
        if(a.Stage==CareStage.Deploy)
            return a.Loss switch
            {
                LossKind.Cabin=>L("Экипаж потерян","Crew lost"),
                LossKind.Transferred=>L("Сторона изменена","Side changed"),
                LossKind.Ordinary=>L("Время помощи истекло","Aid window closed"),
                _=>L("Невозможно восстановить","Cannot recover here")
            };
        if(g.Rescue is {Medic:>0} link)
            return g.Language.BotName(g.PlayerTeam==Team.CT,link.Medic)+"   ·   "+link.Metres+L(" м"," m");
        if(g.Rescue.Called)return g.PlayerTeam==Team.CT?L("Нет свободных механиков","No mechanic available"):L("Нет свободных медиков","No medic available");
        if(a.Stage==CareStage.Treating)return L("Готово   ","Progress   ")+a.Progress.ToString("0%");
        if(g.Support.Patient>0)return L("Удерживай E   /   2 с","Hold E   /   2 s");
        if(a.Stage==CareStage.Coming)return L("Союзник идёт к тебе","Ally approaching");
        return a.Seconds<2?L("Готовься к высадке","Prepare to deploy"):L("Ждём союзника","Waiting for an ally");
    }
    internal static void Card(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game,bool map)
    {
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        var s=game.Support;
        var a=s.Self;
        if(a.Stage==CareStage.None)return;
        bool east=game.PlayerTeam==Team.CT;
        int accent=Color(a);
        void R(double x,double y,double w,double h,int color)=>PortHud.Box(list,x,y,w,h,color);
        void T(double x,double y,string str,double size,int color)=>labels.Add(new(new(x,y,90),str,size,color));
        string state=Status(a,east,game.Language);
        if(map)
        {
            bool canAsk=a.Open&&!game.Rescue.Called&&a.Stage==CareStage.Waiting;
            bool hover=canAsk&&CommandScreen.RescueAt(game.Front.Pointer);
            R(386,-296,351,65,hover?0x2F5167:Ink);
            if(a.Open)MapIcons.Care(list,new(414,-262,0),16,east,canAsk?Mint:accent);
            int x=a.Open?443:404;
            if(canAsk)state=east?L("Позвать механика","Call mechanic"):L("Позвать медика","Call medic");
            else if(a.Stage==CareStage.Coming)state=east?L("Механик в пути","Mechanic en route"):L("Медик в пути","Medic en route");
            else if(a.Open&&game.Rescue.Called&&a.Stage==CareStage.Waiting)
                state=east?L("Ищем механика","Finding a mechanic"):L("Ищем медика","Finding a medic");
            T(x,-256,state,17,canAsk?Mint:accent);
            T(x,-281,canAsk?L("Помощь на месте","Revive in the field"):Hint(game),16,White);
            if(a.Progress>0)R(386,-296,351*a.Progress,4,accent);
            return;
        }
        const int left=-332;
        R(left,-389,664,123,Ink);
        R(left,-389,5,123,accent);
        R(75,-367,2,80,0x263F51);
        if(a.Open)
        {
            var p=new V(-282,-322,0);
            MapIcons.Care(list,p,17,east,accent);
            if(game.Rescue is {Medic:>0} link)
            {
                V dir=new(Math.Sin(link.Bearing),Math.Cos(link.Bearing),0);
                V wing=new(dir.Y*8,-dir.X*8,0);
                list.Add(new(new[]{p+dir*37,p+dir*24+wing,p+dir*24-wing},accent));
            }
            if(a.Stage!=CareStage.Treating)
            {
                R(left,-258,664,40,Ink);
                string call=game.Rescue.Called?L("СИГНАЛ ПРИНЯТ","SIGNAL RECEIVED"):east?L("Q   ПОЗВАТЬ МЕХАНИКА","Q   CALL MECHANIC"):L("Q   ПОЗВАТЬ МЕДИКА","Q   CALL MEDIC");
                T(left+23,-245,game.Rescue.Called&&game.Rescue.Medic==0?L("ИЩЕМ СОЮЗНИКА","FINDING AN ALLY"):call,17,Mint);
                T(98,-245,L("Мышь   Осмотр","Mouse   Look"),16,Quiet);
            }
        }
        int start=a.Open?-239:-301;
        T(start,-311,state,21,accent);
        T(start,-345,Hint(game),18,White);
        T(102,-311,L("M    КАРТА","M    MAP"),21,White);
        T(102,-345,s.Respawn>0?L("Высадка   ","Deploy   ")+s.Respawn.ToString("0.0")+L(" с"," s"):
            L("Высадка доступна","Ready to deploy"),18,Mint);
        R(left+18,-378,628,4,0x284456);
        double bar=a.Progress>0?a.Progress:Math.Clamp(1-s.Respawn/10,0,1);
        if(bar>0)R(left+18,-378,628*bar,4,accent);
    }
    internal static void OnMap(List<ScreenPolygon> list,List<ScreenLabel> labels,ActorView actor,V pixel,bool mini)
    {
        var a=actor.Aid;
        if(!a.Open)return;
        int color=Color(a);
        double r=mini?7:13;
        if(actor.Id==0&&!mini)MapIcons.Signal(list,pixel,r,Mint,10-a.Seconds);
        MapIcons.Care(list,pixel,r,actor.IsCt,color);
        string t=((int)Math.Ceiling(a.Seconds)).ToString();
        double w=(mini?8:10)*t.Length+6;
        double x=pixel.X+r-2,y=pixel.Y-(mini?8:10);
        PortHud.Box(list,x,y,w,mini?17:21,Ink);
        labels.Add(new(new(x+3,y+4,90),t,mini?13:15,color));
        if(a.Progress>0)PortHud.Box(list,pixel.X-r,pixel.Y-r-3,(2*r+w)*a.Progress,3,Mint);
    }
    internal static void InWorld(Scene scene,CombatSnapshot g,V eye,V forward,V right,V up,double focal,
        List<ScreenPolygon> list,List<ScreenLabel> labels)
    {
        if(g.Bomb.Enabled||g.Dead||g.Paused||g.Score||g.Menu>=0||g.Scoped||g.Drive.Active||g.Calls.Open||g.Calls.Seated)return;
        foreach(var actor in g.Actors)
        {
            if(!actor.Aid.Open||actor.IsCt!=(g.PlayerTeam==Team.CT))continue;
            var target=actor.Eye-new V(0,0,25);
            var delta=target-eye;
            double z=delta.Dot(forward);
            if(z<23||z>690)continue;
            double x=delta.Dot(right)*focal/z,y=delta.Dot(up)*focal/z;
            if(Math.Abs(x)>690||y< -260||y>(Math.Abs(x)>346?100:230)||scene.Trace(eye,target)<.999)continue;
            if(Math.Abs(x)<100&&Math.Abs(y)<60)y=69;
            var pos=new V(x-18,y,0);
            int color=Color(actor.Aid);
            PortHud.Box(list,x-39,y-18,86,36,Ink);
            MapIcons.Care(list,pos,14,actor.IsCt,color);
            labels.Add(new(new(x+1,y-6,90),actor.Aid.Seconds.ToString("0.0"),16,color));
            if(actor.Aid.Progress>0)PortHud.Box(list,x-39,y-18,86*actor.Aid.Progress,3,Mint);
        }
    }
}
