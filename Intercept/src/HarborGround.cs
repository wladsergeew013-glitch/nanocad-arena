using Soil=CadDustLab.Harbor.Soil;

namespace CadDustLab;

internal sealed partial class HarborPaint:SurfacePaint
{
    private const int Ink=0x302E39,Iron=0x484148,Rust=0xA04D32,Red=0xBD5430,Light=0xFFE0A0;
    private static int Tone(int color,double brightness)
    {
        int Ch(int offset)=>Math.Clamp((int)(((color>>offset)&255)*brightness),0,255)<<offset;
        return Ch(16)|Ch(8)|Ch(0);
    }
    internal static int Color(Harbor port,string skin,V normal,V center,int fallback)
    {
        if(skin=="dock")return 0xDFA366;
        if(skin=="heath")
        {
            // Windward slopes catch the setting sun, lee slopes stay umber.
            var soil=port.At(center.X,center.Y);
            int sand=soil switch
            {
                Soil.Strand=>0xE9B574,Soil.Silt or Soil.Salt=>0xF0C284,_=>0xDDA065
            };
            if(center.Z<5)
                sand=soil switch
                {
                    Soil.Strand=>0xEBBC7C,Soil.Silt=>0xF0CF99,Soil.Salt=>0xF3DDB1,_=>0xDFA366
                };
            double tilt=Math.Clamp(1-normal.Z,0,.4);
            return Tone(sand,1-.94*tilt+.45*normal.X+.32*normal.Y);
        }
        int baseColor=skin switch
        {
            "cargo"=>0x944934,"frost"=>0x49635D,"crate"=>0x9E6332,
            "trawler"=>0x38575B,"gable"=>0x734533,
            "warehouse"=>0x8B6E5B,"awning"=>0x57474A,"oxide"=>0xA34C31,"spar"=>0x413A3E,
            "coping"=>0xB29B80,"hoist"=>0xAE5528,"wreck"=>0x863F2A,"cab"=>0xC6976B,
            "cabin"=>0x424453,"cistern"=>0xAD8060,"beacon"=>0xC6A17A,
            "keel"=>0x593D3C,"bridge"=>0xBC8B61,"gantry"=>0xB55E29,_=>-1
        };
        return baseColor<0?fallback:Tone(baseColor,normal.Z>.5?1.19:normal.Z<-.5?.49:
            normal.Y<-.5?.77:normal.X<-.5?.83:1);
    }
    internal static Freight.Layer[] Panels(V[] points,V normal,string skin,int id,int color,Harbor port,Winter.Foot[] feet)
    {
        if(skin is "heath" or "night" or "quay"||points.Length!=4)return Array.Empty<Freight.Layer>();
        if(skin is "motorpool" or "stronghold" or "canopy" or "light")
            return Freight.Bake(points,normal,skin,false,id);
        var p=new HarborPaint(points,normal,skin,id,color);
        if(skin=="dock")p.Seabed(port,feet);
        else if(p.width>=1&&p.height>=1)
        {
            if(skin is "cargo" or "frost" or "crate")p.OldFreight(points,id);
            if(normal.Z>.5)p.Lid();
            else if(normal.Z>-.5)p.Side();
            else if(skin=="awning")p.UnderRoof();
            if(normal.Z>-.5)p.Weather(normal.Z<.5);
        }
        return p.FinishPaint(true);
    }
    private HarborPaint(V[] points,V normal,string mat,int id,int color):base(points,normal,mat,id,color){}

