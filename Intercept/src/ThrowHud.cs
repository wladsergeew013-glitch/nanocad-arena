namespace CadDustLab;

internal static class ThrowHud
{
    private const int Dark=0x091725,Paper=0xF5FAFC,Mint=0x66F0D8,Heat=0xFF6950;
    private static void Stroke(List<ScreenPolygon> list,V a,V b,int color,double half,byte opacity=255)
    {
        if(Math.Max(a.X,b.X)<-800||Math.Min(a.X,b.X)>800||Math.Max(a.Y,b.Y)<-450||Math.Min(a.Y,b.Y)>450)return;
        var d=b-a;
        if(d.Length<.05)return;
        var side=new V(d.Y,-d.X,0).Unit*half;
        ViewModels.AddPanel(list,new(new[]{a+side,b+side,b-side,a-side},color){Opacity=opacity});
    }

    private static void Ring(List<ScreenPolygon> list,V p,double radius,int c,int n,double half,double progress=1)
    {
        int count=(int)Math.Ceiling(n*progress);
        V At(int i)=>p+new V(Math.Sin(i*Math.Tau/n),Math.Cos(i*Math.Tau/n),0)*radius;
        for(int i=0;i<count;i++)Stroke(list,At(i),At(i+1),c,half);
    }

    // Draw the forecast before the hands and the rest of the HUD. A trajectory
    // uses only map contacts. It never gives away concealed infantry.
    internal static void Guide(List<ScreenPolygon> list,CombatSnapshot game,V eye,V forward,V right,V up,double focal)
    {
        if(game.BeltGrenades.Path is not {Length:>1} marks)return;
        int accent=Payloads.Color(game.BeltGrenades.Kind,Armory.Machine(game));
        V? Project(V point)
        {
            V d=point-eye;
            double depth=d.Dot(forward);
            if(depth<11)return null;
            return new V(focal*d.Dot(right)/depth,focal*d.Dot(up)/depth,0);
        }
        V? previous=null,lastRing=null;
        V? finish=Project(marks[^1].Point);
        int legs=0;
        for(int i=0;i<marks.Length;i++)
        {
            var point=Project(marks[i].Point);
            if(point!=null&&previous==null&&i==1&&!game.ShoulderView)
            {
                var a0=marks[0].Point;
                // Subdivide the first chord near the lens, where a six
                // centimetre step on screen can be lost to near clipping.
                var mid=Project(a0+(marks[i].Point-a0)*.62);
                if(mid is {} start&&Math.Abs(start.X)<610&&Math.Abs(start.Y)<320)previous=start;
            }
            if(point is {} b&&previous is {} a)
            {
                V d=b-a;
                if(d.Length>1.3)
                {
                    int n=Math.Clamp((int)(d.Length/18),1,35);
                    for(int k=0;k<n;k++)
                    {
                        V p=a+d*((k+.065)/n),q=a+d*((k+.79)/n);
                        Stroke(list,p,q,Dark,2.52,174);
                        Stroke(list,p,q,legs==0?Paper:accent,1.21);
                    }
                }
                if(marks[i].Bounce&&i+1<marks.Length&&legs++<3&&
                   (finish==null||(finish.Value-b).Length>24)&&(lastRing==null||(lastRing.Value-b).Length>16))
                {
                    lastRing=b;
                    Ring(list,b,5.1,Dark,10,2.53);
                    Ring(list,b,5.1,accent,10,1.36);
                }
            }
            previous=point;
        }
        if(previous is not {} p0)return;
        bool near=(marks[^1].Point-game.PlayerEye).Length<Payloads.Radius(game.BeltGrenades.Kind);
        if(near)accent=Heat;
        Ring(list,p0,11,Dark,18,2.5);
        Ring(list,p0,11,accent,18,1.4);
        for(int i=0;i<4;i++)
        {
            var axis=new V(Math.Cos(Math.PI*i/2),Math.Sin(Math.PI*i/2),0);
            Stroke(list,p0+axis*9,p0+axis*18,Dark,3);
            Stroke(list,p0+axis*9,p0+axis*18,accent,1.5);
        }
        Stroke(list,p0-new V(1.7,0,0),p0+new V(1.7,0,0),Paper,1.7);
    }

