namespace CadDustLab;
internal static partial class CommandScreen
{
    private static void DistanceScale(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels)
    {
        var view=g.Field.View;
        int meters=view.Level switch{0=>20,1=>10,2=>8,3=>5,_=>4};
        double length=meters*36*view.Scale;
        PortHud.Box(shapes,-59-length,223,length,2,soft);
        PortHud.Box(shapes,-59-length,223,2,6,soft);
        PortHud.Box(shapes,-61,223,2,6,soft);
        labels.Add(new(new V(-50,218,90),meters+g.Language.Pick(" м"," m"),14,soft));
    }
    private static string OutputHint(CombatSnapshot g)
    {
        var p=g.Front.Pointer;
        int side=g.PlayerTeam==Team.CT?-1:1;
        string L(string a,string b)=>g.Language.Pick(a,b);
        bool inMap=g.Field.View.Inside(p);
        int hit=!g.Field.View.Expanded&&!inMap&&!g.Field.Direct&&!g.Dead&&g.Field.Build==0?PanelHit(p,side<0)-Region:MarginFlag(g.Field.View,p);
        var view=g.Field.View;
        foreach(var s in g.Sectors)
        {
            if(hit!=s.Id&&!(inMap&&(view.Plot(s.Center)-p).Length<=Math.Max(16,Sector.Radius*view.Scale)))continue;
            bool paid=s.Secure&&s.Owner==side;
            string header=s.Name+L("   "+Adviser.Callsigns[s.Id],"")+"   /   "+ControlText(s,g);
            string rate="+"+s.IncomeValue(s.Owner==side||g.Seen(s.Center))+L(" ВЛ за 5 с"," INF in 5 s");
            return header+(paid?L("    Доход   ","    Income   "):L("    За удержание   ","    Hold for   "))+rate+
                L("    +0,15 ОИ/с с лабораторией    −0,5 с до высадки","    +0.15 RP/s with lab    −0.5 s deployment");
        }
        if(!inMap)return "";
        for(int i=0;i<g.Yards.Length;i++)
        {
            var yard=g.Yards[i];
            if((view.Plot(yard.Point)-p).Length>Math.Max(17,Combat.YardRadius*view.Scale))continue;
            string mark="M"+(i+1)+"    ";
            if(yard.Cooldown>0)return mark+L("Экстрактор разрушен. Захват через ","Extractor destroyed. Capture in ")+
                Math.Ceiling(yard.Cooldown)+L(" с"," s");
            if(yard.Waiting)return mark+L("Для монтажа освободите основание в круге","Clear the base inside the ring to build");
            if(yard.Hull<=0)return mark+(yard.Locked?L("Идёт бой за точку","Contested"):
                yard.Wrecked?L("Займите круг на 4 с для восстановления","Hold the ring for 4s to rebuild"):
                L("Займите круг на 4 с для постройки","Hold the ring for 4s to build"))+
                "    +"+Combat.YardYield+L(" металла за 5 с"," scrap per 5s");
            string health=yard.Owner==side||g.Seen(yard.Point)?"    "+yard.Hull+" / "+Combat.ExtractorHull+" HP":"";
            return mark+L("Экстрактор","Extractor")+health+(yard.Disputed?L("    Добыча остановлена","    Mining halted"):
                yard.Owner==side?"    +"+Combat.YardYield+L(" металла за 5 с"," scrap per 5s"):
                L("    Захватите или уничтожьте","    Capture or destroy"));
        }
        return "";
    }
    private static string Inspect(TacticalTerrain terrain,CombatSnapshot g,out int color)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var field=g.Field;var home=g.Economy.Home;var view=field.View;
        var ptr=g.Front.Pointer;var spot=field.Cursor;
        color=soft;
        if(!view.Inside(ptr))return "";
        double best=13;
        ActorView? hovered=null;
        foreach(var a in g.Actors)
        {
            if(a.Fall!=0||a.IsCt!=home.East&&(a.Veil>=.6||!g.Seen(a.Eye)))continue;
            var p=field.UnitIcon(a.Id,a.Eye);
            double distance=(p-ptr).Length;
            if(view.Inside(p)&&distance<best){best=distance;hovered=a;}
        }
        if(hovered is {} b)
        {
            color=Banner.Color(b.IsCt);
            var job=b.Job.Length==0?L("Пехота","Infantry"):b.Job;
            return b.IsCt==home.East
                ?"#"+b.Id+"   "+job+"   /   "+b.Life+" HP"+(b.ProjectPercent>=0?
                    L("   /   Монтаж ","   /   Build ")+b.ProjectPercent+"%":
                    field.Targeting.Action!=0||field.Build!=0||g.Dead&&!field.Direct?"":L("   /   ЛКМ выбрать","   /   LMB select"))
                :L("Противник   /   ","Enemy   /   ")+job;
        }
        foreach(var force in new[]{home,g.Economy.Rival})
        {
            var basePoint=Strongholds.Position(force.East);
            bool core=(view.Plot(Strongholds.Core(force.East))-ptr).Length<=12;
            if(!core&&(view.Plot(basePoint)-ptr).Length>15&&!view.OverBaseTag(ptr,force.East))continue;
            color=Banner.Color(force.East);
            if(!core)return L("Штаб   /   выход пехоты","HQ   /   infantry deployment");
            basePoint=Strongholds.Core(force.East);
            string name=L("Ядро","Core");
            return name+(force.East==home.East||g.Seen(basePoint)?
                $"   /   {force.Integrity} / {force.MaxIntegrity} HP   /   "+L("Башня ","Tower ")+force.Tower+" HP":
                L("   /   Вне обзора","   /   No vision"));
        }
        foreach(var s in g.Sectors)
        {
            if(!g.Seen(s.Center))continue;
            for(int type=2;type>=0;type--)
            {
                int slot=Sector.Slot(s.Id,type);
                if((g.Shelters&(1<<slot))==0||g.FacilityHealth.Length<=slot)continue;
                if((view.Plot(Combat.Facility(s.Id,type))-ptr).Length>10)continue;
                int side=Array.Find(g.Walls,w=>w.Slot==slot).Side;
                color=Banner.Owner(side);
                string name=type==2?L("Снабжение ","Supply "):type==0?L("Бункер ","Bunker "):
                    (g.Improved&(1<<slot))!=0?L("Огневая ячейка ","Gunport "):L("Укрытие ","Cover ");
                if(type==2&&(s.Contested||s.Owner!=side))name=L("Отключено ","Offline ");
                string controls=type==1&&(g.Improved&(1<<slot))!=0&&side==s.Owner&&home.East==(side<0)?
                    L("   /   E с тыла","   /   E at rear"):"";
                return name+s.Name+"   /   "+g.FacilityHealth[slot]+" HP"+controls;
            }
        }
        foreach(var s in g.Sectors)if(s.Contains(spot))
        {
            color=PlanDrawing.SectorColor(s,home.East);
            string status=ControlText(s,g);
            var detail=s.Hull>0&&g.Seen(s.Center)?L("   /   Редут ","   /   Post ")+s.Hull+" HP":"";
            return L("Точка ","Point ")+s.Name+"   /   "+status+detail;
        }
        for(int i=0;i<g.Grid.Length;i++)
        {
            var node=g.Grid[i];
            if((view.Plot(node.Point)-ptr).Length>Math.Max(13,90*view.Scale))continue;
            string name=L("Энергоузел E","Power node E")+(i+1);
            if(!g.Seen(node.Point)&&node.Owner!=(home.East?-1:1))return name+L("   /   Вне обзора","   /   No vision");
            color=node.Owner==0?gold:Banner.Owner(node.Owner);
            if(node.Owner==0)return name+L("   /   Генератор   600 ВЛ","   /   Generator   600 INF");
            if(g.FacilityHealth.Length>Sector.GridStart+i)name+="  /  "+g.FacilityHealth[Sector.GridStart+i]+" HP";
            return name+"   /   LV "+node.Tier+(node.Owner==(home.East?-1:1)?
                "   /   +"+Combat.GeneratorRate(node.Tier,home.Mask).ToString("0.##")+L(" Э/с"," E/s"):L("   /   Враг","   /   Enemy"));
        }
        string hint=terrain.PassageHint(g);
        if(hint.Length>0){color=cold;return hint;}
        string place=terrain.Location(spot,g.Language);
        if(terrain.RoomAt(spot))
        {
            color=cold;
            return (place.Length>0?place:L("Здание","Building"))+L("    /    Отряд    B   Занять окна","    /    Squad    B   Hold windows");
        }
        string fog=g.Seen(spot)?L("Обзор союзников","In sight"):L("Туман войны","No vision");
        double meters=((spot-g.PlayerEye) with{Z=0}).Length/36;
        return (place.Length>0?place+"   /   ":"")+fog+(g.Dead?"":"   /   "+Math.Round(meters)+L(" м"," m"));
    }
    private static string ControlText(Sector s,CombatSnapshot g)
    {
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        if(s.Contested)return L("Спор","Disputed");
        bool local=s.Capturing==(g.Economy.Home.East?-1:1);
        if(s.Capturing!=0&&(local||g.Seen(s.Center)))return local?L("Захват","Taking"):L("Угроза","At risk");
        return s.Owner==0?L("Свободно","Neutral"):s.Owner==(g.Economy.Home.East?-1:1)?L("Ваша","Ours"):L("Враг","Enemy");
    }
}
