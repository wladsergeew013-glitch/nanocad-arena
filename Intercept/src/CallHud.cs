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
        if(g.Projection!=null)
        {
            R(-339,-276,678,52,navy);
            T(-309,-258,g.ClearPad?L("ЛКМ   Установить станцию      /      ПКМ   Отменить","Click   Deploy station      /      Right click   Cancel"):L("Нужна открытая площадка      /      ПКМ   Отменить","Find open ground      /      Right click   Cancel"),18,g.ClearPad?mint:gold);return;
        }
        if(p.Open)
        {
            R(-401,-163,802,340,navy);R(-401,171,802,6,gold);
            T(-367,113,L("ПОДДЕРЖКА    /    СЕРИЯ  ","SUPPORT    /    STREAK  ")+p.Run,27,white);
            for(int i=1;i<=2;i++)
            {
                bool single=i==1,ready=(p.Tickets&i)!=0,heavy=single&&g.Pilot.Suit!=2;
                int y=single?12:-79,status=ready&&!heavy?mint:gold;
                R(-371,y,742,79,steel);R(-371,y,5,79,status);
                T(-348,y+44,single?L("1    ЛЕДОКОЛ","1    ICEBREAKER"):L("2    СТАНЦИЯ","2    STATION"),23,white);
                T(-348,y+13,single?L("Один заряд против техники","Single vehicle breaker"):L("Сброс турели   /   E занять","Drop emplacement   /   E man"),17,white);
                T(121,y+34,!ready?p.Run>=(single?3:5)?L("ИСПОЛЬЗОВАНО","USED"):L("СЕРИЯ  ","STREAK  ")+(single?3:5):heavy?L("КОСТЮМ 3","SUIT 3"):L("ГОТОВО","READY"),18,status);
            }
            T(-364,-132,L("Q   Закрыть      /      После гибели серия обнуляется","Q   Back      /      Streaks reset on death"),17,white);
            return;
        }
        if(!p.Seated&&!p.Single)
        {
            if(g.Scoped||g.Freeze>0||g.MatchComplete)return;
            R(488,-208,278,34,navy);
            T(502,-198,L("Q  ПОДДЕРЖКА    ","Q  SUPPORT     ")+p.Run+(p.Tickets!=0?L("   ГОТОВО","   READY"):p.Run<3?" / 3":p.Run<5?" / 5":""),16,p.Tickets==0?white:gold);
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
        R(482,-417,296,106,navy);R(482,-314,296,4,c);
        T(496,-355,p.Single?L("ЛЕДОКОЛ  /  1","ICEBREAKER  /  1"):L("СТАНЦИЯ   ","STATION   ")+p.Left,21,c);
        T(496,-394,p.Single?L("Q   Отменить","Q   Cancel"):L("E   Покинуть","E   Release"),17,white);
    }
}
