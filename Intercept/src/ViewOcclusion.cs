namespace CadDustLab;

public sealed partial class Scene
{
    // One observer, one frame. Static opaque rectangles are indexed when the
    // scene loads. Rebuild only a few rows of depth masks on every camera turn.
    // Each bit represents a full 25x25 screen tile with a three-unit inset.
    // Partial coverage, glass, doorways and paired posts never fill a bit.
    private readonly VisibilityMask visibilityMask=new();
    private sealed class VisibilityMask
    {
        private const int Rows=36,Step=25,Levels=7;
        private readonly ulong[] masks=new ulong[Rows*Levels];
        private V eye,right,up,ahead;
        private double focal;
        private bool occupied;
        public void Begin(V source,V horizontal,V vertical,V forward,double scale)
        {
            eye=source;right=horizontal;up=vertical;ahead=forward;focal=scale;
            occupied=false;Array.Clear(masks);
        }
        public void Add(Face face,DisplayProjection? display)
        {
            double far=0;
            foreach(var p in face.Points)far=Math.Max(far,(p-eye).Dot(ahead));
            // Ignore sub-tile panels before doing any projection or clipping.
            double nearest=far-2*face.Radius;
            if(far<=4||far>=8192||2*face.Radius*focal<nearest*17)return;
            var poly=ProjectPoints(face.Points,eye,right,up,ahead,focal,display);
            if(poly.Length is <3 or >12)return;
            double low=450,high=-450,left=800,end=-800;
            foreach(var p in poly)
            {
                low=Math.Min(low,p.Y);high=Math.Max(high,p.Y);
                left=Math.Min(left,p.X);end=Math.Max(end,p.X);
            }
            if(high-low<31||end-left<31)return;
            int layer=0;
            while(layer<Levels-1&&(128<<layer)<far)layer++;
            int start=Math.Clamp((int)((low+450)/Step),0,Rows-1);
            int last=Math.Clamp((int)((high+450)/Step),0,Rows-1);
            OpaqueTiles.Cover(poly,start,last,masks.AsSpan(layer*Rows,Rows));
            occupied=true;
        }
        public void Finish()
        {
            if(!occupied)return;
            for(int j=Rows;j<masks.Length;j++)masks[j]|=masks[j-Rows];
        }
        public bool Hides(V center,double radius)
        {
            if(!occupied)return false;
            V d=center-eye;
            double z=d.Dot(ahead),near=z-radius;
            if(near<=130)return false;
            // The nearest depth of the subject must lie behind the farthest
            // corner of *every* panel contributing to the covering mask.
            int layer=0;
            while(layer<Levels-1&&(256<<layer)<near-2)layer++;
            double far=z+radius;
            double x=d.Dot(right),y=d.Dot(up);
            double a=800+(x-radius)*focal/(x>radius?far:near);
            double b=800+(x+radius)*focal/(x< -radius?far:near);
            double c=450+(y-radius)*focal/(y>radius?far:near);
            double e=450+(y+radius)*focal/(y< -radius?far:near);
            int left=Math.Clamp((int)(a/Step),0,63),end=Math.Clamp((int)(b/Step),0,63);
            int row=Math.Clamp((int)(c/Step),0,Rows-1),last=Math.Clamp((int)(e/Step),0,Rows-1);
            ulong span=(ulong.MaxValue<<left)&(ulong.MaxValue>>(63-end));
            for(int j=layer*Rows+row;j<=layer*Rows+last;j++)
                if((masks[j]&span)!=span)return false;
            return true;
        }
    }

    private void PrepareOcclusion(V eye,V right,V up,V forward,double focal,in RenderCone lens,bool[] allowed,DisplayProjection? display)
    {
        visibilityMask.Begin(eye,right,up,forward,focal);
        if(!HideBehindWalls||Arena.Demolition)return;
        foreach(ref readonly var p in panels.AsSpan())
        {
            if(!allowed[p.Id]||indexedFaces[p.Id] is not {} face)continue;
            if(face.Normal.Dot(eye-face.Points[0])<.01||lens.Outside(face.Center,face.Radius))continue;
            visibilityMask.Add(face,display);
        }
        visibilityMask.Finish();
    }
    internal bool Occluded(V center,double radius)=>visibilityMask.Hides(center,radius);
}
