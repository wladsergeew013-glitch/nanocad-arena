namespace CadDustLab;

internal static partial class WorldArt
{
    private readonly partial struct Gear
    {
        private const int Cobalt=0x465EA5,Plasma=0x8B96FF,Quartz=0xCBD9FF;

        internal void Dock(bool repair,int count)
        {
            double length=repair?37:42;
            int accent=repair?Teal:Plasma,signal=repair?Ice:Quartz,baseColor=repair?Sea:Cobalt;
            Shell(0,0,1.58,length,23,3.15,5,Ink,.45);
            Shell(0,0,3.48,length+.85,22.86,1.33,4.7,baseColor);
            Shell(0,0,4.93,length,22.8,1.65,4.48,Graphite);
            for(int i=-1;i<=1;i+=2)
            {
                double a=(length*.5-3.98)*i;
                Shell(a,0,2.1,9.52,18.75,4.2,3.04,Graphite,.53);
                Shell(a,0,4.18,9.86,19.65,1.2,3.26,Ceramic);
                if(Near)Shell(a,0,5.08,8.94,18.46,.63,2.83,Slate);
                if(repair)
                {
                    Rail(P(i*13.85,0,5.12),P(i*16.66,0,17.92),x,6.58,13,Rubber,.81);
                    Rail(P(i*17,0,5.1),P(i*19.28,0,16.96),x,2.65,11.38,Ceramic,.69);
                    Rail(P(i*18.51,0,7.36),P(i*20.55,0,16.74),x,.65,6.81,Teal,.67);
                    Rail(P(i*15.25,0,18.4),P(i*9.48,0,25.86),y,10.48,5.98,Porcelain,.65);
                    Rail(P(i*12.23,0,18.7),P(i*7.75,0,24),y,11.2,1.08,Sea);
                    Rail(P(i*12.23,5.46,18.7),P(i*7.75,5.46,24),y,.75,.51,Ice);
                    Tube(P(i*16.45,5.31,17.59),P(i*16.45,7.25,17.59),x,6.24,Steel);
                    Tube(P(i*16.45,7.25,17.59),P(i*16.45,7.83,17.59),x,4.68,Deep);
                    Tube(P(i*16.45,7.83,17.59),P(i*16.45,8.02,17.59),x,2.85,Ice);
                    if(Near)
                    {
                        Tube(P(i*16.45,-5.27,17.59),P(i*16.45,-6.42,17.59),x,5.44,Steel);
                        Tube(P(i*16.45,-6.42,17.59),P(i*16.45,-6.72,17.59),x,4.14,Deep);
                        Tube(P(i*16.45,-6.72,17.59),P(i*16.45,-7,17.59),x,1.78,Teal);
                        Rail(P(i*13.97,-6.67,6),P(i*15.68,-6.22,15.55),x,4.5,1.77,Slate);
                        Rail(P(i*13.97,-7.59,6),P(i*15.68,-7.15,15.55),x,2.41,.4,Deep);
                        Rail(P(i*14.19,-7.95,7.37),P(i*15.21,-7.56,13.13),x,.99,.38,Ice);
                    }
                    if(Fine)
                    {
                        Tube(P(i*16.45,8.02,17.59),P(i*16.45,8.21,17.59),x,1.24,Glow);
                        for(int k=0;k<3;k++)Box(18.9*i,0,9.5+1.3*k,1.99,9,.52,Rubber);
                    }
                }
                else
                {
                    Shell(18.98*i,0,10.96,5.45,15.78,11.9,2.26,Graphite,.65);
                    Shell(18.65*i,0,17.8,6.84,16.53,3.57,2.52,Porcelain,.62);
                    Shell(18.65*i,0,20.05,4.42,11.24,1.28,1.27,Deep);
                    Shell(18.65*i,0,20.79,1.48,8.28,.47,.59,Ice);
                    Rail(P(20.37*i,0,5.16),P(22.28*i,0,15.64),y,12.76,3.24,Ceramic,.84);
                    Rail(P(22.24*i,0,6.7),P(23.71*i,0,14.18),y,6.13,.91,Ink,.71);
                    Rail(P(22.74*i,0,7.5),P(24.18*i,0,13.43),y,2.32,.37,accent,.61);
                    if(Fine)
                        for(int k=-1;k<=1;k++)Box(i*19.01,8.07,10.85+k*1.72,3.54,.56,.81,Steel);
                }
            }

            // Four individually removable cartridges. Empty sockets retain
            // their metal end caps so usage remains legible from the side.
            if(repair)
            {
                Shell(0,-1.05,11,22.35,12.46,11.68,3.86,Deep);
                Tube(P(0,0,5.7),P(0,0,19.05),x,15.72,Sea);
                Tube(P(0,0,19.05),P(0,0,20.41),x,17.41,Ink);
                Tube(P(0,0,20.41),P(0,0,21.47),x,16.39,Steel,.84);
                Tube(P(0,0,21.47),P(0,0,22.11),x,11.17,Ice);
                Tube(P(0,0,22.11),P(0,0,23.93),x,8.75,Deep,.82);
                Tube(P(0,0,23.93),P(0,0,24.21),x,5.11,Glow);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Tube(P(0,5.73*sign,12),P(0,9.67*sign,12),u,15.52,Rubber,1,false);
                    Tube(P(0,9.67*sign,12),P(0,10.9*sign,12),u,14.08,Ceramic,.87,false);
                    Tube(P(0,10.9*sign,12),P(0,11.34*sign,12),u,10.83,Sea,1,false);
                    Tube(P(0,11.34*sign,12),P(0,11.64*sign,12),u,9.97,Ink,1,false);
                    Tube(P(0,11.64*sign,12),P(0,11.85*sign,12),u,7.55,Teal,1,false);
                    Tube(P(0,11.85*sign,12),P(0,12.18*sign,12),u,5.94,Ice,.69,false);
                    if(Near)
                    {
                        Box(0,12.4*sign,12,1.28,.37,4.09,Deep);
                        Box(0,12.4*sign,12,4.09,.37,1.28,Deep);
                    }
                }
            }
            else
            {
                // Keep the backplate aft of all four sockets. An intersecting
                // wall can hide a cell on one side and expose it on the other.
                Panel(0,-7.68,11.44,34.06,12.41,2.44,2.78,Graphite);
                Panel(0,-9.22,11.48,29.88,10.34,.83,2.18,Ceramic);
                Panel(0,-9.84,11.48,26.61,8.29,.57,1.92,Deep);
                if(Fine)for(int side=-1;side<=1;side+=2)
                {
                    Box(side*15.51,-9.15,11.36,1.76,.66,5.72,Steel);
                    for(int j=-1;j<=1;j++)Box(side*15.51,-9.6,11.36+1.49*j,1.07,.33,.68,Ink);
                }
            }
            for(int k=0;k<4;k++)
            {
                double a=repair?(k<2?k*4.22-13.42:9.2+(k-2)*4.22):(k-1.5)*8.55;
                int tint=k<count?accent:Graphite,lit=k<count?signal:Slate;
                if(repair)
                {
                    Tube(P(a,8.2,5.16),P(a,8.2,6.61),x,4.16,Rubber);
                    Tube(P(a,8.2,6.61),P(a,8.2,13.58),x,3.22,tint);
                    Tube(P(a,8.2,13.58),P(a,8.2,14.83),x,3.87,Steel,.8);
                    if(Near)
                    {
                        Tube(P(a,8.2,7.8),P(a,8.2,11.97),x,3.34,lit);
                        Tube(P(a,8.2,14.83),P(a,8.2,15.39),x,1.91,lit);
                        if(k<count&&Fine)Box(a-.52,9.79,9.86,.42,.25,3.58,Glow);
                    }
                }
                else
                {
                    Shell(a,1,7.06,8.44,14.2,3.05,2.32,Rubber);
                    Shell(a,1,11.42,7.66,13.38,6.9,2.18,tint,.45);
                    Shell(a,1,15.18,7.98,13.79,1.18,2.25,lit);
                    Shell(a,1,17.19,7.72,13.5,2.9,2.04,Graphite,.47);
                    Shell(a,1,19.58,7.37,12.68,2.25,1.99,Steel,.43);
                    Shell(a,1,21.09,5.28,8.28,1.19,1.64,Ink);
                    Shell(a,1,21.98,3.35,6.18,1.15,1.11,lit);
                    Box(a,8.19,12,3.35,.93,6.55,Ink);
                    double cell=(k-1.5)*5.97;
                    Box(cell,-10.25,11.55,4.46,.39,5.77,tint);
                    if(Near)
                    {
                        Box(cell,-10.51,11.55,2.02,.16,4.15,lit);
                        if(k<count&&Fine)Box(cell,-10.68,12.08,.72,.18,2.69,Glow);
                    }
                    Box(a,8.77,12,1.81,.36,5.17,lit);
                    if(Fine&&k<count)
                    {
                        Box(a,8.99,11.86,.64,.12,3.42,Glow);
                        Box(a,1,22.66,1.13,4.44,.24,Glow);
                    }
                }
                if(Near)
                {
                    Box((k-1.5)*3.26,11.48,3.22,2.26,.41,.83,lit);
                    Box((k-1.5)*3.26,-11.48,3.22,2.26,.41,.83,lit);
                }
            }
        }
    }
}
