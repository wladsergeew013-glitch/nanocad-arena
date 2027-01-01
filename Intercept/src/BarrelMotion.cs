namespace CadDustLab;

// The simulation hands the renderer a time, never an offset. Zero travel at
// ignition keeps the first visible projectile on the fully extended muzzle.
internal static class BarrelMotion
{
    internal const double Recovery=.54, Rapid=.125;
    internal static double Pulse(double elapsed,bool cannon)=>
        Math.Clamp(1-elapsed/(cannon?Recovery:Rapid),0,1);
    internal static double Stroke(double remaining)
    {
        if(!(remaining>0&&remaining<1))return 0;
        double t=1-remaining;
        if(t<.145)return 1-Math.Pow(1-t/.145,3);
        double back=Math.Clamp((t-.186)/.814,0,1);
        return 1-back*back*(3-2*back);
    }
    internal static double Slide(int unit,int kind,double pulse)=>Stroke(pulse)*(unit switch
    {
        Titan.Rampart=>16.7,Titan.Colossus=>7.3,
        2 or 4 when kind!=3=>kind switch{2=>12.25,1=>6.3,_=>9.6},
        _=>kind==3?0:3.64
    });
    internal static double SideSlide(double pulse)=>Stroke(pulse)*5.64;
}
internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        // Heat, travelling gas, and muzzle brake jets use the same local-to-world
        // transform as the metal. The front flash stays visible from the side.
        public void MuzzleBlast(V mouth,V forward,V across,double width,double pulse,bool ion,bool cannon,int sign)
        {
            if(!(pulse>0)||width<=0)return;
            double age=1-Math.Clamp(pulse,0,1);
            V start=mouth,tip=mouth+forward;
            double size=width,dummy=width;
            Size(ref start,ref tip,ref across,ref size,ref dummy);
            V axis=(tip-start).Unit,tall=axis.Cross(across);
            var toward=eye-start;
            if(toward.Length<7)return;
            var right=VapourView.Right;
            var up=VapourView.Up;
            if(right.Length<.5)
            {
                right=Z.Cross(toward).Unit;
                if(right.Length<.2)right=across;
                up=toward.Unit.Cross(right);
            }
            bool saved=Gear;
            Gear=false;ColdPlasma=ion;LongRange=true;
            VapourAge=age*(cannon?.67:.19);
            double seed=sign<0?2.89:9.51;
            double life=Math.Clamp(1-age/(cannon?.312:.64),0,1);
            if(life>0)
            {
                int rim=ion?0x2BB9FF:0xFF761D,warm=ion?0x78F7FF:0xFFD05E;
                double w=size*Math.Sqrt(life),reach=w*(ion?6.6:8.25);
                double lobe=(1-life)*1.61;
                var core=start+axis*(w*1.52);
                Haze(core,right,up,w*4.77,rim,107*life,seed);
                // Axial incandescent core and the expanding outer gas.
                Fire(core,right,up,w*1.88,rim,ion?0x81FFED:0xFFCF43,seed+lobe,false);
                Fire(start+axis*(reach*.53),right,up,w*1.43,warm,ion?0xE2FFFF:0xFFF9BD,seed-lobe,false);
                Streak(start+axis*reach,start,w*1.06,warm);
                Streak(start+axis*(reach*.81),start+toward.Unit*(w*.16),w*.62,0xFFFEF3);
                if(cannon)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        V fin=ion?tall:across;
                        V jet=start+(fin*(i*3.86)+tall*(i*.52)+axis*.93)*w;
                        var source=start+axis*(.5*w);
                        Streak(jet,source,.63*w,warm);
                        Fire((jet+source)*.5,right,up,.84*w,rim,ion?0x53D7FF:0xFF9423,seed+i+lobe,false);
                    }
                }
            }
            if(cannon&&age>.045&&toward.Length<1980)
            {
                double d=age-.045;
                double strength=Math.Min(1,d*11)*pulse*pulse;
                for(int i=0;i<3;i++)
                {
                    double a=seed+2.36*i;
                    V drift=tall*(d*(1.9+Math.Cos(a)))+across*(Math.Sin(a)*(.46+d*2.7));
                    V smoke=start+(axis*(1.15+i*.83+Math.Sqrt(d)*(3.1+i*.83))+drift)*size;
                    Haze(smoke,right,up,size*(1.35+d*3.66-i*.13),ion?0x61E5FF:0x727176,
                        strength*(ion?68:145),a+d*.9);
                }
            }
            Gear=saved;
        }
    }
}
