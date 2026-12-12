using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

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
    private Size surface;
    private Bitmap? layer;
    private int[] pixels=Array.Empty<int>();
    private float[] intersections=new float[32];

    public void Resize(Size size)
    {
        if(surface!=size)
        {
            layer?.Dispose();layer=null;
            surface=size;pixels=Array.Empty<int>();
        }
        float next = Math.Max(.01f, Math.Min(size.Width / 1600f, size.Height / 900f));
        left = (size.Width - 1600 * next) / 2;
        top = (size.Height - 900 * next) / 2;
        if (next == scale) return;
        scale = next;
        ClearFonts();
    }

    public PointF Local(Point p)=>new((p.X-left)/scale,(p.Y-top)/scale);
    public void Logical(Graphics g)
    {
        g.TranslateTransform(left,top);g.ScaleTransform(scale,scale);
        g.SetClip(new RectangleF(0,0,1600,900));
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

    // A single upload replaces thousands of GDI+ calls in the non-antialiased
    // path. Work on pixel centres with half-open edges so shared boundaries
    // neither leak the sky nor erase one-pixel seams. Preserve painter order.
    private void PaintSolid(Graphics g,Frame frame)
    {
        int width=surface.Width,height=surface.Height;
        if(layer==null)
        {
            layer=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
            pixels=new int[width*height];
        }
        Array.Fill(pixels,unchecked((int)0xFF0C161D));
        foreach(var poly in frame.Polygons)
        {
            int n=poly.Points.Length;
            if(n<3)continue;
            var pts=Project(poly.Points);
            if(intersections.Length<n)Array.Resize(ref intersections,n);
            float min=pts[0].Y,max=min;
            for(int i=1;i<n;i++){min=Math.Min(min,pts[i].Y);max=Math.Max(max,pts[i].Y);}
            int first=Math.Max(0,(int)MathF.Ceiling(min-.5f));
            int end=Math.Min(height,(int)MathF.Ceiling(max-.5f));
            int rgb=unchecked((int)0xFF000000)|poly.Color;
            for(int y=first;y<end;y++)
            {
                float sy=y+.5f;
                int count=0;
                var a=pts[n-1];
                for(int i=0;i<n;i++)
                {
                    var b=pts[i];
                    if((a.Y>sy)!=(b.Y>sy))
                    {
                        // Sort by insertion. Most spans have just two crossings.
                        var u=a.Y<b.Y?a:b;var v=a.Y<b.Y?b:a;
                        float x=u.X+(sy-u.Y)*(v.X-u.X)/(v.Y-u.Y);
                        int k=count++;
                        while(k>0&&intersections[k-1]>x){intersections[k]=intersections[k-1];k--;}
                        intersections[k]=x;
                    }
                    a=b;
                }
                for(int i=1;i<count;i+=2)
                {
                    int x0=Math.Max(0,(int)MathF.Ceiling(intersections[i-1]-.5f));
                    int x1=Math.Min(width,(int)MathF.Ceiling(intersections[i]-.5f));
                    if(x1>x0)pixels.AsSpan(y*width+x0,x1-x0).Fill(rgb);
                }
            }
        }
        var rect=new Rectangle(0,0,width,height);
        var data=layer.LockBits(rect,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try{Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}
        finally{layer.UnlockBits(data);}
        g.DrawImageUnscaled(layer,0,0);
    }

    public void Paint(Graphics g, Frame frame, bool detail, string? fps)
    {
        g.Clear(Ink(0x0C161D));
        g.SetClip(new RectangleF(left, top, 1600 * scale, 900 * scale));
        if(!detail&&surface.Width>0&&surface.Height>0&&(long)surface.Width*surface.Height<=9000000)
            PaintSolid(g,frame);
        else
        {
            g.SmoothingMode = detail ? SmoothingMode.AntiAlias : SmoothingMode.None;
            foreach (var poly in frame.Polygons)
            {
                if (poly.Points.Length < 3) continue;
                brush.Color = Ink(poly.Color);
                g.FillPolygon(brush, Project(poly.Points));
            }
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
        layer?.Dispose();
        pen.Dispose();
        brush.Dispose();
        format.Dispose();
    }
}
