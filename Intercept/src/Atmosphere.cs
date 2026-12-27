namespace CadDustLab;
public sealed partial class GameAudio
{
    internal static bool IsAmbience(Sound kind)=>kind is Sound.Harbour or Sound.Furnace or Sound.Ice;

    // The operator hears one quiet stereo bed, even between firefights.
    // Generate it once for the mixer. Warm up the filters, then crossfade
    // the head and tail of the recording instead of restarting each gust.
    private static short[] Atmosphere(Sound kind)
    {
        const int fade=Rate/2;
        int length=Rate*(kind==Sound.Ice?10:kind==Sound.Harbour?9:8);
        var data=new short[length];
        var random=new Random(345630+(int)kind);
        double sub=0,low=0,air=0,dust=0,ripple=0,grit=0,wire=0;
        for(int i=0;i<length+fade;i++)
        {
            double t=i/(double)Rate;
            double n=random.NextDouble()*2-1;
            sub+=.004*(n-sub);low+=.027*(n-low);
            air+=.105*(n-air);dust+=.47*(n-dust);
            // Gusts interfere at different rates on each surface.
            double spread=.7+.18*Math.Sin(t*1.76)+.09*Math.Cos(t*4.92);
            double wave;
            if(kind==Sound.Harbour)
            {
                double breakwater=Math.Max(0,Math.Sin(t*2.35-.13));
                double tide=.38+.25*Math.Cos(t*1.21)+.05*Math.Sin(t*6.3);
                wire+=.032+.002*Math.Sin(t*1.3);
                wave=spread*(sub*2.1+low*.7)+breakwater*(air*.29+dust*.054)+
                    tide*.045*Math.Cos(wire)+.017*Math.Cos(t*569);
                double wake=t-3.1;
                if(wake>0&&wake<1.6)wave+=Math.Sin(Math.PI*wake/1.6)*(.069*Math.Sin(391*wake)+.032*Math.Sin(396*wake));
            }
            else if(kind==Sound.Ice)
            {
                // Thin crosswind, distant pressure cracks and blown snow.
                wire+=.041+.0042*Math.Sin(t*2.4)+.003*low;
                wave=spread*(sub*1.89+low*.51+air*.27)+.031*Math.Sin(wire)+.016*Math.Cos(638*t);
                if(random.NextDouble()<.0019)grit=random.NextDouble()*.35;
                grit*=.997;
                wave+=grit*(dust-air)*.43;
                double crack=t<4?t-2.28:t<7?t-6.768:t-7.11;
                if(crack>=0&&crack<.46)
                    wave+=Math.Min(1,crack*360)*Math.Exp(-12*crack)*
                        (.114*Math.Sin(crack*(2924-2600*crack))+.35*(dust-air)+.41*low);
            }
            else
            {
                // Long exhaust rush, then a die closing in the next hall.
                ripple+=.0119+.0002*Math.Sin(t*5.7);
                double steam=Math.Max(0,Math.Sin(1.48*t))*(.21+.11*Math.Cos(.74*t));
                wave=sub*2.12+low*.82+steam*(air+dust*.27)+.033*Math.Cos(ripple)+.019*Math.Cos(ripple*2.02);
                double press=t<3?t-1.42:t<6?t-4.95:t-6.23;
                if(press>0&&press<.85)
                    wave+=Math.Min(1,press*250)*Math.Exp(-6*press)*
                        (.16*Math.Sin(press*596)+.052*Math.Sin(press*1937)+1.55*low+.36*air);
            }
            double value=Math.Clamp(wave,-1.25,1.25)*(kind==Sound.Furnace?3480:3940);
            if(i<length)data[i]=(short)value;
            else
            {
                int j=i-length;
                double angle=Math.PI*j/(2*fade);
                data[j]=(short)(value*Math.Cos(angle)+data[j]*Math.Sin(angle));
            }
        }
        return data;
    }
}