namespace CadDustLab;
internal static partial class WorldArt
{
    internal static V[] Clip(V[] points,Func<V,double> distance)
    {
        if(points.Length==0)return points;
        var result=new List<V>(points.Length+1);V a=points[^1];double da=distance(a);
        foreach(var b in points)
        {
            double db=distance(b);
            if((da<0)!=(db<0))result.Add(a+(b-a)*(da/(da-db)));
            if(db>=0)result.Add(b);
            a=b;da=db;
        }
        return result.ToArray();
    }
    // One wrist socket, common to the shoulder camera and the near view.
    private static void EdgeMount(Mesh m,int model,int sign,V wrist,V forward,V right,int light,bool detail)
    {
        const int carbon=0x142436,gunmetal=0x45607B,steel=0x9FBCCD;
        V side=right*sign;
        V P(double along,double outwards=0,double up=0)=>wrist+forward*along+side*outwards+Z*up;
        m.Round(P(-3),P(2),right,4.1,3.8,carbon,.91);
        m.Round(P(1),P(2),right,4.2,3.9,light);
        m.Part(P(2),P(8,0,1),right,4.6,3.3,gunmetal,.73);
        if(detail)
        {
            m.Part(P(1,0,3.8),P(8,0,3.9),right,2.7,.54,carbon,.77);
            m.Part(P(2,0,4.35),P(6,0,4.5),right,1.3,.28,light,.45);
        }
        if(model>0&&sign<0)
        {
            for(int i=-1;i<=1;i+=2)m.Part(P(6,i*2),P(11,i,-2),right,1.4,1.8,steel,.23);
            return;
        }
        if(model==0)
        {
            for(int i=-1;i<=1;i+=2)
            {
                V tip=P(i>0?23:29,i*1.6-5,11);
                m.Part(P(5,2*i,1),tip,right,1.85,3.4,steel,.04);
                m.Part(P(7,2*i,4.1),tip+Z*.35,right,1.4,.62,light,.09);
                if(detail)m.Part(P(6,2*i,3),tip-Z*1.9,right,.86,1.45,gunmetal,.02);
            }
        }
        else if(model==1)
        {
            V haft=P(27,-5,9),tip=P(46,-11,16);
            m.Round(P(5,0,1),P(13,-1.8,4),right,3.5,3.5,carbon,.72);
            m.Round(P(8,-.7,2),P(10,-1,3),right,3.4,3.4,light,.84);
            m.Round(P(5,0,1),haft,right,2.1,2.1,gunmetal,.74);
            m.Round(P(17,-2.8,5.4),P(20,-3.3,6.4),right,2.35,2.35,light,.9);
            m.Part(haft,tip,right,4.6,3.3,steel,.02);
            m.Part(haft+Z*3,tip+Z*.2,right,2.6,.93,light,.02);
            m.Part(haft,tip+Z*1.6,right,1.8,3.8,gunmetal,.05);
            if(detail)m.Part(haft+Z*3.9,tip+Z*.9,right,.65,.25,light,.1);
            m.Part(haft-side*3,haft-forward*5-side*5-Z*2,right,1.6,2,light,.1);
        }
        else
        {
            m.Round(P(6,-1,1),P(19,-4,6),right,3.5,3.5,steel);
            m.Part(P(8,0,1),P(23,-5,7),right,3,4,carbon,.9);
            m.Part(P(8,0,5),P(19,-3,10),right,2.1,1.3,gunmetal,.64);
            m.Part(P(8,0,6.35),P(19,-3,11),right,.91,.2,light,.65);
            m.Part(P(13,-3,4),P(26,-7,9),right,3.7,6.4,gunmetal,1.26);
            m.Part(P(25,-7,9),P(31,-10,11),right,4.9,8.2,steel,.69);
            m.Part(P(30,-10,11),P(34,-11,13),right,3.6,6.1,light,.14);
            m.Part(P(14,-3,10),P(26,-7,17),right,3.6,.95,light,1.24);
            if(detail)for(int i=0;i<3;i++)m.Part(P(17+i*3,-8-i,5+i),P(19+i*3,-8.6-i,10+i),right,.65,.82,carbon);
        }
    }

