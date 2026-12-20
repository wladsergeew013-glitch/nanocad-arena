using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace CadDustLab;

internal static class PresentationCheck
{
    // Compare the visible RGB channels. An HDC does not promise to preserve
    // the unused fourth byte of a 32 bpp display pixel.
    internal static void Verify(string folder,Frame frame)
    {
        using var output=new StreamWriter(Path.Combine(folder,"presentation.txt"));
        int failures=0;
        using var source=new Canvas();
        using var reference=new Canvas();
        foreach(var size in new[]{new Size(1280,720),new(1365,775),new(1366,768),new(1680,720),
                                  new(1024,768),new(853,481),new(1920,1080),new(1280,720),
                                  new(1280,721),new(1281,720),new(1164,743),new(1511,793)})
        {
            int w=size.Width,h=size.Height;
            using var expected=new Bitmap(w,h,PixelFormat.Format32bppRgb);
            using var actual=new Bitmap(w,h,PixelFormat.Format32bppRgb);
            source.Resize(size);reference.Resize(size);
            int[] a=new int[w*h],b=new int[w*h];
            foreach(bool fine in new[]{false,true})
            {
                string? fps=fine?null:"59 FPS";
                void Badge(Graphics g)
                {
                    if(fine)return;
                    using var brush=new SolidBrush(Color.FromArgb(167,30,232,189));
                    g.FillRectangle(brush,46,51,200,30);
                }
                using(var g=Graphics.FromImage(expected))
                {
                    reference.Paint(g,frame,fine,fps);
                    Badge(g);
                }
                source.Compose(frame,fine,fps,Badge);
                foreach(bool native in new[]{false,true})
                {
                    using(var g=Graphics.FromImage(actual))
                    {
                        g.Clear(Color.Magenta);
                        if(source.Present(g,native)!=native)throw new InvalidOperationException("DIB presentation unavailable");
                    }
                    void Read(Bitmap bmp,int[] rgb)
                    {
                        var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                        try{Marshal.Copy(data.Scan0,rgb,0,rgb.Length);}
                        finally{bmp.UnlockBits(data);}
                    }
                    Read(expected,a);Read(actual,b);
                    int wrong=0,first=-1;
                    for(int i=0;i<a.Length;i++)if(((a[i]^b[i])&0xffffff)!=0){wrong++;if(first<0)first=i;}
                    output.WriteLine($"{w}x{h} fine={fine} native={native} mismatches={wrong}");
                    if(first>=0)
                    {
                        output.WriteLine($"Mismatch at {w}x{h} {first%w}x{first/w}, {a[first]:X} vs {b[first]:X} pixels {wrong}");
                        if(failures++==0)
                        {
                            expected.Save(Path.Combine(folder,"expected.png"),ImageFormat.Png);
                            actual.Save(Path.Combine(folder,"actual.png"),ImageFormat.Png);
                        }
                    }
                }
            }
        }
        if(failures>0)throw new InvalidOperationException($"{failures} presentation failures. See presentation.txt");
        source.Resize(new Size(4096,2400));
        if(source.CanCompose)throw new InvalidOperationException("Oversized buffer");
        source.Resize(new Size(0,0));
        if(source.CanCompose)throw new InvalidOperationException("Empty buffer");
    }
}
