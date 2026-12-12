namespace CadDustLab;

public static class WallLettering
{
    private static readonly ((int X, int Y) From, (int X, int Y) To)[] Segments =
    {
        ((0, 42), (22, 42)), ((22, 42), (22, 21)), ((22, 21), (22, 0)), ((22, 0), (0, 0)),
        ((0, 0), (0, 21)), ((0, 21), (0, 42)), ((0, 21), (22, 21))
    };
    private static readonly int[] DigitMasks = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };

    internal static int Apply(Dictionary<int, DraftMark[]> drawing, DraftFace[] faces, WallSign[] signs)
    {
        int marked = 0;
        foreach (var sign in signs)
        {
            var lines = new List<DraftMark>();
            for (int digit = 0; digit < sign.Text.Length; digit++)
            for (int segment = 0; segment < Segments.Length; segment++)
            {
                if ((DigitMasks[sign.Text[digit] - '0'] & (1 << segment)) == 0)
                    continue;
                var (from, to) = Segments[segment];
                V Place((int X, int Y) p) => sign.Origin + sign.Right * (p.X + digit * 31) + new V(0, 0, p.Y);
                lines.Add(new DraftMark(Place(from), Place(to), sign.Color, 3.2));
            }
            foreach (var face in faces)
            {
                if (face.Normal.Dot(sign.Normal) < .99 || Math.Abs((face.Points[0] - sign.Origin).Dot(sign.Normal)) > .01)
                    continue;
                var clipped = DraftGeometry.ClipMarks(lines.ToArray(), face.Points, face.Normal);
                if (clipped.Length == 0)
                    continue;
                drawing[face.Id] = drawing[face.Id].Concat(clipped).ToArray();
                marked += clipped.Length;
            }
        }
        return marked;
    }
}
