using System.Runtime.InteropServices;
using static CadDustLab.Sdl;

namespace CadDustLab;

// BandRaster fills the pinned ARGB buffer. Cairo draws outlines and UTF-8 labels
// directly into the same surface before the single upload to SDL.
internal sealed partial class Display : IDisposable
{
    const string Cairo = "libcairo.so.2";
    [DllImport(Cairo)] static extern nint cairo_image_surface_create_for_data(nint data,int format,int w,int h,int pitch);
    [DllImport(Cairo)] static extern void cairo_surface_destroy(nint surface);
    [DllImport(Cairo)] static extern void cairo_surface_flush(nint surface);
    [DllImport(Cairo)] static extern void cairo_surface_mark_dirty(nint surface);
    [DllImport(Cairo)] static extern int cairo_surface_write_to_png(nint surface,string path);
    [DllImport(Cairo)] static extern nint cairo_create(nint surface);
    [DllImport(Cairo)] static extern void cairo_destroy(nint context);
    [DllImport(Cairo)] static extern int cairo_status(nint context);
    [DllImport(Cairo)] static extern void cairo_set_source_rgb(nint context,double r,double g,double b);
    [DllImport(Cairo)] static extern void cairo_set_line_width(nint context,double width);
    [DllImport(Cairo)] static extern void cairo_move_to(nint context,double x,double y);
    [DllImport(Cairo)] static extern void cairo_line_to(nint context,double x,double y);
    [DllImport(Cairo)] static extern void cairo_close_path(nint context);
    [DllImport(Cairo)] static extern void cairo_stroke(nint context);
    [DllImport(Cairo)] static extern void cairo_select_font_face(nint context,string name,int slant,int weight);
    [DllImport(Cairo)] static extern void cairo_set_font_size(nint context,double size);
    [DllImport(Cairo)] static extern void cairo_show_text(nint context,string text);

    internal const int Width=1280, Height=720;
    internal const float Scale=Width/1600f;
    private readonly BandRaster raster=new();
    private readonly int[] pixels=GC.AllocateArray<int>(Width*Height,pinned:true);
    private readonly nint data, surface, g, window, renderer, texture;
    private bool fullscreen;

    internal Display(bool hidden)
    {
        Check(SDL_Init(Video));
        try
        {
            window=Require(SDL_CreateWindow("Перехват",Center,Center,Width,Height,hidden?8u:0x24u));
            renderer=SDL_CreateRenderer(window,-1,6); // accelerated + vsync
            if(renderer==0)renderer=Require(SDL_CreateRenderer(window,-1,1));
            Check(SDL_RenderSetLogicalSize(renderer,Width,Height));
            texture=Require(SDL_CreateTexture(renderer,Argb8888,1,Width,Height));
            data=Marshal.UnsafeAddrOfPinnedArrayElement(pixels,0);
            surface=cairo_image_surface_create_for_data(data,0,Width,Height,Width*4);
            g=cairo_create(surface);
            cairo_select_font_face(g,"DejaVu Sans Mono",0,0);
            if(cairo_status(g)!=0)throw new InvalidOperationException("Cairo initialization failed");
        }
        catch { Dispose(); throw; }
    }

    internal void Fullscreen()
    {
        if(SDL_SetWindowFullscreen(window,fullscreen?0u:0x1001u)==0)fullscreen=!fullscreen;
    }
    internal void Message(string text)=>SDL_ShowSimpleMessageBox(0x40,"Перехват",text,window);
    private void Ink(int rgb)=>cairo_set_source_rgb(g,((rgb>>16)&255)/255d,((rgb>>8)&255)/255d,(rgb&255)/255d);

    internal void Draw(Frame frame,bool fine,UpdatePanel panel,bool lobby,bool badge)
    {
        cairo_surface_flush(surface);
        raster.Draw(frame,pixels,Width,Height,0,0,Scale,fine);
        cairo_surface_mark_dirty(surface);
        foreach(var s in frame.Strokes)
        {
            if(s.Points.Length<2)continue;
            Ink(s.Color);
            cairo_set_line_width(g,Math.Max(.75,Scale*s.Weight/22));
            var first=s.Points[0];
            cairo_move_to(g,(800+first.X)*Scale,(450-first.Y)*Scale);
            for(int i=1;i<s.Points.Length;i++)
                cairo_line_to(g,(800+s.Points[i].X)*Scale,(450-s.Points[i].Y)*Scale);
            if(s.Closed)cairo_close_path(g);
            cairo_stroke(g);
        }
        foreach(var label in frame.Labels)
        {
            Ink(label.Color);
            cairo_set_font_size(g,Math.Max(1,label.Height*Scale*.91));
            cairo_move_to(g,(800+label.Position.X)*Scale,(450-label.Position.Y)*Scale);
            cairo_show_text(g,label.Text);
        }
        if(panel.Open||badge)PaintUpdate(panel,lobby,badge);
        if(cairo_status(g)!=0)throw new InvalidOperationException("Cairo drawing failed");
        cairo_surface_flush(surface);
        Check(SDL_UpdateTexture(texture,0,data,Width*4));
        Check(SDL_RenderClear(renderer));
        Check(SDL_RenderCopy(renderer,texture,0,0));
        SDL_RenderPresent(renderer);
        GC.KeepAlive(pixels);
    }

    internal void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        if(cairo_surface_write_to_png(surface,path)!=0)throw new IOException(path);
    }

    public void Dispose()
    {
        if(g!=0)cairo_destroy(g);
        if(surface!=0)cairo_surface_destroy(surface);
        if(texture!=0)SDL_DestroyTexture(texture);
        if(renderer!=0)SDL_DestroyRenderer(renderer);
        if(window!=0)SDL_DestroyWindow(window);
        SDL_Quit();
        GC.KeepAlive(pixels);
    }
}
