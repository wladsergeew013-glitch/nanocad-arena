namespace CadDustLab;
internal static class CallHud
{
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
            string target=p.Selection switch{1=>CallRules.Name(1,!dominion,g.Language).ToUpperInvariant(),3=>L("АПТЕЧКА","MEDKIT"),4=>L("БОЕЗАПАС","AMMO"),_=>dominion?L("СТАНЦИЯ","STATION"):L("АВТОТУРЕЛЬ","SENTRY")};
            int color=g.ClearPad?mint:0xFF876A;
            R(-390,-274,780,54,navy);R(-390,-274,6,54,color);
            T(-363,-253,target,18,color);
            T(-177,-253,g.ClearPad?L("ЛКМ   ","LMB   ")+CallRules.Price(p.Selection)+L(" ВЛ"," INF"):p.Problem.Length>0?p.Problem:L("Зона занята","Area blocked"),18,white);
            T(153,-253,L("ПКМ    Отмена","Right    Cancel"),17,0xBBCCDD);
            return;
        }
        if(p.Open){SupportPanel.Draw(list,labels,g);return;}
        if(!p.Seated&&!p.Single)
        {
            if(g.Scoped||g.Freeze>0||g.MatchComplete)return;
            int supportY=g.Weapon.Shape=="flare"?-254:(g.Modules&Module.Arc)!=0?g.ArcMode?-241:-261:-308;
            int progress=CallRules.Progress(p.Run);
            int goal=progress<CallRules.ScanAt?CallRules.ScanAt:progress<CallRules.StrikeAt?CallRules.StrikeAt:CallRules.CruiserAt;
            int color=p.Tickets!=0?mint:0xA6BED0;
            R(438,supportY,328,40,navy);
            R(444,supportY+6,30,28,color);T(454,supportY+12,"Q",17,navy);
            T(483,supportY+13,g.Field.Budget+L(" ВЛ"," INF"),16,gold);
            for(int i=0;i<7;i++)R(588+13*i,supportY+15,9,10,i<progress?mint:steel);
            T(688,supportY+13,progress+" / "+goal,16,color);
            if(p.Strikes+p.Cruisers>0)
            {
                R(709,supportY+40,57,24,mint);
                T(719,supportY+44,"× "+(p.Strikes+p.Cruisers),15,navy);
            }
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
        T(496,-355,p.Single?CallRules.Name(1,!dominion,g.Language)+"   /   1":L("СТАНЦИЯ   ","STATION   ")+p.Left,21,c);
        T(496,-394,p.Single?L("ПКМ  Прицел    Q  Убрать","RMB  Sight    Q  Stow"):L("E   Покинуть","E   Release"),17,white);
    }
}
