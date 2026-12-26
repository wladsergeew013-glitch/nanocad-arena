namespace CadDustLab;
internal static class Winter
{
    internal readonly record struct Room(double X,double Y,double Right,double Top);
    internal static Room[] ReadRooms(System.Text.Json.JsonElement data)
        =>data.TryGetProperty("rooms",out var a)?a.EnumerateArray().Select(p=>
            new Room(p[0].GetDouble(),p[1].GetDouble(),p[2].GetDouble(),p[3].GetDouble())).ToArray():Array.Empty<Room>();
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
            "station"=>shadow?0x546879:0x8597A6,
            "ward"=>shadow?0x466B71:0x8AB1AF,
            "depot"=>shadow?0x62545C:0x957064,
            "beam"=>n.Z<-.5?0x1C2A3B:shadow?0x29414D:0x345565,
            "vault"=>n.Z<-.5?0x283547:0x486778,
            "brick"=>shadow?0x795452:0xA56C58,
            "masonry"=>shadow?0x46566B:0x72829A,
            "rubble"=>shadow?0x475161:0x687882,
            "lintel"=>n.Z<-.5?0x243245:0x7F8F9D,
            _=>fallback};
    }
    internal static Freight.Layer[] Panels(V[] points,V normal,string mat,int id,Room[] rooms)
    {
        if(mat is not ("brick" or "masonry" or "lintel" or "rubble" or "dock" or "station" or "ward" or "depot" or "beam" or "vault"))
            return Freight.Bake(points,normal,mat,false,id);
        bool ceiling=mat=="vault"&&normal.Z<-.9;
        if(points.Length!=4||Math.Abs(normal.Z)>.5&&mat!="dock"&&!ceiling)return Array.Empty<Freight.Layer>();
        var u=mat=="dock"||ceiling?new V(1,0,0):new V(0,0,1).Cross(normal).Unit;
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
        if(ceiling)
        {
            for(double x=Math.Floor(l/68)*68;x<r;x+=68)
            {
                Block(x,b,3,t-b,0x141C28,590);
                for(double y=Math.Floor(b/160)*160+49;y<t;y+=160)
                {
                    Block(x+26,y,17,68,0x101D2D,620);
                    Block(x+29,y+4,11,60,0xE2B270,620);
                    Block(x+31,y+6,7,56,0xFFFFDB,620);
                }
            }
            return art.ToArray();
        }
        if(mat=="dock")
        {
            // Frozen canal cuts through the central block. The ice and the
            // snowbanks are coplanar with the collision floor.
            Block(721,TacticalView.South,286,TacticalView.Height,0x93C5D8,6500);
            Block(758,TacticalView.South,180,TacticalView.Height,0x88BBCE,6500);
            if(l<1008&&r>719)
                for(int y=(int)Math.Floor(b/151)*151;y<t;y+=151)
                {
                    int q=803+((y+1843)%111);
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
            foreach(var room in rooms)
            {
                double x=room.X,y=room.Y;
                if(x>=r||y>=t||room.Right<=l||room.Top<=b)continue;
                Block(x,y,448,320,0x414E5A,960);
                for(int i=1;i<7;i++)Block(x+i*64,y,1,320,0x2B394A,540);
                for(int i=1;i<5;i++)Block(x,y+i*64,448,1,0x2B394A,540);
                Block(x,y+111,448,98,0x25394A,840);
                foreach(int dy in new[]{116,201})
                {
                    Block(x,y+dy,448,3,0xD69954,750);
                    for(int i=0;i<7;i++)Block(x+10+64*i,y+dy,23,3,0xFFE2A6,560);
                }
            }
            return art.ToArray();
        }
        double w=r-l,h=t-b;
        if(w<5||h<5)return Array.Empty<Freight.Layer>();
        if(mat is "station" or "ward" or "depot" or "beam" or "vault")
        {
            if(mat is "station" or "ward" or "depot")
            {
                Block(l,0,w,18,0x213342);
                Block(l,16,w,4,0x315563);
                Block(l,32,w,5,mat=="ward"?0x29716F:mat=="depot"?0x91352D:0xB37748);
                Block(l,37,w,2,mat=="ward"?0xA6FFF6:mat=="depot"?0xFFA48A:0xF5C47E);
                if(h<52)Block(l,t-5,w,5,0x172637);
                else
                {
                    Block(l+3,b,3,h,0x384E60,630);
                    Block(r-5,b,3,h,0x384E60,630);
                    if(w>30&&Math.Abs(normal.X)>.9)
                    {
                        double m=l+w*.5;
                        Block(m-12,62,24,28,0x142A3D,830);
                        if(mat=="ward")
                        {
                            Block(m-3,66,6,20,0xBAF9ED,730);
                            Block(m-9,73,18,6,0xBAF9ED,730);
                        }
                        else if(mat=="station")
                        {
                            // Rail pictogram above the platform stripe.
                            Block(m-7,70,14,15,0xFFDE9C,730);
                            Block(m-5,76,10,6,0x19293A,730);
                            Block(m-8,66,16,2,0xFFDE9C,730);
                            Block(m-5,72,3,2,0x233349,730);
                            Block(m+2,72,3,2,0x233349,730);
                        }
                        else
                        {
                            for(int k=0;k<2;k++)
                            {
                                int y=66+10*k;
                                art.Add(new(new[]{P(m-8,y),P(m,y+4),P(m,y+9),P(m-8,y+5)},0xFFC19D,730));
                                art.Add(new(new[]{P(m,y+4),P(m+8,y),P(m+8,y+5),P(m,y+9)},0xFFC19D,730));
                            }
                        }
                    }
                }
            }
            else
            {
                Block(l,b,w,5,0x192837,920);
                Block(l,b+7,w,2,mat=="vault"?0xA1D4DF:0xF9BC76,960);
                if(mat=="beam"&&w>=48)
                {
                    Block(l+w*.5-18,b+13,36,9,0x132331,950);
                    Block(l+w*.5-15,b+15,30,5,0x96FFF1,920);
                }
                if(mat=="vault")Block(l,t-5,w,5,0xDFEFF9,1470);
            }
            return art.ToArray();
        }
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
