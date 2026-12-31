namespace CadDustLab;

// Socket pins are projected from the same model frame as the rotating preview.
internal static partial class Workbench
{
    internal const int Drag=199,Option=200;
    private const int Back=-754,Right=272;
    private const int Bg=0x07121C,Panel=0x101F2C,Ink=0xEFF8FD,Muted=0xA2BBCB,
        Mint=0x65F4D6,Hot=0xFF935F,Gold=0xFFD579,Line=0x294254;
    private static bool In(V p,int x,int y,int w,int h)=>p.X>=x&&p.Y>=y&&p.X<x+w&&p.Y<y+h;
    internal static bool InModel(V p)=>In(p,Back,-207,1004,455);

    private readonly struct Camera
    {
        private readonly V across,up;
        private readonly double scale,lift;
        private readonly WeaponMesh plan;
        internal readonly V Eye;
        internal Camera(WeaponSpec gun,bool east,BenchView state)
        {
            plan=WeaponMesh.Get(gun,0,east);
            double a=state.Turn,h=state.Tilt;
            V towards=new(Math.Cos(a)*Math.Cos(h),-Math.Sin(a)*Math.Cos(h),Math.Sin(h));
            Eye=towards*296;
            across=new V(0,0,1).Cross(towards).Unit;up=towards.Cross(across);
            scale=Math.Min(838/plan.Length,18.3)*Math.Clamp(state.Size,.68,1.56);
            lift=17;
            if(plan.Pistol)scale*=1.13;
            if(Mounts.Allows(gun,Module.Extended))
            {
                // Use one framing for all compatible magazines, so the model
                // stays still on preview and its lowest attachment remains visible.
                double drop=east?7.75:plan.Pistol?3.5:4.65;
                lift=east?48:plan.Pistol?38:54;
                double bottom=-plan.FeedPoint.Z+drop;
                scale=Math.Min(scale,(lift+188)/bottom*state.Size);
            }
            if(plan.Blade&&east)scale=7.6*state.Size;
        }
        internal V Project(V world)=>new(-256+world.Dot(across)*scale,lift+world.Dot(up)*scale,0);
        internal V Pin(int i)
        {
            var p=i switch
            {
                0=>new V(0,plan.IntegralScope?19.5:plan.Pistol?15.6:18,plan.LensLine),
                1=>plan.FeedPoint,
                2=>plan.Mouth,
                _=>plan.Rest-new V(0,0,1.21)
            };
            var point=Project(p+new V(0,-plan.Center,plan.Pistol?1.92:1));
            return new(Math.Clamp(point.X,-723,218),Math.Clamp(point.Y,-136,154),0);
        }
    }

    private static int Row(int i)=>137-i*67;
    private static V Label(int i)=>i switch{0=>new(-448,201,0),1=>new(-641,-164,0),2=>new(68,201,0),_=>new(-73,-164,0)};
    internal static int At(V p,WeaponSpec gun,bool east,BenchView state)
    {
        if(In(p,Back,-417,177,57))return '0';
        if(In(p,-558,-417,153,57))return 'B';
        if(In(p,Right,-408,481,65))return 13;
        if(In(p,87,-410,163,46))return 'R';
        for(int i=0;i<6;i++)if(In(p,Back+i*168,266,164,54))return '1'+i;
        for(int i=0;i<Mounts.Count(gun,state.Slot);i++)
            if(In(p,Right,Row(i),481,63))return Option+i;
        if(!InModel(p))return 0;
        var camera=new Camera(gun,east,state);
        if(gun.Shape!="knife")for(int i=0;i<4;i++)
        {
            var caption=Label(i);
            if(In(p,(int)caption.X-91,(int)caption.Y-20,182,40)||(camera.Pin(i)-p).Length<24)return '1'+i;
        }
        return Drag;
    }
    private static readonly V[] rim=Enumerable.Range(0,32).Select(i=>new V(Math.Cos(i*Math.Tau/32),Math.Sin(i*Math.Tau/32),0)).ToArray();
    private sealed class Surface
    {
        internal readonly List<ScreenPolygon> Faces;
        private readonly List<ScreenLabel> labels;
        internal Surface(List<ScreenPolygon> faces,List<ScreenLabel> words){Faces=faces;labels=words;}
        internal void Box(double x,double y,double w,double h,int tone)
        {if(w>0&&h>0)PortHud.Box(Faces,x,y,w,h,tone);}
        internal void T(double x,double y,string text,double size=18,int tone=Ink)
            =>labels.Add(new(new(x,y,90),text,size,tone));
        internal void Stroke(V a,V b,int color,double width=1.6)
        {
            if((b-a).Length<.1)return;
            V edge=new V(a.Y-b.Y,b.X-a.X,0).Unit*(width*.5);
            Faces.Add(new(new[]{a-edge,b-edge,b+edge,a+edge},color));
        }
        internal void Disk(V at,double radius,int tone)=>Faces.Add(new(Array.ConvertAll(rim,v=>at+v*radius),tone));
        internal void Ring(V at,double radius,int tone,int fill)
        {Disk(at,radius,tone);Disk(at,radius-2,fill);}
        internal void Tick(double x,double y,int tone)
        {
            Stroke(new(x-7,y,0),new(x-1,y-6,0),tone,3.2);
            Stroke(new(x-1,y-6,0),new(x+9,y+7,0),tone,3.2);
        }
    }
    private static ScreenPolygon[] Model(WeaponSpec w,bool east,int paint,Module parts,Camera camera)
    {
        var result=new List<ScreenPolygon>(240);
        foreach(var face in WorldArt.DisplayWeapon(w,camera.Eye,0,east,paint,parts))
        {
            var poly=Array.ConvertAll(face.Points,camera.Project);
            if(poly.Any(q=>q.X<Back))poly=WorldArt.Clip(poly,q=>q.X-Back);
            if(poly.Length>=3&&poly.Any(q=>q.X>250))poly=WorldArt.Clip(poly,q=>250-q.X);
            if(poly.Length>=3&&poly.Any(q=>q.Y< -207))poly=WorldArt.Clip(poly,q=>q.Y+207);
            if(poly.Length>=3&&poly.Any(q=>q.Y>248))poly=WorldArt.Clip(poly,q=>248-q.Y);
            if(poly.Length>=3)result.Add(new(poly,face.Color));
        }
        return result.ToArray();
    }

