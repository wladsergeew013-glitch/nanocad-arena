namespace CadDustLab;
public enum EndEffect { None, Helmet, Burst, Heat, Acid, Mist, Crushed }
internal static partial class WorldArt
{
    private static void Emit(Mesh mesh,V p,double t,int tint,int count)
    {
        for(int i=0;i<count;i++)
        {
            double a=2.4*i;
            V d=new(Math.Cos(a),Math.Sin(a),0);
            double distance=(i%3+1)*t*12;
            V q=p+d*distance+Z*(Math.Sin(t*Math.PI)*32+i*2+t*10);
            mesh.Part(q,q+d*(6-4*t)+Z*5,Z.Cross(d),2.6,2.4,tint,.24);
        }
    }
}
