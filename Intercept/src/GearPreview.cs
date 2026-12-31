namespace CadDustLab;

internal static partial class WorldArt
{
    [ThreadStatic] private static GeometryScratch? gearScratch;
    internal static ScreenPolygon[] FieldGearProfile(int tool,bool east,double width,double height,int detail,
        double orbit=0,double tilt=0)
    {
        V sight=(tool switch
        {
            2=>new V(-.42,-1,.29),
            >=4=>new V(-.34,-1,.32),
            _=>new V(-.58,-1,.49)
        }).Unit;
        double yaw=Math.Atan2(sight.Y,sight.X)+orbit;
        double pitch=Math.Asin(sight.Z)+tilt;
        sight=new V(Math.Cos(yaw)*Math.Cos(pitch),Math.Sin(yaw)*Math.Cos(pitch),Math.Sin(pitch));
        V center=tool switch
        {
            0 or 1=>Z*(east?tool==0?11.2:13.6:tool==0?11.2:12.4),
            2=>east?new V(4.44,0,0):new V(3.21,0,-1.69),
            3=>Z*3.35,
            _=>Z*(east?0:1.75)
        };
        var arena=gearScratch??=new GeometryScratch();
        arena.Reset();
        var model=new Mesh(center+sight*720,-5121,pivot:center,scratch:arena);
        switch(tool)
        {
            case 0 or 1:
                DrawKit(model,default,tool==1,4,east,detail);
                break;
            case 2:
                new Gear(model,default,new(-1,0,0),Z,1,detail).Builder(east);
                break;
            case 3:
                new Gear(model,default,new(-1,0,0),Z,1,detail).Mine(east,true);
                break;
            case 4 or 5 or 6:
                V up=new V(.16,0,1).Unit;
                new Gear(model,default,new V(-up.Z,0,up.X),up,1,detail).Grenade(east,(Payload)(tool-4));
                break;
            default:throw new ArgumentOutOfRangeException(nameof(tool));
        }
        var faces=model.Sorted(true);
        if(detail<2)return KitArt.Profile(faces,sight,width,height);

        // A fixed pivot and scale per item avoid a jumping silhouette during
        // inspection. Only back the lens off when an edge would leave the well.
        V right=sight.Cross(Z).Unit,lift=right.Cross(sight);
        double radiusX=0,radiusY=0;
        V Project(V point)
        {
            var d=point-center;
            double x=d.Dot(right),y=d.Dot(lift);
            radiusX=Math.Max(radiusX,Math.Abs(x));radiusY=Math.Max(radiusY,Math.Abs(y));
            return new(x,y,0);
        }
        var image=faces.Select(p=>new ScreenPolygon(Array.ConvertAll(p.Points,Project),p.Color)).ToArray();
        double size=tool switch
        {
            0=>east?7.34:7.61,1=>east?6.91:7.12,2=>east?9.34:8.61,3=>12.2,_=>east?11.15:11.35
        };
        double zoom=Math.Min(size,Math.Min(width/(2*radiusX),height/(2*radiusY)));
        foreach(var part in image)
            for(int i=0;i<part.Points.Length;i++)part.Points[i]*=zoom;
        return image;
    }
}

internal static partial class PackScreen
{
    // Only the resting views and their thumbnails live permanently.
    // Keep one last custom angle on a renderer, never a cache per mouse delta.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int Tool,bool East,bool Small),ScreenPolygon[]> FieldCards=new();
    [ThreadStatic] private static ((int Tool,bool East,double Orbit,double Tilt) Key,ScreenPolygon[]? Shapes) turned;
    private static ScreenPolygon[] MakeFieldCard((int Tool,bool East,bool Small) key)=>ProjectCard(key,0,0);
    private static ScreenPolygon[] ProjectCard((int Tool,bool East,bool Small) key,double orbit,double tilt)
    {
        var anchor=key.Small?new V(319,OptionY(key.Tool>=4?key.Tool-4:key.Tool,true)+49,0):new V(-66,80,0);
        var art=WorldArt.FieldGearProfile(key.Tool,key.East,key.Small?74:492,key.Small?61:256,key.Small?1:2,orbit,tilt);
        foreach(var part in art)
            for(int i=0;i<part.Points.Length;i++)part.Points[i]+=anchor;
        return art;
    }

    private static void FieldThumbnail(List<ScreenPolygon> list,int tool,bool east)
        =>list.AddRange(FieldCards.GetOrAdd((tool,east,true),MakeFieldCard));

    private static void FieldPortrait(List<ScreenPolygon> list,PackView pack)
    {
        var view=(pack.Art,pack.Loadout.East,false);
        if(pack.Orbit==0&&pack.Tilt==0)
        {
            list.AddRange(FieldCards.GetOrAdd(view,MakeFieldCard));
            return;
        }
        var key=(pack.Art,pack.Loadout.East,pack.Orbit,pack.Tilt);
        if(turned.Shapes==null||key!=turned.Key)turned=(key,ProjectCard(view,pack.Orbit,pack.Tilt));
        list.AddRange(turned.Shapes);
    }
}
