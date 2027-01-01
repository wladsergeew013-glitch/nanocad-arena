namespace CadDustLab;

internal static partial class Workbench
{
    private static int CompareX(int pane)=>-750+762*pane;
    private static int PagePitch(int count)=>count==4?184:246;

    internal static (int Pane,int Key) CompareAt(V p,LoadoutComparison pair)
    {
        if(In(p,88,350,181,64))return (pair.Focus,'T');
        if(In(p,282,350,209,64))return (pair.Focus,'J');
        if(In(p,504,350,246,64))return (pair.Focus,27);
        for(int i=0;i<2;i++)
        {
            int x=CompareX(i);
            if(!In(p,x,-357,738,687))continue;
            if(In(p,x+462,268,266,52))return (i,'F');
            var pick=pair.Pick(i);
            int count=pair.Pages(pick.East).Length,step=PagePitch(count);
            for(int j=0;j<count;j++)
                if(In(p,x+4+j*step,209,step-7,47))return (i,'1'+j);
            if(pair.Get(pick) is {} set)
            {
                if(In(p,x,pair.Enlarged?-357:-50,738,pair.Enlarged?505:198))return (i,Drag);
                if(!set.Prism)for(int r=0;r<4;r++)
                    if(set.Items[r].Id!=""&&In(p,x+4+r*184,154,177,49))return (i,Option+r);
            }
            return (i,0);
        }
        return (-1,0);
    }

