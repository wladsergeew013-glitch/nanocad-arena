namespace CadDustLab;

// Icons stay upright at both scales. Small notches use cutouts in the same
// colour as the background, so they also survive the CAD polygon batching.
internal static partial class MapIcons
{
    private const int Ink=0x071421,White=0xF5FAFF,Gold=0xFFDC76;
    private static readonly V[] Circle=Enumerable.Range(0,12)
        .Select(i=>new V(Math.Cos(Math.PI*i/6),Math.Sin(Math.PI*i/6),0)).ToArray();
    internal static void Stronghold(List<ScreenPolygon> list,List<ScreenLabel> labels,
        TacticalView view,bool east,string name,V pointer)
    {
        int color=Banner.Color(east);
        V p=view.Plot(Strongholds.Position(east));
        void Box(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        if(view.BaseTag(east) is {} tag)
        {
            bool hovered=view.OverBaseTag(pointer,east)||(pointer-p).Length<=15;
            const double w=TacticalView.TagHalfWidth,h=TacticalView.TagHalfHeight;
            int tone=hovered?White:color;
            DraftGeometry.AddLine(list,p,tag,Ink,5);
            DraftGeometry.AddLine(list,p,tag,tone,1.8);
            Box(tag.X-w,tag.Y-h,2*w,2*h,Ink);
            Box(tag.X-w+1,tag.Y-h+1,2*w-2,2*h-2,hovered?tone:0x142C3B);
            Box(tag.X+(tag.X>p.X?w-4:-w),tag.Y-h,4,2*h,tone);
            labels.Add(new(new V(tag.X-name.Length*5.2,tag.Y-6.5,90),name,17,hovered?Ink:tone));
        }
        var core=view.Plot(Strongholds.Core(east));
        if(view.Inside(core))Crystal(list,core,view.Level==0?7:12,color);
        if(view.Inside(p))
        {
            Box(p.X-15,p.Y-15,30,30,Ink);
            Box(p.X-12,p.Y-12,24,24,color);
            Box(p.X-8,p.Y-8,16,16,Ink);
            Box(p.X-5,p.Y-4,10,6,color);
            Box(p.X-2,p.Y+2,4,3,color);
        }
    }
    internal static void Cruiser(List<ScreenPolygon> list,V p,double size,bool east)
    {
        int color=Banner.Color(east);
        void Hull(double r,int c)
        {
            V Point(double x,double y)=>p+new V((east?-1:1)*x*r,y*r,0);
            for(int k=-1;k<=1;k+=2)
            {
                if(east)
                    list.Add(new(new[]{Point(-1.16,.41*k),Point(-.4,.74*k),Point(.59,.53*k),Point(1.33,.16*k),
                        Point(.11,.24*k),Point(-.26,.4*k)},c));
                else
                    list.Add(new(new[]{Point(-1,.16*k),Point(-1,.65*k),Point(-.53,.65*k),Point(.3,.34*k),
                        Point(1.02,.16*k)},c));
            }
            list.Add(new(new[]{Point(-1,-.18),Point(.57,-.23),Point(1.32,0),Point(.57,.23),Point(-1,.18)},c));
        }
        Hull(size+3,Ink);Hull(size,color);
        PortHud.Box(list,p.X-size*.34,p.Y-size*.08,size*.68,size*.16,Ink);
    }
    internal static void Crystal(List<ScreenPolygon> list,V p,double r,int color)
    {
        void Gem(double k,int c)=>list.Add(new(new[]{p+new V(0,k,0),p+new V(k,0,0),
            p+new V(0,-k,0),p+new V(-k,0,0)},c));
        Gem(r+2,Ink);Gem(r,color);Gem(r*.53,Ink);Gem(r*.25,White);
    }
    internal static void Supplies(List<ScreenPolygon> list,V p,double s,bool med,int color)
    {
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,p.X+x*s,p.Y+y*s,w*s,h*s,c);
        R(-1.25,-1.25,2.5,2.5,Ink);
        if(med)
        {
            R(-.28,-1,.56,2,color);
            R(-1,-.28,2,.56,color);
        }
        else
        {
            for(int j=-1;j<=1;j++)R(j*.68-.2,-.48,.4,1.35,color);
            R(-.94,-1,1.88,.27,color);
        }
    }
    // A resupply box may be placed on the flag itself. Keep both symbols
    // readable. The leader ends on the true ground location at all scales.
    internal static V StockPosition(List<ScreenPolygon> list,V ground,bool medical,
        Sector[] sectors,Func<V,V> plot,bool small,TacticalView view=default)
    {
        V anchor=plot(ground);
        if(!small&&!view.Inside(anchor))return anchor;
        double radius=small?19:31;
        foreach(var site in sectors)
        {
            V center=plot(site.Center),d=anchor-center;
            if(Math.Abs(d.X)>=radius||Math.Abs(d.Y)>=radius)continue;
            double sign=medical?-1:1;
            var point=new V(center.X+sign*radius,anchor.Y,0);
            if(!small&&(point.X<view.XMin+13||point.X>view.XMax-13))
                point=new V(center.X-sign*radius,anchor.Y,0);
            DraftGeometry.AddLine(list,anchor,point,0x8097A9,1.3);
            return point;
        }
        return anchor;
    }
    internal static void Stock(List<ScreenPolygon> list,V p,CacheBox box,double time,double size)
    {
        int c=box.Launcher?0x7CE3FF:box.Health?0xFF7667:Gold;
        if(box.Ready>time)Signal(list,p,size*1.6,c,time);
        if(!box.Launcher){Supplies(list,p,size,box.Health,c);return;}
        Disc(list,p,size*1.45,Ink);
        V At(double x,double y)=>p+new V(x*size,y*size,0);
        list.Add(new(new[]{At(0,1.22),At(.39,.54),At(.39,-.36),At(.81,-.96),At(0,-.7),
            At(-.81,-.96),At(-.39,-.36),At(-.39,.54)},c));
        DraftGeometry.AddLine(list,At(0,-.87),At(0,-1.25),Gold,size*.33);
    }
    internal static void Contact(List<ScreenPolygon> list,V p,Sighting sight,double time,double size)
    {
        int tint=sight.Visible?0xFF634D:time-sight.At<.9?0xCE8672:0x986F6C;
        void Diamond(double r,int c)=>list.Add(new(new V[]{p+new V(0,r,0),p+new V(r,0,0),p-new V(0,r,0),p-new V(r,0,0)},c));
        Diamond(size+1.6,Ink);Diamond(size,tint);
        if(!sight.Visible)Diamond(size*.59,Ink);
    }
    internal static void Charge(List<ScreenPolygon> list,V spot,ChargeState state,double time,double scale)
    {
        bool live=state==ChargeState.Planted,lost=state==ChargeState.LastSeen,down=state==ChargeState.Dropped;
        int light=live?0xFF7051:down?0x70F4DA:lost?0xB1A28B:Gold;
        V p=spot+new V(16*scale,9*scale,0);
        void R(double x,double y,double w,double h,int c)=>PortHud.Box(list,p.X+x*scale,p.Y+y*scale,w*scale,h*scale,c);
        DraftGeometry.AddLine(list,spot,p,light,2*scale);
        if(live)Signal(list,p,12*scale,light,time);
        Disc(list,p,11*scale,Ink);Disc(list,p,8*scale,light);Disc(list,p,5*scale,Ink);
        R(-4,7,8,4,light);R(-1,11,3,4,light);R(1,13,6,2,light);
        R(6,12,4,4,lost?light:live&&Math.Sin(time*14)<0?light:White);
        if(lost){R(-3,2,5,2,light);R(1,0,2,3,light);R(-1,-1,3,2,light);R(-1,-4,2,2,light);}
        else if(down){R(-1,-1,2,5,White);R(-3,-1,6,2,White);R(-1,-3,2,2,White);R(-9,-14,18,3,light);}
        else if(live){R(-1,-1,2,5,White);R(-1,-1,4,2,White);}
        else Disc(list,p,2.4*scale,White);
    }
    private static void Disc(List<ScreenPolygon> list,V p,double r,int color)
    {
        var rim=new V[Circle.Length];
        for(int i=0;i<rim.Length;i++)rim[i]=p+Circle[i]*r;
        list.Add(new(rim,color));
    }
    internal static void Care(List<ScreenPolygon> list,V p,double r,bool east,int color)
    {
        Disc(list,p,r+2,Ink);
        Disc(list,p,r,color);
        if(!east)
        {
            PortHud.Box(list,p.X-.65*r,p.Y-.18*r,1.30*r,.36*r,Ink);
            PortHud.Box(list,p.X-.18*r,p.Y-.65*r,.36*r,1.30*r,Ink);
            return;
        }
        // Open jaw and offset shaft distinguish the Collective at radar scale.
        void Line(double x,double y,double u,double v)=>
            DraftGeometry.AddLine(list,p+new V(x*r,y*r,0),p+new V(u*r,v*r,0),Ink,.32*r);
        Line(-.53,-.52,.25,.26);
        Line(.17,.13,.69,.22);
        Line(.13,.17,.22,.69);
    }
    internal static void Signal(List<ScreenPolygon> list,V p,double r,int c,double time)
    {
        double f=time*1.1%1;
        double d=r+1+r*.60*f,w=r*.59,t=r<12?1.6:2.6;
        for(int i=-1;i<=1;i+=2)
        for(int j=-1;j<=1;j+=2)
        {
            double x=p.X+i*d,y=p.Y+j*d;
            PortHud.Box(list,x-(i>0?w:0),y-t/2,w,t,c);
            PortHud.Box(list,x-t/2,y-(j>0?w:0),t,w,c);
        }
    }
    internal static void Capture(List<ScreenPolygon> list,V p,Sector site,CombatSnapshot g,int radius)
    {
        int side=g.PlayerTeam==Team.CT?-1:1;
        bool danger=site.Contested||site.Capturing==-side&&(site.Owner==side||g.Seen(site.Center));
        if(!danger&&site.Capturing!=side)return;
        int color=danger?0xFF7044:0xFFE380;
        Signal(list,p,radius,color,g.Time);
        if(site.Capturing==0)return;
        double w=radius*2.35;
        double progress=site.Owner==0?Math.Abs(site.Lift):1-Math.Abs(site.Lift);
        PortHud.Box(list,p.X-w*.5,p.Y-radius-8,w,4,0x061625);
        PortHud.Box(list,p.X-w*.5,p.Y-radius-8,w*progress,4,color);
    }

