namespace CadDustLab;
internal static class CallHud
{
    internal static int Hit(V pt,bool dominion)
    {
        int row=(dominion?281:174)-276;
        if(Math.Abs(pt.X)<9||Math.Abs(pt.X)>468)return 0;
        int column=pt.X<0?1:2;
        if(pt.Y>=row&&pt.Y<=row+190)return column;
        return dominion&&pt.Y>=row-207&&pt.Y<=row-17?column+2:0;
    }
    internal static void Draw(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot g)
    {
        const int navy=0x0B1927,mint=0x67FFDB,gold=0xFFCE74,white=0xECF6FC,steel=0x354A61;
        if(g.Pilot.Suit==3)return;
        var p=g.Calls;
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(int x,int y,string text,int size,int c)=>labels.Add(new(new(x,y,90),text,size,c));
        bool dominion=g.PlayerTeam==Team.T;
        if(g.Projection!=null)
        {
            string target=p.Selection switch{3=>L("АПТЕЧКА","MEDKIT"),4=>L("БОЕЗАПАС","AMMO"),_=>dominion?L("СТАНЦИЯ","STATION"):L("АВТОТУРЕЛЬ","SENTRY")};
            int color=g.ClearPad?mint:0xFF876A;
            R(-390,-274,780,54,navy);R(-390,-274,6,54,color);
            T(-363,-253,target,19,color);
            T(-177,-253,g.ClearPad?L("ЛКМ    Сбросить","Click    Deploy"):p.Problem.Length>0?p.Problem:L("Зона занята","Area blocked"),18,white);
            T(153,-253,L("ПКМ    Отмена","Right    Cancel"),17,0xBBCCDD);
            return;
        }
        if(p.Open)
        {
            int top=dominion?281:174,bottom=dominion?-275:-169;
            int hot=Hit(p.Pointer,dominion);
            R(-499,bottom,998,top-bottom,0x081521);
            R(-499,top-5,998,5,mint);
            T(-465,top-57,L("ПОЛЕВАЯ ПОДДЕРЖКА","FIELD SUPPORT"),30,white);
            T(264,top-54,L("СЕРИЯ   /   ","STREAK   /   ")+p.Run,21,mint);
            for(int slot=1;slot<=(dominion?4:2);slot++)
            {
                bool single=slot==1,med=slot==3,drop=slot>=3;
                int required=slot switch{1=>3,2=>5,3=>2,_=>4};
                bool ready=(p.Tickets&(1<<(slot-1)))!=0,heavy=single&&g.Pilot.Suit!=2;
                bool active=ready&&!heavy,hover=hot==slot;
                int x=slot%2==1?-468:9,y=top-276-(drop?207:0);
                int ink=active?mint:ready?gold:0xA3B5C9;
                R(x,y,459,190,hover?ink:steel);
                R(x+2,y+2,455,186,hover?0x243E53:0x132537);
                R(x+19,y+133,37,37,active?mint:steel);
                T(x+31,y+142,slot.ToString(),20,active?navy:white);
                T(x+73,y+139,slot switch{1=>L("ЛЕДОКОЛ","ICEBREAKER"),2=>dominion?L("СТАНЦИЯ","STATION"):L("АВТОТУРЕЛЬ","SENTRY"),
                    3=>L("АПТЕЧКА","MEDKIT"),_=>L("БОЕЗАПАС","AMMUNITION")},24,white);
                int symbol=slot switch{1=>0xFF9B6B,2=>0x70D5FF,3=>0xFF7667,_=>gold};
                int cx=x+405,cy=y+144;
                if(drop)MapIcons.Supplies(list,new V(cx,cy,0),22,med,symbol);
                else
                {
                    R(cx-28,cy-27,56,55,navy);
                    if(single)
                    {
                        for(int j=0;j<3;j++)
                            list.Add(new(new V[]{new(cx-17+j*12,cy-13,0),new(cx-8+j*12,cy,0),new(cx-17+j*12,cy+13,0),new(cx-10+j*12,cy+13,0),new(cx-1+j*12,cy,0),new(cx-10+j*12,cy-13,0)},symbol));
                    }
                    else
                    {
                        if(!dominion)
                        {
                            R(cx-17,cy+18,34,3,symbol);
                            R(cx-23,cy+11,4,8,symbol);
                            R(cx+18,cy+11,4,8,symbol);
                        }
                        R(cx-19,cy-16,38,5,symbol);R(cx-7,cy-11,14,10,symbol);
                        R(cx-16,cy+1,23,13,symbol);R(cx+7,cy+6,15,4,symbol);
                    }
                }
                T(x+20,y+94,slot switch{1=>L("Один заряд против техники","Single vehicle breaker"),
                    2=>dominion?L("Защита спереди    /    360 HP","Front shield    /    360 HP"):L("Автономная    /    360 HP","Autonomous    /    360 HP"),
                    3=>L("+50 здоровья за применение","+50 health per use"),_=>L("+2 магазина в резерв","+2 magazines in reserve")},19,white);
                T(x+20,y+63,drop?L("4 заряда    /    60 секунд","4 charges    /    60 seconds"):
                    single?L("Нужен тяжёлый костюм","Requires heavy suit"):dominion?L("E    Занять    /    90 зарядов","E    Man    /    90 charges"):L("90 зарядов    /    50 секунд","90 charges    /    50 seconds"),16,0xB6CDDF);
                string status=!ready?p.Run>=required?L("ИСПОЛЬЗОВАНО","USED"):L("НУЖНА СЕРИЯ    ","STREAK NEEDED    ")+required:
                    heavy?L("НУЖЕН КОСТЮМ 3","NEEDS SUIT 3"):hover?L("ВЫБРАТЬ","SELECT"):L("ГОТОВО","READY");
                T(x+20,y+21,status,17,ink);
                for(int j=0;j<required;j++)R(x+411-(required-j-1)*21,y+25,16,8,p.Run>j?ink:steel);
            }
            T(-465,bottom+25,L("Q    Закрыть","Q    Back"),17,white);
            T(-175,bottom+25,L("Без затрат штаба    /    Серия до гибели","No HQ cost    /    Streak resets on death"),17,0xADC2D3);
            Shop.Pointer(list,p.Pointer);
            return;
        }
        if(!p.Seated&&!p.Single)
        {
            if(g.Scoped||g.Freeze>0||g.MatchComplete)return;
            R(488,-208,278,34,navy);
            T(502,-198,L("Q  ПОДДЕРЖКА    ","Q  SUPPORT     ")+p.Run+(p.Tickets!=0?L("   ГОТОВО","   READY"):dominion&&p.Run<2?" / 2":p.Run<3?" / 3":dominion&&p.Run<4?" / 4":p.Run<5?" / 5":""),16,p.Tickets==0?white:gold);
            return;
        }
        // The two bonus types have their own distinct cockpit silhouettes.
        int c=p.Single?gold:mint;
        void Panel(int dir,int color,params int[] pts)
        {
            var a=new V[pts.Length/2];for(int j=0;j<a.Length;j++)a[j]=new(dir*pts[2*j],pts[j*2+1],0);
            list.Add(new(a,color));
        }
        foreach(int sign in p.Single?new[]{1}:new[]{-1,1})
        {
            int w=p.Single?123:59;
            Panel(sign,0x182535,91,-63,98+w,-63,435+w,-450,220,-450);
            Panel(sign,0x485F70,91,-63,123,-68,345,-450,220,-450);
            Panel(sign,0x708997,91,-63,109,-61,255,-450,220,-450);
            Panel(sign,navy,126,-119,121+w,-122,491+w,-450,251,-450);
            Panel(sign,c,126,-119,121+w,-122,137+w,-137,133,-134);
            Panel(sign,0x3B5166,148,-157,157+w,-158,462+w,-450,283,-450);
            for(int j=0;j<4;j++)Panel(sign,navy,193+j*10,-185-j*19,240+j*11,-186-j*19,248+j*11,-199-j*19,201+j*10,-198-j*19);
        }
        if(!p.Single)
        {
            int shield=p.Integrity<100?0xFF815D:mint;
            R(482,-313,296,74,navy);
            T(496,-270,L("ЛОБОВАЯ ЗАЩИТА","FRONT SHIELD"),16,white);
            T(684,-270,p.Integrity+" HP",16,shield);
            R(496,-298,268,9,steel);
            R(496,-298,268d*p.Integrity/Emplacement.Strength,9,shield);
        }
        R(482,-417,296,106,navy);R(482,-314,296,4,c);
        T(496,-355,p.Single?L("ЛЕДОКОЛ  /  1","ICEBREAKER  /  1"):L("СТАНЦИЯ   ","STATION   ")+p.Left,21,c);
        T(496,-394,p.Single?L("Q   Отменить","Q   Cancel"):L("E   Покинуть","E   Release"),17,white);
    }
}