    private static void DrawComparison(Surface s,LoadoutComparison pair,CombatSnapshot game)
    {
        var lang=game.Language;
        string L(string a,string b)=>lang.Pick(a,b);
        var hit=CompareAt(game.ShopPointer,pair);
        s.Box(-800,-450,1600,900,Bg);
        s.Box(-750,357,7,52,Mint);s.Box(-737,357,5,52,Hot);
        s.T(-706,363,L("СРАВНЕНИЕ","COMPARE"),36);
        s.T(-394,390,L("Только просмотр","Preview only"),17,Mint);
        s.T(-394,359,L("Характеристики без навыков и исследований","Stats exclude skills and research"),17,Muted);
        s.Box(88,350,181,64,hit.Key=='T'?0x275069:0x183448);
        s.T(106,374,"T",17,Mint);s.T(137,373,L("Сброс вида","Reset view"),17);
        s.Box(282,350,209,64,hit.Key=='J'?0x275069:0x183448);
        s.T(302,374,"J",17,Mint);s.T(335,373,pair.Enlarged?L("Показатели","Stats"):L("Крупнее","Enlarge"),18);
        s.Box(504,350,246,64,hit.Key==27?0x275069:0x183448);
        s.T(524,374,"Esc",17,Mint);s.T(583,373,L("К комплектам","Loadouts"),18);

        for(int pane=0;pane<2;pane++)
        {
            int x=CompareX(pane);
            var pick=pair.Pick(pane);
            var set=pair.Get(pick);
            var peer=pair.Get(pair.Pick(1-pane));
            var pages=pair.Pages(pick.East);
            int step=PagePitch(pages.Length);
            bool focus=pair.Focus==pane;
            int hot=hit.Pane==pane?hit.Key:-1,team=pick.East?Mint:Hot;
            s.Box(x,-357,738,687,Panel);
            s.Box(x,328,738,3,focus?Mint:Line);
            s.Box(x+16,277,36,35,focus?Mint:Line);
            s.T(x+27,286,pane==0?"A":"B",18,focus?Bg:Ink);
            if(set!=null)
            {
                Ward(s,x+88,295,Muted);
                s.T(x+119,286,SuitName(set.Suit,lang),19);
                s.T(x+250,301,L("ПРИ ВЫСАДКЕ","DEPLOY WITH"),14,Muted);
                s.T(x+250,273,StartName(set,lang),17);
            }
            else s.T(x+78,286,L("Нет комплекта","No loadout"),18,Muted);
            s.Box(x+462,268,266,52,hot=='F'?0x2A4D62:0x183448);
            s.T(x+478,285,"F",17,focus?Mint:Muted);
            s.T(x+512,285,lang.Faction(pick.East).ToUpperInvariant(),17,team);
            for(int j=0;j<2;j++)
            {
                int px=x+698,sy=299-j*10,d=j==0?1:-1;
                s.Box(px-11,sy,22,2,team);
                s.Stroke(new(px+d*11,sy+1,0),new(px+d*5,sy+1+d*5,0),team,2);
            }
            for(int j=0;j<pages.Length;j++)
            {
                int u=x+4+step*j;
                bool selected=pick.Page==j;
                string tab=j==0?L("История","History"):j==3?L("Выдано","Issued"):L("Избранное ","Favorite ")+(j==1?"A":"B");
                s.Box(u,209,step-7,47,selected?0x23505A:hot=='1'+j?0x203D51:0x0B1926);
                if(selected)s.Box(u,209,step-7,3,Mint);
                s.T(u+14,225,(j+1).ToString(),16,selected?Mint:Muted);
                s.T(u+40,225,tab,16,selected?Ink:pages[j]==null?0x7690A1:Muted);
            }
            if(set==null)
            {
                Ward(s,x+43,114,Muted);
                s.T(x+82,103,L("Здесь пока пусто","Empty slot"),24);
                s.T(x+27,41,L("Выберите другой комплект или смените сторону.","Choose another loadout or switch factions."),18,Muted);
                s.T(x+27,-4,L("Сюда попадают сохранения с этого устройства.","Only loadouts on this device are listed."),17,Muted);
                continue;
            }
            if(set.Prism)
                s.T(x+24,171,L("КЛИНКИ","BLADES")+"     "+Combat.EdgeName(set.Blade,lang),17,Mint);
            else for(int r=0;r<4;r++)
            {
                int u=x+4+r*184;
                bool chosen=r==pick.Row,empty=set.Items[r].Id=="";
                s.Box(u,154,177,49,chosen?0x244155:hot==Option+r?0x1B3546:Panel);
                s.Box(u+9,164,29,29,chosen?Mint:Line);
                s.T(u+18,171,InfantryPreset.Key(r).ToString(),16,chosen?Bg:empty?Muted:Ink);
                s.T(u+48,171,empty?L("Пусто","Empty"):Armory.Name(set.Items[r].Gun,set.East),16,
                    empty?0x7791A3:chosen?Ink:Muted);
            }
            int bottom=pair.Enlarged?-357:-50;
            s.Box(x,bottom,738,148-bottom,0x0B1A28);
            for(int a=0;a<15;a++)
                for(int y=123;y>bottom;y-=49)s.Box(x+25+a*49,y,2,2,Line);
            int rimColor=pair.Dragging||hot==Drag?Mint:0x42657B;
            for(int j=0;j<4;j++)
            {
                int u=x+(j%2==0?1:735),y=j<2?145:bottom+1;
                s.Box(u-(j%2)*18,y,20,2,rimColor);s.Box(u,y-(j<2?18:0),2,20,rimColor);
            }
            DisplayFit(s,set,pick.Row,pair.Angle,pair.Tilt,x+369,(148+bottom)/2,true,pane,pair.Enlarged);
            if(pair.Enlarged)continue;
            DrawCompareStats(s,x,set,pick.Row,peer,pair.Pick(1-pane).Row,lang,pane);
        }
        s.T(-749,-405,L("← →  Сторона экрана","← →  Select pane"),16,Muted);
        s.T(-495,-405,L("1–4  Комплект","1–4  Loadout"),16,Muted);
        s.T(-282,-405,L("F  Фракция","F  Faction"),16,Muted);
        s.T(-96,-405,L("↑ ↓  Оружие","↑ ↓  Weapon"),16,Muted);
        s.T(107,-405,L("ЛКМ  Вращать обе модели","LMB  Rotate both models"),16,Muted);
        if(!pair.Enlarged&&pair.Get(pair.Left) is {} aSet&&pair.Get(pair.Right) is {} bSet&&aSet.Prism==bSet.Prism)
            s.T(469,-405,L("B − A  Разница","B − A  Difference"),16,Mint);
    }

    // All values use base parameters and fitted parts, independent of the
    // observer's research, proficiency, stance and current weapon.
    private readonly record struct ComparisonStats(double Capacity,double Reload,double Kick,double Spread)
    {
        internal static ComparisonStats For(Fitting fit)
        {
            var w=fit.Gun;
            var h=WeaponHandling.Profile(w);
            var m=fit.Parts;
            return new(Mounts.Capacity(w,m),w.Reload*Mounts.Reload(m),
                h.Kick*Mounts.Impulse(m),h.BaseSpread*1000*Mounts.Scatter(m));
        }
    }