    internal static void Infantry(List<ScreenPolygon> list,V p,double r,int color,bool selected=false)
    {
        if(selected)Disc(list,p,r+4,Gold);
        Disc(list,p,r+1.6,Ink);Disc(list,p,r,color);
        if(r>=6)
        {
            Disc(list,p+new V(0,r*.26,0),r*.33,Ink);
            PortHud.Box(list,p.X-r*.56,p.Y-r*.54,r*1.12,r*.37,Ink);
        }
    }
    internal static void Vehicle(List<ScreenPolygon> list,V p,double size,int type,int color,bool empty=false,bool selected=false)
    {
        double k=size*.1;
        V Pos(double x,double y)=>p+new V(x*k,y*k,0);
        void Rect(double x,double y,double w,double h,int c)
            =>PortHud.Box(list,p.X+x*k,p.Y+y*k,w*k,h*k,c);
        if(selected)Disc(list,p,size+4,White);
        Disc(list,p,size+1.65,Ink);
        if(type==3)
        {
            // Swept wing, tail and cockpit.
            list.Add(new(new[]{Pos(-2,4),Pos(-10,-2),Pos(-10,-5),Pos(0,-2),Pos(10,-5),Pos(10,-2),Pos(2,4)},color));
            list.Add(new(new[]{Pos(0,10),Pos(2.5,5),Pos(1,-5),Pos(5,-9),Pos(-5,-9),Pos(-1,-5),Pos(-2.5,5)},color));
            Rect(-.95,1,1.9,4,Ink);
        }
        else if(type==4)
        {
            Rect(-7,-1,14,9,color);Rect(-4,3,8,2,Ink);
            Rect(-8,-8,5,8,color);Rect(3,-8,5,8,color);
        }
        else if(type==2)
        {
            Rect(-8,-6,3.8,12,color);Rect(4.2,-6,3.8,12,color);
            Rect(-3,-8,6,13,color);Rect(-1.3,4,2.6,6,color);
            Rect(-1.65,-4,3.3,4,Ink);
        }
        else
        {
            Rect(-4,-7,8,14,color);Rect(-3,1,6,2.5,Ink);
            for(int n=-1;n<=1;n+=2)
            {
                Rect(n*6.4-1.6,-6.5,3.2,5,color);
                Rect(n*6.4-1.6,1.5,3.2,5,color);
            }
        }
        if(empty)
        {
            Rect(2,-11,11,6,Ink);Rect(3,-9.6,9,3.2,Gold);
        }
    }

    // Give the door and the flag their own hit areas when a unit is parked on top.
    internal static V Offset(BaseView v,Sector[] flags)
    {
        int side=v.East?-1:1;
        if((v.Position-Strongholds.Bay(v.East)).Length<166)return new(side*31,0,0);
        foreach(var f in flags)if((v.Position-f.Center).Length<194)
            return new(v.Position.X>=f.Center.X?33:-33,0,0);
        return default;
    }
}
