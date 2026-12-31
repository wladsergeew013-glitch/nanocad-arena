namespace CadDustLab;

internal static partial class WorldArt
{
    private static void DrawKit(Mesh m,V p,bool med,int uses,bool east,int detail,int hologram=0,double bearing=0)
    {
        var gear=new Gear(m,p,new(-Math.Cos(bearing),Math.Sin(bearing),0),Z,1,detail,hologram);
        if(east)gear.Dock(med,uses);
        else gear.Suitcase(med,uses);
    }

    private readonly partial struct Gear
    {
        private void Handle(double lid,int color)
        {
            for(int i=-1;i<=1;i+=2)
            {
                double a=i*7.9;
                Box(a,-1,lid+.44,4,4,.9,Graphite);
                Rail(P(a,-1,lid+.88),P(i*6.9,-1,lid+4.94),y,2.4,1.8,color);
                if(!Near)continue;
                Tube(P(a,.12,lid+1.24),P(a,.84,lid+1.24),x,1.65,Ink,1,false);
                Tube(P(a,.84,lid+1.24),P(a,.99,lid+1.24),x,1.04,Nickel,1,false);
            }
            Rail(P(-7.75,-1,lid+4.84),P(7.75,-1,lid+4.84),y,2.6,1.9,color);
            Tube(P(-5.65,-1,lid+4.84),P(5.65,-1,lid+4.84),y,2.79,Rubber);
            if(!Fine)return;
            for(int i=-4;i<=4;i+=2)
                Tube(P(i-.16,-1,lid+4.84),P(i+.16,-1,lid+4.84),y,2.94,Graphite);
        }
        private void Latch(double a,double h,int accent)
        {
            Box(a,10.96,h,4.55,1.32,7.15,Ink);
            Box(a,11.72,h-.15,3.54,.78,5.75,Steel);
            Box(a,12.21,h-.4,2.68,.34,3.05,Rubber);
            if(!Near)return;
            Tube(P(a-2.17,12.1,h+1.95),P(a+2.17,12.1,h+1.95),y,1.54,Nickel,1,false);
            Box(a,12.46,h-.34,1.97,.23,1.68,accent);
            Pin(a,12.1,h-2.48,.76);
        }
        private void FirstAid(double b,double h,int sign)
        {
            // Three flush arms instead of two objects crossing at their centres.
            Box(0,b,h,3.18,.44,10.2,Coral);
            for(int i=-1;i<=1;i+=2)Box(3.34*i,b,h,3.5,.44,3.16,Coral);
            if(Fine)
            {
                Box(0,b+.24*sign,h+4.89,3.15,.06,.37,0xFF8973);
                for(int i=-1;i<=1;i+=2)Box(3.33*i,b+.24*sign,h+1.42,3.49,.06,.31,0xFF8973);
            }
        }
        private void RoundClip(double x0,double z0)
        {
            Tube(P(x0,11.91,z0),P(x0,11.91,z0+.68),x,2.33,Paper,1,false);
            Tube(P(x0,11.91,z0+.68),P(x0,11.91,z0+4.75),x,2.15,Brass);
            Tube(P(x0,11.91,z0+4.75),P(x0,11.91,z0+5.73),x,2.15,0xFFCF68,.66);
            Tube(P(x0,11.91,z0+5.73),P(x0,11.91,z0+8.13),x,1.35,0xCD6838,.21);
        }
        internal void Suitcase(bool med,int count)
        {
            // The lid, corner guards and plaques remain at all distances.
            int accent=med?Coral:Amber,shade=med?Scarlet:0x9E6336;
            int casing=med?Ceramic:0x6E795F,relief=med?Porcelain:0x8B9173;
            double w=med?40:45,body=med?13:10.5,split=body+2.4,top=split+4.7;
            Shell(0,0,1.2,w+1,22.7,2.4,3.2,Rubber,.43);
            Shell(0,0,2.4+body/2,w,21,body,3.1,casing,.65);
            Shell(0,0,split+.47,w+.25,21.6,.94,3,Ink);
            Shell(0,0,split+1.98,w+.64,22.1,2.08,3.1,med?Coral:0x474F41,.34);
            Shell(0,0,split+3.86,w+.4,21.9,1.68,3.15,relief,.6);
            Handle(top,Steel);
            for(int i=-1;i<=1;i+=2)
            {
                double edge=i*(w*.5-2.27),latch=i*(w*.5-6.82);
                // Replaceable caps over the vulnerable ends of the case.
                Shell(edge,0,1.98,5.36,23.32,3.8,1.63,Graphite,.5);
                Shell(edge,0,top-1.6,5.45,23.45,4.34,1.52,Rubber,.53);
                Shell(edge,0,top+.59,4.08,18,.48,1.13,Graphite);
                Latch(latch,split,med?Coral:Amber);
                Box(latch,-10.8,split,5,1.4,4.4,Graphite);
                if(Near)
                {
                    Tube(P(latch-2.7,-11.52,split),P(latch+2.7,-11.52,split),y,1.76,Steel,1,false);
                    Box(latch,-10.83,6.69,5.65,.78,6.72,med?0xB4C7CE:0x474F41);
                    Box(latch,-11.41,6.69,4.42,.51,5.64,Graphite);
                    for(int k=-1;k<=1;k++)Box(latch,-11.83,6.69+k*1.41,3.48,.41,.69,Steel);
                    Box(latch,-11.56,split+1.73,3.1,.48,.61,accent);
                    Box(latch,10.66,6.45,2.5,.58,5.52,med?0xB0BEC5:0x505842);
                    Box(latch,11.02,6.5,1.65,.16,4.54,med?Nickel:0x959775);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Box(edge,j*10.56,body*.5+2.6,2.5,1.55,body-.55,Graphite);
                        Box(edge,j*11.4,body*.5+3,1.28,.25,body-2.92,Rubber);
                        Pin(edge,j*11.7,2.03);
                        Pin(edge,j*11.7,top-1.4);
                    }
                }
                if(!Fine)continue;
                for(int j=-1;j<=1;j+=2)
                {
                    Box(latch,j*5,top+.1,1.73,7,.2,med?0xB4C7CE:0x58644A);
                    Box(latch,j*5,top+.27,.98,6,.22,relief);
                    Box(edge,j*6.8,top+.98,2.45,.64,.33,Steel);
                }
            }

            // Recessed front and rear badges. Both can be read on approach.
            for(int i=-1;i<=1;i+=2)
            {
                double mid=2.4+body*.5;
                Panel(0,10.7*i,mid,med?15:19,body-.32,.45,1.54,med?0x9FB6C2:0x333C36);
                Panel(0,11.04*i,mid,med?13.78:17.65,body-1.18,.3,1.35,med?Porcelain:Ink);
                if(med)FirstAid(11.44*i,mid,i);
                else
                {
                    // One live cartridge per resupply. Empty recesses and
                    // retaining clips stay in place as the stock runs down.
                    for(int k=0;k<4;k++)
                    {
                        double a=(k-1.5)*3.94;
                        if(i>0&&Near)
                        {
                            Box(a,11.27,mid,2.85,.21,7.44,Graphite);
                            if(k<count)RoundClip(a,mid-3.98);
                            else Box(a,11.44,mid+.33,1.68,.22,5.9,Rubber);
                            Box(a,13.45,mid-.97,2.02,.28,1.73,k<count?Steel:Slate);
                        }
                        else
                        {
                            Box(a,11.35*i,mid-.64,2.15,.45,4.05,k<count?Amber:Graphite);
                            Tube(P(a,11.35*i,mid+1.32),P(a,11.35*i,mid+3.16),x,1.99,k<count?Brass:Graphite,.27,false);
                        }
                    }
                    if(i>0&&Near)
                    {
                        Box(0,13.07,mid-.97,17.92,.52,1.69,Graphite);
                        for(int k=-1;k<=1;k+=2)Box(8.67*k,11.96,mid-.97,.78,2.65,1.74,Slate);
                    }
                }
            }
            // Side inspection windows reflect the real number of uses.
            for(int i=-1;i<=1;i+=2)
            {
                double a=w*.5,mid=body*.5+2.32;
                Gauge((a+.18)*i,0,mid,14.58,body-1,.64,1.28,med?Scarlet:Graphite);
                Gauge((a+.64)*i,0,mid,13.2,body-2.45,.46,.94,Ink);
                for(int k=0;k<4;k++)
                {
                    double b=4.62-k*3.08;
                    int tint=k<count?accent:Graphite;
                    Box((a+1)*i,b,mid,.39,1.98,body-4.9,tint);
                    if(Fine&&k<count)Box((a+1.22)*i,b,mid+(body-6.8)*.5,.1,1.98,1.1,med?0xFFADA0:Paper);
                }
                if(Near)Box((a+.45)*i,0,top-1.22,.96,10.45,1.45,shade);
            }
            if(!Near)return;
            Box(0,6.92,top+.12,18.48,4.73,.26,med?Coral:Graphite);
            if(med)
            {
                Box(0,11.22,split+1.96,12.41,.56,1.87,Scarlet);
                for(int k=0;k<4;k++)Box((k-1.5)*2.87,11.66,split+1.96,2.2,.36,.95,k<count?Porcelain:Ink);
                Box(-6.34,6.92,top+.36,1.06,3.42,.22,Porcelain);
                Box(-6.34,6.92,top+.36,3.72,1.06,.22,Porcelain);
                for(int i=0;i<4;i++)Box(-1.6+i*2.39,6.92,top+.39,1.59,2.42,.23,i<count?Nickel:Scarlet);
            }
            else
            {
                for(int i=-3;i<=3;i++)
                    Rail(P(i*2.3-.64,5.16,top+.31),P(i*2.3+.64,8.64,top+.31),u,.22,1.17,Amber);
                Box(0,11.11,split+2.1,14.24,.16,1.09,Amber);
            }
            if(!Fine)return;
            Box(0,-6.5,top+.18,12.64,3,.32,Graphite);
            for(int i=-4;i<=4;i++)Box(i*1.16,-6.5,top+.4,.51,2.37,.18,Ink);
            Box(-9.38,10.79,5.22,2.54,.61,2.69,Ink);
            Box(-9.38,11.18,5.22,1.54,.19,1.63,Teal);
            for(int i=0;i<4;i++)Box(9.4,10.64,5.02+i*.7,2.6,.31,.39,Graphite);
        }
    }
}
