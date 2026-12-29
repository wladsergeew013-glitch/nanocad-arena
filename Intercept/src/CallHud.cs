namespace CadDustLab;
internal static class CallHud
{
    internal static int Hit(V pt,bool dominion)
    {
        int row=(dominion?368:281)-276;
        if(Math.Abs(pt.X)<9||Math.Abs(pt.X)>468)return 0;
        int column=pt.X<0?1:2;
        if(pt.Y>=row&&pt.Y<=row+190)return column;
        if(pt.Y>=row-207&&pt.Y<=row-17)return column+(dominion?2:4);
        return dominion&&pt.Y>=row-414&&pt.Y<=row-224?column+4:0;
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
            int top=dominion?368:281,bottom=dominion?-388:-275;
            int hot=Hit(p.Pointer,dominion);
            R(-499,bottom,998,top-bottom,0x081521);
            R(-499,top-5,998,5,mint);
            T(-465,top-57,L("ПОЛЕВАЯ ПОДДЕРЖКА","FIELD SUPPORT"),30,white);
            T(264,top-54,L("СЕРИЯ   /   ","STREAK   /   ")+p.Run,21,mint);
            for(int slot=1;slot<=6;slot++)
            {
                if(!dominion&&slot is 3 or 4)continue;
                bool single=slot==1,med=slot==3,drop=slot is 3 or 4,air=slot>=5;
                int required=slot switch{1=>3,2=>5,3=>2,4=>4,5=>7,_=>9};
                bool ready=(p.Tickets&(1<<(slot-1)))!=0;
                bool active=ready,hover=hot==slot;
                int x=slot%2==1?-468:9,y=top-276-(air&&dominion?414:drop||air?207:0);
                int ink=active?mint:ready?gold:0xA3B5C9;
                R(x,y,459,190,hover?ink:steel);
                R(x+2,y+2,455,186,hover?0x243E53:0x132537);
                R(x+19,y+133,37,37,active?mint:steel);
                T(x+31,y+142,slot.ToString(),20,active?navy:white);
                T(x+73,y+139,slot switch{1=>dominion?L("ЛЕДОКОЛ","ICEBREAKER"):"RIFT",2=>dominion?L("СТАНЦИЯ","STATION"):L("АВТОТУРЕЛЬ","SENTRY"),
                    3=>L("АПТЕЧКА","MEDKIT"),4=>L("БОЕЗАПАС","AMMUNITION"),
                    5=>L("НАЛЁТ","AREA STRIKE"),_=>L("ПРОХОД","STRAFING RUN")},24,white);
                int symbol=slot switch{1=>0xFF9B6B,2=>0x70D5FF,3=>0xFF7667,_=>gold};
                int cx=x+405,cy=y+144;
                if(air)StrikeScreen.Symbol(list,new V(cx,cy,0),slot==6,symbol);
                else if(drop)MapIcons.Supplies(list,new V(cx,cy,0),22,med,symbol);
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
                    3=>L("+50 здоровья за применение","+50 health per use"),4=>L("+2 магазина в резерв","+2 magazines in reserve"),
                    5=>L("Удар по площади   ·   радиус 7 м","Area strike   ·   7 m radius"),
                    _=>L("Полоса шириной 7 м","Strike along a 7 m lane")},19,white);
                T(x+20,y+63,air?L("На карте    /    3,6 с на отход","On map    /    3.6 s warning"):drop?L("4 заряда    /    60 секунд","4 charges    /    60 seconds"):
                    single?L("Любая броня    /    ПКМ   Захват","Any suit    /    RMB   Lock"):dominion?L("E    Занять    /    90 зарядов","E    Man    /    90 charges"):L("90 зарядов    /    50 секунд","90 charges    /    50 seconds"),16,0xB6CDDF);
                string status=!ready?p.Run>=required?L("ИСПОЛЬЗОВАНО","USED"):L("НУЖНА СЕРИЯ    ","STREAK NEEDED    ")+required:
                    hover?L("ВЫБРАТЬ","SELECT"):L("ГОТОВО","READY");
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
            int supportY=g.Weapon.Shape=="flare"?-254:(g.Modules&Module.Arc)!=0?g.ArcMode?-241:-261:-308;
            int goal=dominion&&p.Run<2?2:p.Run<3?3:dominion&&p.Run<4?4:p.Run<5?5:p.Run<7?7:9;
            int ready=System.Numerics.BitOperations.PopCount((uint)p.Tickets);
            int color=ready>0?mint:0xA6BED0;
            R(438,supportY,328,40,navy);
            R(444,supportY+6,30,28,color);T(454,supportY+12,"Q",17,navy);
            T(483,supportY+13,L("ГОТОВО  ","READY  ")+ready,16,color);
            T(700,supportY+13,p.Run+" / "+goal,16,gold);
            for(int i=0;i<goal;i++)R(601+10*i,supportY+15,7,10,i<p.Run?gold:steel);
            return;
        }
        if(p.Gunport is {} port)
        {
            int edge=dominion?gold:mint;
            int shield=p.Integrity<100?0xFF815D:edge;
            R(417,-418,350,146,navy);R(417,-275,350,4,edge);
            T(436,-311,L("ОГНЕВАЯ ЯЧЕЙКА ","GUNPORT ")+(char)('A'+port.Sector),19,edge);
            T(667,-311,p.Integrity+" HP",17,shield);
            R(436,-334,310,8,steel);R(436,-334,310d*p.Integrity/Combat.PortHull,8,shield);
            T(436,-365,L("Мышь  Наведение    ЛКМ  Огонь","Mouse  Aim    LMB  Fire"),17,white);
            T(436,-399,L("E  Выйти","E  Release"),17,white);
            T(598,-399,L("Авто после выхода","Auto on release"),15,edge);
            // The ticks follow the gun's real limits. The lower bar shows the
            // common recovery of the automatic and manned firing modes.
            void Tick(double x,double y,double w,double h,int color)
            {R(x-1,y-1,w+2,h+2,navy);R(x,y,w,h,color);}
            if(port.Recovery>.61)
            {
                double d=32+48*(1-port.Recovery);
                Tick(-d-13,-2,13,4,edge);Tick(d,-2,13,4,edge);
                Tick(-2,d,4,9,edge);
            }
            Tick(-84,-88,168,2,steel);Tick(103,-56,2,112,steel);
            for(int i=-2;i<=2;i++)
            {
                Tick(-1+41*i,-90,2,i==0?9:6,white);
                Tick(101,27*i-1,i==0?9:6,2,white);
            }
            Tick(-2+port.Bearing*82,-93,4,12,Math.Abs(port.Bearing)>.98?0xFF815D:edge);
            Tick(98,-2+port.Elevation*54,12,4,Math.Abs(port.Elevation)>.98?0xFF815D:edge);
            Tick(-25,-39,50,4,steel);
            R(-25,-39,50*(1-port.Recovery),4,port.Recovery>0?white:edge);
            return;
        }
        int c=p.Single?gold:mint;
        if(p.Single)
        {
            if(p.Optic.Raise>0)
            {
                TubeHud.Draw(list,labels,g);
                return;
            }
            ViewModels.DrawLauncher(list,g);
            if(p.Discard>0)return;
        }
        else WorldArt.MountedView(list,g);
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
        T(496,-355,p.Single?dominion?L("ЛЕДОКОЛ  /  1","ICEBREAKER  /  1"):"RIFT  /  1":L("СТАНЦИЯ   ","STATION   ")+p.Left,21,c);
        T(496,-394,p.Single?L("ПКМ  Прицел    Q  Убрать","RMB  Sight    Q  Stow"):L("E   Покинуть","E   Release"),17,white);
    }
}
