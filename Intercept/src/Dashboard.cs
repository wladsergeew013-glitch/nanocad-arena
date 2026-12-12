namespace CadDustLab;
public sealed partial class Combat
{
    internal static string ChassisName(int type,bool east,UiLanguage lang)=>type switch
    {
        1=>east?lang.Pick("БЛИК","GLINT"):lang.Pick("БАГГИ","BUGGY"),
        2=>east?lang.Pick("СОТА","HIVE"):lang.Pick("ТАНК","TANK"),
        4=>east?lang.Pick("МОНОЛИТ","MONOLITH"):lang.Pick("БАСТИОН","BASTION"),
        3=>east?lang.Pick("СВОД","VAULT"):lang.Pick("ЛЕТУН","FLYER"),
        _=>""
    };
}

internal static class Dashboard
{
    private const int Ink=0xE7F5FF,Text=0xA6BCDA,Panel=0x0C1928,Track=0x273F56,
        Red=0xFF7056,Mint=0x60F6D4,Amber=0xFFBD6A,Blue=0x76BFFE;
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var b=game.BoardingTarget??game.Economy.Home;var d=game.Drive;
        if(game.BoardingTarget!=null)d=d with{Nearby=true,Wait=0,Boarding=0};
        if(game.Dead||game.Bomb.Enabled||b.Unit==0||game.Network.StartsWith("P2")||game.RoundResult.Length!=0)return;
        string L(string a,string en)=>game.Language.Pick(a,en);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string s,double k=18,int c=Ink)=>labels.Add(new(new(x,y,90),s,k,c));
        string model=Combat.ChassisName(b.Unit,b.East,game.Language);
        int color=b.East?Mint:Amber;
        if(!d.Active)
        {
            if(game.Scoped||b.AirTime>0||b.PilotId!=0&&!d.Nearby||(!d.Nearby&&d.Wait<=0&&(!game.AtBase||game.Freeze<=0&&d.Boarding==0)))return;
            var gap=b.Position-game.PlayerEye;
            var yaw=Math.Atan2(gap.X,gap.Y)-game.PlayerYaw;
            var pos=new V(-731,165,0);
            var dir=new V(Math.Sin(yaw),Math.Cos(yaw),0);
            var side=new V(dir.Y,-dir.X,0);
            R(-755,128,293,72,Panel);R(-755,128,4,72,color);
            shapes.Add(new(new[]{pos+dir*14,pos-dir*12+side*10,pos-dir*6,pos-dir*12-side*10},color));
            T(-704,172,model,18,color);
            if(!d.Nearby&&d.Wait>0)T(-513,173,Math.Ceiling(gap.Length/36).ToString("0")+L(" М"," M"),15,Amber);
            T(-571,173,d.Boarding!=0?"#"+d.Boarding:d.Wait>0?$"{d.Wait:0} "+L("С","S"):"",16,Text);
            T(-704,144,d.Boarding!=0?L("Пилот в пути","Pilot en route"):
              d.Nearby?L("F   Сесть","F   Board"):d.Wait>0?L("F   Снять ожидание","F   Release hold"):L("F   Резерв","F   Reserve"),17);
            return;
        }

        // Two low corner instruments leave the vehicle silhouette clear in chase view.
        if(d.Cockpit)
        {
            foreach(int sign in new[]{-1,1})
            {
                V P(int x,int y)=>new(x*sign,y,0);
                shapes.Add(new(new[]{P(800,-450),P(800,-102),P(754,-160),P(689,-210),P(414,-247),P(260,-339),P(0,-354),P(0,-450)},0x0B1522));
                shapes.Add(new(new[]{P(795,-160),P(694,-222),P(421,-257),P(245,-361),P(414,-286),P(704,-241)},0x30485A));
                shapes.Add(new(new[]{P(680,-231),P(538,-249),P(529,-255),P(669,-238)},color));
                shapes.Add(new(new[]{P(800,418),P(800,450),P(405,450),P(585,432)},0x0B1522));
            }
        }
        if(d.Entry>0)
        {
            // Angled guides travel outwards as the helmet display links up.
            double spread=(1-d.Entry)*(1-d.Entry);
            for(int i=0;i<2;i++)
            {
                double sign=i==0?-1:1;
                double x=239+590*spread;
                if(x>=780)continue;
                V P(double dx,double y)=>new(sign*Math.Min(800,x+dx),y,0);
                shapes.Add(new(new[]{P(0,-65),P(0,65),P(52,123),P(74,123),P(20,59),P(20,-59),P(74,-123),P(52,-123)},Panel));
                shapes.Add(new(new[]{P(4,-62),P(4,62),P(44,106),P(47,106),P(8,60),P(8,-60),P(47,-106),P(44,-106)},color));
                for(int j=0;j<5;j++)R(sign*(x+15)-2,43-j*23,4,12,j<(1-d.Entry)*6?Mint:Track);
            }
            R(-186,-181,372,47,Panel);R(-186,-181,372*(1-d.Entry),4,color);
            T(-167,-165,model,19,color);T(-34,-165,L("УПРАВЛЕНИЕ","CONTROL"),16,Ink);
            T(101,-166,"WASD",18,Mint);
        }
        int max=Combat.HullCapacity(b.Unit);
        int health=b.Hull*100/max;
        int hullTone=health<30?Red:health<55?Amber:Mint;
        R(-765,-404,338,148,Panel);R(-765,-260,338,4,color);
        T(-742,-298,model,26,color);
        T(-537,-296,L("ПИЛОТ","PILOT"),16,Text);
        T(-742,-338,L("КОРПУС","HULL"),18,Text);
        T(-606,-342,$"{b.Hull} / {max}",24,hullTone);
        for(int i=0;i<16;i++)R(-741+18*i,-365,15,10,i*100<16*health?hullTone:Track);
        T(-742,-391,L("F  Выход   V  Вид   M  Карта","F  Exit   V  View   M  Map"),16);
        R(427,-404,338,148,Panel);R(427,-260,338,4,color);
        T(450,-310,$"{(d.Speed<-.5?"−":"")}{Math.Abs(d.Speed)/10:000}",35);
        T(545,-305,L("СКОРОСТЬ","SPEED"),16,Text);
        T(670,-304,d.Brake?L("СТОП","STOP"):d.Speed<-.5?"R":d.Speed>.5?"D":"N",20,color);
        T(450,-345,L("SHIFT  РАЗГОН","SHIFT  BOOST"),16,Blue);
        T(665,-346,d.Boost.ToString("0%"),17,Ink);
        R(450,-365,289,9,Track);R(450,-365,289*d.Boost,9,Blue);
        T(450,-391,b.Unit==3?L("Пробел / Ctrl   Высота ","Space / Ctrl   Height ")+Math.Round(d.Altitude):
            b.Unit==4&&!b.East?L("X   Удар","X   Slam"):L("Пробел   Тормоз","Space   Brake"),16);

        string module=Combat.Loadout(b.Module,b.Unit,game.Language).ToUpperInvariant();
        R(-246,-403,492,42,Panel);T(-226,-389,module,17,color);
        T(9,-389,b.Module==3?L("АВТО  ","AUTO  ")+b.Lock.ToString("0%"):L("ЛКМ  Импульс","LMB  Pulse"),17);
        double ready=b.Module==3?b.Lock:Math.Clamp(1-d.Ready/(b.Module==2?1.1:b.Module==1?.19:b.Unit is 2 or 4?.59:.31),0,1);
        R(-246,-403,492*ready,3,Mint);
        if(game.Notice.Length!=0||d.Blocked||health<30)
        {
            R(-323,157,646,42,Panel);
            T(-301,171,game.Notice.Length!=0?game.Notice:d.Blocked?L("Путь перекрыт","Route blocked"):L("Повреждение корпуса","Hull critical"),17,health<30?Red:Amber);
        }
        // Ring segments show the vehicle's heading relative to the free camera.
        double heading=Math.PI/2-d.Course-game.PlayerYaw;
        var axis=new V(Math.Sin(heading),Math.Cos(heading),0);
        var right=new V(axis.Y,-axis.X,0);
        shapes.Add(new(new[]{axis*61,axis*51-right*7,axis*51+right*7},color));
        for(int i=0;i<4;i++)
        {
            var a=new V(Math.Cos(i*Math.PI/2),Math.Sin(i*Math.PI/2),0);
            var q=new V(-a.Y,a.X,0);
            shapes.Add(new(new[]{a*14-q*2,a*26-q*2,a*26+q*2,a*14+q*2},ready>=.99?Mint:Text));
        }
        R(-2,-2,4,4,Ink);
        T(-218,-433,L("WASD    Руль    /    Мышь    Обзор    /    R    Центр","WASD    Steer    /    Mouse    Orbit    /    R    Center"),15,Ink);
    }
}
