using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CadDustLab;

// Project a CAD frame onto a letterboxed 1600 x 900 canvas. Reuse GDI objects,
// including the point buffers for the many short polygons in each frame.
internal sealed class Canvas : IDisposable
{
    private readonly Dictionary<int, PointF[]> buffers = new();
    private readonly Dictionary<float, Font> fonts = new();
    private readonly SolidBrush brush = new(Color.White);
    private readonly Pen pen = new(Color.Black);
    private readonly StringFormat format = StringFormat.GenericTypographic;
    private float scale, left, top;

    public void Resize(Size size)
    {
        float next = Math.Max(.01f, Math.Min(size.Width / 1600f, size.Height / 900f));
        left = (size.Width - 1600 * next) / 2;
        top = (size.Height - 900 * next) / 2;
        if (next == scale) return;
        scale = next;
        ClearFonts();
    }

    public bool OverStart(Point p) =>
        (p.X - left) / scale is >= 99 and <= 678 && (p.Y - top) / scale is >= 521 and <= 596;

    private PointF Project(V p) => new(left + (float)(800 + p.X) * scale, top + (float)(450 - p.Y) * scale);

    private PointF[] Project(V[] points)
    {
        if (!buffers.TryGetValue(points.Length, out var output))
            buffers[points.Length] = output = new PointF[points.Length];
        for (int i = 0; i < points.Length; i++) output[i] = Project(points[i]);
        return output;
    }

    private static Color Ink(int rgb) => Color.FromArgb(unchecked((int)0xff000000) | rgb);

    private void Text(Graphics g, string text, PointF p, double height, int color)
    {
        float pixels = Math.Max(1f, MathF.Round((float)height * scale * 2) / 2);
        if (!fonts.TryGetValue(pixels, out var font))
            fonts[pixels] = font = new Font("Consolas", pixels, FontStyle.Regular, GraphicsUnit.Pixel);
        brush.Color = Ink(color);
        g.DrawString(text, font, brush, p.X, p.Y - pixels, format);
    }

    public void Paint(Graphics g, Frame frame, bool detail, string? fps)
    {
        g.Clear(Ink(0x0C161D));
        g.SetClip(new RectangleF(left, top, 1600 * scale, 900 * scale));
        g.SmoothingMode = detail ? SmoothingMode.AntiAlias : SmoothingMode.None;
        foreach (var poly in frame.Polygons)
        {
            if (poly.Points.Length < 3) continue;
            brush.Color = Ink(poly.Color);
            g.FillPolygon(brush, Project(poly.Points));
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (var stroke in frame.Strokes)
        {
            if (stroke.Points.Length < 2) continue;
            pen.Color = Ink(stroke.Color);
            pen.Width = Math.Max(.75f, scale * stroke.Weight / 22f);
            var points = Project(stroke.Points);
            if (stroke.Closed && points.Length > 2) g.DrawPolygon(pen, points);
            else g.DrawLines(pen, points);
        }
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        foreach (var label in frame.Labels)
            Text(g, label.Text, Project(label.Position), label.Height, label.Color);
        if (fps != null)
        {
            brush.Color = Ink(0x101C2B);
            g.FillRectangle(brush, left + 1440 * scale, top + 4 * scale, 152 * scale, 30 * scale);
            Text(g, fps, Project(new V(650, 422, 0)), 20, 0x64EACD);
        }
        g.ResetClip();
    }

    private void ClearFonts()
    {
        foreach (var font in fonts.Values) font.Dispose();
        fonts.Clear();
    }

    public void Dispose()
    {
        ClearFonts();
        pen.Dispose();
        brush.Dispose();
        format.Dispose();
    }
}
