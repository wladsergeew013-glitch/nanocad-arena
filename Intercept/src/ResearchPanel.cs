namespace CadDustLab;

internal static partial class CommandScreen
{
    // Columns correspond to the laboratory tier, including the two vehicle
    // side branches and the extra infantry capacity opened by Logistics.
    private const int StudyWidth=267,StudyHeight=57;
    private static int Row(int i)=>i switch
    {
        <6=>i/3,18 or 19 or 20=>2,6 or 7 or 8=>3,Tech.FactoryReserve or Tech.Autopilot or Tech.Guidance=>4,
        9 or 10 or 11=>5,12 or 13 or 14=>6,15 or 16 or 17=>7,_=>8
    };
    private static V Node(int i)=>new(-628+298*(Tech.LabTier(i)-1),198-69*Row(i),0);
    internal static int NodeAt(V p)
    {
        for(int i=0;i<Tech.Count;i++)
        {
            V d=p-Node(i);
            if(d.X>=0&&d.X<StudyWidth&&d.Y>=0&&d.Y<StudyHeight)return i;
        }
        return -1;
    }
    internal static bool ConfirmStudy(V p)=>p.X>=316&&p.X<741&&p.Y>=-331&&p.Y< -264;
    internal static bool LabButton(V p)=>p.X>=316&&p.X<741&&p.Y>=-231&&p.Y< -179;
    // Each auxiliary button is a navigation link, never a transaction.
    internal static int StudyLink(int i,V p,bool east)
    {
        if(i<0||i>=Tech.Count||p.X<316||p.X>=741)return -1;
        if(p.Y>=-87&&p.Y< -48)return i==Tech.Autopilot&&east?-1:Tech.Previous(i);
        if(p.Y< -158||p.Y>=-119)return -1;
        int n=p.X<523?0:p.X>=534?1:2;
        for(int j=0;j<Tech.Count;j++)
            if(Tech.Previous(j)==i&&(!east||j!=Tech.Autopilot)&&n--==0)return j;
        return -1;
    }

