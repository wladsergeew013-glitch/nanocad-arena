namespace CadDustLab;

internal static partial class Winter
{
    internal readonly record struct Room(double X,double Y,double Right,double Top);
    internal static Room[] ReadRooms(System.Text.Json.JsonElement data)
        =>data.TryGetProperty("rooms",out var a)?a.EnumerateArray().Select(p=>
            new Room(p[0].GetDouble(),p[1].GetDouble(),p[2].GetDouble(),p[3].GetDouble())).ToArray():Array.Empty<Room>();

    // Contact shadows, rubble and wind-packed snow use actual ground-level
    // wall segments. Doorways and destructible openings have no static fill.
    internal readonly record struct Foot(V A,V B,V Outside,double Height,bool Overhead=false);
    internal static Foot[] Footings(IEnumerable<(V[] Points,V Normal,string Skin)> faces)
    {
        var list=new List<Foot>();
        foreach(var (points,n,skin) in faces)
        {
            if(points.Length!=4)continue;
            if(n.Z>.99&&points[0].Z>=126&&skin is "vault" or "viaduct" or "lintel" or "rubble" or "ruinpanel")
            {
                double h=points[0].Z;
                var a=new V(points.Min(p=>p.X)-h*.36,points.Min(p=>p.Y)-h*.29,0);
                var b=new V(points.Max(p=>p.X)-h*.36,points.Max(p=>p.Y)-h*.29,0);
                if((b.X-a.X)*(b.Y-a.Y)>2650)list.Add(new(a,b,default,h,true));
                continue;
            }
            if(n.Z!=0||skin is "night" or "quay")continue;
            var floor=points.Where(p=>Math.Abs(p.Z)<.01).ToArray();
            if(floor.Length!=2||(floor[1]-floor[0]).Length<8)continue;
            list.Add(new(floor[0],floor[1],n,points.Max(p=>p.Z)));
        }
        return list.ToArray();
    }
    private static int Blend(int a,int b,double t)
    {
        int f=(int)(Math.Clamp(t,0,1)*256);
        int Ch(int shift)=>(((((a>>shift)&255)*(256-f)+((b>>shift)&255)*f)>>8)<<shift);
        return Ch(16)|Ch(8)|Ch(0);
    }
    internal static int Color(string mat,V n,int fallback)
    {
        if(mat=="dock")return 0xC6D3E1;
        if(mat=="heath")
        {
            // Reduce the saw-tooth highlights between adjacent triangles.
            double light=.59+.42*(n.Z-1)+.34*n.X+.21*n.Y;
            return Blend(0x8DA1B7,0xF0F5F8,light);
        }
        if(n.Z>.9)return mat switch{
            "beam" or "tramsteel"=>0x97A8B6,"rubble"=>0xB8C6D1,"viaduct"=>0xB2C0CD,_=>0xDCE6EF};
        if(n.Z<-.5)return mat switch{
            "vault"=>0x303C4B,"beam" or "viaduct" or "tramsteel"=>0x1B2632,_=>0x25313D};
        bool shadow=n.Y<-.5||n.X<-.5;
        int color=mat switch{
            "station"=>shadow?0x445363:0x72808C,
            "ward"=>shadow?0x44595E:0x70858B,
            "depot"=>shadow?0x534F56:0x786D70,
            "ruinpanel" or "masonry"=>shadow?0x404C5B:0x6E7A88,
            "beam" or "tramsteel"=>shadow?0x222D38:0x35424E,
            "vault"=>shadow?0x344354:0x556472,
            "brick"=>shadow?0x564C51:0x766363,
            "rubble"=>shadow?0x394550:0x5D6A75,
            "lintel"=>shadow?0x424F5E:0x667382,
            "tram"=>shadow?0x3E363C:0x5E4949,
            "pier"=>shadow?0x455060:0x677783,
            "viaduct"=>shadow?0x232E3B:0x364659,
            "frost"=>shadow?0x3C4B56:0x556B74,
            _=>-1};
        if(color<0)return fallback;
        // The soft side light keeps orthogonal walls legible even when
        // both face away from the low sun in the north-east.
        if(n.Y<-.5)return Blend(color,0xC5D3DF,.084);
        if(n.Y>.5)return Blend(color,0x283544,.12);
        return color;
    }
    internal static Freight.Layer[] Panels(V[] points,V normal,string mat,int id,Room[] rooms,Foot[] feet)
    {
        if(mat is "heath" or "night" or "quay")return Array.Empty<Freight.Layer>();
        if(mat is not ("brick" or "masonry" or "lintel" or "rubble" or "dock" or "station" or "ward" or "depot" or
            "beam" or "vault" or "ruinpanel" or "tram" or "tramsteel" or "viaduct" or "pier" or "frost"))
            return Freight.Bake(points,normal,mat,false,id);
        if(points.Length!=4)return Array.Empty<Freight.Layer>();
        var coat=new Coat(points,normal,mat,id);
        return coat.Bake(rooms,feet);
    }

