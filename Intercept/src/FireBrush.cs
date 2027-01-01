namespace CadDustLab;

// Camera-facing slices stay in BSP order. Split polygons sample the same
// projected field, so neither the near plane nor a wall restarts the texture.
internal enum Vapour { Exhaust, Jet, Combustion, Plasma, Smoke, Light, Dust, Powder }
internal readonly record struct HeatSpot(float X,float Y,float Radius,float DX,float DY,
    float Aspect,float Heat,float Strength,float Phase,float Seed,bool Ionic,Vapour Mode=Vapour.Jet);

internal readonly struct FireBrush
{
    private readonly float cx,cy,s,t,aspect,heat,alpha;
    private readonly int u,v,stepX,phase;
    private readonly int[] gradient;
    private readonly Vapour mode;
    public FireBrush(HeatSpot spot,float left,float top,float scale)
    {
        cx=left+(800+spot.X)*scale-.5f;
        cy=top+(450-spot.Y)*scale-.5f;
        float unit=1/Math.Max(.5f,spot.Radius*scale);
        stepX=spot.Radius*scale>=30?2:1;
        s=spot.DX*unit;t=-spot.DY*unit;
        aspect=spot.Aspect;
        u=(int)(spot.Seed*631-spot.Phase*96);
        v=(int)(spot.Seed*107+spot.Phase*17);
        heat=spot.Heat;alpha=spot.Strength;
        mode=spot.Mode;
        phase=(int)Math.Abs(spot.Phase*36)%ExhaustAtlas.Phases;
        gradient=mode switch
        {
            Vapour.Exhaust=>spot.Ionic?Colors.Nitro:Colors.Reheat,
            Vapour.Smoke=>Colors.Smoke,
            Vapour.Dust=>Colors.Dust,
            Vapour.Powder=>Colors.Powder,
            Vapour.Plasma=>Colors.Plasma,
            Vapour.Combustion=>Colors.Gas,
            _=>spot.Ionic?Colors.Ion:Colors.Fuel
        };
    }

    // Only the small spans occupied by a visible fire patch are shaded.
    // The turbulence tile repeats without a seam, and is shared by every jet.
    internal void Shade(int[] pixels,int width,int y,int start,int stop)
    {
        float a=(start-cx)*s+(y-cy)*t,b=((y-cy)*s-(start-cx)*t)*aspect;
        float step=t*aspect*stepX,advance=s*stepX;
        if(mode==Vapour.Exhaust)
        {
            ExhaustAtlas.Span(pixels,y*width+start,y*width+stop,a,b,s,-t*aspect,phase,gradient);
            return;
        }
        var noise=Colors.Turbulence;
        int offset=y*width;
        for(int x=start;x<stop;x+=stepX,a+=advance,b-=step)
        {
            float r=a*a+b*b;
            if(r>=1)continue;
            int nu=(int)(a*42+128)+u,nv=(int)(b*57+128)+v;
            float density=(1-r);
            float turbulence=noise[(nu&255)|((nv&255)<<8)];
            float value=density*(1.16f+turbulence)-.10f;
            if(mode==Vapour.Light)value=density;
            else if(mode==Vapour.Jet)
            {
                // A longitudinal flow and finer curling edges, sampled in ray space.
                int w=nv+(int)(turbulence*15);
                float shear=noise[((nu*2-v-57)&255)|(((w*3+u)&255)<<8)];
                value=density*(1.22f+.96f*turbulence+.41f*shear)-.12f;
                turbulence+=shear*.55f;
            }
            else
            {
                int w=nv+(int)(turbulence*19);
                float eddy=noise[((w*2+71)&255)|(((nu*2-53)&255)<<8)];
                value=density*(1.35f+.95f*turbulence+.51f*eddy)-.138f;
                if(mode is Vapour.Combustion or Vapour.Plasma)
                {
                    float rim=noise[((w*4+33)&255)|(((nu*3-u+17)&255)<<8)];
                    value+=density*.26f*rim;
                    turbulence+=.46f*eddy+.17f*rim;
                }
            }
            if(value<=0)continue;
            int k=Math.Min(255,(int)(value*value*alpha*212));
            if(k<=0)continue;
            int index=(int)(heat+value*92-a*18+turbulence*47);
            if(mode is Vapour.Smoke or Vapour.Dust or Vapour.Powder)index=(int)(heat+110*turbulence+44*a-36*density);
            else if(mode is Vapour.Combustion or Vapour.Plasma)index=(int)(heat+value*76+69*turbulence-21*a);
            int color=gradient[Math.Clamp(index,0,255)];
            int end=Math.Min(stop,x+stepX);
            for(int j=x+offset;j<end+offset;j++)
            {
                int old=pixels[j];
                int rb=((old&0xff00ff)*(256-k)+(color&0xff00ff)*k+0x800080)>>8;
                int g=((old&0x00ff00)*(256-k)+(color&0x00ff00)*k+0x008000)>>8;
                pixels[j]=unchecked((int)0xff000000)|(rb&0xff00ff)|(g&0xff00);
            }
        }
    }

    internal static class Colors
    {
        internal static readonly float[] Turbulence=Bake();
        internal static readonly int[] Nitro=Ramp(0x0C6AD9,0x148DEB,0x21B5FF,0x44ECFF,0x7DFBFF,0xBEFFFF,0xF5FFFF);
        internal static readonly int[] Reheat=Ramp(0xAC3B18,0xF34910,0xFF7015,0xFFAE2A,0xFFDF76,0xFFFAAB,0xFFFFFF);
        internal static readonly int[] Gas=Ramp(0x282736,0x522725,0xA73112,0xE54C09,0xFF7F0F,0xFFBF33,0xFFE983,0xFFFFEC);
        internal static readonly int[] Plasma=Ramp(0x1D2237,0x273458,0x3444A6,0x265BDA,0x30AEFA,0x77FAFF,0xB6FFFD,0xFCFFFF);
        internal static readonly int[] Dust=Ramp(0x584D4A,0x897A6A,0xACA194,0xCDC2AC,0xEBDEBC);
        internal static readonly int[] Powder=Ramp(0x7192A8,0xAAC1D1,0xDCEAF3,0xF5FCFF,0xFFFFFF);
        internal static readonly int[] Smoke=Ramp(0x161D2B,0x30313B,0x434149,0x534D50,0x6C6461,0x897C6E,0xB3A091,0xD6CEC1);
        internal static readonly int[] Fuel=Ramp(0x393246,0x5D3024,0xC62A0B,0xFF4008,0xFF780A,0xFFBC28,0xFFF09B,0xFFFFF1);
        internal static readonly int[] Ion=Ramp(0x262338,0x56243D,0xBD2847,0xF14559,0xFF8364,0xFFC79E,0xC6FAFF,0xFCFEFF);
        private static int[] Ramp(params int[] colors)
        {
            var result=new int[256];
            for(int j=0;j<result.Length;j++)
            {
                double position=j*(colors.Length-1)/255d;
                int a=Math.Min(colors.Length-2,(int)position);
                for(int channel=0;channel<24;channel+=8)
                {
                    int from=colors[a]>>channel&255,to=colors[a+1]>>channel&255;
                    result[j]|=(int)Math.Round(from+(to-from)*(position-a))<<channel;
                }
            }
            return result;
        }
        private static float[] Bake()
        {
            uint state=633199;
            var field=new float[256*256];
            static float Smooth(float x)=>x*x*(3-2*x);
            for(int step=32;step>=2;step/=2)
            {
                int n=256/step;
                float gain=.56f*MathF.Pow(step/32f,.68f);
                var knots=new float[n*n];
                for(int i=0;i<knots.Length;i++)
                {
                    state=unchecked(state*1664525u+1013904223u);
                    knots[i]=((state>>8)/8388608f-1)*gain;
                }
                for(int y=0;y<256;y++)
                {
                    float fy=Smooth((y%step)/(float)step);
                    int row=y/step*n,next=(row+n)%knots.Length;
                    for(int x=0;x<256;x++)
                    {
                        float fx=Smooth((x%step)/(float)step);
                        int left=x/step,right=(left+1)%n;
                        float t=knots[row+left]*(1-fx)+knots[row+right]*fx;
                        float b=knots[next+left]*(1-fx)+knots[next+right]*fx;
                        field[y*256+x]+=t*(1-fy)+b*fy;
                    }
                }
            }
            return field;
        }
    }
}
