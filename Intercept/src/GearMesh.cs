namespace CadDustLab;

internal static partial class WorldArt
{
    // One coordinate system for the inventory, the support panel and the
    // object in the world. Lengths are full dimensions. +Y is the service face.
    private readonly partial struct Gear
    {
        private readonly Mesh mesh;
        private readonly V origin,x,y,u;
        private readonly double scale;
        private readonly int detail;
        private readonly int hologram;
        private const int Ink=0x101A29,Rubber=0x213143,Graphite=0x364B61,Steel=0x8FA6B4,
            Nickel=0xDCE9F0,Ceramic=0xE2EEF0,Porcelain=0xF5FAFA,Slate=0x57758B,
            Coral=0xF2433A,Scarlet=0x9D2D32,Amber=0xFFA12D,Brass=0xE59B43,Paper=0xFFF0CB,
            Sea=0x167F86,Deep=0x113F53,Teal=0x29D6C1,Ice=0x82FFF2,Glow=0xE0FFFF;
        internal Gear(Mesh mesh,V pos,V right,V up,double scale,int detail,int hologram=0)
        {
            this.mesh=mesh;origin=pos;x=right;u=up;y=up.Cross(right);
            this.scale=scale;this.detail=detail;this.hologram=hologram;
        }
        private bool Fine=>detail>=2;
        private bool Near=>detail>=1;
        private V P(double a,double b,double h)=>origin+(x*a+y*b+u*h)*scale;
        private int C(int c)
        {
            if(hologram==0)return c;
            if(c==Coral||c==Amber||c==Teal||c==Plasma)return 0x14384A;
            int value=((c>>16)+(c>>8&255)+(c&255))/3;
            return value>=158?hologram:value>60?0x285365:0x122F43;
        }
        private void Rail(V a,V b,V across,double width,double depth,int color,double tip=1)
            =>mesh.Part(a,b,across,width*.5*scale,depth*.5*scale,C(color),tip);
        private void Tube(V a,V b,V across,double diameter,int color,double tip=1,bool smooth=true)
            =>mesh.Round(a,b,across,diameter*.5*scale,diameter*.5*scale,C(color),tip,smooth&&Near);
        private void Box(double a,double b,double h,double width,double depth,double height,int c)
            =>Rail(P(a,b,h-height*.5),P(a,b,h+height*.5),x,width,depth,c);
        private void Shell(double a,double b,double h,double width,double depth,double height,double clip,int c,double bevel=0)
            =>mesh.Housing(P(a,b,h),x,u,width*scale,depth*scale,height*scale,clip*scale,C(c),Fine?bevel*scale:0);
        private void Panel(double a,double b,double h,double width,double height,double thickness,double clip,int c)
            =>mesh.Housing(P(a,b,h),x,y,width*scale,height*scale,thickness*scale,clip*scale,C(c),0);
        private void Gauge(double a,double b,double h,double width,double height,double thickness,double clip,int c)
            =>mesh.Housing(P(a,b,h),y,x,width*scale,height*scale,thickness*scale,clip*scale,C(c),0);
        private void Pin(double a,double b,double h,double diameter=1)
        {
            if(!Fine)return;
            Tube(P(a,b,h),P(a,b+.14,h),x,diameter,Ink,1,false);
            Tube(P(a,b+.14,h),P(a,b+.24,h),x,diameter*.65,Nickel,1,false);
        }
        private void Loop(V center,V right,V up,double radius,double wire,int color)
        {
            int n=Fine?16:10;
            V start=center+right*(radius*scale);
            V bearing=right.Cross(up);
            for(int j=1;j<=n;j++)
            {
                double angle=j*Math.Tau/n;
                V end=center+(right*Math.Cos(angle)+up*Math.Sin(angle))*(radius*scale);
                var edge=(end-start).Unit*(wire*scale*.11);
                Rail(start-edge,end+edge,bearing,wire,wire,j<=n/2?color:Steel);
                start=end;
            }
        }
    }

    private sealed partial class Mesh
    {
        // A clipped octagonal hull, with optional rolled edges. Edge bands
        // are actual surfaces, so their highlights follow the viewing angle.
        public void Housing(V center,V right,V normal,double width,double depth,double height,double clip,int color,double bevel)
        {
            V along=normal.Cross(right);
            double a=width*.5,b=depth*.5,c=height*.5;
            clip=Math.Min(clip,Math.Min(a,b)*.96);
            bevel=Math.Min(bevel,Math.Min(c*.85,clip*.75));
            Span<V> outline=stackalloc V[8];
            Span<V> rim=stackalloc V[8];
            void Fill(Span<V> row,double inset)
            {
                double w=a-inset,d=b-inset,k=clip-inset*.586;
                row[0]=right*(w-k)-along*d;row[1]=right*w-along*(d-k);
                row[2]=right*w+along*(d-k);row[3]=right*(w-k)+along*d;
                for(int i=0;i<4;i++)row[i+4]=row[i]*(-1);
            }
            Fill(outline,0);
            if(bevel>0)Fill(rim,bevel);
            else outline.CopyTo(rim);
            int Lit(V n)
            {
                double key=.848+.228*n.Z-.143*n.Y-.084*n.X;
                int Shade(int v)=>Math.Clamp((int)((v&255)*key),0,255);
                return Shade(color>>16)<<16|Shade(color>>8)<<8|Shade(color);
            }
            void Strip(V p,V q,V r,V s)
            {
                V n=(q-p).Cross(s-p);
                if(n.Dot(eye-p)>0)Quad(p,q,r,s,Lit(n.Unit));
            }
            V top=center+normal*c,baseAt=center-normal*c,upper=top-normal*bevel,lower=baseAt+normal*bevel;
            for(int i=0;i<8;i++)
            {
                int j=(i+1)&7;
                Strip(lower+outline[i],lower+outline[j],upper+outline[j],upper+outline[i]);
                if(bevel<=0)continue;
                Strip(upper+outline[i],upper+outline[j],top+rim[j],top+rim[i]);
                Strip(baseAt+rim[i],baseAt+rim[j],lower+outline[j],lower+outline[i]);
            }
            double d=(eye-center).Dot(normal);
            if(Math.Abs(d)<=c)return;
            V[] cap=Vertices(8);
            for(int i=0;i<8;i++)cap[i]=d>0?top+rim[i]:baseAt+rim[7-i];
            Add(cap,Lit(d>0?normal:normal*(-1)));
        }
    }
}
