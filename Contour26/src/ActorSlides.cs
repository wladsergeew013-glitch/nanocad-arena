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
        double swing = pose is >= 1 and <= 4 ? Math.Sin((pose - 1) * Math.PI / 2) * 7 : 0;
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

        Add(0, false, (-13 + swing, 0), (-3 + swing, 0), (-1, 34), (-14, 33));
        Add(0, false, (1 - swing, 0), (12 - swing, 0), (14, 33), (1, 34));
        Add(1, false, (-16, 29), (15, 29), (20, 54), (12, 60), (-12, 60), (-20, 54));
        Add(2, false, (-11, 59), (11, 59), (12, 68), (7, 74), (-7, 74), (-12, 67));
        Add(3, false, (-8 + twist * 2, 55), (6 + twist * 2, 55), (9 + twist * 2, 60), (9, 64), (-9, 64), (-9, 61));
        Add(0, false, (-19, 53), (-9, 53), (-5 + twist * 4, 42), (-16, 38), (-23, 45));
        Add(0, false, (7, 52), (19, 53), (21, 43), (12 + twist * 4, 38), (3, 43));
        Add(4, false, (-10 + twist * 11, 43), (16 + twist * 11, 43), (18 + twist * 11, 47), (-8 + twist * 11, 49));
        Add(4, true, (-10, 61.5), (9, 61.5), (10, 65), (-10, 65));
        Add(2, true, (-4, 32), (4, 32), (8, 41), (-8, 41));
        Add(5, false, (-17, 51), (-9, 49), (-11, 46), (-19, 48));
        Add(5, true, (9, 51), (16, 53), (18, 50), (11, 48));
        Add(3, true, (9 + twist * 4, 41), (14 + twist * 4, 40), (15 + twist * 4, 44), (10 + twist * 4, 45));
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
                0 => 0x243541,
                1 => actor.Hit ? 0xF9D7AF : actor.IsCt ? 0x467483 : 0x936F55,
                2 => actor.IsCt ? 0x5C7B85 : 0x967B60,
                3 => 0xC6A68D,
                4 => 0x16252C,
                _ => outlineColor ?? (actor.IsCt ? 0xA4E8EC : 0xFBC78D)
            };
            var points = scratch?.Vertices(facet.Points.Length) ?? new V[facet.Points.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = feet + right * facet.Points[i].X + new V(0, 0, facet.Points[i].Y);
            yield return new Patch(points, color, FaceId: -2000 - actor.Id);
        }
    }
}
