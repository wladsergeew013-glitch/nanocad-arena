namespace CadDustLab;

internal static partial class WorkshopScreen
{
    internal const int Rotate=301,ResetCamera=302,Revert=303;
    private const int MidX=-329;
    private static int InfoBottom(bool expanded)=>expanded?-227:-59;
    private static int ViewBottom(bool expanded)=>InfoBottom(expanded)+35;
    private static int Middle(bool expanded)=>expanded?33:113;
    private readonly record struct Pose(int Unit,bool East,Rig Rig,double Angle,double Tilt,double Zoom,bool Expanded);
    private sealed record Projection(Pose View,ScreenPolygon[] Faces,V[] Targets,V[] Pins);
    // Input and rendering may run on different threads in nanoCAD. Each needs
    // only the last pose. Hover, labels and the match clock never rebuild it.
    [ThreadStatic] private static Projection? lastVehicle;
    internal static bool InModel(V p,bool expanded=false)=>p.X>=-749&&p.X<91&&p.Y>=ViewBottom(expanded)&&p.Y<258;

    private static Projection Project(WorkshopView w,bool east)
    {
        var pose=new Pose(w.Unit,east,w.Shown,w.Angle,w.Tilt,w.Zoom,w.Expanded);
        if(lastVehicle?.View==pose)return lastVehicle;
        int unit=w.Unit;
        var rig=w.Shown;
        double angle=(unit==3?.88:.73)+w.Angle;
        double tilt=Math.Clamp((unit==3?-.46:unit==4&&!east?.26:.37)+w.Tilt,-1.34,1.34);
        V eye=new(Math.Sin(angle)*Math.Cos(tilt),-Math.Cos(angle)*Math.Cos(tilt),Math.Sin(tilt));
        V across=new(Math.Cos(angle),Math.Sin(angle),0),up=eye.Cross(across);
        var mesh=WorldArt.Vehicle(eye*450,east,unit,default,0,0,0,equipment:rig,tagSockets:true);
        double x0=double.MaxValue,x1=double.MinValue,y0=double.MaxValue,y1=double.MinValue;
        foreach(var face in mesh)foreach(var p in face.Points)
        {
            double x=p.Dot(across),y=p.Dot(up);
            x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
        }
        int lower=ViewBottom(w.Expanded);
        double scale=w.Zoom*Math.Min((w.Expanded?612:534)/Math.Max(1,x1-x0),(w.Expanded?418:263)/Math.Max(1,y1-y0));
        V Canvas(V p)=>new(MidX+(p.Dot(across)-(x0+x1)*.5)*scale,Middle(w.Expanded)+(p.Dot(up)-(y0+y1)*.5)*scale,0);
        var faces=new List<ScreenPolygon>(384);
        foreach(var face in mesh)
        {
            V[] pts=Array.ConvertAll(face.Points,Canvas);
            if(w.Zoom>1)
            {
                if(pts.Any(p=>p.X< -687))pts=WorldArt.Clip(pts,p=>p.X+687);
                if(pts.Length>=3&&pts.Any(p=>p.X>29))pts=WorldArt.Clip(pts,p=>29-p.X);
                if(pts.Length>=3&&pts.Any(p=>p.Y<lower))pts=WorldArt.Clip(pts,p=>p.Y-lower);
                if(pts.Length>=3&&pts.Any(p=>p.Y>257))pts=WorldArt.Clip(pts,p=>257-p.Y);
            }
            if(pts.Length>=3)faces.Add(new(pts,face.Color,face.FaceId));
        }
        var slots=Rig.Sockets(unit,east);
        var targets=new V[slots.Length];
        var pins=new V[slots.Length];
        for(int i=0;i<slots.Length;i++)
        {
            int slot=slots[i];
            V q=Hardpoint.Center(unit,east,slot,rig.Main.Kind);
            if(Rig.Bastion(unit,east)&&slot!=4)q+=new V(14,0,0);
            else if(slot is >=1 and <=3&&rig.At(slot).Kind!=0)q+=new V(6,0,0);
            V pos=Canvas(q);
            targets[i]=new(Math.Clamp(pos.X,-684,26),Math.Clamp(pos.Y,lower+2,253),0);
        }
        Spread(targets,pins,w.Expanded);
        return lastVehicle=new(pose,faces.ToArray(),targets,pins);
    }

