namespace CadDustLab;

public sealed partial class Scene
{
    // Use individual opaque BSP rectangles. Windows, gaps between buildings,
    // doors and multiple partial blockers can never be combined into a wall.
    private readonly record struct Panel(int Id,bool X,V Center,double Half,double Height,double Facing,double Reach);
    private Panel[] panels=Array.Empty<Panel>();
    private readonly List<Shadow> shadows=new(96);
    internal bool HideBehindWalls {get;set;}=true;
    internal int HiddenLastFrame {get;private set;}

    private void IndexPanels()
    {
        if(Arena.Demolition)return;
        var list=new List<Panel>();
        foreach(var face in indexedFaces)
        {
            if(face==null||face.Points.Length!=4||face.Normal.Z!=0)continue;
            bool x=Math.Abs(face.Normal.X)==1;
            if(!x&&Math.Abs(face.Normal.Y)!=1)continue;
            var center=face.Center;
            var d=face.Points[0]-center;
            double half=Math.Abs(x?d.Y:d.X),height=Math.Abs(d.Z);
            if(half<46||height<32)continue;
            int corners=0;
            foreach(var p in face.Points)
            {
                var off=p-center;
                double lateral=x?off.Y:off.X;
                if((x?off.X:off.Y)!=0||Math.Abs(lateral)!=half||Math.Abs(off.Z)!=height)break;
                corners|=1<<((lateral>0?1:0)+(off.Z>0?2:0));
            }
            if(corners==15)list.Add(new Panel(face.Id,x,center,half,height,x?face.Normal.X:face.Normal.Y,face.Reach));
        }
        panels=list.ToArray();
    }

    // For each rectangle express its four edge planes as angular intervals.
    // Inset by the support of a 124-unit actor box, including weapon and stride.
    // One wall must contain the *whole* box. Also reserve an angular margin
    // around every edge for raster rounding, outlines and clipped details.
    private readonly struct Shadow
    {
        private readonly double side,depth,left,right,bottom,top,pl,pr,pb,pt;
        private readonly bool x;
        internal Shadow(in Panel face,V d,double dist,double radius)
        {
            x=face.X;side=-face.Facing;depth=dist+radius;
            double y=x?d.Y:d.X;
            left=(y-face.Half)/dist;right=(y+face.Half)/dist;
            bottom=(d.Z-face.Height)/dist;top=(d.Z+face.Height)/dist;
            pl=radius*(1+Math.Abs(left));pr=radius*(1+Math.Abs(right));
            pb=radius*(1+Math.Abs(bottom));pt=radius*(1+Math.Abs(top));
        }
        internal bool Covers(V offset)
        {
            double run=side*(x?offset.X:offset.Y);
            if(run<depth)return false;
            double y=x?offset.Y:offset.X;
            return y>left*run+pl&&y<right*run-pr&&offset.Z>bottom*run+pb&&offset.Z<top*run-pt;
        }
    }

    private void PrepareShadows(V eye,in RenderCone lens,bool[] allowed,int soldiers)
    {
        HiddenLastFrame=0;
        shadows.Clear();
        if(!HideBehindWalls||!ActorCullingEnabled||soldiers<12)return;
        foreach(ref readonly var p in panels.AsSpan())
        {
            if(p.Id>=allowed.Length||!allowed[p.Id])continue;
            var d=p.Center-eye;
            double dist=-(p.X?d.X:d.Y)*p.Facing;
            if(dist<32||dist>Horizon||d.Length-p.Reach>Horizon||
                lens.Outside(p.Center,p.Half+p.Height))continue;
            if(Math.Min(p.Height,p.Half)*Horizon<124*dist)continue;
            shadows.Add(new Shadow(p,d,dist,124+dist*.012));
        }
    }
    private bool HiddenByPanel(V offset)
    {
        foreach(var shadow in shadows)
            if(shadow.Covers(offset)){HiddenLastFrame++;return true;}
        return false;
    }
}
