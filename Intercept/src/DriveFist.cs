namespace CadDustLab;

// Local animation clock in seconds. The hit plane is the same in the
// authoritative simulation, the cockpit projection and the world rig.
internal readonly struct DriveFist
{
    internal const double Contact=.32,Duration=.78;
    internal readonly double Load,Drive,Pass,Rest,Coil,Extend,Turn,Drop,Step,Lift;
    internal DriveFist(double phase)
    {
        double t=phase*Duration;
        Load=RamStroke.Ease(t/.205);
        Drive=RamStroke.Ease((t-.185)/.143);
        Pass=RamStroke.Ease((t-.329)/.105);
        Rest=RamStroke.Ease((t-.437)/.343);
        Coil=Load-Drive;
        Extend=Drive-Rest;
        Turn=-.54*Coil+.67*Extend+.19*(Pass-Rest);
        Drop=4.37*Coil+1.6*Extend+1.26*(Pass-Rest);
        Step=RamStroke.Ease((t-.082)/.203)-RamStroke.Ease((t-.478)/.302);
        Lift=Math.Sin(Math.PI*Step)*(t<.35?4.7:2.56);
    }
    internal double Through=>Pass-Rest;
    internal double Charge=>(Load-Rest)*(1-.66*Pass);
    internal void Stance(V f,V r,ref V hip,ref V chest,ref V neck,ref V head,ref V face,ref V ax)
    {
        face=f*Math.Cos(Turn)+r*Math.Sin(Turn);
        ax=face.Cross(new V(0,0,1));
        V pelvis=f*(Step*4.8-Coil*2.35)+r*(2.5*Coil-1.6*Extend);
        V lean=pelvis+f*(Extend*4.7-1.35*Coil)+r*(2.2*Through-.85*Extend);
        hip+=pelvis;chest+=lean;neck+=lean;head+=lean+face*(1.9*Extend);
    }
    internal void Arm(V foot,V f,V r,double bob,V shoulder,out V elbow,out V wrist)
    {
        var z=new V(0,0,1);
        // Draw outwards and back. The target follows an inward rising arc.
        V target=foot-r*(19.87+9.1*Coil-16.6*Extend-6.75*Through)
             +f*(10.48-12.65*Coil+34.6*Extend-5.7*Through)
             +z*(29.26-bob+11.5*Coil+25.8*Extend+4.33*Through);
        V d=target-shoulder,axis=d.Unit;
        double reach=Math.Clamp(d.Length,6,30.77);
        wrist=shoulder+axis*reach;
        // Two rigid links, with the elbow pole kept outside the armour.
        const double upper=16,lower=15;
        double a=(reach*reach+upper*upper-lower*lower)/(2*reach);
        var pole=r*(-1)*(.49+.71*Coil)-f*.82-z*(.35+.19*Extend);
        var normal=(pole-axis*pole.Dot(axis)).Unit;
        elbow=shoulder+axis*a+normal*Math.Sqrt(Math.Max(0,upper*upper-a*a));
    }
}
internal static partial class WorldArt
{
    private static void LiveKnuckles(Mesh m,V wrist,V top,V x,V up,double charge)
    {
        if(charge<.06)return;
        V P(double i,double j,double k)=>wrist+x*i+top*j+up*k;
        int color=charge>.75?0xE2FCFF:0x66D5FF;
        for(int i=0;i<4;i++)
        {
            double a=2.84*(i-1.5);
            V pad=P(a,8.47,-3.52+Math.Abs(a)*.12);
            m.Part(pad-up*.69,pad+up*.59,x,.77,.24,color);
            if(i==3||charge<.4)continue;
            var arc=pad+x*1.36+top*(1.2+Math.Cos(charge*18+i)*.76)-up*(i%2==0?.79:-.64);
            m.Part(pad,arc,up,.12,.12,0x68D8FF);
            m.Part(arc,pad+x*2.84,up,.14,.12,0xD5FAFF);
        }
    }

    internal static IEnumerable<Patch> Capacitor(Impact impact,double age,V eye)
    {
        double life=1-age/.19;
        if(life<=0||life>1)yield break;
        var origin=impact.Position+impact.Normal*.67;
        V normal=impact.Normal,across=normal.Cross(Math.Abs(normal.Z)<.92?Z:new V(1,0,0)).Unit;
        V vertical=normal.Cross(across);
        var m=new Mesh(eye,-6178,pivot:origin);
        for(int i=0;i<8;i++)
        {
            double a=i*2.399+.87;
            V outwards=across*Math.Cos(a)+vertical*Math.Sin(a),tangent=outwards.Cross(normal);
            V p=origin;
            for(int j=1;j<=4;j++)
            {
                double d=(j+.21)*(3.1+(i%3)*1.6)*(1.02-life*.39);
                V q=origin+outwards*d+normal*(d*(.22+.061*(i%4)))+
                    tangent*(Math.Sin(i*2.57+j*7.7+Math.Floor(age*40)*1.72)*2.71);
                double w=(.98-j*.181)*life;
                m.Part(p,q,normal,w,w,0x539BF8,.55);
                var edge=normal*w;
                m.Part(p+edge,q+edge,normal,w*.37,w*.45,0xEDFFFF,.53);
                p=q;
            }
        }
        foreach(var part in m.Sorted())yield return part;
    }
}