    private static void DrawResearch(CombatSnapshot g,List<ScreenPolygon> shapes,List<ScreenLabel> labels,string[] desc)
    {
        var h=g.Economy.Home;var ptr=g.Front.Pointer;
        int active=Math.Clamp(g.Field.Topic,0,Tech.Count-1);
        int link=StudyLink(active,ptr,h.East),hover=NodeAt(ptr);
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double ht,int c)=>PortHud.Box(shapes,x,y,w,ht,c);
        void T(double x,double y,string text,double size,int c)=>labels.Add(new(new(x,y,90),text,size,c));
        string Topic(int id)=>Tech.Topic(id,h.East,g.Language);
        string[] group={L("Защита","Defense"),L("Арсенал","Arsenal"),L("Пехота","Infantry"),
            L("Техника","Vehicles"),L("Системы","Systems"),L("Редуты","Outposts"),
            L("Энергия","Power"),L("Ремонт","Repair"),L("Поддержка","Support")};
        int[] tint={0x75B8FF,0xF9A56F,0x79D6E4,0xFBC46A,0xFBC46A,0xFF917E,0x81C8FA,0x72DFB6,0xFFDB71};
        int Prev(int i)=>i==Tech.Autopilot&&h.East?-1:Tech.Previous(i);
        bool Known(int i)=>Tech.Has(h.Mask,i)||i==Tech.Autopilot&&h.East;
        bool Lab(int i)=>h.Campus.Lab>=Tech.LabTier(i);
        bool Open(int i)=>Lab(i)&&Tech.Eligible(h.Mask,i);
        int Tone(int i)=>Known(i)?cold:!Open(i)?soft:h.Science<Tech.Price(i)?blue:gold;
        bool Route(int id)
        {
            for(int j=active;j>=0;j=Prev(j))if(j==id)return true;
            return false;
        }
        int count=0;
        Span<int> totals=stackalloc int[9],known=stackalloc int[9];
        totals.Clear();known.Clear();
        for(int i=0;i<Tech.Count;i++)
        {
            totals[Row(i)]++;
            if(Known(i)){count++;known[Row(i)]++;}
        }
        R(-772,265,1017,35,card);
        T(-757,275,L("ОТКРЫТО ","KNOWN ")+count+"/"+Tech.Count,15,cold);
        for(int rank=1;rank<=3;rank++)
        {
            int x=-628+298*(rank-1);
            bool ready=h.Campus.Lab>=rank;
            int color=ready?cold:soft;
            for(int n=0;n<3;n++)R(x+9+n*9,276,6,6+n*4,n<rank?color:0x364D60);
            T(x+50,274,L("Лаборатория ","Laboratory ")+Rig.Roman(rank),17,ready?ink:soft);
            Glyph(shapes,ready?DeskGlyph.Ready:DeskGlyph.Locked,x+242,282,color,9);
        }
        for(int row=0;row<group.Length;row++)
        {
            int y=198-row*69;
            int c=tint[row];
            if(row==Row(active))R(-772,y,130,StudyHeight,card);
            R(-772,y+8,3,41,c);
            T(-757,y+28,group[row],17,row==Row(active)?ink:0xBFD3E0);
            for(int n=0;n<totals[row];n++)R(-756+n*23,y+12,18,4,n<known[row]?cold:0x314B5E);
        }
        void RightArrow(double x,double y,int c)
            =>shapes.Add(new(new[]{new V(x-8,y+5,0),new V(x,y,0),new V(x-8,y-5,0)},c));
        for(int i=0;i<Tech.Count;i++)
        {
            int source=Prev(i);
            if(source<0)continue;
            var a=Node(source);var b=Node(i);
            int c=Known(source)?cold:Route(i)||i==hover?gold:0x395265;
            if(a.Y==b.Y)
            {
                R(a.X+StudyWidth,b.Y+27,23,2,c);
                RightArrow(b.X-3,b.Y+28,c);
            }
            else if(a.X==b.X)
            {
                R(a.X+24,a.Y-9,2,10,c);
                shapes.Add(new(new[]{a+new V(20,-5,0),a+new V(30,-5,0),a+new V(25,-11,0)},c));
            }
            else
            {
                double x=a.X+StudyWidth+9;
                R(x,b.Y+27,2,a.Y-b.Y+2,c);R(x,b.Y+27,b.X-x-8,2,c);
                RightArrow(b.X-3,b.Y+28,c);
            }
        }
        for(int i=0;i<Tech.Count;i++)
        {
            var p=Node(i);
            bool owned=Known(i),opened=Open(i),chosen=i==active,over=i==hover||i==link;
            int text=owned||opened||chosen?ink:0xB5C9D8;
            int dark=chosen?0x234760:over?0x224055:owned?0x103036:opened?card:0x0F202E;
            int glyph=owned?cold:chosen||opened?tint[Row(i)]:0x6E899F;
            if(chosen||over)R(p.X-2,p.Y-2,StudyWidth+4,StudyHeight+4,chosen?cold:0x678DA3);
            else if(Route(i))R(p.X-1,p.Y-1,StudyWidth+2,StudyHeight+2,owned?0x367B74:0x9E8351);
            R(p.X,p.Y,StudyWidth,StudyHeight,dark);
            StudyBadge(shapes,i,p+new V(28,29,0),glyph,opened||owned||chosen?ink:0x92A9B8);
            string title=Topic(i);
            T(p.X+57,p.Y+31,title,Math.Min(18.5,265d/title.Length),text);
            if(i<9||i is Tech.FactoryReserve or Tech.Guidance or Tech.ContactFuse)
            {
                R(p.X+58,p.Y+7,21,18,0x253C4C);
                T(p.X+64,p.Y+9,i==Tech.FactoryReserve?"R":i==Tech.Guidance?"U":i==Tech.ContactFuse?"G":(i+1).ToString(),14,soft);
            }
            int x=i<9||i is Tech.FactoryReserve or Tech.Guidance or Tech.ContactFuse?88:57;
            string state=owned?i==Tech.Autopilot&&h.East?L("Встроен","Native"):L("Изучено","Researched"):
                !Lab(i)?L("Нужна лаб. ","Need lab ")+Rig.Roman(Tech.LabTier(i)):
                !opened?L("Закрыто","Locked"):h.Science<Tech.Price(i)?L("Копим ОИ","Need RP"):L("Доступно","Available");
            T(p.X+x,p.Y+9,state,14,Tone(i));
            if(owned)Glyph(shapes,DeskGlyph.Ready,p.X+242,p.Y+27,cold,10);
            else
            {
                if(!opened)Glyph(shapes,DeskGlyph.Locked,p.X+245,p.Y+41,soft,8);
                Resources.Icon(shapes,Resources.Science,p.X+211,p.Y+16,8,opened?blue:soft);
                V d=ptr-p;
                labels.Add(new(new(p.X+226,p.Y+8,90),Tech.Price(i).ToString(),16,opened?ink:soft)
                    {Tooltip=d.X>=197&&d.X<267&&d.Y>=0&&d.Y<29?Resources.CostDetail(g,Resources.Science,Tech.Price(i)):null});
            }
        }
        int cost=Tech.Price(active),tone=Tone(active),parent=Prev(active);
        bool done=Known(active),enabled=!done&&Open(active)&&h.Science>=cost;
        string headline=done?L("Изучено","Researched"):enabled?L("Доступно","Available"):
            !Lab(active)?L("Нужна лаборатория","Lab required"):!Tech.Eligible(h.Mask,active)?
            L("Нужна технология","Study required"):L("Не хватает ОИ","Need more RP");
        R(270,-363,502,663,card);R(270,295,502,5,tint[Row(active)]);
        T(310,261,group[Row(active)].ToUpperInvariant(),17,tint[Row(active)]);
        T(733-headline.Length*10,261,headline,16,tone);
        T(310,214,Topic(active),31,ink);
        R(309,69,429,130,0x0B1C2A);
        for(int i=1;i<16;i++)R(309+27*i,69,1,130,0x142C3C);
        for(int i=1;i<5;i++)R(309,69+26*i,429,1,0x142C3C);
        foreach(int s in new[]{-1,1})
        {
            double x=s<0?315:732;
            R(x,78,2,12,tint[Row(active)]);R(x,180,2,12,tint[Row(active)]);
            R(s<0?x:x-10,78,12,2,tint[Row(active)]);R(s<0?x:x-10,190,12,2,tint[Row(active)]);
        }
        shapes.AddRange(WorldArt.Specimen(active,h.East));
        string effect=active switch{
            Tech.ContactFuse=>L("Осколочная граната взрывается","Frag detonates on contact"),
            Tech.Guidance=>h.East?L("Наведение ракет RIFT","RIFT missile guidance"):L("Наведение ракет «Ледокола»","ICEBREAKER missile guidance"),
            Tech.FactoryReserve=>L("Машина бесплатно через 90 с","One free vehicle after 90 s"),
            Tech.Autopilot=>h.East?L("Машины автономны изначально","Vehicles are autonomous by default"):
                L("Машинам больше не нужен пилот","Vehicles no longer need pilots"),
            Tech.InfluenceI or Tech.InfluenceII=>L($"Штаб приносит ещё {Tech.IncomeStep} ВЛ за 5 с",$"HQ earns {Tech.IncomeStep} extra INF per 5 s"),
            4=>L("Второй слот оружия и ","Second weapon slot and ")+Topic(4),
            5=>L("Третий слот оружия и ","Third weapon slot and ")+Topic(5),
            _=>desc[active]};
        int amount=Combat.HeadquartersIncome(g.BotCount,h.Mask);
        string extra=active switch{
            0=>L("Укрепляет ядро","Reinforces the core"),
            1=>L("Броня машин II и тяжёлая пехота","Vehicle armour II and heavy infantry"),
            2=>L("Броня всей техники III","All vehicle armour III"),
            3=>L("Подкрепления за влияние","Reinforcements cost influence"),
            4=>L("Снайперы и вторая граната у стрелков","Marksmen and a second rifleman grenade"),
            5=>L("Новое оружие снайперов","Upgrades marksman loadouts"),
            6=>L("Доступ к заводскому резерву","Opens the factory reserve branch"),
            7=>L("Орудия +20% урона   ·   6 мест на земле","Guns +20% damage   ·   6 ground slots"),
            8=>L("Урон +40%   ·   10 мест на земле, 4 в небе","Damage +40%   ·   10 ground, 4 air slots"),
            9=>L("Против пехоты   ·   10,8 → 13,6 м","Infantry targets   ·   10.8 → 13.6 m"),
            10=>L("Защита захваченных точек","Protects controlled flags"),
            11=>L("Между выстрелами   0,46 → 0,33 с","Shot interval   0.46 → 0.33 s"),
            12=>L("Действует на все генераторы","Applies to all generators"),
            13=>L("Бонус точек начисляется отдельно","Sector income is added separately"),
            14=>L("Работает и без генераторов","Works without generators"),
            15=>L("Рядом с союзной точкой","At allied control points"),
            16=>L("Быстрее у завода и ремонт на точках","Faster factory and flag repairs"),
            17=>L("Вне боя при активном щите","Out of combat with shield online"),
            18=>L("+2 места на земле и +2 в воздухе","+2 ground and +2 air slots"),
            19 or 20=>L("Новые места пополняются за влияние","New units still cost influence"),
            Tech.Autopilot=>h.East?L("Уже действует для Коллектива","Native to the Collective"):
                L("Пилоты вернутся в отряд","Pilots return to the squad"),
            Tech.ContactFuse=>L("при попадании в бойца или технику врага","with enemy troops or vehicles"),
            Tech.Guidance=>L("ПКМ   Держите цель в прицеле 0,68 с","RMB   Keep target in sight for 0.68 s"),
            Tech.FactoryReserve=>L("Повтор через 90 с   ·   E у завода","Replacement in 90 s   ·   E at factory"),
            _=>L("Штаб  ","HQ  ")+amount+(done?"":" → "+(amount+Tech.IncomeStep))+L(" ВЛ / 5 с"," INF / 5 s")};
        T(311,35,effect,Math.Min(20,674d/effect.Length),ink);
        T(311,6,extra,Math.Min(16,665d/extra.Length),0xBBD5E4);
        R(310,-12,429,2,raised);
        T(316,-37,L("Условия","Requires"),15,soft);
        if(parent>=0)
        {
            R(316,-87,425,39,link==parent?0x30506A:raised);
            Glyph(shapes,Known(parent)?DeskGlyph.Ready:DeskGlyph.Locked,335,-68,Known(parent)?cold:gold,8);
            T(357,-76,Topic(parent),17,ink);T(711,-75,"←",19,cold);
        }
        else T(316,-75,active==Tech.Autopilot?L("Встроено","Built in"):L("Начальная технология","Starting technology"),17,cold);
        int next=0;
        for(int j=0;j<Tech.Count;j++)
        {
            if(Prev(j)!=active)continue;
            int x=next++==0?316:534;
            R(x,-158,207,39,link==j?0x30506A:raised);
            T(x+11,-146,"→",17,cold);
            var title=Topic(j);
            T(x+36,-146,title,Math.Min(16,252d/title.Length),Known(j)?cold:ink);
        }
        if(next>0)T(316,-108,L("Открывает","Unlocks"),15,soft);
        else T(316,-131,L("Завершает ветку","End of branch"),16,soft);
        R(316,-231,425,52,LabButton(ptr)?0x2F5167:raised);
        int accent=Lab(active)||done?cold:hot;
        TabIcon(shapes,345,-205,Desk.HQ,accent);
        T(375,-213,active==Tech.Autopilot&&h.East?L("Встроено","Built in"):
            L($"Лаб. {h.Campus.Lab}   Требуется {Tech.LabTier(active)}",$"Lab {Tech.LabTier(active)} required   Have {h.Campus.Lab}"),16,accent);
        T(602,-213,L("В штаб   J","To HQ   J"),16,ink);
        R(316,-331,425,67,enabled?(ConfirmStudy(ptr)?ink:cold):raised);
        int button=enabled?bg:done?cold:soft;
        Glyph(shapes,done?DeskGlyph.Ready:enabled?DeskGlyph.Gear:DeskGlyph.Locked,346,-298,button);
        T(376,-305,done?L("Изучено","Researched"):L("Изучить","Research"),22,button);
        if(!done)
        {
            Resources.Icon(shapes,Resources.Science,548,-297,12,button);
            T(572,-306,cost.ToString(),21,button);T(657,-305,"ENTER",16,button);
        }
        string stock=L("Запас  ","Stored  ")+h.Science+L(" ОИ"," RP");
        T(316,-355,stock,15,blue);
        if(!done)T(533,-355,(h.Science<cost?L("Не хватает  ","Missing  "):L("Останется  ","Remaining  "))+
            Math.Abs(h.Science-cost)+L(" ОИ"," RP"),15,h.Science<cost?gold:cold);
        if(g.Notice.Length==0)
            T(-742,-435,L("ЛКМ    Подробнее      1–9    Выбор      R    Заводской резерв      U    Захват цели      Enter    Изучить",
                "LMB    Inspect      1–9    Select      R    Factory reserve      U    Target lock      Enter    Research"),16,soft);
    }
}
