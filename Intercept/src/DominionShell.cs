namespace CadDustLab;
internal static partial class WorldArt
{
    // Domed, overlapping pauldrons. Rings are described from the floating
    // lower lip up to the narrow crown at the collar.
    private static void Pauldron(Mesh m,V c,V x,V f,V up,int side,int paint,bool heavy)
    {
        V o=x*side;
        double scale=heavy?1:.685;
        V P(double i,double j,double k)=>c+(o*i+f*j+up*k)*scale;
        void Section(double a,double b,double r,double t,int color)
        {
            V low=P(-a*.155,0,a),high=P(-b*.155,0,b);
            m.Round(low,high,x,r*scale,r*scale*1.12,color,t/r,true);
        }
        Section(-10,-5.7,9.76,10.01,Joint);
        Section(-8.28,-4.5,10.32,10.51,0xBB4925);
        Section(-5.4,-3.12,10.87,10.61,0x532C28);
        Section(-4,2.4,11.06,10.93,paint);
        Section(2.31,7.63,10.91,8.52,paint);
        Section(7.5,10.6,8.59,5.25,paint);
        Section(10.49,11.42,5.32,2.79,0xFF8642);
        // Flank emblem, inset stamps on the leading edge and the rear seam.
        m.Stamp(P(9.68,0,.79),f*scale,up*scale,o,paint,0x793A29,stackalloc (double,double)[]{
            (-5.85,-4.26),(3.23,-4.26),(6.16,-1.34),(5.4,3.54),(2.62,5.96),(-4.84,4.92),(-6.34,2.46)},.17,scale);
        Squadron(m,P(11.25,0,1.08),f,up,1.95*scale,o);
        Squadron(m,P(.24,12.41,.2),x,up,1.54*scale,f);
        for(int j=-1;j<=1;j++)
        {
            V a=P(j*2.52,-12.15,-3);
            m.Mark(f*(-1),a,a+x*scale,a+(x*2.57+up*4.08)*scale,a+(x*1.57+up*4.08)*scale,0x63302A);
        }
        m.Round(P(6.6,0,-8.1),P(10.24,0,-8.1),f,3.56*scale,3.56*scale,Strap,.91,true);
        m.Round(P(10.18,0,-8.1),P(10.69,0,-8.1),f,2.56*scale,2.56*scale,AlloyEdge,.81);
        m.Round(P(10.6,0,-8.1),P(10.99,0,-8.1),f,1.27*scale,1.27*scale,Hazard);
    }

    private static void Cuirass(Mesh m,V c,V x,V f,V up,int paint,int number,bool heavy)
    {
        double k=heavy?1.13:.94;
        V P(double i,double j,double h)=>c+(x*i+f*j+up*h)*k;
        m.Stamp(c,x*k,up*k,f,paint,0x743121,stackalloc (double,double)[]{
            (-10,-2.62),(-6.45,-6.42),(6.45,-6.42),(10,-2.62),(10.69,2.61),
            (8.72,5.67),(-8.72,5.67),(-10.69,2.61)},.09,1.22*k);
        // Independent lower flaps clear the abdomen on a crouch.
        for(int s=-1;s<=1;s+=2)
        {
            V low=P(s*6.86,-1.49,-6.41);
            m.Bevel(low+x*(s*.78)-up*(k*1.29),low+up*(k*2.22),x,2.22*k,1.27*k,0xAC4924,.88);
            m.Round(P(s*8.46,.06,-1.55),P(s*8.46,.27,-1.55),x,.45*k,.45*k,0x562C21);
            m.Part(P(s*9.39,-1.64,.72),P(s*8.66,-1.78,4.41),x,.59*k,1.54*k,0xF78240);
        }
        Stencil(m,P(-5.14,.42,-.57),x,up,f,number,1.18*k);
        for(int j=0;j<3;j++)
            m.Mark(f,P(3.21,.4,-2.63+j*1.42),P(7.29,.4,-2.63+j*1.42),
                      P(7.29,.4,-1.93+j*1.42),P(3.21,.4,-1.93+j*1.42),CombatWhite);
        if(!heavy)return;
        // A three-pronged power coupler connects the chest to the collar.
        V hub=P(0,.29,-.06);
        m.Round(hub,hub+f*.79,x,2.31,2.31,0x793A29,.93,true);
        m.Round(hub+f*.75,hub+f*1.14,x,1.88,1.88,ShellPlate,.93,true);
        m.Round(hub+f*1.12,hub+f*1.51,x,1.06,1.06,Hazard);
        for(int j=0;j<3;j++)
        {
            double a=j*Math.Tau/3;
            V d=up*Math.Cos(a)+x*Math.Sin(a);
            m.Part(hub+f*.77+d*2,hub+f*.77+d*2.91,f,.42,.48,Joint);
        }
    }

    private static void Gauntlet(Mesh m,V wrist,V f,V x,V up,int paint)
    {
        V P(double i,double j,double k)=>wrist+x*i+f*j+up*k;
        m.Bevel(P(0,0,2.1),P(0,4.11,-4.77),x,5.71,4.01,Joint,1.12);
        m.Bevel(P(0,0,1.02),P(0,.28,-3.61),x,6.53,4.52,ShellPlate,.91);
        m.Bevel(P(0,-.52,2.42),P(0,2.22,-1.67),x,6.52,5.45,paint,.95);
        m.Part(P(0,5.75,1.25),P(0,6.4,-.23),x,3.64,.58,Hazard);
        for(int j=0;j<4;j++)
        {
            double i=(j-1.5)*2.84,tip=Math.Abs(j-1.5)*.8;
            m.Bevel(P(i,4.89,-1.01),P(i,6.29,-4.48+tip),x,1.46,2.53,Ballast,.91);
            m.Bevel(P(i,6.18,-4.09+tip),P(i,5.31,-7.11+tip),x,1.31,2.12,ShellPlate,.9);
            m.Bevel(P(i,5.31,-7.04+tip),P(i,1.34,-7.3+tip),x,1.26,1.74,Joint,.81);
        }
        m.Bevel(P(4.58,2,-1),P(6.38,1.44,-4.41),f,2.46,2.1,ShellPlate,.87);
        m.Bevel(P(6.38,1.44,-4.41),P(3.11,2.05,-6.29),f,1.91,1.85,Ballast,.95);
    }
}
