namespace CadDustLab;
internal static class CommandScreen
{
    internal static Frame Render(PlanDrawing plan,CombatSnapshot g)
    {
        var shapes=new List<ScreenPolygon>();var labels=new List<ScreenLabel>();var lines=new List<ScreenStroke>();
        const int bg=0x0B1522,card=0x152637,raised=0x21394A,hot=0xFF865F,cold=0x63EFC9,gold=0xFFDD78,ink=0xF5FAFF,soft=0xA7BECF;
        var field=g.Field;var h=g.Economy.Home;
        string L(string ru,string en)=>g.Language.Pick(ru,en);
        void Box(double x,double y,double w,double height,int c)=>PortHud.Box(shapes,x,y,w,height,c);
        void T(double x,double y,string text,double size=19,int c=ink)=>labels.Add(new(new(x,y,90),text,size,c));
        Box(-800,-450,1600,900,bg);
        Box(-774,316,1548,100,card);
        T(-738,365,L("ШТАБ","COMMAND")+"  /  "+g.Language.Side(h.East),29,h.East?cold:hot);
        T(-738,331,L("ПОРТ 17    •    ФЛАГ ","PORT 17    •    FLAG ")+g.Terminal.Key,18,soft);
        T(-66,371,L("ФОНД ОТРЯДА","SQUAD FUNDS"),16,soft);
        T(-66,336,field.Budget.ToString(),30,gold);
        T(219,371,L("ЭНЕРГИЯ","ENERGY"),16,soft);
        T(219,336,$"{h.Power} / 100",27,cold);
        T(492,371,L("ДОХОД / 5 С","INCOME / 5 S"),16,soft);
        T(492,336,field.Owner==(h.East?-1:1)?"+360":"+170",26,gold);
        Box(-774,-337,808,625,card);
        int start=shapes.Count;
        var tmp=new List<ScreenLabel>();var edges=new List<ScreenStroke>();
        plan.AddTo(shapes,tmp,edges);plan.Highlight(shapes,g.Terminal);
        V Transform(V p)=>new(p.X-370,p.Y-82,p.Z);
        V P(V v)=>Transform(plan.Project(v));
        for(int i=start;i<shapes.Count;i++)shapes[i]=shapes[i] with{Points=shapes[i].Points.Select(Transform).ToArray()};
        foreach(var edge in edges)lines.Add(edge with{Points=edge.Points.Select(Transform).ToArray()});
        void Mark(V v,int color,int r){var p=P(v);Box(p.X-r,p.Y-r,2*r,2*r,color);}
        foreach(var a in g.Actors)if(a.Fall==0&&a.IsCt==h.East)Mark(a.Eye,cold,5);
        if(!g.Dead)Mark(g.PlayerEye,ink,8);
        var flag=P(g.Terminal.Center);T(flag.X-8,flag.Y-6,g.Terminal.Key,23);
        if(field.Rally is {} mark)Mark(mark,gold,9);
        if(h.Unit!=0)Mark(h.Position,0x71BAFF,8);
        var cursor=P(field.Cursor);
        Box(cursor.X-16,cursor.Y-1,32,2,ink);Box(cursor.X-1,cursor.Y-16,2,32,ink);
        T(-742,253,L("МЫШЬ / WASD     МЕТКА ОТРЯДА","MOUSE / WASD     SQUAD WAYPOINT"),17,soft);
        T(-742,-308,L("1  На флаг      2 / ЛКМ  К метке","1  Attack flag     2 / LMB  Rally here"),21,cold);
        Box(58,-337,716,625,card);
        T(88,246,L("СТРОИТЕЛЬСТВО И ТЕХНИКА","BUILDINGS AND VEHICLES"),23);
        void Row(int n,string label,string state,int cost)
        {
            int y=185-(n-3)*64;
            Box(82,y-14,665,53,raised);Box(82,y-14,46,53,0x284859);
            T(99,y+5,n.ToString(),21,cold);T(146,y+5,label,19);
            T(407,y+6,state,16,soft);T(663,y+4,cost.ToString(),20,cost<=field.Budget?gold:hot);
        }
        bool ours=field.Owner==(h.East?-1:1);
        Row(3,L("Башня флага","Flag tower"),!ours?L("Нужен свой флаг","Capture first"):field.Tower>0?$"LV {g.Economy.TowerTier}   {field.Tower} HP":field.Rebuild>0?$"{field.Rebuild:0.0} s":L("Строить","Build"),ours&&field.Tower>0?800:1200);
        Row(4,L("Генератор","Generator"),$"LV {h.Generator}   +{h.Generator*2.5:0.#}/s",600);
        Row(5,L("Исследования","Research"),$"LV {h.Research} / 3",900);
        Row(6,L("Оснащение ботов","Squad equipment"),$"LV {h.Gear} / 3",650);
        Row(7,L("Багги","Buggy"),"LV 1   20 E",850);
        Row(8,L("Танк","Tank"),"LV 2   45 E",1350);
        Row(9,L("Летун","Flyer"),"LV 3   65 E",1750);
        T(89,-269,L("Выше уровень штаба — больше улучшений.","Research unlocks upgrades."),17,soft);
        T(89,-303,h.Unit==0?L("Место техники свободно","Vehicle slot free"):$"AUTO   /   {h.Hull} HP",18,cold);
        T(-742,-396,g.Notice,17,gold);T(516,-396,L("C / Esc   Назад","C / Esc   Back"),19);
        return new(shapes,g.PlayerEye,0,0){Labels=labels,Strokes=lines};
    }
}
