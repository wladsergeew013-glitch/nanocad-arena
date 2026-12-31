namespace CadDustLab;

internal static partial class Suits
{
    internal static int CareerHit(V p)
    {
        if(p.Y>=-213&&p.Y<246)
            for(int i=0;i<4;i++)if(p.X>=-740+i*374&&p.X<-386+i*374)return '1'+i;
        if(p.Y>=-419&&p.Y<-350)
        {
            if(p.X>=-740&&p.X<-500)return '0';
            if(p.X>=310&&p.X<736)return 13;
        }
        return 0;
    }

    internal static void DrawService(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot g)
    {
        const int baseColor=0x091725,line=0x253D50,ink=0xEFF8FF,soft=0xA7BECF,mint=0x68F0D8,gold=0xFFCA72;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string text,int height,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        var v=g.Career;
        bool east=g.PlayerTeam==Team.CT;
        int accent=east?mint:0xFF934D;
        list.Add(new ScreenPolygon(new V[]{new(-800,-450,0),new(800,-450,0),new(800,450,0),new(-800,450,0)},0x040D17){Opacity=123});
        R(-462,-316,924,632,baseColor);
        R(-462,206,924,110,0x132A3D);
        R(-462,206,6,110,accent);
        int lead=east?g.CtWins-g.TWins:g.TWins-g.CtWins;
        string outcome=lead>0?L("ПОБЕДА","VICTORY"):L("ПОРАЖЕНИЕ","DEFEAT");
        T(-427,275,lead==0?g.RoundResult:outcome+"   /   "+g.RoundResult,16,lead>0?mint:soft);
        T(-427,227,L("Итоги боя","After action"),33);
        T(55,275,L("ЛИЧНЫЙ ОПЫТ","CAREER XP"),15,soft);
        T(55,230,v.Score.Total+" XP",25,gold);
        T(270,275,L("ЗА БОЙ","EARNED"),15,soft);
        T(270,230,"+"+v.Gained.Total,26,mint);
        string[] names={L("Штурмовик","Assault"),L("Медик","Medic"),L("Инженер","Engineer"),L("Пилот","Pilot")};
        string[] events={L("Бой и захват","Kills and captures"),L("Подъём бойцов","Revives"),
            L("Стройка и мины","Builds and mines"),L("Бой на технике","Vehicle kills")};
        int[] art={4,15,16,8};
        T(-193,162,L("ДЕЙСТВИЯ","ACTIONS"),15,soft);
        T(58,162,L("ДО УРОВНЯ","NEXT TIER"),15,soft);
        T(308,162,L("ЗА БОЙ","EARNED"),15,soft);
        for(int i=0;i<4;i++)
        {
            var role=(CareerRole)(i+1);
            int y=106-58*i,n=v.Score.Get(role),rank=ServiceXP.Rank(n);
            int gain=v.Gained.Get(role);
            int tone=role==v.Active?accent:soft;
            CommandScreen.StudyBadge(list,art[i],new(-407,y+10,0),tone,baseColor);
            T(-370,y,names[i],20,role==v.Active?accent:ink);
            T(-193,y,events[i],17,soft);
            T(58,y,rank==3?"MAX":(ServiceXP.Target(rank)-n)+" XP",17);
            T(308,y,"+"+gain+" XP",18,gain>0?mint:soft);
            R(-428,y-22,850,1,line);
        }
        if(v.BestModel is {} id)
        {
            T(-426,-136,L("Опыт оружия","Weapon XP"),17,soft);
            T(-193,-136,Armory.Name(Combat.Kits[id],east),19);
            T(308,-136,"+"+v.BestGain+" XP",18,mint);
        }
        else T(-426,-136,L("Устранение из личного оружия даёт модели 35 XP","Each personal weapon kill awards the model 35 XP"),18,soft);
        int total=v.Score.Total;
        T(-426,-190,total<300?L("До открытия оружия    ","Next weapon unlock    ")+((total<100?100:300)-total)+" XP":
            L("Открыты модели за 35 и 60 XP матча","35 and 60 match XP models unlocked"),17,gold);
        R(-462,-316,924,90,0x112536);
        T(-426,-279,v.SaveFailed?L("Профиль не сохранён","Profile not saved"):
            L("В бою    B → 8 → 9    Специализации","In battle    B → 8 → 9    Specializations"),18,v.SaveFailed?gold:soft);
        T(168,-280,L("F5    Новый матч","F5    New match"),22,mint);
    }

