namespace CadDustLab;
internal static class Hangar
{
    internal static Frame Draw(CombatSnapshot g)
    {
        const int bg=0x091522,card=0x142A3D,soft=0x9EB9C9,mint=0x5EF3CC,orange=0xFF9462,gold=0xFFDD87,ink=0xE6F5FF;
        var shapes=new List<ScreenPolygon>();var text=new List<ScreenLabel>();
        string L(string a,string b)=>g.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string s,double k=18,int c=ink)=>text.Add(new(new(x,y,90),s,k,c));
        var b=g.Economy.Home;
        R(-800,-450,1600,900,bg);
        R(-740,391,62,7,b.East?mint:orange);
        T(-740,327,L("АНГАР","FLEET"),40);
        T(-491,343,L("ВЛИЯНИЕ","INFLUENCE")+"   "+g.Field.Budget+"     "+L("ЭНЕРГИЯ","ENERGY")+"   "+b.Power,19,gold);
        T(228,345,b.East?L("ВЫХОД С ЗАВОДА","FACTORY EXIT"):g.Field.Airdrop?L("X   СБРОС ПО МЕТКЕ","X   AIRLIFT"):L("X   ВЫХОД С ЗАВОДА","X   FACTORY EXIT"),20,b.East?mint:orange);
        T(-740,287,L("7 / 8 / 9    Заказ для своей стороны","7 / 8 / 9    Order for your side"),17,soft);
        T(228,289,b.Unit==0?L("Ячейка свободна","Bay available"):L("На поле    ","In the field    ")+b.Hull+" HP",17,soft);
        string[] names={L("БАГГИ","BUGGY"),L("ТАНК","TANK"),L("ЛЕТУН","FLYER"),L("БЛИК","GLINT"),L("СОТА","HIVE"),L("СВОД","VAULT")};
        for(int i=0;i<6;i++)
        {
            bool east=i>2;
            int k=i%3,accent=east?mint:orange;
            double x=-500+k*500,y=east?-143:137;
            R(x-240,y-130,480,260,card);R(x-240,y+125,480,5,accent);
            T(x-217,y+84,(k+7)+"   "+names[i],22);
            T(x+101,y+87,east?L("МАШИНЫ","MACHINES"):L("ЛЮДИ","HUMAN"),15,accent);
            double angle=(i==5?1.14:.72)+Math.Sin(g.Time*.45)*(i==5?.19:.34),tilt=i==5?.51:i==3?.48:east?.36:.32;
            V eye=new(Math.Sin(angle)*Math.Cos(tilt),-Math.Cos(angle)*Math.Cos(tilt),Math.Sin(tilt));
            V side=new(Math.Cos(angle),Math.Sin(angle),0),up=eye.Cross(side);
            double s=i==3?2.24:k==0?2.54:i==5?1.99:2.13;
            V Project(V p)=>new(x+p.Dot(side)*s,y+p.Dot(up)*s,0);
            V Ring(int t,double r)=>new(x+Math.Cos(t*Math.Tau/32)*r,y-42+Math.Sin(t*Math.Tau/32)*r*.16,0);
            shapes.Add(new(Enumerable.Range(0,32).Select(j=>Ring(j,148)).ToArray(),0x0C1C2A));
            for(int j=0;j<32;j+=2)shapes.Add(new(new[]{Ring(j,157),Ring(j+1,157),Ring(j+1,159),Ring(j,159)},0x365568));
            foreach(var p in WorldArt.Vehicle(eye*450,east,k+1,default,0,g.Time*23,g.Time,east==b.East?b.Module:0))
                shapes.Add(new(p.Points.Select(Project).ToArray(),p.Color));
            T(x-216,y-115,Combat.Prices[7+k]+L(" ВЛ   /   "," INF   /   ")+Combat.Energy[7+k]+L(" Э"," E"),17,gold);
            T(x+66,y-107,"LV "+(k+1)+(east==b.East&&b.Research<k+1?L("   ЗАКРЫТО","   LOCKED"):""),15,soft);
        }
        for(int i=0;i<4;i++)
        {
            int x=-740+i*375;
            bool on=i==b.Module,owned=(b.Blueprints&(1<<i))!=0;
            R(x,-350,358,67,on?mint:card);
            T(x+14,-327,(i+1)+"   "+Combat.Attachment(i,g.Language),17,on?bg:ink);
            T(x+260,-327,on?"ON":owned?"OK":Combat.VehicleFees[i].ToString(),17,on?bg:gold);
        }
        string role=b.Module==3?L("Только авиация   ","Aircraft only   ")+(b.Seeker!=null?L("Преследование","Tracking"):b.Lock.ToString("0%")):
            b.Module==2?L("Усилен против тяжёлой брони","Strong against armor"):b.Module==1?L("По группе пехоты","Crowd control"):L("Универсальный","Generalist");
        T(-740,-391,role,18,mint);
        T(-250,-391,g.Notice,15,gold);
        T(-740,-429,L("V   К карте       C   В бой       F  Ожидать пилота / снять ожидание","V   Map       C   Return       F  Hold for player / resume"),18,soft);
        V tip=g.Front.Pointer;
        shapes.Add(new(new[]{tip,tip+new V(7,-24,0),tip+new V(12,-13,0),tip+new V(23,-11,0)},ink));
        return new(shapes,g.PlayerEye,0,0){Labels=text,Strokes=new()};
    }
}
