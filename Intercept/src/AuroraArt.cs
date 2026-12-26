namespace CadDustLab;

internal static partial class WorldArt
{
    // All positions follow the server's individual clipped rays. Each lobe is
    // convex so it can be clipped by the ordinary world BSP and CAD renderer.
    private static IEnumerable<Patch> AuroraField(AuroraJet jet,CombatSnapshot game,V eye,V right,V up)
    {
        const int id=-5028;
        double time=game.Time;
        bool local=jet.Source==game.Viewer&&!game.ShoulderView&&!game.Dead&&!game.Hidden&&game.Weapon.Id=="aurora";
        var a=jet.Origin;
        double distance=(a-eye).Length;
        bool near=local&&distance<22;
        bool detail=distance<780;
        if(near)
        {
            V tip=ViewModels.Muzzle(game);
            double focal=game.Scoped?720/Math.Tan(game.Fov*Math.PI/360):720;
            a=eye+(right*tip.X+up*tip.Y)*(16/focal);
        }
        else if(detail)
        {
            var t=new Trail(a,jet.End(0),time,0){Source=jet.Source,Machine=jet.Ionic,Bearing=jet.Bearing};
            a=GunTip(t,game,eye,right,up,Combat.Kits["aurora"]);
        }
        int flame=jet.Ionic?0xFF7385:0xFF5420;
        int middle=jet.Ionic?0xFFC9A0:0xFFAF21;
        int core=jet.Ionic?0xE4FFFF:0xFFF9B2;
        double phase=time*8+jet.Source*.61;
        Patch Lobe(V p,V x,V y,int color)=>new(new[]{
            p-x*1.35-y*.12,p-x*.46-y*.87,p+x*.25-y,p+x*.82-y*.61,
            p+x,p+x*.80+y*.60,p+x*.24+y,p-x*.45+y*.84},color,FaceId:id);

        // A broad, curling shaft seen from outside. Looking straight along its
        // axis, keep the reticle clear and show the edges instead.
        var axis=jet.End(0)-a;
        double length=axis.Length;
        var normal=axis.Cross(eye-a).Unit;
        if(normal.Length<.3)normal=up;
        if(length>(near?18:4))
        {
            double begin=near?16/length:.01;
            double extent=near?Math.Min(1,81/length):1;
            int segments=detail?9:5;
            for(int layer=0;layer<(detail?3:2);layer++)
            {
                V last=a+axis*begin,prev=normal*(near?.32:.6);
                double span=extent-begin;
                for(int i=1;i<=segments;i++)
                {
                    double u=i/(double)segments;
                    double f=begin+span*u*(1-layer*.11);
                    double w=Math.Sin(u*5.4-phase)*.18;
                    double radius=near?1.8*Math.Sin(u*2.88):length*f*(.105+.025*Math.Sin(phase-u*10))*(1-u*u*u);
                    var center=a+axis*f+normal*(radius*w);
                    var edge=normal*(radius*(1-layer*.33));
                    yield return new(new[]{last-prev,center-edge,center+edge,last+prev},
                        layer==0?flame:layer==1?middle:core,FaceId:id){Opacity=(byte)(layer==0?153:layer==1?208:247)};
                    last=center;prev=edge;
                }
            }
        }

        // Stagger the coils in depth so their size and hue evolve continuously.
        // The nearest layer is bright. The outer, cooler ring breaks up into sparks.
        for(int ring=3;ring>0;ring--)
        {
            int count=6*ring;
            int offset=ring==3?19:ring==2?7:1;
            for(int k=0;k<count;k+=detail?1:3)
            {
                int i=k+offset;
                var line=jet.End(i)-a;
                double len=line.Length;
                if(len<(near?20:5))continue;
                double seed=i*2.399963;
                double t=(time*(1.53+ring*.077)+seed)%1;
                double pulse=Math.Sin(t*Math.PI);
                double start=near?Math.Max(17/len,ring==3?.29:ring==2?.16:.05):.015;
                double f=start+(.983-start)*t;
                double radius=Math.Min(26,len*f*(ring==3?.041:.069))*(.12+.92*pulse);
                double wobble=Math.Sin(phase+seed);
                var center=a+line*f;
                if(near)
                {
                    // Show streaks rather than a circular outline around the camera.
                    var spread=line.Unit-jet.Axis.Unit;
                    double side=spread.Dot(right),height=spread.Dot(up);
                    double emphasis=Math.Clamp(.64+side*4-height*3,0,1);
                    radius*=.2+1.25*emphasis;
                    if(emphasis<.28)radius*=.56;
                }
                var along=(line.Unit*.8+up*(.7+.26*wobble)-right*(.99+.20*Math.Cos(seed)))*radius;
                var across=(up*.76+right*.52)*(radius*(.74+.12*wobble));
                if(!near)
                {
                    along=line.Unit*(radius*1.65);
                    across=normal*radius;
                }
                else
                {
                    // The impact and the hit marker need room between the coils.
                    var d=center-eye;
                    double margin=Math.Sqrt(Math.Pow(d.Dot(right),2)+Math.Pow(d.Dot(up),2))-.041*len*f;
                    if(margin<=0)continue;
                    double scale=Math.Min(1,margin/(radius*1.25));
                    along*=scale;across*=scale;
                }
                int color=ring==3?(jet.Ionic?0xE1558C:0xEF3D1A):ring==2?flame:middle;
                var cloud=Lobe(center,along,across,color);
                cloud.Opacity=(byte)(78+pulse*94);
                yield return cloud;
                if(!detail)continue;
                yield return Lobe(center-along*.16-across*.19,along*.81,across*.62,
                    ring==3?middle:ring==2?(jet.Ionic?0xFFEACD:0xFFD73E):core);
                if(ring>1)
                {
                    var q=center+across*(1.32+.32*wobble)+along*.43;
                    var r=right*(radius*.085);
                    var h=up*(radius*.14)-r*.71;
                    yield return new(new[]{q-h*2,q-r,q+h,q+r},0xFFF092,FaceId:id);
                }
            }
        }

        if(near&&length>20)
        {
            // Moving folds at the source join the brighter core to the view model.
            for(int j=0;j<7;j++)
            {
                double t=(time*2.7+j/7d)%1;
                double z=16/(1-t*.76);
                if(z>=length)continue;
                double radius=z*(.017+.018*Math.Sin(t*Math.PI));
                var p=a+axis*(z/length)+normal*(.42*radius*Math.Cos(phase+t*10));
                var x=(up*.56-right)*radius;
                var y=(up+right*.56)*(radius*.56);
                yield return Lobe(p,x*1.83,y*1.67,middle);
                yield return Lobe(p,x*1.56,y,core);
            }
        }
        foreach(var p in jet.Contacts)
        {
            V gap=eye-p;
            if(gap.Length<15)continue;
            var point=p+gap.Unit*1.8;
            double r=Math.Min(1,gap.Length*.006);
            for(int j=0;j<(detail?5:2);j++)
            {
                double u=(time*3.1+j*.38)%1;
                var q=point+right*(r*(j-2)*4.2)+up*((u*21-5)*r);
                double w=r*(3.7-2.7*u);
                yield return Lobe(q,up*(w*1.78)+right*(Math.Sin(phase+j)*w),right*w,
                    j%2==0?0xFFE483:0xFF5922);
            }
        }
    }
}
