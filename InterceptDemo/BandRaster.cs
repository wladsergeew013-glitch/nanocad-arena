namespace CadDustLab;

// A single immutable vertex stream and ordered index lists per horizontal band.
// Each worker owns disjoint rows. The caller joins every band before presenting.
internal sealed class BandRaster
{
    private const int Rows=24;
    private readonly ParallelOptions parallel=new(){MaxDegreeOfParallelism=Math.Clamp(Environment.ProcessorCount-1,1,10)};
    private PointF[] vertices=new PointF[16384];
    // A solid rectangle needs no vertex reads. Use its left edge and negated
    // span in the same two fields, keeping the 3D job array its original size.
    private readonly record struct Job(int Offset,int Size,int Start,int Stop,int Ink,int Fire,ushort Mirage,Finish Finish);
    private sealed class Band
    {
        internal readonly List<Job> Jobs=new(384);
        internal int Background;
        internal void Draw(int[] pixels,int width,int y0,int y1,PointF[] data,bool fine,FireBrush[] lights)
        {
            if(fine&&coverage.Length<width+2)coverage=new int[width+2];
            pixels.AsSpan(y0*width,(y1-y0)*width).Fill(Background);
            bool refracting=false;
            foreach(ref readonly var job in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Jobs))
            {
                int first=Math.Max(y0,job.Start),end=Math.Min(y1,job.Stop);
                if(job.Size<0)
                {
                    int span=-job.Size;
                    if(span==width)pixels.AsSpan(first*width,(end-first)*width).Fill(job.Ink);
                    else for(int y=first;y<end;y++)pixels.AsSpan(y*width+job.Offset,span).Fill(job.Ink);
                    continue;
                }
                var pts=data.AsSpan(job.Offset,job.Size);
                if(intersections.Length<pts.Length)Array.Resize(ref intersections,pts.Length);
                if(job.Mirage!=0)
                {
                    if(!refracting)
                    {
                        int needed=(y1-y0)*width;
                        if(behind.Length<needed)behind=new int[needed];
                        else Array.Clear(behind,0,needed);
                        refracting=true;
                    }
                    Refract(pts,first,end,width,job.Ink,pixels,y0,job.Mirage);
                    continue;
                }
                if(job.Fire!=0)
                {
                    ref readonly var brush=ref lights[job.Fire-1];
                    for(int y=first;y<end;y++)
                    {
                        int n=Crossings(pts,y+.5f);
                        for(int j=1;j<n;j+=2)
                        {
                            int x0=Math.Max(0,(int)MathF.Ceiling(intersections[j-1]-.5f));
                            int x1=Math.Min(width,(int)MathF.Ceiling(intersections[j]-.5f));
                            if(x1>x0)brush.Shade(pixels,width,y,x0,x1);
                        }
                    }
                    continue;
                }
                if((uint)job.Ink<0xff000000U)
                {
                    BlendSpan(pts,first,end,width,job.Ink,pixels);
                    continue;
                }
                if(job.Finish!=0&&job.Stop-job.Start>=5&&PanelGrain.TryMap(pts,job.Finish,job.Ink,out var grain))
                {
                    for(int y=first;y<end;y++)
                    {
                        if(fine)Smooth(pts,y,width,job.Ink,pixels);
                        int count=Crossings(pts,y+.5f);
                        for(int j=1;j<count;j+=2)
                            grain.Span(pixels,width,y,intersections[j-1],intersections[j],fine);
                    }
                    continue;
                }
                if(fine)
                {
                    for(int y=first;y<end;y++)Smooth(pts,y,width,job.Ink,pixels);
                    continue;
                }
                for(int y=first;y<end;y++)
                {
                    int count=Crossings(pts,y+.5f);
                    for(int i=1;i<count;i+=2)
                    {
                        int x0=Math.Max(0,(int)MathF.Ceiling(intersections[i-1]-.5f));
                        int x1=Math.Min(width,(int)MathF.Ceiling(intersections[i]-.5f));
                        if(x1>x0)pixels.AsSpan(y*width+x0,x1-x0).Fill(job.Ink);
                    }
                }
            }
        }

