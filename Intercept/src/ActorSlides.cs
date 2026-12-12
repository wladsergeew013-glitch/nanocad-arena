namespace CadDustLab;

public static class ActorSlides
{
    private sealed record Facet(V[] Points, int Material, bool Detail);
    private const int PoseCount = 8;
    private const int Directions = 8;
    private static readonly Facet[][] Frames = Enumerable.Range(0, PoseCount * Directions)
        .Select(index => Build(index / Directions, index % Directions)).ToArray();

    public static (double Left, double Bottom, double Right, double Top) Bounds => (-56, -4, 56, 76);
    public static int FrameCount => Frames.Length;
    public static void WarmUp() => _ = Frames.Length;

    private static Facet[] Build(int pose, int direction)
    {
        double rotation = direction * Math.PI / 4;
        double twist = Math.Sin(rotation);
        double width = .77 + .23 * Math.Abs(Math.Cos(rotation));
        double swing = pose is >= 1 and <= 4 ? Math.Sin((pose - 1) * Math.PI / 2) * 3 : 0;
        double fall = pose >= 5 ? (pose - 4) * Math.PI / 6 : 0;
        double cos = Math.Cos(fall), sin = Math.Sin(fall);
        var facets = new List<Facet>(14);

        void Add(int material, bool detail, params (double X, double Y)[] coordinates)
        {
            V Transform((double X, double Y) point)
            {
                double x = point.X * width;
                double y = point.Y - 35;
                return new V(x * cos + y * sin, -x * sin + y * cos + 35 * cos + 18 * sin, 0);
            }
            facets.Add(new Facet(coordinates.Select(Transform).ToArray(), material, detail));
        }

        for(int side=-1;side<=1;side+=2)
        {
            double foot=side*(10-swing);
            Add(0,false,(foot-5,1),(foot+5,1),(side*8+5,34),(side*8-5,34));
            Add(2,true,(foot-4,10),(foot+4,10),(side*8+4,21),(side*8-4,21));
            Add(4,true,(foot-6,0),(foot+6,0),(foot+4,5),(foot-4,6));
        }
        Add(0,false,(-12,26),(12,26),(18,50),(11,59),(-11,59),(-18,50));
        Add(1,false,(-11,33),(10,33),(15,53),(10,57),(-10,57),(-15,53));
        Add(2,true,(-10,50),(0,44),(11,50),(8,55),(-8,55));
        Add(4,true,(-12,29),(12,29),(12,34),(-12,34));
        Add(4,false,(-7,55),(7,55),(11,62),(9,70),(5,74),(-6,74),(-11,68),(-10,60));
        Add(2,false,(-11,64),(9,64),(9,70),(4,74),(-5,74),(-10,69));
        if(Math.Cos(rotation)>-.4)
        {
            double face=twist*4;
            Add(3,false,(face-8,64),(face-3,60),(face+5,60),(face+8,65),(face-8,66));
            Add(6,true,(face-7,65),(face+7,65),(face+6,64),(face-6,64));
        }
        for(int side=-1;side<=1;side+=2)
        {
            Add(0,false,(side*11,51),(side*18,54),(side*21,42),(side*12,38),(side*6,42));
            Add(1,false,(side*10,53),(side*14,57),(side*19,54),(side*20,48),(side*12,47));
            Add(5,false,(side*12,51),(side*19,52),(side*19,49),(side*12,48));
        }
        Add(4,false,(-13+twist*10,44),(13+twist*10,41),(17+twist*10,46),(-11+twist*10,50));
        Add(2,true,(-10+twist*10,48),(14+twist*10,45),(14+twist*10,47),(-10+twist*10,50));
        if (pose >= 5)
        {
            double floor = facets.SelectMany(f => f.Points).Min(p => p.Y);
            foreach (var facet in facets)
            for (int i = 0; i < facet.Points.Length; i++)
                facet.Points[i] = facet.Points[i] - new V(0, floor, 0);
        }
        return facets.ToArray();
    }

    public static IEnumerable<Patch> Draw(ActorView actor, V eye, V right, int? outlineColor = null, GeometryScratch? scratch = null)
    {
        var delta = eye - actor.Eye;
        double angle = Math.Atan2(delta.Y, delta.X) + actor.Heading - Math.PI / 2;
        int direction = ((int)Math.Round(angle * 4 / Math.PI) % Directions + Directions) % Directions;
        int pose = actor.Fall > 0 ? 5 + Math.Min(2, (int)(actor.Fall * 3)) : actor.Speed > 8 ? 1 + (int)(actor.WalkPhase * 4) % 4 : 0;
        var feet = actor.Eye - new V(0, 0, 64);
        bool distant = delta.Dot(delta) > 1000000;
        foreach (var facet in Frames[pose * Directions + direction])
        {
            if (distant && facet.Detail)
                continue;
            int color = facet.Material switch
            {
                0 => 0x152536,
                1 => actor.Hit ? 0xFFF9BD : actor.IsCt ? 0x268B94 : 0xCF553C,
                2 => actor.IsCt ? 0x529DAF : 0xFB9260,
                3 => actor.IsCt ? 0x72FFE4 : 0xFFCE8A,
                4 => 0x0B1520,
                6 => 0xF0FEFF,
                _ => outlineColor ?? (actor.IsCt ? 0xA4E8EC : 0xFBC78D)
            };
            var points = scratch?.Vertices(facet.Points.Length) ?? new V[facet.Points.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = feet + right * facet.Points[i].X + new V(0, 0, facet.Points[i].Y);
            yield return new Patch(points, color, FaceId: -2000 - actor.Id);
        }
    }
}
