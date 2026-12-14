using System.Runtime.InteropServices;
namespace CadDustLab;

internal sealed partial class Display
{
    [DllImport(Cairo)] static extern void cairo_set_source_rgba(nint g,double r,double green,double b,double a);
    [DllImport(Cairo)] static extern void cairo_save(nint g);
    [DllImport(Cairo)] static extern void cairo_restore(nint g);
    [DllImport(Cairo)] static extern void cairo_scale(nint g,double x,double y);
    [DllImport(Cairo)] static extern void cairo_rectangle(nint g,double x,double y,double w,double h);
    [DllImport(Cairo)] static extern void cairo_fill(nint g);
    [DllImport(Cairo)] static extern void cairo_arc(nint g,double x,double y,double r,double a,double b);
    [DllImport(Cairo)] static extern void cairo_text_extents(nint g,string text,out Extents extents);
    [StructLayout(LayoutKind.Sequential)] struct Extents { public double X,Y,Width,Height,Advance,Vertical; }

    private sealed class Painter(nint ctx):UpdatePanel.Surface
    {
        private void Color(int c,double a=1)=>cairo_set_source_rgba(ctx,(c>>16)/255d,(c>>8&255)/255d,(c&255)/255d,a);
        internal override void Rect(double x,double y,double w,double h,int c,double alpha=1)
        {
            Color(c,alpha);
            cairo_rectangle(ctx,x,y,w,h);
            cairo_fill(ctx);
        }
        internal override void Poly(int c,params double[] coords)
        {
            Color(c);
            cairo_move_to(ctx,coords[0],coords[1]);
            for(int i=2;i<coords.Length;i+=2)cairo_line_to(ctx,coords[i],coords[i+1]);
            cairo_close_path(ctx);
            cairo_fill(ctx);
        }
        internal override void Line(double x,double y,double u,double v,double width,int c)
        {
            Color(c);cairo_set_line_width(ctx,width);cairo_move_to(ctx,x,y);cairo_line_to(ctx,u,v);cairo_stroke(ctx);
        }
        internal override void Circle(double x,double y,double radius,int c,double stroke=0)
        {
            Color(c);
            cairo_arc(ctx,x,y,radius,0,Math.Tau);
            if(stroke>0){cairo_set_line_width(ctx,stroke);cairo_stroke(ctx);}
            else cairo_fill(ctx);
        }
        internal override void Text(double x,double y,string value,int size,int c,bool bold=false,bool mono=false,bool center=false)
        {
            Color(c);
            cairo_select_font_face(ctx,mono?"DejaVu Sans Mono":"DejaVu Sans",0,bold?1:0);
            cairo_set_font_size(ctx,size*.94);
            if(center){cairo_text_extents(ctx,value,out var ext);x-=ext.Advance/2;}
            cairo_move_to(ctx,x,y+size*.33);
            cairo_show_text(ctx,value);
        }
    }

    private void PaintUpdate(UpdatePanel panel,bool lobby,bool badge)
    {
        cairo_save(g);
        cairo_scale(g,Scale,Scale);
        panel.Draw(new Painter(g),lobby,badge);
        cairo_restore(g);
    }
}