        // Each worker reads only its own row. Save the original colour at a
        // touched pixel so a dozen overlapping plates cannot amplify the tint
        // or smear the background. Allocated only for bands containing a cloak.
        private int[] behind=Array.Empty<int>();
        private static readonly int[] Bend=Enumerable.Range(0,256)
            .Select(i=>(int)Math.Round(96*Math.Sin(i*Math.Tau/256)+34*Math.Cos(3*i*Math.Tau/256))).ToArray();
        private void Refract(ReadOnlySpan<PointF> pts,int first,int end,int width,int rgba,int[] pixels,
            int startY,ushort mirage)
        {
            int strength=mirage>>8,alpha=(int)((uint)rgba>>24);
            int inv=256-strength,keep=256-alpha,rb=(rgba&0xff00ff)*alpha+0x800080,g=(rgba&0xff00)*alpha+0x8000;
            for(int y=first;y<end;y++)
            {
                int n=Crossings(pts,y+.5f);
                if(n<2)continue;
                int wave=Bend[(y*4+mirage)&255]+Bend[(y*9-mirage*2)&255]/2;
                int shift=(wave*(strength+110)*Math.Clamp(width,800,2304))>>24;
                if(shift==0)shift=wave>0?1:-1;
                int line=y*width,local=(y-startY)*width;
                for(int j=1;j<n;j+=2)
                {
                    int x0=Math.Max(0,(int)MathF.Ceiling(intersections[j-1]-.5f));
                    int x1=Math.Min(width,(int)MathF.Ceiling(intersections[j]-.5f));
                    for(int x=x0;x<x1;x++)
                    {
                        if(behind[local+x]!=0)continue;
                        int d=behind[local+x]=pixels[line+x];
                        int sample=Math.Clamp(x+shift,0,width-1);
                        int c=behind[local+sample];
                        if(c==0)c=pixels[line+sample];
                        int redBlue=(((d&0xff00ff)*inv+(c&0xff00ff)*strength+0x800080)>>8)&0xff00ff;
                        int green=(((d&0xff00)*inv+(c&0xff00)*strength+0x8000)>>8)&0xff00;
                        pixels[line+x]=unchecked((int)0xff000000)|(((redBlue*keep+rb)>>8)&0xff00ff)
                            |(((green*keep+g)>>8)&0xff00);
                    }
                }
            }
        }

