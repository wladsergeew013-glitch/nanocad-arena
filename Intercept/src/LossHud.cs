namespace CadDustLab;
internal static class LossHud
{
    internal static void Draw(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        string L(string a,string b)=>game.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string s,double size,int c)=>labels.Add(new(new V(x,y,90),s,size,c));
        const int mint=0x65F4D6,white=0xE2F0FA,orange=0xFF9567,ink=0x0B1926;
        var k=game.Watch;
        int accent=k.Playing?orange:mint;
        int y=k.Playing?337:228;
        R(-316,y,632,84,ink);R(-316,y,4,84,accent);
        string title=k.Playing?L("ПОВТОР","REPLAY"):L("ВАС УБИЛ","KILLED BY");
        T(-296,y+52,title,17,accent);
        T(-156,y+52,k.Name,19,white);
        T(97,y+52,k.Weapon,17,0xFBD383);
        if(k.Playing)
        {
            R(-316,y-3,632,4,0x273F51);R(-316,y-3,632*k.Progress,4,orange);
            T(-296,y+15,L("R   Вернуться","R   Return"),17,mint);
            T(-59,y+15,L("M   Высадка","M   Deploy"),17,white);
            T(110,y+15,L("До удара ","Impact in ")+k.Remaining.ToString("0.0")+L(" с"," s"),17,white);
            R(-9,-1,18,2,ink);R(-1,-9,2,18,ink);R(-2,-2,4,4,mint);
        }
        else
        {
            T(-296,y+15,k.CanReplay?L("R   Повтор от лица противника","R   Attacker replay"):
                L("Мышь   Осмотр","Mouse   Look"),17,mint);
            T(105,y+15,L("M   Высадка","M   Deploy"),17,white);
        }
    }
}