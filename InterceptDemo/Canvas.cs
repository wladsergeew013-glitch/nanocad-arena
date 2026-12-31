using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace CadDustLab;

// Project a CAD frame onto a letterboxed 1600 x 900 canvas. Reuse GDI objects,
// including the point buffers for the many short polygons in each frame.
internal sealed partial class Canvas : IDisposable
{
    private readonly Dictionary<int, PointF[]> buffers = new();
    private readonly Dictionary<float, Font> fonts = new();
    private readonly SolidBrush brush = new(Color.White);
    private readonly Pen pen = new(Color.Black);
    private readonly StringFormat format = StringFormat.GenericTypographic;
    private float scale, left, top;
    private Size surface;
    private Bitmap? layer;
    private Graphics? inkSurface;
    internal ReadOnlySpan<int> ComposedPixels=>pixels;
    // The test surface always draws scanlines and fresh text for comparison.
    internal bool SerialReference {get;init;}
    public bool CanCompose=>surface.Width>0&&surface.Height>0&&(long)surface.Width*surface.Height<=9000000;
    private int[] pixels=Array.Empty<int>();

    public void Resize(Size size)
    {
        if(surface!=size)
        {
            inkSurface?.Dispose();inkSurface=null;
            layer?.Dispose();layer=null;
            surface=size;pixels=Array.Empty<int>();captions?.Clear();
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

    private void Text(Graphics g, string text, PointF p, double height, int color, Captions? cache=null)
    {
        float pixels = Math.Max(1f, MathF.Round((float)height * scale * 2) / 2);
        if (!fonts.TryGetValue(pixels, out var font))
            fonts[pixels] = font = new Font("Consolas", pixels, FontStyle.Regular, GraphicsUnit.Pixel);
        if(cache!=null&&Stamp(cache,g,text,p,font,pixels,color))return;
        brush.Color = Ink(color);
        g.DrawString(text, font, brush, p.X, p.Y - pixels, format);
    }

    private readonly BandRaster raster=new();
    internal long RasterEnd,CopyEnd;
    private void Rasterize(Frame frame,bool fine)
    {
        int width=surface.Width,height=surface.Height;
        if(layer==null)
        {
            // The pinned array owns the DIB for the lifetime of the bitmap.
            // No per-frame LockBits or second full-size upload to a staging buffer.
            pixels=GC.AllocateArray<int>(width*height,pinned:true);
            layer=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,
                Marshal.UnsafeAddrOfPinnedArrayElement(pixels,0));
        }
        raster.Draw(frame,pixels,width,height,left,top,scale,fine,SerialReference);
        RasterEnd=System.Diagnostics.Stopwatch.GetTimestamp();
    }

    private void CopyImage(Graphics g)
    {
        var saved=g.CompositingMode;
        g.CompositingMode=CompositingMode.SourceCopy;
        g.SmoothingMode=SmoothingMode.None;
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.DrawImageUnscaled(layer!,0,0);
        g.CompositingMode=saved;
        GC.KeepAlive(pixels);
        CopyEnd=System.Diagnostics.Stopwatch.GetTimestamp();
    }

    public void Paint(Graphics g, Frame frame, bool detail, string? fps)
    {
        bool fast=CanCompose;
        bool bars=left!=0||top!=0;
        if(!fast||bars)g.Clear(Ink(0x0C161D));
        if(bars)g.SetClip(new RectangleF(left, top, 1600 * scale, 900 * scale));
        if(fast)
        {
            Rasterize(frame,detail);
            CopyImage(g);
        }
        else
        {
            g.SmoothingMode = detail ? SmoothingMode.AntiAlias : SmoothingMode.None;
            foreach (var poly in frame.Polygons)
            {
                if (poly.Points.Length < 3) continue;
                brush.Color = Color.FromArgb(poly.Opacity,Ink(poly.Color));
                g.FillPolygon(brush, Project(poly.Points));
            }
        }
        InkFrame(g,frame,fps);
    }

    private void InkFrame(Graphics g, Frame frame, string? fps)
    {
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
        // Only the surrounding panels have stable labels. The moving map
        // itself, screenshots and unpinned graphics take the normal GDI path.
        var cache=!SerialReference&&frame.CaptionPage is {} page&&ReferenceEquals(g,inkSurface)
            ?(captions??=new()).For(page):null;
        foreach (var label in frame.Labels)
        {
            var a=label.Position;
            Text(g,label.Text,Project(a),label.Height,label.Color,a.X>=35||a.Y>210||a.Y< -248?cache:null);
        }
        if (fps != null)
        {
            brush.Color = Ink(0x101C2B);
            g.FillRectangle(brush, left + 1440 * scale, top + 4 * scale, 152 * scale, 30 * scale);
            Text(g, fps, Project(new V(650, 422, 0)), 20, 0x64EACD);
        }
        g.ResetClip();
    }

    // The rasterizer and GDI+ own the same pinned DIB in succession. Keep the
    // normal window clip on the destination. Letterbox edges belong to the DIB.
    internal void Compose(Frame frame,bool detail,string? fps,Action<Graphics>? extras)
    {
        Rasterize(frame,detail);
        var ink=inkSurface??=Graphics.FromImage(layer!);
        var state=ink.Save();
        try
        {
            if(left!=0||top!=0)
            {
                int w=surface.Width,h=surface.Height;
                // The old unscaled GDI+ copy clips at integer coordinates
                // inside [left,right) and [top,bottom), not at pixel centres.
                int x0=Math.Clamp((int)MathF.Ceiling(left),0,w);
                int y0=Math.Clamp((int)MathF.Ceiling(top),0,h);
                int x1=Math.Clamp((int)MathF.Ceiling(left+1600*scale),x0,w);
                int y1=Math.Clamp((int)MathF.Ceiling(top+900*scale),y0,h);
                const int bar=unchecked((int)0xFF0C161D);
                pixels.AsSpan(0,y0*w).Fill(bar);pixels.AsSpan(y1*w).Fill(bar);
                if(x0>0||x1<w)for(int y=y0;y<y1;y++)
                {
                    pixels.AsSpan(y*w,x0).Fill(bar);
                    pixels.AsSpan(y*w+x1,w-x1).Fill(bar);
                }
                ink.SetClip(new RectangleF(left,top,1600*scale,900*scale));
            }
            InkFrame(ink,frame,fps);
            extras?.Invoke(ink);
        }
        finally
        {
            ink.Restore(state);
            ink.Flush(FlushIntention.Sync);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Header
    {
        internal uint Size;
        internal int Width,Height;
        internal ushort Planes,Bits;
        internal uint Compression,ImageSize;
        internal int Xppm,Yppm;
        internal uint Colors,Important;
    }

    [DllImport("gdi32.dll",ExactSpelling=true)]
    private static extern int StretchDIBits(nint dc,int x,int y,int width,int height,
        int sx,int sy,int sw,int sh,nint bits,in Header info,uint usage,uint op);

    internal bool Present(Graphics g,bool dib=true)
    {
        int w=surface.Width,h=surface.Height;
        if(dib)
        {
            var info=new Header{Size=40,Width=w,Height=-h,Planes=1,Bits=32};
            nint dc=g.GetHdc();
            int rows;
            try
            {
                rows=StretchDIBits(dc,0,0,w,h,0,0,w,h,
                    Marshal.UnsafeAddrOfPinnedArrayElement(pixels,0),in info,0,0x00CC0020);
            }
            finally{g.ReleaseHdc(dc);GC.KeepAlive(pixels);}
            if(rows>0){CopyEnd=System.Diagnostics.Stopwatch.GetTimestamp();return true;}
        }
        CopyImage(g);
        return false;
    }

    private void ClearFonts()
    {
        foreach (var font in fonts.Values) font.Dispose();
        fonts.Clear();
    }

    public void Dispose()
    {
        ClearFonts();
        inkSurface?.Dispose();
        layer?.Dispose();
        pen.Dispose();
        brush.Dispose();
        format.Dispose();
    }
}