    // Keep the large click targets clear of the model. The real attachment
    // stays visible even when two sockets line up along the view axis.
    private static void Spread(V[] points,V[] pins,bool expanded)
    {
        var order=Enumerable.Range(0,points.Length).OrderBy(i=>points[i].X).ToArray();
        int split=order.Length/2;
        for(int bank=0;bank<2;bank++)
        {
            int first=bank==0?0:split,count=bank==0?split:order.Length-split;
            var sorted=order.Skip(first).Take(count).OrderBy(i=>points[i].Y).ToArray();
            for(int j=0;j<count;j++)
            {
                double y=count==1?Math.Clamp(points[sorted[j]].Y,42,164):
                    count==2?42+126*j:11+100*j;
                if(expanded)y=count==1?Math.Clamp(points[sorted[j]].Y,-122,150):
                    count==2?-102+260*j:-135+168*j;
                pins[sorted[j]]=new(bank==0?expanded?-660:-628:expanded?2:-30,y,0);
            }
        }
    }

    internal static V Anchor(WorkshopView w,bool east,int index)=>Project(w,east).Targets[index];
    internal static V Pin(WorkshopView w,bool east,int index)=>Project(w,east).Pins[index];

    private static bool Inside(V[] a,V p)
    {
        bool hit=false;
        for(int i=0,j=a.Length-1;i<a.Length;j=i++)
            if((a[i].Y>p.Y)!=(a[j].Y>p.Y)&&p.X<(a[j].X-a[i].X)*(p.Y-a[i].Y)/(a[j].Y-a[i].Y)+a[i].X)
                hit=!hit;
        return hit;
    }

    internal static int Action(V p,WorkshopView w,bool built,bool east)
    {
        if(!w.Locked&&p.X>=575&&p.X<752&&p.Y>=-413&&p.Y< -343)return Revert;
        int info=InfoBottom(w.Expanded);
        if(p.X>=-749&&p.X<91&&p.Y>=info&&p.Y<info+35)
            return p.X>=-548&&p.X< -382?'X':0;
        if(!InModel(p,w.Expanded))
            return Hit(p,w.Unit,w.Slot,built,w.Offer.Action==WorkshopAction.Pending,east);
        int hit=0;
        if(p.Y>=Middle(w.Expanded)-69&&p.Y<Middle(w.Expanded)+11)
        {
            if(p.X< -694)return 37;
            if(p.X>=37)return 39;
        }
        if(p.X>=-741&&p.X< -626&&p.Y>=196&&p.Y<247)return ResetCamera;
        var image=Project(w,east);
        for(int i=0;i<image.Pins.Length;i++)
            if((p-image.Pins[i]).Length<=20)return '1'+i;
        double nearest=13;
        for(int i=0;i<image.Targets.Length;i++)
        {
            double gap=(p-image.Targets[i]).Length;
            if(gap<nearest){nearest=gap;hit='1'+i;}
        }
        if(hit!=0)return hit;
        // Frontmost visible surface wins. A gun behind a hull cannot be
        // picked through that hull, but its numbered target stays reachable.
        for(int i=image.Faces.Length-1;i>=0;i--)
        {
            var face=image.Faces[i];
            if(!Inside(face.Points,p))continue;
            int index=Array.IndexOf(Rig.Sockets(w.Unit,east),face.FaceId);
            return index<0?Rotate:'1'+index;
        }
        return Rotate;
    }

