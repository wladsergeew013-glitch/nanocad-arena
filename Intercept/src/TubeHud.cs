namespace CadDustLab;

internal static class TubeHud
{
    // One vector display for the EXE, the native CAD surface and the gallery.
    internal static void Draw(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var scope=game.Calls.Optic;
        bool east=Armory.Machine(game),locked=scope.Lock>=1,tracking=scope.Unit>0;
        const int carbon=0x07121C,dark=0x0F2231,edge=0x254453,white=0xDEF6F7,muted=0x8FAEB9;
        int accent=east?0xB49AFF:0xFFAB54;
        bool hit=scope.Result is LaunchResult.Hit or LaunchResult.Destroyed;
        int state=locked||hit?0x53FFD3:tracking?accent:white;
        string L(string a,string b)=>game.Language.Pick(a,b);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        void T(double x,double y,string caption,int size,int c)=>labels.Add(new(new(x,y,90),caption,size,c));
        void Quad(V a,V b,V c,V d,int color)=>list.Add(new(new[]{a,b,c,d},color));
        void Line(V a,V b,double width,int color)
        {
            V n=new V(a.Y-b.Y,b.X-a.X,0).Unit*(width*.5);
            Quad(a-n,a+n,b+n,b-n,color);
        }
        if(scope.Raise<.78)
        {
            ViewModels.DrawLauncher(list,game);
            double distance=9+scope.Raise*14;
            R(-distance-4,-1,5,2,white);R(distance-1,-1,5,2,white);
            return;
        }

        // Cold monochrome glass, preserving hot tracers and the engine flame.
        for(int i=0;i<list.Count;i++)
        {
            var poly=list[i];
            if(poly.FaceId is -6122 or -6121 or -6123 or -6124 || poly.FaceId<=-19700&&((poly.Color>>16)&255)>210)continue;
            int tint=poly.Color;
            int r=tint>>16&255,g=tint>>8&255,b=tint&255;
            int grey=(r*3+g*6+b)/10;
            int filter=east?((grey*5/8+20)<<16)|((grey*3/5+12)<<8)|(grey*4/5+42):
                ((grey*2/5+7)<<16)|((grey*3/4+19)<<8)|(grey*3/4+29);
            if(r>231&&r-g>34&&b<130||b>236&&g>220&&r<140)filter=tint;
            list[i]=poly with{Color=filter};
        }
        double opening=Math.Clamp((scope.Raise-.78)/.22,0,1);
        opening=opening*(2-opening);
        // Wide octagonal window with a second, inset rim.
        V Corner(int i,double k)
        {
            double w=(355+344*opening)*k,h=(308+63*opening)*k;
            double chamfer=123*k;
            return (i&7) switch
            {
                0=>new(w,h-chamfer,0),1=>new(w-chamfer,h,0),2=>new(-w+chamfer,h,0),
                3=>new(-w,h-chamfer,0),4=>new(-w,-h+chamfer,0),5=>new(-w+chamfer,-h,0),
                6=>new(w-chamfer,-h,0),_=>new(w,-h+chamfer,0)
            };
        }
        for(int i=0;i<8;i++)
        {
            V a=Corner(i,1),b=Corner(i+1,1);
            // Join the rim to the edges of the canvas without any overdraw outside it.
            V Outer(int j)=>new((j&7) is 0 or 1 or 6 or 7?800:-800,(j&7)<4?450:-450,0);
            Quad(a,Outer(i),Outer(i+1),b,carbon);
            Quad(a,b,Corner(i+1,.971),Corner(i,.971),edge);
            Quad(Corner(i,.996),Corner(i+1,.996),Corner(i+1,.979),Corner(i,.979),dark);
            Line(Corner(i,.966),Corner(i+1,.966),2,muted);
            if((i&1)==0)
                Line(Corner(i,.98)+(b-a)*.31,Corner(i,.98)+(b-a)*.67,4,accent);
        }
        if(opening<.7)return;
        // Yaw scale. True bearings, not a looping decorative tape.
        double heading=game.PlayerYaw*180/Math.PI;
        int mark=(int)Math.Round(heading/5);
        for(int i=mark-9;i<=mark+9;i++)
        {
            double x=(i*5-heading)*8;
            R(x-1,372,2,i%3==0?19:8,muted);
            if(i%3==0)T(x-13,395,(((i*5)%360+360)%360).ToString("000"),14,muted);
        }
        Quad(new(-7,424,0),new(7,424,0),new(1,414,0),new(-1,414,0),accent);
        R(-748,365,5,47,accent);
        T(-723,388,east?"RIFT   /   XV":L("ЛЕДОКОЛ","ICEBREAKER"),21,white);
        T(-723,361,L("ОПТИЧЕСКИЙ КАНАЛ","OPTICAL FEED"),14,muted);
        T(551,388,L("ОПТИКА","ZOOM")+"   "+(1/Math.Tan(game.Fov*Math.PI/360)).ToString("0.0")+"×",18,white);
        T(551,361,scope.Watching?L("ЗАРЯД   00","LOAD   00"):L("ЗАРЯД   01","LOAD   01"),14,muted);
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=-7;j<=7;j++)
            {
                double x=s*601,y=j*29;
                int width=j%3==0?23:9;
                R(x-(s>0?width:0),y-1,width,2,j==0?accent:white);
            }
            R(s*592-1,-204,2,407,edge);
            R(s*602-3,-4,6,8,accent);
            for(int i=1;i<=5;i++)
            {
                R(s*43*i-1,-4,2,8,white);
                R(-4,s*33*i-1,8,2,white);
            }
        }
        // Thin etched cross. The large corners track the specific vehicle.
        for(int pass=0;pass<2;pass++)
        {
            int fill=pass==0?carbon:0xFCFEF8;
            double size=pass==0?4.7:2.1;
            for(int s=-1;s<=1;s+=2)
            {
                Line(new(s*9,0,0),new(s*33,0,0),size,fill);
                Line(new(0,s*9,0),new(0,s*22,0),size,fill);
            }
        }
        R(-2,-2,4,4,accent);
        double tx=tracking?Math.Clamp(scope.Site.X,-438,438):0,ty=tracking?Math.Clamp(scope.Site.Y,-216,216):0;
        double w=tracking?Math.Clamp(scope.Site.Z*(scope.Unit==5?169:scope.Unit==1?84:119),55,242):246;
        double h=tracking?Math.Clamp(scope.Site.Z*(scope.Unit==5?87:scope.Unit==3?46:68),44,148):170;
        w+=tracking?(1-scope.Lock)*32:0;h+=tracking?(1-scope.Lock)*18:0;
        double l=Math.Clamp(tx-w,-560,510),rgt=Math.Clamp(tx+w,-510,560);
        double extra=scope.Unit is 2 or 4?Math.Min(96,scope.Site.Z*52):0;
        double low=Math.Clamp(ty-h,-267,211),high=Math.Clamp(ty+h+extra,-211,267);
        foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})
        {
            double x=sx<0?l:rgt,y=sy<0?low:high;
            double blade=tracking?Math.Clamp((rgt-l)*.18,18,42):29;
            for(int pass=0;pass<2;pass++)
            {
                int shade=pass==0?carbon:state;
                int thick=pass==0?7:4;
                Line(new(x+sx*2,y,0),new(x-sx*blade,y,0),thick,shade);
                Line(new(x,y+sy*2,0),new(x,y-sy*blade*.61,0),thick,shade);
            }
        }
        if(tracking)
        {
            string model=Combat.ChassisName(scope.Unit,!east,game.Language);
            double tag=Math.Clamp(l,-555,356);
            R(tag,high+7,206,31,carbon);R(tag,high+7,5,31,state);
            T(tag+15,high+14,model,16,state);
            T(tag+125,high+14,Math.Ceiling(scope.Range/36d)+L(" м"," m"),16,white);
            if(locked&&rgt-tag>248)
            {
                Line(new(rgt-30,high+18,0),new(rgt-22,high+10,0),3,state);
                Line(new(rgt-22,high+10,0),new(rgt-6,high+28,0),3,state);
            }
        }
        bool direct=!Tech.Has(game.Economy.Home.Mask,Tech.Guidance)&&!scope.Watching;
        string mode=direct?L("ПРЯМОЙ ВЫСТРЕЛ","DIRECT FIRE"):scope.Watching?scope.Result switch
        {
            LaunchResult.Destroyed=>L("ЦЕЛЬ УНИЧТОЖЕНА","TARGET DESTROYED"),
            LaunchResult.Hit=>L("ПОПАДАНИЕ","HIT"),
            LaunchResult.Impact=>L("ПОДРЫВ","IMPACT"),
            LaunchResult.OutOfRange=>L("ВНЕ ДАЛЬНОСТИ","OUT OF RANGE"),
            _=>scope.Guided?L("НАВЕДЕНИЕ","TRACKING"):L("ПУСК","FIRED")
        }:
            locked?L("ЦЕЛЬ ЗАХВАЧЕНА","TARGET LOCKED"):tracking?L("ЗАХВАТ","LOCKING"):L("ПОИСК ТЕХНИКИ","SCANNING");
        R(-208,-351,416,58,carbon);
        R(-208,-351,5,58,state);
        T(-185,-326,mode,19,state);
        T(97,-326,hit?"OK":scope.Watching?"→":locked?"100%":tracking?(int)(scope.Lock*100)+"%":"—",19,state);
        if(direct)T(-185,-346,L("M → 5 → U   Изучить захват цели","M → 5 → U   Research target lock"),14,muted);
        else for(int i=0;i<24;i++)R(-184+i*15.3,-341,13,5,hit||24*scope.Lock>i?state:edge);
        T(-735,-421,L("ПКМ    Выйти","RMB    Exit"),18,white);
        if(!scope.Watching)
        {
            T(-472,-421,L("Q    Убрать","Q    Stow"),18,muted);
            T(293,-421,locked?L("ЛКМ    Пуск с наведением","LMB    Guided launch"):L("ЛКМ    Прямой выстрел","LMB    Direct fire"),18,locked?state:white);
        }
        if(game.DamagePulse>.02)
        {
            R(-6,-438,12,10,0xF4795B);
            T(21,-429,game.Health+" HP",15,0xFF9471);
        }
    }
}
