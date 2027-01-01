namespace CadDustLab;

internal static partial class WorldArt
{
    // One world segment. Never move the hit to match the camera. The two
    // endpoints need different widths when looking along a long firing line.
    private static IEnumerable<Patch> VisibleRound(Trail shot,V start,V eye,V right,V up,double focal,double t,bool local)
    {
        if(t>=1)return Array.Empty<Patch>();
        V end=shot.End;
        V line=end-start;
        double length=line.Length;
        if(length<.1)return Array.Empty<Patch>();
        var forward=up.Cross(right);
        double z0=(start-eye).Dot(forward),z1=(end-eye).Dot(forward);
        if(z0<=1&&z1<=1)return Array.Empty<Patch>();
        var normal=line.Cross(eye-start).Unit;
        if(normal.Length<.1)normal=right;
        bool air=shot.Aerial;
        bool heavy=air&&shot.Kind==TrailKind.Plasma;
        bool laser=shot.Kind==TrailKind.Laser;
        bool pellet=shot.Secondary;
        double fade=Math.Clamp((1-t)*4,0,1);
        double scale=(air?heavy?1.32:shot.Kind==TrailKind.Scatter?.89:1:pellet?.46:.81)*(local?1:.73);
        double width=scale*(1-.28*t);
        int outer=shot.Machine?0x07214C:0x471323;
        int rim=shot.Machine?heavy?0x702FFC:0x016BC8:heavy?0xCB1332:0xE64208;
        int color=shot.Color;
        int core=shot.Machine?0xDFFFFF:0xFFFADD;
        const int mounted=-5967;
        int id=air?mounted:-6500-shot.Source;
        var list=new List<Patch>(13);
        double Pixel(V p)=>Math.Clamp((p-eye).Dot(forward)/Math.Max(focal,1),.001,32);
        void Draw(V[] v,int tone,double opacity)
        {
            if(opacity*fade<2)return;
            list.Add(new(v,tone,FaceId:id){Opacity=(byte)Math.Min(255,opacity*fade)});
        }
        // Depth offsets are a tiny fraction of one screen pixel along the
        // view ray, keeping concentric edges visible with a strict z buffer.
        V Bias(V p,double k)=>p+(eye-p)*(.000015*k);
        void Stroke(V a,V b,double w0,double w1,int tone,double opacity,int layer)
        {
            var l=normal*(w0*width*Pixel(a));var r=normal*(w1*width*Pixel(b));
            a=Bias(a,layer);b=Bias(b,layer);
            Draw(new[]{a-l,b-r,b+r,a+l},tone,opacity);
        }
        void Star(V p,double w,double h,int tone,double opacity,int layer)
        {
            if((p-eye).Dot(forward)<=1)return;
            double size=scale*Pixel(p);
            V a=right*(size*w),b=up*(size*h);
            p=Bias(p,layer);
            Draw(new[]{p-a,p-b,p+a,p+b},tone,opacity);
        }
        // On the bore axis, advance in projected distance so the tracer
        // cannot collapse into a speck after a single video frame.
        V At(double s)
        {
            if(local&&z1>z0&&z0>0)
                s=s*z0/Math.Max(.01,z1*(1-s)+s*z0);
            return start+line*s;
        }
        double extent=laser?1:Math.Min(1,(local?.22:.06)+t*(local?1.21:1.41));
        double baseT=laser?0:Math.Max(0,extent-(local?.55:Math.Min(.37,520/length))-Math.Max(0,.23-t)*.35);
        V head=At(extent);
        V tail=At(baseT);
        if(air&&t<.24)
        {
            double flash=9*(1-t*3.1);
            Star(start,flash*1.76,flash*1.18,color,223,1);
            Star(start,flash,flash*.83,core,255,2);
        }
        if(!pellet)
        {
            if(local)Stroke(start,head,1.5,2.4,color,76,0);
            Stroke(tail,head,1.3,4.2,outer,215,1);
            Stroke(tail,head,1.1,3.35,rim,249,2);
        }
        Stroke(tail,head,.64,2.35,color,255,3);
        Stroke(At(.64*baseT+.36*extent),head,.55,1.10,core,255,4);
        if(!pellet)
        {
            bool strike=!shot.Miss&&extent>=.9999;
            if(strike)
            {
                // Bias towards the incoming ray, never beyond the contacted face.
                V p=head-line.Unit*Math.Min(length*.06,Pixel(head)*.73);
                double r=1+Math.Max(0,.85-t)*2;
                Star(p,r*8.6,r*3.3,outer,214,5);
                Star(p,r*7.9,r*2.7,color,255,6);
                Star(p,r*2.3,r*7.1,color,245,7);
                Star(p,r*3.1,r*3.2,core,255,8);
            }
            else if(extent<1)
            {
                Star(head,5.1,5.1,rim,238,5);
                Star(head,3.6,3.6,color,255,6);
                Star(head,2.1,2.1,core,255,7);
            }
        }
        return list;
    }
}
