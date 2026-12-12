namespace CadDustLab;
internal static class Winter
{
    internal static int Color(string mat,V n,int fallback)
    {
        if(mat=="dock")return 0xDCEAF3;
        if(mat=="heath")
        {
            double k=.91+.105*n.Z-.26*n.X+.11*n.Y;
            int c=n.Z>.93?0xDDEBF4:n.Z>.84?0xBBD8EB:0x91B6CE;
            int F(int a)=>Math.Min(255,(int)((a&255)*k));
            return F(c>>16)<<16|F(c>>8)<<8|F(c);
        }
        if(n.Z>.9)return 0xF5FAFF;
        bool shadow=n.Y>.5||n.X<-.5;
        return mat switch{
            "brick"=>shadow?0x795452:0xA56C58,
            "masonry"=>shadow?0x46566B:0x72829A,
            "rubble"=>shadow?0x475161:0x687882,
            "lintel"=>n.Z<-.5?0x243245:0x7F8F9D,
            _=>fallback};
    }
    internal static Freight.Layer[] Panels(V[] points,V normal,string mat,int id)
    {
        if(mat is not ("brick" or "masonry" or "lintel" or "rubble" or "dock"))
            return Freight.Bake(points,normal,mat,false,id);
        if(points.Length!=4||Math.Abs(normal.Z)>.5&&mat!="dock")return Array.Empty<Freight.Layer>();
        var u=mat=="dock"?new V(1,0,0):new V(0,0,1).Cross(normal).Unit;
        var v=normal.Cross(u);
        var origin=normal*normal.Dot(points[0]);
        double l=points.Min(p=>p.Dot(u)),r=points.Max(p=>p.Dot(u));
        double b=points.Min(p=>p.Dot(v)),t=points.Max(p=>p.Dot(v));
        V P(double x,double y)=>origin+u*Math.Clamp(x,l,r)+v*Math.Clamp(y,b,t);
        var art=new List<Freight.Layer>();
        void Block(double x,double y,double w,double h,int c,double range=1400)
        {
            if(x>=r||y>=t||x+w<=l||y+h<=b)return;
            art.Add(new(new[]{P(x,y),P(x+w,y),P(x+w,y+h),P(x,y+h)},c,range));
        }
        var rnd=new Random(id*719);
        if(mat=="dock")
        {
            // Frozen canal cuts through the central block. The ice and the
            // snowbanks are coplanar with the collision floor.
            Block(721,-920,286,3200,0x93C5D8,6500);
            Block(758,-920,180,3200,0x88BBCE,6500);
            if(l<1008&&r>719)
                for(int y=(int)Math.Floor(b/151)*151;y<t;y+=151)
                {
                    int q=803+((y+955)%111);
                    art.Add(new(new[]{P(721,y-22),P(q,y+4),P(1007,y+94),P(q,y+8)},0xE2FCFF,3500));
                    art.Add(new(new[]{P(q,y+7),P(q-49,y+43),P(793,y+129),P(q-45,y+46)},0xC6E9F1,3500));
                    Block(729,y+24,47,3,0xDEFAFF,2800);
                    Block(934,y+78,56,4,0xC0E8F0,2800);
                }
            for(int i=0;i<Math.Min(46,(r-l)*(t-b)/26000);i++)
            {
                double x=l+rnd.NextDouble()*(r-l),y=b+rnd.NextDouble()*(t-b);
                if(x>620&&x<1020)continue;
                art.Add(new(new[]{P(x,y),P(x+47,y+5),P(x+131,y-14),P(x+33,y-4)},i%2==0?0xC6DBE9:0xEDF7FD,2400));
            }
            return art.ToArray();
        }
        double w=r-l,h=t-b;
        if(w<5||h<5)return Array.Empty<Freight.Layer>();
        Block(l,t-4,w,4,0xE9F6FF,2100);
        if(mat is "brick" or "masonry")
        {
            for(int y=0;y<t;y+=78)
            {
                Block(l,y+6,w,6,0x334155);
                Block(l,y+12,w,2,0xAEBDC7);
                for(double x=Math.Floor(l/54)*54+10;x<r;x+=54)
                {
                    Block(x-2,y+22,37,48,0x465362,2300);
                    Block(x,y+24,33,45,0x12202F,2300);
                    if(rnd.Next(6)==0)Block(x+3,y+28,12,32,0xEEA159);
                    else Block(x+1,y+25,14,30,0x293848);
                    Block(x+15,y+24,2,46,0x677381,900);
                    Block(x,y+53,33,2,0x677381,900);
                    Block(x-4,y+21,41,4,0xDFEFF7);
                }
            }
        }
        for(int i=0;i<Math.Min(15,w*h/545+1);i++)
        {
            double x=l+rnd.NextDouble()*w,y=b+rnd.NextDouble()*h;
            art.Add(new(new[]{P(x,y),P(x+7,y-3),P(x+8,y-9),P(x+17,y-18),P(x+5,y-10)},0x263346,720));
            Block(x-3,y+5,rnd.Next(4,21),rnd.Next(2,7),mat=="brick"?0x794846:0x455665,930);
        }
        if(mat=="rubble")for(int i=0;i<5;i++)
        {
            double x=l+rnd.NextDouble()*w;
            art.Add(new(new[]{P(x,t),P(x+5,t),P(x-3,t-rnd.Next(4,18))},0xD9E7F5,750));
        }
        return art.ToArray();
    }
}