    private void Seabed(Harbor port,Winter.Foot[] feet)
    {
        const double far=Scene.ClipDepth;
        foreach(ref readonly var p in port.Ground.AsSpan())
        {
            if(Math.Min(p.A.X,p.D.X)>r||Math.Max(p.B.X,p.C.X)<l||
               Math.Min(p.A.Y,p.B.Y)>t||Math.Max(p.C.Y,p.D.Y)<b)
            {
                if(p.Kind!=Soil.Road)continue;
            }
            Quad(p.A.X,p.A.Y,p.B.X,p.B.Y,p.C.X,p.C.Y,p.D.X,p.D.Y,p.Color,far);
            if(p.Kind is Soil.Strand or Soil.Silt or Soil.Salt)
            {
                // A scalloped tideline continues across BSP cuts. It is an old
                // salt deposit, not water, and stays visible from an aircraft.
                double s=p.Kind==Soil.Strand?70:40;
                int edge=p.Kind==Soil.Strand?0xD69553:p.Kind==Soil.Silt?0xE5AE6D:0xE5C08D;
                var h=(p.A+p.B)*.5+new V(0,-s*.85,0);
                Tri(p.A.X,p.A.Y,h.X,h.Y,p.B.X,p.B.Y,edge,far);
                Stripe(p.A.X,p.A.Y,h.X,h.Y,s*.18,p.Color,3300);
                Stripe(h.X,h.Y,p.B.X,p.B.Y,s*.21,p.Color,3300);
            }
        }
        foreach(var item in port.Details)
        {
            var a=item.Args;
            if(item.Kind=="road")Highway(a);
            if(item.Kind=="pier")Slipway(a);
        }
        if(b<1041&&t>379)
        {
            for(int i=-2272;i<=3274;i+=228)
            {
                if(i>r||i+228<l)continue;
                Rect(i,654,106,5,0xCCAF85,3410);
                Rect(i,444,212,7,0xF4CD79,2330);
                if(i>400&&i<670||i>2200&&i<2680||i> -1620&&i< -960)continue;
                Rect(i,990,216,15,0x5C4842,3250);
                for(int j=0;j<4;j++)Stripe(i+8+j*55,993,i+19+j*55,1002,6,0xF4B64A,1208);
            }
            Rect(-2239,762,5515,16,0x695453,4020);
            Rect(-2239,767,5515,3,0xAA8978,2080);
            Rect(-2239,868,5515,12,0x68534E,4020);
            Rect(-2239,871,5515,3,0xCEAF93,2080);
        }
        // Split seams with a sparse set of sun-bleached windrows, not a
        // repeated grid. All the tiny chips fade when viewed edge-on.
        for(int i=0;i<Math.Min(198,width*height/16200+1);i++)
        {
            double x=Pick(l-10,r),y=Pick(b,t),w=Pick(25,193),d=Pick(4,22);
            Soil soil=port.At(x,y);
            if(soil==Soil.Salt)
            {
                if(i%3==0)
                {
                    Crack(x,y,w*.55,d,2,0xCB9D73,1180);
                    Stripe(x,y,x-w*.19,y+d*1.6,1.3,0xCA9F7C,1040);
                    Stripe(x,y,x-w*.16,y-d*1.1,2.1,0xD2AB82,920);
                }
                Quad(x,y,x+w*.4,y-d*.41,x+w,y+d*.07,x+w*.67,y+d*.29,0xFBEAC8,1870);
            }
            else if(soil is Soil.Sand or Soil.Strand or Soil.Silt)
            {
                int dark=soil==Soil.Sand?0xCD8C4B:soil==Soil.Strand?0xDE9D57:0xE4B77F;
                int high=soil==Soil.Sand?0xF5C27D:soil==Soil.Strand?0xFDD18F:0xF7DFB4;
                Quad(x,y,x+w*.49,y-d*.5,x+w,y+d*.24,x+w*.45,y+d*.33,i%2==0?dark:high,2560);
                if(i%3==0)
                {
                    Tri(x+w*.16,y-d*.24,x+w*.46,y-d*.49,x+w*.9,y+d*.10,high,2124);
                    for(int j=1;j<=3;j++)
                        Chips(x+w*.33+j*14,y+j*7+10,Pick(4,18),Pick(3,8),dark,790);
                }
            }
            else
            {
                int shade=soil==Soil.Road?0x514950:0x675452;
                if(i%4==0)Crack(x,y,w*.34,d,2.5,shade);
                else Chips(x,y,w*.4,d*.6,shade,1230);
                if(i%3==0)Tri(x,y,x+w*.49,y+d*.56,x+w*.38,y+d*.72,0xC0A384,948);
            }
        }
        foreach(var wall in feet)
        {
            V a=wall.A,d=wall.B;
            if(Math.Min(a.X,d.X)>r+205||Math.Max(a.X,d.X)<l-205||
               Math.Min(a.Y,d.Y)>t+205||Math.Max(a.Y,d.Y)<b-205)continue;
            bool cement=port.At((a.X+d.X)*.5,(a.Y+d.Y)*.5) is Soil.Road or Soil.Apron or Soil.Pier or Soil.Yard;
            var edge=wall.Outside;
            double extent=Math.Clamp(wall.Height*(.13+.47*Math.Max(0,-edge.Y-.8*edge.X)),8,152);
            V q=a+edge*extent,e=d+edge*extent;
            int baseTone=cement?0x725D55:0xBD854E;
            Quad(a.X,a.Y,d.X,d.Y,e.X,e.Y,q.X,q.Y,baseTone,3630);
            q=a+edge*(extent*.46);e=d+edge*(extent*.46);
            Quad(a.X,a.Y,d.X,d.Y,e.X,e.Y,q.X,q.Y,cement?0x594B4B:0x9C633E,2680);
            if((d-a).Length<31)continue;
            var pile=a+(d-a)*Pick(.21,.76)+edge*Pick(16,54);
            for(int i=0;i<5;i++)
            {
                var rubble=pile+(d-a).Unit*Pick(-48,47)+edge*Pick(2,34);
                Chips(rubble.X,rubble.Y,Pick(4,31),Pick(3,18),i==1?0xD8A56E:0x725244,886);
            }
            if(!cement)
            {
                q=a+edge*extent*2;
                Tri(a.X,a.Y,d.X,d.Y,q.X,q.Y,0xDE9B54,2240);
                Stripe(d.X,d.Y,q.X,q.Y,3.8,0xF8C57E,1460);
            }
        }
    }

