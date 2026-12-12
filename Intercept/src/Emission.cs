namespace CadDustLab;
internal static partial class WorldArt
{
    private static IEnumerable<Patch> Emission(Trail shot,double t,V side,V right,V up)
    {
        V a=shot.Start,b=shot.End,d=b-a;
        Patch Star(V p,double size,int color)
        {
            V Ray(double angle)=>right*Math.Sin(angle)*size+up*Math.Cos(angle)*size;
            return new(new[]{p+Ray(0),p+Ray(1.05),p+Ray(2.1),p+Ray(3.14),p+Ray(4.19),p+Ray(5.24)},color,FaceId:-5013);
        }
        Patch Beam(V l,V r,double half,int c)=>new(new[]{l-side*half,r-side*half,r+side*half,l+side*half},c,FaceId:-5013);
        if(shot.Kind==TrailKind.Laser)
        {
            yield return Beam(a,b,1.92*(1-t),0x1986EF);
            yield return Beam(a,b,.99*(1-t),0x74EFFF);
            yield return Beam(a,b,.42*(1-t),0xFFFFFF);
            yield return Star(b,12*(1-t),0x86F8FF);yield break;
        }
        if(shot.Kind==TrailKind.Fire)
        {
            for(int j=0;j<7;j++)
            {
                double k=(t+j*.14)%1;
                V q=a+d*(.06+.9*k)+side*(Math.Sin(j*13+shot.Time*39+k*5)*k*18)+Z*(k*k*21);
                double r=(2.6+Math.Min(26,d.Length*.117)*k)*(1-t*.58);
                yield return Star(q,r,j%2==0?0xF84B16:0xFF7428);
                yield return Star(q-d.Unit*(r*.54),r*.6,j%2==0?0xFFAD39:0xFFDF76);
            }
            yield break;
        }
        if(shot.Kind==TrailKind.Shell&&t<.29)
        {
            yield return Star(a,shot.Size*2.7*(1-t*3),0xFF8A28);
            yield return Star(a,shot.Size*1.6*(1-t*3),0xFFF9AE);
        }
        if(shot.Kind==TrailKind.Acid||shot.Kind==TrailKind.Plasma)
        {
            V q=a+d*Math.Min(1,1.18*t);
            yield return Star(q,6,shot.Color);
            for(int j=1;j<=4;j++)
                yield return Star(q-d.Unit*j*4+side*(Math.Sin(j*4+16*t)*4),1.9,shot.Color);
        }
        if(t<.68||shot.Kind==TrailKind.Scatter)yield break;
        double phase=(t-.68)/.32;
        var radius=shot.Size*(1+4*phase);
        int color=shot.Kind switch{TrailKind.Acid=>0x7CE631,TrailKind.Plasma=>0xB49AFF,_=>0xFF893D};
        for(int i=0;i<7;i++)
        {
            V outward=right*Math.Cos(i*2.39)+up*Math.Sin(i*2.39);
            yield return Star(b+outward*radius,shot.Size*(1.3-phase),color);
        }
    }
}
