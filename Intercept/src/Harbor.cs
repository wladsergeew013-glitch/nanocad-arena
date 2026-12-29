using System.Text.Json;

namespace CadDustLab;

// The very same coastal strips are projected on the world, command panel and
// radar. Keep tactical accents separate from the visibility of moving actors.
internal sealed class Harbor
{
    internal enum Soil { Sand, Strand, Silt, Salt, Yard, Road, Apron, Pier }
    internal readonly record struct Strip(Soil Kind,V A,V B,V C,V D)
    {
        internal int Color=>Kind switch
        {
            Soil.Strand=>0xEBBC7C,Soil.Silt=>0xF0CF99,Soil.Salt=>0xF3DDB1,
            Soil.Yard=>0x9A8878,Soil.Road=>0x70686A,Soil.Apron=>0x958477,
            Soil.Pier=>0xAF9680,_=>0xDFA366
        };
        internal int Chart=>Kind switch
        {
            Soil.Strand=>0x765741,Soil.Silt=>0x83684E,Soil.Salt=>0x907966,
            Soil.Yard=>0x384652,Soil.Road=>0x283D4F,Soil.Apron=>0x364B59,
            Soil.Pier=>0x335361,_=>0x61463C
        };
        internal bool Inside(double x,double y)
        {
            bool Left(V a,V b)=>(b.X-a.X)*(y-a.Y)>=(b.Y-a.Y)*(x-a.X);
            return Left(A,B)&&Left(B,C)&&Left(C,D)&&Left(D,A);
        }
        internal V[] Plot(Func<V,V> plot)=>new[]{plot(A),plot(B),plot(C),plot(D)};
    }
    internal readonly record struct Detail(string Kind,int[] Args);
    internal readonly Strip[] Ground;
    internal readonly Detail[] Details;
    private Harbor(JsonElement map)
    {
        Ground=map.GetProperty("ground").EnumerateArray().Select(e=>{
            V Corner(int i)=>new(e[i].GetDouble(),e[i+1].GetDouble(),0);
            return new Strip(Enum.Parse<Soil>(e[0].GetString()!,true),Corner(1),Corner(3),Corner(5),Corner(7));
        }).ToArray();
        Details=map.TryGetProperty("details",out var a)?a.EnumerateArray().Select(e=>
            new Detail(e[0].GetString()!,e.EnumerateArray().Skip(1).Select(q=>q.GetInt32()).ToArray())).ToArray():Array.Empty<Detail>();
    }
    internal static Harbor? Read(JsonElement map)=>map.TryGetProperty("harbor",out var e)?new Harbor(e):null;
    internal Soil At(double x,double y)
    {
        for(int i=Ground.Length-1;i>=0;i--)
            if(Ground[i].Inside(x,y))return Ground[i].Kind;
        return Soil.Sand;
    }
    // A compact silhouette of public geography under fog. Calculate the
    // intersections once per zoom. Moving objects never enter this cache.
    internal readonly record struct Band(double L,double R,int Color);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<int,Band[][]> masks=new();
    internal Band[][] Fog(int rows)=>masks.GetOrAdd(rows,BuildFog);
    private Band[][] BuildFog(int rows)
    {
        var result=new Band[rows][];
        var cuts=new List<double>(32);
        var runs=new List<Band>(24);
        for(int i=0;i<rows;i++)
        {
            double y=TacticalView.South+(i+.5)*TacticalView.Height/rows;
            cuts.Clear();runs.Clear();
            cuts.Add(TacticalView.West);cuts.Add(TacticalView.East);
            void Edge(V a,V b)
            {
                if((a.Y>y)==(b.Y>y))return;
                cuts.Add(a.X+(b.X-a.X)*(y-a.Y)/(b.Y-a.Y));
            }
            foreach(ref readonly var p in Ground.AsSpan())
            {
                Edge(p.A,p.B);Edge(p.B,p.C);Edge(p.C,p.D);Edge(p.D,p.A);
            }
            cuts.Sort();
            for(int j=1;j<cuts.Count;j++)
            {
                double l=cuts[j-1],r=cuts[j];
                if(r-l<.0001)continue;
                int color=At((l+r)*.5,y) switch
                {
                    Soil.Pier=>0x254150,Soil.Apron=>0x203847,Soil.Yard=>0x172D3B,
                    Soil.Road=>rows==25?0x0F1D2B:0x1B3240,Soil.Salt=>0x3E3734,
                    Soil.Silt=>0x372F30,Soil.Strand=>0x30292A,_=>0x0F1D2B
                };
                if(runs.Count>0&&runs[^1].Color==color)runs[^1]=runs[^1] with{R=r};
                else runs.Add(new(l,r,color));
            }
            result[i]=runs.ToArray();
        }
        return result;
    }
    internal void Outline(List<ScreenPolygon> list,Func<V,V> plot,double size)
    {
        foreach(ref readonly var p in Ground.AsSpan())
        {
            if(p.Kind is not (Soil.Strand or Soil.Pier))continue;
            if(p.Kind==Soil.Strand)
                DraftGeometry.AddLine(list,plot(p.A),plot(p.B),0x926F52,size);
            else
            {
                DraftGeometry.AddLine(list,plot(p.B),plot(p.C),0x6B8996,size);
                DraftGeometry.AddLine(list,plot(p.C),plot(p.D),0x6B8996,size);
                DraftGeometry.AddLine(list,plot(p.D),plot(p.A),0x6B8996,size);
            }
        }
    }
}
