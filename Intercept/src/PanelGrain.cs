using System.Drawing;
using System.Runtime.CompilerServices;
namespace CadDustLab;

internal enum Finish:byte { None,Paint,Cloth,Optic,Ceramic,Steel,Seal,Amber,Flight,Enamel,Hood,Sapphire }
internal static class SuitFabric
{
    internal static Finish Sample(int c)
    {
        int r=c>>16&255,g=c>>8&255,b=c&255;
        if(g>r*1.6&&b>r*2&&b>40&&b>g*1.28)return Finish.Optic;
        if(r>g*1.52&&g>b*1.2)return r>210&&g>122?Finish.None:Finish.Paint;
        if(g>134&&r>133&&b>=108)return Finish.Ceramic;
        if(b<49&&r<43)return Finish.Seal;
        return r<88&&g<98?Finish.Cloth:Finish.Steel;
    }
}

// CPU material pass shared by Windows, Linux and the windowed CAD host.
// Coordinates are attached to a facet, never to the screen or the current frame.
// The native CAD vector output keeps the same mesh, seams and insignia.
internal readonly struct PanelGrain
{
    private static readonly sbyte[] Pigment=Bake();
    private static sbyte[] Bake()
    {
        var tile=new sbyte[128*128];
        uint state=0xE160AB;
        int Dice(int max)
        {
            state=unchecked(state*1664525u+1013904223);
            return (int)((state>>8)%(uint)max);
        }
        for(int i=0;i<tile.Length;i++)tile[i]=(sbyte)(Dice(21)-10+Dice(9)-4);
        for(int i=0;i<130;i++)
        {
            int x=Dice(128),y=Dice(128),length=3+Dice(15),slope=Dice(11)-5;
            for(int j=0;j<length;j++)
            {
                int at=((x+j)&127)+(((y+j*slope/8)&127)<<7);
                tile[at]=(sbyte)(-12-Dice(23));
                tile[(at+128)&16383]=(sbyte)(9+Dice(22));
            }
        }
        return tile;
    }
    private readonly Finish style;
    private readonly int ink;
    private readonly float x,y,ux,uy,vx,vy,amount;
    private PanelGrain(Finish style,int ink,PointF p,float xx,float xy,float yx,float yy,float det)
    {
        this.style=style;this.ink=ink;
        x=p.X;y=p.Y;
        ux=yy/det;uy=-yx/det;vx=-xy/det;vy=xx/det;
        float narrow=MathF.Abs(det)/MathF.Sqrt(Math.Max(xx*xx+xy*xy,yx*yx+yy*yy));
        amount=Math.Min(1,narrow*.053f);
    }
    internal static bool TryMap(ReadOnlySpan<PointF> pts,Finish style,int color,out PanelGrain mapped)
    {
        int n=pts.Length;
        var a=pts[0];
        float xx=pts[1].X-a.X,xy=pts[1].Y-a.Y,yx=pts[n-1].X-a.X,yy=pts[n-1].Y-a.Y;
        if(n==4)
        {
            xx=(xx+pts[2].X-pts[3].X)*.5f;xy=(xy+pts[2].Y-pts[3].Y)*.5f;
            yx=(yx+pts[2].X-pts[1].X)*.5f;yy=(yy+pts[2].Y-pts[1].Y)*.5f;
        }
        else if(n>4)
        {
            var b=pts[n/4];var c=pts[n/2];
            xx=b.X-a.X;xy=b.Y-a.Y;yx=c.X-b.X;yy=c.Y-b.Y;
        }
        float det=xx*yy-xy*yx;
        if(MathF.Abs(det)<24){mapped=default;return false;}
        mapped=new(style,color,a,xx,xy,yx,yy,det);
        return true;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Byte(int v)=>Math.Clamp(v,0,255);
    internal void Span(int[] pixels,int width,int row,float start,float end,bool fine)
    {
        int x0=Math.Max(0,(int)MathF.Ceiling(start-(fine?0:.5f)));
        int x1=Math.Min(width,(int)(fine?MathF.Floor(end):MathF.Ceiling(end-.5f)));
        int r=(ink>>16)&255,g=(ink>>8)&255,b=ink&255;
        float u=ux*(x0+.5f-x)+uy*(row+.5f-y),v=vx*(x0+.5f-x)+vy*(row+.5f-y);
        for(int j=x0;j<x1;j++,u+=ux,v+=vx)
        {
            int i=(int)(u*113),k=(int)(v*117);
            int grain=Pigment[(i&127)|((k&127)<<7)];
            float edge=Math.Min(j+.5f-start,end-j-.5f);
            float light=1f,extra=0,cold=0;
            switch(style)
            {
                case Finish.Hood:
                    extra=(grain*.43f+(((i>>2^k>>2)&1)==0?2:-2))*amount;
                    light=.88f+.1f*(1-Math.Min(1,Math.Abs(2*v-1)));
                    break;
                case Finish.Enamel:
                    extra=grain*.34f*amount;
                    light=.96f;
                    break;
                case Finish.Amber:
                    float level=Math.Clamp(v,0,1);
                    light=.78f+.31f*level;
                    extra=42*Math.Max(0,1-Math.Abs(level-.74f)*12);
                    break;
                case Finish.Sapphire:
                case Finish.Flight:
                    if(style==Finish.Sapphire)
                    {
                        float reflection=Math.Max(0,1-Math.Abs((u+.32f*v-.87f)*2.87f));
                        extra=17*reflection*reflection;
                    }
                    light=.59f+.98f*Math.Clamp(v,0,1);
                    cold=Math.Max(0,1-Math.Abs(v-.72f)*14)*28;
                    break;
                case Finish.Optic:
                    float shine=Math.Max(0,1-Math.Abs((u+.32f*v-.37f)*8));
                    light=.78f+.37f*(1-v);
                    extra=46*shine;cold=shine*37+7;break;
                case Finish.Cloth:
                    extra=(grain*.38f+(((i>>2^k>>2)&1)==0?3:-3))*amount;
                    light=.78f+.26f*(1-Math.Min(1,Math.Abs(2*u-1)));break;
                case Finish.Seal:
                    extra=grain*.21f*amount;light=.83f+.16f*(1-Math.Abs(v-.5f));break;
                default:
                    float arch=1-Math.Min(1,Math.Abs(2*u-.78f));
                    light=.81f+.25f*arch+.09f*(1-Math.Clamp(v,0,1));
                    extra=(grain*(style==Finish.Ceramic?.34f:.52f)+Math.Max(0,1-Math.Abs(u+.16f*v-.26f)*9)*13)*amount;
                    if(edge<1.6f&&grain>7){extra+=37*amount;cold=6;}
                    break;
            }
            if(style<Finish.Amber)
            {
                if(edge<.72f)light*=.71f;
                else if(edge<1.5f)extra+=14*amount;
            }
            int channel=(int)extra;
            pixels[row*width+j]=unchecked((int)0xff000000)|Byte((int)(r*light)+channel)<<16|
                Byte((int)(g*light)+channel+(int)(cold*.59f))<<8|Byte((int)(b*light)+channel+(int)cold);
        }
    }
}
