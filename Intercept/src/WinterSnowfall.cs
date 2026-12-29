namespace CadDustLab;

public sealed partial class Scene
{
    private bool OpenToSnow(V eye,ShelterWall[] walls)
    {
        if(TraceTerrain(eye,eye with{Z=maximum.Z-1},out _)<.999)return false;
        // The render worker uses only this frame's movable roofs.
        foreach(ref readonly var wall in walls.AsSpan())
            if(eye.Z<wall.High.Z&&eye.X>=wall.Low.X&&eye.X<=wall.High.X&&
                eye.Y>=wall.Low.Y&&eye.Y<=wall.High.Y)return false;
        return true;
    }
}

internal static partial class Winter
{
    private readonly record struct Flake(V Start,double Fall,double Size);
    private static readonly Flake[] Flakes=ScatterSnow();
    private const double Period=840;
    private static Flake[] ScatterSnow()
    {
        var random=new Random(5856);
        double Pick()=>random.NextDouble()*Period;
        return Enumerable.Range(0,843).Select(_=>
            new Flake(new(Pick(),Pick(),Pick()),42+57*random.NextDouble(),.17+.59*random.NextDouble())).ToArray();
    }

    // Repeat a volume of falling snow around the camera. Rotating or zooming
    // now reveals the same storm as moving through it, including wind drift.
    internal static void Snowfall(List<ScreenPolygon> output,double time,V eye,V right,V up,V forward,
        double focal,DisplayProjection? display)
    {
        static double Wrap(double x)=>x-Period*Math.Floor(x/Period+.5);
        var wind=new V(37,13,0);
        var offset=wind*time-eye;
        var axis=wind-new V(0,0,86);
        double dx=axis.Dot(right)/81,dy=axis.Dot(up)/81;
        for(int i=0;i<Flakes.Length;i++)
        {
            ref readonly var flake=ref Flakes[i];
            var p=flake.Start+offset;
            V d=new(Wrap(p.X),Wrap(p.Y),Wrap(p.Z-time*flake.Fall));
            double depth=d.Dot(forward);
            if(depth<=42||depth>420)continue;
            double s=focal/depth;
            double x=d.Dot(right)*s,y=d.Dot(up)*s;
            if(Math.Abs(x)>=793||Math.Abs(y)>=443)continue;
            double r=Math.Clamp(flake.Size*s*.56,.53,1.89);
            double a=dx*r,b=Math.Min(-.23,dy)*r;
            var poly=display?.Rent(4)??new V[4];
            poly[0]=new(x-r-a,y-b,0);poly[1]=new(x+r-a,y-b+.22*r,0);
            poly[2]=new(x+r+a,y+b-r,0);poly[3]=new(x-r+a,y+b-r,0);
            output.Add(new(poly,depth>317?0xC8D6E4:i%3==1?0xDCE8F2:0xF5FAFD));
        }
    }
}