    internal static void Readout(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var belt=game.BeltGrenades;var pose=belt.Hand;
        var lang=game.Language;
        bool east=Armory.Machine(game);
        string L(string a,string b)=>lang.Pick(a,b);
        void Text(double x,double y,string s,double h,int c=Paper)=>labels.Add(new(new V(x,y,90),s,h,c));
        void Box(double x,double y,double w,double h,int c)=>PortHud.Box(list,x,y,w,h,c);
        var tint=Payloads.Color(belt.Kind,east);
        bool hasPin=belt.Kind==Payload.Fragment;
        bool danger=pose.Armed&&pose.Timer<=1.05;
        bool cast=pose.Swing>0;
        int rgb=danger?Heat:pose.Armed?0xFFBC55:tint;
        const int baseY=-406;
        Box(-227,baseY,454,76,Dark);
        Box(-227,baseY,4,76,rgb);
        Box(-211,baseY+35,35,27,rgb);
        Text(-199,baseY+39,"G",17,Dark);
        Text(-162,baseY+38,Payloads.Name(belt.Kind,east,lang),20);
        if(pose.Armed)
        {
            double left=pose.Timer/Payloads.Fuse(belt.Kind);
            Text(104,baseY+36,pose.Timer.ToString("0.0")+L(" с"," s"),22,rgb);
            var p=new V(191,baseY+46,0);
            Ring(list,p,15,0x293F50,30,2.5);
            Ring(list,p,15,rgb,30,2.5,left);
            Box(p.X-1,p.Y-1,2.5,10,rgb);
            Box(p.X,p.Y-1,6,2.5,rgb);
            Box(-223,baseY,450*left,4,rgb);
        }
        else
        {
            var tag=Payloads.Tag(belt.Kind,lang);
            Text(201-tag.Length*9.5,baseY+40,tag,15,rgb);
        }
        string action=cast?L("Бросок","Throwing"):
            pose.Pin>0?danger?L("Отпусти ЛКМ сейчас!","Release LMB now!"):L("Отпусти ЛКМ, чтобы бросить","Release LMB to throw"):
            hasPin?L("ЛКМ   Выдернуть чеку     ПКМ   Убрать","LMB   Pull pin          RMB   Stow"):
            L("ЛКМ   Замах              ПКМ   Убрать","LMB   Wind up          RMB   Stow");
        Text(-208,baseY+10,action,16,danger?Heat:0xBECDDB);
        if(belt.Path is {Length:>1} arc)
        {
            double d=(arc[^1].Point-game.PlayerEye).Length;
            string range=(d/36).ToString("0.#")+L(" м"," m");
            Text(207-range.Length*10,baseY+9,range,16,d<Payloads.Radius(belt.Kind)?Heat:Mint);
        }
    }

    internal static void Danger(Scene scene,List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game,V eye,V right,V forward)
    {
        if(game.Thrown.Length==0)return;
        double limit=1.38*game.Career.Rate(CareerRole.Assault,true);
        double best=limit;
        V offset=default;
        foreach(var c in game.Thrown)
        {
            if(c.Side==(game.PlayerTeam==Team.CT?-1:1)&&c.OwnerId!=game.Viewer)continue;
            var d=c.Point-eye;
            double urgency=d.Length/Payloads.Radius(c.Kind);
            if(urgency>=best||c.Age<.15||scene.Trace(eye,c.Point)<.999)continue;
            best=urgency;offset=d;
        }
        if(best>=limit)return;
        var dir=new V(offset.Dot(right),offset.Dot(forward),0).Unit;
        if(dir.Length<.9)dir=new(0,-1,0);
        V p=dir*159,side=new(-dir.Y,dir.X,0);
        var warn=Math.Sin(game.Time*17)>.32?0xFFC864:Heat;
        list.Add(new(new[]{p+dir*33,p+side*13+dir*17,p+dir*20-side*13},warn));
        Ring(list,p,13,Dark,16,6);
        Ring(list,p,16,warn,16,1.9);
        PortHud.Box(list,p.X-10,p.Y-10,20,20,Dark);
        labels.Add(new(new V(p.X-6,p.Y-10,90),"!",20,Paper));
    }
}
