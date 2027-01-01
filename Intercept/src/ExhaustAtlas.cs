namespace CadDustLab;

// A single cycle of the plume in nozzle coordinates. Two scrolling tiles advect
// at different speeds, with a bright pressure train and slow vortices at the rim.
// The atlas contains only coverage and heat. Each engine supplies its own palette.
internal static class ExhaustAtlas
{
    internal const int Phases=40;
    private const int Long=176,Wide=88;
    private static readonly ushort[] sheets=Paint();
    private static ushort[] Paint()
    {
        var result=new ushort[Long*Wide*Phases];
        var noise=FireBrush.Colors.Turbulence;
        float N(int a,int b)=>noise[(a&255)|((b&255)<<8)];
        static float Sat(float value)=>Math.Clamp(value,0,1);
        static float Lobe(float value){float v=Sat(1-value*value);return v*v;}
        for(int p=0;p<Phases;p++)
        {
            double phi=p*Math.Tau/Phases;
            int slide=p*256/Phases;
            for(int i=0;i<Long;i++)
            {
                float a=(i/(Long-1f)-.14f)/.8f;
                float age=Sat(a),q=age*age;
                float turbulence=N(i-slide,32);
                float bend=age*(.023f*(float)Math.Sin(16*a-phi*3)+.36f*age*turbulence);
                float striation=(float)Math.Sin(29*a+phi)*.5f+.5f;
                float radius=(.231f+.039f*striation+.085f*age+.05f*turbulence)*(1-q*.59f);
                for(int j=0;j<Wide;j++)
                {
                    float y=2*j/(Wide-1f)-1;
                    float eddy=N((int)(i*1.6f)-slide*2,176+j*2);
                    float fleck=N(i*3-slide*4,5*j+89);
                    float drift=(.084f+.311f*age)*eddy+fleck*.12f*age;
                    float r=Math.Abs(y-bend+drift);
                    float glow=Lobe(1.05f*y)*Lobe((a-.08f)/.78f);
                    float cloud=Lobe(r/(radius+.24f))*(.38f+.5f*eddy);
                    float plume=Sat(1-r/radius);
                    float jet=Sat((plume+.15f)*1.13f+drift)*Lobe(r/(radius+.15f));
                    float cut=Sat(1+24*a)*Sat((1-a)*3.2f+.62f*eddy);
                    float spine=Lobe(r/.106f)*Lobe((a-.04f)/.61f)*.47f;
                    float shock=0;
                    for(int k=0;k<4;k++)
                    {
                        float pos=.095f+k*.172f+striation*.012f;
                        shock+=Lobe(r/(.181f-.023f*k)+Math.Abs(a-pos)/.128f)*(1-k*.19f);
                    }
                    float source=Lobe(y/.37f)*Lobe(a/.095f);
                    float ember=jet+cloud;
                    float cover=Sat(cut*(ember*(1-.59f*q)+shock*.48f+spine)+glow*.23f+source*.53f);
                    float heat=Sat(source+.77f*jet+.33f*shock+spine+.25f*cloud+.15f*glow+.23f*(1-age)+.12f*fleck-age*.37f);
                    result[(p*Wide+j)*Long+i]=(ushort)(((int)(cover*255)<<8)|(int)(heat*255));
                }
            }
        }
        return result;
    }
    internal static void Span(int[] pixels,int start,int stop,float a,float b,float da,float db,int phase,int[] ramp)
    {
        int baseIndex=phase*Long*Wide;
        for(int i=start;i<stop;i++,a+=da,b+=db)
        {
            int u=(int)((a+1)*(.5f*Long)),v=(int)((b+1)*(.5f*Wide));
            if((uint)u>=Long||(uint)v>=Wide)continue;
            int texel=sheets[baseIndex+v*Long+u],strength=texel>>8;
            if(strength==0)continue;
            int old=pixels[i],color=ramp[texel&255];
            // Soft shoulders add light without turning the sky grey.
            int Blend(int channel)
            {
                int scene=old>>channel&255,fire=color>>channel&255;
                int emission=fire+(scene*(255-fire)*(255-strength)>>16);
                return scene+((emission-scene)*strength>>8);
            }
            pixels[i]=unchecked((int)0xff000000)|(Blend(16)<<16)|(Blend(8)<<8)|Blend(0);
        }
    }
}
internal sealed record ExhaustStroke(V Mouth,V Tail,V Width,double Clock,bool Ion)
{
    internal int Add(List<HeatSpot> spots,V near,V far,V wing)
    {
        if(spots.Count>=320)return 0;
        var axis=far-near;
        double length=axis.Length,width=(wing-near).Length;
        if(!double.IsFinite(length+width)||width<.55||length<.5)return 0;
        var mid=near+axis*.45;
        var radius=.625*length;
        spots.Add(new((float)mid.X,(float)mid.Y,(float)radius,(float)(axis.X/length),(float)(axis.Y/length),
            (float)(radius/Math.Max(.9,width)),0,1,(float)Clock,0,Ion,Vapour.Exhaust));
        return spots.Count;
    }
}
internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        public void EnginePlume(V nozzle,V direction,double extent,double width,double clock,bool ion)
        {
            V tip=nozzle+direction.Unit*extent;
            V rim=Z;double h=width;
            Size(ref nozzle,ref tip,ref rim,ref width,ref h);
            Exhaust(nozzle,tip-nozzle,(tip-nozzle).Length,width,clock,ion);
        }
        public void Exhaust(V mouth,V direction,double extent,double width,double clock,bool ion)
        {
            V axis=direction.Unit,tail=mouth+axis*extent;
            V rim=axis.Cross(eye-mouth).Unit;
            if(rim.Length<.2)rim=axis.Cross(new V(.76,.27,.39)).Unit;
            V wing=rim*(width*3.53);
            V start=mouth-axis*(extent*.21),end=tail+axis*(extent*.13);
            bool was=Gear;Gear=false;
            Quad(start-wing,start+wing,end+wing,end-wing,0);
            var sheet=surfaces[^1];
            sheet.Opacity=0;
            sheet.Exhaust=new(mouth,tail,mouth+wing,clock,ion);
            // Model-space CAD uses short translucent vector ribbons instead.
            int first=surfaces.Count;
            const int count=7;
            for(int j=0;j<count;j++)
            {
                double phase=clock*17+j*1.91,fraction=j/(double)count;
                double travel=(clock*3.8+j*.381)%1;
                double size=width*(1-.72*travel)*(.44+.15*Math.Cos(phase));
                V center=mouth+axis*(extent*travel*.79)+rim*(width*.72*Math.Sin(phase*.54));
                V edge=rim*size,trail=axis*(extent*(.16+.08*fraction));
                Quad(center-edge,center+edge,center+trail+edge*.2,center+trail-edge*.2,
                    ion?(j%2==0?0x52CCFF:0x168BD7):(j%2==0?0xFF933C:0xF54918));
                surfaces[^1].Opacity=(byte)(189-132*travel);
            }
            for(int j=0;j<3;j++)
            {
                V stream=axis*(extent*(.42+.04*Math.Cos(31*clock)-j*.084));
                V edge=rim*(width*(1-.24*j));
                Quad(mouth-edge,mouth+edge,mouth+stream+edge*.3,mouth+stream-edge*.3,
                    j==2?0xF8FFFF:ion?(j==1?0x8FFBFF:0x259DDF):(j==1?0xFFF49A:0xFF9A1B));
            }
            VectorOnly(first);
            Gear=was;
        }
    }
}
