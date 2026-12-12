namespace CadDustLab;
public sealed partial class Scene
{
    // Geometry is immutable in azimuth, including the snow line, lighting and
    // the facets on the night side. Translate with the eye, never with the mouse.
    private readonly record struct Distant(V[] Vertices,int Color,V Axis);
    private static readonly Distant[] Coastal=Skyline(false),Alpine=Skyline(true);
    private static Distant[] Skyline(bool winter)
    {
        const int steps=160;
        var list=new List<Distant>();
        V Direction(double a)=>new(Math.Sin(a),Math.Cos(a),0);
        V z=new(0,0,1);
        var sun=Direction(.84)+z*.274;
        var edge=Direction(.84+Math.PI/2);
        var disc=Enumerable.Range(0,32).Select(i=>(sun+(edge*Math.Cos(i*Math.Tau/32)+z*Math.Sin(i*Math.Tau/32))*.065)*880).ToArray();
        list.Add(new(disc,0xFFF0BC,sun));
        for(int layer=0;layer<2;layer++)
        {
            (V Top,V Snow,V Valley) Vertex(int i)
            {
                double azimuth=(i%steps)*Math.Tau/steps;
                double a=azimuth+layer*2.7;
                double height=(winter?.225:.115)-.09*layer+.043*Math.Sin(8*a)+.027*Math.Cos(17*a)+.021*Math.Sin(31*a);
                double cap=(layer==0?.075:.043)*(1+.29*Math.Sin(23*a)+.21*Math.Cos(52*a));
                var axis=Direction(azimuth);
                return ((axis+z*height)*880,(axis+z*(height-cap))*880,(axis-z*5)*880);
            }
            var p=Vertex(0);
            for(int i=1;i<=steps;i++)
            {
                var q=Vertex(i);
                bool lit=q.Top.Z>p.Top.Z;
                var axis=Direction((i-.5)*Math.Tau/steps);
                int rock=layer==0?(lit?0x9BB0C3:0x849BB0):(lit?0x607E91:0x526F85);
                list.Add(new(new[]{p.Valley,q.Valley,q.Top,p.Top},rock,axis));
                if(winter)
                {
                    list.Add(new(new[]{p.Top,q.Top,q.Snow,p.Snow},lit?0xD4E8FA:0xF5FAFF,axis));
                    list.Add(new(new[]{p.Snow,q.Snow,(lit?p.Top:q.Top)},lit?0xBDD7EF:0xE2F0FD,axis));
                }
                p=q;
            }
        }
        return list.ToArray();
    }
}
