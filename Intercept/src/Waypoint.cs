namespace CadDustLab;

public enum RadioCall { Mark, Move, Guard }

internal static class Waypoint
{
    internal static int Color(Orders field)=>field.Signal switch
    {
        RadioCall.Move=>0x67FFDD, RadioCall.Guard=>0x74C9FF, _=>0xFFE46A
    };
    private static void Diamond(List<ScreenPolygon> list,V p,double r,int color)
    {
        V dx=new(r,0,0),dy=new(0,r,0);
        list.Add(new(new[]{p+dy,p+dx,p-dy,p-dx},color));
    }
    internal static void Draw(List<ScreenPolygon> list,V p,CombatSnapshot game,double r)
    {
        int c=Color(game.Field);
        MapIcons.Signal(list,p,r,c,game.Time);
        Diamond(list,p,r,0x081622);
        Diamond(list,p,r*.75,c);
        Diamond(list,p,r*.36,0x081622);
    }
    // A pin marks the fixed coordinate the commander picked. It never follows
    // an actor and it grants no vision, even if a unit moves onto the mark.
    internal static void InWorld(List<ScreenPolygon> list,List<ScreenLabel> labels,CombatSnapshot game,
        V location,V eye,V forward,V right,V up,double focal)
    {
        V source=game.Drive.Active?game.Economy.Home.Position:game.PlayerEye;
        var diff=location-source;
        int range=(int)Math.Round(Math.Sqrt(diff.X*diff.X+diff.Y*diff.Y)/36);
        if(range<2)return;
        var delta=location+new V(0,0,48)-eye;
        double depth=delta.Dot(forward),side=delta.Dot(right);
        const double edge=422;
        double rawX=depth>.01?side*focal/depth:Math.CopySign(edge+1,side);
        bool off=Math.Abs(rawX)>edge;
        double x=Math.Clamp(rawX,-edge,edge);
        double y=off?37:Math.Clamp(delta.Dot(up)*focal/depth,-115,130);
        if(Math.Abs(x)<112&&y<60&&y> -92)y=62;
        if(game.Drive.Active&&y<0)y=55;
        V p=new(x,y,0);
        int color=Color(game.Field);
        Draw(list,p,game,10);
        if(off)
        {
            V dx=new(Math.Sign(x)*23,0,0),dy=new(0,6,0);
            list.Add(new(new[]{p+dx*1.48,p+dx+dy,p+dx-dy},color));
        }
        string title=game.Field.Signal switch
        {
            RadioCall.Move=>game.Language.Pick("МАРШ","MOVE"),
            RadioCall.Guard=>game.Language.Pick("ОБОРОНА","GUARD"),
            _=>game.Language.Pick("МЕТКА","PING")
        };
        string caption=title+"  "+range+game.Language.Pick(" м"," m");
        double w=caption.Length*9.5+16;
        PortHud.Box(list,x-w/2,y+20,w,26,0x0B1926);
        PortHud.Box(list,x-w/2,y+20,3,26,color);
        labels.Add(new(new V(x-w/2+9,y+26,90),caption,16,color));
    }
}