    // Art is clipped once in the face's own plane during level loading. It
    // therefore uses normal BSP draw order and cannot fill a firing slit.
    private sealed partial class Coat
    {
        private readonly V origin,u,v,n;
        private readonly string mat;
        private readonly int paint;
        private readonly List<Freight.Layer> art=new();
        private readonly Random random;
        private readonly double l,r,b,t,width,height;
        private const int Ink=0x202B37,Dark=0x303E4C,Frost=0xABC0D1,Snow=0xDCE6EF,White=0xF1F6F9;
        public Coat(V[] points,V normal,string skin,int id)
        {
            mat=skin;n=normal;
            paint=Color(skin,n,0x4F6172);
            random=new Random(id*719);
            u=Math.Abs(n.Z)>.5?new V(1,0,0):new V(0,0,1).Cross(n).Unit;
            v=n.Cross(u);
            origin=n*n.Dot(points[0]);
            l=points.Min(p=>p.Dot(u));r=points.Max(p=>p.Dot(u));
            b=points.Min(p=>p.Dot(v));t=points.Max(p=>p.Dot(v));
            width=r-l;height=t-b;
        }
        public Freight.Layer[] Bake(Room[] rooms,Foot[] feet)
        {
            if(width<3||height<3||width*height<43)return Array.Empty<Freight.Layer>();
            if(mat=="dock")Ground(rooms,feet);
            else if(n.Z>.5)Roof(rooms);
            else if(n.Z<-.5)Ceiling();
            else if(mat is "tram" or "tramsteel" or "viaduct" or "beam" or "frost")Metal();
            else Wall(rooms);
            // The projected area controls when a chip first matters. It is
            // calculated once, leaving a single range test for most layers.
            int used=0;
            for(int i=0;i<art.Count;i++)
            {
                var layer=art[i];var p=layer.Points;
                double area=0;
                for(int j=2;j<p.Length;j++)
                    area+=Math.Abs((p[j-1]-p[0]).Cross(p[j]-p[0]).Dot(n))*.5;
                if(area<.52)continue;
                double cutoff=720*Math.Sqrt(area/(mat=="dock"?13:24));
                art[used++]=layer with{Range=Math.Min(layer.Range,cutoff)};
            }
            if(used<art.Count)art.RemoveRange(used,art.Count-used);
            return art.ToArray();
        }
        private double Pick(double lo,double hi)=>lo+(hi-lo)*random.NextDouble();
        private V P(double x,double y)=>origin+u*x+v*y;
        private void Rect(double x,double y,double w,double h,int c,double range=1180)
        {
            double a=Math.Max(x,l),d=Math.Min(x+w,r),lo=Math.Max(b,y),hi=Math.Min(y+h,t);
            if(a+.05>=d||lo+.05>=hi)return;
            art.Add(new(new[]{P(a,lo),P(d,lo),P(d,hi),P(a,hi)},c,range));
        }
        private void Tri(double x,double y,double x2,double y2,double x3,double y3,int c,double range=940)=>
            Shape(stackalloc V[]{new(x,y,0),new(x2,y2,0),new(x3,y3,0)},c,range);
        private void Quad(double x,double y,double x2,double y2,double x3,double y3,double x4,double y4,int c,double range=1180)=>
            Shape(stackalloc V[]{new(x,y,0),new(x2,y2,0),new(x3,y3,0),new(x4,y4,0)},c,range);
        private void Shape(ReadOnlySpan<V> input,int c,double range)
        {
            Span<V> a=stackalloc V[12],d=stackalloc V[12];
            int count=input.Length;input.CopyTo(a);
            for(int j=0;j<4;j++)
            {
                double bound=j==0?l:j==1?r:j==2?b:t;
                double sign=(j&1)==0?1:-1;
                int used=0;var prior=a[count-1];
                double last=sign*((j<2?prior.X:prior.Y)-bound);
                for(int k=0;k<count;k++)
                {
                    var p=a[k];
                    double delta=sign*((j<2?p.X:p.Y)-bound);
                    if(last*delta<0)d[used++]=prior+(p-prior)*(last/(last-delta));
                    if(delta>=0)d[used++]=p;
                    prior=p;last=delta;
                }
                if(used<3)return;
                count=used;var swap=a;a=d;d=swap;
            }
            var verts=new V[count];
            for(int j=0;j<count;j++)verts[j]=P(a[j].X,a[j].Y);
            art.Add(new(verts,c,range));
        }
        private void Stripe(double x,double y,double endX,double endY,double w,int c,double range=970)
        {
            var transverse=new V(y-endY,endX-x,0).Unit*(w*.5);
            double dx=transverse.X,dy=transverse.Y;
            Quad(x-dx,y-dy,endX-dx,endY-dy,endX+dx,endY+dy,x+dx,y+dy,c,range);
        }
        private void Chips(double x,double y,double w,double h,int c,double range=930)
        {
            double a=Pick(.08,.46)*w,z=Pick(.08,.41)*h;
            Quad(x,y+z,x+w-a,y,x+w,y+h-z,x+a,y+h,c,range);
        }
        private void Crack(double x,double y,double dx,double dy,double w,int c,double range=1170)
        {
            double xx=x+.4*dx-.11*dy,yy=y+.4*dy+.11*dx;
            double xxx=x+.64*dx+.08*dy,yyy=y+.64*dy-.08*dx;
            Stripe(x,y,xx,yy,w,c,range);
            Stripe(xx,yy,xxx,yyy,w*.81,c,range);
            Stripe(xxx,yyy,x+dx,y+dy,w*.63,c,range);
            Tri(xx,yy,xx-w,yy+.73*w,xx-.41*dy,yy+.29*dx,c,range*.83);
        }
    }
}
