namespace CadDustLab;
public sealed partial class Combat
{
    internal static string ChassisName(int type,bool east,UiLanguage lang)=>type switch
    {
        1=>east?lang.Pick("ПРИЗМА","PRISM"):lang.Pick("БАГГИ","BUGGY"),
        2=>east?lang.Pick("СОТА","HIVE"):lang.Pick("ТАНК","TANK"),
        4=>east?lang.Pick("МОНОЛИТ","MONOLITH"):lang.Pick("БАСТИОН","BASTION"),
        Titan.Rampart or Titan.Colossus=>Titan.Name(east,lang),
        5=>east?lang.Pick("ВЕНЕЦ","CORONA"):lang.Pick("РУБЕЖ","RAMPART"),
        3=>east?lang.Pick("СВОД","VAULT"):lang.Pick("ЛЕТУН","FLYER"),
        _=>""
    };
}

internal static class Dashboard
{
    private const int Ink=0xE7F5FF,Text=0xA6BCDA,Panel=0x0C1928,Track=0x273F56,
        Red=0xFF7056,Mint=0x60F6D4,Amber=0xFFBD6A,Blue=0x76BFFE;
    internal static void Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game,CameraPose? view)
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

        if(d.Cockpit)
        {
            if(Rig.Bastion(b.Unit,b.East)&&view is {} cabin)
                WorldArt.CabinArms(shapes,b,cabin);
            for(int sign=-1;sign<=1;sign+=2)
            {
                V P(int x,int y)=>new(x*sign,y,0);
                shapes.Add(new(new[]{P(800,-450),P(800,b.Unit switch{1=>21,2=>92,3=>-59,_=>56}),P(716,b.Unit switch{1=>-129,2=>-51,3=>-187,_=>-79}),P(620,-209),P(424,-222),P(264,-308),P(0,-309),P(0,-450)},0x101F2C));
                shapes.Add(new(new[]{P(800,393),P(800,450),P(b.Unit==3?676:595,450)},0x11212C));
            }
            shapes.AddRange(WorldArt.Canopy(b.Unit,b.East));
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
        var sight=d.Sight;
        var groups=d.Groups;
        int selected=groups.Selected;
        bool arms=Rig.Bastion(b.Unit,b.East);
        bool paired=Titan.Is(b.Unit)||b.Unit==2||b.Unit==4&&b.East;
        var locale=game.Language;
        var heading=view?.Yaw??game.PlayerYaw;
        var state=sight.State;
        bool waiting=(selected==0?d.Ready:groups.At(selected).Wait)>.001;
        int tone=state switch
        {
            DriveTracking.Cover or DriveTracking.Limit or DriveTracking.WrongTarget or DriveTracking.Range=>Red,
            DriveTracking.Ready=>waiting?Blue:Mint,
            DriveTracking.Flight or DriveTracking.Locked=>Blue,
            DriveTracking.Turning=>Amber,
            _=>Text
        };
        // One dot follows the camera. The open brackets follow the actual module.
        if(view is {} lens)PilotMarker(shapes,sight,lens,tone,selected==0?b.Flash:b.Pods.At(selected).Pulse,d.Zoom);

        // Independent, low-contrast instrument faces, leaving the skyline and the road open.
        const int recess=0x07121F;
        for(int s=-1;s<=1;s+=2)
        {
            V P(double x,double y)=>new(x*s,y,0);
            shapes.Add(new(new[]{P(773,-239),P(460,-239),P(412,-287),P(412,-417),P(744,-417),P(773,-388)},recess));
            shapes.Add(new(new[]{P(761,-247),P(464,-247),P(423,-288),P(423,-407),P(741,-407),P(761,-387)},Panel));
            shapes.Add(new(new[]{P(759,-246),P(465,-246),P(460,-251),P(759,-251)},color));
            for(int i=0;i<3;i++)
                shapes.Add(new(new[]{P(419,-276-i*12),P(453,-242-i*12),P(453,-248-i*12),P(419,-282-i*12)},i==0?color:Track));
        }
        if(b.RepairEngineer>0)
        {
            R(-761,-235,297,34,Panel);
            R(-761,-235,5,34,Mint);
            T(-744,-224,L("РЕМОНТ   /   ИНЖЕНЕР ","REPAIR   /   ENGINEER ")+"#"+b.RepairEngineer,16,Mint);
        }
        T(-738,-289,model,26,color);
        T(-559,-287,L("КОРПУС","HULL"),17,Text);
        T(-738,-332,$"{b.Hull}",33,hullTone);
        T(-658,-329,$"/ {max}",20,Text);
        T(-562,-327,Rig.Name(4,b.Fitted.Armor.Kind,b.Unit,locale),15);
        for(int i=0;i<16;i++)R(-738+18*i,-357,15,10,i*100<16*health?hullTone:Track);
        T(-738,-389,b.Unit==3?(d.Landing?L("F  Прервать посадку","F  Abort landing"):
            L("F  Посадка   V  Вид   M  Карта","F  Land    V  View    M  Map")):
            L("F  Выход    V  Вид    M  Карта","F  Exit    V  View    M  Map"),15);
        T(474,-302,$"{Math.Abs(d.Speed)/10:000}",35);
        T(559,-295,L("СКОРОСТЬ","SPEED"),16,Text);
        T(677,-295,d.Brake?L("СТОП","STOP"):d.Speed<-.5?"R":d.Speed>.5?"D":"N",20,color);
        T(452,-332,L("SHIFT  РАЗГОН","SHIFT  BOOST"),16,Blue);
        T(671,-332,d.Boost.ToString("0%"),17,Ink);
        R(452,-357,282,10,Track);R(452,-357,282*d.Boost,10,Blue);
        T(452,-390,b.Unit==3?L("Пробел / Ctrl   Высота ","Space / Ctrl   Height ")+(d.Altitude/36).ToString("0.#")+L(" м"," m"):
            Mount.Hovercraft(b.Unit,b.East)?(b.Gliding?L("ПЕРЕЛЁТ","GLIDING"):L("G   Перелёт","G   Glide")+(b.GlideCooldown>0?$"   {b.GlideCooldown:0.0}":"")):
            arms&&(b.Fitted.Left.Kind==0||b.Fitted.Right.Kind==0)?L("G   Удар по земле","G   Ground slam")+(b.SlamCooldown>0?$"   {b.SlamCooldown:0.0}":""):L("Пробел   Тормоз","Space   Brake"),16);

        string status=state switch
        {
            DriveTracking.Turning=>L("ПОВОРОТ","ROTATING"),
            DriveTracking.Limit=>selected==0?L("ПРЕДЕЛ НАКЛОНА","TILT LIMIT"):L("ВНЕ СЕКТОРА","OUT OF ARC"),
            DriveTracking.Range=>L("ДАЛЕКО","TOO FAR"),
            DriveTracking.WrongTarget=>b.Fitted.At(selected).Kind switch{
                1=>L("НЕТ ЦЕЛИ","NO TARGET"),2=>L("ТОЛЬКО ТЕХНИКА","GROUND ONLY"),
                _=>L("ТОЛЬКО АВИАЦИЯ","AIR ONLY")},
            DriveTracking.Cover=>L("ПРЕПЯТСТВИЕ","OBSTRUCTED"),
            DriveTracking.Scan=>L("ПОИСК","SCANNING"),
            DriveTracking.Locked when b.Lock>=1&&groups.Manual=>L("ЛКМ  ПУСК","LMB  RELEASE"),
            DriveTracking.Locked=>L("ЗАХВАТ ","LOCK ")+b.Lock.ToString("0%"),
            DriveTracking.Flight=>L("В ПОЛЁТЕ","IN FLIGHT"),
            DriveTracking.Ready when waiting=>L("ЗАРЯДКА","CHARGING"),
            DriveTracking.Ready=>L("ГОТОВО","READY"),
            _=>L("СВЯЗЬ","LINK")
        };
        if(d.Entry<=0&&state is (DriveTracking.Cover or DriveTracking.Limit or DriveTracking.Turning))
        {
            var mark=view is {} pose?Marker(sight.Point,pose,d.Zoom):default;
            double y=mark.Y is >-123 and <-53&&Math.Abs(mark.X)<116?62:-103;
            R(-89,y,178,30,recess);
            R(-89,y,178,2,tone);
            T(-status.Length*5.2,y+10,status,16,tone);
        }
        if(d.Entry<=0&&game.ShotMeters>0)
        {
            string report=game.Deflected?L("НЕ ПРОБИТО","NO PENETRATION"):
                game.Contact==MossTarget.Ally?L("СВОИ","FRIENDLY"):
                game.Contact==MossTarget.Shield||game.GuardHit?L("ЩИТ","SHIELD"):
                game.StructureLeft==0?L("РАЗРУШЕНО","DESTROYED"):
                game.StructureLeft>0?L("ОБЪЕКТ  ","STRUCTURE  ")+game.StructureLeft+" HP":"";
            if(report.Length>0)
            {
                R(-251,-64,205,35,recess);
                T(-240,-53,report,16,game.Deflected?Amber:Mint);
            }
        }
        if(sight.Limit>0&&d.Entry<=0)
        {
            bool over=state==DriveTracking.Range;
            string meters=(over?L("ПРЕДЕЛ","FUSE"):sight.Meters.ToString("0.#"))+" / "+sight.Limit.ToString("0")+L(" м"," m");
            if(b.Unit==1)meters=sight.Meters>=sight.Limit-.01?L("НЕТ КОНТАКТА","CLEAR"):
                sight.Meters.ToString("0.#")+L(" м   "," m   ")+Discharge.Mounted(sight.Meters*36).ToString("0%");
            R(46,-64,166,35,recess);R(52,-60,154,3,Track);
            R(52,-60,154*Math.Clamp(sight.Meters/sight.Limit,0,1),3,over?Amber:Mint);
            T(55,-51,meters,16,over?Amber:Ink);
        }
        if(b.Unit==3)
        {
            var equipped=b.Fitted.At(selected);
            bool seeker=selected==0&&equipped.Kind==3;
            string payload=selected==0?equipped.Kind switch
            {
                1=>L("БЫСТРАЯ ОЧЕРЕДЬ","RAPID BURST"),
                2=>L("БРОНЕБОЙНЫЙ ИМПУЛЬС","ARMOR-PIERCING PULSE"),
                3=>L("РАКЕТА  /  ВОЗДУХ","AIR-TO-AIR MISSILE"),
                _=>b.East?L("СПАРЕННАЯ  /  ИОНЫ","TWIN  /  ION"):L("СПАРЕННАЯ  /  ТРАССЕР","TWIN  /  TRACER")
            }:equipped.Kind switch
            {
                1=>L("ПУЛЕМЁТ  /  ТРАССЕР","MG  /  TRACER"),
                2=>L("ИМПУЛЬС  /  БРОНЯ","PULSE  /  ARMOR"),
                _=>L("ЛУЧ  /  ВОЗДУХ","BEAM  /  AIR")
            };
            int ammoColor=seeker?Blue:equipped.Kind==2?b.East?0xC799FF:0xFF8650:b.East?Mint:Amber;
            R(468,-184,285,34,recess);R(468,-184,4,34,ammoColor);
            T(482,-174,payload,16,ammoColor);
            R(468,-226,285,38,recess);
            T(482,-214,d.Landing?L("ПОСАДКА","LANDING"):L("КОЛЕСО   ПРИЦЕЛ","WHEEL   SIGHT"),16,Mint);
            T(700,-214,d.Zoom+"×",18,Ink);
            double fill=Math.Clamp(d.Altitude/(FlightRules.Ceiling-FlightRules.Deck),0,1);
            R(432,-389,5,109,Track);
            if(fill>0)R(432,-389,5,109*fill,Mint);
            R(428,-389+109*fill,12,2,Ink);
        }
        int count=arms?2:1+(b.Fitted.Left.Kind>0?1:0)+(b.Fitted.Right.Kind>0?1:0)+(b.Fitted.Crown.Kind>0?1:0);
        int yRow=-409+33*(count-1);
        R(-216,-416,432,43+33*count,recess);
        T(-201,yRow+40,arms?L("МАНИПУЛЯТОРЫ","ARM MOUNTS"):count>1?L("X  ГРУППА","X  GROUP"):L("ОСНОВНОЙ","PRIMARY"),16,Mint);
        if(!arms&&(count>1||b.Module==3))
            T(-82,yRow+40,groups.Manual?L("Z  РУЧНОЙ","Z  MANUAL"):L("Z  АВТО","Z  AUTO"),16,groups.Manual?Amber:Blue);
        T(200-status.Length*10,yRow+40,status,16,tone);
        for(int i=0;i<4;i++)
        {
            Part part=b.Fitted.At(i);
            if(arms?i is 0 or 3:i!=0&&part.Kind==0)continue;
            bool active=i==selected;
            bool triggered=(groups.Triggers&(1<<i))!=0;
            bool auto=!groups.Manual&&(i==0?b.Module==3:!active&&!triggered);
            var side=groups.At(i);
            double wait=i==0?d.Ready:side.Wait;
            double period=arms?Rig.ArmCycle(part):i==0?b.Fitted.Cycle(b.Unit):Rig.Interval(part,b.Unit);
            double ready=i==0&&b.Module==3&&wait<=0?b.Lock:Math.Clamp(1-wait/period,0,1);
            bool pulse=i==0?b.Flash>0:b.Pods.At(i).Pulse>0;
            int accent=pulse?Amber:active?Mint:triggered?Ink:Text;
            R(-210,yRow,420,30,active?0x1B424C:Panel);
            R(-210,yRow,4,30,accent);
            T(-197,yRow+9,arms?i==1?L("Л","L"):L("П","R"):(i+1).ToString(),15,accent);
            string key=arms?i==1?L("ПКМ","RMB"):L("ЛКМ","LMB"):paired?(i==0?L("ЛКМ","LMB"):L("ПКМ","RMB")):active?L("ЛКМ","LMB"):i==1?L("СКМ","MMB"):i==2?L("ПКМ","RMB"):"";
            T(-170,yRow+9,key,15,accent);
            string label=Rig.Name(i,part.Kind,b.Unit,locale,b.East);
            T(-121,yRow+9,label+" "+Rig.Roman(part.Grade),label.Length>12?14:16,active?Ink:Text);
            bool problem=i!=0&&side.State is DriveTracking.WrongTarget or DriveTracking.Range or DriveTracking.Limit or DriveTracking.Cover;
            string info=problem?side.State switch
            {
                DriveTracking.WrongTarget=>L("ЦЕЛЬ","TYPE"),DriveTracking.Range=>L("ДАЛЕКО","RANGE"),
                DriveTracking.Limit=>L("СЕКТОР","ARC"),_=>L("СТЕНА","BLOCK")
            }:wait>.001?$"{wait:0.0}":auto?L("АВТО","AUTO"):side.State==DriveTracking.Turning&&i!=0?L("НАВОДКА","TURN"):"";
            T(108-info.Length*8,yRow+9,info,12,problem?Red:wait>.001?Blue:accent);
            R(118,yRow+11,77,7,Track);
            R(118,yRow+11,77*ready,7,problem?Red:wait>.001?Blue:accent);
            yRow-=33;
        }
        R(-216,-446,432,27,recess);
        T(-199,-438,arms?L("СКМ  Обе руки    V  Камера    R  Центр","MMB  Both arms    V  Camera    R  Center"):paired&&count>1?L("ПКМ  Борты    V  Камера    R  Центр","RMB  Sides    V  Camera    R  Center"):count==1?L("V  Камера    M / V  Мастерская","V  Camera    M / V  Workshop"):
            L("1–4  Выбор    ЛКМ  Огонь    V  Камера","1–4  Select    LMB  Fire   V  Camera"),15,Ink);
        Instruments(shapes,labels,b,sight,heading,locale,tone);
        if(game.Notice.Length!=0||d.Blocked||health<30||d.CameraObstructed)
        {
            R(-323,157,646,42,Panel);
            T(-301,171,game.Notice.Length!=0?game.Notice:d.Blocked?L("Путь перекрыт","Route blocked"):
                health<30?L("Повреждение корпуса","Hull critical"):L("Сзади преграда. Внешний вид вернётся на открытом месте","Chase view will return when clear of the obstacle"),17,health<30?Red:Amber);
        }
    }

    // Camera space matches Scene.ProjectScene, including any presentation smoothing.
    internal static (double X,double Y,bool Offscreen) Marker(V point,CameraPose view,int zoom=1)
    {
        V forward=Hardpoint.Direction(Math.PI/2-view.Yaw,view.Pitch);
        var right=new V(forward.Y,-forward.X,0).Unit;
        var up=right.Cross(forward);
        var d=point-view.Eye;
        double depth=d.Dot(forward);
        if(depth<.1)return (Math.CopySign(443,d.Dot(right)),0,true);
        double focal=720*Math.Max(1,zoom);
        double x=focal*d.Dot(right)/depth,y=focal*d.Dot(up)/depth;
        double edge=Math.Max(Math.Abs(x)/443,Math.Abs(y)/139);
        return edge>1?(x/edge,y/edge,true):(x,y,false);
    }

    private static void PilotMarker(List<ScreenPolygon> shapes,PilotSight sight,CameraPose view,int tone,double flash,int zoom)
    {
        void Line(V a,V b,double half,int c)
        {
            var n=new V(b.Y-a.Y,a.X-b.X,0).Unit*half;
            shapes.Add(new(new[]{a+n,b+n,b-n,a-n},c));
        }
        const int shadow=0x081321;
        PortHud.Box(shapes,-3.5,-3.5,7,7,shadow);
        PortHud.Box(shapes,-2,-2,4,4,Ink);
        if(sight.State is DriveTracking.Offline or DriveTracking.Scan)return;
        var (x,y,outside)=Marker(sight.Point,view,zoom);
        V center=new(x,y,0);
        if(outside)
        {
            var axis=center.Unit;var side=new V(axis.Y,-axis.X,0);
            shapes.Add(new(new[]{center+axis*16,center-axis*8-side*13,center-axis*8+side*13},shadow));
            shapes.Add(new(new[]{center+axis*12,center-axis*6-side*10,center-axis*6+side*10},tone));
            return;
        }
        double radius=15+flash*9;
        for(int i=0;i<4;i++)
        {
            V a=new(i<2?1:-1,i%2==0?1:-1,0);
            V start=center+a*radius;
            V left=start-new V(a.X*10,0,0),bottom=start-new V(0,a.Y*10,0);
            Line(start,left,2.4,shadow);Line(start,bottom,2.4,shadow);
            Line(start,left,1.25,tone);Line(start,bottom,1.25,tone);
        }
        if(sight.State==DriveTracking.Cover)
        {
            Line(center+new V(-7,-7,0),center+new V(7,7,0),1.6,Red);
            Line(center+new V(-7,7,0),center+new V(7,-7,0),1.6,Red);
        }
    }

    private static void Instruments(List<ScreenPolygon> shapes,List<ScreenLabel> labels,BaseView b,PilotSight sight,
        double yaw,UiLanguage lang,int tone)
    {
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x,y,w,h,c);
        void T(double x,double y,string s,int c=Text)=>labels.Add(new(new(x,y,90),s,15,c));
        V center=new(-305,-350,0);
        V Axis(double a)=>new(Math.Sin(a),Math.Cos(a),0);
        V Side(V d)=>new(d.Y,-d.X,0);
        void Strip(V origin,V d,double start,double end,double width,int color)
        {
            V n=Side(d)*width,a=origin+d*start,e=origin+d*end;
            shapes.Add(new(new[]{a+n,e+n,e-n,a-n},color));
        }
        // Glance down at the compass. Camera stays at twelve, hull in white, main mount in status color.
        var hull=Axis(Math.PI/2-yaw-b.Course);
        var head=Axis(Math.PI/2-yaw-b.Course-sight.Offset);
        var ring=new V[16];
        for(int i=0;i<16;i++)ring[i]=center+Axis(i*Math.Tau/16)*60;
        shapes.Add(new(ring,Panel));
        for(int i=0;i<16;i++)Strip(center,Axis(i*Math.Tau/16),i%4==0?44:49,53,i%4==0?2:1,i==0?Ink:0x537188);
        Strip(center,hull,-23,18,11,Text);
        for(int s=-1;s<=1;s+=2)Strip(center+Side(hull)*(s*16),hull,-24,18,3,Ink);
        shapes.Add(new(new[]{center+hull*34,center+hull*20-Side(hull)*10,center+hull*20+Side(hull)*10},Ink));
        Strip(center,head,-6,39,4,0x081321);
        Strip(center,head,-5,40,2.4,tone);
        shapes.Add(new(new[]{center+head*51,center+head*38-Side(head)*6,center+head*38+Side(head)*6},tone));
        R(-312,-357,14,14,0x081321);R(-309,-354,8,8,tone);
        R(-373,-441,136,25,Panel);
        T(-360,-433,lang.Pick("УГОЛ ","ANGLE ")+(-sight.Offset*180/Math.PI).ToString("+0;-0;0")+"°",tone);
        // Current elevation and mechanical travel. The long notch is the horizon.
        R(228,-411,152,112,Panel);
        R(247,-391,4,74,Track);
        double Level(double p)=>-391+74*Math.Clamp((p-sight.Low)/Math.Max(.001,sight.High-sight.Low),0,1);
        R(242,Level(0),16,2,Text);
        R(242,-392,13,2,Text);R(242,-317,13,2,Text);
        R(239,Level(sight.Pitch)-2,21,5,tone);
        T(274,-332,lang.Pick("НАКЛОН","PITCH"));
        labels.Add(new(new(274,-359,90),(sight.Pitch*180/Math.PI).ToString("+0;-0;0")+"°",21,tone));
        for(int i=1;i<=3;i++)
        {
            var part=b.Fitted.At(i);
            if(Rig.Bastion(b.Unit,b.East)?i==3:part.Kind==0)continue;
            var servo=b.Pods.At(i);
            int glow=servo.Pulse>0?Amber:Blue;
            double x=274+(i==2?2:i==3?1:0)*30;
            R(x,-391,23,20,servo.Pulse>0?glow:Track);
            T(x+7,-386,i==1?lang.Pick("Л","L"):i==2?lang.Pick("П","R"):lang.Pick("В","T"),servo.Pulse>0?Panel:Ink);
            var axis=Axis(Math.PI/2-yaw-b.Course-servo.Yaw);
            Strip(center+Side(hull)*(i==1?-17:i==2?17:0)+hull*(i==3?-18:0),axis,1,16,2,glow);
        }
        if(!Rig.Bastion(b.Unit,b.East)&&!b.Fitted.Armed)T(274,-388,lang.Pick("ОСНОВНОЙ","MAIN"));
    }
}
