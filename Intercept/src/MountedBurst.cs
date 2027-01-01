namespace CadDustLab;

internal static partial class WorldArt
{
    // Aircraft and embrasures are often far enough for an ordinary MG
    // tracer to be smaller than one pixel. Keep a white moving core and a
    // fading wake, always ending at GunRay / FirstContact, including misses.
    private static IEnumerable<Patch> MountedBurst(Trail shot,V eye,V right,V up,double focal,double t,bool atSight)
    {
        var line=shot.End-shot.Start;
        if(line.Length<.001||t>=1)yield break;
        var a=shot.Start;
        if(atSight)
        {
            // The camera is on the bore axis. Expose a short length of the
            // feed below the sight for this view only, then converge exactly
            // on the registered endpoint. Never displace the collision ray.
            var side=line.Unit.Cross(Z).Unit;
            if(side.Length<.1)side=right;
            var above=side.Cross(line.Unit).Unit;
            a+=(side*7.7-above*12.7)*Math.Min(1,line.Length/38);
        }
        var vector=shot.End-a;
        double length=vector.Length;
        var d=vector.Unit;
        var spread=vector.Cross(eye-a).Unit;
        if(spread.Length<.01)spread=right;
        int color=shot.Machine?0x47F5F5:0xFFAD38,core=shot.Machine?0xDCFFFC:0xFFF9DF;
        const int id=-5967;
        double fade=Math.Min(1,Math.Max(0,(1-t)*4));
        double Pixel(V p)=>Math.Clamp((p-eye).Length/Math.Max(focal,1),.01,12);
        Patch Strip(V from,V to,double w,double a0,double a1,int tone,double opacity)
        {
            var edge=spread*w;
            return new(new[]{from-edge*a0,to-edge*a1,to+edge*a1,from+edge*a0},tone,FaceId:id)
                {Opacity=(byte)Math.Clamp(opacity*fade,0,255)};
        }
        Patch Flare(V p,double size,int tone,double opacity)=>new(new[]{p-right*size,p-up*size*.71,p+right*size,p+up*size*.71},tone,FaceId:id)
            {Opacity=(byte)Math.Clamp(opacity*fade,0,255)};
        // More time in the first few metres on an optical axis.
        double advance=atSight?.043+.84*t+.46*t*t:Math.Min(1,.038+1.32*t);
        double front=Math.Min(1,advance)*length;
        double tail=atSight?length*Math.Max(0,t-.47)*.33:Math.Max(0,front-Math.Min(length*.28,510));
        var head=a+d*front;var tip=a+d*tail;
        double width=atSight?Math.Max(.215,Pixel(tip)*2.22):Math.Max(.98,Pixel(head)*1.50);
        if(t<(atSight?.31:.24))
        {
            double flash=atSight?.98:Math.Max(5.4,Pixel(a)*4);
            yield return Flare(a,flash*(1-t*2.7),color,219);
            yield return Flare(a,flash*.51,core,246);
        }
        yield return Strip(a,head,width,.34,1,color,atSight?144:82);
        yield return Strip(tip,head,width*1.7,atSight?.55:.25,1,color,atSight?214:166);
        yield return Strip(tip+(head-tip)*(atSight?.09:.39),head,width*.79,.58,1.08,core,255);
        if(!shot.Miss&&front>=length-.01)
        {
            double size=Math.Max(atSight?1:3.1,Pixel(shot.End)*3.2);
            yield return Flare(shot.End,size,color,212);
            yield return Flare(shot.End,size*.52,core,255);
        }
    }
}