    // One retained view avoids rebuilding hundreds of faces while the pointer
    // moves across labels. Compared keys include the concrete fitted parts.
    private readonly record struct Pose(string Id,bool East,int Paint,Module Parts,double Turn,double Tilt,double Size);
    [ThreadStatic] private static Pose previous;
    [ThreadStatic] private static ScreenPolygon[]? projected;
    private static void DrawModel(Surface s,CombatSnapshot g,Module parts,int paint,int hit)
    {
        var b=g.Tuning;var w=g.Weapon;bool east=Armory.Machine(g);
        var cam=new Camera(w,east,b);
        s.Box(Back,-207,1004,455,0x0F2231);
        for(int j=0;j<13;j++)
        {
            var shape=Array.ConvertAll(rim,v=>new V(-252+v.X*(498-j*24),20+v.Y*(226-j*12),0));
            s.Faces.Add(new(shape,0x102332+j*0x010202));
        }
        for(int j=0;j<21;j++)for(int k=0;k<9;k++)
            s.Box(-732+j*48,-172+k*48,1.7,1.7,0x345164);
        for(int i=0;i<4;i++)
        {
            int x=i%2==0?Back:249,y=i<2?247:-207;
            s.Box(x-(i%2)*18,y,19,1,Muted);s.Box(x,y-(i<2?18:0),1,19,Muted);
        }
        var key=new Pose(w.Id,east,paint,parts&Mounts.Visible,b.Turn,b.Tilt,b.Size);
        if(projected==null||key!=previous)
        {
            projected=Model(w,east,paint,parts,cam);previous=key;
        }
        s.Faces.AddRange(projected);
        if(w.Shape=="knife")return;
        for(int i=0;i<4;i++)
        {
            var slot=(Socket)i;
            bool available=Mounts.Count(w,slot)>1;
            var target=cam.Pin(i);var caption=Label(i);
            bool active=slot==b.Slot||hit=='1'+i;
            int color=active?Mint:available?Ink:Muted;
            int tone=active?Mint:0x101F2C;
            var lead=new V(target.X,(i%2==0?1:-1)*36+target.Y,0);
            s.Stroke(target,lead,color,active?2:1.2);
            s.Stroke(lead,caption,color,active?2:1.2);
            s.Ring(target,active?13:10,color,Bg);
            if((parts&Mounts.Mask(slot))!=0||slot==Socket.Optic&&w.Id=="aug")s.Disk(target,5,color);
            else if(available){s.Box(target.X-4,target.Y-.75,8,1.5,color);s.Box(target.X-.75,target.Y-4,1.5,8,color);}
            s.Box(caption.X-91,caption.Y-19,182,38,tone);
            s.T(caption.X-78,caption.Y-7,(i+1)+"  "+SlotName(slot,g.Language),17,active?Bg:color);
            if(!available)s.Box(caption.X+66,caption.Y-1,12,2,active?Bg:Muted);
        }
    }
}