    private void Highway(int[] a)
    {
        V p=new(a[0],a[1],0),q=new(a[2],a[3],0);
        if(Math.Max(p.X,q.X)<l-135||Math.Min(p.X,q.X)>r+135||
            Math.Max(p.Y,q.Y)<b-135||Math.Min(p.Y,q.Y)>t+135)return;
        var axis=(q-p).Unit;
        for(int i=0;i+80<(q-p).Length;i+=134)
        {
            V start=p+axis*i,end=start+axis*78;
            if(start.X> -2255&&start.X<3344&&start.Y>410&&start.Y<1015)continue;
            Stripe(start.X,start.Y,end.X,end.Y,4,0xD3B17D,2620);
        }
    }
    private void Slipway(int[] a)
    {
        int x=a[0],y=a[1],X=a[2],Y=a[3];
        if(X<l||x>r||y>t||Y<b)return;

        for(int i=y;i<Y-60;i+=160)
        {
            if(i+160<b||i>t)continue;
            Rect(x+39,i,X-x-78,4,0x887264,2170);
            Rect(x+47,i+4,X-x-110,2,0xCCAC82,1190);
            Rect((X+x)/2,i+33,7,72,Light,2310);
        }
        // The storm buried stretches of the concrete apron. Draw the same
        // narrow tongues on both sides of any BSP split in the slipway.
        for(int i=y+134;i<Y-60;i+=389)
        {
            int z=(i-y)/389;
            double s=z%2==0?1:-1,start=s>0?x:X;
            double span=(.24+(z*7%5)*.043)*(X-x);
            double toe=start+s*span,mid=start+s*span*.42;
            Quad(start,i-69,toe,i+2,mid,i+64,start,i+85,0xBC8A5E,2450);
            Quad(start,i-62,toe,i+2,mid,i+47,start,i+80,0xE2B679,2340);
            Tri(start,i-42,toe,i+2,mid,i+2,0xF5CE8B,1780);
            for(int j=0;j<4;j++)Chips(toe+s*13*j,i+9*j,17-j*2,4,0xD6A36B,1140);
        }
        foreach(int k in new[]{x+4,X-32})
        {
            Rect(k,y,28,Y-y,0x604741,Scene.ClipDepth);
            Rect(k+4,y,4,Y-y,0xD49B5C,3890);
            for(int j=y;j<Y-41;j+=62)
                Quad(k+2,j,k+24,j+13,k+24,j+39,k+2,j+24,0xE4A84E,1940);
        }
        Rect(x+74,y,8,Y-y,0x615052,3500);
        Rect(X-82,y,8,Y-y,0x615052,3500);
        Rect(x,Y-19,X-x,19,0x664941,Scene.ClipDepth);
    }
}