    private static void DrawCompareStats(Surface s,int x,InfantryPreset set,int row,InfantryPreset? peer,int otherRow,UiLanguage lang,int pane)
    {
        string L(string a,string b)=>lang.Pick(a,b);
        bool paired=peer!=null&&set.Prism==peer.Prism;
        s.Box(x,-149,738,94,0x142A3A);
        void Metric(int i,string title,double value,double other,double max,string suffix="",bool higher=false)
        {
            int u=x+17+184*i;
            if(i!=0)s.Box(u-17,-133,1,63,Line);
            string N(double n)=>n.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
            double diff=Math.Round(Math.Round(value,2)-Math.Round(other,2),2);
            int c=!paired||diff==0?Ink:(diff>0)==higher?Mint:Hot;
            s.T(u,-83,title,16,Muted);
            s.T(u,-119,N(value)+suffix,20,c);
            if(paired&&pane==1&&diff!=0)
            {
                string delta=(diff>0?"+":"")+N(diff);
                s.T(u+151-delta.Length*9.5,-117,delta,15,c);
            }
            double top=Math.Max(max,Math.Max(value,other));
            s.Box(u,-136,150,4,Line);
            s.Box(u,-136,150*value/top,4,c==Ink?0x7298AF:c);
            if(paired&&diff!=0)s.Box(u+149*other/top,-139,2,10,Ink);
        }
        if(set.Prism)
        {
            var a=Combat.EdgeStats(set.Blade);
            var b=paired?Combat.EdgeStats(peer!.Blade):a;
            Metric(0,L("Урон","Damage"),a.Power,b.Power,150,"",true);
            Metric(1,L("Дистанция","Reach"),a.Reach/36d,b.Reach/36d,5,L(" м"," m"),true);
            Metric(2,L("Интервал","Interval"),a.Delay,b.Delay,1,L(" с"," s"));
            Metric(3,L("Маскировка","Cloak"),6,6,6,L(" с"," s"),true);
            s.T(x+19,-199,L("Оружие","Weapon"),16,Muted);
            s.T(x+233,-199,Combat.EdgeName(set.Blade,lang),18,Mint);
            s.T(x+19,-246,L("Класс","Class"),16,Muted);
            s.T(x+233,-246,L("Инфильтратор","Infiltrator"),18);
            s.T(x+19,-317,L("Клинки занимают обе руки. Сменных модулей нет.","Blades occupy both hands. No interchangeable parts."),17,Muted);
            return;
        }
        var fit=set.Items[row];
        var alt=paired?peer!.Items[otherRow]:fit;
        var current=ComparisonStats.For(fit);
        var other=ComparisonStats.For(alt);
        Metric(0,L("Ёмкость","Capacity"),current.Capacity,other.Capacity,60,"",true);
        Metric(1,L("Перезарядка","Reload"),current.Reload,other.Reload,4,L(" с"," s"));
        Metric(2,L("Отдача","Kick"),current.Kick,other.Kick,2.6,"°");
        Metric(3,L("Разброс, мрад","Spread, mrad"),current.Spread,other.Spread,10);
        for(Socket slot=Socket.Optic;slot<=Socket.Finish;slot++)
        {
            int y=-178-(int)slot*33;
            if(slot!=Socket.Optic)s.Box(x+17,y+25,704,1,Line);
            string Label(Fitting f,bool east)
            {
                if(slot!=Socket.Perks)return Name(f.Gun,slot,f.Parts&Mounts.Mask(slot),f.Finish,east,lang);
                var perks=Mounts.Options(f.Gun,slot).Where(p=>(f.Parts&p)!=0).Select(p=>Name(f.Gun,slot,p,0,east,lang));
                return string.Join("  /  ",perks.DefaultIfEmpty(L("Нет","None")));
            }
            string part=Label(fit,set.East);
            bool changed=paired&&part!=Label(alt,peer!.East);
            s.T(x+19,y,SlotName(slot,lang),16,Muted);
            if(changed)s.Box(x+196,y+5,7,7,Gold);
            if(slot==Socket.Finish)s.Box(x+224,y,16,16,KitArt.Color(fit.Gun,fit.Finish));
            s.T(x+(slot==Socket.Finish?255:224),y,part,17,changed?Gold:Ink);
        }
    }
}