        // Soft halos have a separate, infrequent span path. Ordinary world
        // polygons continue to use vectorized fills and the coverage fast path.
        private void BlendSpan(ReadOnlySpan<PointF> pts,int first,int end,int width,int rgba,int[] pixels)
        {
            int alpha=(int)((uint)rgba>>24);
            int inv=256-alpha,rb=(rgba&0xff00ff)*alpha+0x800080,g=(rgba&0xff00)*alpha+0x8000;
            for(int y=first;y<end;y++)
            {
                int n=Crossings(pts,y+.5f);
                for(int j=1;j<n;j+=2)
                {
                    int x0=Math.Max(0,(int)MathF.Ceiling(intersections[j-1]-.5f));
                    int x1=Math.Min(width,(int)MathF.Ceiling(intersections[j]-.5f));
                    for(int i=y*width+x0,stop=y*width+x1;i<stop;i++)
                    {
                        int d=pixels[i];
                        pixels[i]=unchecked((int)0xff000000)|((((d&0xff00ff)*inv+rb)>>8)&0xff00ff)
                            |((((d&0xff00)*inv+g)>>8)&0xff00);
                    }
                }
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private int Crossings(ReadOnlySpan<PointF> pts,float sy)
        {
            int n=pts.Length;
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
            return count;
        }

        // Four sub-rows with fractional end pixels. Store only coverage changes.
        // The usual case is a solid middle span (vector fill) and two thin edges.
        // All crossings, even on a concave outline, share one blend per pixel.
        private int[] coverage=Array.Empty<int>();
        private float[] intersections=new float[24];
        private void Smooth(ReadOnlySpan<PointF> points,int y,int width,int rgb,int[] pixels)
        {
            const int steps=4,unit=256/steps;
            int first=width,last=0,leftEnd=0,rightStart=width;
            int[] delta=coverage;
            for(int sample=0;sample<steps;sample++)
            {
                int count=Crossings(points,y+(sample+.5f)/steps);
                if(count!=2)rightStart=0;
                for(int j=1;j<count;j+=2)
                {
                    int x0=Math.Clamp((int)(intersections[j-1]*unit+.5f),0,width*unit);
                    int x1=Math.Clamp((int)(intersections[j]*unit+.5f),0,width*unit);
                    if(x1<=x0){rightStart=0;continue;}
                    int l=x0/unit,r=x1/unit;
                    int a=x0%unit,b=x1%unit;
                    delta[l]+=unit-a;delta[l+1]+=a;
                    delta[r]-=unit-b;delta[r+1]-=b;
                    first=Math.Min(first,l);last=Math.Max(last,r+1);
                    leftEnd=Math.Max(leftEnd,l+1);rightStart=Math.Min(rightStart,r);
                }
            }
            if(first>=last)return;
            int at=y*width,weight=0;
            for(int x=first;x<=last;x++)
            {
                if(x==leftEnd+1&&rightStart>x)
                {
                    pixels.AsSpan(at+x,rightStart-x).Fill(rgb);
                    x=rightStart;
                }
                weight+=delta[x];delta[x]=0;
                if(weight==0||x>=width)continue;
                if(weight==256){pixels[at+x]=rgb;continue;}
                int d=pixels[at+x],inv=256-weight;
                int rb=((d&0xFF00FF)*inv+(rgb&0xFF00FF)*weight+0x800080)>>8;
                int g=((d&0x00FF00)*inv+(rgb&0x00FF00)*weight+0x8000)>>8;
                pixels[at+x]=unchecked((int)0xFF000000)|(rb&0xFF00FF)|(g&0x00FF00);
            }
        }

    }

    private readonly List<Band> bands=new();
    private FireBrush[] lights=Array.Empty<FireBrush>();
    public void Draw(Frame frame,int[] pixels,int width,int height,float left,float top,float scale,bool fine,bool serial=false)
    {
        int count=(height+Rows-1)/Rows;
        while(bands.Count<count)bands.Add(new());
        for(int i=0;i<count;i++)
        {
            bands[i].Jobs.Clear();
            bands[i].Background=unchecked((int)0xFF0C161D);
        }
        if(frame.Flames is {} spots)
        {
            if(lights.Length<spots.Count)Array.Resize(ref lights,Math.Max(96,spots.Count*2));
            for(int i=0;i<spots.Count;i++)lights[i]=new FireBrush(spots[i],left,top,scale);
        }
        int at=0;
        foreach(var poly in frame.Polygons)
        {
            if(poly.FireLayer<0)continue;
            int n=poly.Points.Length;
            if(n<3)continue;
            if(at+n>vertices.Length)Array.Resize(ref vertices,Math.Max(at+n,2*vertices.Length));
            float min=float.MaxValue,max=float.MinValue;
            foreach(var v in poly.Points)
            {
                float y=top+(float)(450-v.Y)*scale;
                vertices[at++]=new(left+(float)(800+v.X)*scale,y);
                min=Math.Min(min,y);max=Math.Max(max,y);
            }
            int first=Math.Max(0,(int)(fine?MathF.Floor(min):MathF.Ceiling(min-.5f)));
            int end=Math.Min(height,(int)MathF.Ceiling(fine?max:max-.5f));
            if(end<=first)continue;
            // Project opaque UI rectangles once. The general rasterizer would
            // intersect the same vertical edges on every scanline of every band.
            // Keep the serial reference, translucency and effects on the original path.
            int offset=at-n;
            if(n==4&&!fine&&!serial&&poly.Finish==0&&poly.Opacity==255&&poly.FireLayer==0&&poly.Mirage==0&&
                vertices[at-4].X==vertices[at-1].X&&vertices[at-3].X==vertices[at-2].X&&
                vertices[at-4].Y==vertices[at-3].Y&&vertices[at-2].Y==vertices[at-1].Y)
            {
                float a=vertices[at-4].X,b=vertices[at-3].X;
                offset=Math.Max(0,(int)MathF.Ceiling(Math.Min(a,b)-.5f));
                int right=Math.Min(width,(int)MathF.Ceiling(Math.Max(a,b)-.5f));
                if(offset>=right)continue;
                n=offset-right;
            }
            var job=new Job(offset,n,first,end,(poly.Opacity<<24)|(poly.Color&0xffffff),poly.FireLayer,poly.Mirage,poly.Finish);
            bool full=n==-width&&end-first>=Rows;
            for(int i=first/Rows;i<=(end-1)/Rows;i++)
            {
                var band=bands[i];
                if(full&&first<=i*Rows&&end>=Math.Min(height,(i+1)*Rows))
                {
                    band.Jobs.Clear();
                    band.Background=job.Ink;
                }
                else band.Jobs.Add(job);
            }
        }
        void Paint(int i)=>bands[i].Draw(pixels,width,i*Rows,Math.Min(height,(i+1)*Rows),vertices,fine,lights);
        if(serial||parallel.MaxDegreeOfParallelism==1||frame.Polygons.Count<100||height<360)
            for(int i=0;i<count;i++)Paint(i);
        else Parallel.For(0,count,parallel,Paint);
    }
}