    private static readonly V[] circle=Enumerable.Range(0,20).Select(i=>
        new V(Math.Cos(i*Math.Tau/20),Math.Sin(i*Math.Tau/20),0)).ToArray();
    private static void DrawGarage(List<ScreenPolygon> shapes,List<ScreenLabel> labels,WorkshopView w,bool east,UiLanguage lang,int hover)
    {
        void R(double x,double y,double width,double height,int c)=>PortHud.Box(shapes,x,y,width,height,c);
        void T(double x,double y,string value,double size,int color,string? hint=null)=>
            labels.Add(new(new(x,y,90),value,size,color){Tooltip=hint});
        void Stroke(V a,V b,int color,double width=1.5)
        {
            if((a-b).Length<.05)return;
            V d=new V(a.Y-b.Y,b.X-a.X,0).Unit*(width*.5);
            shapes.Add(new(new[]{a+d,b+d,b-d,a-d},color));
        }
        void Disk(V point,double radius,int color)=>shapes.Add(new(Array.ConvertAll(circle,u=>point+u*radius),color));
        string L(string a,string b)=>lang.Pick(a,b);
        int[] slots=Rig.Sockets(w.Unit,east);
        var image=Project(w,east);
        int focus=hover-'1';
        int pointing=(uint)focus<slots.Length?slots[focus]:-1;
        int mid=Middle(w.Expanded),lower=ViewBottom(w.Expanded);
        R(-749,w.Expanded?-230:-127,840,w.Expanded?547:444,0x0C1E2D);
        for(int band=0;band<7;band++)
            shapes.Add(new(Array.ConvertAll(circle,t=>new V(MidX+t.X*(354-band*37),mid+t.Y*((w.Expanded?219:142)-band*12),0)),
                0x0D2233+band*0x010303));
        int rows=w.Expanded?5:3;
        for(int i=-9;i<=9;i++)for(int j=-rows;j<=rows;j++)R(MidX+40*i,mid+j*40,1.6,1.6,0x335369);
        for(int k=0;k<3;k++)
        {
            V Rim(int i)=>new(MidX+Math.Cos(i*Math.Tau/64)*(235+45*k),lower+35+Math.Sin(i*Math.Tau/64)*(22+5*k),0);
            for(int i=0;i<64;i++)
                if(k<2||i%3!=0)Stroke(Rim(i),Rim(i+1),k==0?0x325267:0x233F51,1.2);
        }
        foreach(var face in image.Faces)
        {
            if(pointing>=0&&face.FaceId==pointing)
            {
                int tint=0;
                for(int n=0;n<24;n+=8)tint|=(((face.Color>>n&255)*2+(mint>>n&255))/3)<<n;
                shapes.Add(face with{Color=tint});
            }
            else shapes.Add(face);
        }
        for(int i=0;i<slots.Length;i++)
        {
            V target=image.Targets[i],pin=image.Pins[i];
            V elbow=pin+new V(pin.X<MidX?41:-41,0,0);
            bool active=i==focus||slots[i]==w.Slot;
            int c=i==focus?ink:w.Dirty(slots[i])?gold:active?mint:0x819EB5;
            if(active){Stroke(pin,elbow,bg,3);Stroke(elbow,target,bg,3);}
            Stroke(pin,elbow,c,active?2:1.2);
            Stroke(elbow,target,c,active?2:1.2);
        }
        for(int i=0;i<slots.Length;i++)
        {
            int socket=slots[i];bool selected=socket==w.Slot;
            V p=image.Pins[i],target=image.Targets[i];
            bool dirty=w.Dirty(socket),hot=i==focus;
            int c=hot?ink:dirty?gold:selected?mint:0xBFDAF0;
            Disk(target,9,bg);
            Disk(target,7,c);
            bool empty=socket is >=1 and <=3&&!Rig.Bastion(w.Unit,east)&&w.Shown.At(socket).Kind==0;
            if(empty)
            {
                R(target.X-4,target.Y-1,8,2,bg);R(target.X-1,target.Y-4,2,8,bg);
            }
            else Disk(target,4,bg);
            Disk(p,21,bg);
            Disk(p,hot?20:18,c);
            bool filled=selected||hot;
            if(!filled)Disk(p,16,bg);
            if(selected||hot)
            {
                R(p.X-1,p.Y-24,2,8,c);
                R(p.X-1,p.Y+16,2,8,c);
            }
            string? hint=hot?Rig.Socket(socket,w.Unit,east,lang)+"    /    "+
                Rig.Name(socket,w.Shown.At(socket).Kind,w.Unit,lang,east)+
                L("     ЛКМ  выбрать крепление","     LMB  select mount"):null;
            T(p.X-5.3,p.Y-7,(i+1).ToString(),18,filled?bg:c,hint);
        }
        for(int j=0;j<2;j++)
        {
            int sign=j==0?1:-1;
            int x=j==0?-748:37;
            bool hot=hover==(j==0?37:39);
            R(x,mid-69,53,80,hot?0x294760:0x142C3E);
            Stroke(new(x+26+sign*7,mid-15,0),new(x+26-sign*7,mid-29,0),hot?mint:soft,3);
            Stroke(new(x+26-sign*7,mid-29,0),new(x+26+sign*7,mid-43,0),hot?mint:soft,3);
        }
        bool reset=hover==ResetCamera;
        R(-741,196,115,51,reset?0x28455D:card);
        int inkReset=reset?mint:soft;
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
        {
            R(-717+i*10-(i>0?6:0),221+j*10,8,2,inkReset);
            R(-717+i*10,221+j*10-(j>0?6:0),2,8,inkReset);
        }
        T(-692,215,(int)Math.Round(w.Zoom*100)+"%",16,inkReset,reset?L("Сбросить ракурс и масштаб   /   Backspace","Reset angle and zoom   /   Backspace"):null);
    }
}
