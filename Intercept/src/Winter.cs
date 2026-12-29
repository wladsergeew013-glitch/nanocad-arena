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
    private sealed partial class Coat:SurfacePaint
    {
        private const int Ink=0x202B37,Dark=0x303E4C,Frost=0xABC0D1,Snow=0xDCE6EF,White=0xF1F6F9;
        public Coat(V[] points,V normal,string skin,int id)
            :base(points,normal,skin,id,Color(skin,normal,0x4F6172)){}
        public Freight.Layer[] Bake(Room[] rooms,Foot[] feet)
        {
            if(width<3||height<3||width*height<43)return Array.Empty<Freight.Layer>();
            if(mat=="dock")Ground(rooms,feet);
            else if(n.Z>.5)Roof(rooms);
            else if(n.Z<-.5)Ceiling();
            else if(mat is "tram" or "tramsteel" or "viaduct" or "beam" or "frost")Metal();
            else Wall(rooms);
            return FinishPaint();
        }
    }
}
