namespace CadDustLab;
internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        public void Mark(V normal,V a,V b,V c,V d,int color)
        {
            if(normal.Dot(eye-a)<=0)return;
            if((b-a).Cross(d-a).Dot(normal)>0)Quad(a,b,c,d,color);
            else Quad(d,c,b,a,color);
        }
        // A stamped plate has its own outline, sloping rim and dark return.
        // Work in the moving armour's local axes, with no textures or CAD entities.
        public void Stamp(V centre,V along,V height,V normal,int enamel,int returnColor,
            ReadOnlySpan<(double x,double y)> outline,double inset=.14,double depth=.77)
        {
            int n=outline.Length;
            bool reverse=along.Cross(height).Dot(normal)<0;
            bool front=normal.Dot(eye-centre)>0;
            var cap=front?Vertices(n):null;
            double size=1-inset;
            V last=centre+along*outline[n-1].x+height*outline[n-1].y;
            V back=normal*(depth*1.63);
            for(int i=0;i<n;i++)
            {
                V next=centre+along*outline[i].x+height*outline[i].y;
                V a=centre+(last-centre)*size,b=centre+(next-centre)*size;
                V p=last-normal*depth,q=next-normal*depth;
                if(cap!=null)cap[reverse?n-1-i:i]=b;
                var side=(next-last).Cross(normal).Unit*(reverse?-1:1);
                V slope=(q-p).Cross(a-p).Unit*(reverse?-1:1);
                double l=.82+.4*slope.Z-.15*slope.Y-.11*slope.X;
                int C(int v)=>Math.Clamp((int)((v&255)*l),0,255);
                Mark(slope,p,q,b,a,Coated(enamel,C(enamel>>16)<<16|C(enamel>>8)<<8|C(enamel),slope));
                Mark(side,p-back,q-back,q,p,Coated(returnColor,returnColor,side));
                last=next;
            }
            if(cap!=null)Add(cap,Coated(enamel,enamel,normal));
        }
    }

    private static void LandingBoot(Mesh m,V ankle,V knee,V x,V f,int side,bool light)
    {
        V shin=(knee-ankle).Unit;
        V a=ankle-Z*2.83,o=x*side;
        double w=light?3.29:3.88;
        m.Bevel(a-f*3.13,a+f*8.15,x,w+.4,1.31,0x151D29,1.04);
        m.Bevel(a-f*3.21+Z*2.05,a+f*7.83+Z*1.51,x,w+.29,2.52,Boot,.89);
        m.Bevel(ankle-shin*.86,ankle+shin*5.42,x,w,3.8,light?Strap:ShellPlate,.93);
        m.Bevel(a+f*2.96+Z*2.54,a+f*7.91+Z*1.72,x,w+.42,2.32,light?FieldCloth:Ballast,.8);
        m.Part(a+f*7.98+Z*.5,a+f*7.98+Z*1.38,x,w*.71,.16,Strap);
        m.Round(ankle+shin*3.22,ankle+shin*4.68,x,w+.69,4.62,Boot);
        m.Part(ankle+shin*3.17+o*(w+.55),ankle+shin*4.92+o*(w+.56),f,1.3,.28,AlloyEdge);
        if(!light)
            m.Bevel(ankle+shin*3.14+f*1.55,ankle+shin*5.78+f*1.9,x,3.81,2.82,Ballast,.81);
    }

    private static void FlightWeb(Mesh m,V p,V x,V f,V u)
    {
        var rear=f*(-1);
        m.Stamp(p,x,u,rear,0x324760,0x192735,stackalloc (double,double)[]{
            (-4.65,-4),(-2.87,-6.76),(2.87,-6.76),(4.65,-4),(4.65,4.63),(2.63,6.45),(-2.63,6.45),(-4.65,4.63)});
        for(int s=-1;s<=1;s+=2)
        {
            var a=p+x*s*.54+rear*.11;
            m.Mark(rear,a,a+x*s*3.31+u*1.57,a+x*s*3.31+u*2.84,a+u*1.92,0x9DE2ED);
            m.Part(p+x*s*4.56-u*4.6,p+x*s*4.56+u*5.52,x,.62,1.03,0x82ABC4);
            m.Part(p+x*s*4.56-u*1.66,p+x*s*4.56+u*.48,x,.9,1.25,Strap);
        }
        m.Round(p+rear*.26+u*.7,p+rear*.89+u*.7,x,1.41,1.41,Orange);
        for(int i=0;i<2;i++)
            m.Part(p+rear*.32-u*(2.5+i*1.28),p+rear*.32-u*(1.9+i*1.28),x,2.06,.27,Faceplate);
    }
}
