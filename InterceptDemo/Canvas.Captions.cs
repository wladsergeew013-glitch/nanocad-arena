using System.Drawing.Drawing2D;

namespace CadDustLab;

internal sealed partial class Canvas
{
    // Memorize exact pixels of stable one-line labels in the command panels.
    // These are GDI+ antialiasing results over a particular background. Reuse
    // them only if every pixel underneath (including the cursor) still agrees.
    private sealed class Captions
    {
        internal readonly record struct Run(string Text,float Size,int Tint,Rectangle Bounds=default,int Offset=0);
        internal readonly Dictionary<PointF,Run> Anchors=new(224);
        internal readonly int[] Image=new int[768*1024];
        internal int Used;
        private (Desk,UiLanguage) page;
        internal void Clear(){Anchors.Clear();Used=0;}
        internal Captions For((Desk,UiLanguage) next)
        {
            if(page!=next){page=next;Clear();}
            return this;
        }
    }
    private Captions? captions;

    private bool Stamp(Captions cache,Graphics g,string value,PointF p,Font font,float size,int tint)
    {
        if(size<8||size>38||value.Length is <1 or >48)return false;
        if(!cache.Anchors.TryGetValue(p,out var run)||run.Size!=size||run.Text!=value||run.Tint!=tint)
        {
            if(run.Bounds.IsEmpty&&run.Offset>=0&&cache.Anchors.Count<256)
                cache.Anchors[p]=new(value,size,tint);
            return false;
        }
        var image=cache.Image;
        int pitch=surface.Width;
        var box=run.Bounds;
        if(!box.IsEmpty)
        {
            g.Flush(FlushIntention.Sync);
            int i=run.Offset;
            for(int y=box.Top;y<box.Bottom;y++,i+=box.Width)
                if(!pixels.AsSpan(y*pitch+box.Left,box.Width).SequenceEqual(image.AsSpan(i,box.Width)))return false;
            for(int y=box.Top;y<box.Bottom;y++,i+=box.Width)
                image.AsSpan(i,box.Width).CopyTo(pixels.AsSpan(y*pitch+box.Left,box.Width));
            return true;
        }

        if(run.Offset<0||cache.Used>=image.Length||value.Contains('\n')||value.Contains('\r'))return false;
        var extent=g.MeasureString(value,font,PointF.Empty,format);
        int pad=(int)MathF.Ceiling(size*.5f)+2;
        box=Rectangle.FromLTRB((int)MathF.Floor(p.X)-pad,(int)MathF.Floor(p.Y-size)-pad,
            (int)MathF.Ceiling(p.X+extent.Width)+pad,(int)MathF.Ceiling(p.Y-size+extent.Height)+pad);
        box.Intersect(new Rectangle(Point.Empty,surface));
        int count=box.Width*box.Height;
        if(count<=0||count>12288||cache.Used+2*count>image.Length)
        {
            // Do not pay for measuring oversized captions on each frame.
            cache.Anchors[p]=run with{Offset=-1};
            return false;
        }
        g.Flush(FlushIntention.Sync);
        int offset=cache.Used;
        for(int y=box.Top;y<box.Bottom;y++)
            pixels.AsSpan(y*pitch+box.Left,box.Width).CopyTo(image.AsSpan(offset+(y-box.Top)*box.Width));
        brush.Color=Ink(tint);
        g.DrawString(value,font,brush,p.X,p.Y-size,format);
        g.Flush(FlushIntention.Sync);
        for(int y=box.Top;y<box.Bottom;y++)
            pixels.AsSpan(y*pitch+box.Left,box.Width).CopyTo(image.AsSpan(offset+count+(y-box.Top)*box.Width));
        cache.Anchors[p]=run with{Bounds=box,Offset=offset};
        cache.Used+=2*count;
        return true;
    }
}