    private static void DrawCareer(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot g)
    {
        const int bg=0x081521,slate=0x122637,line=0x253D50,ink=0xEFF8FF,soft=0xA7BECF,
            mint=0x68F0D8,gold=0xFFCA72;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string text,int height=19,int c=ink)=>labels.Add(new(new(x,y,90),text,height,c));
        var v=g.Career;var score=v.Score;
        int hover=CareerHit(g.ShopPointer);
        bool east=g.PlayerTeam==Team.CT;
        string[] names={L("Штурмовик","Assault"),L("Медик","Medic"),L("Инженер","Engineer"),L("Пилот","Pilot")};
        string[] effects={L("Перезарядка","Reload speed"),L("Подъём бойца","Revive speed"),
            L("Строительство","Build speed"),L("Заряд форсажа","Boost recovery")};
        string[] sources={L("Устранение +25   •   Захват +40","Elimination +25   •   Capture +40"),
            L("Поднять союзника +50","Revive an ally +50"),
            L("Стройка +35   •   Разминирование +40","Build +35   •   Disarm +40"),
            L("Устранение из техники +35","Vehicle elimination +35")};
        int[] art={4,15,16,8};
        R(-800,-450,1600,900,bg);
        R(-740,338,6,56,east?mint:0xFF934D);
        T(-710,353,L("Специализации","Specializations"),39);
        T(-737,284,L("Опыт всех четырёх веток сохраняется. Действует один выбранный бонус.",
            "All four roles keep their XP. Only one selected bonus is active."),19,soft);
        T(217,384,L("ЛИЧНЫЙ ОПЫТ","CAREER XP"),15,soft);
        T(217,337,score.Total+" XP",30,gold);
        T(503,384,L("ЗА ЭТОТ БОЙ","THIS MATCH"),15,soft);
        T(503,337,"+"+v.Gained.Total+" XP",30,mint);
        for(int i=0;i<4;i++)
        {
            int x=-740+i*374;
            var role=(CareerRole)(i+1);
            bool active=v.Active==role,focus=v.Focus==role;
            int accent=active?mint:focus?gold:soft;
            int xp=score.Get(role),rank=ServiceXP.Rank(xp);
            int next=ServiceXP.Target(rank);
            R(x,-213,354,459,focus?0x1C3548:hover=='1'+i?0x1A3143:slate);
            R(x,240,354,focus?6:2,accent);
            CommandScreen.StudyBadge(list,art[i],new(x+40,200,0),accent,ink);
            T(x+77,188,names[i],25);
            T(x+315,193,(i+1).ToString(),19,soft);
            R(x+12,32,330,126,0x0B1C2A);
            for(int j=1;j<11;j++)R(x+12+30*j,32,1,126,0x142C3C);
            for(int j=1;j<4;j++)R(x+12,32+31*j,330,1,0x142C3C);
            foreach(var face in WorldArt.Specimen(art[i],east))
                list.Add(new(face.Points.Select(q=>new V(x+177+(q.X-523)*.82,94+(q.Y-134)*.82,0)).ToArray(),face.Color));
            T(x+18,-8,effects[i],20);
            T(x+267,-8,"+"+score.Bonus(role)+"%",21,rank==0?soft:mint);
            T(x+18,-55,xp+" XP",18,accent);
            T(x+209,-55,rank==3?"MAX":L("Ещё ","Next ")+(next-xp)+" XP",16,soft);
            R(x+20,-86,310,6,line);
            if(xp>0)R(x+20,-86,Math.Min(500,xp)*.62,6,accent);
            for(int j=0;j<3;j++)
            {
                int at=ServiceXP.Target(j),tone=xp>=at?mint:soft;
                double left=x+20+at*.62;
                R(left-5,-88,10,10,tone);T(left-20,-121,at.ToString(),15,tone);
            }
            R(x+18,-145,317,1,line);
            T(x+18,-186,active?L("ВЫБРАНО","SELECTED"):L("УРОВЕНЬ ","TIER ")+rank,15,accent);
            T(x+218,-188,"+"+v.Gained.Get(role)+" XP",18,mint);
        }
        int f=(int)v.Focus-1;
        R(-740,-330,1476,95,0x0E202F);
        T(-720,-273,sources[f],18);
        T(-720,-308,L("Уровни ветки дают 5%, 10% и 15% к скорости.","Each tier adds 5% speed, up to 15%."),16,soft);
        R(-60,-312,1,59,line);
        T(-32,-273,L("Доступ к оружию","Weapon access"),18,gold);
        T(-32,-308,score.Access==60?L("Открыты модели за 35 и 60 XP матча","35 and 60 match XP models unlocked"):
            score.Access==35?L("До моделей за 60 XP","Until 60 XP models")+"   •   "+(300-score.Total)+" XP":
            L("До моделей за 35 XP","Until 35 XP models")+"   •   "+(100-score.Total)+" XP",16,soft);
        T(445,-273,L("Мастерская    B → E","Workbench    B → E"),17,mint);
        T(445,-308,L("+35 XP оружия за цель","+35 weapon XP per kill"),16,soft);
        R(-740,-419,240,69,hover=='0'?line:slate);
        T(-719,-394,L("0    К броне","0    Armour"),21);
        T(-462,-393,v.SaveFailed?L("Не удалось сохранить профиль","Cannot save profile"):
            L("1–4   Выбор     •     B   В бой","1–4   Inspect     •     B   Close"),18,v.SaveFailed?gold:soft);
        bool equip=v.Focus!=v.Active;
        R(310,-419,426,69,!equip?slate:hover==13?ink:mint);
        T(333,-394,equip?L("Выбрать","Select"):L("Выбрано","Selected"),21,equip?bg:mint);
        T(600,-391,equip?"ENTER":"✓",18,equip?bg:mint);
    }
}