    // Cache these three side views in the shop. The battle and the gallery
    // use exactly the same emitter, cutting edge and power rails.
    internal static ScreenPolygon[] EdgeCard(int model)
    {
        var right=new V(1,0,0);
        V sight=new(.91,-.22,.35);
        V axis=sight.Cross(Z).Unit;
        V up=axis.Cross(sight).Unit;
        var m=new Mesh(sight*180,-2151);
        EdgeMount(m,model,1,default,new V(0,1,0),right,0x78FFF2,true);
        V Project(V p)=>new(-axis.Dot(p),up.Dot(p),0);
        var panels=m.Sorted().Select(q=>new ScreenPolygon(q.Points.Select(Project).ToArray(),q.Color)).ToArray();
        var points=panels.SelectMany(q=>q.Points).ToArray();
        double left=points.Min(v=>v.X),bottom=points.Min(v=>v.Y);
        double width=points.Max(v=>v.X)-left,height=points.Max(v=>v.Y)-bottom;
        double scale=Math.Min(215/width,73/height);
        V center=new(left+width/2,bottom+height/2,0),anchor=new(-581+349*model,139,0);
        return panels.Select(q=>new ScreenPolygon(q.Points.Select(p=>anchor+(p-center)*scale).ToArray(),q.Color)).ToArray();
    }

    internal static void EdgeView(List<ScreenPolygon> output,CombatSnapshot game)
    {
        var m=new Mesh(default,-2150);
        int model=game.EdgeKit;
        double beat=game.EdgeMotion;
        double sway=Math.Sin(game.WalkPhase*Math.Tau)*Math.Min(1,game.MoveSpeed/180);
        V right=new(1,0,0);
        for(int s=model==0?-1:1;s<=1;s+=2)
        {
            V side=right*s;
            double arc=model==2?.4+beat*.5:.22+beat*.075;
            var forward=new V(-s*arc,1,model==0?.055:-.025).Unit;
            V wrist=new(s*(19-beat*(model==2?17:8)+sway),34+(model==1?13:9)*beat,
                        -17+beat*6+s*sway);
            V elbow=new(s*20,13,-21);
            m.Round(elbow,wrist,right,6.1,4.6,0x101F2F,.72);
            V arm=wrist-elbow;
            V ridge=right.Cross(arm).Unit;
            V At(double t,double offset,double z)=>elbow+arm*t+side*offset+ridge*z;
            m.Part(At(0,0,3),At(.53,0,3),right,5.6,2.9,0x405976,.86);
            m.Part(At(.51,0,3),At(.56,0,3),right,5,2.6,0x7CF9EE,.96);
            m.Part(At(.58,0,3),At(.89,0,2.7),right,5.2,2.9,0x547495,.7);
            m.Part(At(.58,0,5.95),At(.86,0,4.96),right,3.7,.52,0x22334D,.45);
            m.Part(At(.22,0,6.05),At(.47,0,5.7),right,2.7,.5,0x1C3146,.78);
            m.Round(At(.14,-4,1),At(.8,-3.3,1),right,1.3,1.7,0x91ABB6,.79);
            m.Round(wrist-side*5,wrist-side*3,Z,2.85,2.85,0x678DA4);
            for(int i=0;i<3;i++)
            {
                double t=.64+i*.064;
                m.Part(At(t,-1,6.41-i*.24),At(t+.036,-1,6.3-i*.24),right,1.48-i*.16,.23,0x70FFF2);
            }
            EdgeMount(m,model,s,wrist,forward,right,0x78FFF2,true);
        }
        foreach(var patch in m.Sorted())
        {
            var points=new V[patch.Points.Length];
            for(int i=0;i<points.Length;i++)
            {
                var p=patch.Points[i];
                points[i]=new V(p.X*690/p.Y,p.Z*690/p.Y,0);
            }
            if(points.Any(p=>p.Y< -450))points=Clip(points,p=>p.Y+450);
            if(points.Any(p=>p.X< -800))points=Clip(points,p=>p.X+800);
            if(points.Any(p=>p.X>800))points=Clip(points,p=>800-p.X);
            if(points.Length>2)output.Add(new(points,patch.Color));
        }
    }
}
