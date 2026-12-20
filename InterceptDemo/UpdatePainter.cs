using System.Drawing.Drawing2D;
using System.Drawing.Text;
namespace CadDustLab;

internal sealed partial class GameWindow
{
    private sealed class Painter(Graphics g):UpdatePanel.Surface
    {
        private static Color Ink(int rgb,double a=1)=>Color.FromArgb((int)(255*a),Color.FromArgb(rgb));
        internal override void Rect(double x,double y,double w,double h,int c,double alpha=1)
        {
            using var brush=new SolidBrush(Ink(c,alpha));
            g.FillRectangle(brush,(float)x,(float)y,(float)w,(float)h);
        }
        internal override void Poly(int c,params double[] coords)
        {
            using var brush=new SolidBrush(Ink(c));
            var points=new PointF[coords.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new((float)coords[i*2],(float)coords[2*i+1]);
            g.FillPolygon(brush,points);
        }
        internal override void Line(double x,double y,double u,double v,double width,int c)
        {
            using var pen=new Pen(Ink(c),(float)width);
            g.DrawLine(pen,(float)x,(float)y,(float)u,(float)v);
        }
        internal override void Circle(double x,double y,double radius,int c,double stroke=0)
        {
            var r=new RectangleF((float)(x-radius),(float)(y-radius),(float)(2*radius),(float)(2*radius));
            if(stroke==0){using var brush=new SolidBrush(Ink(c));g.FillEllipse(brush,r);}
            else {using var pen=new Pen(Ink(c),(float)stroke);g.DrawEllipse(pen,r);}
        }
        internal override void Text(double x,double y,string text,int size,int c,bool bold=false,bool mono=false,bool center=false)
        {
            using var font=new Font(mono?"Consolas":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(Ink(c));
            using var format=new StringFormat(StringFormat.GenericTypographic){
                Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center};
            g.DrawString(text,font,brush,(float)x,(float)y,format);
        }
    }

    private readonly UpdatePanel updates=new(Updates.Feed);
    private readonly System.Windows.Forms.Timer updateTimer=new(){Interval=66};
    private UpdateState? previousUpdate;
    private void RefreshUpdates()
    {
        var state=updates.State;
        if(!playing&&(state!=previousUpdate||updates.Open&&state.Busy))Invalidate();
        previousUpdate=state;
    }
    private void PaintUpdate(Graphics g)
    {
        if(gallery!=null)return;
        if(!updates.Open&&(volumeEdit!=null||playing&&!updates.Ended))return;
        var saved=g.Save();
        canvas.Logical(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        updates.Draw(new Painter(g),briefing,true);
        g.Restore(saved);
    }
}
